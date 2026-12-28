using FinanceManager.Application.Mcp;
using FinanceManager.Application.Notifications;
using FinanceManager.Domain.Mcp;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Mcp;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Mcp;

/// <summary>
/// Unit tests of <see cref="AiActionExecutionEngine"/> (F-0903/F-0904): the atomic queue
/// claim, execution-time guard re-evaluation (expiry, access state, write-stop lid, scope
/// profile), execution via the original <see cref="IMcpToolHandler"/> in
/// <see cref="McpToolExecutionMode.ApprovedExecution"/> mode, terminal states with coupled
/// audit records and the expiry sweep.
/// </summary>
public sealed class AiActionExecutionEngineTests
{
    private sealed class Fixture : IDisposable
    {
        private readonly SqliteConnection _connection;

        public AppDbContext Db { get; }
        public AiActionExecutionEngine Engine { get; }
        public Mock<IMcpScopeEvaluator> Scopes { get; } = new();
        public Mock<IMcpToolRegistry> Registry { get; } = new();
        public Mock<IMcpToolDescriptor> Descriptor { get; } = new();
        public Mock<INotificationWriter> Notifications { get; } = new();
        public List<(string EventType, string Result)> Writes { get; } = new();
        public McpToolExecutionMode? SeenMode { get; set; }
        public IMcpAccessContext? SeenAccess { get; set; }
        public object HandlerResult { get; set; } = new { ok = true };
        public Func<JsonElement, CancellationToken, Task<object>>? Invoke { get; set; }
        public Mock<IMcpRequestStatusPublisher> Publisher { get; } = new();
        public List<McpRequestStatusEvent> Published { get; } = new();

