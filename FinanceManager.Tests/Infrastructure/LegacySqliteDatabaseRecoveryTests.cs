using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Setup;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Covers the controlled recovery of historical SQLite databases that cannot be upgraded by
/// EF Core migrations (no usable <c>__EFMigrationsHistory</c>): detection, path resolution,
/// file renaming, data copy, the <c>Users</c>/<c>Username</c> → <c>AspNetUsers</c>/<c>UserName</c> mapping
/// and the cleanup of the resumable-recovery state file in the success and failure paths.
/// The interrupted-recovery resume logic itself is covered in
/// <c>FinanceManager.Tests.Infrastructure.Setup.LegacyRecoveryResumeTests</c>.
/// </summary>
public sealed class LegacySqliteDatabaseRecoveryTests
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

    /// <summary>
    /// A database file with user tables but no migrations history must be recognized as legacy.
    /// </summary>
    [Fact]
    public void IsLegacyDatabase_DetectsDatabaseWithoutMigrationsHistory()
    {
        var temp = CreateTempDir();
        try
        {
            var path = Path.Combine(temp, "app.db");
            Exec(path, "CREATE TABLE Users (Id TEXT PRIMARY KEY, Username TEXT);");
            Assert.True(LegacySqliteDatabaseRecovery.IsLegacyDatabase(path));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Missing files, empty databases and databases with a populated migrations history must not
    /// be classified as legacy.
    /// </summary>
    [Fact]
    public void IsLegacyDatabase_RejectsFreshOrMigratedDatabases()
    {
        var temp = CreateTempDir();
        try
        {
            // Non-existent file
            Assert.False(LegacySqliteDatabaseRecovery.IsLegacyDatabase(Path.Combine(temp, "missing.db")));

            // Database without any user table
            var empty = Path.Combine(temp, "empty.db");
            Exec(empty, "CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);");
            Assert.False(LegacySqliteDatabaseRecovery.IsLegacyDatabase(empty));

            // Database with user table and populated migrations history
            var migrated = Path.Combine(temp, "migrated.db");
            Exec(migrated, """
                CREATE TABLE Foo (Id TEXT PRIMARY KEY);
                CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
                INSERT INTO __EFMigrationsHistory VALUES ('20250101000000_Initial', '10.0.0');
                """);
            Assert.False(LegacySqliteDatabaseRecovery.IsLegacyDatabase(migrated));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Connection strings must resolve to absolute file paths; in-memory connections are not applicable.
    /// </summary>
    [Fact]
    public void TryResolveDatabasePath_ResolvesRelativeAndRejectsMemory()
    {
        var temp = CreateTempDir();
        try
        {
            Assert.True(LegacySqliteDatabaseRecovery.TryResolveDatabasePath("Data Source=data/app.db", temp, out var resolved));
            Assert.Equal(Path.GetFullPath(Path.Combine(temp, "data", "app.db")), resolved);

            var absolute = Path.Combine(temp, "x.db");
            Assert.True(LegacySqliteDatabaseRecovery.TryResolveDatabasePath($"Data Source={absolute}", temp, out var absResolved));
            Assert.Equal(Path.GetFullPath(absolute), absResolved);

            Assert.False(LegacySqliteDatabaseRecovery.TryResolveDatabasePath("Data Source=:memory:", temp, out _));
            Assert.False(LegacySqliteDatabaseRecovery.TryResolveDatabasePath("Data Source=sharedmem;Mode=Memory", temp, out _));
            Assert.False(LegacySqliteDatabaseRecovery.TryResolveDatabasePath(null, temp, out _));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// The rename step must move the file to a unique timestamped legacy name without losing data,
    /// even when invoked twice within the same second.
    /// </summary>
    [Fact]
    public void RenameToLegacyFile_ProducesUniqueNamesAndPreservesContent()
    {
        var temp = CreateTempDir();
        try
        {
            var path = Path.Combine(temp, "app.db");
            Exec(path, "CREATE TABLE T (Id TEXT); INSERT INTO T VALUES ('x');");

            var first = LegacySqliteDatabaseRecovery.RenameToLegacyFile(path);
            Assert.False(File.Exists(path));
            Assert.True(File.Exists(first));
            Assert.Contains(".legacy-", Path.GetFileName(first));
            Assert.Equal(1, ScalarLong(first, "SELECT COUNT(*) FROM T"));

            // Recreate and rename again -> collision handling must produce a distinct name
            Exec(path, "CREATE TABLE T (Id TEXT);");
            var second = LegacySqliteDatabaseRecovery.RenameToLegacyFile(path);
            Assert.NotEqual(first, second);
            Assert.True(File.Exists(first));
            Assert.True(File.Exists(second));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Full recovery against a realistic <c>EnsureCreated()</c> database: the file is renamed,
    /// the callback creates a freshly migrated database and the user rows are copied over.
    /// </summary>
    [Fact]
    public async Task Recover_RenamesMigratesAndCopiesData()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            var userId = Guid.NewGuid();

            // Build a legacy database the way historical installations did: EnsureCreated, no migrations history.
            await using (var conn = new SqliteConnection($"Data Source={dbPath}"))
            {
                await conn.OpenAsync(TestContext.Current.CancellationToken);
                var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
                await using var db = new AppDbContext(options);
                db.Database.EnsureCreated();
                conn.Close();
            }

            // Insert a user row supplying every column that the EnsureCreated schema requires.
            InsertRowWithRequiredColumns(dbPath, "AspNetUsers", ("Id", userId.ToString()), ("UserName", "legacy-user"));

            Assert.True(LegacySqliteDatabaseRecovery.IsLegacyDatabase(dbPath));

            var report = LegacySqliteDatabaseRecovery.Recover(dbPath, () =>
            {
                var options = new DbContextOptionsBuilder<AppDbContext>()
                    .UseSqlite($"Data Source={dbPath}").Options;
                using var db = new AppDbContext(options);
                db.Database.Migrate();
                return true;
            }, NullLogger.Instance);

            // Original path exists again and is now fully migrated (no longer legacy).
            Assert.True(File.Exists(dbPath));
            Assert.False(LegacySqliteDatabaseRecovery.IsLegacyDatabase(dbPath));

            // The legacy file is preserved next to the original.
            var legacyFiles = Directory.GetFiles(temp, "app.legacy-*.db");
            Assert.Single(legacyFiles);

            // The user row was copied.
            Assert.Equal(1, ScalarLong(dbPath, $"SELECT COUNT(*) FROM AspNetUsers WHERE Id = '{userId}'"));
            Assert.Equal("legacy-user", ScalarString(dbPath, $"SELECT UserName FROM AspNetUsers WHERE Id = '{userId}'"));
            Assert.Contains(report.Tables, t => t.TargetTable == "AspNetUsers" && t.RowsCopied == 1);

            // State file of the resumable recovery: written before the rename, removed after the committed copy.
            Assert.False(File.Exists(dbPath + ".recovery-state"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// The legacy <c>Users</c>/<c>Username</c> naming must be mapped onto <c>AspNetUsers</c>/<c>UserName</c> during the copy.
    /// Uses small handcrafted databases so the mapping is tested in isolation.
    /// </summary>
    [Fact]
    public void CopyData_MapsUsersAndUsernameToIdentitySchema()
    {
        var temp = CreateTempDir();
        try
        {
            var legacy = Path.Combine(temp, "legacy.db");
            var target = Path.Combine(temp, "target.db");

            Exec(legacy, """
                CREATE TABLE Users (Id TEXT PRIMARY KEY, Username TEXT, Email TEXT);
                INSERT INTO Users VALUES ('u1', 'alice', 'a@example.com');
                """);
            Exec(target, """
                CREATE TABLE AspNetUsers (Id TEXT PRIMARY KEY, UserName TEXT, Email TEXT);
                CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT);
                INSERT INTO __EFMigrationsHistory VALUES ('m1', '10.0.0');
                """);

            var report = LegacySqliteDatabaseRecovery.CopyData(legacy, target, NullLogger.Instance);

            Assert.Equal("alice", ScalarString(target, "SELECT UserName FROM AspNetUsers WHERE Id = 'u1'"));
            Assert.Equal("a@example.com", ScalarString(target, "SELECT Email FROM AspNetUsers WHERE Id = 'u1'"));
            Assert.Contains(report.Tables, t => t.SourceTable == "Users" && t.TargetTable == "AspNetUsers" && t.RowsCopied == 1);
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// Legacy tables without a counterpart in the new schema must not be silently dropped: their
    /// rows are counted in the report and the legacy file remains untouched.
    /// </summary>
    [Fact]
    public void CopyData_ReportsSkippedRowsForUnmappedTables()
    {
        var temp = CreateTempDir();
        try
        {
            var legacy = Path.Combine(temp, "legacy.db");
            var target = Path.Combine(temp, "target.db");

            Exec(legacy, """
                CREATE TABLE RemovedFeature (Id TEXT PRIMARY KEY);
                INSERT INTO RemovedFeature VALUES ('1'), ('2'), ('3');
                """);
            Exec(target, "CREATE TABLE SomethingElse (Id TEXT PRIMARY KEY);");

            var report = LegacySqliteDatabaseRecovery.CopyData(legacy, target, NullLogger.Instance);

            Assert.Contains("RemovedFeature", report.SkippedTables);
            Assert.Equal(3, report.SkippedRows);
            // Legacy file unchanged
            Assert.Equal(3, ScalarLong(legacy, "SELECT COUNT(*) FROM RemovedFeature"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// A failing recreation callback must restore the legacy file to its original path so the
    /// installation is left in its previous state.
    /// </summary>
    [Fact]
    public void Recover_RestoresLegacyFileWhenRecreationFails()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            Exec(dbPath, "CREATE TABLE Users (Id TEXT PRIMARY KEY, Username TEXT); INSERT INTO Users VALUES ('u1', 'bob');");

            var ex = Assert.Throws<LegacyDatabaseRecoveryException>(() =>
                LegacySqliteDatabaseRecovery.Recover(dbPath, () => throw new InvalidOperationException("migration failed"), NullLogger.Instance));

            Assert.Contains("fresh migrated database", ex.Message);
            Assert.True(File.Exists(dbPath));
            Assert.Equal(1, ScalarLong(dbPath, "SELECT COUNT(*) FROM Users"));
            // the restore of the original also removed the resume state file: no interrupted state is left behind
            Assert.False(File.Exists(dbPath + ".recovery-state"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }


    /// <summary>
    /// A failing data copy must not leave an empty migrated database behind: the incomplete target is
    /// removed and the legacy database restored to its original path so a later start can retry recovery.
    /// </summary>
    [Fact]
    public void Recover_RestoresLegacyFileWhenDataCopyFails()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            Exec(dbPath, "CREATE TABLE Foo (Id TEXT PRIMARY KEY, Name TEXT); INSERT INTO Foo VALUES ('1', 'legacy');");

            Assert.Throws<LegacyDatabaseRecoveryException>(() =>
                LegacySqliteDatabaseRecovery.Recover(dbPath, () =>
                {
                    Exec(dbPath, "CREATE TABLE Foo (Id TEXT PRIMARY KEY, Name TEXT, Required TEXT NOT NULL); CREATE TABLE __EFMigrationsHistory (MigrationId TEXT PRIMARY KEY, ProductVersion TEXT); INSERT INTO __EFMigrationsHistory VALUES ('m1', '10.0.0');");
                    return true;
                }, NullLogger.Instance));

            Assert.True(File.Exists(dbPath));
            Assert.Equal(1, ScalarLong(dbPath, "SELECT COUNT(*) FROM Foo"));
            Assert.True(LegacySqliteDatabaseRecovery.IsLegacyDatabase(dbPath));
            // no leftover state file: the next start treats the database as a fresh legacy candidate again
            Assert.False(File.Exists(dbPath + ".recovery-state"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    /// <summary>
    /// A SqliteException with error code 1 after a failed migration must be recognized as recoverable
    /// when the underlying file is a legacy database.
    /// </summary>
    [Fact]
    public void ShouldRecoverAfterMigrationFailure_CombinesErrorCodeAndLegacyDetection()
    {
        var temp = CreateTempDir();
        try
        {
            var dbPath = Path.Combine(temp, "app.db");
            Exec(dbPath, "CREATE TABLE Users (Id TEXT PRIMARY KEY, Username TEXT);");

            SqliteException errorCode1;
            using (var conn = new SqliteConnection($"Data Source={dbPath}"))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "CREATE TABLE Users (Id TEXT);"; // already exists -> error code 1
                errorCode1 = Assert.Throws<SqliteException>(() => cmd.ExecuteNonQuery());
            }

            Assert.Equal(1, errorCode1.SqliteErrorCode);
            Assert.True(LegacySqliteDatabaseRecovery.IsRecoverableMigrationFailure(errorCode1));
            Assert.True(LegacySqliteDatabaseRecovery.ShouldRecoverAfterMigrationFailure(errorCode1, dbPath));
            Assert.False(LegacySqliteDatabaseRecovery.ShouldRecoverAfterMigrationFailure(errorCode1, Path.Combine(temp, "missing.db")));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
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
    /// Inserts a row supplying values for every column that is NOT NULL without default (plus the
    /// given explicit values), so realistic EnsureCreated schemas accept the row.
    /// </summary>
    /// <param name="path">The database file path.</param>
    /// <param name="table">The table name.</param>
    /// <param name="explicitValues">Explicit column values to include in the insert.</param>
    private static void InsertRowWithRequiredColumns(string path, string table, params (string, string)[] explicitValues)
    {
        using var conn = new SqliteConnection($"Data Source={path}");
        conn.Open();

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (column, value) in explicitValues)
        {
            values[column] = $"'{value}'";
        }

        using (var info = conn.CreateCommand())
        {
            info.CommandText = $"SELECT name, type, \"notnull\", dflt_value, pk FROM pragma_table_info('{table}')";
            using var reader = info.ExecuteReader();
            while (reader.Read())
            {
                var name = reader.GetString(0);
                var type = reader.GetString(1).ToUpperInvariant();
                var notNull = reader.GetInt32(2) == 1;
                var hasDefault = !reader.IsDBNull(3);
                if (values.ContainsKey(name))
                {
                    continue;
                }
                if (!notNull || hasDefault)
                {
                    continue; // nullable or defaulted columns can be omitted entirely
                }

                values[name] = type.Contains("INT") ? "0" : type.Contains("REAL") || type.Contains("FLOA") || type.Contains("DOUB") ? "0.0" : "''";
            }
        }

        var columns = string.Join(", ", values.Keys.Select(k => $"\"{k}\""));
        var vals = string.Join(", ", values.Values);
        using var insert = conn.CreateCommand();
        insert.CommandText = $"INSERT INTO \"{table}\" ({columns}) VALUES ({vals})";
        insert.ExecuteNonQuery();
    }
}
