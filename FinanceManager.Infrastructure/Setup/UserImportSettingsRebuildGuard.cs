using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Setup;

/// <summary>
/// Snapshot of user import and analysis settings that must survive the historical
/// <c>FixUserImportSplitSettings</c> SQLite table rebuild.
/// </summary>
public sealed class UserImportSettingsSnapshot
{
    internal UserImportSettingsSnapshot(IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
    {
        Columns = columns;
        Rows = rows;
    }

    /// <summary>Gets the preserved column names, excluding the user id.</summary>
    public IReadOnlyList<string> Columns { get; }

    /// <summary>Gets the preserved rows. Each row contains <c>Id</c> plus the preserved columns.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows { get; }
}

/// <summary>
/// Preserves user settings around the already published <c>FixUserImportSplitSettings</c> migration.
/// That migration rebuilds <c>AspNetUsers</c> on SQLite and copies only the base identity columns;
/// installations that received the import settings through the former runtime patcher would otherwise
/// lose non-default values when upgrading from pre-v1.20 databases. The guard performs no schema change:
/// it reads the values before migration and writes them back afterwards.
/// </summary>
public static class UserImportSettingsRebuildGuard
{
    /// <summary>The migration id of the historical SQLite user table rebuild.</summary>
    public const string RebuildMigrationId = "20251028190000_FixUserImportSplitSettings";

    private static readonly string[] PreservableColumns =
    {
        "ImportSplitMode",
        "ImportMaxEntriesPerDraft",
        "ImportMinEntriesPerDraft",
        "ImportMonthlySplitThreshold",
        "BenchmarkSecurityId",
        "RiskFreeRate",
        "ShowSharpeRatio",
        "SymbolAttachmentId",
        "MassImportDialogPolicy",
        "KnownContactAutoCreateEnabled"
    };

    /// <summary>
    /// Captures preservable user settings when the historical rebuild migration is still pending.
    /// Returns <c>null</c> when the migration is not pending, the user table is absent or none of the
    /// runtime-patched columns exists.
    /// </summary>
    /// <param name="db">The application database context.</param>
    /// <param name="logger">Logger for diagnostics.</param>
    /// <returns>A snapshot of the preservable values, or <c>null</c> when no preservation is needed.</returns>
    public static UserImportSettingsSnapshot? CaptureIfRebuildPending(AppDbContext db, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(logger);

        var pending = db.Database.GetPendingMigrations();
        if (!pending.Contains(RebuildMigrationId, StringComparer.Ordinal))
        {
            return null;
        }

        var conn = db.Database.GetDbConnection();
        var closeAfterUse = conn.State == ConnectionState.Closed;
        if (closeAfterUse)
        {
            conn.Open();
        }

        try
        {
            var existingColumns = ReadColumns(conn, "AspNetUsers");
            if (existingColumns.Count == 0 || !existingColumns.Contains("Id", StringComparer.OrdinalIgnoreCase))
            {
                return null;
            }

            var columns = PreservableColumns
                .Where(c => existingColumns.Contains(c, StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (columns.Count == 0)
            {
                return null;
            }

            var rows = new List<IReadOnlyDictionary<string, object?>>();
            using (var cmd = conn.CreateCommand())
            {
                var selectColumns = string.Join(", ", new[] { "Id" }.Concat(columns).Select(Quote));
                cmd.CommandText = $"SELECT {selectColumns} FROM {Quote("AspNetUsers")}";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Id"] = reader.GetValue(0)
                    };
                    for (var i = 0; i < columns.Count; i++)
                    {
                        var value = reader.GetValue(i + 1);
                        row[columns[i]] = value == DBNull.Value ? null : value;
                    }
                    rows.Add(row);
                }
            }

            if (rows.Count == 0)
            {
                return null;
            }

            logger.LogWarning(
                "Preserving {ColumnCount} user settings columns for {RowCount} users across migration {MigrationId}",
                columns.Count,
                rows.Count,
                RebuildMigrationId);
            return new UserImportSettingsSnapshot(columns, rows);
        }
        finally
        {
            if (closeAfterUse)
            {
                conn.Close();
            }
        }
    }

