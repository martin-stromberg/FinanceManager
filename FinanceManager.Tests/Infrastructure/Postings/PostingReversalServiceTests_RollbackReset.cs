using System.Data.Common;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Portfolio;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Postings;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Postings;

/// <summary>
/// Relational regression test of the exception-safe rollback/change-tracker reset of
/// <see cref="PostingReversalService"/>: when the reversal fails mid-transaction with an already
/// cancelled caller token — exactly what the MCP execution timeout produces — the database rollback
/// must still run to completion and the shared scoped change tracker must be reset reliably, so a
/// later non-cancelled <c>SaveChangesAsync</c> of the same scope (the engine's failure-state save)
/// persists neither reversal postings nor reversal markings of the rolled-back operation.
/// </summary>
public sealed class PostingReversalServiceTests_RollbackReset
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");

    /// <summary>
    /// A reversal aborted mid-transaction with a cancelled caller token must leave no pending
    /// fachliche mutations in the shared context: the non-cancelled save after the failure writes
    /// nothing — no reversal postings, no reversal markings on the originals, no reversal draft.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_AbortedWithCancelledToken_SubsequentSavePersistsNoPartialReversal()
    {
        // Arrange – file-backed SQLite shared by the seed/verification contexts and the service context
        var dbPath = Path.Combine(Path.GetTempPath(), $"posting-reversal-reset-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Pooling=False";
        try
        {
            var plainOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;

            Guid postingId;
            await using (var seedDb = new AppDbContext(plainOptions))
            {
                await seedDb.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                await seedDb.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", TestContext.Current.CancellationToken);
                var account = new Account(OwnerId, AccountType.Giro, "Reset Account", null, Guid.NewGuid());
                seedDb.Accounts.Add(account);
                var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
                    new DateTime(2025, 1, 15), 100m, "Reset target", null, null, null);
                posting.SetGroup(Guid.NewGuid());
                seedDb.Postings.Add(posting);
                await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);
                postingId = posting.Id;
            }

            // The timeout interceptor: immediately before the first reversal INSERT executes, the
            // caller token is cancelled (the MCP execution timeout) and the command fails. At this
            // point the originals are already claimed in memory (Modified) and the reversal postings
            // are pending inserts (Added) — exactly the state that must never survive the failure.
            using var timeoutCts = new CancellationTokenSource();
            var interceptor = new TimeoutOnFirstReversalInsertInterceptor(timeoutCts);
            var serviceOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .AddInterceptors(interceptor)
                .Options;
            await using var serviceDb = new AppDbContext(serviceOptions);
            var service = new PostingReversalService(serviceDb, Mock.Of<IPostingAggregateService>(),
                NullLogger<PostingReversalService>.Instance);

            // Act – the reversal fails inside its transaction with the caller token already cancelled.
            interceptor.Armed = true;
            var failure = await Record.ExceptionAsync(() =>
                service.ReversePostingAsync(postingId, OwnerId, timeoutCts.Token));

            Assert.NotNull(failure);
            Assert.True(interceptor.Fired, "The test setup must actually abort the first reversal insert.");

            // The engine's failure-state save runs with a fresh, non-cancelled token on the same
            // shared scoped context — a correct rollback/reset leaves nothing to persist here.
            await serviceDb.SaveChangesAsync(CancellationToken.None);

            // Assert
            await using var verifyDb = new AppDbContext(plainOptions);
            var ct = TestContext.Current.CancellationToken;

            // No reversal posting of the failed operation may have been persisted.
            var reversalCount = await verifyDb.Postings.CountAsync(p => p.ReversalForPostingId != null, ct);
            Assert.Equal(0, reversalCount);

            // The original posting must not carry any reversal marking of the rolled-back operation.
            var original = await verifyDb.Postings.AsNoTracking().FirstAsync(p => p.Id == postingId, ct);
            Assert.Null(original.ReversedByPostingId);
            Assert.Null(original.ReversedByUserId);
            Assert.Null(original.ReversedAtUtc);

            // No reversal statement draft of the failed operation may exist.
            var draftCount = await verifyDb.StatementDrafts.CountAsync(d => d.OriginalFileName.StartsWith("REVERSAL_"), ct);
            Assert.Equal(0, draftCount);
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
    /// A cache invalidation failure at the transactional boundary must remain inside the reversal
    /// transaction: the failed operation may neither commit a database reversal nor leave reversal
    /// mutations in the shared tracker while the caller observes a failure.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_CacheInvalidationFailsAtTransactionalBoundary_PersistsNoSuccessfulReversalWithFailureState()
    {
        // Arrange – file-backed SQLite shared by the seed/verification contexts and the service context
        var dbPath = Path.Combine(Path.GetTempPath(), $"posting-reversal-cache-boundary-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Pooling=False";
        try
        {
            var plainOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;

            Guid bankPostingId;
            Guid securityPostingId;
            await using (var seedDb = new AppDbContext(plainOptions))
            {
                await seedDb.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                await seedDb.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", TestContext.Current.CancellationToken);

                var account = new Account(OwnerId, AccountType.Giro, "Boundary Account", null, Guid.NewGuid());
                var security = new Security(OwnerId, "Boundary Security", "BOUNDARY1", null, null, "EUR", null);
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

            var serviceOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;
            await using var serviceDb = new AppDbContext(serviceOptions);
            var portfolioCache = new Mock<IPortfolioAnalysisReportCacheService>();
            portfolioCache.Setup(c => c.InvalidateCacheAsync(OwnerId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Simulated cache invalidation failure"));
            var service = new PostingReversalService(serviceDb, Mock.Of<IPostingAggregateService>(),
                NullLogger<PostingReversalService>.Instance, portfolioCache.Object);

            // Act
            var failure = await Record.ExceptionAsync(() =>
                service.ReversePostingAsync(securityPostingId, OwnerId, TestContext.Current.CancellationToken));

            Assert.NotNull(failure);
            portfolioCache.Verify(c => c.InvalidateCacheAsync(OwnerId, It.IsAny<CancellationToken>()), Times.Once);

            // The enclosing unit of work may save its failure state with a fresh token on the same context.
            await serviceDb.SaveChangesAsync(CancellationToken.None);

            // Assert – because the cache invalidation belongs to the transactional reversal unit,
            // its failure must roll back the complete reversal instead of committing a successful
            // database reversal that is reported as a failure.
            await using var verifyDb = new AppDbContext(plainOptions);
            var ct = TestContext.Current.CancellationToken;
            var reversalCount = await verifyDb.Postings.CountAsync(p => p.ReversalForPostingId != null, ct);
            Assert.Equal(0, reversalCount);

            var originals = await verifyDb.Postings.AsNoTracking()
                .Where(p => p.Id == bankPostingId || p.Id == securityPostingId)
                .ToListAsync(ct);
            Assert.Equal(2, originals.Count);
            Assert.All(originals, posting =>
            {
                Assert.Null(posting.ReversedByPostingId);
                Assert.Null(posting.ReversedByUserId);
                Assert.Null(posting.ReversedAtUtc);
            });

            var draftCount = await verifyDb.StatementDrafts.CountAsync(d => d.OriginalFileName.StartsWith("REVERSAL_"), ct);
            Assert.Equal(0, draftCount);

            // The shared tracker must agree with the rolled-back database state: neither pending
            // reversal inserts nor in-memory reversal markings may survive the failed operation.
            Assert.DoesNotContain(serviceDb.ChangeTracker.Entries<Posting>(), entry =>
                entry.State != Microsoft.EntityFrameworkCore.EntityState.Detached
                && entry.Entity.ReversalForPostingId.HasValue);
            Assert.DoesNotContain(serviceDb.ChangeTracker.Entries<Posting>(), entry =>
                entry.State != Microsoft.EntityFrameworkCore.EntityState.Detached
                && entry.Entity.ReversedByPostingId.HasValue);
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
    /// Simulates the MCP execution timeout inside the reversal transaction: when the first reversal
    /// INSERT into the Postings table is about to execute, the caller cancellation token is cancelled
    /// and the command fails — the failing operation continues its catch path with an already
    /// cancelled token, exactly like the production timeout path of the queue execution.
    /// </summary>
    private sealed class TimeoutOnFirstReversalInsertInterceptor : DbCommandInterceptor
    {
        private readonly CancellationTokenSource _timeoutCts;
        private int _fired;

        public TimeoutOnFirstReversalInsertInterceptor(CancellationTokenSource timeoutCts)
        {
            _timeoutCts = timeoutCts;
        }

        /// <summary>Set once the seeding saves are done — only the reversal inserts may trigger the timeout.</summary>
        public bool Armed { get; set; }

        public bool Fired => _fired != 0;

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            ThrowOnFirstReversalInsert(command);
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            ThrowOnFirstReversalInsert(command);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> NonQueryExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        {
            ThrowOnFirstReversalInsert(command);
            return base.NonQueryExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            ThrowOnFirstReversalInsert(command);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<object> ScalarExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
        {
            ThrowOnFirstReversalInsert(command);
            return base.ScalarExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
            CancellationToken cancellationToken = default)
        {
            ThrowOnFirstReversalInsert(command);
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }

        private void ThrowOnFirstReversalInsert(DbCommand command)
        {
            if (!Armed
                || command.Transaction == null
                || !command.CommandText.Contains("INSERT", StringComparison.OrdinalIgnoreCase)
                || !command.CommandText.Contains("\"Postings\"", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Interlocked.Exchange(ref _fired, 1) != 0)
            {
                return;
            }

            // The execution timeout strikes first; the command then fails inside the transaction.
            _timeoutCts.Cancel();
            throw new InvalidOperationException("Simulated execution timeout during the reversal transaction");
        }
    }
}
