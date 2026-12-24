using FinanceManager.Application.Accounts;
using FinanceManager.Application.Contacts;
using FinanceManager.Application.Mcp;
using FinanceManager.Application.Notifications;
using FinanceManager.Application.Portfolio;
using FinanceManager.Application.Postings;
using FinanceManager.Application.Savings;
using FinanceManager.Application.Securities;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Mcp;
using FinanceManager.Infrastructure.Postings;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Web.Mcp;
using FinanceManager.Web.Mcp.Tools;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using System.Data.Common;
using Xunit;

namespace FinanceManager.Tests.Mcp;

/// <summary>
/// Relational regression test of the rollback/unit-of-work consistency of the MCP reversal
/// execution path: when the atomic claim of the original posting is lost against a concurrent
/// reversal, the failing execution must not leave the staged reversal postings or the in-memory
/// reversal markings in the shared scoped change tracker — otherwise the engine's failure-state
/// save (<c>FailAsync</c>) would persist a partial, unaudited reversal outside the rolled-back
/// transaction. The test drives the real <see cref="AiActionExecutionEngine"/> with the real
/// <see cref="FmPostingReverseHandler"/> and <see cref="PostingReversalService"/> on a shared,
/// file-backed SQLite database through the lost claim race up to the failure save.
/// </summary>
public sealed class FmPostingReverseExecutionTests_RollbackConsistency
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");

    /// <summary>
    /// A reversal execution losing the atomic claim race must persist nothing of its mutation:
    /// after the engine's failure save no reversal postings exist, the original posting carries
    /// only the concurrent winner's claim, and no reversal statement draft was written.
    /// </summary>
    [Fact]
    public async Task ExecuteDue_LostClaimRace_PersistsNoReversalPostingsOrMarkings()
    {
        // Arrange – file-backed SQLite shared by the seed/verification contexts and the engine context
        var dbPath = Path.Combine(Path.GetTempPath(), $"mcp-reversal-rollback-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Pooling=False";
        try
        {
            var seedOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;

            Guid postingId;
            await using (var seedDb = new AppDbContext(seedOptions))
            {
                await seedDb.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                await seedDb.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", TestContext.Current.CancellationToken);

                var account = new Account(OwnerId, AccountType.Giro, "Rollback Account", null, Guid.NewGuid());
                seedDb.Accounts.Add(account);
                var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
                    new DateTime(2025, 1, 15), 100m, "Race target", null, null, null, null);
                posting.SetGroup(Guid.NewGuid());
                seedDb.Postings.Add(posting);
                await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);
                postingId = posting.Id;
            }

            // The competing claim interceptor: immediately before the engine context runs its
            // first atomic claim update on the Postings table, a separate connection claims the
            // row — the guarded update then matches zero rows and the reversal fails as a lost race.
            var winnerMarker = Guid.NewGuid();
            var interceptor = new CompetingClaimInterceptor(connectionString, postingId, winnerMarker);
            var engineOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .AddInterceptors(interceptor)
                .Options;

            await using var engineDb = new AppDbContext(engineOptions);

            var access = new McpAccess(OwnerId, "acc", "HINT01", "pbkdf2|1|AA|AA", McpAccessLevel.Buchhalter, McpApprovalMode.PerAction);
            engineDb.McpAccesses.Add(access);
            var request = new AiActionRequest(OwnerId, access.Id, access.Name, FmPostingReverseDescriptor.ToolName,
                "reverse", "katalog-v1", $"{{\"postingId\":\"{postingId}\"}}", null,
                DateTime.UtcNow.AddHours(1), Guid.NewGuid(), $"k-{Guid.NewGuid():N}");
            request.Approve(OwnerId, null);
            engineDb.AiActionRequests.Add(request);
            await engineDb.SaveChangesAsync(TestContext.Current.CancellationToken);

            // Real reversal service + real tool handler sharing the engine's scoped context,
            // exactly like the production execution path.
            var reversalService = new PostingReversalService(engineDb,
                Mock.Of<FinanceManager.Application.Aggregates.IPostingAggregateService>(),
                NullLogger<PostingReversalService>.Instance);
            var evaluator = new Mock<IMcpScopeEvaluator>();
            evaluator.Setup(e => e.IsAllowedAsync(It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            evaluator.Setup(e => e.CheckRecordAccessAsync(
                    It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(),
                    It.IsAny<McpRecordContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(McpAccessVerdict.Allowed);
            var guard = new McpPostingRecordScopeGuard(evaluator.Object,
                Mock.Of<IAccountService>(), Mock.Of<IContactService>(),
                Mock.Of<ISavingsPlanService>(), Mock.Of<ISecurityService>());
            var auditWriter = new Mock<IMcpAuditWriter>();
            auditWriter.Setup(a => a.StageAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((McpAuditEntry?)null);
            auditWriter.Setup(a => a.WriteAsync(It.IsAny<McpAuditWriteRequest>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var handler = new FmPostingReverseHandler(reversalService, auditWriter.Object, guard);

            var services = new ServiceCollection()
                .AddSingleton<IMcpToolHandler>(handler)
                .AddSingleton(engineDb)
                .BuildServiceProvider();

            var descriptor = new FmPostingReverseDescriptor();
            var registry = new Mock<IMcpToolRegistry>();
            registry.Setup(r => r.Find(FmPostingReverseDescriptor.ToolName)).Returns(descriptor);
            registry.SetupGet(r => r.CatalogVersion).Returns("katalog-v1");

            var engine = new AiActionExecutionEngine(
                engineDb, evaluator.Object, auditWriter.Object, registry.Object,
                Mock.Of<INotificationWriter>(), services, new StaticOptionsMonitor(),
                new TestMcpSettingsService(writeAccessEnabled: true),
                NullLogger<AiActionExecutionEngine>.Instance);

            // Act – the engine claims the request, invokes the handler in approved-execution mode,
            // the reversal loses the atomic claim race and the failure state is saved.
            interceptor.Armed = true;
            var completed = await engine.ExecuteDueRequestsAsync(10, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(1, completed);
            Assert.True(interceptor.CompetingClaimExecuted, $"The test setup must actually win the claim race before the engine's update. err={interceptor.CompetingClaimError}");

            await using var verifyDb = new AppDbContext(seedOptions);
            var ct = TestContext.Current.CancellationToken;

            // No reversal posting of the failed operation may have been persisted.
            var reversalCount = await verifyDb.Postings.CountAsync(p => p.ReversalForPostingId != null, ct);
            Assert.Equal(0, reversalCount);

            // The original posting carries only the concurrent winner's claim — never a marking
            // of the failed operation (which would reference a non-existent reversal posting).
            var original = await verifyDb.Postings.AsNoTracking().FirstAsync(p => p.Id == postingId, ct);
            Assert.Equal(winnerMarker, original.ReversedByPostingId);

            // No reversal statement draft of the failed operation may exist.
            var draftCount = await verifyDb.StatementDrafts.CountAsync(d => d.OriginalFileName.StartsWith("REVERSAL_"), ct);
            Assert.Equal(0, draftCount);

            // The request itself reached its classified terminal failure state.
            var reloaded = await verifyDb.AiActionRequests.AsNoTracking().FirstAsync(r => r.Id == request.Id, ct);
            Assert.Equal(AiActionRequestStatus.Failed, reloaded.Status);
        }
        finally
        {
            foreach (var path in new[] { dbPath, $"{dbPath}-wal", $"{dbPath}-shm" })
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }

    /// <summary>
    /// A cache invalidation failure is part of the transactional reversal boundary: the MCP
    /// execution must end in a classified failure with its failure audit, while neither the
    /// committed business reversal nor the staged success data-change audit may survive.
    /// </summary>
    [Fact]
    public async Task ExecuteDue_CacheInvalidationFailsAtTransactionalBoundary_PersistsFailureWithoutReversalOrSuccessAudit()
    {
        // Arrange – file-backed SQLite shared by the seed/verification contexts and the engine context
        var dbPath = Path.Combine(Path.GetTempPath(), $"mcp-reversal-cache-boundary-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Pooling=False";
        try
        {
            var seedOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;

            Guid bankPostingId;
            Guid securityPostingId;
            await using (var seedDb = new AppDbContext(seedOptions))
            {
                await seedDb.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                await seedDb.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", TestContext.Current.CancellationToken);

                var account = new Account(OwnerId, AccountType.Giro, "Cache Boundary Account", null, Guid.NewGuid());
                var security = new Security(OwnerId, "Cache Boundary Security", "CACHEBOUND1", null, null, "EUR", null);
                seedDb.Accounts.Add(account);
                seedDb.Securities.Add(security);

                var groupId = Guid.NewGuid();
                var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
                    new DateTime(2025, 1, 15), -100m, "Security purchase", null, null, null, null);
                bankPosting.SetGroup(groupId);
                var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
                    new DateTime(2025, 1, 15), 100m, "Security purchase", null, null, SecurityPostingSubType.Buy, 2m);
                securityPosting.SetGroup(groupId);
                seedDb.Postings.AddRange(bankPosting, securityPosting);
                await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);

                bankPostingId = bankPosting.Id;
                securityPostingId = securityPosting.Id;
            }

            var engineOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;
            await using var engineDb = new AppDbContext(engineOptions);

            var access = new McpAccess(OwnerId, "acc", "HINT01", "pbkdf2|1|AA|AA", McpAccessLevel.Buchhalter, McpApprovalMode.PerAction);
            engineDb.McpAccesses.Add(access);
            var request = new AiActionRequest(OwnerId, access.Id, access.Name, FmPostingReverseDescriptor.ToolName,
                "reverse", "katalog-v1", $"{{\"postingId\":\"{securityPostingId}\"}}", null,
                DateTime.UtcNow.AddHours(1), Guid.NewGuid(), $"k-{Guid.NewGuid():N}");
            request.Approve(OwnerId, null);
            engineDb.AiActionRequests.Add(request);
            await engineDb.SaveChangesAsync(TestContext.Current.CancellationToken);

            var portfolioCache = new Mock<IPortfolioAnalysisReportCacheService>();
            portfolioCache.Setup(c => c.InvalidateCacheAsync(OwnerId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Simulated cache invalidation failure"));
            var reversalService = new PostingReversalService(engineDb,
                Mock.Of<FinanceManager.Application.Aggregates.IPostingAggregateService>(),
                NullLogger<PostingReversalService>.Instance, portfolioCache.Object);
            var evaluator = new Mock<IMcpScopeEvaluator>();
            evaluator.Setup(e => e.IsAllowedAsync(It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            evaluator.Setup(e => e.CheckRecordAccessAsync(
                    It.IsAny<McpAccess>(), It.IsAny<McpDataType>(), It.IsAny<McpRightKind>(),
                    It.IsAny<McpRecordContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(McpAccessVerdict.Allowed);
            var guard = new McpPostingRecordScopeGuard(evaluator.Object,
                Mock.Of<IAccountService>(), Mock.Of<IContactService>(),
                Mock.Of<ISavingsPlanService>(), Mock.Of<ISecurityService>());
            var auditWriter = new McpAuditWriter(engineDb, NullLogger<McpAuditWriter>.Instance);
            var handler = new FmPostingReverseHandler(reversalService, auditWriter, guard);

            var services = new ServiceCollection()
                .AddSingleton<IMcpToolHandler>(handler)
                .AddSingleton(engineDb)
                .BuildServiceProvider();

            var descriptor = new FmPostingReverseDescriptor();
            var registry = new Mock<IMcpToolRegistry>();
            registry.Setup(r => r.Find(FmPostingReverseDescriptor.ToolName)).Returns(descriptor);
            registry.SetupGet(r => r.CatalogVersion).Returns("katalog-v1");

            var engine = new AiActionExecutionEngine(
                engineDb, evaluator.Object, auditWriter, registry.Object,
                Mock.Of<INotificationWriter>(), services, new StaticOptionsMonitor(),
                new TestMcpSettingsService(writeAccessEnabled: true),
                NullLogger<AiActionExecutionEngine>.Instance);

            // Act
            var completed = await engine.ExecuteDueRequestsAsync(10, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(1, completed);
            portfolioCache.Verify(c => c.InvalidateCacheAsync(OwnerId, It.IsAny<CancellationToken>()), Times.Once);

            await using var verifyDb = new AppDbContext(seedOptions);
            var ct = TestContext.Current.CancellationToken;

            var reversalCount = await verifyDb.Postings.CountAsync(p => p.ReversalForPostingId != null, ct);
            Assert.Equal(0, reversalCount);
            var originals = await verifyDb.Postings.AsNoTracking()
                .Where(p => p.Id == bankPostingId || p.Id == securityPostingId)
                .ToListAsync(ct);
            Assert.Equal(2, originals.Count);
            Assert.All(originals, posting => Assert.Null(posting.ReversedByPostingId));

            var draftCount = await verifyDb.StatementDrafts.CountAsync(d => d.OriginalFileName.StartsWith("REVERSAL_"), ct);
            Assert.Equal(0, draftCount);

            var reloaded = await verifyDb.AiActionRequests.AsNoTracking().FirstAsync(r => r.Id == request.Id, ct);
            Assert.Equal(AiActionRequestStatus.Failed, reloaded.Status);
            Assert.Equal("Err_ValidationFailed", reloaded.FailureReason);

            var successDataChangeAudits = await verifyDb.McpAuditEntries.CountAsync(e =>
                e.Category == McpAuditCategory.DataChange
                && e.EventType == "PostingReversed"
                && e.ResultStatus == "Success", ct);
            Assert.Equal(0, successDataChangeAudits);
            var executedAudits = await verifyDb.McpAuditEntries.CountAsync(e =>
                e.Category == McpAuditCategory.ApprovalEvent
                && e.EventType == "ApprovalExecuted", ct);
            Assert.Equal(0, executedAudits);
            var failedAudits = await verifyDb.McpAuditEntries.CountAsync(e =>
                e.Category == McpAuditCategory.ApprovalEvent
                && e.EventType == "ApprovalFailed"
                && e.ResultStatus == "Failed", ct);
            Assert.Equal(1, failedAudits);

            Assert.DoesNotContain(engineDb.ChangeTracker.Entries<Posting>(), entry =>
                entry.State != EntityState.Detached
                && (entry.Entity.ReversalForPostingId.HasValue || entry.Entity.ReversedByPostingId.HasValue));
            Assert.DoesNotContain(engineDb.ChangeTracker.Entries<McpAuditEntry>(), entry =>
                entry.State != EntityState.Detached
                && entry.Entity.Category == McpAuditCategory.DataChange
                && entry.Entity.EventType == "PostingReversed");
        }
        finally
        {
            foreach (var path in new[] { dbPath, $"{dbPath}-wal", $"{dbPath}-shm" })
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }

    private sealed class StaticOptionsMonitor : IOptionsMonitor<McpOptions>
    {
        public McpOptions CurrentValue { get; } = new()
        {
            Approval = new McpApprovalOptions
            {
                ClaimStaleMinutes = 10,
                ExecutionTimeoutSeconds = 60,
                MaxExecutionBatchSize = 20
            }
        };
        public McpOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<McpOptions, string?> listener) => null;
    }

    /// <summary>
    /// Wins the claim race against the engine context in the only window SQLite permits:
    /// <see cref="DbTransactionInterceptor.TransactionStarting"/> fires before the reversal
    /// transaction's <c>BEGIN</c> executes — Microsoft.Data.Sqlite acquires the write lock
    /// eagerly at <c>BEGIN</c>, so a competing write inside the begun transaction would deadlock
    /// with <c>database is locked</c>. At transaction-start time the pre-transaction validation
    /// reads are complete (the tracked instances are already materialized), no lock is held yet,
    /// and the competing claim on a separate connection commits cleanly. The in-transaction
    /// re-reads keep serving the stale tracked instances through EF Core's identity map, so the
    /// atomic guarded update of the reversal matches zero rows — exactly the production lost-race
    /// condition.
    /// </summary>
    private sealed class CompetingClaimInterceptor : DbTransactionInterceptor
    {
        private readonly string _connectionString;
        private readonly Guid _postingId;
        private readonly Guid _winnerMarker;
        private bool _fired;

        public CompetingClaimInterceptor(string connectionString, Guid postingId, Guid winnerMarker)
        {
            _connectionString = connectionString;
            _postingId = postingId;
            _winnerMarker = winnerMarker;
        }

        /// <summary>Set once the seeding saves are done — only the reversal transaction may trigger the race.</summary>
        public bool Armed { get; set; }

        public bool CompetingClaimExecuted { get; private set; }
        public string? CompetingClaimError { get; private set; }

        public override InterceptionResult<DbTransaction> TransactionStarting(
            DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result)
        {
            FireOnce();
            return base.TransactionStarting(connection, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result, CancellationToken cancellationToken = default)
        {
            FireOnce();
            return base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
        }

        private void FireOnce()
        {
            if (_fired || !Armed)
            {
                return;
            }
            _fired = true;
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                using var claim = connection.CreateCommand();
                claim.CommandText = "UPDATE \"Postings\" SET \"ReversedByPostingId\" = $marker, \"ReversedByUserId\" = $user, \"ReversedAtUtc\" = $now WHERE \"Id\" = $id COLLATE NOCASE AND \"ReversedByPostingId\" IS NULL";
                claim.Parameters.AddWithValue("$marker", _winnerMarker.ToString());
                claim.Parameters.AddWithValue("$user", OwnerId.ToString());
                claim.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fffffff"));
                claim.Parameters.AddWithValue("$id", _postingId.ToString());
                var rows = claim.ExecuteNonQuery();
                CompetingClaimExecuted = rows == 1;
            }
            catch (Exception ex)
            {
                CompetingClaimError = ex.Message;
                throw;
            }
        }
    }
}
