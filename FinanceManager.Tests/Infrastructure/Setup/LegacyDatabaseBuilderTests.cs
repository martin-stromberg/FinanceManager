using FinanceManager.Infrastructure.Setup;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;

namespace FinanceManager.Tests.Infrastructure.Setup;

/// <summary>
/// Verifies the <see cref="LegacyDatabaseBuilder"/>: the built file is at the migration state
/// before the reconciliation feature, carries no EF migration bookkeeping, contains the
/// synthetic content with the deliberately wrong balance and is recognized as a legacy database
/// by the recovery detection.
/// </summary>
public sealed class LegacyDatabaseBuilderTests
{
    private static async Task<long> ScalarLongAsync(string path, string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    /// <summary>
    /// Builds the legacy database and verifies schema state, content and legacy detection.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task BuildAsync_ShouldCreateRecognizableLegacyDatabase_WhenCalled()
    {
        var dir = Path.Combine(Path.GetTempPath(), "fm-legacybuilder", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "legacy.db");
            var content = await LegacyDatabaseBuilder.BuildAsync(path, TestContext.Current.CancellationToken);

            Assert.True(File.Exists(path));

            // No EF migration bookkeeping: this is what makes the file a legacy database.
            Assert.Equal(0L, await ScalarLongAsync(path,
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='__EFMigrationsHistory'"));
            Assert.Equal(0L, await ScalarLongAsync(path,
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='__EFMigrationsLock'"));

            // The reconciliation tables belong to a later migration and must not exist.
            Assert.Equal(0L, await ScalarLongAsync(path,
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='AccountReconciliationBootstraps'"));

            // A table of the target migration state proves the migration ran far enough.
            Assert.True(await ScalarLongAsync(path,
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Accounts'") > 0);

            // Synthetic content: one user, one account with a wrong balance, three postings.
            Assert.Equal(1L, await ScalarLongAsync(path, "SELECT COUNT(*) FROM AspNetUsers"));
            Assert.Equal(1L, await ScalarLongAsync(path, "SELECT COUNT(*) FROM Accounts"));
            Assert.Equal(3L, await ScalarLongAsync(path, "SELECT COUNT(*) FROM Postings"));
            Assert.NotEqual(content.PostingSum, content.WrongBalance);
            Assert.Equal(content.WrongBalance, await ScalarDecimalAsync(path, "SELECT CurrentBalance FROM Accounts"));

            // The recovery detection must recognize the file as a legacy database.
            Assert.True(LegacySqliteDatabaseRecovery.IsLegacyDatabase(path));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    private static async Task<decimal> ScalarDecimalAsync(string path, string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var raw = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        // SQLite stores decimal values as TEXT in this schema.
        return decimal.Parse(Convert.ToString(raw, System.Globalization.CultureInfo.InvariantCulture)!, System.Globalization.CultureInfo.InvariantCulture);
    }
}
