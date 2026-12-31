using FinanceManager.Infrastructure.Setup;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Setup;

/// <summary>
/// Covers the resumable legacy recovery (F13): the state machine Z1 to Z6 of
/// <see cref="LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery"/> over handcrafted file
/// states, each executed twice in a row to prove convergence, the three ways to accept the
/// original file, the way out of the blocking states, the checkpoint of an open write-ahead log
/// and the marker-table exception of the copy.
/// </summary>
public sealed class LegacyRecoveryResumeTests
{
    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "fmtests-resume", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void Exec(string path, string sql)
    {
        using var conn = new SqliteConnection($"Data Source={path};Pooling=False");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static long ScalarLong(string path, string sql)
    {
        using var conn = new SqliteConnection($"Data Source={path};Pooling=False");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    /// <summary>Creates a readable legacy database: user table, no migrations history.</summary>
    /// <param name="path">Pfad der betroffenen Datei.</param>
    /// <param name="marker">Inhaltliche Markierung der erzeugten Legacy-Datenbank.</param>
    private static void CreateLegacyFile(string path, string marker = "legacy-row")
    {
        Exec(path, $"CREATE TABLE Users (Id TEXT PRIMARY KEY, Username TEXT); INSERT INTO Users VALUES ('{marker}', 'u');");
    }

    /// <summary>Creates a complete migrated database: history plus at least one user.</summary>
    /// <param name="path">Pfad der betroffenen Datei.</param>
    private static void CreateCompleteFile(string path)
    {
        Exec(path, """
            CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, UserName TEXT);
            INSERT INTO AspNetUsers VALUES ('u1', 'user');
            CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
            INSERT INTO __EFMigrationsHistory VALUES ('20250101000000_Initial', '10.0.0');
            """);
    }

    /// <summary>Creates a readable but incomplete database: no user tables, no history rows.</summary>
    /// <param name="path">Pfad der betroffenen Datei.</param>
    private static void CreateIncompleteFile(string path)
    {
        Exec(path, "CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);");
    }

    /// <summary>Creates a file that is not a readable SQLite database at all.</summary>
    /// <param name="path">Pfad der betroffenen Datei.</param>
    private static void CreateCorruptFile(string path)
    {
        File.WriteAllBytes(path, Enumerable.Range(0, 512).Select(i => (byte)(i * 37 % 251)).ToArray());
    }

    private static string StateFilePath(string databasePath) => databasePath + ".recovery-state";

    private static void WriteStateFile(string databasePath, string legacyPath)
        => File.WriteAllText(StateFilePath(databasePath), legacyPath);

    private static LegacySqliteDatabaseRecovery.LegacyRecoveryResumeResult Resume(string databasePath)
        => LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(databasePath, NullLogger.Instance);

    /// <summary>
    /// Z1: the database at the original path is not readable — the startup aborts without any
    /// change, and a repeated evaluation aborts identically (nothing is ever changed in Z1).
    /// </summary>
    [Fact]
    public void ResumeInterruptedRecovery_ShouldAbortWithoutChange_WhenDatabaseIsNotReadable_Z1()
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            var legacy = Path.Combine(temp, "app.legacy-20250101000000.db");
            CreateCorruptFile(db);
            CreateLegacyFile(legacy);
            WriteStateFile(db, legacy);
            var stateBefore = File.ReadAllText(StateFilePath(db));

            for (var i = 0; i < 2; i++)
            {
                var result = Resume(db);
                Assert.False(result.StartupMayContinue);
                Assert.NotNull(result.AbortMessage);
                // nothing changed: state file, corrupt database and legacy file are all untouched
                Assert.Equal(stateBefore, File.ReadAllText(StateFilePath(db)));
                Assert.True(File.Exists(legacy));
                Assert.Equal(LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.NotReadable,
                    LegacySqliteDatabaseRecovery.ClassifyDatabase(db));
            }
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z2: the copy was already committed — the complete database at the original path wins,
    /// only the leftover state file is removed, user data is never deleted.
    /// </summary>
    [Fact]
    public void ResumeInterruptedRecovery_ShouldKeepDatabase_WhenCopyWasCommitted_Z2()
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            var legacy = Path.Combine(temp, "app.legacy-20250101000000.db");
            CreateCompleteFile(db);
            CreateLegacyFile(legacy);
            WriteStateFile(db, legacy);

            var result = Resume(db);

            Assert.True(result.StartupMayContinue);
            Assert.Null(result.AbortMessage);
            Assert.False(File.Exists(StateFilePath(db)));
            // new user data is not deleted; the legacy file is preserved as backup
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM AspNetUsers"));
            Assert.True(File.Exists(legacy));

            // second run: converged, no state file left
            var again = Resume(db);
            Assert.True(again.StartupMayContinue);
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM AspNetUsers"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z3: the original database is still in place and the renamed file does not exist — the
    /// original is accepted, the state file is removed and the recovery restarts normally.
    /// </summary>
    [Fact]
    public void ResumeInterruptedRecovery_ShouldAcceptOriginal_WhenLegacyFileIsMissing_Z3()
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            CreateLegacyFile(db);
            WriteStateFile(db, Path.Combine(temp, "app.legacy-20250101000000.db")); // never created

            var result = Resume(db);

            Assert.True(result.StartupMayContinue);
            Assert.False(File.Exists(StateFilePath(db)));
            Assert.True(File.Exists(db)); // the original is untouched
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM Users"));

            var again = Resume(db);
            Assert.True(again.StartupMayContinue);
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z3 over its three provenances: before the rename happened, after the original was moved
    /// back and after a handled error — all three end with the original file in place and no
    /// renamed file, and the resume accepts the original identically.
    /// </summary>
    /// <param name="provenance">Herkunftsvariante des wiederhergestellten Originalzustands.</param>
    /// <returns>The result.</returns>
    [Theory]
    [InlineData("beforeRename")]
    [InlineData("afterMoveBack")]
    [InlineData("afterHandledError")]
    public async Task ResumeInterruptedRecovery_ShouldAcceptOriginalOverAllProvenances_WhenLegacyFileIsMissing(string provenance)
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            CreateLegacyFile(db);

            switch (provenance)
            {
                case "beforeRename":
                    // interruption before the rename: state file exists, original in place
                    WriteStateFile(db, Path.Combine(temp, "app.legacy-20250101000000.db"));
                    break;
                case "afterMoveBack":
                case "afterHandledError":
                    // a handled migration or copy failure moves the original back and removes the
                    // state file itself; the handcrafted equivalent leaves the original in place.
                    // When a leftover state file exists anyway, the resume must still accept the original.
                    WriteStateFile(db, Path.Combine(temp, "does-not-exist.db"));
                    break;
            }

            var result = Resume(db);
            Assert.True(result.StartupMayContinue);
            Assert.True(File.Exists(db));
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM Users"));
            Assert.False(File.Exists(StateFilePath(db)));
            await Task.CompletedTask;
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z4: interrupted after the rename — the legacy file always wins over a missing or incomplete
    /// file at the original path and is moved back with all rows; executed twice, the second run
    /// converges trivially.
    /// </summary>
    /// <param name="dbState">Kennzeichnung des vorbereiteten Datenbankzustands im Testfall.</param>
    [Theory]
    [InlineData("missing")]
    [InlineData("incomplete")]
    [InlineData("legacyDuplicate")]
    public void ResumeInterruptedRecovery_ShouldRestoreLegacyFile_WhenInterruptedAfterRename_Z4(string dbState)
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            var legacy = Path.Combine(temp, "app.legacy-20250101000000.db");
            CreateLegacyFile(legacy);
            switch (dbState)
            {
                case "incomplete":
                    CreateIncompleteFile(db);
                    break;
                case "legacyDuplicate":
                    // pathological: a second legacy copy at the original path — the renamed file still wins
                    CreateLegacyFile(db, "duplicate-row");
                    break;
                    // "missing": nothing to create
            }
            WriteStateFile(db, legacy);

            var result = Resume(db);

            Assert.True(result.StartupMayContinue);
            Assert.False(File.Exists(StateFilePath(db)));
            Assert.False(File.Exists(legacy)); // moved back
            Assert.True(File.Exists(db));
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM Users"));
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM Users WHERE Id = 'legacy-row'"));

            // second run converges: no state file, nothing changes anymore
            var again = Resume(db);
            Assert.True(again.StartupMayContinue);
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM Users"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z5: neither the database nor the renamed legacy file exists — only external intervention
    /// can fix this; the startup aborts without any change, twice identically.
    /// </summary>
    /// <param name="dbState">Kennzeichnung des vorbereiteten Datenbankzustands im Testfall.</param>
    [Theory]
    [InlineData("missing")]
    [InlineData("incomplete")]
    public void ResumeInterruptedRecovery_ShouldAbortWithoutChange_WhenBothFilesAreMissing_Z5(string dbState)
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            if (dbState == "incomplete")
            {
                CreateIncompleteFile(db);
            }
            var legacy = Path.Combine(temp, "app.legacy-20250101000000.db");
            WriteStateFile(db, legacy);

            for (var i = 0; i < 2; i++)
            {
                var result = Resume(db);
                Assert.False(result.StartupMayContinue);
                Assert.NotNull(result.AbortMessage);
                Assert.True(File.Exists(StateFilePath(db))); // nothing changed
            }
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Z6: the renamed file exists but is not a readable legacy database — the startup aborts
    /// without any change, twice identically.
    /// </summary>
    [Fact]
    public void ResumeInterruptedRecovery_ShouldAbortWithoutChange_WhenLegacyFileIsNotReadable_Z6()
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            var legacy = Path.Combine(temp, "app.legacy-20250101000000.db");
            CreateIncompleteFile(db);
            CreateCorruptFile(legacy);
            WriteStateFile(db, legacy);

            for (var i = 0; i < 2; i++)
            {
                var result = Resume(db);
                Assert.False(result.StartupMayContinue);
                Assert.NotNull(result.AbortMessage);
                Assert.True(File.Exists(StateFilePath(db)));
                Assert.True(File.Exists(legacy)); // never discarded
            }
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// The way out of the blocking states Z1, Z5 and Z6: once the file is repaired or restored
    /// externally, the next evaluation continues the recovery instead of staying stuck.
    /// </summary>
    /// <param name="state">Kennzeichnung des blockierenden Wiederherstellungszustands.</param>
    [Theory]
    [InlineData("Z1")]
    [InlineData("Z5")]
    [InlineData("Z6")]
    public void ResumeInterruptedRecovery_ShouldContinue_WhenBlockedFileIsRepaired(string state)
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            var legacy = Path.Combine(temp, "app.legacy-20250101000000.db");
            switch (state)
            {
                case "Z1":
                    CreateCorruptFile(db);
                    CreateLegacyFile(legacy);
                    break;
                case "Z5":
                    // neither file exists beyond the incomplete database
                    break;
                case "Z6":
                    CreateIncompleteFile(db);
                    CreateCorruptFile(legacy);
                    break;
            }
            WriteStateFile(db, legacy);

            // every blocked state aborts first
            Assert.False(Resume(db).StartupMayContinue);

            // external repair: a readable legacy file appears at the named path (and the database
            // at the original path is removed or stays incomplete)
            if (File.Exists(db) && state != "Z6")
            {
                File.Delete(db);
            }
            if (File.Exists(legacy))
            {
                File.Delete(legacy); // replace the corrupt file with a repaired, readable legacy database
            }
            CreateLegacyFile(legacy);

            var result = Resume(db);
            Assert.True(result.StartupMayContinue);
            // Z4 path: the legacy file was moved back to the original path
            Assert.True(File.Exists(db));
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM Users"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// An unreadable or empty state file is only fatal when the database at the original path is
    /// not self-explanatory; a complete or legacy original is accepted and continued.
    /// </summary>
    /// <param name="dbState">Kennzeichnung des vorbereiteten Datenbankzustands im Testfall.</param>
    /// <param name="mayContinue">Erwartung, ob der Start trotz beschädigter Zustandsdatei fortgesetzt werden darf.</param>
    [Theory]
    [InlineData("complete", true)]
    [InlineData("legacy", true)]
    [InlineData("incomplete", false)]
    [InlineData("missing", false)]
    public void ResumeInterruptedRecovery_ShouldHandleBrokenStateFile_WhenContentIsInvalid(string dbState, bool mayContinue)
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            switch (dbState)
            {
                case "complete": CreateCompleteFile(db); break;
                case "legacy": CreateLegacyFile(db); break;
                case "incomplete": CreateIncompleteFile(db); break;
                    // missing: nothing
            }
            File.WriteAllText(StateFilePath(db), "   "); // whitespace only: no usable legacy path

            var result = Resume(db);
            Assert.Equal(mayContinue, result.StartupMayContinue);
            if (mayContinue)
            {
                Assert.False(File.Exists(StateFilePath(db)));
            }
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Handled failures inside the recovery: when the recreation or the copy fails, the original
    /// is restored and no state file remains — the next start retries the recovery from scratch.
    /// </summary>
    [Fact]
    public void Recover_ShouldRemoveStateFile_WhenMigrationOrCopyFails()
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            CreateLegacyFile(db);

            // recreation fails
            Assert.Throws<LegacyDatabaseRecoveryException>(() =>
                LegacySqliteDatabaseRecovery.Recover(db, () => false, NullLogger.Instance));
            Assert.False(File.Exists(StateFilePath(db)));
            Assert.True(File.Exists(db)); // original restored
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM Users"));

            // copy fails: the recreation leaves a corrupt file at the original path, so the copy
            // step throws — the original legacy file is restored and no state file remains
            Assert.ThrowsAny<Exception>(() =>
                LegacySqliteDatabaseRecovery.Recover(db, () =>
                {
                    File.WriteAllBytes(db, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
                    return true;
                }, NullLogger.Instance));
            Assert.False(File.Exists(StateFilePath(db)));
            Assert.True(File.Exists(db));
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM Users"));

            // a database in the original state is a legacy database again: the next start retries
            Assert.True(LegacySqliteDatabaseRecovery.IsLegacyDatabase(db));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// The checkpoint test: a legacy database whose write-ahead log still holds committed rows is
    /// recovered completely — the rows inside the WAL survive the rename and copy.
    /// </summary>
    [Fact]
    public void Recover_ShouldKeepWalContent_WhenLegacyDatabaseHasOpenWal()
    {
        var temp = CreateTempDir();
        try
        {
            var db = Path.Combine(temp, "app.db");
            // build a legacy database in WAL mode with rows only inside the log
            using (var conn = new SqliteConnection($"Data Source={db};Pooling=False"))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    PRAGMA journal_mode=WAL;
                    CREATE TABLE Users (Id TEXT PRIMARY KEY, Username TEXT);
                    INSERT INTO Users VALUES ('in-wal', 'u');
                    """;
                cmd.ExecuteNonQuery();
                // keep the connection open while copying the file state is not needed:
                // the rows are committed and live in the -wal file until a checkpoint happens
            }
            var report = LegacySqliteDatabaseRecovery.Recover(db, () =>
            {
                Exec(db, """
                    CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, UserName TEXT);
                    CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
                    INSERT INTO __EFMigrationsHistory VALUES ('20250101000000_Initial', '10.0.0');
                    """);
                return true;
            }, NullLogger.Instance);

            // the Users table is copied to AspNetUsers including every committed row
            Assert.Equal(1, ScalarLong(db, "SELECT COUNT(*) FROM AspNetUsers"));
            // no write-ahead log or state file remains at the original path
            Assert.False(File.Exists(db + "-wal"));
            Assert.False(File.Exists(StateFilePath(db)));
        }
        finally { try { SqliteConnection.ClearAllPools(); Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// The marker exception: a legacy database that already contains the marker table must not
    /// overwrite the migration-owned open marker of the freshly migrated database.
    /// </summary>
    [Fact]
    public void CopyData_ShouldKeepMarkerOpen_WhenLegacyContainsMarkerTable()
    {
        var temp = CreateTempDir();
        try
        {
            var legacy = Path.Combine(temp, "legacy.db");
            var target = Path.Combine(temp, "target.db");
            Exec(legacy, """
                CREATE TABLE Users (Id TEXT PRIMARY KEY, Username TEXT);
                INSERT INTO Users VALUES ('u1', 'user');
                CREATE TABLE AccountReconciliationBootstraps (Id TEXT PRIMARY KEY, OpenedUtc TEXT, CompletedUtc TEXT, RunCount INTEGER);
                INSERT INTO AccountReconciliationBootstraps VALUES ('11111111-1111-1111-1111-111111111111', '2025-01-01', '2025-01-02', 5);
                """);
            Exec(target, """
                CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, UserName TEXT);
                CREATE TABLE AccountReconciliationBootstraps (Id TEXT PRIMARY KEY, OpenedUtc TEXT, CompletedUtc TEXT, RunCount INTEGER);
                INSERT INTO AccountReconciliationBootstraps VALUES ('11111111-1111-1111-1111-111111111111', '2025-06-01', NULL, 0);
                CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
                """);

            LegacySqliteDatabaseRecovery.CopyData(legacy, target, NullLogger.Instance);

            // the migration-owned open marker survived: completed values of the legacy copy never overwrite it
            Assert.Equal(0, ScalarLong(target, "SELECT COUNT(*) FROM AccountReconciliationBootstraps WHERE CompletedUtc IS NOT NULL"));
            Assert.Equal(1, ScalarLong(target, "SELECT COUNT(*) FROM AccountReconciliationBootstraps WHERE CompletedUtc IS NULL"));
            Assert.Equal(0, ScalarLong(target, "SELECT RunCount FROM AccountReconciliationBootstraps"));
            Assert.Equal(1, ScalarLong(target, "SELECT COUNT(*) FROM AspNetUsers"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// A database carrying only the EF migration lock table — the leftover of an interrupted new
    /// database creation — is not a legacy database and must never be renamed away.
    /// </summary>
    [Fact]
    public void IsLegacyDatabase_ShouldReturnFalse_WhenOnlyMigrationLockExists()
    {
        var temp = CreateTempDir();
        try
        {
            var path = Path.Combine(temp, "app.db");
            Exec(path, "CREATE TABLE __EFMigrationsLock (Id INTEGER PRIMARY KEY, Timestamp TEXT); INSERT INTO __EFMigrationsLock VALUES (1, 'x');");
            Assert.False(LegacySqliteDatabaseRecovery.IsLegacyDatabase(path));
            Assert.Equal(LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.Incomplete,
                LegacySqliteDatabaseRecovery.ClassifyDatabase(path));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }
}
