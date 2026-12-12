using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Setup;

/// <summary>
/// Result of copying a single table during legacy database recovery.
/// </summary>
/// <param name="SourceTable">The table name in the legacy database.</param>
/// <param name="TargetTable">The table name in the new database.</param>
/// <param name="RowsCopied">The number of rows copied.</param>
/// <returns>A per-table copy result.</returns>
public sealed record LegacyTableCopyResult(string SourceTable, string TargetTable, long RowsCopied);

/// <summary>
/// Diagnostic report for a legacy database copy operation.
/// </summary>
/// <param name="Tables">Per-table copy results.</param>
/// <param name="SkippedTables">Legacy tables that had no counterpart in the new schema and were not copied.</param>
/// <param name="SkippedRows">Total number of rows contained in skipped tables (never silently discarded).</param>
/// <param name="ForeignKeyViolations">Number of violations reported by <c>PRAGMA foreign_key_check</c> after the copy.</param>
/// <returns>A diagnostic copy report.</returns>
public sealed record LegacyDatabaseCopyReport(
    IReadOnlyList<LegacyTableCopyResult> Tables,
    IReadOnlyList<string> SkippedTables,
    long SkippedRows,
    int ForeignKeyViolations);

/// <summary>
/// Thrown when the legacy database recovery fails in a non-recoverable way. The legacy database
/// file is always preserved (renamed, never deleted) when this exception surfaces.
/// </summary>
public sealed class LegacyDatabaseRecoveryException : Exception
{
    /// <summary>Creates a new instance.</summary>
    /// <param name="message">The error message.</param>
    public LegacyDatabaseRecoveryException(string message) : base(message) { }

    /// <summary>Creates a new instance.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The causing exception.</param>
    public LegacyDatabaseRecoveryException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Controlled, best-effort recovery for historical SQLite databases that cannot be upgraded by
/// EF Core migrations (typically databases originally created via <c>EnsureCreated()</c>, which
/// lack a usable <c>__EFMigrationsHistory</c>, or pre-Identity databases whose user table is
/// still named <c>Users</c>/<c>Username</c> instead of <c>AspNetUsers</c>/<c>UserName</c>).
/// <para>
/// Recovery strategy: the existing file is renamed inside the same directory with a unique,
/// timestamped <c>.legacy-&lt;yyyyMMddHHmmss&gt;</c> suffix (never overwritten, never deleted),
/// the caller then creates a fresh database via EF migrations, and finally the data is copied
/// table-wise over an attached connection, restricted to columns existing in both schemas.
/// </para>
/// <para>
/// Known limits (conscious best-effort design):
/// <list type="bullet">
/// <item>Columns that only exist in the legacy schema are dropped silently per-row (the data has
/// no target column); only whole unmapped tables are counted in <see cref="LegacyDatabaseCopyReport.SkippedRows"/>.</item>
/// <item>Tables that were removed from the current schema cannot be copied and are reported as skipped.</item>
/// <item>Type affinities are not converted; SQLite is lenient, but values that do not fit the target
/// column type may surface as foreign-key violations or later runtime errors.</item>
/// <item>Foreign keys are disabled during the copy; residual violations are reported but do not fail the copy.</item>
/// </list>
/// </para>
/// </summary>
public static class LegacySqliteDatabaseRecovery
{
    private const string MigrationsHistoryTable = "__EFMigrationsHistory";

    // Table rename map applied when the legacy table name differs from the current schema
    // (legacy name → current name). Covers the AddIdentityUsers migration rename.
    private static readonly IReadOnlyDictionary<string, string> LegacyTableNameMap =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Users"] = "AspNetUsers"
        };

