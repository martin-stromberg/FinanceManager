using System.Data.Common;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Exceptions;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Postings;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Postings;

/// <summary>
/// Relational concurrency tests for <see cref="PostingReversalService"/>. File-backed SQLite contexts
/// reproduce two overlapping reversal transactions that both validate the same unreversed state.
/// </summary>
public sealed class PostingReversalServiceTests_Concurrency
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");

    /// <summary>
    /// Two overlapping reversal transactions for the same posting must not both commit competing reversal
    /// groups. The second transaction has already validated the unreversed state before the first commits,
    /// so only an atomic state transition can reject it.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ConcurrentReversalsOfSamePosting_AllowsOnlyOneReversalGroup()
    {
        // Arrange
        var dbPath = Path.Combine(Path.GetTempPath(), $"posting-reversal-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Pooling=False";

        var optionsWithoutInterceptor = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;

        Guid postingId;
        await using (var seedDb = new AppDbContext(optionsWithoutInterceptor))
        {
            await seedDb.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
            await seedDb.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", TestContext.Current.CancellationToken);
            var account = new Account(OwnerId, AccountType.Giro, "Concurrency Account", null, Guid.NewGuid());
            seedDb.Accounts.Add(account);
            var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
                new DateTime(2025, 1, 15), 100m, "Concurrent reversal", null, null, null);
            posting.SetGroup(Guid.NewGuid());
            seedDb.Postings.Add(posting);
            await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);
            postingId = posting.Id;
        }

        var firstWriteEntered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstTransaction = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondValidationDataLoaded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSecondValidation = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var db1Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .AddInterceptors(new GatedFirstPostingWriteInterceptor(firstWriteEntered, releaseFirstTransaction))
            .Options;
        await using var db1 = new AppDbContext(db1Options);
        var secondInterceptor = new SecondValidationDataLoadedInterceptor(secondValidationDataLoaded, releaseSecondValidation);
        var db2Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .AddInterceptors(secondInterceptor)
            .Options;
        await using var db2 = new AppDbContext(db2Options);

        var service1 = CreateService(db1, Mock.Of<IPostingAggregateService>());
        var service2 = CreateService(db2, Mock.Of<IPostingAggregateService>());

        // Act – hold the first transaction immediately before its first write. The second reversal validates
        // the same unreversed state outside its transaction; only then is the first transaction released.
        // EF Core tracking keeps the second context's already-loaded original posting unreversed even when the
        // first transaction commits before the second transaction can enter and re-read the database row.
        var firstTask = CaptureAsync(service1.ReversePostingAsync(postingId, OwnerId, TestContext.Current.CancellationToken));
        await firstWriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        var secondTask = CaptureAsync(service2.ReversePostingAsync(postingId, OwnerId, TestContext.Current.CancellationToken));
        await secondValidationDataLoaded.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        releaseFirstTransaction.TrySetResult(true);

        // Let the first reversal commit while the second reversal is still paused immediately after its
        // stale pre-transaction validation. Then the second transaction starts without SQLite BEGIN serialization.
        var firstOutcome = await firstTask;
        releaseSecondValidation.TrySetResult(true);
        var secondOutcome = await secondTask;
        var outcomes = new[] { firstOutcome, secondOutcome };

        // Assert
        var outcomeDiagnostics = string.Join(" / ", outcomes.Select((outcome, index) => outcome.Error == null
            ? $"reversal {index + 1}: success"
            : $"reversal {index + 1}: {outcome.Error.GetType().Name}: {outcome.Error.Message}\n{outcome.Error.StackTrace}"));
        Assert.True(outcomes.Count(o => o.Error == null) == 1, $"Expected exactly one successful reversal. {outcomeDiagnostics}");
        Assert.True(outcomes.Count(o => o.Error is InvalidOperationException) == 1, $"Expected exactly one concurrency rejection. {outcomeDiagnostics}");

        await using var verifyDb = new AppDbContext(optionsWithoutInterceptor);
        var reversalCount = await verifyDb.Postings.CountAsync(p => p.ReversalForPostingId == postingId, TestContext.Current.CancellationToken);
        Assert.Equal(1, reversalCount);
        foreach (var path in new[] { dbPath, $"{dbPath}-wal", $"{dbPath}-shm" })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    /// A real externally held SQLite write lock blocks the reversal at <c>BEGIN IMMEDIATE</c> after the
    /// pre-transaction validation reads. The failure is retryable, leaves no partial reversal and the same
    /// service context can execute the operation after the lock is released.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldThrowRetryableConcurrencyConflict_WhenTransactionBeginIsLocked()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"posting-reversal-begin-lock-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Pooling=False;Default Timeout=1";
        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;
            Guid postingId;
            await using (var seedDb = new AppDbContext(options))
            {
                await seedDb.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                var account = new Account(OwnerId, AccountType.Giro, "Begin Lock Account", null, Guid.NewGuid());
                seedDb.Accounts.Add(account);
                var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
                    new DateTime(2025, 1, 15), 100m, "Begin lock reversal", null, null, null);
                posting.SetGroup(Guid.NewGuid());
                seedDb.Postings.Add(posting);
                await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);
                postingId = posting.Id;
            }

            await using var serviceDb = new AppDbContext(options);
            var service = CreateService(serviceDb, Mock.Of<IPostingAggregateService>());
            await using (await SqliteWriteLock.AcquireAsync(dbPath, TestContext.Current.CancellationToken))
            {
                var ex = await Assert.ThrowsAsync<DatabaseConcurrencyConflictException>(() =>
                    service.ReversePostingAsync(postingId, OwnerId, TestContext.Current.CancellationToken));
                Assert.IsType<SqliteException>(ex.InnerException);
                Assert.Equal(0, await serviceDb.Postings.CountAsync(p => p.ReversalForPostingId == postingId, TestContext.Current.CancellationToken));
            }

            var retryResult = await service.ReversePostingAsync(postingId, OwnerId, TestContext.Current.CancellationToken);
            Assert.Contains(postingId, retryResult.ReversedPostingIds);
            Assert.Equal(1, await serviceDb.Postings.CountAsync(p => p.ReversalForPostingId == postingId, TestContext.Current.CancellationToken));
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
    /// Commit-time SQLITE_BUSY is simulated because a competing writer cannot take the database lock after
    /// this transaction's own <c>BEGIN IMMEDIATE</c>. The provider-shaped failure proves that rollback and
    /// tracker restoration still make the same operation retryable.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldThrowRetryableConcurrencyConflict_WhenCommitEncountersLockContention()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"posting-reversal-commit-lock-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={dbPath};Pooling=False;Default Timeout=1";
        try
        {
            var plainOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;
            Guid postingId;
            await using (var seedDb = new AppDbContext(plainOptions))
            {
                await seedDb.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                var account = new Account(OwnerId, AccountType.Giro, "Commit Lock Account", null, Guid.NewGuid());
                seedDb.Accounts.Add(account);
                var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
                    new DateTime(2025, 1, 15), 100m, "Commit lock reversal", null, null, null);
                posting.SetGroup(Guid.NewGuid());
                seedDb.Postings.Add(posting);
                await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);
                postingId = posting.Id;
            }

            var commitInterceptor = new SimulatedSqliteBusyCommitInterceptor(commitNumberToFail: 1);
            var serviceOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .AddInterceptors(commitInterceptor)
                .Options;
            await using var serviceDb = new AppDbContext(serviceOptions);
            var service = CreateService(serviceDb, Mock.Of<IPostingAggregateService>());

            var ex = await Assert.ThrowsAsync<DatabaseConcurrencyConflictException>(() =>
                service.ReversePostingAsync(postingId, OwnerId, TestContext.Current.CancellationToken));

            Assert.True(commitInterceptor.Fired);
            Assert.IsType<SqliteException>(ex.InnerException);
            Assert.Equal(0, await serviceDb.Postings.CountAsync(p => p.ReversalForPostingId == postingId, TestContext.Current.CancellationToken));

            var retryResult = await service.ReversePostingAsync(postingId, OwnerId, TestContext.Current.CancellationToken);
            Assert.Contains(postingId, retryResult.ReversedPostingIds);
            Assert.Equal(1, await serviceDb.Postings.CountAsync(p => p.ReversalForPostingId == postingId, TestContext.Current.CancellationToken));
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

    private static PostingReversalService CreateService(AppDbContext context, IPostingAggregateService aggregateService)
    {
        return new PostingReversalService(context, aggregateService, NullLogger<PostingReversalService>.Instance);
    }

    private static async Task<(ReversalResultDto? Result, Exception? Error)> CaptureAsync(Task<ReversalResultDto> task)
    {
        try
        {
            return (await task, null);
        }
        catch (Exception ex)
        {
            return (null, ex);
        }
    }

    private sealed class GatedFirstPostingWriteInterceptor : DbCommandInterceptor
    {
        private readonly TaskCompletionSource<bool> _entered;
        private readonly TaskCompletionSource<bool> _release;
        private int _gateEntered;

        public GatedFirstPostingWriteInterceptor(TaskCompletionSource<bool> entered, TaskCompletionSource<bool> release)
        {
            _entered = entered;
            _release = release;
        }

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (ShouldGate(command))
            {
                _entered.TrySetResult(true);
                await _release.Task.WaitAsync(cancellationToken);
            }

            return await base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (ShouldGate(command))
            {
                _entered.TrySetResult(true);
                await _release.Task.WaitAsync(cancellationToken);
            }

            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        private bool ShouldGate(DbCommand command)
        {
            return IsPostingWrite(command) && Interlocked.Exchange(ref _gateEntered, 1) == 0;
        }

        private static bool IsPostingWrite(DbCommand command)
        {
            var commandText = command.CommandText;
            return commandText.Contains("\"Postings\"", StringComparison.OrdinalIgnoreCase)
                && (commandText.Contains("INSERT", StringComparison.OrdinalIgnoreCase)
                    || commandText.Contains("UPDATE", StringComparison.OrdinalIgnoreCase));
        }
    }

    private sealed class SecondValidationDataLoadedInterceptor : DbCommandInterceptor
    {
        private readonly TaskCompletionSource<bool> _validationDataLoaded;
        private readonly TaskCompletionSource<bool> _releaseValidation;
        private int _ownerQueriesObserved;

        public SecondValidationDataLoadedInterceptor(
            TaskCompletionSource<bool> validationDataLoaded,
            TaskCompletionSource<bool> releaseValidation)
        {
            _validationDataLoaded = validationDataLoaded;
            _releaseValidation = releaseValidation;
        }

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default)
        {
            var reader = await base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
            await SignalValidationDataLoaded(command, cancellationToken);
            return reader;
        }

        private async Task SignalValidationDataLoaded(DbCommand command, CancellationToken cancellationToken)
        {
            if (command.Transaction != null
                || !command.CommandText.Contains("SELECT", StringComparison.OrdinalIgnoreCase)
                || !command.CommandText.Contains("FROM \"Accounts\"", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // The simple bank posting has one account-owner lookup in the ownership precheck and one in
            // CanReverseAsync. After the second lookup all validation data has been read outside the transaction.
            if (Interlocked.Increment(ref _ownerQueriesObserved) == 2)
            {
                _validationDataLoaded.TrySetResult(true);
                await _releaseValidation.Task.WaitAsync(cancellationToken);
            }
        }
    }
}
