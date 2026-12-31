using FinanceManager.Application.Aggregates;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Savings;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Savings;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using System.Data.Common;

/// <summary>
/// Covers <see cref="SavingsPlanService.ReportActualBalanceAsync"/> ("Istmeldung"): it books the
/// difference between the reported balance and the current accumulated amount as a marked
/// correction posting with no account movement, only for plans without linked accounts.
/// </summary>
public sealed class SavingsPlanServiceActualReportTests
{
    private static (SavingsPlanService sut, AppDbContext db, SqliteConnection conn) Create()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var sut = new SavingsPlanService(db, new PostingAggregateService(db));
        return (sut, db, conn);
    }

    private static SavingsPlan AddPlan(AppDbContext db, Guid owner, string name)
    {
        var plan = new SavingsPlan(owner, name, SavingsPlanType.Open, null, null, null);
        db.SavingsPlans.Add(plan);
        return plan;
    }

    /// <summary>The report books the difference and the marker identifies it as a correction without account movement.</summary>
    [Fact]
    public async Task ReportActualBalanceAsync_CreatesMarkedDifferencePostingWithoutAccount()
    {
        var (sut, db, conn) = Create();
        var owner = Guid.NewGuid();
        var plan = AddPlan(db, owner, "Klamotten");
        var existing = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, plan.Id, null, DateTime.Today.AddDays(-10), -25.30m, null, null, null, null);
        db.Postings.Add(existing);
        await db.SaveChangesAsync(CancellationToken.None);

        var result = await sut.ReportActualBalanceAsync(plan.Id, owner, 50m, CancellationToken.None);

        Assert.Equal(75.30m, result.DifferenceAmount);
        Assert.Equal(50m, result.AccumulatedAmount);
        var posting = await db.Postings.SingleAsync(p => p.Id == result.PostingId, TestContext.Current.CancellationToken);
        Assert.Equal(PostingKind.SavingsPlan, posting.Kind);
        Assert.Equal(SavingsPlanPostingSubType.ActualReport, posting.SavingsPlanSubType);
        Assert.Null(posting.AccountId);
        Assert.Equal(plan.Id, posting.SavingsPlanId);
        conn.Dispose();
    }

    /// <summary>After the report the plan's accumulated amount equals the reported balance.</summary>
    [Fact]
    public async Task ReportActualBalanceAsync_AccumulatedMatchesReportedBalance()
    {
        var (sut, db, conn) = Create();
        var owner = Guid.NewGuid();
        var plan = AddPlan(db, owner, "Plan");
        var existing = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, plan.Id, null, DateTime.Today.AddDays(-10), 100m, null, null, null, null);
        db.Postings.Add(existing);
        await db.SaveChangesAsync(CancellationToken.None);

        await sut.ReportActualBalanceAsync(plan.Id, owner, 80m, CancellationToken.None);

        var dto = await sut.GetAsync(plan.Id, owner, CancellationToken.None);
        Assert.NotNull(dto);
        Assert.Equal(80m, dto!.CurrentAmount);
        conn.Dispose();
    }

    /// <summary>
    /// Two concurrent reports with the same target balance must recompute the correction inside the serialized
    /// mutation: the first report corrects the opening balance to the target and the second report observes a
    /// remaining difference of zero instead of duplicating the first correction.
    /// </summary>
    [Fact]
    public async Task ReportActualBalanceAsync_ShouldRecomputeDifferenceAfterConcurrentReport_WhenSameTargetIsReportedTwice()
    {
        var ct = TestContext.Current.CancellationToken;
        var databasePath = Path.Combine(Path.GetTempPath(), $"fm-savings-actual-race-{Guid.NewGuid():N}.db");
        // Busy timeout deliberately matches the production default of 30 seconds: the test asserts the
        // serialization guarantee (the second report waits at BEGIN IMMEDIATE and only then computes its
        // difference), not timeout behavior. A one-second budget made the overlap depend on sub-second
        // thread-pool scheduling and failed on saturated CI runners without any product defect.
        var connectionString = $"Data Source={databasePath};Pooling=False;Default Timeout=30";
        try
        {
            var owner = Guid.NewGuid();
            Guid planId;
            var setupOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;
            await using (var setupDb = new AppDbContext(setupOptions))
            {
                await setupDb.Database.EnsureCreatedAsync(ct);
                await setupDb.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", ct);
                var plan = AddPlan(setupDb, owner, "Plan");
                setupDb.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, plan.Id, null, DateTime.Today.AddDays(-10), 100m, null, null, null, null));
                await setupDb.SaveChangesAsync(ct);
                planId = plan.Id;
            }

            var firstAggregateEntered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseFirstReport = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var secondAccumulatedReadObserved = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseSecondAccumulatedRead = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var secondTransactionStarting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            var firstOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;
            var secondOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .AddInterceptors(
                    new PreTransactionAccumulatedReadInterceptor(secondAccumulatedReadObserved, releaseSecondAccumulatedRead),
                    new TransactionStartingSignalInterceptor(secondTransactionStarting))
                .Options;
            await using var firstDb = new AppDbContext(firstOptions);
            await using var secondDb = new AppDbContext(secondOptions);
            var firstAggregates = new BlockingFirstUpsertPostingAggregateService(firstDb, firstAggregateEntered, releaseFirstReport);
            var firstSut = new SavingsPlanService(firstDb, firstAggregates);
            var secondSut = new SavingsPlanService(secondDb, new PostingAggregateService(secondDb));

            var firstTask = firstSut.ReportActualBalanceAsync(planId, owner, 80m, CancellationToken.None);
            await firstAggregateEntered.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);

            var secondTask = Task.Run(
                () => secondSut.ReportActualBalanceAsync(planId, owner, 80m, CancellationToken.None),
                CancellationToken.None);
            // Before the fix the second report reads the stale accumulated amount outside its transaction and is
            // paused by the interceptor. After the fix there is no pre-transaction accumulated read: the second
            // report reaches the start of SQLite's immediate write transaction while the first transaction is still
            // open. Requiring that signal makes the overlap deterministic instead of timing-dependent.
            var secondCoordinationSignal = await Task.WhenAny(secondAccumulatedReadObserved.Task, secondTransactionStarting.Task)
                .WaitAsync(TimeSpan.FromSeconds(10), ct);
            Assert.Same(secondTransactionStarting.Task, secondCoordinationSignal);

            releaseFirstReport.TrySetResult(true);
            var firstResult = await firstTask;
            releaseSecondAccumulatedRead.TrySetResult(true);
            var secondResult = await secondTask;

            Assert.Equal(-20m, firstResult.DifferenceAmount);
            Assert.Equal(0m, secondResult.DifferenceAmount);
            Assert.Equal(80m, secondResult.AccumulatedAmount);

            await using var verifyDb = new AppDbContext(setupOptions);
            var corrections = await verifyDb.Postings.AsNoTracking()
                .Where(p => p.SavingsPlanId == planId && p.SavingsPlanSubType == SavingsPlanPostingSubType.ActualReport)
                .OrderBy(p => p.CreatedUtc)
                .ToListAsync(ct);
            Assert.Equal(2, corrections.Count);
            Assert.Equal(-20m, corrections.Sum(p => p.Amount));
            var totalAmount = await verifyDb.Postings.AsNoTracking()
                .Where(p => p.SavingsPlanId == planId && p.Kind == PostingKind.SavingsPlan)
                .SumAsync(p => p.Amount, ct);
            Assert.Equal(80m, totalAmount);
        }
        finally
        {
            foreach (var path in new[] { databasePath, databasePath + "-wal", databasePath + "-shm" })
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }

    /// <summary>A downward correction creates a negative posting.</summary>
    [Fact]
    public async Task ReportActualBalanceAsync_BelowAccumulated_CreatesNegativePosting()
    {
        var (sut, db, conn) = Create();
        var owner = Guid.NewGuid();
        var plan = AddPlan(db, owner, "Plan");
        var existing = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, plan.Id, null, DateTime.Today.AddDays(-10), 100m, null, null, null, null);
        db.Postings.Add(existing);
        await db.SaveChangesAsync(CancellationToken.None);

        var result = await sut.ReportActualBalanceAsync(plan.Id, owner, 60m, CancellationToken.None);

        Assert.Equal(-40m, result.DifferenceAmount);
        conn.Dispose();
    }

    /// <summary>Posting and aggregate rows are persisted together for a successful report.</summary>
    [Fact]
    public async Task ReportActualBalanceAsync_ShouldPersistPostingAndAggregateInSingleCommittedUnit_WhenReportIsValid()
    {
        var (sut, db, conn) = Create();
        var owner = Guid.NewGuid();
        var plan = AddPlan(db, owner, "Plan");
        await db.SaveChangesAsync(CancellationToken.None);

        var result = await sut.ReportActualBalanceAsync(plan.Id, owner, 50m, CancellationToken.None);

        var postingCount = await db.Postings.CountAsync(p => p.Id == result.PostingId, TestContext.Current.CancellationToken);
        var aggregates = await db.PostingAggregates
            .Where(a => a.Kind == PostingKind.SavingsPlan && a.SavingsPlanId == plan.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, postingCount);
        Assert.Equal(8, aggregates.Count);
        Assert.All(aggregates, agg => Assert.Equal(50m, agg.Amount));
        conn.Dispose();
    }

    /// <summary>
    /// When aggregate maintenance fails, the rollback removes the operation's pending posting while
    /// caller-owned entities that were already tracked before the operation remain tracked and saveable.
    /// </summary>
    [Fact]
    public async Task ReportActualBalanceAsync_ShouldRollBackPostingAndAggregate_WhenAggregateMaintenanceFails()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var sut = new SavingsPlanService(db, new ThrowingPostingAggregateService(db));
        var owner = Guid.NewGuid();
        var plan = AddPlan(db, owner, "Plan");
        var callerOwnedContact = new Contact(owner, "Ausgangskontakt", ContactType.Organization, null);
        db.Contacts.Add(callerOwnedContact);
        await db.SaveChangesAsync(CancellationToken.None);

        callerOwnedContact.Rename("Aufruferänderung");
        Assert.Equal(EntityState.Modified, db.Entry(callerOwnedContact).State);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.ReportActualBalanceAsync(plan.Id, owner, 50m, CancellationToken.None));

        var contactEntry = db.Entry(callerOwnedContact);
        Assert.NotEqual(EntityState.Detached, contactEntry.State);
        Assert.DoesNotContain(db.ChangeTracker.Entries<Posting>(), entry => entry.Entity.SavingsPlanId == plan.Id);
        Assert.DoesNotContain(db.ChangeTracker.Entries<PostingAggregate>(), entry => entry.Entity.SavingsPlanId == plan.Id);

        // The enclosing unit of work may save its own pending state after the failure; this save
        // must not persist either the rolled-back correction posting or partial aggregate rows.
        await db.SaveChangesAsync(CancellationToken.None);

        var postingCount = await db.Postings.CountAsync(p => p.SavingsPlanId == plan.Id, TestContext.Current.CancellationToken);
        var aggregateCount = await db.PostingAggregates.CountAsync(a => a.SavingsPlanId == plan.Id, TestContext.Current.CancellationToken);
        Assert.Equal(0, postingCount);
        Assert.Equal(0, aggregateCount);

        var persistedContactName = await db.Contacts.AsNoTracking()
            .Where(c => c.Id == callerOwnedContact.Id)
            .Select(c => c.Name)
            .SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Aufruferänderung", persistedContactName);
        conn.Dispose();
    }

    /// <summary>
    /// When rolling back the failed report itself fails, the original aggregate failure must remain the surfaced exception.
    /// </summary>
    [Fact]
    public async Task ReportActualBalanceAsync_ShouldRethrowOriginalException_WhenRollbackFails()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .AddInterceptors(new ThrowingRollbackInterceptor())
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var logger = new CapturingLogger<SavingsPlanService>();
        var sut = new SavingsPlanService(db, new ThrowingPostingAggregateService(db), logger);
        var owner = Guid.NewGuid();
        var plan = AddPlan(db, owner, "Plan");
        await db.SaveChangesAsync(CancellationToken.None);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.ReportActualBalanceAsync(plan.Id, owner, 50m, CancellationToken.None));

        Assert.Equal("Controlled aggregate failure", ex.Message);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Error
            && entry.FormattedMessage.Contains("Rollback of the actual-balance report failed", StringComparison.Ordinal));
        conn.Dispose();
    }

    private sealed class BlockingFirstUpsertPostingAggregateService : IPostingAggregateService
    {
        private readonly PostingAggregateService _inner;
        private readonly TaskCompletionSource<bool> _entered;
        private readonly TaskCompletionSource<bool> _release;
        private int _upsertObserved;

        public BlockingFirstUpsertPostingAggregateService(
            AppDbContext db,
            TaskCompletionSource<bool> entered,
            TaskCompletionSource<bool> release)
        {
            _inner = new PostingAggregateService(db);
            _entered = entered;
            _release = release;
        }

        public async Task UpsertForPostingAsync(Posting posting, CancellationToken ct)
        {
            if (Interlocked.Exchange(ref _upsertObserved, 1) == 0)
            {
                _entered.TrySetResult(true);
                await _release.Task.WaitAsync(ct);
            }

            await _inner.UpsertForPostingAsync(posting, ct);
        }

        public Task ApplyAmountDeltaAsync(Posting posting, decimal amountDelta, CancellationToken ct)
            => _inner.ApplyAmountDeltaAsync(posting, amountDelta, ct);

        public Task RebuildForUserAsync(Guid userId, Action<int, int> progressCallback, CancellationToken ct)
            => _inner.RebuildForUserAsync(userId, progressCallback, ct);
    }

    private sealed class PreTransactionAccumulatedReadInterceptor : DbCommandInterceptor
    {
        private readonly TaskCompletionSource<bool> _observed;
        private readonly TaskCompletionSource<bool> _release;
        private int _gateObserved;

        public PreTransactionAccumulatedReadInterceptor(
            TaskCompletionSource<bool> observed,
            TaskCompletionSource<bool> release)
        {
            _observed = observed;
            _release = release;
        }

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default)
        {
            var reader = await base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
            if (command.Transaction == null
                && command.CommandText.Contains("FROM \"Postings\"", StringComparison.OrdinalIgnoreCase)
                && command.CommandText.Contains("SavingsPlanId", StringComparison.OrdinalIgnoreCase)
                && Interlocked.Exchange(ref _gateObserved, 1) == 0)
            {
                _observed.TrySetResult(true);
                await _release.Task.WaitAsync(cancellationToken);
            }

            return reader;
        }
    }

    private sealed class TransactionStartingSignalInterceptor : DbTransactionInterceptor
    {
        private readonly TaskCompletionSource<bool> _transactionStarting;

        public TransactionStartingSignalInterceptor(TaskCompletionSource<bool> transactionStarting)
        {
            _transactionStarting = transactionStarting;
        }

        public override InterceptionResult<DbTransaction> TransactionStarting(
            DbConnection connection,
            TransactionStartingEventData eventData,
            InterceptionResult<DbTransaction> result)
        {
            _transactionStarting.TrySetResult(true);
            return base.TransactionStarting(connection, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection,
            TransactionStartingEventData eventData,
            InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default)
        {
            _transactionStarting.TrySetResult(true);
            return base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
        }
    }

    private sealed class ThrowingRollbackInterceptor : DbTransactionInterceptor
    {
        public override ValueTask<InterceptionResult> TransactionRollingBackAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new InvalidOperationException("Controlled rollback failure");
        }
    }

    private sealed class ThrowingPostingAggregateService : IPostingAggregateService
    {
        private readonly AppDbContext _db;

        public ThrowingPostingAggregateService(AppDbContext db)
        {
            _db = db;
        }

        public Task UpsertForPostingAsync(Posting posting, CancellationToken ct)
        {
            var partialAggregate = new PostingAggregate(
                posting.Kind,
                null,
                null,
                posting.SavingsPlanId,
                null,
                new DateTime(posting.BookingDate.Year, posting.BookingDate.Month, 1),
                AggregatePeriod.Month,
                null,
                AggregateDateKind.Booking);
            partialAggregate.Add(posting.Amount);
            _db.PostingAggregates.Add(partialAggregate);
            throw new InvalidOperationException("Controlled aggregate failure");
        }

        public Task ApplyAmountDeltaAsync(Posting posting, decimal amountDelta, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            throw new InvalidOperationException("Controlled aggregate failure");
        }

        public Task RebuildForUserAsync(Guid userId, Action<int, int> progressCallback, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            throw new NotSupportedException();
        }
    }

    /// <summary>Reports are rejected for plans with linked accounts - the balance is the single truth there.</summary>
    [Fact]
    public async Task ReportActualBalanceAsync_LinkedPlan_ThrowsInvalidOperationException()
    {
        var (sut, db, conn) = Create();
        var owner = Guid.NewGuid();
        var plan = AddPlan(db, owner, "Plan");
        var account = new Account(owner, AccountType.Savings, "Vertragskonto", null, Guid.NewGuid());
        db.Accounts.Add(account);
        db.SavingsPlanAccountLinks.Add(new SavingsPlanAccountLink(plan.Id, account.Id, owner));
        await db.SaveChangesAsync(CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.ReportActualBalanceAsync(plan.Id, owner, 100m, CancellationToken.None));
        Assert.Empty(db.Postings);
        conn.Dispose();
    }

    /// <summary>Unknown or foreign plans are rejected.</summary>
    [Fact]
    public async Task ReportActualBalanceAsync_UnknownPlan_ThrowsArgumentException()
    {
        var (sut, db, conn) = Create();
        var owner = Guid.NewGuid();

        await Assert.ThrowsAsync<ArgumentException>(
            () => sut.ReportActualBalanceAsync(Guid.NewGuid(), owner, 100m, CancellationToken.None));
        conn.Dispose();
    }
}