    // Column rename map per target table (target table → legacy column → target column).
    // Covers the AddIdentityUsers migration rename Username → UserName.
    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LegacyColumnNameMap =
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["AspNetUsers"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Username"] = "UserName"
            }
        };

    /// <summary>
    /// Resolves the database file path from a SQLite connection string.
    /// </summary>
    /// <param name="connectionString">The SQLite connection string.</param>
    /// <param name="basePath">Base path (typically the content root) for relative data sources. Falls back to the current directory.</param>
    /// <param name="databasePath">The resolved absolute file path when the method returns <c>true</c>.</param>
    /// <returns><c>false</c> for in-memory or otherwise non file-based connections and unparsable connection strings.</returns>
    public static bool TryResolveDatabasePath(string? connectionString, string? basePath, out string databasePath)
    {
        databasePath = string.Empty;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        SqliteConnectionStringBuilder builder;
        try
        {
            builder = new SqliteConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (builder.Mode == SqliteOpenMode.Memory)
        {
            return false;
        }

        var dataSource = builder.DataSource;
        if (string.IsNullOrWhiteSpace(dataSource)
            || string.Equals(dataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!Path.IsPathRooted(dataSource))
        {
            var root = string.IsNullOrWhiteSpace(basePath) ? Directory.GetCurrentDirectory() : basePath!;
            dataSource = Path.Combine(root, dataSource);
        }

        databasePath = Path.GetFullPath(dataSource);
        return true;
    }

    /// <summary>
    /// Determines whether the given file is a SQLite database that cannot be migrated because it
    /// contains user tables but no usable EF migrations history.
    /// </summary>
    /// <param name="databasePath">Absolute path of the database file.</param>
    /// <returns><c>true</c> when the file exists, is a SQLite database with at least one user table and no (or an empty) <c>__EFMigrationsHistory</c>.</returns>
    public static bool IsLegacyDatabase(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath) || !File.Exists(databasePath))
        {
            return false;
        }

        try
        {
            using var conn = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadOnly,
                Pooling = false
            }.ConnectionString);
            conn.Open();

            var tables = ReadTableNames(conn, "main");
            var userTables = tables.Where(IsUserTable).ToList();
            if (userTables.Count == 0)
            {
                return false;
            }

            if (!tables.Contains(MigrationsHistoryTable, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }

            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT COUNT(*) FROM \"{MigrationsHistoryTable}\"";
            var count = Convert.ToInt64(cmd.ExecuteScalar());
            return count == 0;
        }
        catch (SqliteException)
        {
            // Not a readable SQLite database - not something this recovery can handle.
            return false;
        }
    }

    /// <summary>
    /// Returns <c>true</c> when the exception represents the well-known migration failure against an
    /// out-of-band created schema (SQLite error code 1, e.g. "table already exists").
    /// The web startup uses this together with <see cref="IsLegacyDatabase"/> to decide whether
    /// recovery should be triggered after <c>Database.Migrate()</c> failed.
    /// </summary>
    /// <param name="exception">The SQLite exception to inspect.</param>
    /// <returns><c>true</c> for SQLite error code 1; otherwise <c>false</c>.</returns>
    public static bool IsRecoverableMigrationFailure(SqliteException exception)
        => exception != null && exception.SqliteErrorCode == 1;

    /// <summary>
    /// Combined guard for the web startup: a failed migration (error code 1) is only recoverable when
    /// the underlying file really is a legacy database without usable migrations history.
    /// </summary>
    /// <param name="exception">The SQLite exception thrown by the failed migration.</param>
    /// <param name="databasePath">The database file path to inspect.</param>
    /// <returns><c>true</c> when recovery may be attempted; otherwise <c>false</c>.</returns>
    public static bool ShouldRecoverAfterMigrationFailure(SqliteException exception, string databasePath)
        => IsRecoverableMigrationFailure(exception) && IsLegacyDatabase(databasePath);

    /// <summary>
    /// Renames the given database file inside the same directory to a unique timestamped legacy name
    /// (<c>&lt;name&gt;.legacy-&lt;yyyyMMddHHmmss&gt;&lt;ext&gt;</c>). Collisions are resolved with a numeric suffix.
    /// The file is moved, never copied or deleted, so no data can be lost by this operation.
    /// </summary>
    /// <param name="databasePath">Absolute path of the existing database file.</param>
    /// <returns>The full path of the renamed legacy file.</returns>
    public static string RenameToLegacyFile(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("Database file does not exist.", databasePath);
        }

        // A previously failed migration attempt may leave pooled SQLite connections with open file handles.
        // Recovery is a startup-level operation, so clearing pools before the rename is intentional.
        SqliteConnection.ClearAllPools();

        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath))!;
        var nameWithoutExtension = Path.GetFileNameWithoutExtension(databasePath);
        var extension = Path.GetExtension(databasePath);
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        var candidate = Path.Combine(directory, $"{nameWithoutExtension}.legacy-{timestamp}{extension}");
        var counter = 1;
        while (File.Exists(candidate))
        {
            candidate = Path.Combine(directory, $"{nameWithoutExtension}.legacy-{timestamp}-{counter}{extension}");
            counter++;
        }

        MoveFileWithRetry(databasePath, candidate);
        return candidate;
    }

    /// <summary>
    /// Performs the full recovery sequence:
    /// <list type="number">
    /// <item>renames the legacy file via <see cref="RenameToLegacyFile"/>,</item>
    /// <item>invokes <paramref name="recreateDatabase"/> so the caller can create a fresh, fully migrated database at the original path,</item>
    /// <item>copies the data from the legacy file into the new database via <see cref="CopyData"/>.</item>
    /// </list>
    /// If the recreation step fails, the legacy file is moved back to its original path (best effort)
    /// so the installation is left in its previous state. If the copy step fails, the incomplete new
    /// database is removed and the legacy file is likewise restored to its original path (best effort),
    /// so a later start can retry the recovery instead of silently starting with an empty migrated database.
    /// </summary>
    /// <param name="databasePath">Original database file path.</param>
    /// <param name="recreateDatabase">Callback that creates and migrates the new database at <paramref name="databasePath"/>. Return <c>false</c> or throw to signal failure.</param>
    /// <param name="logger">Logger for diagnostics.</param>
    /// <returns>The copy report.</returns>
    public static LegacyDatabaseCopyReport Recover(string databasePath, Func<bool> recreateDatabase, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(recreateDatabase);
        ArgumentNullException.ThrowIfNull(logger);

        if (!IsLegacyDatabase(databasePath))
        {
            throw new LegacyDatabaseRecoveryException($"The database '{databasePath}' is not recognized as a recoverable legacy database.");
        }

        var legacyPath = RenameToLegacyFile(databasePath);
        logger.LogWarning("Legacy database renamed to {LegacyPath}; creating a fresh migrated database at {DatabasePath}", legacyPath, databasePath);

        var recreated = false;
        try
        {
            recreated = recreateDatabase();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Recreation of the migrated database failed during legacy recovery.");
            recreated = false;
        }

        if (!recreated)
        {
            TryRestoreOriginalFile(databasePath, legacyPath, logger);
            throw new LegacyDatabaseRecoveryException(
                $"Creating a fresh migrated database at '{databasePath}' failed. The legacy database was restored to its original path.");
        }

        try
        {
            return CopyData(legacyPath, databasePath, logger);
        }
        catch (LegacyDatabaseRecoveryException)
        {
            TryRestoreOriginalFile(databasePath, legacyPath, logger);
            throw;
        }
        catch (Exception ex)
        {
            TryRestoreOriginalFile(databasePath, legacyPath, logger);
            throw new LegacyDatabaseRecoveryException(
                $"Copying data from the legacy database '{legacyPath}' into '{databasePath}' failed. The legacy database was restored to its original path.", ex);
        }
    }

    /// <summary>
    /// Copies all copyable data from the legacy database file into the freshly migrated target database.
    /// Opens the target database, attaches the legacy file, disables foreign keys and copies table-wise
    /// inside a single transaction, restricted to columns present in both schemas. Applies the
    /// <c>Users</c> → <c>AspNetUsers</c> table mapping and the <c>Username</c> → <c>UserName</c> column mapping.
    /// Rows of legacy tables without a target counterpart are counted and reported, never silently dropped.
    /// </summary>
    /// <param name="legacyDatabasePath">Path of the renamed legacy database file.</param>
    /// <param name="targetDatabasePath">Path of the new, already migrated database file.</param>
    /// <param name="logger">Optional logger for per-table diagnostics.</param>
    /// <returns>A copy report including skipped tables/rows and foreign key check outcome.</returns>
    /// <exception cref="LegacyDatabaseRecoveryException">Thrown on severe copy errors after rolling back the transaction.</exception>
    public static LegacyDatabaseCopyReport CopyData(string legacyDatabasePath, string targetDatabasePath, ILogger? logger = null)
    {
        if (!File.Exists(legacyDatabasePath))
        {
            throw new LegacyDatabaseRecoveryException($"Legacy database file '{legacyDatabasePath}' does not exist.");
        }
        if (!File.Exists(targetDatabasePath))
        {
            throw new LegacyDatabaseRecoveryException($"Target database file '{targetDatabasePath}' does not exist.");
        }

        var results = new List<LegacyTableCopyResult>();
        var skippedTables = new List<string>();
        long skippedRows = 0;

        using var conn = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = targetDatabasePath,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false
        }.ConnectionString);
        conn.Open();

        ExecuteNonQuery(conn, "PRAGMA foreign_keys=OFF");
        ExecuteNonQuery(conn, $"ATTACH DATABASE '{legacyDatabasePath.Replace("'", "''")}' AS legacy");

        try
        {
            var targetTables = ReadTableNames(conn, "main").Where(IsUserTable).ToList();
            var legacyTables = ReadTableNames(conn, "legacy").Where(IsUserTable).ToList();

            using var tx = conn.BeginTransaction();
            try
            {
                var mappedLegacyTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var targetTable in targetTables)
                {
                    var sourceTable = ResolveSourceTable(targetTable, legacyTables);
                    if (sourceTable == null)
                    {
                        continue;
                    }

                    mappedLegacyTables.Add(sourceTable);
                    var copied = CopyTable(conn, tx, sourceTable, targetTable, logger);
                    results.Add(new LegacyTableCopyResult(sourceTable, targetTable, copied));
                    logger?.LogInformation("Legacy recovery: copied {Rows} rows from {SourceTable} to {TargetTable}", copied, sourceTable, targetTable);
                }

                CopySqliteSequenceIfPresent(conn, tx, results.Select(r => r.TargetTable).ToList(), logger);

                // Rows in legacy tables that have no target counterpart are counted and reported - never silently dropped.
                foreach (var legacyTable in legacyTables)
                {
                    if (mappedLegacyTables.Contains(legacyTable))
                    {
                        continue;
                    }

                    var count = CountRows(conn, legacyTable, tx);
                    skippedTables.Add(legacyTable);
                    skippedRows += count;
                    logger?.LogWarning("Legacy recovery: table {LegacyTable} has no counterpart in the new schema; {Rows} rows were not copied (legacy file is preserved)", legacyTable, count);
                }

                tx.Commit();
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { /* rollback best effort */ }
                throw new LegacyDatabaseRecoveryException(
                    $"Copying data from legacy database '{legacyDatabasePath}' failed and was rolled back. The legacy file is preserved.", ex);
            }
        }
        finally
        {
            try { ExecuteNonQuery(conn, "DETACH DATABASE legacy"); } catch { /* best effort */ }
        }

        ExecuteNonQuery(conn, "PRAGMA foreign_keys=ON");
        var violations = CountForeignKeyViolations(conn);
        if (violations > 0)
        {
            logger?.LogWarning("Legacy recovery: PRAGMA foreign_key_check reports {Violations} violations after the copy", violations);
        }

        return new LegacyDatabaseCopyReport(results, skippedTables, skippedRows, violations);
    }

    private static string? ResolveSourceTable(string targetTable, List<string> legacyTables)
    {
        if (legacyTables.Contains(targetTable, StringComparer.OrdinalIgnoreCase))
        {
            return legacyTables.First(t => string.Equals(t, targetTable, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var pair in LegacyTableNameMap)
        {
            if (string.Equals(pair.Value, targetTable, StringComparison.OrdinalIgnoreCase)
                && legacyTables.Contains(pair.Key, StringComparer.OrdinalIgnoreCase))
            {
                return legacyTables.First(t => string.Equals(t, pair.Key, StringComparison.OrdinalIgnoreCase));
            }
        }

        return null;
    }

    private static long CopyTable(SqliteConnection conn, SqliteTransaction tx, string sourceTable, string targetTable, ILogger? logger)
    {
        var targetColumns = ReadColumnNames(conn, "main", targetTable);
        var sourceColumns = ReadColumnNames(conn, "legacy", sourceTable);

        LegacyColumnNameMap.TryGetValue(targetTable, out var columnMap);

        var pairs = new List<(string Source, string Target)>();
        foreach (var targetColumn in targetColumns)
        {
            var sourceColumn = sourceColumns.FirstOrDefault(c => string.Equals(c, targetColumn, StringComparison.OrdinalIgnoreCase));
            if (sourceColumn == null && columnMap != null)
            {
                var legacyName = columnMap.FirstOrDefault(p => string.Equals(p.Value, targetColumn, StringComparison.OrdinalIgnoreCase)).Key;
                if (legacyName != null)
                {
                    sourceColumn = sourceColumns.FirstOrDefault(c => string.Equals(c, legacyName, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (sourceColumn != null)
            {
                pairs.Add((sourceColumn, targetColumn));
            }
            else
            {
                logger?.LogDebug("Legacy recovery: target column {TargetTable}.{Column} has no source column; default value applies", targetTable, targetColumn);
            }
        }

        if (pairs.Count == 0)
        {
            return 0;
        }

        var targetList = string.Join(", ", pairs.Select(p => Quote(p.Target)));
        var sourceList = string.Join(", ", pairs.Select(p => Quote(p.Source)));
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"INSERT INTO \"main\".{Quote(targetTable)} ({targetList}) SELECT {sourceList} FROM \"legacy\".{Quote(sourceTable)}";
        cmd.ExecuteNonQuery();

        using var countCmd = conn.CreateCommand();
        countCmd.Transaction = tx;
        countCmd.CommandText = "SELECT changes()";
        return Convert.ToInt64(countCmd.ExecuteScalar());
    }

    private static void CopySqliteSequenceIfPresent(SqliteConnection conn, SqliteTransaction tx, IReadOnlyCollection<string> copiedTargetTables, ILogger? logger)
    {
        var mainTables = ReadTableNames(conn, "main");
        var legacyTables = ReadTableNames(conn, "legacy");
        if (!mainTables.Contains("sqlite_sequence", StringComparer.OrdinalIgnoreCase)
            || !legacyTables.Contains("sqlite_sequence", StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (var table in copiedTargetTables)
        {
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = $"INSERT OR REPLACE INTO \"main\".\"sqlite_sequence\" (name, seq) SELECT name, seq FROM \"legacy\".\"sqlite_sequence\" WHERE name = $name";
                var p = cmd.CreateParameter();
                p.ParameterName = "$name";
                p.Value = table;
                cmd.Parameters.Add(p);
                cmd.ExecuteNonQuery();
            }
            catch (SqliteException ex)
            {
                logger?.LogDebug(ex, "Legacy recovery: could not copy sqlite_sequence entry for {Table}", table);
            }
        }
    }

    private static int CountForeignKeyViolations(SqliteConnection conn)
    {
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA foreign_key_check";
            using var reader = cmd.ExecuteReader();
            var count = 0;
            while (reader.Read())
            {
                count++;
            }
            return count;
        }
        catch (SqliteException)
        {
            return -1;
        }
    }

    /// <summary>
    /// Moves a file with a few retries. SQLite connection pooling can keep file handles open briefly
    /// after connections were closed (for example the connection of a failed migration attempt), so
    /// idle pooled connections are cleared before retrying.
    /// </summary>
    /// <param name="source">The source file path.</param>
    /// <param name="target">The target file path.</param>
    private static void MoveFileWithRetry(string source, string target)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(source, target);
                return;
            }
            catch (IOException) when (attempt < maxAttempts)
            {
                SqliteConnection.ClearAllPools();
                Thread.Sleep(200);
            }
        }
    }


    /// <summary>
    /// Deletes a file with a few retries. SQLite connection pooling can keep file handles open briefly,
    /// so idle pooled connections are cleared before retrying.
    /// </summary>
    /// <param name="path">The file path to delete.</param>
    private static void DeleteFileWithRetry(string path)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Delete(path);
                return;
            }
            catch (IOException) when (attempt < maxAttempts)
            {
                SqliteConnection.ClearAllPools();
                Thread.Sleep(200);
            }
            catch (UnauthorizedAccessException) when (attempt < maxAttempts)
            {
                SqliteConnection.ClearAllPools();
                Thread.Sleep(200);
            }
        }
    }

    private static void TryRestoreOriginalFile(string databasePath, string legacyPath, ILogger logger)
    {
        try
        {
            if (File.Exists(databasePath))
            {
                // Partial database of the failed migration/copy attempt - user data only exists in the legacy file.
                DeleteFileWithRetry(databasePath);
            }
            MoveFileWithRetry(legacyPath, databasePath);
            logger.LogInformation("Legacy database restored to original path {DatabasePath}", databasePath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to restore the legacy database to {DatabasePath}; the legacy file remains at {LegacyPath}", databasePath, legacyPath);
        }
    }

    private static bool IsUserTable(string tableName)
        => !tableName.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase)
           && !string.Equals(tableName, MigrationsHistoryTable, StringComparison.OrdinalIgnoreCase);

    private static List<string> ReadTableNames(SqliteConnection conn, string schema)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT name FROM \"{schema}\".sqlite_master WHERE type = 'table'";
        var tables = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            tables.Add(reader.GetString(0));
        }
        return tables;
    }

    private static List<string> ReadColumnNames(SqliteConnection conn, string schema, string table)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT name FROM \"{schema}\".pragma_table_info({QuoteString(table)})";
        var columns = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            columns.Add(reader.GetString(0));
        }
        return columns;
    }

    private static long CountRows(SqliteConnection conn, string table, SqliteTransaction? tx = null, string schema = "legacy")
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT COUNT(*) FROM \"{schema}\".{Quote(table)}";
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    private static void ExecuteNonQuery(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static string Quote(string identifier) => $"\"{identifier.Replace("\"", "\"\"")}\"";
    private static string QuoteString(string value) => $"'{value.Replace("'", "''")}'";
}
