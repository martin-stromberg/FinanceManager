using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Tests.TestHelpers;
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
    /// Covers the unreadable-value evidence of <see cref="AccountReconciliationBaselineService"/>
    /// (F18) and the fail-without-evidence guarantee (F19): corrupt balances, aggregate amounts,
    /// aggregate periods and postings are captured as raw text and never as zero; when the
    /// protocol itself cannot be written, nothing is stored and a retry after removing the
    /// cause succeeds.
    /// </summary>
    public sealed class AccountReconciliationBaselineServiceTests_Unreadable : IDisposable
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
        public AccountReconciliationBaselineServiceTests_Unreadable()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "fm-baseline-unreadable-tests", Guid.NewGuid().ToString());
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

        private AccountReconciliationBaselineService CreateService()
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

        private async Task<(User User, Account Account)> ArrangeDivergingAccountAsync()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 100m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            return (user, account);
        }

        /// <summary>
        /// Verifies F18 for the capture: each corrupt value kind is stored as unreadable evidence
        /// with its raw text; no unreadable value ever appears as zero.
        /// </summary>
        /// <param name="corruptKind">Which value is corrupted: balance, aggregateAmount, aggregatePeriod or posting.</param>
        /// <returns>The result.</returns>
        [Theory]
        [InlineData("balance")]
        [InlineData("aggregateAmount")]
        [InlineData("aggregatePeriod")]
        [InlineData("posting")]
        public async Task EnsureCapturedAsync_ShouldStoreUnreadableEvidence_WhenValueIsCorrupt(string corruptKind)
        {
            var (user, account) = await ArrangeDivergingAccountAsync();
            var ct = TestContext.Current.CancellationToken;

            switch (corruptKind)
            {
                case "balance":
                    ExecuteSql("UPDATE Accounts SET CurrentBalance = 'unlesbar' WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
                    break;
                case "aggregateAmount":
                    ExecuteSql(
                        "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2025-01-01 00:00:00', 'kaputt', '2025-01-02 03:04:05')",
                        ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()));
                    break;
                case "aggregatePeriod":
                    ExecuteSql(
                        "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 'kaputt', '2025-01-01 00:00:00', 100, '2025-01-02 03:04:05')",
                        ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()));
                    break;
                case "posting":
                    ExecuteSql("UPDATE Postings SET Amount = 'kaputt' WHERE AccountId = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
                    break;
            }

            var svc = CreateService();
            var result = await svc.EnsureCapturedAsync(user.Id, ct);

            using var db = _factory.CreateDbContext();
            var entry = await db.AccountReconciliationEntries.SingleAsync(ct);
            var details = await db.AccountReconciliationAggregateEntries.ToListAsync(ct);

            switch (corruptKind)
            {
                case "balance":
                    Assert.Contains(account.Id, result.AccountsWithUnreadableBalance);
                    Assert.Null(entry.PreviousBalance);
                    Assert.Equal("unlesbar", entry.PreviousBalanceRaw);
                    Assert.Equal(100m, entry.NewBalance); // the real target, never zeroed
                    Assert.Null(entry.Difference);
                    break;
                case "aggregateAmount":
                    Assert.Equal(1, entry.UnreadableAggregateCount);
                    var unreadableAmount = Assert.Single(details, d => d.Kind == AggregateDeviationKind.Unreadable);
                    Assert.Null(unreadableAmount.PreviousAmount);
                    Assert.Equal("kaputt", unreadableAmount.RawValue);
                    Assert.Null(unreadableAmount.NewAmount);
                    // the dimension stays occupied: no missing detail for the same dimension
                    Assert.DoesNotContain(details, d => d.Kind == AggregateDeviationKind.Missing
                        && d.DateKind == unreadableAmount.DateKind && d.Period == unreadableAmount.Period && d.PeriodStart == unreadableAmount.PeriodStart);
                    break;
                case "aggregatePeriod":
                    Assert.Equal(1, entry.UnreadableAggregateCount);
                    var unreadablePeriod = Assert.Single(details, d => d.Kind == AggregateDeviationKind.Unreadable);
                    Assert.Null(unreadablePeriod.Period);
                    Assert.Equal("kaputt", unreadablePeriod.RawValue);
                    Assert.Null(unreadablePeriod.NewAmount);
                    break;
                case "posting":
                    Assert.Contains(account.Id, result.AccountsWithoutTarget);
                    Assert.Null(entry.NewBalance);
                    Assert.Null(entry.Difference);
                    Assert.Equal(100m, entry.PreviousBalance);
                    break;
            }

            // invariant of every case: no evidence value is the number zero unless the real value is zero
            Assert.All(details, d =>
            {
                if (d.Kind == AggregateDeviationKind.Unreadable)
                {
                    Assert.Null(d.PreviousAmount);
                    Assert.False(string.IsNullOrEmpty(d.RawValue));
                }
            });
        }

        /// <summary>
        /// Verifies F19 for the capture with a rejecting trigger: the capture fails without storing
        /// anything, the financial data stays untouched and the retry after removing the trigger
        /// succeeds completely.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldFailWithoutEvidence_WhenProtocolIsNotWritable()
        {
            var (user, account) = await ArrangeDivergingAccountAsync();
            var ct = TestContext.Current.CancellationToken;
            ExecuteSql(@"CREATE TRIGGER reject_entry_insert BEFORE INSERT ON AccountReconciliationEntries
                         BEGIN SELECT RAISE(ABORT, 'test-trigger'); END");

            var svc = CreateService();
            await Assert.ThrowsAnyAsync<Exception>(() => svc.EnsureCapturedAsync(user.Id, ct));

            using (var db = _factory.CreateDbContext())
            {
                Assert.Empty(await db.AccountReconciliationEntries.ToListAsync(ct));
                Assert.Empty(await db.AccountReconciliationAggregateEntries.ToListAsync(ct));
                var acc = await db.Accounts.SingleAsync(ct);
                Assert.Equal(100m, acc.CurrentBalance); // untouched
            }

            ExecuteSql("DROP TRIGGER reject_entry_insert");
            var result = await svc.EnsureCapturedAsync(user.Id, ct);
            Assert.Empty(result.AccountsWithUnreadableBalance);

            using var db2 = _factory.CreateDbContext();
            var entry = await db2.AccountReconciliationEntries.SingleAsync(ct);
            Assert.Equal(100m, entry.PreviousBalance);
            Assert.Equal(100m, entry.NewBalance);
        }

        /// <summary>
        /// Verifies F19 for the capture under a permanent write lock: the bounded retry exhausts,
        /// the capture fails without storing anything and the retry after the release succeeds.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task EnsureCapturedAsync_ShouldFailWithoutEvidence_WhenDatabaseRemainsLocked()
        {
            var (user, account) = await ArrangeDivergingAccountAsync();
            var ct = TestContext.Current.CancellationToken;

            // complete the bootstrap first so the lock test hits the capture itself
            var svc = CreateService();
            await svc.EnsureBootstrapAsync(ct);

            await using var writeLock = await SqliteWriteLock.AcquireAsync(_dbPath, ct);
            await Assert.ThrowsAnyAsync<Exception>(() => svc.EnsureCapturedAsync(user.Id, ct));

            using (var db = _factory.CreateDbContext())
            {
                Assert.Empty(await db.AccountReconciliationEntries.ToListAsync(ct));
            }

            await writeLock.DisposeAsync();
            await svc.EnsureCapturedAsync(user.Id, ct);

            using var db2 = _factory.CreateDbContext();
            var entry = await db2.AccountReconciliationEntries.SingleAsync(ct);
            Assert.Equal(account.Id, entry.AccountId);
        }
    }
}
