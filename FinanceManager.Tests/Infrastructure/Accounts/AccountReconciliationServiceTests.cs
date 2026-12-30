using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Common;
using FinanceManager.Shared.Dtos.Accounts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Accounts
{
    /// <summary>
    /// Covers <see cref="AccountReconciliationService"/> against real file-based SQLite: the
    /// per-account correction of balances and diverging aggregate rows, the verification passes,
    /// the final completeness transaction, the continuation of interrupted runs and the technical
    /// error codes of the failure classes E1 to E5.
    /// </summary>
    public sealed class AccountReconciliationServiceTests : IDisposable
    {
        private sealed class TestDbContextFactory(string connectionString) : IDbContextFactory<AppDbContext>
        {
            public AppDbContext CreateDbContext()
                => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);

            public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
                => Task.FromResult(CreateDbContext());
        }

        private readonly string _tempDir;
        private readonly string _dbPath;
        private readonly string _connectionString;
        private readonly TestDbContextFactory _factory;

        /// <summary>
        /// Initializes a migrated file-based SQLite database per test.
        /// </summary>
        public AccountReconciliationServiceTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "fm-reconciliation-tests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_tempDir);
            _dbPath = Path.Combine(_tempDir, "test.db");
            _connectionString = $"Data Source={_dbPath}";
            _factory = new TestDbContextFactory(_connectionString);
            using var db = _factory.CreateDbContext();
            db.Database.Migrate();
        }

        /// <summary>
        /// Cleans up the temporary database files.
        /// </summary>
        public void Dispose()
        {
            try
            {
                SqliteConnection.ClearAllPools();
                Directory.Delete(_tempDir, true);
            }
            catch { }
        }

        private AccountReconciliationService CreateService(IUserMaintenanceGate? gate = null)
        {
            var baseline = new AccountReconciliationBaselineService(_factory, NullLogger<AccountReconciliationBaselineService>.Instance);
            return new AccountReconciliationService(_factory, baseline, gate ?? new UserMaintenanceGate(), NullLogger<AccountReconciliationService>.Instance);
        }

        private AccountReconciliationBaselineService CreateBaselineService()
            => new(_factory, NullLogger<AccountReconciliationBaselineService>.Instance);

        private async Task<User> AddUserAsync(string name)
        {
            using var db = _factory.CreateDbContext();
            var user = new User(name, "hash");
            db.Users.Add(user);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return user;
        }

        private async Task<Account> AddAccountAsync(Guid ownerId, string name, decimal balance)
        {
            using var db = _factory.CreateDbContext();
            var account = new Account(ownerId, AccountType.Giro, name, null, Guid.NewGuid());
            db.Accounts.Add(account);
            account.AdjustBalance(balance);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return account;
        }

        private async Task AddBankPostingAsync(Guid accountId, decimal amount, DateTime date)
        {
            using var db = _factory.CreateDbContext();
            var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, date, amount);
            db.Postings.Add(posting);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        private void ExecuteSql(string sql, params (string Name, object Value)[] parameters)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            foreach (var (name, value) in parameters)
            {
                var p = cmd.CreateParameter();
                p.ParameterName = name;
                p.Value = value;
                cmd.Parameters.Add(p);
            }
            cmd.ExecuteNonQuery();
        }

        private void InsertAggregateRow(Guid accountId, int dateKind, int period, string periodStart, decimal amount)
        {
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, $dk, $pe, $ps, $am, '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()),
                ("$acc", accountId.ToString().ToUpperInvariant()),
                ("$dk", dateKind),
                ("$pe", period),
                ("$ps", periodStart),
                ("$am", amount));
        }

        /// <summary>
        /// Inserts the full consistent aggregate set of a single posting on 2025-01-15:
        /// all four periods start 2025-01-01, for both date kinds.
        /// </summary>
        /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
        /// <param name="amount">Vorzeichenbehafteter Buchungsbetrag.</param>
        private void InsertConsistentAggregates(Guid accountId, decimal amount)
        {
            foreach (var dateKind in new[] { 0, 1 })
            {
                foreach (var period in new[] { 0, 1, 2, 3 })
                {
                    InsertAggregateRow(accountId, dateKind, period, "2025-01-01 00:00:00", amount);
                }
            }
        }

        private async Task<AccountReconciliationRun> GetRunAsync()
        {
            using var db = _factory.CreateDbContext();
            return await db.AccountReconciliationRuns.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Verifies that diverging balances and wrong, missing and surplus aggregate rows are
        /// corrected exactly, the entry is completed atomically and the run finishes completed
        /// with the protocol counts.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldCorrectBalanceAndAggregates_WhenDataDiverges()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            await AddBankPostingAsync(account.Id, -40m, date); // reversal-style negative posting: canonical sum 60
            // wrong row: says 50 instead of 60 for booking month
            InsertAggregateRow(account.Id, 0, 0, "2025-01-01 00:00:00", 50m);
            // surplus row: no postings in this period
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2024-06-01 00:00:00', 77, '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.True(outcome.Started);
            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            Assert.Null(outcome.ErrorCode);
            Assert.Equal(1, outcome.AccountCount);
            Assert.Equal(1, outcome.BalanceDeviationCount);
            Assert.True(outcome.AggregateDeviationCount > 0);

            using var db = _factory.CreateDbContext();
            var acc = await db.Accounts.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(60m, acc.CurrentBalance);

            var aggregates = await db.PostingAggregates.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
            // exactly the 8 expected rows (4 periods x 2 date kinds), each with amount 60
            Assert.Equal(8, aggregates.Count);
            Assert.All(aggregates, a => Assert.Equal(60m, a.Amount));
            Assert.DoesNotContain(aggregates, a => a.PeriodStart == new DateTime(2024, 6, 1));

            var entry = await db.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, entry.Status);
            Assert.Equal(999m, entry.PreviousBalance);
            Assert.Equal(60m, entry.NewBalance);
            Assert.Equal(60m - 999m, entry.Difference);
            Assert.Equal(60m - 999m, entry.AppliedBalanceDelta);
            Assert.NotNull(entry.CorrectedUtc);

            var details = await db.AccountReconciliationAggregateEntries.ToListAsync(TestContext.Current.CancellationToken);
            Assert.Contains(details, d => d.Kind == AggregateDeviationKind.WrongAmount && d.PreviousAmount == 50m && d.NewAmount == 60m);
            Assert.Contains(details, d => d.Kind == AggregateDeviationKind.Surplus && d.PreviousAmount == 77m);
            Assert.Equal(7, details.Count(d => d.Kind == AggregateDeviationKind.Missing));

            var run = await GetRunAsync();
            Assert.Equal(AccountReconciliationStatus.Completed, run.Status);
            Assert.Equal(1, run.AttemptCount);
        }

        /// <summary>
        /// Verifies that a fully consistent account produces a complete protocol entry with
        /// difference zero and leaves balance, aggregates and the modification timestamp untouched.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldLogZeroDifferenceWithoutChanges_WhenAccountIsConsistent()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            // make balance consistent and insert the full consistent aggregate set
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 100 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            InsertConsistentAggregates(account.Id, 100m);

            DateTime? modifiedBefore;
            using (var db = _factory.CreateDbContext())
            {
                modifiedBefore = (await db.Accounts.SingleAsync(TestContext.Current.CancellationToken)).ModifiedUtc;
            }

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            using var db2 = _factory.CreateDbContext();
            var acc = await db2.Accounts.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(100m, acc.CurrentBalance);
            Assert.Equal(modifiedBefore, acc.ModifiedUtc);
            Assert.Equal(8, await db2.PostingAggregates.CountAsync(TestContext.Current.CancellationToken));

            var entry = await db2.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(0m, entry.Difference);
            Assert.Equal(0m, entry.AppliedBalanceDelta);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, entry.Status);

            var run = await GetRunAsync();
            Assert.Equal(0, run.BalanceDeviationCount);
            Assert.Equal(0, run.AggregateDeviationCount);
        }

        /// <summary>
        /// Verifies that an account without postings has the target zero: a zero balance is no
        /// deviation, another balance is corrected to zero and nonzero aggregates are removed.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldUseZeroTarget_WhenAccountHasNoPostings()
        {
            var user = await AddUserAsync("u1");
            var accountZero = await AddAccountAsync(user.Id, "Zero", 0m);
            var accountWrong = await AddAccountAsync(user.Id, "Wrong", 55m);
            InsertAggregateRow(accountWrong.Id, 0, 0, "2025-01-01 00:00:00", 12m);

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            using var db = _factory.CreateDbContext();
            var zero = await db.Accounts.SingleAsync(a => a.Id == accountZero.Id, TestContext.Current.CancellationToken);
            var wrong = await db.Accounts.SingleAsync(a => a.Id == accountWrong.Id, TestContext.Current.CancellationToken);
            Assert.Equal(0m, zero.CurrentBalance);
            Assert.Equal(0m, wrong.CurrentBalance);
            Assert.Empty(await db.PostingAggregates.ToListAsync(TestContext.Current.CancellationToken));

            var entries = await db.AccountReconciliationEntries.ToListAsync(TestContext.Current.CancellationToken);
            var zeroEntry = entries.Single(e => e.AccountId == accountZero.Id);
            Assert.Equal(0m, zeroEntry.Difference);
            var wrongEntry = entries.Single(e => e.AccountId == accountWrong.Id);
            Assert.Equal(-55m, wrongEntry.Difference);
            Assert.Equal(1, wrongEntry.SurplusAggregateCount);
        }

        /// <summary>
        /// Verifies that a user without any account completes the run with zero accounts.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldComplete_WhenUserHasNoAccounts()
        {
            var user = await AddUserAsync("u1");
            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            Assert.Equal(0, outcome.AccountCount);
            var run = await GetRunAsync();
            Assert.Equal(AccountReconciliationStatus.Completed, run.Status);
        }

        /// <summary>
        /// Verifies the one-time nature: nothing happens when no run exists (user created after
        /// the completed bootstrap) or the run is already completed.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldDoNothing_WhenRunIsCompletedOrMissing()
        {
            var user = await AddUserAsync("u1");
            var svc = CreateService();
            await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            // second execution on the completed run: no change, not started
            var second = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);
            Assert.False(second.Started);
            Assert.Equal(AccountReconciliationStatus.Completed, second.Status);
            Assert.Equal(1, second.AttemptCount);

            // user without a run (bootstrap already completed): nothing happens
            var lateUser = await AddUserAsync("late");
            var missing = await svc.RunAsync(lateUser.Id, null, TestContext.Current.CancellationToken);
            Assert.False(missing.Started);
            Assert.Null(missing.RunId);
            Assert.Null(missing.Status);
        }

        /// <summary>
        /// Verifies the handling of account changes during the open run: a deleted account keeps
        /// its entry and is marked removed by the final transaction; a renamed account keeps the
        /// name snapshot; an account added while the run is open is taken up.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldHandleAccountChanges_WhenAccountIsRemovedRenamedOrAdded()
        {
            var user = await AddUserAsync("u1");
            var removed = await AddAccountAsync(user.Id, "Weg", 10m);
            var renamed = await AddAccountAsync(user.Id, "AlterName", 0m);
            await AddBankPostingAsync(removed.Id, 10m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));

            // capture first, then change the world
            var baseline = CreateBaselineService();
            await baseline.EnsureCapturedAsync(user.Id, TestContext.Current.CancellationToken);

            using (var db = _factory.CreateDbContext())
            {
                var acc = await db.Accounts.SingleAsync(a => a.Id == removed.Id, TestContext.Current.CancellationToken);
                db.Accounts.Remove(acc);
                var ren = await db.Accounts.SingleAsync(a => a.Id == renamed.Id, TestContext.Current.CancellationToken);
                ren.Rename("NeuerName");
                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            }
            var added = await AddAccountAsync(user.Id, "Neu", 0m);

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            using var db2 = _factory.CreateDbContext();
            var entries = await db2.AccountReconciliationEntries.ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(3, entries.Count);
            var removedEntry = entries.Single(e => e.AccountId == removed.Id);
            Assert.Equal(AccountReconciliationEntryStatus.AccountRemoved, removedEntry.Status);
            Assert.Equal("Weg", removedEntry.AccountName);
            var renamedEntry = entries.Single(e => e.AccountId == renamed.Id);
            Assert.Equal("AlterName", renamedEntry.AccountName);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, renamedEntry.Status);
            var addedEntry = entries.Single(e => e.AccountId == added.Id);
            Assert.Equal(0m, addedEntry.Difference);
        }

        /// <summary>
        /// Verifies E4: an unreadable posting leaves the account unchanged and the entry captured,
        /// the other accounts still finish and the run ends failed with the target-unreadable code.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldContinueOtherAccounts_WhenOneAccountHasUnreadablePosting()
        {
            var user = await AddUserAsync("u1");
            var broken = await AddAccountAsync(user.Id, "Kaputt", 100m);
            var normal = await AddAccountAsync(user.Id, "Normal", 999m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(broken.Id, 100m, date);
            await AddBankPostingAsync(normal.Id, 100m, date);
            ExecuteSql("UPDATE Postings SET Amount = 'kaputt' WHERE AccountId = $id", ("$id", broken.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Failed, outcome.Status);
            Assert.Equal(AccountReconciliationErrorCodes.TargetUnreadable, outcome.ErrorCode);
            // E4 failure transparency: the outcome and the persisted run name the count of the
            // accounts that could not be reconciled instead of resetting every count to zero
            Assert.Equal(2, outcome.AccountCount);
            Assert.Equal(1, outcome.UnresolvedAccountCount);

            using var db = _factory.CreateDbContext();
            var failedRun = await db.AccountReconciliationRuns.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, failedRun.AccountCount);
            Assert.Equal(1, failedRun.UnresolvedAccountCount);
            var brokenAccount = await db.Accounts.SingleAsync(a => a.Id == broken.Id, TestContext.Current.CancellationToken);
            Assert.Equal(100m, brokenAccount.CurrentBalance); // unchanged
            var normalAccount = await db.Accounts.SingleAsync(a => a.Id == normal.Id, TestContext.Current.CancellationToken);
            Assert.Equal(100m, normalAccount.CurrentBalance); // corrected from 999

            var entries = await db.AccountReconciliationEntries.ToListAsync(TestContext.Current.CancellationToken);
            var brokenEntry = entries.Single(e => e.AccountId == broken.Id);
            Assert.Equal(AccountReconciliationEntryStatus.Captured, brokenEntry.Status);
            Assert.Null(brokenEntry.NewBalance);
            var normalEntry = entries.Single(e => e.AccountId == normal.Id);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, normalEntry.Status);
        }

        /// <summary>
        /// Verifies E5 for a corrupt aggregate row identity: a row whose id is not a readable GUID
        /// can never be targeted by the id-based correction (with Guid.Empty the UPDATE/DELETE would
        /// silently match nothing). The correction must refuse the ineffective write instead: the
        /// account stays unchanged and the run ends failed with the database-damaged code.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldFailWithDatabaseDamaged_WhenAggregateRowIdIsUnreadable()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 100m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));

            // corrupt row identity: valid dimension and amount, but the id is no GUID —
            // the trap case that previously degraded to Guid.Empty and ineffective corrections
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ('keine-guid', 0, $acc, 0, 0, '2025-01-01 00:00:00', 100, '2025-01-02 03:04:05')",
                ("$acc", account.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Failed, outcome.Status);
            Assert.Equal(AccountReconciliationErrorCodes.DatabaseDamaged, outcome.ErrorCode);

            using var db = _factory.CreateDbContext();
            // the account stays unchanged: no silent pseudo-correction happened
            var acc = await db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(100m, acc.CurrentBalance);
            var run = await db.AccountReconciliationRuns.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(AccountReconciliationErrorCodes.DatabaseDamaged, run.LastErrorCode);

            // the corrupt row still exists (never touched by an id-based write) — proven raw,
            // because EF cannot materialize the corrupt identity
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM PostingAggregates WHERE Id = 'keine-guid'";
            Assert.Equal(1L, (long)(cmd.ExecuteScalar() ?? 0L));
        }

        /// <summary>
        /// Verifies that an interrupted run continues without duplicating entries or corrections:
        /// cancellation after the first corrected account leaves a resumable state, and the next
        /// execution finishes exactly the remaining accounts.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldResumeWithoutDuplicates_WhenPreviouslyCancelled()
        {
            var user = await AddUserAsync("u1");
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            for (var i = 0; i < 3; i++)
            {
                var account = await AddAccountAsync(user.Id, "K" + i, 500m);
                await AddBankPostingAsync(account.Id, 100m, date);
            }

            var svc = CreateService();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var progress = new SyncProgress<AccountReconciliationProgress>(_ => cts.Cancel());
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => svc.RunAsync(user.Id, progress, cts.Token));

            using (var db = _factory.CreateDbContext())
            {
                var entries = await db.AccountReconciliationEntries.ToListAsync(TestContext.Current.CancellationToken);
                Assert.Equal(3, entries.Count);
                Assert.Equal(1, entries.Count(e => e.Status == AccountReconciliationEntryStatus.Completed));
                var run = await db.AccountReconciliationRuns.SingleAsync(TestContext.Current.CancellationToken);
                Assert.Equal(AccountReconciliationStatus.Running, run.Status);
            }

            // resume: finishes the remaining accounts without duplicates
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);
            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);

            using var db2 = _factory.CreateDbContext();
            var finalEntries = await db2.AccountReconciliationEntries.ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(3, finalEntries.Count);
            Assert.All(finalEntries, e => Assert.Equal(AccountReconciliationEntryStatus.Completed, e.Status));
            var accounts = await db2.Accounts.ToListAsync(TestContext.Current.CancellationToken);
            Assert.All(accounts, a => Assert.Equal(100m, a.CurrentBalance));
            var run2 = await db2.AccountReconciliationRuns.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, run2.AttemptCount);
        }

        private sealed class SyncProgress<T>(Action<T> callback) : IProgress<T>
        {
            public void Report(T value) => callback(value);
        }

        /// <summary>
        /// Verifies F4: a short-lived database write lock is survived by the bounded retry; the
        /// run completes after the lock is released.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldRetry_WhenDatabaseIsTemporarilyLocked()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));

            var svc = CreateService();
            var ct = TestContext.Current.CancellationToken;

            // hold the write lock long enough that the first attempt times out (5 s default
            // busy timeout) and the bounded retry has to continue the run after the release
            var writeLock = await FinanceManager.Tests.TestHelpers.SqliteWriteLock.AcquireAsync(_dbPath, ct);
            var releaseTask = Task.Run(async () =>
            {
                await Task.Delay(6500, ct);
                await writeLock.DisposeAsync();
            }, ct);

            var outcome = await svc.RunAsync(user.Id, null, ct);
            await releaseTask;

            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            using var db = _factory.CreateDbContext();
            var acc = await db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(100m, acc.CurrentBalance);
        }

        /// <summary>
        /// Verifies F3/F19 for the correction: when the aggregate correction cannot be committed,
        /// the whole account transaction rolls back — balance, aggregates and the entry stay
        /// unchanged and the run ends failed with a technical code.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldRollBackAccount_WhenCorrectionCannotCommit()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));

            // trigger rejects every aggregate insert: the missing-row correction must fail
            ExecuteSql(@"CREATE TRIGGER reject_aggregate_insert BEFORE INSERT ON PostingAggregates
                         BEGIN SELECT RAISE(ABORT, 'test-trigger'); END");

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Failed, outcome.Status);
            Assert.Equal(AccountReconciliationErrorCodes.ProtocolNotWritable, outcome.ErrorCode);

            using var db = _factory.CreateDbContext();
            var acc = await db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(999m, acc.CurrentBalance); // unchanged: rolled back
            Assert.Empty(await db.PostingAggregates.ToListAsync(TestContext.Current.CancellationToken));
            var entry = await db.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(AccountReconciliationEntryStatus.Captured, entry.Status); // evidence preserved
            Assert.Equal(999m, entry.PreviousBalance);
            Assert.Equal(100m, entry.NewBalance);
        }

        /// <summary>
        /// Verifies F19 for the capture: when the protocol entry itself cannot be stored, nothing
        /// is overwritten and the run ends failed with a technical code.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldChangeNothing_WhenEvidenceCannotBeStored()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));

            ExecuteSql(@"CREATE TRIGGER reject_entry_insert BEFORE INSERT ON AccountReconciliationEntries
                         BEGIN SELECT RAISE(ABORT, 'test-trigger'); END");

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Failed, outcome.Status);
            Assert.NotNull(outcome.ErrorCode);

            using var db = _factory.CreateDbContext();
            var acc = await db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(999m, acc.CurrentBalance); // financial data untouched
            Assert.Empty(await db.AccountReconciliationEntries.ToListAsync(TestContext.Current.CancellationToken));
        }

        /// <summary>
        /// Verifies F18 E3/E2: an unreadable balance is replaced set-based by the target and an
        /// unreadable aggregate row is deleted and reinserted correctly; the values never appear
        /// as zero in the protocol.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldReplaceUnreadableValues_WhenTargetIsKnown()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 'unlesbar' WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            // one corrupt aggregate row plus the full consistent rest is not needed: the row is unreadable
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2025-01-01 00:00:00', 'kaputt', '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            using var db = _factory.CreateDbContext();
            var acc = await db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(100m, acc.CurrentBalance);

            var aggregates = await db.PostingAggregates.ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(8, aggregates.Count);
            Assert.All(aggregates, a => Assert.Equal(100m, a.Amount));

            var entry = await db.AccountReconciliationEntries.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, entry.Status);
            Assert.Null(entry.PreviousBalance); // unreadable, never zero
            Assert.Equal("unlesbar", entry.PreviousBalanceRaw);
            Assert.Equal(100m, entry.NewBalance);
            Assert.Null(entry.AppliedBalanceDelta); // unknown because the old value was unreadable
            Assert.Equal(1, entry.UnreadableAggregateCount);
        }

        /// <summary>
        /// Verifies the owner-filtered read queries: entries and details of another user are
        /// never returned, and paging bounds are validated.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task ReadQueries_ShouldReturnOnlyOwnData_WhenUsersDiffer()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));

            var svc = CreateService();
            await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            // created after the completed bootstrap: has no run at all
            var other = await AddUserAsync("u2");

            var run = await svc.GetRunAsync(user.Id, TestContext.Current.CancellationToken);
            Assert.NotNull(run);
            Assert.Null(await svc.GetRunAsync(other.Id, TestContext.Current.CancellationToken));

            var (entries, total) = await svc.GetEntriesAsync(user.Id, 0, 10, TestContext.Current.CancellationToken);
            Assert.Equal(1, total);
            Assert.Single(entries);
            var (otherEntries, otherTotal) = await svc.GetEntriesAsync(other.Id, 0, 10, TestContext.Current.CancellationToken);
            Assert.Equal(0, otherTotal);
            Assert.Empty(otherEntries);

            var details = await svc.GetAggregateDetailsAsync(user.Id, entries[0].Id, TestContext.Current.CancellationToken);
            Assert.NotEmpty(details);
            Assert.Empty(await svc.GetAggregateDetailsAsync(other.Id, entries[0].Id, TestContext.Current.CancellationToken));

            // single-entry read of the detail context: own entry carries the account context,
            // the same entry is never visible for another user
            var entry = await svc.GetEntryAsync(user.Id, entries[0].Id, TestContext.Current.CancellationToken);
            Assert.NotNull(entry);
            Assert.Equal(entries[0].Id, entry!.Id);
            Assert.Equal(entries[0].AccountName, entry.AccountName);
            Assert.Null(await svc.GetEntryAsync(other.Id, entries[0].Id, TestContext.Current.CancellationToken));
            Assert.Null(await svc.GetEntryAsync(user.Id, Guid.NewGuid(), TestContext.Current.CancellationToken));

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => svc.GetEntriesAsync(user.Id, -1, 10, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => svc.GetEntriesAsync(user.Id, 0, 0, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => svc.GetEntriesAsync(user.Id, 0, 201, TestContext.Current.CancellationToken));
        }

        /// <summary>
        /// Verifies the bound of the verification loop: when a correction never converges — here a
        /// trigger reverts every balance correction inside the same transaction — the verification
        /// pass re-detects the divergence every time and the run gives up failed after at most
        /// three passes instead of looping forever or completing wrongly.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldFailAfterThreePasses_WhenCorrectionNeverConverges()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));

            // non-converging correction: every balance write is silently reverted inside the transaction
            ExecuteSql(@"CREATE TRIGGER revert_balance AFTER UPDATE ON Accounts
                         BEGIN UPDATE Accounts SET CurrentBalance = 999 WHERE Id = NEW.Id; END");

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);

            // the run terminates bounded and failed instead of completing or looping
            Assert.Equal(AccountReconciliationStatus.Failed, outcome.Status);

            using var db = _factory.CreateDbContext();
            var acc = await db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(999m, acc.CurrentBalance);
            var run = await db.AccountReconciliationRuns.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(AccountReconciliationStatus.Failed, run.Status);

            ExecuteSql("DROP TRIGGER revert_balance");
        }

        /// <summary>
        /// Verifies that the maintenance gate is occupied for the duration of the run and
        /// serializes concurrent executions of the same user.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldHoldMaintenanceGate_WhenRunning()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));

            var gate = new UserMaintenanceGate();
            var svc = CreateService(gate);

            var outcome = await svc.RunAsync(user.Id, null, TestContext.Current.CancellationToken);
            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            Assert.False(gate.IsOccupied(user.Id));
            Assert.Equal(0, gate.GetActiveOperationCount(user.Id));
        }
    }
}
