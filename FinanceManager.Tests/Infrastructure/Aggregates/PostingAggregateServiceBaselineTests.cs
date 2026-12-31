using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Aggregates;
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

namespace FinanceManager.Tests.Infrastructure.Aggregates
{
    /// <summary>
    /// Covers the baseline integration of <see cref="PostingAggregateService.RebuildForUserAsync"/>
    /// (F12, F18, F19): the rebuild captures the original values before touching anything, refuses
    /// every change when the evidence cannot be stored, replaces unreadable values and joins a
    /// caller transaction without blocking itself.
    /// </summary>
    public sealed class PostingAggregateServiceBaselineTests : IDisposable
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
        public PostingAggregateServiceBaselineTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "fm-rebuild-baseline-tests", Guid.NewGuid().ToString());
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

        private static readonly Action<int, int> NoProgress = (_, _) => { };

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

        /// <summary>
        /// Creates the aggregate service over a caller-owned shared context. This is the direct
        /// construction fallback, not the productive wiring: productively the context-factory
        /// baseline service is injected into the rebuild and the restore. The fallback keeps these
        /// tests on the shared-connection capture path, which additionally covers joining an
        /// already open caller transaction; the productive factory wiring is covered by the
        /// completeness regression tests in AccountBaselineCaptureCompletenessTests.
        /// </summary>
        /// <param name="sharedDb">Vom Aufrufer verwalteter gemeinsamer Datenbankkontext.</param>
        /// <returns>Den über dem gemeinsamen Kontext erzeugten Aggregatservice.</returns>
        private PostingAggregateService CreateService(AppDbContext sharedDb)
            => new(sharedDb);

        private AccountReconciliationService CreateReconciliationService()
        {
            var baseline = new AccountReconciliationBaselineService(_factory, NullLogger<AccountReconciliationBaselineService>.Instance);
            return new AccountReconciliationService(_factory, baseline, new UserMaintenanceGate(), NullLogger<AccountReconciliationService>.Instance);
        }

        /// <summary>
        /// Verifies F12 before the first run: the rebuild itself captures the original values
        /// first — the protocol evidence shows the pre-rebuild balance, not the rebuilt one —
        /// and only then corrects balances and aggregates.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RebuildForUserAsync_ShouldCaptureBaselineFirst_WhenRunIsOpen()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            var ct = TestContext.Current.CancellationToken;

            using (var sharedDb = _factory.CreateDbContext())
            {
                await CreateService(sharedDb).RebuildForUserAsync(user.Id, NoProgress, ct);
            }

            using var db = _factory.CreateDbContext();
            // the rebuild corrected balance and aggregates
            var acc = await db.Accounts.SingleAsync(ct);
            Assert.Equal(100m, acc.CurrentBalance);
            var aggregates = await db.PostingAggregates.ToListAsync(ct);
            Assert.Equal(8, aggregates.Count);
            Assert.All(aggregates, a => Assert.Equal(100m, a.Amount));

            // the immutable evidence was captured before the first change: it shows 999, not 100
            var entry = await db.AccountReconciliationEntries.SingleAsync(ct);
            Assert.Equal(999m, entry.PreviousBalance);
            Assert.Equal(100m, entry.NewBalance);
            Assert.Equal(AccountReconciliationEntryStatus.Captured, entry.Status);
        }

        /// <summary>
        /// Verifies F12/F19: when the evidence cannot be stored, the rebuild aborts before deleting
        /// or changing anything and the repetition after removing the cause succeeds.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RebuildForUserAsync_ShouldChangeNothing_WhenEvidenceCannotBeStored()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            // pre-existing wrong aggregate row must survive the refused rebuild bit for bit
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2025-01-01 00:00:00', 50, '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()));
            ExecuteSql(@"CREATE TRIGGER reject_entry_insert BEFORE INSERT ON AccountReconciliationEntries
                         BEGIN SELECT RAISE(ABORT, 'test-trigger'); END");
            var ct = TestContext.Current.CancellationToken;

            using (var sharedDb = _factory.CreateDbContext())
            {
                await Assert.ThrowsAnyAsync<Exception>(() => CreateService(sharedDb).RebuildForUserAsync(user.Id, NoProgress, ct));
            }

            using (var db = _factory.CreateDbContext())
            {
                var acc = await db.Accounts.SingleAsync(ct);
                Assert.Equal(999m, acc.CurrentBalance); // unchanged
                var aggregates = await db.PostingAggregates.ToListAsync(ct);
                Assert.Single(aggregates); // the wrong row survived: nothing was deleted
                Assert.Equal(50m, aggregates[0].Amount);
                Assert.Empty(await db.AccountReconciliationEntries.ToListAsync(ct));
            }

            // after removing the cause the same rebuild succeeds completely
            ExecuteSql("DROP TRIGGER reject_entry_insert");
            using (var sharedDb = _factory.CreateDbContext())
            {
                await CreateService(sharedDb).RebuildForUserAsync(user.Id, NoProgress, ct);
            }

            using var db2 = _factory.CreateDbContext();
            Assert.Equal(100m, (await db2.Accounts.SingleAsync(ct)).CurrentBalance);
            Assert.Equal(8, await db2.PostingAggregates.CountAsync(ct));
            Assert.Single(await db2.AccountReconciliationEntries.ToListAsync(ct));
        }

        /// <summary>
        /// Verifies F18 for the rebuild: a corrupt aggregate row is replaced by the correct set
        /// (E2/E3) while an account whose posting is unreadable stays completely untouched (E4)
        /// and is excluded from the deletion as well.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RebuildForUserAsync_ShouldSucceed_WhenValuesAreUnreadable()
        {
            var user = await AddUserAsync("u1");
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            var good = await AddAccountAsync(user.Id, "Gut", 999m);
            await AddBankPostingAsync(good.Id, 100m, date);
            var broken = await AddAccountAsync(user.Id, "Kaputt", 42m);
            await AddBankPostingAsync(broken.Id, 42m, date);
            var ct = TestContext.Current.CancellationToken;

            // corrupt aggregate row on the good account, corrupt posting on the broken account
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2025-01-01 00:00:00', 'kaputt', '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", good.Id.ToString().ToUpperInvariant()));
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2024-06-01 00:00:00', 77, '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", broken.Id.ToString().ToUpperInvariant()));
            ExecuteSql("UPDATE Postings SET Amount = 'kaputt' WHERE AccountId = $id", ("$id", broken.Id.ToString().ToUpperInvariant()));

            using (var sharedDb = _factory.CreateDbContext())
            {
                await CreateService(sharedDb).RebuildForUserAsync(user.Id, NoProgress, ct);
            }

            using var db = _factory.CreateDbContext();
            // good account: rebuilt exactly, corrupt row replaced, no zero phantom values
            var goodAggregates = await db.PostingAggregates.Where(a => a.AccountId == good.Id).ToListAsync(ct);
            Assert.Equal(8, goodAggregates.Count);
            Assert.All(goodAggregates, a => Assert.Equal(100m, a.Amount));
            Assert.Equal(100m, (await db.Accounts.SingleAsync(a => a.Id == good.Id, ct)).CurrentBalance);

            // broken account (E4): completely untouched, even its wrong aggregate row survived
            var brokenAggregates = await db.PostingAggregates.Where(a => a.AccountId == broken.Id).ToListAsync(ct);
            Assert.Single(brokenAggregates);
            Assert.Equal(77m, brokenAggregates[0].Amount);
            Assert.Equal(42m, (await db.Accounts.SingleAsync(a => a.Id == broken.Id, ct)).CurrentBalance);

            // the evidence documents both accounts
            var entries = await db.AccountReconciliationEntries.ToListAsync(ct);
            var brokenEntry = entries.Single(e => e.AccountId == broken.Id);
            Assert.Null(brokenEntry.NewBalance); // target not computable, never zero
        }

        /// <summary>
        /// Regression coverage of the productive ordering behind F18/L3: the capture already ran in an
        /// earlier pass (the one-time reconciliation captured and failed the targetless account), so the
        /// rebuild-time capture returns no freshly captured accounts. The destructive-read exclusion of
        /// the targetless account must survive exactly this ordering; otherwise the rebuild deletes
        /// every aggregate row of the user and then fails reading the corrupt posting, leaving even the
        /// consistent accounts without any aggregate rows.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RebuildForUserAsync_ShouldStillExcludeTargetlessAccounts_WhenCaptureRanEarlier()
        {
            var user = await AddUserAsync("u1");
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            var good = await AddAccountAsync(user.Id, "Gut", 100m);
            await AddBankPostingAsync(good.Id, 100m, date);
            var broken = await AddAccountAsync(user.Id, "Kaputt", 42m);
            await AddBankPostingAsync(broken.Id, 42m, date);
            var ct = TestContext.Current.CancellationToken;

            ExecuteSql("UPDATE Postings SET Amount = 'kaputt' WHERE AccountId = $id", ("$id", broken.Id.ToString().ToUpperInvariant()));

            // the earlier pass: capture evidences the targetless account long before the rebuild starts
            var baseline = new AccountReconciliationBaselineService(_factory, NullLogger<AccountReconciliationBaselineService>.Instance);
            var firstCapture = await baseline.EnsureCapturedAsync(user.Id, ct);
            Assert.Contains(broken.Id, firstCapture.AccountsWithoutTarget);

            // the rebuild-time capture reports no freshly captured account anymore; the exclusion must
            // nevertheless survive, so the corrupt posting is never read destructively.
            var secondCapture = await baseline.EnsureCapturedAsync(user.Id, ct);
            Assert.Contains(broken.Id, secondCapture.AccountsWithoutTarget);

            using (var sharedDb = _factory.CreateDbContext())
            {
                await CreateService(sharedDb).RebuildForUserAsync(user.Id, NoProgress, ct);
            }

            using var db = _factory.CreateDbContext();
            Assert.Equal(8, await db.PostingAggregates.CountAsync(a => a.AccountId == good.Id, ct));
            Assert.Equal(100m, (await db.Accounts.SingleAsync(a => a.Id == good.Id, ct)).CurrentBalance);
            Assert.Equal(42m, (await db.Accounts.SingleAsync(a => a.Id == broken.Id, ct)).CurrentBalance);
        }

        /// <summary>
        /// Regression coverage of the review finding behind E3/F18: the capture of the unreadable
        /// balance ran in an earlier pass (separate call, as after a restart), so the rebuild-time
        /// capture reports no freshly captured account. The persistent protocol evidence must still
        /// reach the rebuild: without it the rebuild deletes the aggregate rows first and then fails
        /// reading the corrupt balance text during the EF materialization — a repeating abort after
        /// the destructive step. The rebuild must instead replace the balance set-based with the
        /// target and finish completely.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RebuildForUserAsync_ShouldRepairUnreadableBalance_WhenCaptureRanEarlier()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 100m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            var ct = TestContext.Current.CancellationToken;

            ExecuteSql("UPDATE Accounts SET CurrentBalance = 'unlesbar' WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));

            // the earlier pass: the capture evidences the unreadable balance, then the process ends
            // before any repair — the corrupt text stays stored (separate call, as after a restart)
            var baseline = new AccountReconciliationBaselineService(_factory, NullLogger<AccountReconciliationBaselineService>.Instance);
            var firstCapture = await baseline.EnsureCapturedAsync(user.Id, ct);
            Assert.Contains(account.Id, firstCapture.AccountsWithUnreadableBalance);

            // the later capture of the rebuild reports no freshly captured account; the persistent
            // protocol evidence must still carry the unreadable balance into the result
            var secondCapture = await baseline.EnsureCapturedAsync(user.Id, ct);
            Assert.Contains(account.Id, secondCapture.AccountsWithUnreadableBalance);

            using (var sharedDb = _factory.CreateDbContext())
            {
                await CreateService(sharedDb).RebuildForUserAsync(user.Id, NoProgress, ct);
            }

            using var db = _factory.CreateDbContext();
            // repaired: the set-based replacement ran before the materialization, no abort after the delete
            Assert.Equal(100m, (await db.Accounts.SingleAsync(ct)).CurrentBalance);
            Assert.Equal(8, await db.PostingAggregates.CountAsync(ct));
        }

        /// <summary>
        /// Verifies that the rebuild joins an already open caller transaction on the same context
        /// instead of blocking itself against it: with the capture already stored the rebuild runs
        /// inside the caller transaction and commits with it.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RebuildForUserAsync_ShouldJoinTransaction_WhenCallerHasOne()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            var ct = TestContext.Current.CancellationToken;

            // capture first outside any transaction (the productive ordering: capture, then rebuild)
            var baseline = new AccountReconciliationBaselineService(_factory, NullLogger<AccountReconciliationBaselineService>.Instance);
            await baseline.EnsureCapturedAsync(user.Id, ct);

            using (var sharedDb = _factory.CreateDbContext())
            {
                await using var tx = await sharedDb.Database.BeginTransactionAsync(ct);
                await CreateService(sharedDb).RebuildForUserAsync(user.Id, NoProgress, ct);
                await tx.CommitAsync(ct);
            }

            using var db = _factory.CreateDbContext();
            Assert.Equal(100m, (await db.Accounts.SingleAsync(ct)).CurrentBalance);
            Assert.Equal(8, await db.PostingAggregates.CountAsync(ct));
        }

        /// <summary>
        /// Verifies F12 end to end: the correction fails after the capture, the user then runs the
        /// rebuild, and the next reconciliation still logs the original pre-failure values because
        /// the immutable evidence was never overwritten.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldLogOriginalBalance_WhenRebuildRanAfterFailure()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            var ct = TestContext.Current.CancellationToken;

            // first run fails: the aggregate correction cannot be committed
            ExecuteSql(@"CREATE TRIGGER reject_aggregate_insert BEFORE INSERT ON PostingAggregates
                         BEGIN SELECT RAISE(ABORT, 'test-trigger'); END");
            var svc = CreateReconciliationService();
            var failed = await svc.RunAsync(user.Id, null, ct);
            Assert.Equal(AccountReconciliationStatus.Failed, failed.Status);
            ExecuteSql("DROP TRIGGER reject_aggregate_insert");

            // the user reacts with a rebuild: it preserves the evidence and repairs the data
            using (var sharedDb = _factory.CreateDbContext())
            {
                await CreateService(sharedDb).RebuildForUserAsync(user.Id, NoProgress, ct);
            }

            // next start repeats the run: it completes and the protocol still shows the original values
            var outcome = await svc.RunAsync(user.Id, null, ct);
            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);

            using var db = _factory.CreateDbContext();
            var entry = await db.AccountReconciliationEntries.SingleAsync(ct);
            Assert.Equal(999m, entry.PreviousBalance); // original value before the failure, not the rebuilt one
            Assert.Equal(100m, entry.NewBalance);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, entry.Status);
            Assert.Equal(100m, (await db.Accounts.SingleAsync(ct)).CurrentBalance);
        }
    }
}
