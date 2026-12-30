using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Browser end-to-end coverage of the monitor stall alarm (scenario 8, probe T2): a permanently
/// unsuccessful monitor is reported to active administrators only - without financial details and
/// without an open button - while regular users never see the technical alarm.
/// <para>
/// Documented trigger design: value corruption alone cannot fail the lenient read-only check, whose
/// raw reader evidences every corrupt value instead of throwing (verified product behavior; a blob or
/// text amount becomes a finding, never an exception). The permanent failure is therefore realized
/// through the deferral path documented in the plan ("the monitor defers the user, and after the third
/// consecutive deferral the failure alarm applies"): the background runner stays disabled, the
/// bootstrap-created open reconciliation keeps its queue entry forever, and every pass defers the
/// owner until the pass counts as unsuccessful. The post-bootstrap user with the unreadable aggregate
/// is part of the scenario data and proves alongside that lenient findings still reach their owner.
/// No test code in the product is required for either mechanism.
/// </para>
/// </summary>
public sealed class AccountIntegrityMonitorStallTests
{
    private static readonly TimeSpan AlarmTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Task 167 / scenario 8 (T2): the administrator receives the stall alarm without financial
    /// details and without a navigation button; regular users never see it, and the application
    /// stays usable for everyone.
    /// </summary>
    [Fact]
    public async Task MonitorStall_ShouldNotifyOnlyAdministrator_WithoutFinancialDetailsOrButton()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fixture = new ReconciliationMonitorStallFixture();
        await fixture.InitializeAsync();
        var content = fixture.LegacyContent!;

        // The runner never executes the queued reconciliation: the run stays open and the queue
        // entry defers the owner in every monitor pass.
        var openRun = await ReconciliationE2eDatabase.WaitForRunAsync(
            fixture.DatabasePath,
            content.UserId,
            r => r.Status == AccountReconciliationStatus.Pending,
            TimeSpan.FromSeconds(30),
            ct);
        Assert.Equal(0, openRun.AttemptCount);

        // Post-bootstrap user with the unreadable aggregate of the scenario: created only now, after
        // the bootstrap, so no reconciliation run exists for them.
        var seeder = new TestUserSeeder(fixture.DatabasePath);
        var stallUser = await seeder.EnsureUserAsync("stall.user", "StallUser1!");
        await using (var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath))
        {
            db.Users.Single(u => u.Id == stallUser.Id).SetPreferredLanguage("en");
            var bank = new Contact(stallUser.Id, "Stall Bank", ContactType.Bank, null);
            db.Add(bank);
            var account = new Account(stallUser.Id, AccountType.Giro, "StallGiro", null, bank.Id);
            account.AdjustBalance(10.00m);
            db.Add(account);
            db.Add(new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc), 10.00m));
            var aggregate = new PostingAggregate(
                PostingKind.Bank,
                account.Id,
                null,
                null,
                null,
                new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                AggregatePeriod.Month,
                dateKind: AggregateDateKind.Booking);
            aggregate.Add(10.00m);
            db.Add(aggregate);
            await db.SaveChangesAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE PostingAggregates SET Amount = {"unlesbar"} WHERE Id = {aggregate.Id.ToString().ToUpperInvariant()}",
                ct);
        }

        // The alarm reaches the administrator's notification store within the stall budget.
        Domain.Notifications.Notification? alarm = null;
        var alarmFound = await ReconciliationE2eDatabase.WaitForAsync(async () =>
        {
            alarm = await ReconciliationE2eDatabase.GetNotificationAsync(fixture.DatabasePath, fixture.AdminUserId, "account-integrity-monitor:stalled", ct);
            return alarm != null;
        }, AlarmTimeout, ct);
        Assert.True(alarmFound, "The monitor stall alarm did not reach the administrator within the expected time.");
        Assert.NotNull(alarm);
        Assert.Equal("account-integrity-monitor:stalled", alarm!.TriggerEventKey);

        // The lenient path stays alive in parallel: the post-bootstrap user receives their unreadable
        // finding as a regular integrity notification.
        var findingFound = await ReconciliationE2eDatabase.WaitForAsync(async () =>
            await ReconciliationE2eDatabase.GetNotificationAsync(fixture.DatabasePath, stallUser.Id, "account-integrity:", ct) != null,
            TimeSpan.FromSeconds(30),
            ct);
        Assert.True(findingFound, "The unreadable aggregate of the post-bootstrap user was not reported as a lenient finding.");

        // Administrator browser: the alarm is visible, carries no financial details and no Open button.
        await using var adminSession = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(adminSession, fixture.BaseUrl, ReconciliationMonitorStallFixture.AdminUsername, ReconciliationMonitorStallFixture.Password);
        var adminHomeText = await ReconciliationBrowserFlow.BodyTextAsync(adminSession);
        Assert.Contains("Integrity monitor disrupted", adminHomeText);
        Assert.Contains("Please check the application operation", adminHomeText);
        Assert.DoesNotContain("GiroLegacy", adminHomeText);
        Assert.DoesNotContain("StallGiro", adminHomeText);
        Assert.DoesNotContain("999.99", adminHomeText);
        Assert.DoesNotContain("250.75", adminHomeText);

        var alarmItem = adminSession.Page.Locator(".notif-item", new() { HasText = "Integrity monitor disrupted" });
        await alarmItem.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.Equal(0, await alarmItem.Locator("button.notif-open").CountAsync());

        // The application stays usable: the administrator can reach the setup card.
        await adminSession.Page.GotoAsync("card/setup");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(adminSession.Page);
        var setupText = await ReconciliationBrowserFlow.BodyTextAsync(adminSession);
        Assert.True(setupText.Length > 200, "The setup card must render for the administrator during the monitor stall.");

        // Regular users never see the technical alarm - neither the legacy owner nor the
        // post-bootstrap user whose unreadable value is part of the scenario.
        await using var userSession = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(userSession, fixture.BaseUrl, TestHelpers.LegacyDatabaseBuilder.LegacyUsername, TestHelpers.LegacyDatabaseBuilder.LegacyPassword);
        var userHomeText = await ReconciliationBrowserFlow.BodyTextAsync(userSession);
        Assert.DoesNotContain("Integrity monitor disrupted", userHomeText);

        await using var stallUserSession = await ReconciliationBrowserFlow.CreateEnglishSessionAsync(fixture);
        await ReconciliationBrowserFlow.LoginThroughUiAsync(stallUserSession, fixture.BaseUrl, "stall.user", "StallUser1!");
        var stallUserHomeText = await ReconciliationBrowserFlow.BodyTextAsync(stallUserSession);
        Assert.DoesNotContain("Integrity monitor disrupted", stallUserHomeText);
        Assert.Contains("Account integrity deviation", stallUserHomeText);
        Assert.DoesNotContain("unlesbar", stallUserHomeText);

        // Persistence cross-check: the alarm exists for the administrator only.
        await using (var db = ReconciliationE2eDatabase.CreateContext(fixture.DatabasePath))
        {
            var alarmRows = await db.Notifications.AsNoTracking()
                .Where(n => n.TriggerEventKey == "account-integrity-monitor:stalled")
                .ToListAsync(ct);
            Assert.Single(alarmRows);
            Assert.Equal(fixture.AdminUserId, alarmRows[0].OwnerUserId);
            Assert.DoesNotContain("GiroLegacy", alarmRows[0].Message);
            Assert.DoesNotContain("StallGiro", alarmRows[0].Message);
        }
    }
}
