using FinanceManager.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Specialized <see cref="PlaywrightWebAppFixture"/> for the account reconciliation upgrade
/// scenarios: before the server starts for the first time, the database file is built at the
/// migration state immediately before the reconciliation feature (<see cref="LegacyDatabaseBuilder.TargetMigration"/>)
/// and seeded with synthetic users, accounts with deliberately wrong balances and postings - without
/// EF migration bookkeeping, exactly like a real pre-feature production database. The first server
/// start then performs the upgrade path end to end (legacy recovery, migration, bootstrap,
/// reconciliation run) as a real process.
/// <para>
/// For the failure scenario the fixture can, while the server is stopped, migrate the database fully
/// and install a test trigger that rejects the correction write of protocol entries while the
/// capture (their insertion) stays possible; the same state provides the open run for the interrupted
/// restore scenario. The trigger must be removed before a restart that is supposed to complete the
/// run - otherwise the resumed correction keeps failing by design.
/// </para>
/// </summary>
public class ReconciliationUpgradeWebAppFixture : PlaywrightWebAppFixture
{
    /// <summary>Creates the upgrade fixture with the standard server environment.</summary>
    public ReconciliationUpgradeWebAppFixture()
    {
    }

    /// <summary>
    /// Creates the upgrade fixture with additional server environment values for specialized process
    /// scenarios (for example a background runner that stays disabled until a controlled restart).
    /// </summary>
    /// <param name="serverEnvironment">Additional environment variables of the server process.</param>
    private protected ReconciliationUpgradeWebAppFixture(IReadOnlyDictionary<string, string> serverEnvironment)
        : base(serverEnvironment)
    {
    }

    /// <summary>Name of the test trigger rejecting updates of protocol entries.</summary>
    public const string CorrectionRejectionTriggerName = "e2e_reject_protocol_correction";

    /// <summary>
    /// Ids and values of the seeded legacy content, available once the fixture is initialized.
    /// Internal because the builder result type is internal to the shared test helpers; the E2E
    /// tests consuming it live in this same assembly.
    /// </summary>
    internal LegacyDatabaseBuilder.LegacyDatabaseContent? LegacyContent { get; private set; }

    private string? _legacySnapshotPath;

    /// <inheritdoc />
    protected override async Task PrepareDatabaseAsync(string databasePath, CancellationToken ct)
    {
        LegacyContent = await LegacyDatabaseBuilder.BuildAsync(
            databasePath,
            ct,
            CustomizeLegacyDatabaseAsync).ConfigureAwait(false);

        // Keep a byte-for-byte copy of the untouched pre-feature database. Process-end scenarios can
        // restore it between retries while the server is stopped; the first server start itself must
        // of course run against the real file, not this copy.
        _legacySnapshotPath = databasePath + ".preupgrade-snapshot";
        File.Copy(databasePath, _legacySnapshotPath, overwrite: true);
    }

