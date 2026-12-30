using FinanceManager.Domain.Accounts;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Migrations
{
    /// <summary>
    /// Guards the <c>AddAccountReconciliation</c> migration: it seeds exactly one open bootstrap marker,
    /// never touches balances or aggregates, contains no hand-written SQL and its seed cannot be
    /// accidentally reset by later model changes.
    /// </summary>
    public sealed class AccountReconciliationMigrationTests
    {
        private static string CreateTempDir()
        {
            var dir = Path.Combine(Path.GetTempPath(), "fm-migtests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>
        /// Verifies that migrating an empty database seeds exactly one open bootstrap marker.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task Migration_ShouldSeedOpenBootstrap_WhenUpgradingEmptyDatabase()
        {
            var temp = CreateTempDir();
            try
            {
                var path = Path.Combine(temp, "app.db");
                var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options;
                await using (var db = new AppDbContext(options))
                {
                    await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
                }

                long count;
                string? completed;
                using (var conn = new SqliteConnection($"Data Source={path}"))
                {
                    await conn.OpenAsync(TestContext.Current.CancellationToken);
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT COUNT(*), MAX(CompletedUtc) FROM AccountReconciliationBootstraps";
                    using var reader = await cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken);
                    Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
                    count = reader.GetInt64(0);
                    completed = reader.IsDBNull(1) ? null : reader.GetString(1);
                }
                Assert.Equal(1, count);
                Assert.Null(completed);
            }
            finally { try { Directory.Delete(temp, true); } catch { } }
        }

        /// <summary>
        /// Verifies that a database already migrated up to the previous migration receives the marker
        /// when the remaining migration is applied, and that existing accounts are untouched.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task Migration_ShouldSeedOpenBootstrap_WhenUpgradingFromPreviousMigration()
        {
            var temp = CreateTempDir();
            try
            {
                var path = Path.Combine(temp, "app.db");
                var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options;

                const string previousMigration = "20261212225705_AddStatementDraftEntryContactManual";
                await using (var db = new AppDbContext(options))
                {
                    await db.GetService<IMigrator>()
                        .MigrateAsync(previousMigration, TestContext.Current.CancellationToken);
                }

                // no reconciliation tables before the new migration
                using (var conn = new SqliteConnection($"Data Source={path}"))
                {
                    await conn.OpenAsync(TestContext.Current.CancellationToken);
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='AccountReconciliationBootstraps'";
                    Assert.Equal(0L, (long)(await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken))!);
                }

                await using (var db = new AppDbContext(options))
                {
                    await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
                }

                using (var conn = new SqliteConnection($"Data Source={path}"))
                {
                    await conn.OpenAsync(TestContext.Current.CancellationToken);
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT COUNT(*) FROM AccountReconciliationBootstraps WHERE Id = 1 AND CompletedUtc IS NULL AND RunCount = 0";
                    Assert.Equal(1L, (long)(await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken))!);
                }
            }
            finally { try { Directory.Delete(temp, true); } catch { } }
        }

        /// <summary>
        /// Verifies that the generated migration contains no raw SQL operations.
        /// </summary>
        [Fact]
        public void Migration_ShouldContainNoRawSql_WhenGenerated()
        {
            var migration = new _20261228233706_AddAccountReconciliation();
            Assert.DoesNotContain(migration.UpOperations, op => op is SqlOperation);
            Assert.DoesNotContain(migration.DownOperations, op => op is SqlOperation);
        }

        /// <summary>
        /// Verifies that the generated migration does not touch balances or aggregates:
        /// no alter/update operation targets the Accounts or PostingAggregates tables.
        /// </summary>
        [Fact]
        public void Migration_ShouldNotTouchBalancesOrAggregates_WhenGenerated()
        {
            var migration = new _20261228233706_AddAccountReconciliation();
            var forbidden = new[] { "Accounts", "PostingAggregates", "Postings" };
            foreach (var op in migration.UpOperations)
            {
                if (op is AlterTableOperation alter)
                {
                    Assert.DoesNotContain(alter.Name, forbidden);
                }
                if (op is UpdateDataOperation update)
                {
                    Assert.DoesNotContain(update.Table, forbidden);
                }
                if (op is DeleteDataOperation delete)
                {
                    Assert.DoesNotContain(delete.Table, forbidden);
                }
                if (op is InsertDataOperation insert)
                {
                    Assert.DoesNotContain(insert.Table, forbidden);
                }
            }
        }

        /// <summary>
        /// Verifies that the model seed of the bootstrap marker is exactly the open marker
        /// (Id 1, null completion, zero runs), protecting against an accidental reset through
        /// a later seed change, which EF would turn into an UpdateData operation.
        /// </summary>
        [Fact]
        public void Model_ShouldKeepBootstrapSeedUnchanged()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            using var db = new AppDbContext(options);
            var designModel = db.GetService<Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>().Model;
            var entityType = designModel.FindEntityType(typeof(AccountReconciliationBootstrap));
            Assert.NotNull(entityType);
            var seed = entityType.GetSeedData().ToList();
            Assert.Single(seed);
            var row = seed[0];
            Assert.Equal(AccountReconciliationBootstrap.SingletonId, (int)row[nameof(AccountReconciliationBootstrap.Id)]!);
            Assert.Null(row[nameof(AccountReconciliationBootstrap.CompletedUtc)]);
            Assert.Equal(0, (int)row[nameof(AccountReconciliationBootstrap.RunCount)]!);
        }
    }
}
