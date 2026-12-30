using FinanceManager.Infrastructure.Setup;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Covers the crash-safe resume logic of the legacy database recovery: the recovery state file
/// written before the rename and the state table Z1 to Z6 evaluated at the next start.
/// </summary>
public sealed class LegacySqliteDatabaseRecoveryResumeTests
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

    private static long ScalarLong(string path, string sql)
    {
        using var conn = new SqliteConnection($"Data Source={path}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    private static void CreateLegacyDatabase(string path)
    {
        Exec(path, "CREATE TABLE Users (Id TEXT PRIMARY KEY, Username TEXT); INSERT INTO Users VALUES ('u1', 'bob');");
    }

    private static void CreateCompleteDatabase(string path)
    {
        Exec(path, """
            CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, UserName TEXT);
            INSERT INTO AspNetUsers VALUES ('u1', 'bob');
            CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
            INSERT INTO __EFMigrationsHistory VALUES ('20250101000000_Initial', '10.0.0');
            """);
    }

    /// <summary>
    /// A successful recovery removes the state file, so the next start finds nothing to resume.
    /// </summary>
    [Fact]
    public void Recover_RemovesStateFileOnSuccess()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            CreateLegacyDatabase(dbPath);

            LegacySqliteDatabaseRecovery.Recover(dbPath, () =>
            {
                Exec(dbPath, """
                    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, UserName TEXT);
                    CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
                    INSERT INTO __EFMigrationsHistory VALUES ('m1', '10.0.0');
                    """);
                return true;
            }, NullLogger.Instance);

            Assert.False(File.Exists(dbPath + ".recovery-state"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z2: a complete database with a leftover state file continues normally and the file is removed.
    /// </summary>
    [Fact]
    public void Resume_Z2_CompleteDatabase_RemovesStaleStateFileAndContinues()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            CreateCompleteDatabase(dbPath);
            File.WriteAllText(dbPath + ".recovery-state", Path.Combine(temp, "app.legacy-x.db"));

            var result = LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(dbPath, NullLogger.Instance);

            Assert.True(result.StartupMayContinue);
            Assert.False(File.Exists(dbPath + ".recovery-state"));
            Assert.True(File.Exists(dbPath));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z3: a legacy database at the old place without a renamed legacy file is accepted; the state
    /// file is removed so the recovery can restart.
    /// </summary>
    [Fact]
    public void Resume_Z3_LegacyDatabaseWithoutRenamedFile_AcceptsOriginalAndContinues()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            CreateLegacyDatabase(dbPath);
            File.WriteAllText(dbPath + ".recovery-state", Path.Combine(temp, "app.legacy-missing.db"));

            var result = LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(dbPath, NullLogger.Instance);

            Assert.True(result.StartupMayContinue);
            Assert.False(File.Exists(dbPath + ".recovery-state"));
            Assert.True(LegacySqliteDatabaseRecovery.IsLegacyDatabase(dbPath));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z4: an interruption after the rename restores the legacy file to the original path; a partial
    /// database at the old place is removed and the legacy content is preserved.
    /// </summary>
    [Fact]
    public void Resume_Z4_InterruptedAfterRename_RestoresLegacyFile()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            var legacyPath = Path.Combine(temp, "app.legacy-1.db");
            CreateLegacyDatabase(legacyPath);
            // incomplete database of the aborted attempt at the old place
            Exec(dbPath, "CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, UserName TEXT);");
            File.WriteAllText(dbPath + ".recovery-state", legacyPath);

            var result = LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(dbPath, NullLogger.Instance);

            Assert.True(result.StartupMayContinue);
            Assert.False(File.Exists(dbPath + ".recovery-state"));
            Assert.False(File.Exists(legacyPath));
            Assert.True(LegacySqliteDatabaseRecovery.IsLegacyDatabase(dbPath));
            Assert.Equal(1, ScalarLong(dbPath, "SELECT COUNT(*) FROM Users"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z4 is repeatable: when the database is missing entirely, the legacy file is likewise restored.
    /// </summary>
    [Fact]
    public void Resume_Z4_MissingDatabase_RestoresLegacyFile()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            var legacyPath = Path.Combine(temp, "app.legacy-1.db");
            CreateLegacyDatabase(legacyPath);
            File.WriteAllText(dbPath + ".recovery-state", legacyPath);

            var result = LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(dbPath, NullLogger.Instance);

            Assert.True(result.StartupMayContinue);
            Assert.True(LegacySqliteDatabaseRecovery.IsLegacyDatabase(dbPath));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z5: when neither the database nor the legacy file exists, the startup aborts with a message
    /// naming the expected file and nothing is changed.
    /// </summary>
    [Fact]
    public void Resume_Z5_BothFilesMissing_AbortsNamingExpectedFile()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            var legacyPath = Path.Combine(temp, "app.legacy-gone.db");
            File.WriteAllText(dbPath + ".recovery-state", legacyPath);

            var result = LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(dbPath, NullLogger.Instance);

            Assert.False(result.StartupMayContinue);
            Assert.Contains(legacyPath, result.AbortMessage);
            // nothing was changed: the state file must still exist for the next start
            Assert.True(File.Exists(dbPath + ".recovery-state"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z6: a renamed file that is not a readable legacy database aborts the startup without changes.
    /// </summary>
    [Fact]
    public void Resume_Z6_LegacyFileNotLegacy_AbortsWithoutChange()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            var legacyPath = Path.Combine(temp, "app.legacy-1.db");
            // legacy path exists but is a complete database, not a legacy one
            CreateCompleteDatabase(legacyPath);
            File.WriteAllText(dbPath + ".recovery-state", legacyPath);

            var result = LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(dbPath, NullLogger.Instance);

            Assert.False(result.StartupMayContinue);
            Assert.Contains(legacyPath, result.AbortMessage);
            Assert.True(File.Exists(dbPath + ".recovery-state"));
            Assert.True(File.Exists(legacyPath));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Without a state file the resume check never interferes with the normal start.
    /// </summary>
    [Fact]
    public void Resume_WithoutStateFile_Continues()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            CreateLegacyDatabase(dbPath);

            var result = LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(dbPath, NullLogger.Instance);

            Assert.True(result.StartupMayContinue);
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// The classification distinguishes missing, legacy, complete and incomplete databases.
    /// </summary>
    [Fact]
    public void ClassifyDatabase_DistinguishesFileStates()
    {
        var temp = CreateTempDir();
        try
        {
            var missing = Path.Combine(temp, "missing.db");
            Assert.Equal(LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.Missing,
                LegacySqliteDatabaseRecovery.ClassifyDatabase(missing));

            var legacy = Path.Combine(temp, "legacy.db");
            CreateLegacyDatabase(legacy);
            Assert.Equal(LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.Legacy,
                LegacySqliteDatabaseRecovery.ClassifyDatabase(legacy));

            var complete = Path.Combine(temp, "complete.db");
            CreateCompleteDatabase(complete);
            Assert.Equal(LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.Complete,
                LegacySqliteDatabaseRecovery.ClassifyDatabase(complete));

            var incomplete = Path.Combine(temp, "incomplete.db");
            // aborted recovery attempt: migration finished (history present), copy never committed (no users)
            Exec(incomplete, """
                CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, UserName TEXT);
                CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
                INSERT INTO __EFMigrationsHistory VALUES ('m1', '10.0.0');
                """);
            Assert.Equal(LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.Incomplete,
                LegacySqliteDatabaseRecovery.ClassifyDatabase(incomplete));

            var garbage = Path.Combine(temp, "garbage.db");
            File.WriteAllBytes(garbage, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 });
            Assert.Equal(LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.NotReadable,
                LegacySqliteDatabaseRecovery.ClassifyDatabase(garbage));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }
}
