using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Setup;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Covers preservation of user import/analysis settings across the historical SQLite
/// <c>FixUserImportSplitSettings</c> table rebuild.
/// </summary>
public sealed class UserImportSettingsRebuildGuardTests
{
    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "fmtests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void Exec(string path, string sql)
    {
        using var conn = new SqliteConnection($"Data Source={path}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static string ScalarString(string path, string sql)
    {
        using var conn = new SqliteConnection($"Data Source={path}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToString(cmd.ExecuteScalar()) ?? string.Empty;
    }

    /// <summary>
    /// A pending rebuild migration must capture the runtime-patched settings, and the restore must
    /// write them back after the destructive table rebuild reset them to defaults.
    /// </summary>
    [Fact]
    public void CaptureAndRestore_PreservesNonDefaultUserSettings()
    {
        var temp = CreateTempDir();
        try
        {
            var path = Path.Combine(temp, "app.db");
            Exec(path, """
                CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
                CREATE TABLE AspNetUsers (
                    Id TEXT PRIMARY KEY,
                    UserName TEXT NOT NULL,
                    ImportSplitMode INTEGER NOT NULL DEFAULT 2,
                    ImportMaxEntriesPerDraft INTEGER NOT NULL DEFAULT 250,
                    ImportMinEntriesPerDraft INTEGER NOT NULL DEFAULT 8,
                    ImportMonthlySplitThreshold INTEGER,
                    BenchmarkSecurityId TEXT NULL,
                    RiskFreeRate TEXT NOT NULL DEFAULT '0.0',
                    ShowSharpeRatio INTEGER NOT NULL DEFAULT 0,
                    SymbolAttachmentId TEXT NULL,
                    MassImportDialogPolicy INTEGER NOT NULL DEFAULT 1,
                    KnownContactAutoCreateEnabled INTEGER NOT NULL DEFAULT 1
                );
                INSERT INTO AspNetUsers (Id, UserName, ImportSplitMode, ImportMaxEntriesPerDraft, ImportMinEntriesPerDraft, ImportMonthlySplitThreshold, RiskFreeRate, ShowSharpeRatio, MassImportDialogPolicy, KnownContactAutoCreateEnabled)
                VALUES ('u1', 'alice', 1, 99, 7, 42, '0.025', 1, 2, 0);
                """);

            UserImportSettingsSnapshot? snapshot;
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options;
            using (var db = new AppDbContext(options))
            {
                snapshot = UserImportSettingsRebuildGuard.CaptureIfRebuildPending(db, NullLogger.Instance);
            }

            Assert.NotNull(snapshot);
            Assert.Equal(10, snapshot!.Columns.Count);
            Assert.Single(snapshot.Rows);

            // Simulate the published rebuild: base identity columns survive, patched settings reset to defaults.
            Exec(path, """
                DROP TABLE AspNetUsers;
                CREATE TABLE AspNetUsers (
                    Id TEXT PRIMARY KEY,
                    UserName TEXT NOT NULL,
                    ImportSplitMode INTEGER NOT NULL DEFAULT 2,
                    ImportMaxEntriesPerDraft INTEGER NOT NULL DEFAULT 250,
                    ImportMinEntriesPerDraft INTEGER NOT NULL DEFAULT 8,
                    ImportMonthlySplitThreshold INTEGER,
                    BenchmarkSecurityId TEXT NULL,
                    RiskFreeRate TEXT NOT NULL DEFAULT '0.0',
                    ShowSharpeRatio INTEGER NOT NULL DEFAULT 0,
                    SymbolAttachmentId TEXT NULL,
                    MassImportDialogPolicy INTEGER NOT NULL DEFAULT 1,
                    KnownContactAutoCreateEnabled INTEGER NOT NULL DEFAULT 1
                );
                INSERT INTO AspNetUsers (Id, UserName) VALUES ('u1', 'alice');
                UPDATE AspNetUsers SET ImportMonthlySplitThreshold = ImportMaxEntriesPerDraft;
                """);

            using (var db = new AppDbContext(options))
            {
                UserImportSettingsRebuildGuard.RestoreAfterMigration(snapshot, db, NullLogger.Instance);
            }

            Assert.Equal("1", ScalarString(path, "SELECT ImportSplitMode FROM AspNetUsers WHERE Id='u1'"));
            Assert.Equal("99", ScalarString(path, "SELECT ImportMaxEntriesPerDraft FROM AspNetUsers WHERE Id='u1'"));
            Assert.Equal("7", ScalarString(path, "SELECT ImportMinEntriesPerDraft FROM AspNetUsers WHERE Id='u1'"));
            Assert.Equal("42", ScalarString(path, "SELECT ImportMonthlySplitThreshold FROM AspNetUsers WHERE Id='u1'"));
            Assert.Equal("0.025", ScalarString(path, "SELECT RiskFreeRate FROM AspNetUsers WHERE Id='u1'"));
            Assert.Equal("1", ScalarString(path, "SELECT ShowSharpeRatio FROM AspNetUsers WHERE Id='u1'"));
            Assert.Equal("2", ScalarString(path, "SELECT MassImportDialogPolicy FROM AspNetUsers WHERE Id='u1'"));
            Assert.Equal("0", ScalarString(path, "SELECT KnownContactAutoCreateEnabled FROM AspNetUsers WHERE Id='u1'"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// No snapshot must be captured when the rebuild migration is already present in the migrations history.
    /// </summary>
    [Fact]
    public void CaptureIfRebuildPending_ReturnsNullWhenMigrationAlreadyApplied()
    {
        var temp = CreateTempDir();
        try
        {
            var path = Path.Combine(temp, "app.db");
            Exec(path, """
                CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
                INSERT INTO __EFMigrationsHistory VALUES ('20251028190000_FixUserImportSplitSettings', '10.0.0');
                CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, ImportSplitMode INTEGER NOT NULL DEFAULT 2);
                INSERT INTO AspNetUsers VALUES ('u1', 1);
                """);

            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options;
            using var db = new AppDbContext(options);
            Assert.Null(UserImportSettingsRebuildGuard.CaptureIfRebuildPending(db, NullLogger.Instance));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }
}
