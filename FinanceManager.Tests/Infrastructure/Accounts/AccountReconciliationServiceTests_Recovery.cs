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
    /// Covers F11 of <see cref="AccountReconciliationService"/> against real file-based SQLite:
    /// a concurrent booking is never lost. Variant one books between the capture and the
    /// correction; variant two simulates the classic stale-write of a booking whose account
    /// entity was loaded before the correction and which lands after the correction but before
    /// the verification pass. Both end with balances and aggregates exactly matching the raw
    /// postings while the immutable baseline evidence keeps the original values.
    /// The remaining recovery cases F3, F4 and F6 of the plan are covered in
    /// <see cref="AccountReconciliationServiceTests"/> (rollback on commit failure, retry on a
    /// temporary lock, resume without duplicates) and are not duplicated here.
    /// </summary>
    public sealed class AccountReconciliationServiceTests_Recovery : IDisposable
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
        public AccountReconciliationServiceTests_Recovery()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "fm-reconciliation-recovery-tests", Guid.NewGuid().ToString());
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

        private AccountReconciliationService CreateService()
        {
            var baseline = new AccountReconciliationBaselineService(_factory, NullLogger<AccountReconciliationBaselineService>.Instance);
            return new AccountReconciliationService(_factory, baseline, new UserMaintenanceGate(), NullLogger<AccountReconciliationService>.Instance);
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

        /// <summary>
        /// Simulates a concurrent booking as the posting service would persist it: the posting row
        /// plus the absolute balance write-back the (possibly stale) caller entity produced.
        /// </summary>
        /// <param name="accountId">Eindeutige ID des betroffenen Kontos.</param>
        /// <param name="amount">Vorzeichenbehafteter Buchungsbetrag.</param>
        /// <param name="newBalance">Neuer absoluter Saldo nach der simulierten Buchung.</param>
        /// <param name="date">Buchungs- und Valutadatum der simulierten Buchung.</param>
        private void SimulateBooking(Guid accountId, decimal amount, decimal newBalance, DateTime date)
        {
            using (var db = _factory.CreateDbContext())
            {
                db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null, date, amount));
                db.SaveChanges();
            }
            ExecuteSql("UPDATE Accounts SET CurrentBalance = $balance WHERE Id = $id",
                ("$balance", newBalance), ("$id", accountId.ToString().ToUpperInvariant()));
        }

        private async Task AssertConsistentEndStateAsync(Guid accountId, decimal expected)
        {
            using var db = _factory.CreateDbContext();
            var ct = TestContext.Current.CancellationToken;
            var acc = await db.Accounts.SingleAsync(a => a.Id == accountId, ct);
            Assert.Equal(expected, acc.CurrentBalance);
            var aggregates = await db.PostingAggregates.Where(a => a.AccountId == accountId).ToListAsync(ct);
            Assert.Equal(8, aggregates.Count);
            Assert.All(aggregates, a => Assert.Equal(expected, a.Amount));
        }

        /// <summary>
        /// Verifies F11 variant one: a booking serialized between the capture and the correction
        /// survives; the correction computes its target fresh from the raw postings, so the final
        /// state matches every posting while the immutable evidence keeps the captured values.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldPreserveConcurrentBooking_WhenBookingArrivesBeforeCorrection()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            var ct = TestContext.Current.CancellationToken;

            // capture first: evidence says 999 against target 100
            await CreateBaselineService().EnsureCapturedAsync(user.Id, ct);

            // concurrent booking wins the race before the correction: balance 999 + 50, postings sum 150
            SimulateBooking(account.Id, 50m, 1049m, date);

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, null, ct);

            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            await AssertConsistentEndStateAsync(account.Id, 150m);

            using var db = _factory.CreateDbContext();
            var entry = await db.AccountReconciliationEntries.SingleAsync(ct);
            // immutable evidence: the capture-time values are preserved, not overwritten by the booking
            Assert.Equal(999m, entry.PreviousBalance);
            Assert.Equal(100m, entry.NewBalance);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, entry.Status);
        }

        /// <summary>
        /// Verifies F11 variant two: a booking written with an account entity loaded before the
        /// correction lands after the correction but before the verification pass and overwrites
        /// the corrected balance with the stale value. The verification pass detects the
        /// divergence inside the same run and corrects again — the booking is never lost.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task RunAsync_ShouldPreserveConcurrentBooking_WhenAccountWasLoadedBeforeCorrection()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 999m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            var ct = TestContext.Current.CancellationToken;

            // the stale write: loaded at 999 before the correction, booked +50, written back as 1049
            // after the correction already stored 100 — injected at the progress report, which is
            // raised after the correction commit and before the verification pass.
            var injected = 0;
            var syncProgress = new SyncProgress<AccountReconciliationProgress>(_ =>
            {
                if (Interlocked.Exchange(ref injected, 1) == 0)
                {
                    SimulateBooking(account.Id, 50m, 1049m, date);
                }
            });

            var svc = CreateService();
            var outcome = await svc.RunAsync(user.Id, syncProgress, ct);

            Assert.Equal(AccountReconciliationStatus.Completed, outcome.Status);
            Assert.Equal(1, injected);
            await AssertConsistentEndStateAsync(account.Id, 150m);
        }

        private sealed class SyncProgress<T>(Action<T> callback) : IProgress<T>
        {
            public void Report(T value) => callback(value);
        }
    }
}
