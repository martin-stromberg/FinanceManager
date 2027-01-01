using FinanceManager.Domain.Accounts;
using FinanceManager.Infrastructure.Setup;
using FinanceManager.Shared.Dtos.Accounts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Process-level browser/server end-to-end coverage of reconciliation restarts. The server process is
/// killed deliberately while SQLite state persists; the tests synchronize through database state and
/// visible browser text, never through fixed sleeps.
/// </summary>
public sealed class AccountReconciliationRestartTests
{
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan RecoveryRunTimeout = TimeSpan.FromSeconds(120);
    private static readonly IReadOnlyDictionary<string, string> RunnerEnabled = new Dictionary<string, string>
    {
        ["BackgroundTasks__Enabled"] = "true"
    };

    /// <summary>
    /// Task 161 / injection F1: a hard process end while a large run is correcting accounts does not
    /// lose or duplicate protocol entries. Entries already completed before the kill keep their exact
    /// persisted correction state; after the cold restart every one of the 301 accounts has exactly one
    /// completed entry and exactly one completion notification exists.
    /// </summary>
    [Fact]
    public async Task ProcessEndDuringRun_ShouldResumeAtPersistentState_WithoutDuplicateEntriesOrNotification()
    {
        var ct = TestContext.Current.CancellationToken;
        const int expectedAccountCount = ReconciliationManyAccountsFixture.AdditionalAccountCount + 1;

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            await using var fixture = new ReconciliationManyAccountsFixture();
            await fixture.InitializeAsync();
            var content = fixture.LegacyContent!;

            // First boot without the runner: migration and bootstrap are complete, but no correction started.
            var pendingRun = await ReconciliationE2eDatabase.WaitForRunAsync(
                fixture.DatabasePath,
                content.UserId,
                r => r.Status == AccountReconciliationStatus.Pending && r.AttemptCount == 0,
                TimeSpan.FromSeconds(30),
                ct);

            await fixture.StopServerAsync();
            await fixture.RestartServerAsync(RunnerEnabled);

            var runId = pendingRun.Id;
            var firstCompleted = await TryWaitForCompletedEntryCountAsync(fixture.DatabasePath, runId, 1, TimeSpan.FromSeconds(30), ct);
            Assert.True(firstCompleted, "The large reconciliation run did not complete its first protocol entry.");

            var writeLock = await AcquireWriteLockWithRetryAsync(fixture.DatabasePath, TimeSpan.FromSeconds(10), ct);
            try
            {
                var interruptedRun = await ReconciliationE2eDatabase.GetRunAsync(fixture.DatabasePath, content.UserId, ct);
                var beforeKill = await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, runId, ct);
                var completedBeforeKill = beforeKill.Where(e => e.Status == AccountReconciliationEntryStatus.Completed).ToList();
                var lockArrivedInTime = interruptedRun != null
                    && interruptedRun.Status != AccountReconciliationStatus.Completed
                    && completedBeforeKill.Count < expectedAccountCount;

                if (!lockArrivedInTime)
                {
                    // Explicitly sanctioned by the injection design: a late lock means the attempt is
                    // discarded and repeated. A fresh fixture is a fresh pre-upgrade database attempt.
                    continue;
                }

                var baselineBeforeKill = beforeKill.ToDictionary(e => e.Id, e => new EntryBaseline(
                    e.PreviousBalance,
                    e.NewBalance,
                    e.Difference,
                    e.WrongAggregateCount,
                    e.MissingAggregateCount,
                    e.SurplusAggregateCount,
                    e.UnreadableAggregateCount));
                var completedStateBeforeKill = completedBeforeKill.ToDictionary(e => e.Id, e => new CompletedEntryState(
                    e.CorrectedUtc,
                    e.AppliedBalanceDelta));

                // The write lock is still held while the server process tree is killed. This excludes a
                // last commit after the interruption decision; releasing it afterwards lets the cold start continue.
                await fixture.StopServerAsync();
                await writeLock.DisposeAsync();
                writeLock = null;

                await fixture.RestartServerAsync();
                var completedRun = await ReconciliationE2eDatabase.WaitForRunAsync(
                    fixture.DatabasePath,
                    content.UserId,
                    r => r.Status == AccountReconciliationStatus.Completed,
                    RunTimeout,
                    ct);

                Assert.Equal(expectedAccountCount, completedRun.AccountCount);
                Assert.Equal(expectedAccountCount, completedRun.BalanceDeviationCount);
                Assert.Equal(expectedAccountCount * 8, completedRun.AggregateDeviationCount);
                Assert.Equal(0, completedRun.UnresolvedAccountCount);
                Assert.True(completedRun.AttemptCount >= 2, $"Expected the interrupted run to be resumed in a later attempt, got {completedRun.AttemptCount}.");

                var entries = await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, runId, ct);
                Assert.Equal(expectedAccountCount, entries.Count);
                Assert.Equal(expectedAccountCount, entries.Select(e => e.AccountId).Distinct().Count());
                Assert.All(entries, e => Assert.Equal(AccountReconciliationEntryStatus.Completed, e.Status));

