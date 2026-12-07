using System.Text.RegularExpressions;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end verification of the <c>Category</c> ribbon action on the security card
/// (<c>/card/securities/{id}</c>): clicking it navigates to the linked security category's card
/// (the view model passes no <c>back</c> parameter itself — the generic <c>OpenCategory</c>
/// page handler appends the current card as <c>back</c> target), an unsaved category selection
/// in the card's lookup field is honored as the navigation target, and the action stays
/// disabled for new/unsaved securities and for securities without an assigned category.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class SecurityCardLinkedActionsPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityCardLinkedActionsPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public SecurityCardLinkedActionsPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Clicking "#Category" on a security with an assigned category navigates to the category card;
    /// the generic <c>OpenCategory</c> page handler appends the current card as <c>back</c> target.
    /// </summary>
    [Fact]
    public async Task SecurityCard_Category_NavigatesToCategoryCard()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "sec-cat-nav");

        var category = await CreateCategoryAsync(page, $"Aktien {Guid.NewGuid():N}");
        var security = await CreateSecurityAsync(page, category.Id);

        await page.GotoAsync($"/card/securities/{security.Id}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var button = page.Locator("#Category");
        await TestAssert.WithContextAsync("the security has a category assigned", async () => Assert.False((await button.IsDisabledAsync())));
        await button.ClickAsync();

        await page.WaitForURLAsync(url => url.Contains($"/card/securities/categories/{category.Id}"));
        Assert.Contains($"/card/securities/categories/{category.Id}", page.Url, StringComparison.Ordinal);
        TestAssert.WithContext("the OpenCategory handler appends the current card as back target", () => Assert.Contains("back=", page.Url, StringComparison.Ordinal));
    }

    /// <summary>
    /// Changing the category lookup to a second category without saving navigates "#Category" to the
    /// newly selected (effective) category instead of the persisted one.
    /// </summary>
    [Fact]
    public async Task SecurityCard_Category_UsesUnsavedSelection()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "sec-cat-pending");

        var persisted = await CreateCategoryAsync(page, $"Aktien {Guid.NewGuid():N}");
        var pending = await CreateCategoryAsync(page, $"Anleihen {Guid.NewGuid():N}");
        var security = await CreateSecurityAsync(page, persisted.Id);

        await page.GotoAsync($"/card/securities/{security.Id}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await SelectCategoryInLookupAsync(page, pending.Name);

        var button = page.Locator("#Category");
        await TestAssert.WithContextAsync("an unsaved category selection counts as the effective value", async () => Assert.False((await button.IsDisabledAsync())));
        await button.ClickAsync();

        await page.WaitForURLAsync(url => url.Contains($"/card/securities/categories/{pending.Id}"));
        Assert.Contains($"/card/securities/categories/{pending.Id}", page.Url, StringComparison.Ordinal);
        Assert.DoesNotContain(persisted.Id.ToString(), page.Url, StringComparison.Ordinal);
    }

    /// <summary>
    /// On the create card (<c>/card/securities/new</c>) "#Category" renders disabled and stays disabled
    /// even after a category is preselected; on a persisted security without a category it is disabled as well.
    /// </summary>
    [Fact]
    public async Task SecurityCard_Category_DisabledOnNewAndWithoutCategory()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "sec-cat-disabled");

        var category = await CreateCategoryAsync(page, $"Fonds {Guid.NewGuid():N}");

        await page.GotoAsync("/card/securities/new");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var button = page.Locator("#Category");
        await button.WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await TestAssert.WithContextAsync("a new, unsaved security has no persisted entity to link from", async () => Assert.True((await button.IsDisabledAsync())));

        await SelectCategoryInLookupAsync(page, category.Name);
        await TestAssert.WithContextAsync("a preselected category must not enable the action before the security is saved", async () => Assert.True((await button.IsDisabledAsync())));

        var security = await CreateSecurityAsync(page, null);
        await page.GotoAsync($"/card/securities/{security.Id}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await TestAssert.WithContextAsync("the security has no category assigned", async () => Assert.True((await page.Locator("#Category").IsDisabledAsync())));
    }

    private static async Task SelectCategoryInLookupAsync(IPage page, string categoryName)
    {
        var categoryInput = page.Locator("table.fm-table tbody tr")
            .Filter(new() { Has = page.Locator("th").Filter(new() { HasTextRegex = new Regex("Kategorie|Category") }) })
            .Locator("input.card-input");
        await categoryInput.FillAsync(categoryName);
        var lookupItem = page.Locator(".lookup-item").Filter(new() { HasText = categoryName }).First;
        await lookupItem.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await lookupItem.ClickAsync();
    }

    private static async Task<SecurityCategoryDto> CreateCategoryAsync(IPage page, string name)
        => await BrowserApiHelper.PostJsonAsync<SecurityCategoryRequest, SecurityCategoryDto>(
            page,
            "/api/security-categories",
            new SecurityCategoryRequest { Name = name });

    private static async Task<SecurityDto> CreateSecurityAsync(IPage page, Guid? categoryId)
        => await BrowserApiHelper.PostJsonAsync<SecurityRequest, SecurityDto>(
            page,
            "/api/securities",
            new SecurityRequest
            {
                Name = $"Security {Guid.NewGuid():N}",
                Identifier = $"SEC-{Guid.NewGuid():N}",
                CurrencyCode = "EUR",
                CategoryId = categoryId
            });

    private async Task LoginNewUserAsync(IPage page, string prefix)
    {
        var username = $"{prefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        await seeder.EnsureUserAsync(username, password, timeZoneId: "UTC");
        await auth.LoginAsync(username, password);
    }
}
