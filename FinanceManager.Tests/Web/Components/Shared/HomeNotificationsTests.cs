using Bunit;
using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Admin;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Web.Components.Shared;

/// <summary>
/// Tests notification-trigger navigation on the home page: known keys receive a relative open target,
/// while intentionally unknown keys do not offer a dead open button.
/// </summary>
public sealed class HomeNotificationsTests : BunitContext
{
    private const string SecurityId = "11111111-1111-1111-1111-111111111111";
    private const string AccountId = "22222222-2222-2222-2222-222222222222";
    private const string EncodedHomeBack = "http%3A%2F%2Flocalhost%2F";

    /// <summary>
    /// Verifies the relative target of every known trigger-key family, including the existing setup
    /// and security keys and the new account-reconciliation and account-integrity keys.
    /// </summary>
    /// <param name="triggerKey">Notification trigger key.</param>
    /// <param name="expectedTarget">Expected relative navigation target.</param>
    [Theory]
    [InlineData("setup:profile?tab=security", "card/setup?tab=security")]
    [InlineData("security:golden-cross:" + SecurityId, "card/securities/" + SecurityId + "?back=" + EncodedHomeBack)]
    [InlineData("security:error:" + SecurityId, "card/securities/" + SecurityId + "?back=" + EncodedHomeBack)]
    [InlineData("account-reconciliation:completed", "list/accounts/reconciliation?back=" + EncodedHomeBack)]
    [InlineData("account-reconciliation:failed", "list/accounts/reconciliation?back=" + EncodedHomeBack)]
    [InlineData("account-integrity:" + AccountId + ":balance", "card/accounts/" + AccountId + "?back=" + EncodedHomeBack + "&integrity=1")]
    public void OpenButton_ShouldNavigateToRelativeTarget_ForKnownTriggerKeys(string triggerKey, string expectedTarget)
    {
        RegisterServices(CreateApiWithNotification(triggerKey));

        var cut = Render<HomeNotifications>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("button.notif-open")));
        cut.Find("button.notif-open").Click();

        var navigation = Services.GetRequiredService<NavigationManager>();
        Assert.EndsWith(expectedTarget, navigation.Uri, StringComparison.Ordinal);
        Assert.DoesNotContain("://localhost//", navigation.Uri, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that keys without a deliberately implemented target — including malformed integrity
    /// keys, unrelated security/mcp keys and the watchdog key — render no open button at all.
    /// </summary>
    /// <param name="triggerKey">Notification trigger key.</param>
    [Theory]
    [InlineData("security:trend-reversal:" + SecurityId)]
    [InlineData("mcp-access:" + SecurityId + ":pending")]
    [InlineData("account-integrity-monitor:stalled")]
    [InlineData("account-integrity:not-a-guid:balance")]
    [InlineData("account-integrity:" + AccountId)]
    [InlineData("unknown:key")]
    public void OpenButton_ShouldBeHidden_ForUnknownTriggerKeys(string triggerKey)
    {
        RegisterServices(CreateApiWithNotification(triggerKey));

        var cut = Render<HomeNotifications>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".notif-item")));
        Assert.Empty(cut.FindAll("button.notif-open"));
        Assert.NotEmpty(cut.FindAll("button.notif-dismiss"));
    }

    /// <summary>
    /// Verifies that a notification without any trigger key likewise renders no open button while
    /// keeping the notification itself and its dismiss action visible.
    /// </summary>
    [Fact]
    public void OpenButton_ShouldBeHidden_WhenTriggerKeyIsMissing()
    {
        RegisterServices(CreateApiWithNotification(null));

        var cut = Render<HomeNotifications>();

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".notif-item")));
        Assert.Empty(cut.FindAll("button.notif-open"));
        Assert.NotEmpty(cut.FindAll("button.notif-dismiss"));
    }

    /// <summary>
    /// Verifies the visible, target-specific open-action labels of the notification (usability
    /// review finding 7): the button shows text instead of a bare icon and carries an aria-label.
    /// </summary>
    /// <param name="triggerKey">Notification trigger key.</param>
    /// <param name="expectedLabel">Expected visible German label of the open action.</param>
    [Theory]
    [InlineData("account-reconciliation:completed", "Abgleichsprotokoll öffnen")]
    [InlineData("account-integrity:" + AccountId + ":balance", "Konto prüfen")]
    [InlineData("security:error:" + SecurityId, "Wertpapier öffnen")]
    [InlineData("setup:profile", "Einstellungen öffnen")]
    public void OpenButton_ShouldShowTargetSpecificLabelAndAriaLabel(string triggerKey, string expectedLabel)
        => RunWithGermanCulture(() =>
        {
            RegisterServices(CreateApiWithNotification(triggerKey));

            var cut = Render<HomeNotifications>();

            cut.WaitForAssertion(() =>
            {
                var button = cut.Find("button.notif-open");
                Assert.Contains(expectedLabel, button.TextContent);
                var ariaLabel = button.GetAttribute("aria-label");
                Assert.False(string.IsNullOrWhiteSpace(ariaLabel));
                Assert.StartsWith(expectedLabel, ariaLabel, StringComparison.Ordinal);
            });
        });

    /// <summary>
    /// Verifies the metadata correction of the notification list (usability review finding 7):
    /// event-driven and system-alert notifications show the localized creation time instead of the
    /// raw ScheduledOn resource key, while monthly reminders keep their due-date meaning.
    /// </summary>
    [Fact]
    public void Metadata_ShouldShowLocalizedReportedOn_ForEventDrivenNotifications()
        => RunWithGermanCulture(() =>
        {
            RegisterServices(CreateApiWithNotification("account-reconciliation:completed", type: 1));

            var cut = Render<HomeNotifications>();

            cut.WaitForAssertion(() =>
            {
                var meta = cut.Find(".notif-meta");
                Assert.Contains("Gemeldet am", meta.TextContent);
                Assert.DoesNotContain("ScheduledOn", meta.TextContent);
            });
        });

    /// <summary>
    /// Verifies that monthly reminders keep the scheduled due-date metadata because for them the
    /// scheduled date is the meaningful user information.
    /// </summary>
    [Fact]
    public void Metadata_ShouldKeepScheduledOn_ForMonthlyReminders()
        => RunWithGermanCulture(() =>
        {
            RegisterServices(CreateApiWithNotification(null, type: 0));

            var cut = Render<HomeNotifications>();

            cut.WaitForAssertion(() =>
            {
                var meta = cut.Find(".notif-meta");
                Assert.Contains("Fällig am", meta.TextContent);
            });
        });

    private static void RunWithGermanCulture(Action action)
    {
        var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
        var originalUiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        var german = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        System.Globalization.CultureInfo.CurrentCulture = german;
        System.Globalization.CultureInfo.CurrentUICulture = german;
        try
        {
            action();
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = originalCulture;
            System.Globalization.CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    private void RegisterServices(Mock<IApiClient> api)
    {
        Services.AddSingleton(api.Object);
        Services.AddSingleton(new HttpClient());
        Services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        // the component uses its own resource set (Resources/Components/Shared/HomeNotifications),
        // resolved through the standard factory exactly as in the application
        Services.AddLocalization(o => o.ResourcesPath = "Resources");
    }

    private static Mock<IApiClient> CreateApiWithNotification(string? triggerKey, int type = 1)
    {
        var api = new Mock<IApiClient>();
        var notification = new NotificationDto(
            Guid.NewGuid(),
            "Titel",
            "Nachricht",
            type,
            0,
            DateTime.UtcNow,
            false,
            DateTime.UtcNow,
            triggerKey);
        api.Setup(a => a.Notifications_ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([notification]);
        return api;
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; } = Guid.NewGuid();
        public string? PreferredLanguage => "de";
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
    }
}
