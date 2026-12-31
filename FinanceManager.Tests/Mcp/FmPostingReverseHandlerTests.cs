using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Exceptions;
using FinanceManager.Application.Postings;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Postings;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Web.Mcp.Tools;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.InMemory.Infrastructure.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Mcp;

/// <summary>
/// Tests of <see cref="FmPostingReverseHandler"/> covering the production-shaped reversal of
/// account-less security postings with the real <see cref="PostingReversalService"/> and the
/// classified handling of ownership races during the approved queue execution.
/// </summary>
public sealed class FmPostingReverseHandlerTests
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");

    private static McpAccess NewAccess(Guid owner)
        => new(owner, "acc", "HINT01", "pbkdf2|1|AA|AA", McpAccessLevel.Buchhalter, McpApprovalMode.PerAction);

    private static McpToolCallContext Ctx(Guid owner, bool approved, IServiceProvider? services = null)
    {
        var ctx = new Mock<IMcpAccessContext>();
        ctx.SetupGet(c => c.OwnerUserId).Returns(owner);
        ctx.SetupGet(c => c.Access).Returns(NewAccess(owner));
        return new McpToolCallContext(ctx.Object, services ?? Mock.Of<IServiceProvider>(), Guid.NewGuid(), null,
            approved ? McpToolExecutionMode.ApprovedExecution : McpToolExecutionMode.Interactive);
    }

    private static JsonElement Args(string json) => JsonDocument.Parse(json).RootElement;

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options);
    }

    /// <summary>Approved execution of a production-shaped security reversal: applied=true and counter-postings exist.</summary>
    [Fact]
    public async Task Reverse_ApprovedExecution_SecurityPostingWithoutAccount_Reverses()
    {
        // Arrange – production shape: bank posting with account, security buy posting without account, shared group
        await using var db = CreateDbContext();
        var account = new Account(OwnerId, AccountType.Giro, "Test Account", null, Guid.NewGuid());
        db.Accounts.Add(account);
        var security = new Security(OwnerId, "Test ETF", "DE000TEST001", null, null, "EUR", null);
        db.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 5, 1), -1000m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);
        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            new DateTime(2025, 5, 1), -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 10m);
        securityPosting.SetGroup(groupId);
        db.Postings.AddRange(bankPosting, securityPosting);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var reversalService = new PostingReversalService(db, Mock.Of<IPostingAggregateService>(),
            NullLogger<PostingReversalService>.Instance);
        var auditWriter = new Mock<IMcpAuditWriter>();
        auditWriter.Setup(x => x.StageAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((McpAuditEntry?)null);
        var handler = new FmPostingReverseHandler(reversalService, auditWriter.Object, PostingRecordScopeGuardTestHelper.AllowAll());

        // Act
        var result = await handler.InvokeAsync(Args($"{{\"postingId\":\"{securityPosting.Id}\"}}"),
            Ctx(OwnerId, approved: true), CancellationToken.None);

        // Assert
        Assert.True(JsonDocument.Parse(JsonSerializer.Serialize(result)).RootElement.GetProperty("applied").GetBoolean());
        Assert.True(bankPosting.IsReversed);
        Assert.True(securityPosting.IsReversed);
        var reversals = await db.Postings.Where(p => p.ReversalForPostingId != null).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, reversals.Count);
        Assert.All(reversals, r => Assert.True(r.Amount > 0m));
    }

    /// <summary>An ownership race during execution discards the staged audit data and fails classified as Err_TargetGone.</summary>
    [Fact]
    public async Task Reverse_UnauthorizedDuringExecution_DiscardsStagedAuditAndThrowsTargetGone()
    {
        // Arrange
        await using var db = CreateDbContext();
        var postingId = Guid.NewGuid();
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, OwnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(true, new List<string>()));
        reversals.Setup(r => r.ReversePostingAsync(postingId, OwnerId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FinanceManager.Application.Postings.PostingReversalTargetNotVerifiableException("not authorized"));
        var groupPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, Guid.NewGuid(), null, null, null,
            new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { groupPosting });

        McpAuditEntry? stagedEntry = null;
        var auditWriter = new Mock<IMcpAuditWriter>();
        auditWriter.Setup(x => x.StageAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                stagedEntry = new McpAuditEntry(DateTime.UtcNow, 1, McpAuditCategory.DataChange, "PostingReversed", "Success", "hash", OwnerId);
                db.McpAuditEntries.Add(stagedEntry);
                return stagedEntry;
            });

        var services = new Mock<IServiceProvider>();
        services.Setup(s => s.GetService(typeof(AppDbContext))).Returns(db);

        var handler = new FmPostingReverseHandler(reversals.Object, auditWriter.Object, PostingRecordScopeGuardTestHelper.AllowAll());

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.InvokeAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), Ctx(OwnerId, approved: true, services.Object), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
        Assert.NotNull(stagedEntry);
        Assert.Equal(EntityState.Detached, db.Entry(stagedEntry!).State);
    }

    /// <summary>An already-reversed race during execution (lost concurrency claim) must surface as Err_AlreadyReversed — the same code the validation-time detection produces.</summary>
    [Fact]
    public async Task Reverse_AlreadyReversedDuringExecution_ThrowsAlreadyReversed()
    {
        // Arrange
        var postingId = Guid.NewGuid();
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, OwnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(true, new List<string>()));
        reversals.Setup(r => r.ReversePostingAsync(postingId, OwnerId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PostingAlreadyReversedException($"Cannot reverse posting {postingId}: it was already reversed by a concurrent operation"));
        var groupPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, Guid.NewGuid(), null, null, null,
            new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { groupPosting });

        var auditWriter = new Mock<IMcpAuditWriter>();
        auditWriter.Setup(x => x.StageAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((McpAuditEntry?)null);

        var handler = new FmPostingReverseHandler(reversals.Object, auditWriter.Object, PostingRecordScopeGuardTestHelper.AllowAll());

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.InvokeAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), Ctx(OwnerId, approved: true), CancellationToken.None));

        // Assert
        Assert.Equal("Err_AlreadyReversed", ex.Code);
    }

    /// <summary>The validation-time classification must be driven by the machine-readable error kind, not by substrings of the human-readable text: a rephrased message without the legacy keywords still classifies as Err_AlreadyReversed.</summary>
    [Fact]
    public async Task ValidateRequest_AlreadyReversedKindWithoutLegacyText_ThrowsAlreadyReversed()
    {
        // Arrange – the message text deliberately lacks the substrings "already" and "revers"
        var postingId = Guid.NewGuid();
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, OwnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(false, new List<string> { "Die Buchung wurde storniert und kann nicht erneut storniert werden" })
            {
                ErrorKinds = new[] { ReversalValidationErrorKind.AlreadyReversed }
            });
        var groupPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, Guid.NewGuid(), null, null, null,
            new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { groupPosting });

        var handler = new FmPostingReverseHandler(reversals.Object, Mock.Of<IMcpAuditWriter>(), PostingRecordScopeGuardTestHelper.AllowAll());

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.ValidateRequestAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), Ctx(OwnerId, approved: false), CancellationToken.None));

        // Assert
        Assert.Equal("Err_AlreadyReversed", ex.Code);
    }

    /// <summary>A missing posting must classify as Err_TargetGone via its machine-readable kind even when the message text does not contain the legacy substring.</summary>
    [Fact]
    public async Task ValidateRequest_NotFoundKindWithoutLegacyText_ThrowsTargetGone()
    {
        // Arrange – the message text deliberately lacks the substring "not found"
        var postingId = Guid.NewGuid();
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, OwnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(false, new List<string> { "Es existiert keine Buchung mit dieser Kennung" })
            {
                ErrorKinds = new[] { ReversalValidationErrorKind.NotFound }
            });
        var groupPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, Guid.NewGuid(), null, null, null,
            new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { groupPosting });

        var handler = new FmPostingReverseHandler(reversals.Object, Mock.Of<IMcpAuditWriter>(), PostingRecordScopeGuardTestHelper.AllowAll());

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.ValidateRequestAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), Ctx(OwnerId, approved: false), CancellationToken.None));

        // Assert
        Assert.Equal("Err_TargetGone", ex.Code);
    }

    /// <summary>
    /// A transient database concurrency conflict during approved execution discards the staged audit entry
    /// and surfaces as a controlled, explicitly retryable MCP error rather than an internal failure.
    /// </summary>
    [Fact]
    public async Task InvokeAsync_ShouldThrowConcurrencyConflictForPostingReverse_WhenDatabaseConcurrencyConflictOccurs()
    {
        // Arrange
        await using var db = CreateDbContext();
        var postingId = Guid.NewGuid();
        var reversals = new Mock<IPostingReversalService>();
        reversals.Setup(r => r.CanReverseAsync(postingId, OwnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReversalValidationDto(true, new List<string>()));
        reversals.Setup(r => r.ReversePostingAsync(postingId, OwnerId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DatabaseConcurrencyConflictException(
                "The reversal conflicted with concurrent database work.",
                new InvalidOperationException("provider detail")));
        var groupPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, Guid.NewGuid(), null, null, null,
            new DateTime(2025, 1, 15), 100m, "subject", null, null, null, null);
        reversals.Setup(r => r.GetPostingGroupAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { groupPosting });

        McpAuditEntry? stagedEntry = null;
        var auditWriter = new Mock<IMcpAuditWriter>();
        auditWriter.Setup(x => x.StageAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                stagedEntry = new McpAuditEntry(DateTime.UtcNow, 1, McpAuditCategory.DataChange, "PostingReversed", "Success", "hash", OwnerId);
                db.McpAuditEntries.Add(stagedEntry);
                return stagedEntry;
            });
        var services = new Mock<IServiceProvider>();
        services.Setup(s => s.GetService(typeof(AppDbContext))).Returns(db);
        var handler = new FmPostingReverseHandler(reversals.Object, auditWriter.Object, PostingRecordScopeGuardTestHelper.AllowAll());

        // Act
        var ex = await Assert.ThrowsAsync<McpToolException>(() => handler.InvokeAsync(
            Args($"{{\"postingId\":\"{postingId}\"}}"), Ctx(OwnerId, approved: true, services.Object), CancellationToken.None));

        // Assert
        Assert.Equal("Err_ConcurrencyConflict", ex.Code);
        Assert.True(ex.Retryable);
        Assert.NotNull(stagedEntry);
        Assert.Equal(EntityState.Detached, db.Entry(stagedEntry!).State);
    }

}