                // No baseline captured before the process end was rewritten by the continuation.
                foreach (var entry in entries.Where(e => baselineBeforeKill.ContainsKey(e.Id)))
                {
                    var before = baselineBeforeKill[entry.Id];
                    Assert.Equal(before.PreviousBalance, entry.PreviousBalance);
                    Assert.Equal(before.NewBalance, entry.NewBalance);
                    Assert.Equal(before.Difference, entry.Difference);
                    Assert.Equal(before.WrongAggregateCount, entry.WrongAggregateCount);
                    Assert.Equal(before.MissingAggregateCount, entry.MissingAggregateCount);
                    Assert.Equal(before.SurplusAggregateCount, entry.SurplusAggregateCount);
                    Assert.Equal(before.UnreadableAggregateCount, entry.UnreadableAggregateCount);
                }
                foreach (var pair in completedStateBeforeKill)
                {
                    var after = Assert.Single(entries, e => e.Id == pair.Key);
                    Assert.Equal(pair.Value.CorrectedUtc, after.CorrectedUtc);
                    Assert.Equal(pair.Value.AppliedBalanceDelta, after.AppliedBalanceDelta);
                }

                // The completion notification is persisted after the run state commit it announces, so a
                // snapshot taken the moment the run turns Completed can legitimately beat it under parallel
                // load. Wait for its arrival before asserting uniqueness on the final snapshot.
                const string completionKeyPrefix = "account-reconciliation:completed:";
                var completionAppeared = await ReconciliationE2eDatabase.WaitForAsync(async () =>
                {
                    var probe = await ReconciliationE2eDatabase.GetReconciliationNotificationsAsync(fixture.DatabasePath, content.UserId, ct);
                    return probe.Any(n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith(completionKeyPrefix, StringComparison.Ordinal));
                }, TimeSpan.FromSeconds(30), ct);
                Assert.True(completionAppeared, "The completion notification did not appear within 30 s after the run completed.");

                var notifications = await ReconciliationE2eDatabase.GetReconciliationNotificationsAsync(fixture.DatabasePath, content.UserId, ct);
                var completionNotifications = notifications.Where(n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith(completionKeyPrefix, StringComparison.Ordinal)).ToList();
                var completionNotification = Assert.Single(completionNotifications);
                Assert.Contains($"Accounts checked: {expectedAccountCount}", completionNotification.Message);
                Assert.Contains($"Corrected balances: {expectedAccountCount}", completionNotification.Message);
                Assert.DoesNotContain(notifications, n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith("account-reconciliation:interrupted:", StringComparison.Ordinal));

