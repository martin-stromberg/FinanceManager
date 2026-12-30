using FinanceManager.Shared.Dtos.Accounts;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Browser end-to-end coverage of the first-start legacy upgrade reconciliation lifecycle
/// (upgrade protocol, completion notifications and owner isolation). The server and database are real;
/// database probes only synchronize asynchronous processing and verify ownership/value invariants which
/// are deliberately not all rendered in the browser.
/// </summary>
public sealed class AccountReconciliationUpgradeTests : IClassFixture<ReconciliationUpgradeLifecycleFixture>
{
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(90);

    private readonly ReconciliationUpgradeLifecycleFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountReconciliationUpgradeTests"/> class.
    /// </summary>
    /// <param name="fixture">The legacy upgrade fixture with deterministic users and accounts.</param>
    public AccountReconciliationUpgradeTests(ReconciliationUpgradeLifecycleFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Task 157: after the automatic legacy upgrade the user logs in through the real login form,
    /// receives the completion notification, opens the protocol through its UI action and inspects both
    /// the account protocol and the diverging period-value details, including raw unreadable evidence.
    /// </summary>
    [Fact]
    public async Task LegacyUpgrade_ShouldNotifyUser_AndShowProtocolAndPeriodDetails()
    {
        var ct = TestContext.Current.CancellationToken;
        var content = _fixture.LegacyContent!;
        var run = await ReconciliationE2eDatabase.WaitForRunAsync(
            _fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
        var notification = await ReconciliationE2eDatabase.WaitForNotificationAsync(_fixture.DatabasePath, content.UserId, TimeSpan.FromSeconds(30), ct);
        var entries = await ReconciliationE2eDatabase.GetEntriesAsync(_fixture.DatabasePath, run.Id, ct);

        // Durable protocol evidence before the browser assertions: the immutable original/target values
        // and exact deviation counters of all three primary-user accounts.
        Assert.Equal(3, run.AccountCount);
        Assert.Equal(1, run.BalanceDeviationCount);
        Assert.Equal(12, run.AggregateDeviationCount);
        Assert.Equal(0, run.UnresolvedAccountCount);
        Assert.StartsWith("account-reconciliation:completed:", notification.TriggerEventKey);
        Assert.Contains("Accounts checked: 3", notification.Message);
        Assert.Contains("Corrected balances: 1", notification.Message);
        Assert.Contains("Corrected period values: 12", notification.Message);

        var legacyEntry = Assert.Single(entries, e => e.AccountId == content.AccountId);
        Assert.Equal("GiroLegacy", legacyEntry.AccountName);
        Assert.Equal(999.99m, legacyEntry.PreviousBalance);
        Assert.Equal(250.75m, legacyEntry.NewBalance);
        Assert.Equal(-749.24m, legacyEntry.Difference);
        Assert.Equal(0, legacyEntry.WrongAggregateCount);
        Assert.Equal(8, legacyEntry.MissingAggregateCount);
        Assert.Equal(0, legacyEntry.SurplusAggregateCount);
        Assert.Equal(0, legacyEntry.UnreadableAggregateCount);
        Assert.Equal(AccountReconciliationEntryStatus.Completed, legacyEntry.Status);

        var mixedEntry = Assert.Single(entries, e => e.AccountId == _fixture.MixedAccountId);
        Assert.Equal(130.00m, mixedEntry.PreviousBalance);
        Assert.Equal(130.00m, mixedEntry.NewBalance);
        Assert.Equal(0m, mixedEntry.Difference);
        Assert.Equal(1, mixedEntry.WrongAggregateCount);
        Assert.Equal(1, mixedEntry.MissingAggregateCount);
        Assert.Equal(1, mixedEntry.SurplusAggregateCount);
        Assert.Equal(1, mixedEntry.UnreadableAggregateCount);

        var consistentEntry = Assert.Single(entries, e => e.AccountId == _fixture.ConsistentAccountId);
        Assert.Equal(0, consistentEntry.WrongAggregateCount + consistentEntry.MissingAggregateCount + consistentEntry.SurplusAggregateCount + consistentEntry.UnreadableAggregateCount);

        var mixedDetails = await ReconciliationE2eDatabase.GetAggregateDetailsAsync(_fixture.DatabasePath, mixedEntry.Id, ct);
        Assert.Equal(4, mixedDetails.Count);
        Assert.Contains(mixedDetails, d => d.Kind == AggregateDeviationKind.WrongAmount && d.PreviousAmount == 111.00m && d.NewAmount == 150.00m);
        Assert.Contains(mixedDetails, d => d.Kind == AggregateDeviationKind.Missing && d.NewAmount == 150.00m);
        Assert.Contains(mixedDetails, d => d.Kind == AggregateDeviationKind.Surplus && d.PreviousAmount == 5.00m);
        Assert.Contains(mixedDetails, d => d.Kind == AggregateDeviationKind.Unreadable && d.RawValue == "not-a-number");

        // Corrected storage matches the canonical posting sums; the original values remain only in the protocol.
        await using (var db = ReconciliationE2eDatabase.CreateContext(_fixture.DatabasePath))
        {
            Assert.Equal(250.75m, (await db.Accounts.FindAsync([content.AccountId], ct))!.CurrentBalance);
            Assert.Equal(130.00m, (await db.Accounts.FindAsync([_fixture.MixedAccountId], ct))!.CurrentBalance);
            Assert.Equal(50.00m, (await db.Accounts.FindAsync([_fixture.ConsistentAccountId], ct))!.CurrentBalance);
        }

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(_fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, _fixture.BaseUrl, "legacy.user", "LegacyUser1!");
        var homeText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Account reconciliation completed", homeText);
        Assert.Contains("Accounts checked: 3", homeText);
        Assert.Contains("Corrected balances: 1", homeText);
        Assert.Contains("Corrected period values: 12", homeText);

        await ReconciliationBrowserFlow.OpenReconciliationNotificationAsync(session, "Account reconciliation completed");
        var listText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("GiroLegacy", listText);
        Assert.Contains(ReconciliationUpgradeLifecycleFixture.MixedAccountName, listText);
        Assert.Contains(ReconciliationUpgradeLifecycleFixture.ConsistentAccountName, listText);
        Assert.Contains("999.99", listText);
        Assert.Contains("250.75", listText);
        Assert.Contains("749.24", listText);
        Assert.Contains("Existing", listText);
        Assert.Contains("Completed", listText);
        Assert.Contains("Reconciliation summary", listText);
        Assert.Contains("Accounts checked", listText);

        // Account-level detail: the missing expected period values of the legacy account are visible.
        await ReconciliationBrowserFlow.OpenProtocolEntryAsync(session, "GiroLegacy");
        var legacyDetailText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Missing", legacyDetailText);
        Assert.Contains("250.75", legacyDetailText);
        Assert.Contains("Booking date", legacyDetailText);
        Assert.Contains("Value date", legacyDetailText);
        Assert.Contains("Month", legacyDetailText);
        Assert.DoesNotContain("not reconcilable", legacyDetailText);

        // Mixed detail: every deviation kind is visible, and the unreadable amount is displayed with
        // its raw text evidence instead of being silently rendered as zero.
        await ReconciliationBrowserFlow.OpenProtocolListDirectlyAsync(session);
        await ReconciliationBrowserFlow.OpenProtocolEntryAsync(session, ReconciliationUpgradeLifecycleFixture.MixedAccountName);
        var mixedDetailText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Wrong amount", mixedDetailText);
        Assert.Contains("Missing", mixedDetailText);
        Assert.Contains("Surplus", mixedDetailText);
        Assert.Contains("Unreadable", mixedDetailText);
        Assert.Contains("unreadable (stored value: not-a-number)", mixedDetailText);
        Assert.Contains("111.00", mixedDetailText);
        Assert.Contains("150.00", mixedDetailText);
    }

    /// <summary>
    /// Task 158: a pre-existing user without accounts still receives a truthful completion
    /// notification and sees a protocol summary with zero checked accounts rather than an error or
    /// a false deviation count.
    /// </summary>
    [Fact]
    public async Task LegacyUpgrade_UserWithoutAccounts_ShouldReceiveZeroAccountCompletion()
    {
        var ct = TestContext.Current.CancellationToken;
        var run = await ReconciliationE2eDatabase.WaitForRunAsync(
            _fixture.DatabasePath,
            _fixture.EmptyUserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
        var notification = await ReconciliationE2eDatabase.WaitForNotificationAsync(_fixture.DatabasePath, _fixture.EmptyUserId, TimeSpan.FromSeconds(30), ct);

        Assert.Equal(0, run.AccountCount);
        Assert.Equal(0, run.BalanceDeviationCount);
        Assert.Equal(0, run.AggregateDeviationCount);
        Assert.Contains("Accounts checked: 0", notification.Message);
        Assert.Contains("No deviations were found", notification.Message);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(_fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, _fixture.BaseUrl, ReconciliationUpgradeLifecycleFixture.EmptyUsername, ReconciliationUpgradeLifecycleFixture.Password);
        await ReconciliationBrowserFlow.OpenReconciliationNotificationAsync(session, "Account reconciliation completed");
        var text = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("The run did not include any accounts.", text);
        Assert.Contains("Run status", text);
        Assert.Contains("Completed", text);
    }

    /// <summary>
    /// Task 159: a user whose account inventory is already fully consistent receives the explicit
    /// no-deviation completion notification; the protocol row is preserved without fabricated zero-value
    /// corrections and without period-detail rows.
    /// </summary>
    [Fact]
    public async Task LegacyUpgrade_ConsistentAccounts_ShouldReceiveNoDeviationCompletion()
    {
        var ct = TestContext.Current.CancellationToken;
        var run = await ReconciliationE2eDatabase.WaitForRunAsync(
            _fixture.DatabasePath,
            _fixture.ConsistentUserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
        var notification = await ReconciliationE2eDatabase.WaitForNotificationAsync(_fixture.DatabasePath, _fixture.ConsistentUserId, TimeSpan.FromSeconds(30), ct);
        var entries = await ReconciliationE2eDatabase.GetEntriesAsync(_fixture.DatabasePath, run.Id, ct);
        var entry = Assert.Single(entries);

        Assert.Equal(1, run.AccountCount);
        Assert.Equal(0, run.BalanceDeviationCount);
        Assert.Equal(0, run.AggregateDeviationCount);
        Assert.Equal("ConsistentOnly", entry.AccountName);
        Assert.Equal(42.00m, entry.PreviousBalance);
        Assert.Equal(42.00m, entry.NewBalance);
        Assert.Equal(0m, entry.Difference);
        Assert.Equal(0, entry.WrongAggregateCount + entry.MissingAggregateCount + entry.SurplusAggregateCount + entry.UnreadableAggregateCount);
        Assert.Contains("Accounts checked: 1", notification.Message);
        Assert.Contains("No deviations were found", notification.Message);

        await using var session = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(_fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, _fixture.BaseUrl, ReconciliationUpgradeLifecycleFixture.ConsistentUsername, ReconciliationUpgradeLifecycleFixture.Password);
        await ReconciliationBrowserFlow.OpenReconciliationNotificationAsync(session, "No deviations were found");
        var listText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("ConsistentOnly", listText);
        Assert.Contains("42.00", listText);
        Assert.Contains("Completed", listText);

        await ReconciliationBrowserFlow.OpenProtocolEntryAsync(session, "ConsistentOnly");
        var detailText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("No period values corrected", detailText);
    }

    /// <summary>
    /// Task 160: protocol entries, period details and notifications stay owner-scoped. Another user and
    /// an administrator cannot open the primary user's detail route or see its account names; their own
    /// notifications contain only their own run counts.
    /// </summary>
    [Fact]
    public async Task ReconciliationProtocol_ShouldStayIsolatedFromOtherUserAndAdministrator()
    {
        var ct = TestContext.Current.CancellationToken;
        var content = _fixture.LegacyContent!;
        var primaryRun = await ReconciliationE2eDatabase.WaitForRunAsync(
            _fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
        await ReconciliationE2eDatabase.WaitForRunAsync(
            _fixture.DatabasePath,
            _fixture.OtherUserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
        await ReconciliationE2eDatabase.WaitForRunAsync(
            _fixture.DatabasePath,
            _fixture.AdminUserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);

        var primaryNotification = await ReconciliationE2eDatabase.WaitForNotificationAsync(_fixture.DatabasePath, content.UserId, TimeSpan.FromSeconds(30), ct);
        var otherNotification = await ReconciliationE2eDatabase.WaitForNotificationAsync(_fixture.DatabasePath, _fixture.OtherUserId, TimeSpan.FromSeconds(30), ct);
        var adminNotification = await ReconciliationE2eDatabase.WaitForNotificationAsync(_fixture.DatabasePath, _fixture.AdminUserId, TimeSpan.FromSeconds(30), ct);
        Assert.Contains("Accounts checked: 3", primaryNotification.Message);
        Assert.Contains("Accounts checked: 1", otherNotification.Message);
        Assert.Contains("Accounts checked: 0", adminNotification.Message);
        Assert.DoesNotContain("GiroLegacy", otherNotification.Message + adminNotification.Message);

        var primaryEntries = await ReconciliationE2eDatabase.GetEntriesAsync(_fixture.DatabasePath, primaryRun.Id, ct);
        var primaryEntryId = Assert.Single(primaryEntries, e => e.AccountId == content.AccountId).Id;

        await using var otherSession = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(_fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(otherSession, _fixture.BaseUrl, ReconciliationUpgradeLifecycleFixture.OtherUsername, ReconciliationUpgradeLifecycleFixture.Password);
        await ReconciliationBrowserFlow.OpenProtocolListDirectlyAsync(otherSession);
        var otherText = await ReconciliationBrowserFlow.BodyTextAsync(otherSession);
        Assert.Contains(ReconciliationUpgradeLifecycleFixture.OtherAccountName, otherText);
        Assert.DoesNotContain("GiroLegacy", otherText);
        Assert.DoesNotContain(ReconciliationUpgradeLifecycleFixture.MixedAccountName, otherText);
        Assert.DoesNotContain(ReconciliationUpgradeLifecycleFixture.ConsistentAccountName, otherText);

        // Directly opening another owner's detail id is denied by the API owner filter and surfaces as
        // the explicit not-found protocol state, not as data leakage.
        await otherSession.Page.GotoAsync($"list/accounts/reconciliation/{primaryEntryId}");
        await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(otherSession.Page, $"fmReconDenied{Guid.NewGuid():N}");
        var deniedText = await ReconciliationBrowserFlow.BodyTextAsync(otherSession);
        Assert.Contains("The protocol entry was not found.", deniedText);
        Assert.DoesNotContain("GiroLegacy", deniedText);

        await using var adminSession = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(_fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(adminSession, _fixture.BaseUrl, ReconciliationUpgradeLifecycleFixture.AdminUsername, ReconciliationUpgradeLifecycleFixture.Password);
        await ReconciliationBrowserFlow.OpenProtocolListDirectlyAsync(adminSession);
        var adminText = await ReconciliationBrowserFlow.BodyTextAsync(adminSession);
        Assert.Contains("The run did not include any accounts.", adminText);
        Assert.DoesNotContain("GiroLegacy", adminText);
        Assert.DoesNotContain(ReconciliationUpgradeLifecycleFixture.OtherAccountName, adminText);

        await adminSession.Page.GotoAsync($"list/accounts/reconciliation/{primaryEntryId}");
        await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(adminSession.Page, $"fmReconAdminDenied{Guid.NewGuid():N}");
        var adminDeniedText = await ReconciliationBrowserFlow.BodyTextAsync(adminSession);
        Assert.Contains("The protocol entry was not found.", adminDeniedText);
        Assert.DoesNotContain("GiroLegacy", adminDeniedText);
    }
}
