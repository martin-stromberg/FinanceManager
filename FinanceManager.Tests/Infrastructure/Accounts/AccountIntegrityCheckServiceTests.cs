using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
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
    /// Covers <see cref="AccountIntegrityCheckService"/> against real file-based SQLite: the
    /// read-only three-level comparison per account, the findings for diverging and unreadable
    /// values and the stability of the fingerprints.
    /// </summary>
    public sealed class AccountIntegrityCheckServiceTests : IDisposable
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
        public AccountIntegrityCheckServiceTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "fm-integrity-check-tests", Guid.NewGuid().ToString());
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

        private AccountIntegrityCheckService CreateService()
            => new(_factory, NullLogger<AccountIntegrityCheckService>.Instance);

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

        private void InsertConsistentAggregates(Guid accountId, decimal amount)
        {
            foreach (var dateKind in new[] { 0, 1 })
            {
                foreach (var period in new[] { 0, 1, 2, 3 })
                {
                    ExecuteSql(
                        "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, $dk, $pe, '2025-01-01 00:00:00', $am, '2025-01-02 03:04:05')",
                        ("$id", Guid.NewGuid().ToString().ToUpperInvariant()),
                        ("$acc", accountId.ToString().ToUpperInvariant()),
                        ("$dk", dateKind),
                        ("$pe", period),
                        ("$am", amount));
                }
            }
        }

        /// <summary>
        /// Verifies that consistent booking paths (posting and reversal) produce no findings.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldReturnNoFindings_WhenBookingPathsAreConsistent()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            await AddBankPostingAsync(account.Id, -40m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 60 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            InsertConsistentAggregates(account.Id, 60m);
            var empty = await AddAccountAsync(user.Id, "Leer", 0m);

            var svc = CreateService();
            var findings = await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken);

            Assert.Empty(findings);
        }

        /// <summary>
        /// Verifies that a diverging balance produces exactly one finding with the correct
        /// difference and that nothing is modified: the check is strictly read-only.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldReportBalanceDivergence_WithoutModifyingData()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 999 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            InsertConsistentAggregates(account.Id, 100m);

            var svc = CreateService();
            var findings = await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken);

            var finding = Assert.Single(findings);
            Assert.Equal(account.Id, finding.AccountId);
            Assert.Equal("Giro", finding.AccountName);
            Assert.Equal(100m - 999m, finding.BalanceDifference);
            Assert.Equal(0, finding.DivergingPeriodCount);
            Assert.False(string.IsNullOrWhiteSpace(finding.Fingerprint));

            // strictly read-only: the divergence is still there, bit for bit
            using var db = _factory.CreateDbContext();
            var acc = await db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal(999m, acc.CurrentBalance);
            Assert.Equal(8, await db.PostingAggregates.CountAsync(TestContext.Current.CancellationToken));

            // identical divergence, identical fingerprint
            var again = await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken);
            Assert.Equal(finding.Fingerprint, Assert.Single(again).Fingerprint);
        }

        /// <summary>
        /// Verifies that diverging, missing and surplus aggregate period values are counted in
        /// the finding and that a changed divergence changes the fingerprint.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldReportPeriodDivergence_WithChangingFingerprint()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 100 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            // one wrong row only: the other seven combinations are missing
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2025-01-01 00:00:00', 50, '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            var findings = await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken);

            var finding = Assert.Single(findings);
            Assert.Equal(0m, finding.BalanceDifference); // balance is consistent
            Assert.Equal(8, finding.DivergingPeriodCount); // 1 wrong + 7 missing

            // changing the divergence changes the fingerprint
            ExecuteSql("UPDATE PostingAggregates SET Amount = 51 WHERE AccountId = $acc", ("$acc", account.Id.ToString().ToUpperInvariant()));
            var changed = await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken);
            Assert.NotEqual(finding.Fingerprint, Assert.Single(changed).Fingerprint);
        }

        /// <summary>
        /// Verifies that unreadable values are reported as findings with a null balance
        /// difference, never as zero.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldReportUnreadableValues_AsFindingWithoutZero()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 'unlesbar' WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            InsertConsistentAggregates(account.Id, 100m);

            var svc = CreateService();
            var findings = await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken);

            var finding = Assert.Single(findings);
            Assert.Null(finding.BalanceDifference);
            Assert.False(string.IsNullOrWhiteSpace(finding.Fingerprint));
        }

        /// <summary>
        /// Verifies that an unreadable aggregate amount counts as a diverging period value.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldCountUnreadableAggregate_AsDivergingPeriod()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 100 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            ExecuteSql(
                "INSERT INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2025-01-01 00:00:00', 'kaputt', '2025-01-02 03:04:05')",
                ("$id", Guid.NewGuid().ToString().ToUpperInvariant()), ("$acc", account.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            var findings = await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken);

            var finding = Assert.Single(findings);
            Assert.True(finding.DivergingPeriodCount >= 1);
        }

        /// <summary>
        /// Verifies the owner filtering: accounts of other users are never part of the result.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldCheckOnlyOwnAccounts_WhenUsersDiffer()
        {
            var user = await AddUserAsync("u1");
            var other = await AddUserAsync("u2");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            await AddBankPostingAsync(account.Id, 100m, new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc));
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 999 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));

            var svc = CreateService();
            Assert.Single(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));
            Assert.Empty(await svc.CheckUserAsync(other.Id, TestContext.Current.CancellationToken));
        }

        /// <summary>
        /// Exactness of the full scan: a direct posting manipulation bypassing the application
        /// after a clean scan must be detected by the next scan without any change-tracking cache.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldDetectDirectPostingManipulation_OnNextScan()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 100 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            InsertConsistentAggregates(account.Id, 100m);

            var svc = CreateService();
            Assert.Empty(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));
            Assert.Empty(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));

            // direct database manipulation of the canonical truth after the clean scan
            ExecuteSql("UPDATE Postings SET Amount = 130 WHERE AccountId = $acc", ("$acc", account.Id.ToString().ToUpperInvariant()));
            var finding = Assert.Single(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));
            Assert.Equal(30m, finding.BalanceDifference);
        }

        /// <summary>
        /// Exactness of the full scan for the aggregate side: a direct manipulation of a
        /// stored aggregate row after a clean scan is detected on the next check.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldDetectDirectAggregateManipulation_OnNextScan()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 100 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            InsertConsistentAggregates(account.Id, 100m);

            var svc = CreateService();
            Assert.Empty(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));

            ExecuteSql("UPDATE PostingAggregates SET Amount = 40 WHERE AccountId = $acc AND DateKind = 0 AND Period = 0", ("$acc", account.Id.ToString().ToUpperInvariant()));
            var finding = Assert.Single(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));
            Assert.Equal(0m, finding.BalanceDifference);
            Assert.True(finding.DivergingPeriodCount > 0);
        }

        /// <summary>
        /// Exactness of the full scan for SQLite REPLACE semantics: overwriting an aggregate row
        /// through INSERT OR REPLACE after a clean scan is detected on the next check. This pins
        /// the absence of trigger/cache dependence for write forms whose rowid replacement is not
        /// equivalent to an UPDATE trigger sequence.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldDetectReplaceAggregateManipulation_OnNextScan()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 100 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            InsertConsistentAggregates(account.Id, 100m);

            var svc = CreateService();
            Assert.Empty(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));

            string rowId;
            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Id FROM PostingAggregates WHERE AccountId = $acc AND DateKind = 0 AND Period = 0";
                var p = cmd.CreateParameter();
                p.ParameterName = "$acc";
                p.Value = account.Id.ToString().ToUpperInvariant();
                cmd.Parameters.Add(p);
                rowId = (string)(await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
            }

            ExecuteSql(
                "INSERT OR REPLACE INTO PostingAggregates (Id, Kind, AccountId, DateKind, Period, PeriodStart, Amount, CreatedUtc) VALUES ($id, 0, $acc, 0, 0, '2025-01-01 00:00:00', 40, '2025-01-02 03:04:05')",
                ("$id", rowId),
                ("$acc", account.Id.ToString().ToUpperInvariant()));

            var finding = Assert.Single(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));
            Assert.Equal(0m, finding.BalanceDifference);
            Assert.True(finding.DivergingPeriodCount > 0);
        }

        /// <summary>
        /// Exactness of the full scan for deletions: removing a posting directly in the
        /// database after a clean scan is detected on the next check.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task CheckAsync_ShouldDetectDirectPostingDeletion_OnNextScan()
        {
            var user = await AddUserAsync("u1");
            var account = await AddAccountAsync(user.Id, "Giro", 0m);
            var date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
            await AddBankPostingAsync(account.Id, 100m, date);
            ExecuteSql("UPDATE Accounts SET CurrentBalance = 100 WHERE Id = $id", ("$id", account.Id.ToString().ToUpperInvariant()));
            InsertConsistentAggregates(account.Id, 100m);

            var svc = CreateService();
            Assert.Empty(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));

            ExecuteSql("DELETE FROM Postings WHERE AccountId = $acc", ("$acc", account.Id.ToString().ToUpperInvariant()));
            var finding = Assert.Single(await svc.CheckUserAsync(user.Id, TestContext.Current.CancellationToken));
            Assert.Equal(-100m, finding.BalanceDifference);
        }
    }
}
