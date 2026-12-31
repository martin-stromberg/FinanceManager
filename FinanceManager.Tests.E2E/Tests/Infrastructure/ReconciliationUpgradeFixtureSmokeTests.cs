using Microsoft.Data.Sqlite;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Smoke test for the E2E reconciliation infrastructure (tasks 152-155): the
/// <see cref="ReconciliationUpgradeWebAppFixture"/> places a legacy database before the first server
/// start, the integrity monitor is disabled by default, stopping and restarting the server continues
/// on the same database file and base URL with a selectable environment, and the correction
/// rejection trigger installs and removes cleanly. Runs as a single ordered fact because every step
/// mutates the shared server state of the fixture.
/// </summary>
public sealed class ReconciliationUpgradeFixtureSmokeTests : IClassFixture<ReconciliationUpgradeWebAppFixture>
{
    private readonly ReconciliationUpgradeWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReconciliationUpgradeFixtureSmokeTests"/> class.
    /// </summary>
    /// <param name="fixture">The upgrade fixture owning the server and database.</param>
    public ReconciliationUpgradeFixtureSmokeTests(ReconciliationUpgradeWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Full ordered smoke sequence over the upgrade fixture lifecycle.
    /// </summary>
    [Fact]
    public async Task UpgradeFixture_ShouldBootLegacyDatabase_AndRestartWithSameDatabase()
    {
        // (1) The preparation hook placed the legacy database before the first server start.
        Assert.NotNull(_fixture.LegacyContent);

        // (2) The integrity monitor is disabled by default in the E2E harness: the product logs the
        // disabled monitor as a startup warning.
        var initialLogs = _fixture.GetServerLogs();
        Assert.Contains("Account integrity monitor is disabled", initialLogs);

        // (3) The first start upgraded the legacy file: the reconciliation migration is recorded in
        // the same database file the server uses.
        Assert.True(await ScalarExistsAsync(
            "SELECT COUNT(*) FROM __EFMigrationsHistory WHERE MigrationId LIKE '%AddAccountReconciliation'"));

        // (4) The bootstrap run captured protocol entries for the legacy account - proof that the
        // server really processed the prepared database end to end. Polled because the background
        // task completes asynchronously after the readiness probe.
        var entriesAppeared = await PollAsync(async () =>
            await ScalarExistsAsync("SELECT COUNT(*) FROM AccountReconciliationEntries"), TimeSpan.FromSeconds(60));
        Assert.True(entriesAppeared, "No reconciliation protocol entries appeared in the upgraded database.");

        // (5) Stop the server; the database file must survive untouched.
        var baseUrlBefore = _fixture.BaseUrl;
        var dbPath = _fixture.DatabasePath;
        var userCountBefore = await ScalarLongAsync("SELECT COUNT(*) FROM AspNetUsers");
        await _fixture.StopServerAsync();
        Assert.True(File.Exists(dbPath), "The database file must survive the server stop.");

        // (6) With the server stopped: fully migrate, install the correction rejection trigger and
        // prove it rejects the correction write of protocol entries while removal restores it.
        await _fixture.MigrateToCurrentAndInstallCorrectionRejectionTriggerAsync(TestContext.Current.CancellationToken);
        Assert.True(await _fixture.CorrectionRejectionTriggerExistsAsync(TestContext.Current.CancellationToken));

        var entryId = await ScalarTextAsync("SELECT hex(Id) FROM AccountReconciliationEntries LIMIT 1");
        Assert.False(string.IsNullOrWhiteSpace(entryId), "Expected at least one protocol entry for the trigger proof.");
        await using (var connection = await OpenAsync())
        {
            await using var rejected = connection.CreateCommand();
            rejected.CommandText = "UPDATE AccountReconciliationEntries SET RunId = RunId WHERE hex(Id) = $id";
            rejected.Parameters.AddWithValue("$id", entryId);
            var exception = await Assert.ThrowsAnyAsync<SqliteException>(() => rejected.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
            Assert.Contains("e2e: protocol correction rejected", exception.Message);
        }

        // Conditional failure injection: disabling the tiny control row must make legitimate protocol
        // status transitions possible again while the trigger object remains installed. Enabling it
        // again restores the rejection. This is the property the F12 restart scenario relies on.
        await _fixture.SetCorrectionRejectionEnabledAsync(false, TestContext.Current.CancellationToken);
        Assert.False(await _fixture.CorrectionRejectionEnabledAsync(TestContext.Current.CancellationToken));
        await using (var connection = await OpenAsync())
        {
            await using var acceptedWhileInstalled = connection.CreateCommand();
            acceptedWhileInstalled.CommandText = "UPDATE AccountReconciliationEntries SET RunId = RunId WHERE hex(Id) = $id";
            acceptedWhileInstalled.Parameters.AddWithValue("$id", entryId);
            await acceptedWhileInstalled.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }
        await _fixture.SetCorrectionRejectionEnabledAsync(true, TestContext.Current.CancellationToken);
        Assert.True(await _fixture.CorrectionRejectionEnabledAsync(TestContext.Current.CancellationToken));
        await using (var connection = await OpenAsync())
        {
            await using var rejectedAgain = connection.CreateCommand();
            rejectedAgain.CommandText = "UPDATE AccountReconciliationEntries SET RunId = RunId WHERE hex(Id) = $id";
            rejectedAgain.Parameters.AddWithValue("$id", entryId);
            await Assert.ThrowsAnyAsync<SqliteException>(() => rejectedAgain.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
        }

        await _fixture.RemoveCorrectionRejectionTriggerAsync(TestContext.Current.CancellationToken);
        Assert.False(await _fixture.CorrectionRejectionTriggerExistsAsync(TestContext.Current.CancellationToken));
        await using (var connection = await OpenAsync())
        {
            await using var accepted = connection.CreateCommand();
            accepted.CommandText = "UPDATE AccountReconciliationEntries SET RunId = RunId WHERE hex(Id) = $id";
            accepted.Parameters.AddWithValue("$id", entryId);
            await accepted.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        // (7) Restart with the same database and a selectable environment: the monitor is enabled
        // for this restart with shortened intervals.
        await _fixture.RestartServerAsync(new Dictionary<string, string>
        {
            ["Workers__AccountIntegrityMonitor__Enabled"] = "true",
            ["Workers__AccountIntegrityMonitor__InitialDelaySeconds"] = "5",
            ["Workers__AccountIntegrityMonitor__IntervalSeconds"] = "30",
        });

        // (8) Same base URL, same persistent state - and the restart environment took effect, so the
        // disabled-monitor warning of the default configuration does not appear after the restart.
        Assert.Equal(baseUrlBefore, _fixture.BaseUrl);
        var userCountAfter = await ScalarLongAsync("SELECT COUNT(*) FROM AspNetUsers");
        Assert.Equal(userCountBefore, userCountAfter);
        Assert.True(userCountAfter > 0, "The upgraded database must still carry its users after the restart.");

        var restartOffset = initialLogs.Length;
        var restartLogs = await _fixture.WaitForServerLogsSinceAsync(
            restartOffset, logs => logs.Contains("Now listening on", StringComparison.Ordinal), TimeSpan.FromSeconds(30));
        Assert.DoesNotContain("Account integrity monitor is disabled", restartLogs);
    }

    private async Task<SqliteConnection> OpenAsync()
    {
        var connection = new SqliteConnection($"Data Source={_fixture.DatabasePath};Pooling=False");
        await connection.OpenAsync();
        return connection;
    }

    private async Task<bool> ScalarExistsAsync(string sql) => await ScalarLongAsync(sql) > 0;

    private async Task<long> ScalarLongAsync(string sql)
    {
        await using var connection = await OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)(await command.ExecuteScalarAsync() ?? 0L);
    }

    private async Task<string?> ScalarTextAsync(string sql)
    {
        await using var connection = await OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync() as string;
    }

    private static async Task<bool> PollAsync(Func<Task<bool>> condition, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                if (await condition())
                {
                    return true;
                }
            }
            catch (SqliteException)
            {
                // The file can be briefly locked while the server writes; polling continues.
            }

            await Task.Delay(500);
        }

        return false;
    }
}
