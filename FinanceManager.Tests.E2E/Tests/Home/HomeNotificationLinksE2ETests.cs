using FinanceManager.Domain.Notifications;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Home;

/// <summary>
/// Browser regression coverage of existing home-notification link families (task 172): a
/// security error opens the security card, a setup hint opens the setup card, and an unknown key
/// renders no dead Open button. Trigger keys are seeded directly; navigation itself happens only
/// through the visible browser UI.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class HomeNotificationLinksE2ETests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeNotificationLinksE2ETests"/> class.
    /// </summary>
    /// <param name="fixture">Shared browser application fixture.</param>
    public HomeNotificationLinksE2ETests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Covers all three required key families in one continuous browser session: known targets must
    /// be relative application routes and unknown keys must have no action at all.
    /// </summary>
    [Fact]
    public async Task NotificationLinks_ShouldOpenKnownTargets_AndHideUnknownTarget()
    {
        var ct = TestContext.Current.CancellationToken;
        var username = $"notif-links-{Guid.NewGuid():N}";
        const string password = "NotifyMe1!";
        var user = await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password, timeZoneId: "UTC");

        Guid securityId;
        const string securityTitle = "E2E Security Error";
        const string setupTitle = "E2E Setup Hint";
        const string unknownTitle = "E2E Unknown Hint";
        await using (var db = CreateContext())
        {
            var trackedUser = await db.Users.SingleAsync(u => u.Id == user.Id, ct);
            trackedUser.SetPreferredLanguage("en");
            var security = new Security(user.Id, "E2E Notification ETF", $"NL{Guid.NewGuid():N}"[..10].ToUpperInvariant(), null, null, "EUR", null);
            db.Securities.Add(security);
            securityId = security.Id;
            db.Notifications.AddRange(
                CreateNotification(user.Id, securityTitle, "Price download failed.", $"security:error:{securityId}"),
                CreateNotification(user.Id, setupTitle, "Review the blocked address.", "setup:ip-blocks?focus=198.51.100.7"),
                CreateNotification(user.Id, unknownTitle, "This key intentionally has no target.", "unknown:e2e"));
            await db.SaveChangesAsync(ct);
        }

        await using var session = await _fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            Locale = "en-US",
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 }
        });
        var page = session.Page;
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, _fixture.BaseUrl, username, password);

        var unknown = NotificationItem(page, unknownTitle);
        await unknown.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.Equal(0, await unknown.Locator(".notif-actions button").CountAsync());
        Assert.Equal(1, await unknown.Locator("button.notif-dismiss").CountAsync());

        // security:error:<id> resolves to the owning security card through the visible action.
        var securityItem = NotificationItem(page, securityTitle);
        await securityItem.Locator(".notif-actions button").ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Equals($"/card/securities/{securityId}", StringComparison.OrdinalIgnoreCase), new() { Timeout = 15_000 });
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        await page.WaitForFunctionAsync(
            "() => document.body.innerText.includes('E2E Notification ETF') || Array.from(document.querySelectorAll('input')).some(input => input.value.includes('E2E Notification ETF'))",
            null,
            new() { Timeout = 15_000 });
        Assert.Contains("back=", new Uri(page.Url).Query, StringComparison.OrdinalIgnoreCase);

        // setup:<section>?<query> resolves to the real setup card route; the query is preserved.
        await page.GotoAsync("./");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        var setupItem = NotificationItem(page, setupTitle);
        await setupItem.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await setupItem.Locator(".notif-actions button").ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Equals("/card/setup", StringComparison.OrdinalIgnoreCase), new() { Timeout = 15_000 });
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        Assert.Contains("focus=198.51.100.7", new Uri(page.Url).Query, StringComparison.OrdinalIgnoreCase);
        await page.Locator(".setup-sections").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.Contains("Settings", await page.Locator("body").InnerTextAsync());

        // Returning home must not have created or removed actions silently: the unknown key still has none.
        await page.GotoAsync("./");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        Assert.Equal(0, await NotificationItem(page, unknownTitle).Locator(".notif-actions button").CountAsync());
    }

    private static ILocator NotificationItem(IPage page, string title)
        => page.Locator(".notif-item", new() { HasText = title });

    private static Notification CreateNotification(Guid ownerUserId, string title, string message, string triggerKey)
        => new()
        {
            OwnerUserId = ownerUserId,
            Title = title,
            Message = message,
            Type = NotificationType.EventDriven,
            Target = NotificationTarget.HomePage,
            ScheduledDateUtc = DateTime.UtcNow.AddMinutes(-1),
            IsEnabled = true,
            IsDismissed = false,
            TriggerEventKey = triggerKey,
            CreatedUtc = DateTime.UtcNow
        };

    private AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_fixture.DatabasePath};Pooling=False")
            .Options;
        return new AppDbContext(options);
    }
}