                await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
                await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
                var homeText = await ReconciliationBrowserFlow.BodyTextAsync(session);
                Assert.Contains("Account reconciliation completed", homeText);
                Assert.Contains($"Accounts checked: {expectedAccountCount}", homeText);
                return;
            }
            finally
            {
                if (writeLock != null)
                {
                    await writeLock.DisposeAsync();
                }
            }
        }

        Assert.Fail("The write lock arrived after completion in all three process-end attempts.");
    }

    /// <summary>
    /// Task 161 / injection F2: a hard process end while the one-time run is still pending loses only
    /// the process-local queue entry. The cold start re-enqueues the persisted run and completes it;
    /// the owner sees the result through the real browser notification.
    /// </summary>
    [Fact]
    public async Task ColdStartWithPendingRun_ShouldReenqueueAndCompleteRun()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new ReconciliationPendingStartFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        var pendingRun = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Pending && r.AttemptCount == 0,
            TimeSpan.FromSeconds(30),
            ct);

        await fixture.StopServerAsync();

        // The hard stop must not have started or changed the persisted run.
        var persistedAfterKill = await ReconciliationE2eDatabase.GetRunAsync(fixture.DatabasePath, content.UserId, ct);
        Assert.NotNull(persistedAfterKill);
        Assert.Equal(AccountReconciliationStatus.Pending, persistedAfterKill.Status);
        Assert.Equal(0, persistedAfterKill.AttemptCount);

        await fixture.RestartServerAsync(RunnerEnabled);
        var completedRun = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);

        Assert.Equal(pendingRun.Id, completedRun.Id);
        Assert.Equal(1, completedRun.AttemptCount);
        Assert.Equal(1, completedRun.AccountCount);
        Assert.Equal(1, completedRun.BalanceDeviationCount);
        Assert.Equal(8, completedRun.AggregateDeviationCount);

        var entry = Assert.Single(await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, completedRun.Id, ct));
        Assert.Equal(content.AccountId, entry.AccountId);
        Assert.Equal(999.99m, entry.PreviousBalance);
        Assert.Equal(250.75m, entry.NewBalance);
        Assert.Equal(-749.24m, entry.Difference);
        Assert.Equal(AccountReconciliationEntryStatus.Completed, entry.Status);

        var anyCompletion = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            var probe = await ReconciliationE2eDatabase.GetReconciliationNotificationsAsync(fixture.DatabasePath, content.UserId, ct);
            return probe.Any(n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith("account-reconciliation:completed:", StringComparison.Ordinal));
        }, TimeSpan.FromSeconds(30), ct);
        Assert.True(anyCompletion, "The completion notification did not appear within 30 s after the run completed.");
        var notifications = await ReconciliationE2eDatabase.GetReconciliationNotificationsAsync(fixture.DatabasePath, content.UserId, ct);
        var notification = Assert.Single(notifications);
        Assert.StartsWith("account-reconciliation:completed:", notification.TriggerEventKey);
        Assert.Contains("Accounts checked: 1", notification.Message);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        var homeText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Account reconciliation completed", homeText);
        Assert.Contains("Corrected balances: 1", homeText);
    }

    /// <summary>
    /// Task 162 / injections P1 and F12: correction persistence is rejected after the immutable baseline
    /// capture, the failure notification is visible, the owner starts the manual aggregate rebuild in the
    /// setup UI, and the next application start completes the same run. The protocol still shows the
    /// original pre-failure balance 999.99 and target 250.75 although the rebuild corrected the account
    /// before the successful retry.
    /// </summary>
    [Fact]
    public async Task FailedRunThenManualRebuildAndRestart_ShouldPreserveOriginalProtocolValues()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new ReconciliationFailureRebuildFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        var pendingRun = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Pending,
            TimeSpan.FromSeconds(30),
            ct);

        await fixture.StopServerAsync();
        await fixture.MigrateToCurrentAndInstallCorrectionRejectionTriggerAsync(ct);
        await fixture.RestartServerAsync(RunnerEnabled);

        var failedRun = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Failed,
            RunTimeout,
            ct);
        Assert.True(await fixture.CorrectionRejectionEnabledAsync(ct));

        var failedEntry = Assert.Single(await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, pendingRun.Id, ct));
        Assert.Equal(AccountReconciliationEntryStatus.Captured, failedEntry.Status);
        Assert.Equal(999.99m, failedEntry.PreviousBalance);
        Assert.Equal(250.75m, failedEntry.NewBalance);
        Assert.Equal(-749.24m, failedEntry.Difference);

        await using (var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath))
        {
            Assert.Equal(999.99m, (await db.Accounts.FindAsync([content.AccountId], ct))!.CurrentBalance);
        }

        var failureNotification = await WaitForNotificationWithKeyAsync(
            fixture.DatabasePath,
            content.UserId,
            "account-reconciliation:failed:",
            TimeSpan.FromSeconds(30),
            ct);
        Assert.Contains("will continue on the next application start", failureNotification.Message);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        var homeText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Account reconciliation failed", homeText);
        Assert.Contains("will continue on the next application start", homeText);

        // Real user path: open the setup card and start the aggregate rebuild through its ribbon action.
        await session.Page.GotoAsync("card/setup");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(session.Page);
        var rebuildButton = session.Page.Locator("button#RebuildAggregates").First;
        await rebuildButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await rebuildButton.ClickAsync();

        var rebuildFinished = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            await using var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath);
            var account = await db.Accounts.AsNoTracking().SingleAsync(a => a.Id == content.AccountId, ct);
            var aggregateCount = await db.PostingAggregates.AsNoTracking().CountAsync(a => a.AccountId == content.AccountId, ct);
            return account.CurrentBalance == 250.75m && aggregateCount == 8;
        }, TimeSpan.FromSeconds(30), ct);
        Assert.True(rebuildFinished, "The manual rebuild did not correct the account balance and the eight missing aggregate rows.");

        // The rebuild repaired the data but not the open protocol entry; its immutable original evidence survives.
        var afterRebuildEntry = Assert.Single(await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, pendingRun.Id, ct));
        Assert.Equal(AccountReconciliationEntryStatus.Captured, afterRebuildEntry.Status);
        Assert.Equal(999.99m, afterRebuildEntry.PreviousBalance);
        Assert.Equal(250.75m, afterRebuildEntry.NewBalance);
        Assert.Equal(-749.24m, afterRebuildEntry.Difference);

        // Only the correction evidence write is legitimate again; the trigger itself remains installed.
        await fixture.SetCorrectionRejectionEnabledAsync(false, ct);
        Assert.False(await fixture.CorrectionRejectionEnabledAsync(ct));
        Assert.True(await fixture.CorrectionRejectionTriggerExistsAsync(ct));

        await fixture.StopServerAsync();
        await fixture.RestartServerAsync();
        var completedRun = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);

        Assert.Equal(failedRun.Id, completedRun.Id);
        Assert.Equal(failedRun.AttemptCount + 1, completedRun.AttemptCount);
        Assert.Equal(1, completedRun.AccountCount);
        Assert.Equal(1, completedRun.BalanceDeviationCount);
        Assert.Equal(8, completedRun.AggregateDeviationCount);

        var completedEntry = Assert.Single(await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, completedRun.Id, ct));
        Assert.Equal(AccountReconciliationEntryStatus.Completed, completedEntry.Status);
        Assert.Equal(999.99m, completedEntry.PreviousBalance);
        Assert.Equal(250.75m, completedEntry.NewBalance);
        Assert.Equal(-749.24m, completedEntry.Difference);

        var completionArrived = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            var probe = await ReconciliationE2eDatabase.GetReconciliationNotificationsAsync(fixture.DatabasePath, content.UserId, ct);
            return probe.Any(n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith("account-reconciliation:completed:", StringComparison.Ordinal));
        }, TimeSpan.FromSeconds(30), ct);
        Assert.True(completionArrived, "The completion notification did not appear within 30 s after the run completed.");
        var notifications = await ReconciliationE2eDatabase.GetReconciliationNotificationsAsync(fixture.DatabasePath, content.UserId, ct);
        Assert.Single(notifications, n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith("account-reconciliation:failed:", StringComparison.Ordinal));
        var completionNotification = Assert.Single(notifications, n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith("account-reconciliation:completed:", StringComparison.Ordinal));
        Assert.Contains("Accounts checked: 1", completionNotification.Message);

        // A fresh authenticated browser session after the cold restart sees the completion and the
        // protocol preserves exactly the original values, not the rebuild-mediated intermediate state.
        await using var completedSession = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(completedSession, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        await ReconciliationBrowserFlow.OpenReconciliationNotificationAsync(completedSession, "Account reconciliation completed");
        var protocolText = await ReconciliationBrowserFlow.BodyTextAsync(completedSession);
        Assert.Contains("999.99", protocolText);
        Assert.Contains("250.75", protocolText);
        Assert.Contains("749.24", protocolText);
    }

    /// <summary>
    /// Task 163 / injections P2, L1 and F13: the process is killed immediately after the legacy file was
    /// renamed. The next start recognizes the interrupted recovery from the state file, restores a
    /// repeatable legacy starting point, copies the legacy content, bootstraps and completes the run.
    /// If the harness observes the rename too late (copy already committed), the attempt is discarded and
    /// retried at most three times, matching the timing-sensitive injection design.
    /// </summary>
    [Fact]
    public async Task ProcessEndDuringLegacyRecovery_ShouldResumeRecoveryAndCompleteRun()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new ReconciliationRecoveryFixture();

        var initialized = false;
        LegacyDatabaseBuilder.LegacyDatabaseContent? content = null;
        var interrupted = false;

        for (var attempt = 1; attempt <= 3 && !interrupted; attempt++)
        {
            Task startTask;
            int logOffset;
            if (!initialized)
            {
                logOffset = fixture.GetServerLogOffset();
                startTask = fixture.InitializeAsync().AsTask();
                initialized = true;
            }
            else
            {
                logOffset = fixture.GetServerLogOffset();
                startTask = fixture.RestartServerAsync();
            }

            var renameObserved = await WaitForServerLogTextAsync(fixture, logOffset, "Legacy database renamed to", TimeSpan.FromSeconds(30), ct);
            Assert.True(renameObserved, "The legacy recovery rename log did not appear.");
            await fixture.StopServerAsync();
            await IgnoreStartupInterruptedByKillAsync(startTask);

            content = fixture.LegacyContent;
            Assert.NotNull(content);

            var statePath = fixture.DatabasePath + ".recovery-state";
            if (!File.Exists(statePath))
            {
                await PrepareRecoveryRetryAsync(fixture, ct);
                continue;
            }

            var legacyPath = File.ReadAllText(statePath).Trim();
            if (!File.Exists(legacyPath))
            {
                await PrepareRecoveryRetryAsync(fixture, ct);
                continue;
            }

            var originalClass = LegacySqliteDatabaseRecovery.ClassifyDatabase(fixture.DatabasePath);
            if (originalClass == LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.Complete)
            {
                // The log drain arrived only after the copy had already committed. This attempt did not
                // hit the required point in time; restore the untouched pre-upgrade file and retry.
                await PrepareRecoveryRetryAsync(fixture, ct);
                continue;
            }

            Assert.True(
                originalClass is LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.Missing
                    or LegacySqliteDatabaseRecovery.LegacyDatabaseFileClass.Incomplete,
                $"Expected the original file to be missing or incomplete after the timed kill, got {originalClass}.");
            interrupted = true;
        }

        Assert.True(interrupted, "The recovery kill did not hit the post-rename/pre-completion window in three attempts.");
        Assert.NotNull(content);

        var resumeLogOffset = fixture.GetServerLogOffset();
        await fixture.RestartServerAsync();
        var resumeLog = await fixture.WaitForServerLogsSinceAsync(
            resumeLogOffset,
            log => log.Contains("Interrupted legacy recovery detected", StringComparison.Ordinal),
            TimeSpan.FromSeconds(10));
        Assert.Contains("Interrupted legacy recovery detected", resumeLog);

        var run = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content!.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RecoveryRunTimeout,
            ct);

        Assert.False(File.Exists(fixture.DatabasePath + ".recovery-state"), "The recovery state file must be gone after the successful resumed recovery.");
        Assert.Equal(1, run.AccountCount);
        Assert.Equal(1, run.BalanceDeviationCount);
        Assert.Equal(8, run.AggregateDeviationCount);

        var entry = Assert.Single(await ReconciliationE2eDatabase.GetEntriesAsync(fixture.DatabasePath, run.Id, ct));
        Assert.Equal("GiroLegacy", entry.AccountName);
        Assert.Equal(999.99m, entry.PreviousBalance);
        Assert.Equal(250.75m, entry.NewBalance);
        Assert.Equal(AccountReconciliationEntryStatus.Completed, entry.Status);

        await using (var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath))
        {
            Assert.Equal(250.75m, (await db.Accounts.FindAsync([content.AccountId], ct))!.CurrentBalance);
            Assert.Equal(3, await db.Postings.CountAsync(p => p.AccountId == content.AccountId, ct));
        }

        var notification = await ReconciliationE2eDatabase.WaitForNotificationAsync(fixture.DatabasePath, content.UserId, TimeSpan.FromSeconds(30), ct);
        Assert.Contains("Accounts checked: 1", notification.Message);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        await ReconciliationBrowserFlow.OpenReconciliationNotificationAsync(session, "Account reconciliation completed");
        var protocolText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("GiroLegacy", protocolText);
        Assert.Contains("999.99", protocolText);
        Assert.Contains("250.75", protocolText);
    }

    private sealed record EntryBaseline(
        decimal? PreviousBalance,
        decimal? NewBalance,
        decimal? Difference,
        int WrongAggregateCount,
        int MissingAggregateCount,
        int SurplusAggregateCount,
        int UnreadableAggregateCount);

    private sealed record CompletedEntryState(DateTime? CorrectedUtc, decimal? AppliedBalanceDelta);

    private static async Task<bool> TryWaitForCompletedEntryCountAsync(
        string databasePath,
        Guid runId,
        int count,
        TimeSpan timeout,
        CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await using var db = ReconciliationE2eDatabase.CreateContext(databasePath);
                var completed = await db.AccountReconciliationEntries.AsNoTracking()
                    .CountAsync(e => e.RunId == runId && e.Status == AccountReconciliationEntryStatus.Completed, ct);
                if (completed >= count)
                {
                    return true;
                }
            }
            catch (SqliteException ex) when (ex.Message.Contains("database is locked", StringComparison.OrdinalIgnoreCase))
            {
            }

            await Task.Delay(25, ct);
        }
        return false;
    }

    private static async Task<SqliteWriteLock> AcquireWriteLockWithRetryAsync(string databasePath, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                return await SqliteWriteLock.AcquireAsync(databasePath, ct);
            }
            catch (SqliteException ex) when (ex.Message.Contains("database is locked", StringComparison.OrdinalIgnoreCase))
            {
                await Task.Delay(20, ct);
            }
        }
        throw new TimeoutException("The SQLite write lock could not be acquired in time.");
    }

    private static async Task<Domain.Notifications.Notification> WaitForNotificationWithKeyAsync(
        string databasePath,
        Guid ownerUserId,
        string keyPrefix,
        TimeSpan timeout,
        CancellationToken ct)
    {
        Domain.Notifications.Notification? notification = null;
        var found = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            var notifications = await ReconciliationE2eDatabase.GetReconciliationNotificationsAsync(databasePath, ownerUserId, ct);
            notification = notifications.FirstOrDefault(n => n.TriggerEventKey != null && n.TriggerEventKey.StartsWith(keyPrefix, StringComparison.Ordinal));
            return notification != null;
        }, timeout, ct);
        if (!found || notification == null)
        {
            throw new TimeoutException($"Notification with key prefix {keyPrefix} did not appear within {timeout}.");
        }
        return notification;
    }

    private static async Task<bool> WaitForServerLogTextAsync(
        ReconciliationUpgradeWebAppFixture fixture,
        int offset,
        string text,
        TimeSpan timeout,
        CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            if (fixture.GetServerLogsSince(offset).Contains(text, StringComparison.Ordinal))
            {
                return true;
            }
            await Task.Delay(10, ct);
        }
        return false;
    }

    private static async Task IgnoreStartupInterruptedByKillAsync(Task startTask)
    {
        try
        {
            await startTask;
        }
        catch (InvalidOperationException ex) when (
            ex.Message.Contains("exited early", StringComparison.Ordinal)
            || ex.Message.Contains("stopped while the readiness probe", StringComparison.Ordinal))
        {
            // Expected consequence of the deliberate hard process end.
        }
    }

    private static async Task PrepareRecoveryRetryAsync(ReconciliationUpgradeWebAppFixture fixture, CancellationToken ct)
    {
        await fixture.StopServerAsync();
        await fixture.RestoreLegacyDatabaseSnapshotAsync(ct);
    }
}
