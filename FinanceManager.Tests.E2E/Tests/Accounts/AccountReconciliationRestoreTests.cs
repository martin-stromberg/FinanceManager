using FinanceManager.Domain.Accounts;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Browser end-to-end coverage of the restore interaction with the one-time account reconciliation:
/// the restore of a real pre-feature backup through the setup user interface preserves the completed
/// protocol across a restart (T3, scenario 9), and a hard process end in the middle of the restore
/// import loses no account - after the restart the open run captures the restored accounts with the
/// interrupted-restore baseline, names the interruption in its completion notification, and a repeated
/// restore succeeds (L2, injection F16, scenario 12).
/// </summary>
public sealed class AccountReconciliationRestoreTests
{
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(90);

    private const string BackupFileName = "legacy-backup-v3-pre-reconciliation.zip";
    private const string BackupAccountName = "GiroLegacy";
    private const string SecondBackupAccountName = "CheckingRT";

    private static string BackupFilePath => Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "FinanceManager.Tests", "TestData", "Backups", BackupFileName));

    /// <summary>
    /// Task 168 / scenario 9 (T3): the user uploads the real pre-feature backup in the setup and
    /// restores it. Because the backup predates the reconciliation feature it carries no protocol
    /// sections, so the completed run and its immutable evidence survive the restore and the restart
    /// untouched: exactly one run with an unchanged attempt count, reachable through the ribbon action.
    /// </summary>
    [Fact]
    public async Task RestoreOfLegacyBackup_AndRestart_ShouldKeepSingleCompletedRunWithUnchangedAttempts()
    {
        var ct = TestContext.Current.CancellationToken;
        Assert.True(File.Exists(BackupFilePath), $"The real legacy backup must exist at {BackupFilePath}.");

        await using var fixture = new ReconciliationIntegrityFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        var run = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
        var attemptCountBefore = run.AttemptCount;

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);

        await UploadAndRestoreBackupAsync(session, ct);

        // The restore replaces the user data: the backup-only second account is the durable proof
        // that the import ran through completely.
        var restoreApplied = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            await using var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath);
            return await db.Accounts.AsNoTracking().AnyAsync(a => a.OwnerUserId == content.UserId && a.Name == SecondBackupAccountName, ct);
        }, TimeSpan.FromSeconds(60), ct);
        Assert.True(restoreApplied, "The restore of the legacy backup did not apply within the time budget.");

        await fixture.StopServerAsync();
        await fixture.RestartServerAsync();

        // Real user path after the restart: accounts list, ribbon action "Reconciliation protocol".
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        await session.Page.GotoAsync("list/accounts");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(session.Page);
        var protocolAction = session.Page.Locator("#OpenReconciliationProtocol").First;
        await protocolAction.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await protocolAction.ClickAsync();
        await session.Page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Contains("list/accounts/reconciliation", StringComparison.OrdinalIgnoreCase), new() { Timeout = 15_000 });
        await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(session.Page, $"fmReconT3{Guid.NewGuid():N}");
        var protocolText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains(BackupAccountName, protocolText);

        // Exactly one run, still completed, with the untouched attempt count - the restore of the
        // pre-feature backup neither reopened the evidence nor started a second reconciliation.
        var runs = await CountRunsAsync(fixture.DatabasePath, content.UserId, ct);
        Assert.Equal(1, runs);
        var runAfter = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            TimeSpan.FromSeconds(30),
            ct);
        Assert.Equal(attemptCountBefore, runAfter.AttemptCount);

        // The immutable evidence of the original correction survived: the legacy account entry still
        // carries its pre-correction balance and the corrected target.
        var entries = await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, runAfter.Id, ct);
        var legacyEntry = Assert.Single(entries, e => e.AccountName == BackupAccountName);
        Assert.Equal(999.99m, legacyEntry.PreviousBalance);
        Assert.Equal(250.75m, legacyEntry.NewBalance);
    }

    /// <summary>
    /// Task 169 / scenario 12 (L2, injection F16): with the reconciliation run held open by the
    /// correction rejection trigger the user starts the restore; the process ends hard in the middle
    /// of the import (freeze through a real SQLite write lock, then kill; at most three attempts).
    /// After the trigger removal and the restart the run completes within 60 seconds: every restored
    /// account carries an interrupted-restore entry with the backup balance, the old evidence is
    /// unchanged, the completion notification names the interrupted restore, and a repeated restore
    /// runs through.
    /// </summary>
    [Fact]
    public async Task InterruptedRestore_ShouldCaptureRestoredAccountsAsInterrupted_AndAllowRepeat()
    {
        var ct = TestContext.Current.CancellationToken;
        Assert.True(File.Exists(BackupFilePath), $"The real legacy backup must exist at {BackupFilePath}.");

        await using var fixture = new ReconciliationPendingStartFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        var runnerEnabled = new Dictionary<string, string> { ["BackgroundTasks__Enabled"] = "true" };
        var runnerDisabled = new Dictionary<string, string> { ["BackgroundTasks__Enabled"] = "false" };

        PlaywrightBrowserSession? session = null;
        var interruptionEstablished = false;
        for (var attempt = 1; attempt <= 3 && !interruptionEstablished; attempt++)
        {
            ct.ThrowIfCancellationRequested();

            if (attempt > 1)
            {
                // Full deterministic reset of the attempt state: the pre-feature database snapshot
                // returns and a real server process performs the legacy recovery, migration and
                // bootstrap again - the manual migration path cannot handle the bookkeeping-less
                // legacy file, only the application recovery can. The runner stays disabled, so the
                // bootstrapped run remains pending. This is the documented retry discipline of F16.
                await fixture.StopServerAsync();
                await fixture.RestoreLegacyDatabaseSnapshotAsync(ct);
                await fixture.RestartServerAsync(runnerDisabled);
            }

            // The bootstrap of the runnerless boot creates the open run; nothing executes it.
            await ReconciliationE2eDatabase.WaitForRunAsync(
                fixture.DatabasePath,
                content.UserId,
                r => r.Status == AccountReconciliationStatus.Pending,
                TimeSpan.FromSeconds(60),
                ct);

            // Fully migrated database plus the correction rejection trigger: the capture of the
            // restarted run inserts the protocol entries, every correction write is rejected, the
            // run fails and stays open - exactly the open run the interrupted restore requires.
            await fixture.StopServerAsync();
            await fixture.MigrateToCurrentAndInstallCorrectionRejectionTriggerAsync(ct);
            await fixture.RestartServerAsync(runnerEnabled);

            var openRun = await ReconciliationE2eDatabase.WaitForRunAsync(
                fixture.DatabasePath,
                content.UserId,
                r => r.Status == AccountReconciliationStatus.Failed,
                RunTimeout,
                ct);
            var capturedEntries = await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, openRun.Id, ct);
            Assert.NotEmpty(capturedEntries);

            if (session is not null)
            {
                await session.DisposeAsync();
            }
            session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
            await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
            await UploadAndRestoreBackupAsync(session, ct);

            // Wait until a part of the new accounts is saved, then freeze every further write with
            // a real write lock and end the process hard while the import is definitively mid-flight.
            // The window between the first account insert and the closing capture of the small backup
            // import is short, so the probe polls in a tight loop on one persistent read connection
            // instead of the hundred-millisecond cadence of the general wait helper.
            var firstAccountVisible = await PollAccountInsertionTightlyAsync(fixture.DatabasePath, SecondBackupAccountName, TimeSpan.FromSeconds(60), ct);
            Assert.True(firstAccountVisible, "The restore import did not reach the account insertion within the time budget.");

            await using (var writeLock = await SqliteWriteLock.AcquireAsync(fixture.DatabasePath, ct))
            {
                await fixture.StopServerAsync();
            }

            // Was the freeze in time? The capture of a completed restore clears the restore-start
            // marker as its very last durable step; a marker still present after the hard end proves
            // the process died before the capture - the genuine interrupted state of F16.
            interruptionEstablished = await RestoreStartedMarkerPresentAsync(fixture.DatabasePath, content.UserId, ct);
        }

        Assert.True(interruptionEstablished, "The write lock arrived too late in three attempts; the interrupted restore state could not be established.");

        await using (session)
        {
            // The correction rejection only served to hold the run open; before the restart the
            // trigger goes away so the resumed run can complete legitimately.
            await fixture.RemoveCorrectionRejectionTriggerAsync(ct);
            await fixture.RestartServerAsync();

            var completedRun = await ReconciliationE2eDatabase.WaitForRunAsync(
                fixture.DatabasePath,
                content.UserId,
                r => r.Status == AccountReconciliationStatus.Completed,
                TimeSpan.FromSeconds(60),
                ct);

            var entries = await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, completedRun.Id, ct);

            // Every account introduced by the interrupted restore carries exactly one entry with the
            // interrupted-restore baseline and the balance from the backup - never a zero.
            var backupEntry = Assert.Single(entries, e => e.AccountName == BackupAccountName && e.BaselineSource == AccountReconciliationBaselineSource.InterruptedRestore);
            Assert.Equal(250.75m, backupEntry.PreviousBalance);
            var secondEntry = Assert.Single(entries, e => e.AccountName == SecondBackupAccountName && e.BaselineSource == AccountReconciliationBaselineSource.InterruptedRestore);
            Assert.Equal(0m, secondEntry.PreviousBalance);

            // The old evidence kept its original values: the initial capture rows of the pre-restore
            // accounts still carry their deviating legacy balances.
            var legacyEntry = Assert.Single(entries, e => e.AccountName == BackupAccountName && e.BaselineSource != AccountReconciliationBaselineSource.InterruptedRestore);
            Assert.Equal(999.99m, legacyEntry.PreviousBalance);
            Assert.Equal(250.75m, legacyEntry.NewBalance);

            // The completion notification names the interrupted restore as a warning with its
            // recovery path (usability review finding 5): plain text instead of a bare state term.
            var notification = await ReconciliationE2eDatabase.WaitForNotificationAsync(fixture.DatabasePath, content.UserId, TimeSpan.FromSeconds(30), ct);
            Assert.Contains("interrupted", notification.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("repeat the restore", notification.Message, StringComparison.OrdinalIgnoreCase);

            // Visible in the real browser as well: the protocol list names old and new accounts.
            var browserSession = session!;
            await ReconciliationBrowserFlow.LoginThroughUiAsync(browserSession, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
            await ReconciliationBrowserFlow.OpenProtocolListDirectlyAsync(browserSession);
            var protocolText = await ReconciliationBrowserFlow.BodyTextAsync(browserSession);
            Assert.Contains(BackupAccountName, protocolText);
            Assert.Contains(SecondBackupAccountName, protocolText);

            // The repeated user restore succeeds: damage the backup balance first, then prove through
            // the database that a full second restore returns it to the backup truth.
            await ExecuteNonQueryAsync(
                fixture.DatabasePath,
                $"UPDATE Accounts SET CurrentBalance = '12345.00' WHERE Name = '{BackupAccountName}'",
                ct);
            await UploadAndRestoreBackupAsync(browserSession, ct, skipUpload: true);
            var repeatApplied = await ReconciliationE2eDatabase.WaitForAsync(async () =>
            {
                await using var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath);
                var account = await db.Accounts.AsNoTracking()
                    .SingleOrDefaultAsync(a => a.OwnerUserId == content.UserId && a.Name == BackupAccountName, ct);
                return account is { CurrentBalance: 250.75m };
            }, TimeSpan.FromSeconds(60), ct);
            Assert.True(repeatApplied, "The repeated restore after the interrupted first restore did not run through.");

            // Still exactly one run, and it stays completed - the repeat neither reopened the
            // evidence nor started a second reconciliation.
            Assert.Equal(1, await CountRunsAsync(fixture.DatabasePath, content.UserId, ct));
        }
    }

    /// <summary>
    /// Uploads the real legacy backup through the setup backup section and confirms the restore
    /// dialog with the exact file name, exactly like the user. When <paramref name="skipUpload"/> is
    /// set the backup already exists server-side from an earlier upload of the same file.
    /// </summary>
    /// <param name="session">Isolierte Browsersitzung des Tests.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <param name="skipUpload">Überspringt den erneuten Upload, wenn die Sicherung bereits serverseitig vorliegt.</param>
    private static async Task UploadAndRestoreBackupAsync(PlaywrightBrowserSession session, CancellationToken ct, bool skipUpload = false)
    {
        var page = session.Page;
        await page.GotoAsync("card/setup");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);

        var toggle = page.Locator("button.setup-section-toggle")
            .Filter(new LocatorFilterOptions { HasTextRegex = new System.Text.RegularExpressions.Regex("Backup|Sicherung") });
        await toggle.First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        for (var attempt = 0; attempt < 15; attempt++)
        {
            if (await toggle.First.GetAttributeAsync("aria-expanded") is not null)
            {
                break;
            }
            await toggle.First.ClickAsync();
            await page.WaitForTimeoutAsync(700);
        }

        if (!skipUpload)
        {
            await page.Locator("#backupFileInput").SetInputFilesAsync(BackupFilePath);
        }

        var row = page.Locator(".setup-backup-tab tr", new() { HasText = BackupFileName }).First;
        await row.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        await row.Locator("button[title='Restore']").First.ClickAsync();

        var confirmation = page.Locator("#restoreConfirmation");
        await confirmation.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await confirmation.FillAsync(BackupFileName);
        await page.Locator(".modal-backdrop .btn.danger").ClickAsync();
    }

    /// <summary>
    /// Polls the appearance of a restored account row with millisecond cadence on one persistent
    /// read connection, so the freeze of the timing-sensitive interruption scenario reacts within a
    /// few milliseconds of the first account insert.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="accountName">Anzeigename des gesuchten Kontos.</param>
    /// <param name="timeout">Maximale Wartezeit der Prüfung.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>True, wenn die Kontenzeile innerhalb des Zeitlimits erschien; sonst false.</returns>
    private static async Task<bool> PollAccountInsertionTightlyAsync(string databasePath, string accountName, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False;Mode=ReadOnly");
        await connection.OpenAsync(ct);
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM Accounts WHERE Name = $name";
                command.Parameters.AddWithValue("$name", accountName);
                var count = (long)(await command.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
                if (count > 0)
                {
                    return true;
                }
            }
            catch (SqliteException)
            {
                // The restore wipes and recreates user data in transactions; a read racing the very
                // first schema write may briefly fail and is retried within the tight loop.
            }

            await Task.Delay(5, ct).ConfigureAwait(false);
        }

        return false;
    }

    private static async Task<bool> RestoreStartedMarkerPresentAsync(string databasePath, Guid ownerUserId, CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
        var run = await db.AccountReconciliationRuns.AsNoTracking()
            .SingleOrDefaultAsync(r => r.OwnerUserId == ownerUserId, ct);
        return run?.RestoreStartedUtc != null;
    }

    private static async Task<int> CountRunsAsync(string databasePath, Guid ownerUserId, CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
        return await db.AccountReconciliationRuns.AsNoTracking().CountAsync(r => r.OwnerUserId == ownerUserId, ct);
    }

    private static async Task ExecuteNonQueryAsync(string databasePath, string sql, CancellationToken ct)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct);
    }
}
