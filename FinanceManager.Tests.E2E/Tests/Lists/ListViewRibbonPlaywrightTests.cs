namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end verification of the uniform "Ansicht" ribbon group on the overview lists
/// (issues #594/#595/#596/#598): on the securities list the "Suche zurücksetzen" action must be
/// disabled while no search term is set and become enabled once a term filters the list, "Neu laden"
/// must reload the list without losing the search term, and "Suche zurücksetzen" must clear the
/// term and reload the full list.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class ListViewRibbonPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListViewRibbonPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public ListViewRibbonPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// On the securities overview the "Ansicht" group drives the search lifecycle: ClearSearch is
    /// disabled without a term, enabled once a term filters the list, Reload keeps the term and the
    /// filtered result, and ClearSearch restores the full unfiltered list.
    /// </summary>
    [Fact]
    public async Task SecuritiesList_ViewRibbon_ClearSearchAndReload()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "view-ribbon-sec");

        var token = Guid.NewGuid().ToString("N")[..8];
        await CreateSecurityAsync(page, $"E2E {token} AlphaSec", $"SEC-{token}-A");
        await CreateSecurityAsync(page, $"E2E {token} BetaSec", $"SEC-{token}-B");

        await page.GotoAsync("list/securities");
        await WaitForRowAsync(page, "AlphaSec");
        await WaitForRowAsync(page, "BetaSec");

        var clearSearch = page.Locator("button#ClearSearch");
        var reload = page.Locator("button#Reload");
        await clearSearch.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await reload.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await WaitForDisabledStateAsync(page, "button#ClearSearch", disabled: true);
        await CaptureAsync(page, "s1-securities-view-ribbon-unfiltered");

        await ApplySearchAsync(page, "alphasec", "BetaSec", 0);
        await WaitForRowAsync(page, "AlphaSec");
        await WaitForDisabledStateAsync(page, "button#ClearSearch", disabled: false);
        await CaptureAsync(page, "s1-securities-view-ribbon-filtered");

        // "Neu laden" must keep the search term and the filtered result.
        await reload.ClickAsync();
        await WaitForRowAsync(page, "AlphaSec");
        await TestAssert.WithContextAsync("Reload must keep the active search term", async () => Assert.Equal(0, (await EvaluateRowCountAsync(page, "BetaSec"))));
        Assert.Equal("alphasec", (await page.Locator("input.list-filter-search").InputValueAsync()));

        // "Suche zurücksetzen" must clear the term, reload the full list and deactivate itself.
        await clearSearch.ClickAsync();
        await WaitForRowAsync(page, "AlphaSec");
        await WaitForRowAsync(page, "BetaSec");
        Assert.Empty((await page.Locator("input.list-filter-search").InputValueAsync()));
        await WaitForDisabledStateAsync(page, "button#ClearSearch", disabled: true);
        await CaptureAsync(page, "s1-securities-view-ribbon-cleared");
    }

    /// <summary>
    /// Types a search term and waits until the visible rows match the expectation. Right after
    /// navigation the Blazor circuit can still be starting: input events may get lost and a
    /// provider recreation can overwrite the filtered state with a late unfiltered load, so the
    /// fill is retried until the expectation holds stably.
    /// </summary>
    /// <param name="page">The Playwright page under test.</param>
    /// <param name="value">Search term to type into the search input.</param>
    /// <param name="verifyText">Text whose visible row count is verified after the search applies.</param>
    /// <param name="expectedCount">Expected number of visible rows containing <paramref name="verifyText"/>.</param>
    private static async Task ApplySearchAsync(IPage page, string value, string verifyText, int expectedCount)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await page.Locator("input.list-filter-search").FillAsync(value);
            if (await TryWaitForStableRowCountAsync(page, verifyText, expectedCount, 10000))
            {
                return;
            }
        }
        throw new TimeoutException($"search '{value}' never produced the expected stable row count {expectedCount} for '{verifyText}'");
    }

    /// <summary>
    /// Polls the button's <c>disabled</c> property until the expected state is reached — the ribbon
    /// rebinds <c>Disabled</c> on every render, so the state flips asynchronously after each input.
    /// </summary>
    /// <param name="page">The Playwright page under test.</param>
    /// <param name="selector">CSS selector of the ribbon action button.</param>
    /// <param name="disabled">Expected disabled state.</param>
    private static async Task WaitForDisabledStateAsync(IPage page, string selector, bool disabled)
    {
        var expected = disabled ? "true" : "false";
        await page.WaitForFunctionAsync(
            "(args) => { const el = document.querySelector(args.selector); return !!el && el.disabled === " + expected + "; }",
            arg: new { selector },
            options: new() { Timeout = 15000 });
    }

    private static ILocator RowContaining(IPage page, string text)
        => page.Locator(".generic-list-mobile-card:visible, tbody tr:visible").Filter(new() { HasText = text });

    private static async Task WaitForRowAsync(IPage page, string text)
        => await RowContaining(page, text).First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });

    /// <summary>
    /// Waits until the expected row count is reached and still holds after a settle window —
    /// a provider recreation during circuit startup can overwrite the filtered state, so a
    /// momentary match is not sufficient.
    /// </summary>
    /// <param name="page">The Playwright page under test.</param>
    /// <param name="text">Text to look for inside visible rows.</param>
    /// <param name="expected">Expected number of visible rows containing <paramref name="text"/>.</param>
    /// <param name="timeoutMs">Maximum time in milliseconds to wait for the initial match.</param>
    /// <returns><c>true</c> when the count matched and stayed stable; otherwise <c>false</c>.</returns>
    private static async Task<bool> TryWaitForStableRowCountAsync(IPage page, string text, int expected, int timeoutMs)
    {
        if (!await TryWaitForRowCountAsync(page, text, expected, timeoutMs))
        {
            return false;
        }
        await page.WaitForTimeoutAsync(1200);
        return await EvaluateRowCountAsync(page, text) == expected;
    }

    /// <summary>
    /// Counts the currently visible list rows whose text contains the given string.
    /// </summary>
    /// <param name="page">The Playwright page under test.</param>
    /// <param name="text">Text to look for inside visible rows.</param>
    /// <returns>Number of visible rows containing <paramref name="text"/>.</returns>
    private static async Task<int> EvaluateRowCountAsync(IPage page, string text)
        => await page.EvaluateAsync<int>(
            "(text) => [...document.querySelectorAll('.generic-list-mobile-card, tbody tr')]" +
            ".filter(r => r.offsetParent !== null && (r.textContent || '').includes(text)).length",
            text);

    /// <summary>
    /// Polls until the expected visible row count is reached or the timeout elapses.
    /// </summary>
    /// <param name="page">The Playwright page under test.</param>
    /// <param name="text">Text to look for inside visible rows.</param>
    /// <param name="expected">Expected number of visible rows containing <paramref name="text"/>.</param>
    /// <param name="timeoutMs">Maximum time in milliseconds to wait.</param>
    /// <returns><c>true</c> when the count was reached within the timeout; otherwise <c>false</c>.</returns>
    private static async Task<bool> TryWaitForRowCountAsync(IPage page, string text, int expected, int timeoutMs)
    {
        try
        {
            await page.WaitForFunctionAsync(
                $"([text, expected]) => [...document.querySelectorAll('.generic-list-mobile-card, tbody tr')]" +
                ".filter(r => r.offsetParent !== null && (r.textContent || '').includes(text)).length === expected",
                arg: new object[] { text, expected },
                options: new() { Timeout = timeoutMs });
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    private static async Task CaptureAsync(IPage page, string name)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "acceptance-shots");
        Directory.CreateDirectory(dir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"{name}.png"), FullPage = true });
    }

    private static async Task<Guid> CreateSecurityAsync(IPage page, string name, string identifier)
    {
        var result = await BrowserApiHelper.PostJsonAsync<object, System.Text.Json.JsonElement>(page, "api/securities",
            new { Name = name, Identifier = identifier, CurrencyCode = "EUR", Description = (string?)null, AlphaVantageCode = (string?)null, CategoryId = (Guid?)null });
        return result.GetProperty("id").GetGuid();
    }

    private async Task<string> LoginNewUserAsync(IPage page, string prefix, bool isAdmin = false)
    {
        var username = $"{prefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        await seeder.EnsureUserAsync(username, password, isAdmin: isAdmin, timeZoneId: "UTC");
        await auth.LoginAsync(username, password);
        return username;
    }
}
