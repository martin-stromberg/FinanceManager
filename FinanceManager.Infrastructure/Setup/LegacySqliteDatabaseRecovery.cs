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

    private static string ComputeLegacyFileName(string databasePath)
    {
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
        return candidate;
    }

    private static string GetStateFilePath(string databasePath) => databasePath + ".recovery-state";

    /// <summary>
    /// Writes the recovery state file atomically: temporary file, flush, rename. The state file
    /// contains the absolute path of the renamed legacy file and proves that an interruption
    /// happened between rename and completed copy.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="legacyPath">Zielpfad der umbenannten Legacy-Datenbankdatei.</param>
    private static void WriteStateFile(string databasePath, string legacyPath)
    {
        var statePath = GetStateFilePath(databasePath);
        var tempPath = statePath + ".tmp";
        File.WriteAllText(tempPath, legacyPath);
        if (File.Exists(statePath))
        {
            File.Delete(statePath);
        }
        File.Move(tempPath, statePath);
    }

    private static void DeleteStateFile(string databasePath, ILogger logger)
    {
        var statePath = GetStateFilePath(databasePath);
        if (!File.Exists(statePath))
        {
            return;
        }
        try
        {
            File.Delete(statePath);
        }
        catch (Exception ex)
        {
            // a remaining state file is cleaned up by the next start (resume logic); not fatal
            logger.LogWarning(ex, "Deleting the recovery state file {StateFilePath} failed; the next start will reconcile it", statePath);
        }
    }

    /// <summary>
    /// Flushes the write-ahead log into the database file so the file alone carries all data and no
    /// <c>-wal</c> file remains at the old name. Throws when the checkpoint fails.
    /// </summary>
    /// <param name="databasePath">Database file path.</param>
    public static void CheckpointWal(string databasePath)
    {
        SqliteConnection.ClearAllPools();
        using var conn = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Pooling = false
        }.ConnectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
        cmd.ExecuteNonQuery();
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

        // 1) finish the write-ahead log so the file alone carries every row; failure aborts before any change
        try
        {
            CheckpointWal(databasePath);
        }
        catch (Exception ex)
        {
            throw new LegacyDatabaseRecoveryException(
                $"Finishing the write-ahead log of '{databasePath}' failed; the recovery was not started and nothing was changed.", ex);
        }

        // 2) unique legacy name, then the state file - written before the rename so an interruption is resumable
        var legacyPath = ComputeLegacyFileName(databasePath);
        WriteStateFile(databasePath, legacyPath);

        try
        {
            MoveFileWithRetry(databasePath, legacyPath);
        }
        catch (Exception ex)
        {
            // the rename never happened, so the original is untouched and no resume state is needed
            DeleteStateFile(databasePath, logger);
            throw new LegacyDatabaseRecoveryException(
                $"Renaming the legacy database '{databasePath}' failed before the recovery started; nothing was changed.", ex);
        }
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
            if (TryRestoreOriginalFile(databasePath, legacyPath, logger))
            {
                DeleteStateFile(databasePath, logger);
            }
            throw new LegacyDatabaseRecoveryException(
                $"Creating a fresh migrated database at '{databasePath}' failed. The legacy database was restored to its original path.");
        }

        try
        {
            var report = CopyData(legacyPath, databasePath, logger);
            DeleteStateFile(databasePath, logger);
            return report;
        }
        catch (LegacyDatabaseRecoveryException)
        {
            if (TryRestoreOriginalFile(databasePath, legacyPath, logger))
            {
                DeleteStateFile(databasePath, logger);
            }
            throw;
        }
        catch (Exception ex)
        {
            if (TryRestoreOriginalFile(databasePath, legacyPath, logger))
            {
                DeleteStateFile(databasePath, logger);
            }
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
                    // migration-owned singleton marker: the freshly migrated database already carries the correct
                    // open marker row; copying it would collide on the singleton id and must never overwrite it
                    if (string.Equals(targetTable, "AccountReconciliationBootstraps", StringComparison.OrdinalIgnoreCase))
                    {
                        logger?.LogInformation("Legacy recovery: table {Table} is migration-owned bookkeeping and is excluded from the copy", targetTable);
                        continue;
                    }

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

    /// <summary>
    /// Classification of a database file for the interrupted-recovery resume logic.
    /// </summary>
    public enum LegacyDatabaseFileClass
    {
        /// <summary>The file does not exist.</summary>
        Missing,
        /// <summary>The file exists but cannot be read (locked, damaged, not a SQLite database).</summary>
        NotReadable,
        /// <summary>Readable legacy database: user tables, but no usable EF migrations history.</summary>
        Legacy,
        /// <summary>Readable migrated database with EF history and at least one user; proves the copy completed.</summary>
        Complete,
        /// <summary>Any other readable database, including one without tables.</summary>
        Incomplete
    }

    /// <summary>
    /// Result of the interrupted-recovery resume evaluation.
    /// </summary>
    /// <param name="StartupMayContinue">Whether the startup may continue.</param>
    /// <param name="AbortMessage">Operator-facing message when the startup must abort; otherwise <c>null</c>.</param>
    /// <value>Bewertung, ob der Start nach einer unterbrochenen Recovery fortgesetzt werden darf.</value>
    public sealed record LegacyRecoveryResumeResult(bool StartupMayContinue, string? AbortMessage)
    {
        /// <summary>The startup may continue.</summary>
        /// <remarks>Der Konstantenwert steht für <c>StartupMayContinue = true</c>. <![CDATA[<param name="true">Legt fest, dass der Start fortgesetzt werden darf.</param>]]></remarks>
        /// <remarks>Der Konstantenwert steht für eine leere Abbruchmeldung mit <c>AbortMessage = null</c>. <![CDATA[<param name="null">Steht für das Fehlen einer Abbruchmeldung.</param>]]></remarks>
        /// <value>Vordefiniertes Ergebnis für eine zulässige Startfortsetzung.</value>
        public static readonly LegacyRecoveryResumeResult Continue = new(true, null);
    }

    /// <summary>
    /// Classifies a database file for the resume logic.
    /// </summary>
    /// <param name="databasePath">Database file path.</param>
    /// <returns>The file classification.</returns>
    public static LegacyDatabaseFileClass ClassifyDatabase(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            return LegacyDatabaseFileClass.Missing;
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
            var hasHistory = tables.Contains(MigrationsHistoryTable, StringComparer.OrdinalIgnoreCase);
            var historyCount = 0L;
            if (hasHistory)
            {
                using var countCmd = conn.CreateCommand();
                countCmd.CommandText = "SELECT COUNT(*) FROM \"" + MigrationsHistoryTable + "\"";
                historyCount = Convert.ToInt64(countCmd.ExecuteScalar());
            }

            var isLegacy = userTables.Count > 0 && historyCount == 0;
            if (isLegacy)
            {
                return LegacyDatabaseFileClass.Legacy;
            }

            if (hasHistory && historyCount > 0 && tables.Contains("AspNetUsers", StringComparer.OrdinalIgnoreCase))
            {
                using var userCmd = conn.CreateCommand();
                userCmd.CommandText = "SELECT COUNT(*) FROM \"AspNetUsers\"";
                if (Convert.ToInt64(userCmd.ExecuteScalar()) > 0)
                {
                    return LegacyDatabaseFileClass.Complete;
                }
            }

            return LegacyDatabaseFileClass.Incomplete;
        }
        catch (Exception)
        {
            // locked, damaged or not a SQLite database at all
            return LegacyDatabaseFileClass.NotReadable;
        }
    }

    /// <summary>
    /// Evaluates a leftover recovery state file of an interrupted legacy recovery and, where safely
    /// possible, restores a repeatable starting point. Implements the state table Z1 to Z6 of the
    /// recovery design: the original file is never discarded, and ambiguous states abort the startup
    /// with an operator-facing message instead of changing anything.
    /// </summary>
    /// <param name="databasePath">Original database file path.</param>
    /// <param name="logger">Logger for diagnostics.</param>
    /// <returns>Whether the startup may continue, plus the abort message when it may not.</returns>
    public static LegacyRecoveryResumeResult ResumeInterruptedRecovery(string databasePath, ILogger logger)
    {
        var statePath = GetStateFilePath(databasePath);
        if (!File.Exists(statePath))
        {
            return LegacyRecoveryResumeResult.Continue;
        }

        var dbClass = ClassifyDatabase(databasePath);

        string? legacyPath = null;
        try
        {
            var content = File.ReadAllText(statePath).Trim();
            if (!string.IsNullOrEmpty(content))
            {
                legacyPath = content;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Recovery state file {StateFilePath} is not readable", statePath);
        }

        if (legacyPath == null)
        {
            // unreadable state file: only continue when the database at the old place is self-explanatory
            if (dbClass is LegacyDatabaseFileClass.Complete or LegacyDatabaseFileClass.Legacy)
            {
                DeleteStateFile(databasePath, logger);
                return LegacyRecoveryResumeResult.Continue;
            }
            return new LegacyRecoveryResumeResult(false,
                $"The recovery state file '{statePath}' is unreadable and the database at '{databasePath}' is incomplete. " +
                "To start without the legacy data, remove the state file and the incomplete database file.");
        }

        // Z1: the database at the old place is not readable - never change anything
        if (dbClass == LegacyDatabaseFileClass.NotReadable)
        {
            return new LegacyRecoveryResumeResult(false,
                $"The database '{databasePath}' is not readable (locked or damaged). The startup is aborted without any change; " +
                "the check repeats at every start and continues once the file is readable again.");
        }

        // Z2: copy completed, only the state file could not be deleted
        if (dbClass == LegacyDatabaseFileClass.Complete)
        {
            logger.LogInformation("Database {DatabasePath} is complete; removing leftover recovery state file", databasePath);
            DeleteStateFile(databasePath, logger);
            return LegacyRecoveryResumeResult.Continue;
        }

        var legacyExists = File.Exists(legacyPath);
        var legacyClass = legacyExists ? ClassifyDatabase(legacyPath) : LegacyDatabaseFileClass.Missing;

        // Z3: original still in place, no renamed file - accept the original and restart the recovery
        if (dbClass == LegacyDatabaseFileClass.Legacy && !legacyExists)
        {
            logger.LogWarning("Recovery state file without renamed legacy file; the original database is accepted and the recovery restarts");
            DeleteStateFile(databasePath, logger);
            return LegacyRecoveryResumeResult.Continue;
        }

        // Z4: interrupted after the rename - the legacy file always wins over anything at the old place
        if ((dbClass is LegacyDatabaseFileClass.Missing or LegacyDatabaseFileClass.Incomplete or LegacyDatabaseFileClass.Legacy)
            && legacyClass == LegacyDatabaseFileClass.Legacy)
        {
            logger.LogWarning("Interrupted legacy recovery detected; restoring legacy file {LegacyPath} to {DatabasePath}", legacyPath, databasePath);
            if (File.Exists(databasePath))
            {
                DeleteFileWithRetry(databasePath);
            }
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                if (File.Exists(databasePath + suffix))
                {
                    DeleteFileWithRetry(databasePath + suffix);
                }
            }
            try
            {
                CheckpointWal(legacyPath);
            }
            catch (Exception ex)
            {
                return new LegacyRecoveryResumeResult(false,
                    $"Finishing the write-ahead log of the legacy file '{legacyPath}' failed; nothing was changed. " +
                    "The check repeats at every start and continues once the file is readable again. Cause: " + ex.Message);
            }
            MoveFileWithRetry(legacyPath, databasePath);
            DeleteStateFile(databasePath, logger);
            return LegacyRecoveryResumeResult.Continue;
        }

        // Z5: neither the database nor the renamed legacy file exists - only external intervention can fix this
        if ((dbClass is LegacyDatabaseFileClass.Missing or LegacyDatabaseFileClass.Incomplete) && !legacyExists)
        {
            return new LegacyRecoveryResumeResult(false,
                $"Neither the database '{databasePath}' nor the expected legacy file '{legacyPath}' exists. " +
                "The startup is aborted without any change; restore the legacy file to the named path or, to start without the legacy data, " +
                "remove the state file and the incomplete database file.");
        }

        // Z6: the renamed file exists but is not a readable legacy database
        return new LegacyRecoveryResumeResult(false,
            $"The legacy file '{legacyPath}' named in the recovery state file is not a readable legacy database (locked, damaged or externally modified). " +
            "The startup is aborted without any change; the check repeats at every start and continues once the file is readable again. " +
            $"To start without the legacy data, remove the state file '{statePath}' and the incomplete database file.");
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

    private static bool TryRestoreOriginalFile(string databasePath, string legacyPath, ILogger logger)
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
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to restore the legacy database to {DatabasePath}; the legacy file remains at {LegacyPath}", databasePath, legacyPath);
            return false;
        }
    }

    private static bool IsUserTable(string tableName)
        => !tableName.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase)
           && !string.Equals(tableName, MigrationsHistoryTable, StringComparison.OrdinalIgnoreCase)
           && !string.Equals(tableName, "__EFMigrationsLock", StringComparison.OrdinalIgnoreCase);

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