        public Fixture(bool writeEnabled = true, int claimStaleMinutes = 10, int timeoutSeconds = 60,
            bool withPublisher = false)
        {
            // SQLite in-memory: the atomic conditional claim (ExecuteUpdate) needs a real
            // relational provider — the EF InMemory provider does not translate it.
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();
            var services = new ServiceCollection();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
            services.AddScoped<IMcpToolHandler>(_ => new FakeHandler(this));
            var sp = services.BuildServiceProvider();
            Db = sp.GetRequiredService<AppDbContext>();
            Db.Database.EnsureCreated();

            Descriptor.SetupGet(d => d.Name).Returns("fm_test_tool");
            Descriptor.SetupGet(d => d.SecurityClass).Returns(McpToolSecurityClass.Genehmigungspflichtig);
            Descriptor.SetupGet(d => d.RequiredScopes).Returns(new[] { new McpToolScope(McpDataType.Contacts, McpRightKind.Delete) });
            Descriptor.SetupGet(d => d.MetaScope).Returns((string?)null);
            Registry.Setup(r => r.Find("fm_test_tool")).Returns(Descriptor.Object);
            Registry.SetupGet(r => r.CatalogVersion).Returns("katalog-v1");
            Scopes.Setup(s => s.IsAllowedAsync(It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var audit = new Mock<IMcpAuditWriter>();
            audit.Setup(a => a.StageAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
                .Callback<McpAuditWriteRequest, CancellationToken>((r, _) => Writes.Add((r.EventType, r.ResultStatus)))
                .ReturnsAsync((McpAuditEntry?)null);
            audit.Setup(a => a.WriteAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
                .Callback<McpAuditWriteRequest, CancellationToken>((r, _) => Writes.Add((r.EventType, r.ResultStatus)))
                .Returns(Task.CompletedTask);

            var options = new TestOptionsMonitor(new McpOptions
            {
                Approval = new McpApprovalOptions
                {
                    ClaimStaleMinutes = claimStaleMinutes,
                    ExecutionTimeoutSeconds = timeoutSeconds,
                    MaxExecutionBatchSize = 20
                }
            });
            Publisher.Setup(p => p.PublishAsync(It.IsAny<McpRequestStatusEvent>(), It.IsAny<CancellationToken>()))
                .Callback<McpRequestStatusEvent, CancellationToken>((e, _) => Published.Add(e))
                .Returns(Task.CompletedTask);
            Engine = new AiActionExecutionEngine(Db, Scopes.Object, audit.Object, Registry.Object,
                Notifications.Object, sp, options, new TestMcpSettingsService(writeAccessEnabled: writeEnabled),
                NullLogger<AiActionExecutionEngine>.Instance,
                withPublisher ? Publisher.Object : null);
        }

        /// <summary>Releases the database context and the in-memory SQLite connection.</summary>
        public void Dispose()
        {
            Db.Dispose();
            _connection.Dispose();
        }

        private sealed class FakeHandler : IMcpToolHandler
        {
            private readonly Fixture _f;
            public FakeHandler(Fixture f) => _f = f;
            public string ToolName => "fm_test_tool";
            public Task<object> InvokeAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)
            {
                _f.SeenMode = context.Mode;
                _f.SeenAccess = context.Access;
                return _f.Invoke is not null ? _f.Invoke(arguments, ct) : Task.FromResult(_f.HandlerResult);
            }
        }
    }

    private sealed class TestOptionsMonitor : IOptionsMonitor<McpOptions>
    {
        public TestOptionsMonitor(McpOptions value) => CurrentValue = value;
        public McpOptions CurrentValue { get; }
        public McpOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<McpOptions, string?> listener) => null;
    }

    private static McpAccess NewAccess(Guid owner, McpApprovalMode mode = McpApprovalMode.PerAction)
        => new(owner, "acc", "HINT01", "pbkdf2|1|AA|AA", McpAccessLevel.Buchhalter, mode);

    private static AiActionRequest ApprovedRequest(McpAccess access, DateTime? expiresUtc = null)
    {
        var r = new AiActionRequest(access.OwnerUserId, access.Id, access.Name, "fm_test_tool",
            "delete", "katalog-v1", "{\"id\":\"1\"}", null,
            expiresUtc ?? DateTime.UtcNow.AddHours(1), Guid.NewGuid(), $"k-{Guid.NewGuid():N}");
        r.Approve(access.OwnerUserId, null);
        return r;
    }

    private static AiActionRequest PendingRequest(McpAccess access, DateTime expiresUtc)
        => new(access.OwnerUserId, access.Id, access.Name, "fm_test_tool", "delete",
            "katalog-v1", "{}", null, expiresUtc, Guid.NewGuid(), $"k-{Guid.NewGuid():N}");

    /// <summary>ExecuteDue ShouldExecuteApprovedRequest ViaHandlerInApprovedMode.</summary>
    [Fact]
    public async Task ExecuteDue_ShouldExecuteApprovedRequest_ViaHandlerInApprovedMode()
    {
        var f = new Fixture();
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        var request = ApprovedRequest(access);
        f.Db.AiActionRequests.Add(request);
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal(1, done);
        var reloaded = await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(AiActionRequestStatus.Executed, reloaded.Status);
        Assert.NotNull(reloaded.ExecutionResult);
        Assert.Null(reloaded.ClaimToken);
        Assert.Equal(1, reloaded.AttemptCount);
        Assert.Equal(McpToolExecutionMode.ApprovedExecution, f.SeenMode);
        Assert.Equal(access.OwnerUserId, f.SeenAccess!.OwnerUserId);
        Assert.Contains(f.Writes, w => w.EventType == "ApprovalExecutionStarted");
        Assert.Contains(f.Writes, w => w.EventType == "ApprovalExecuted");
    }

    /// <summary>ExecuteDue ShouldNotPickPendingOrClaimedOrTerminal.</summary>
    [Fact]
    public async Task ExecuteDue_ShouldNotPickPendingOrClaimedOrTerminal()
    {
        var f = new Fixture();
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        var pending = PendingRequest(access, DateTime.UtcNow.AddHours(1));
        var claimed = ApprovedRequest(access);
        claimed.MarkClaimed(Guid.NewGuid(), DateTime.UtcNow);
        var executed = ApprovedRequest(access);
        executed.MarkClaimed(Guid.NewGuid(), DateTime.UtcNow);
        executed.MarkExecuted("{}");
        f.Db.AiActionRequests.AddRange(pending, claimed, executed);
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal(0, done);
        Assert.Null(f.SeenMode);
    }

    /// <summary>ExecuteDue StaleClaim ShouldBeReclaimed.</summary>
    [Fact]
    public async Task ExecuteDue_StaleClaim_ShouldBeReclaimed()
    {
        var f = new Fixture(claimStaleMinutes: 10);
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        var request = ApprovedRequest(access);
        request.MarkClaimed(Guid.NewGuid(), DateTime.UtcNow.AddMinutes(-30));
        f.Db.AiActionRequests.Add(request);
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal(1, done);
        Assert.Equal(AiActionRequestStatus.Executed, (await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken)).Status);
        Assert.Equal(2, (await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken)).AttemptCount);
    }

