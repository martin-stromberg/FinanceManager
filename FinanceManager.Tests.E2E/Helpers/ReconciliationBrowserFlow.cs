using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Browser-flow primitives shared by the reconciliation lifecycle E2E tests. They intentionally use
/// visible UI state (notification text, table rows and stable Blazor rendering) rather than fixed sleeps.
/// </summary>
internal static class ReconciliationBrowserFlow
{
    /// <summary>
    /// Creates an isolated Chromium session with an English browser locale.
    /// </summary>
    /// <param name="fixture">Gestartete Webanwendungs-Fixture des Tests.</param>
    /// <returns>Die neu erzeugte englischsprachige Browsersitzung.</returns>
    public static Task<PlaywrightBrowserSession> CreateEnglishSessionAsync(PlaywrightWebAppFixture fixture)
        => fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions { Locale = "en-US" });

    /// <summary>
    /// Logs in through the real interactive login form and waits for the authenticated home page.
    /// </summary>
    /// <param name="session">Isolierte Browsersitzung des Tests.</param>
    /// <param name="baseUrl">Basis-URL der gestarteten Testanwendung.</param>
    /// <param name="username">Benutzername für die UI-Anmeldung.</param>
    /// <param name="password">Kennwort des Testbenutzers für die UI-Anmeldung.</param>
    public static async Task LoginThroughUiAsync(PlaywrightBrowserSession session, string baseUrl, string username, string password)
    {
        var auth = new AuthGateway(session.Page, baseUrl);
        await auth.LoginThroughUiAsync(username, password);
        await BlazorServerSync.WaitForBlazorInteractivityAsync(session.Page);
    }

    /// <summary>
    /// Opens the reconciliation notification containing the supplied text through its visible Open action
    /// and waits until the protocol list is interactively rendered and stable.
    /// </summary>
    /// <param name="session">Isolierte Browsersitzung des Tests.</param>
    /// <param name="notificationText">Sichtbarer Text der zu öffnenden Benachrichtigung.</param>
    public static async Task OpenReconciliationNotificationAsync(PlaywrightBrowserSession session, string notificationText)
    {
        var page = session.Page;
        var item = page.Locator(".notif-item", new() { HasText = notificationText });
        await item.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var key = $"fmReconNotif{Guid.NewGuid():N}";
        await BlazorServerSync.CaptureElementBaselineAsync(page, "body", key);
        await item.Locator("button.notif-open").ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Contains("/list/accounts/reconciliation", StringComparison.OrdinalIgnoreCase));
        await WaitForStableProtocolTableAsync(page, key);
    }

    /// <summary>
    /// Navigates directly to the authenticated user's reconciliation protocol list through the browser.
    /// </summary>
    /// <param name="session">Isolierte Browsersitzung des Tests.</param>
    public static async Task OpenProtocolListDirectlyAsync(PlaywrightBrowserSession session)
    {
        var page = session.Page;
        await page.GotoAsync("list/accounts/reconciliation");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        await WaitForStableProtocolTableAsync(page, $"fmReconDirect{Guid.NewGuid():N}");
    }

    /// <summary>
    /// Waits for the generic protocol table to become continuously stable.
    /// </summary>
    /// <param name="page">Aktive Playwright-Seite des Browsers.</param>
    /// <param name="stateKey">Eindeutiger Schlüssel des stabilen Tabellenzustands.</param>
    public static async Task WaitForStableProtocolTableAsync(IPage page, string stateKey)
    {
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        await BlazorServerSync.WaitForStableElementAsync(
            page,
            ".generic-list-table-wrap",
            stateKey,
            "reconciliation protocol table",
            quietMilliseconds: 300,
            timeoutMilliseconds: 20_000);
    }

    /// <summary>
    /// Clicks a visible protocol row by account-name text and waits for the period-detail table.
    /// </summary>
    /// <param name="session">Isolierte Browsersitzung des Tests.</param>
    /// <param name="accountName">Anzeigename des gesuchten Kontos.</param>
    public static async Task OpenProtocolEntryAsync(PlaywrightBrowserSession session, string accountName)
    {
        var page = session.Page;
        var row = page.Locator(".generic-list-table-wrap tbody tr.list-data-row", new() { HasText = accountName });
        await row.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var key = $"fmReconRow{Guid.NewGuid():N}";
        await BlazorServerSync.CaptureElementBaselineAsync(page, ".generic-list-table-wrap", key);
        await row.ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Contains("/list/accounts/reconciliation/", StringComparison.OrdinalIgnoreCase));
        await WaitForStableProtocolTableAsync(page, key);
    }

    /// <summary>
    /// Returns the rendered body text. Kept as a single place in case whitespace normalization is needed.
    /// </summary>
    /// <param name="session">Isolierte Browsersitzung des Tests.</param>
    /// <returns>Der sichtbare Text des gerenderten Body-Elements.</returns>
    public static Task<string> BodyTextAsync(PlaywrightBrowserSession session)
        => session.Page.Locator("body").InnerTextAsync();
}
