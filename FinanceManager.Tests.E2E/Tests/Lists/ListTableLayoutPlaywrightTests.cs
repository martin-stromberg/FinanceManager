namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end verification of the generic list table layout (issue #616): every table rendered by
/// <c>GenericListPage</c> uses a fixed layout that scales with its container, so no horizontal
/// scrollbar appears on the wrapper at desktop widths (> 900 px). Overlong cell content is
/// truncated to a single line with an ellipsis while the full text stays available through the
/// native title tooltip. Screenshots of the affected views are captured for the visual acceptance.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class ListTableLayoutPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListTableLayoutPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public ListTableLayoutPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// The accounts list must render without a horizontal table overflow at a wide desktop
    /// viewport (1280 px) and still fit after shrinking the browser window to ~960 px, because
    /// the fixed table layout scales the columns down proportionally.
    /// </summary>
    [Fact]
    public async Task AccountsList_DesktopViewports_NoTableHorizontalOverflow()
    {
        await using var session = await _fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 }
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "table-layout");
        await new AccountsApiSeedHelper(page).CreateAccountAsync("E2E Table Layout", "DE50700500000007882930");

        var list = new ListPageGateway(page);
        await list.OpenAccountsAsync();

        await list.AssertNoTableHorizontalOverflowAsync();
        await CaptureAsync(page, "s6-accounts-table-1280");

        await page.SetViewportSizeAsync(960, 900);
        await page.WaitForTimeoutAsync(300);

        await list.AssertNoTableHorizontalOverflowAsync();
        await CaptureAsync(page, "s6-accounts-table-960");
    }

    /// <summary>
    /// An account whose name exceeds the proportional column share must be truncated to a single
    /// line inside the cell while the td title attribute carries the full name and the table
    /// stays inside its wrapper.
    /// </summary>
    [Fact]
    public async Task AccountsList_LongAccountName_TruncatesCellWithFullTextTooltip()
    {
        await using var session = await _fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            ViewportSize = new ViewportSize { Width = 960, Height = 900 }
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "table-layout-long");
        var longName = $"E2E {Guid.NewGuid():N} Girokonto mit einem sehr langen Kontonamen, der die vorgesehene Spaltenbreite bei Weitem uebersteigt";
        await new AccountsApiSeedHelper(page).CreateAccountAsync(longName, "DE50700500000007882931");

        var list = new ListPageGateway(page);
        await list.OpenAccountsAsync();
        await list.WaitForAccountVisibleAsync(longName[..40]);

        var nameCell = page.Locator("tbody tr").Filter(new() { HasText = longName[..40] }).Locator("td").Nth(1);
        Assert.Equal(longName, (await nameCell.GetAttributeAsync("title")));

        var isTruncated = await nameCell.EvaluateAsync<bool>("el => el.scrollWidth > el.clientWidth + 1");
        TestAssert.WithContext("the overlong account name must be truncated inside the fixed-layout cell", () => Assert.True(isTruncated));

        await list.AssertNoTableHorizontalOverflowAsync();
        await CaptureAsync(page, "s6-accounts-table-long-name");
    }

    /// <summary>
    /// The rules table embedded in the budget purpose card renders through the same
    /// <c>GenericListPage</c> renderer and must fit its wrapper without horizontal overflow at a
    /// narrow desktop width.
    /// </summary>
    [Fact]
    public async Task BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow()
    {
        await using var session = await _fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            ViewportSize = new ViewportSize { Width = 960, Height = 900 }
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "table-layout-budget");

        var contactId = await BrowserApiHelper.PostJsonAsync<object, System.Text.Json.JsonElement>(page, "api/contacts",
            new { Name = "E2E Table Layout Contact", Type = 2, CategoryId = (Guid?)null, Description = (string?)null, IsPaymentIntermediary = (bool?)false })
            .ContinueWith(t => t.Result.GetProperty("id").GetGuid());
        var purposeId = await BrowserApiHelper.PostJsonAsync<object, System.Text.Json.JsonElement>(page, "api/budget/purposes",
            new { Name = "E2E Table Layout Purpose", SourceType = 0, SourceId = contactId, Description = (string?)null, BudgetCategoryId = (Guid?)null })
            .ContinueWith(t => t.Result.GetProperty("id").GetGuid());
        await BrowserApiHelper.PostJsonAsync<object, System.Text.Json.JsonElement>(page, "api/budget/rules",
            new { BudgetPurposeId = (Guid?)purposeId, BudgetCategoryId = (Guid?)null, Amount = 42m, Interval = 0, CustomIntervalMonths = (int?)null, StartDate = "2025-01-01", EndDate = (string?)null });

        await page.GotoAsync($"/card/budget/purposes/{purposeId}");
        await page.Locator(".card-embedded-list .generic-list-table-wrap tbody tr").First
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });

        await new ListPageGateway(page).AssertNoTableHorizontalOverflowAsync();
        await CaptureAsync(page, "s6-budget-purpose-rules-table-960");
    }

    /// <summary>
    /// The MCP access list - the third <c>GenericListPage</c> hosting context - must fit its
    /// wrapper without horizontal overflow at a narrow desktop width.
    /// </summary>
    [Fact]
    public async Task McpAccessList_DesktopViewport_NoTableHorizontalOverflow()
    {
        await using var session = await _fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            ViewportSize = new ViewportSize { Width = 960, Height = 900 }
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "table-layout-mcp");

        await page.GotoAsync("/list/mcp-accesses");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await new ListPageGateway(page).AssertNoTableHorizontalOverflowAsync();
        await CaptureAsync(page, "s6-mcp-accesses-table-960");
    }

    /// <summary>
    /// The account postings list - whose column widths were converted from rem to percent - must
    /// fit its wrapper without horizontal overflow at the narrowest supported desktop width, so
    /// the no-scroll guarantee holds for the rem-converted tables too.
    /// </summary>
    [Fact]
    public async Task AccountPostingsList_NarrowDesktopViewport_NoTableHorizontalOverflow()
    {
        await using var session = await _fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            ViewportSize = new ViewportSize { Width = 960, Height = 900 }
        });
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "table-layout-postings");

        var seed = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var account = await seed.CreateAccountWithBalanceAsync(
            "E2E Postings Table",
            "DE50700500000007882932",
            AccountType.Giro,
            100m,
            "E2E Postings Bank",
            [new AccountsApiSeedHelper.SeededPosting(DateTime.Today, -42m)]);

        await page.GotoAsync($"/list/postings/account/{account.AccountId}");
        await page.Locator(".generic-list-table-wrap tbody tr").First
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });

        await new ListPageGateway(page).AssertNoTableHorizontalOverflowAsync();
        await CaptureAsync(page, "s6-postings-table-960");
    }

    /// <summary>
    /// Captures a full-page acceptance screenshot into the test output directory.
    /// </summary>
    /// <param name="page">Playwright page.</param>
    /// <param name="name">Screenshot file name without extension.</param>
    private static async Task CaptureAsync(IPage page, string name)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "acceptance-shots");
        Directory.CreateDirectory(dir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"{name}.png"), FullPage = true });
    }

    /// <summary>
    /// Creates a fresh user via the test seeder and logs in through the UI.
    /// </summary>
    /// <param name="page">Playwright page.</param>
    /// <param name="prefix">Username prefix.</param>
    /// <returns>The seeded user.</returns>
    private async Task<FinanceManager.Domain.Users.User> LoginNewUserAsync(IPage page, string prefix)
    {
        var username = $"{prefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        var user = await seeder.EnsureUserAsync(username, password, timeZoneId: "UTC");
        await auth.LoginAsync(username, password);
        return user;
    }
}