    /// <summary>ExecuteDue HandlerFailure ShouldMarkFailedWithClassifiedReason.</summary>
    [Fact]
    public async Task ExecuteDue_HandlerFailure_ShouldMarkFailedWithClassifiedReason()
    {
        var f = new Fixture();
        f.Invoke = (_, _) => throw new McpToolException("Err_AlreadyBooked", "booked");
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        f.Db.AiActionRequests.Add(ApprovedRequest(access));
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal(1, done);
        var reloaded = await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(AiActionRequestStatus.Failed, reloaded.Status);
        Assert.Equal("Err_AlreadyBooked", reloaded.FailureReason);
        // A defined McpToolException surfaces its declared code and the defined,
        // interna-free message in the result payload's error object.
        using var doc = JsonDocument.Parse(reloaded.ExecutionResult!);
        var error = doc.RootElement.GetProperty("error");
        Assert.Equal("Err_AlreadyBooked", error.GetProperty("code").GetString());
        Assert.Equal("booked", error.GetProperty("message").GetString());
        Assert.False(error.TryGetProperty("type", out _));
        Assert.Contains(f.Writes, w => w.EventType == "ApprovalFailed" && w.Result == "Failed");
    }


    /// <summary>ExecuteDue ShouldStoreRetryableErrorDetail WhenToolThrowsRetryableConcurrencyConflict.</summary>
    [Fact]
    public async Task ExecuteDueRequestsAsync_ShouldStoreRetryableErrorDetail_WhenToolThrowsRetryableConcurrencyConflict()
    {
        var f = new Fixture();
        f.Invoke = (_, _) => throw new McpToolException(
            "Err_ConcurrencyConflict",
            "The operation conflicted with concurrent database work. Retry the request.",
            retryable: true);
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        f.Db.AiActionRequests.Add(ApprovedRequest(access));
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal(1, done);
        var reloaded = await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("Err_ConcurrencyConflict", reloaded.FailureReason);
        using var doc = JsonDocument.Parse(reloaded.ExecutionResult!);
        var error = doc.RootElement.GetProperty("error");
        Assert.Equal("Err_ConcurrencyConflict", error.GetProperty("code").GetString());
        Assert.True(error.GetProperty("retryable").GetBoolean());
    }

    /// <summary>ExecuteDue DomainValidationFailure ShouldStoreErrorCodeAndMessage.</summary>
    [Fact]
    public async Task ExecuteDue_DomainValidationFailure_ShouldStoreErrorCodeAndMessage()
    {
        var f = new Fixture();
        f.Invoke = (_, _) => throw new FinanceManager.Application.Exceptions.DomainValidationException(
            "Err_Mcp_InvalidState", "Only a pending request can be approved. Current state: Approved.");
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        f.Db.AiActionRequests.Add(ApprovedRequest(access));
        await f.Db.SaveChangesAsync(CancellationToken.None);

        await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        var reloaded = await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("Err_Mcp_InvalidState", reloaded.FailureReason);
        using var doc = JsonDocument.Parse(reloaded.ExecutionResult!);
        var error = doc.RootElement.GetProperty("error");
        Assert.Equal("Err_Mcp_InvalidState", error.GetProperty("code").GetString());
        Assert.Equal("Only a pending request can be approved. Current state: Approved.",
            error.GetProperty("message").GetString());
    }

    /// <summary>ExecuteDue UnknownException ShouldMarkFailedInternal.</summary>
    [Fact]
    public async Task ExecuteDue_UnknownException_ShouldMarkFailedInternal()
    {
        var f = new Fixture();
        f.Invoke = (_, _) => throw new InvalidOperationException("boom");
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        f.Db.AiActionRequests.Add(ApprovedRequest(access));
        await f.Db.SaveChangesAsync(CancellationToken.None);

        await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        var reloaded = await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("Err_Internal", reloaded.FailureReason);
        // A foreign exception leaks only its bare type name — no message, no stack.
        using var doc = JsonDocument.Parse(reloaded.ExecutionResult!);
        var error = doc.RootElement.GetProperty("error");
        Assert.Equal("InvalidOperationException", error.GetProperty("type").GetString());
        Assert.False(error.TryGetProperty("message", out _));
        Assert.False(error.TryGetProperty("code", out _));
    }