    /// <summary>
    /// Restores the untouched legacy database snapshot over the current database file, removing WAL
    /// companions and recovery leftovers of earlier attempts. Must be called while the server is
    /// stopped. Used by timing-sensitive process-end scenarios when an attempt arrived too late and
    /// the plan allows the attempt to be discarded and repeated.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the legacy file has been restored.</returns>
    public Task RestoreLegacyDatabaseSnapshotAsync(CancellationToken ct = default)
    {
        EnsureServerStopped();
        if (string.IsNullOrWhiteSpace(_legacySnapshotPath) || !File.Exists(_legacySnapshotPath))
        {
            throw new InvalidOperationException("The legacy database snapshot is not available.");
        }

        ct.ThrowIfCancellationRequested();
        foreach (var artifact in new[] { DatabasePath, DatabasePath + "-wal", DatabasePath + "-shm", DatabasePath + ".recovery-state" })
        {
            if (File.Exists(artifact))
            {
                File.Delete(artifact);
            }
        }

        var directory = Path.GetDirectoryName(DatabasePath)!;
        var legacyPrefix = Path.GetFileNameWithoutExtension(DatabasePath) + ".legacy-";
        foreach (var leftover in Directory.EnumerateFiles(directory, legacyPrefix + "*"))
        {
            File.Delete(leftover);
        }

        File.Copy(_legacySnapshotPath, DatabasePath, overwrite: true);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Hook for scenario fixtures to add users, accounts, postings and aggregate rows on the
    /// pre-feature schema before the migration bookkeeping is removed. Runs inside the same legacy
    /// database build, after the standard divergent account has been saved.
    /// </summary>
    /// <param name="db">Open context against the legacy database.</param>
    /// <param name="content">Ids and values of the standard legacy content.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the customization is added to the context.</returns>
    private protected virtual Task CustomizeLegacyDatabaseAsync(
        AppDbContext db,
        LegacyDatabaseBuilder.LegacyDatabaseContent content,
        CancellationToken ct)
        => Task.CompletedTask;

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync().ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(_legacySnapshotPath) && File.Exists(_legacySnapshotPath))
        {
            try
            {
                File.Delete(_legacySnapshotPath);
            }
            catch
            {
                // Best-effort cleanup only.
            }
        }
    }

    /// <summary>
    /// Migrates the database file fully to the current schema and installs the correction rejection
    /// trigger. Must be called while the server is stopped (<see cref="PlaywrightWebAppFixture.StopServerAsync"/>):
    /// the migration runs outside the application process on purpose, so the next start faces a fully
    /// migrated database whose bootstrap capture can insert protocol entries while every correction
    /// write of those entries is rejected by the trigger.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the migration and the trigger installation are done.</returns>
    public async Task MigrateToCurrentAndInstallCorrectionRejectionTriggerAsync(CancellationToken ct = default)
    {
        EnsureServerStopped();

        var connectionString = $"Data Source={DatabasePath};Pooling=False";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;
        await using (var db = new AppDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync(targetMigration: null, cancellationToken: ct).ConfigureAwait(false);
        }

        await ExecuteNonQueryAsync(
            $"""
            CREATE TABLE IF NOT EXISTS E2ECorrectionRejectionControl (Enabled INTEGER NOT NULL);
            DELETE FROM E2ECorrectionRejectionControl;
            INSERT INTO E2ECorrectionRejectionControl (Enabled) VALUES (1);
            CREATE TRIGGER IF NOT EXISTS {CorrectionRejectionTriggerName}
            BEFORE UPDATE ON AccountReconciliationEntries
            WHEN EXISTS (SELECT 1 FROM E2ECorrectionRejectionControl WHERE Enabled = 1)
            BEGIN
                SELECT RAISE(ABORT, 'e2e: protocol correction rejected by test trigger');
            END
            """, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Removes the correction rejection trigger, so a subsequent restart can complete the
    /// reconciliation run. Must be called while the server is stopped.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the trigger is dropped.</returns>
    public async Task RemoveCorrectionRejectionTriggerAsync(CancellationToken ct = default)
    {
        EnsureServerStopped();
        await ExecuteNonQueryAsync(
            $"DROP TRIGGER IF EXISTS {CorrectionRejectionTriggerName}; DROP TABLE IF EXISTS E2ECorrectionRejectionControl",
            ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Enables or disables the correction rejection trigger without changing the schema. Unlike the
    /// trigger installation/removal this is safe while the server runs, because it is a tiny control-row
    /// write and lets failure-injection scenarios restore legitimate writes before a manual user action.
    /// </summary>
    /// <param name="enabled">Whether correction writes should be rejected.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the control row has been written.</returns>
    public async Task SetCorrectionRejectionEnabledAsync(bool enabled, CancellationToken ct = default)
    {
        await ExecuteNonQueryAsync(
            $"DELETE FROM E2ECorrectionRejectionControl; INSERT INTO E2ECorrectionRejectionControl (Enabled) VALUES ({(enabled ? 1 : 0)})",
            ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Whether correction rejection is currently enabled in the trigger control row.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the trigger exists and rejection is enabled.</returns>
    public async Task<bool> CorrectionRejectionEnabledAsync(CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM E2ECorrectionRejectionControl WHERE Enabled = 1";
        var count = (long)(await command.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
        return count > 0;
    }

    /// <summary>
    /// Whether the correction rejection trigger currently exists in the database file.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the trigger exists.</returns>
    public async Task<bool> CorrectionRejectionTriggerExistsAsync(CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'trigger' AND name = $name";
        command.Parameters.AddWithValue("$name", CorrectionRejectionTriggerName);
        var count = (long)(await command.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
        return count > 0;
    }

    private void EnsureServerStopped()
    {
        if (IsServerProcessActive)
        {
            // Migrating or altering the schema underneath a running host would race its own
            // connections, so these operations are valid only between StopServerAsync and
            // RestartServerAsync.
            throw new InvalidOperationException("The server must be stopped before the database is migrated or the trigger state is changed.");
        }
    }

    private async Task ExecuteNonQueryAsync(string sql, CancellationToken ct)
    {
        await using var connection = new SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }
}