    /// <summary>
    /// Creates a conservative file copy of the database before the destructive SQLite table rebuild.
    /// The copy is an emergency artifact only; the in-memory snapshot remains the primary restore path.
    /// </summary>
    /// <param name="databasePath">The database file path.</param>
    /// <param name="logger">Logger for diagnostics.</param>
    /// <returns>The backup file path, or <c>null</c> when the source file does not exist.</returns>
    public static string? CreatePreMigrationBackup(string databasePath, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        if (!File.Exists(databasePath))
        {
            return null;
        }

        SqliteConnection.ClearAllPools();
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var backupPath = $"{databasePath}.before-usersettings-rebuild-{timestamp}";
        var counter = 1;
        while (File.Exists(backupPath))
        {
            backupPath = $"{databasePath}.before-usersettings-rebuild-{timestamp}-{counter}";
            counter++;
        }

        File.Copy(databasePath, backupPath);
        logger.LogWarning("Created pre-migration database backup {BackupPath} before running {MigrationId}", backupPath, RebuildMigrationId);
        return backupPath;
    }

    /// <summary>
    /// Restores a previously captured snapshot after the rebuild migration has completed.
    /// Restore failures are deliberately fatal to startup instead of silently accepting data loss.
    /// </summary>
    /// <param name="snapshot">The captured snapshot.</param>
    /// <param name="db">The application database context.</param>
    /// <param name="logger">Logger for diagnostics.</param>
    public static void RestoreAfterMigration(UserImportSettingsSnapshot? snapshot, AppDbContext db, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(logger);
        if (snapshot == null || snapshot.Rows.Count == 0 || snapshot.Columns.Count == 0)
        {
            return;
        }

        var conn = db.Database.GetDbConnection();
        var closeAfterUse = conn.State == ConnectionState.Closed;
        if (closeAfterUse)
        {
            conn.Open();
        }

        try
        {
            var targetColumns = ReadColumns(conn, "AspNetUsers");
            var columns = snapshot.Columns
                .Where(c => targetColumns.Contains(c, StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (columns.Count != snapshot.Columns.Count)
            {
                throw new InvalidOperationException("The migrated AspNetUsers table does not contain all preserved settings columns.");
            }

            using var tx = conn.BeginTransaction();
            foreach (var row in snapshot.Rows)
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                var assignments = string.Join(", ", columns.Select((c, i) => $"{Quote(c)} = $v{i}"));
                cmd.CommandText = $"UPDATE {Quote("AspNetUsers")} SET {assignments} WHERE {Quote("Id")} = $id";

                var idParameter = cmd.CreateParameter();
                idParameter.ParameterName = "$id";
                idParameter.Value = row["Id"] ?? DBNull.Value;
                cmd.Parameters.Add(idParameter);

                for (var i = 0; i < columns.Count; i++)
                {
                    var parameter = cmd.CreateParameter();
                    parameter.ParameterName = $"$v{i}";
                    parameter.Value = row.TryGetValue(columns[i], out var value) ? value ?? DBNull.Value : DBNull.Value;
                    cmd.Parameters.Add(parameter);
                }

                var updated = cmd.ExecuteNonQuery();
                if (updated != 1)
                {
                    throw new InvalidOperationException($"Could not restore preserved user settings for user id '{row["Id"]}'.");
                }
            }
            tx.Commit();
            logger.LogInformation("Restored preserved user settings for {RowCount} users after migration {MigrationId}", snapshot.Rows.Count, RebuildMigrationId);
        }
        finally
        {
            if (closeAfterUse)
            {
                conn.Close();
            }
        }
    }

    private static List<string> ReadColumns(IDbConnection connection, string table)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT name FROM pragma_table_info('{table.Replace("'", "''")}')";
        var columns = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            columns.Add(reader.GetString(0));
        }
        return columns;
    }

    private static string Quote(string identifier) => $"\"{identifier.Replace("\"", "\"\"")}\"";
}