    /// <summary>ExecuteDue HandlerTimeout ShouldFailWithTimeoutDetail.</summary>
    [Fact]
    public async Task ExecuteDue_HandlerTimeout_ShouldFailWithTimeoutDetail()
    {
        var f = new Fixture(timeoutSeconds: 1);
        f.Invoke = async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromMinutes(1), ct);
            return new { };
        };
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        f.Db.AiActionRequests.Add(ApprovedRequest(access));
        await f.Db.SaveChangesAsync(CancellationToken.None);

        await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        var reloaded = await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(AiActionRequestStatus.Failed, reloaded.Status);
        Assert.Equal("Err_ExecutionTimeout", reloaded.FailureReason);
        using var doc = JsonDocument.Parse(reloaded.ExecutionResult!);
        var error = doc.RootElement.GetProperty("error");
        Assert.Equal("ExecutionTimeout", error.GetProperty("type").GetString());
        Assert.Equal(1, error.GetProperty("timeoutSeconds").GetInt32());
    }

    /// <summary>ExecuteDue RevokedAccess ShouldWithdrawRequest.</summary>
    [Fact]
    public async Task ExecuteDue_RevokedAccess_ShouldWithdrawRequest()
    {
        var f = new Fixture();
        var access = NewAccess(Guid.NewGuid());
        access.Revoke("gone");
        f.Db.McpAccesses.Add(access);
        f.Db.AiActionRequests.Add(ApprovedRequest(access));
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal(1, done);
        var reloaded = await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(AiActionRequestStatus.Rejected, reloaded.Status);
        Assert.Contains(f.Writes, w => w.EventType == "ApprovalWithdrawn");
        Assert.Null(f.SeenMode);
    }

    /// <summary>ExecuteDue LostScope ShouldFailRightsRevoked.</summary>
    [Fact]
    public async Task ExecuteDue_LostScope_ShouldFailRightsRevoked()
    {
        var f = new Fixture();
        f.Scopes.Setup(s => s.IsAllowedAsync(It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        f.Db.AiActionRequests.Add(ApprovedRequest(access));
        await f.Db.SaveChangesAsync(CancellationToken.None);

        await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal("Err_RightsRevoked", (await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken)).FailureReason);
    }

    /// <summary>ExecuteDue WriteStop ShouldReleaseClaimAndKeepApproved.</summary>
    [Fact]
    public async Task ExecuteDue_WriteStop_ShouldReleaseClaimAndKeepApproved()
    {
        var f = new Fixture(writeEnabled: false);
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        f.Db.AiActionRequests.Add(ApprovedRequest(access));
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal(0, done);
        var reloaded = await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(AiActionRequestStatus.Approved, reloaded.Status);
        Assert.Null(reloaded.ClaimToken);
        Assert.Null(f.SeenMode);
    }

    /// <summary>ExecuteDue ExpiredApproved ShouldExpireNotExecute.</summary>
    [Fact]
    public async Task ExecuteDue_ExpiredApproved_ShouldExpireNotExecute()
    {
        var f = new Fixture();
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        // expiresUtc in the past — candidate filter excludes it, so it stays Approved
        // until the expiry sweep; verify the sweep path instead.
        var request = ApprovedRequest(access, DateTime.UtcNow.AddMinutes(-1));
        f.Db.AiActionRequests.Add(request);
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);
        Assert.Equal(0, done);
        Assert.Null(f.SeenMode);

        var expired = await f.Engine.ExpireOverdueRequestsAsync(DateTime.UtcNow, 10, CancellationToken.None);
        Assert.Equal(1, expired);
        Assert.Equal(AiActionRequestStatus.Expired, (await f.Db.AiActionRequests.AsNoTracking().FirstAsync(cancellationToken: TestContext.Current.CancellationToken)).Status);
    }

    /// <summary>ExpireOverdue ShouldExpirePendingAndApproved KeepTerminalAndClaimed.</summary>
    [Fact]
    public async Task ExpireOverdue_ShouldExpirePendingAndApproved_KeepTerminalAndClaimed()
    {
        var f = new Fixture();
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        var pastDue = DateTime.UtcNow.AddHours(-1);
        var p = PendingRequest(access, pastDue);
        var a = ApprovedRequest(access, pastDue);
        var claimed = ApprovedRequest(access, pastDue);
        claimed.MarkClaimed(Guid.NewGuid(), DateTime.UtcNow);
        var rejected = PendingRequest(access, pastDue);
        rejected.Reject(access.OwnerUserId, null);
        var future = PendingRequest(access, DateTime.UtcNow.AddHours(1));
        f.Db.AiActionRequests.AddRange(p, a, claimed, rejected, future);
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var expired = await f.Engine.ExpireOverdueRequestsAsync(DateTime.UtcNow, 10, CancellationToken.None);

        Assert.Equal(2, expired);
        var all = await f.Db.AiActionRequests.AsNoTracking().ToListAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(AiActionRequestStatus.Expired, all.Single(x => x.Id == p.Id).Status);
        Assert.Equal(AiActionRequestStatus.Expired, all.Single(x => x.Id == a.Id).Status);
        Assert.Equal(AiActionRequestStatus.Approved, all.Single(x => x.Id == claimed.Id).Status);
        Assert.Equal(AiActionRequestStatus.Rejected, all.Single(x => x.Id == rejected.Id).Status);
        Assert.Equal(AiActionRequestStatus.Pending, all.Single(x => x.Id == future.Id).Status);
        Assert.Equal(2, f.Writes.Count(w => w.EventType == "ApprovalExpired"));
    }

    /// <summary>ExecuteDue publishes Executing and the terminal status to SSE subscribers (F-1101).</summary>
    [Fact]
    public async Task ExecuteDue_WithPublisher_PublishesExecutingAndExecuted()
    {
        var f = new Fixture(withPublisher: true);
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        var r = ApprovedRequest(access);
        f.Db.AiActionRequests.Add(r);
        await f.Db.SaveChangesAsync(CancellationToken.None);

        var done = await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        Assert.Equal(1, done);
        Assert.Equal(
            new[] { McpRequestStatusEvent.Executing, AiActionRequestStatus.Executed.ToString() },
            f.Published.Select(e => e.Status));
        Assert.All(f.Published, e => Assert.Equal(access.Id, e.McpAccessId));
        Assert.All(f.Published, e => Assert.Equal(r.Id, e.RequestId));
    }

    /// <summary>A failed execution publishes the Failed status including the classified reason.</summary>
    [Fact]
    public async Task ExecuteDue_WithPublisher_PublishesFailed()
    {
        var f = new Fixture(withPublisher: true);
        f.Invoke = (_, _) => throw new FinanceManager.Application.Exceptions.DomainValidationException("Err_TargetGone", "gone");
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        var r = ApprovedRequest(access);
        f.Db.AiActionRequests.Add(r);
        await f.Db.SaveChangesAsync(CancellationToken.None);

        await f.Engine.ExecuteDueRequestsAsync(10, CancellationToken.None);

        var failed = Assert.Single(f.Published.Where(e => e.Status == AiActionRequestStatus.Failed.ToString()));
        Assert.Equal("Err_TargetGone", failed.FailureReason);
    }

    /// <summary>The expiry sweep publishes the Expired transition (F-1101).</summary>
    [Fact]
    public async Task ExpireOverdue_WithPublisher_PublishesExpired()
    {
        var f = new Fixture(withPublisher: true);
        var access = NewAccess(Guid.NewGuid());
        f.Db.McpAccesses.Add(access);
        var p = PendingRequest(access, DateTime.UtcNow.AddHours(-1));
        f.Db.AiActionRequests.Add(p);
        await f.Db.SaveChangesAsync(CancellationToken.None);

        await f.Engine.ExpireOverdueRequestsAsync(DateTime.UtcNow, 10, CancellationToken.None);

        var expired = Assert.Single(f.Published);
        Assert.Equal(AiActionRequestStatus.Expired.ToString(), expired.Status);
        Assert.Equal(access.Id, expired.McpAccessId);
    }
}
