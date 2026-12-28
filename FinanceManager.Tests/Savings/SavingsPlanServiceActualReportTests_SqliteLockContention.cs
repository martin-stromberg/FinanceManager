using FinanceManager.Application.Exceptions;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Savings;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Savings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Relational SQLite lock-contention tests for <see cref="SavingsPlanService.ReportActualBalanceAsync"/>.
/// Begin contention uses a real external write lock; commit contention is simulated at the provider
/// boundary because another writer cannot acquire the lock after the transaction's own BEGIN IMMEDIATE.
/// </summary>
public sealed class SavingsPlanServiceActualReportTests_SqliteLockContention
{
    private static async Task<Guid> SeedPlanAsync(DbContextOptions<AppDbContext> options, Guid owner, string databasePath, CancellationToken ct)
    {
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync(ct);
        var plan = new SavingsPlan(owner, "Plan", SavingsPlanType.Open, null, null, null);
        db.SavingsPlans.Add(plan);
        await db.SaveChangesAsync(ct);
        return plan.Id;
    }

    private static void DeleteDatabaseFiles(string databasePath)
    {
        foreach (var path in new[] { databasePath, $"{databasePath}-wal", $"{databasePath}-shm" })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    /// A real externally held SQLite write lock blocks the report transaction before any business mutation.
    /// The conflict is retryable and the same context can complete the report after the lock is released.
    /// </summary>
    [Fact]
    public async Task ReportActualBalanceAsync_ShouldThrowRetryableConcurrencyConflict_WhenTransactionBeginIsLocked()
    {
        var ct = TestContext.Current.CancellationToken;
        var databasePath = Path.Combine(Path.GetTempPath(), $"savings-actual-begin-lock-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={databasePath};Pooling=False;Default Timeout=1";
        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;
            var owner = Guid.NewGuid();
            var planId = await SeedPlanAsync(options, owner, databasePath, ct);

            await using var serviceDb = new AppDbContext(options);
            var service = new SavingsPlanService(serviceDb, new PostingAggregateService(serviceDb));
            await using (await SqliteWriteLock.AcquireAsync(databasePath, ct))
            {
                var ex = await Assert.ThrowsAsync<DatabaseConcurrencyConflictException>(() =>
                    service.ReportActualBalanceAsync(planId, owner, 50m, ct));
                Assert.IsType<SqliteException>(ex.InnerException);
                Assert.Equal(0, await serviceDb.Postings.CountAsync(p => p.SavingsPlanId == planId, ct));
            }

            var retryResult = await service.ReportActualBalanceAsync(planId, owner, 50m, ct);
            Assert.Equal(50m, retryResult.DifferenceAmount);
            Assert.Equal(1, await serviceDb.Postings.CountAsync(p => p.SavingsPlanId == planId, ct));
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }

    /// <summary>
    /// Commit-time SQLITE_BUSY is simulated because a competing writer cannot take the database lock after
    /// this transaction's own BEGIN IMMEDIATE. Rollback and tracker restoration must still make the same
    /// operation retryable without a duplicate or partial correction posting.
    /// </summary>
    [Fact]
    public async Task ReportActualBalanceAsync_ShouldThrowRetryableConcurrencyConflict_WhenCommitEncountersLockContention()
    {
        var ct = TestContext.Current.CancellationToken;
        var databasePath = Path.Combine(Path.GetTempPath(), $"savings-actual-commit-lock-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={databasePath};Pooling=False;Default Timeout=1";
        try
        {
            var plainOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;
            var owner = Guid.NewGuid();
            var planId = await SeedPlanAsync(plainOptions, owner, databasePath, ct);

            var commitInterceptor = new SimulatedSqliteBusyCommitInterceptor(commitNumberToFail: 1, sqliteErrorCode: 6);
            var serviceOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .AddInterceptors(commitInterceptor)
                .Options;
            await using var serviceDb = new AppDbContext(serviceOptions);
            var service = new SavingsPlanService(serviceDb, new PostingAggregateService(serviceDb));

            var ex = await Assert.ThrowsAsync<DatabaseConcurrencyConflictException>(() =>
                service.ReportActualBalanceAsync(planId, owner, 50m, ct));

            Assert.True(commitInterceptor.Fired);
            Assert.IsType<SqliteException>(ex.InnerException);
            Assert.Equal(0, await serviceDb.Postings.CountAsync(p => p.SavingsPlanId == planId, ct));

            var retryResult = await service.ReportActualBalanceAsync(planId, owner, 50m, ct);
            Assert.Equal(50m, retryResult.DifferenceAmount);
            var postings = await serviceDb.Postings.Where(p => p.SavingsPlanId == planId).ToListAsync(ct);
            Assert.Single(postings);
            Assert.Equal(SavingsPlanPostingSubType.ActualReport, postings[0].SavingsPlanSubType);
        }
        finally
        {
            DeleteDatabaseFiles(databasePath);
        }
    }
}
