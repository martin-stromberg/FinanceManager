using FinanceManager.Shared.Dtos.Accounts;
using Microsoft.Data.Sqlite;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Prepared integrity-monitor fixture of the visual evidence matrix. Initialization performs the real
/// upgrade reconciliation, damages exactly the carried-forward balance afterwards, restarts with the
/// short-interval monitor and waits until the genuine owner notification exists. Browser tests therefore
/// capture the production notification rendering instead of a mocked row.
/// </summary>
public sealed class ReconciliationVisualIntegrityFixture : IAsyncLifetime
{
    /// <summary>Initialized application fixture used by browser sessions and database probes.</summary>
    /// <value>Die initialisierte Integritäts-Fixture für Browser- und Datenbankprüfungen.</value>
    public ReconciliationIntegrityFixture Inner { get; } = new();

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        await Inner.InitializeAsync().ConfigureAwait(false);
        var content = Inner.LegacyContent!;
        var ct = CancellationToken.None;

        await ReconciliationE2eDatabase.WaitForRunAsync(
            Inner.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            TimeSpan.FromSeconds(90),
            ct).ConfigureAwait(false);

        await ExecuteNonQueryAsync(
            Inner.DatabasePath,
            $"UPDATE Accounts SET CurrentBalance = '255.75' WHERE Id = '{content.AccountId.ToString().ToUpperInvariant()}'",
            ct).ConfigureAwait(false);
        await Inner.StopServerAsync().ConfigureAwait(false);
        await Inner.RestartServerAsync(ReconciliationMonitorEnvironments.ShortIntervalMonitor).ConfigureAwait(false);

        var found = await ReconciliationE2eDatabase.WaitForAsync(async () =>
            await ReconciliationE2eDatabase.GetNotificationAsync(Inner.DatabasePath, content.UserId, "account-integrity:", ct).ConfigureAwait(false) != null,
            TimeSpan.FromSeconds(60),
            ct).ConfigureAwait(false);
        if (!found)
        {
            throw new TimeoutException("The genuine integrity notification did not appear during visual-fixture initialization.");
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await Inner.DisposeAsync().ConfigureAwait(false);
    }

    private static async Task ExecuteNonQueryAsync(string databasePath, string sql, CancellationToken ct)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }
}

/// <summary>
/// Prepared failure fixture of the visual evidence matrix. It uses the documented correction-rejection
/// injection exactly once and stops after the genuine failed run notification exists; unlike the restart
/// scenario it deliberately does not repair the data, so the failure notification remains the visible state.
/// </summary>
public sealed class ReconciliationVisualFailureFixture : IAsyncLifetime
{
    private static readonly IReadOnlyDictionary<string, string> RunnerEnabled = new Dictionary<string, string>
    {
        ["BackgroundTasks__Enabled"] = "true"
    };

    /// <summary>Initialized application fixture used by browser sessions and database probes.</summary>
    /// <value>Die initialisierte Fehler-Wiederaufbau-Fixture für Browser- und Datenbankprüfungen.</value>
    public ReconciliationFailureRebuildFixture Inner { get; } = new();

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        await Inner.InitializeAsync().ConfigureAwait(false);
        var content = Inner.LegacyContent!;
        var ct = CancellationToken.None;

        await ReconciliationE2eDatabase.WaitForRunAsync(
            Inner.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Pending,
            TimeSpan.FromSeconds(30),
            ct).ConfigureAwait(false);
        await Inner.StopServerAsync().ConfigureAwait(false);
        await Inner.MigrateToCurrentAndInstallCorrectionRejectionTriggerAsync(ct).ConfigureAwait(false);
        await Inner.RestartServerAsync(RunnerEnabled).ConfigureAwait(false);
        await ReconciliationE2eDatabase.WaitForRunAsync(
            Inner.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Failed,
            TimeSpan.FromSeconds(90),
            ct).ConfigureAwait(false);

        var found = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            var notifications = await ReconciliationE2eDatabase.GetReconciliationNotificationsAsync(Inner.DatabasePath, content.UserId, ct).ConfigureAwait(false);
            return notifications.Any(n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith("account-reconciliation:failed:", StringComparison.Ordinal));
        }, TimeSpan.FromSeconds(30), ct).ConfigureAwait(false);
        if (!found)
        {
            throw new TimeoutException("The genuine reconciliation failure notification did not appear during visual-fixture initialization.");
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await Inner.DisposeAsync().ConfigureAwait(false);
    }
}
