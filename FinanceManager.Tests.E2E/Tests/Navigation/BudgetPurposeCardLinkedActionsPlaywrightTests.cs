using FinanceManager.Shared.Dtos.Budget;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end regression test for the <c>Category</c> ribbon action on the budget purpose card
/// (<c>/card/budget/purposes/{id}</c>): the action previously raised the wrong UI event
/// (<c>"Back"</c>), which produced the broken route <c>list/budget/card/budget/categories/{id}</c>;
/// it must now navigate to the budget category card via <c>"OpenCategory"</c>.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class BudgetPurposeCardLinkedActionsPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="BudgetPurposeCardLinkedActionsPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public BudgetPurposeCardLinkedActionsPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Clicking "#Category" on a budget purpose with an assigned budget category navigates to
    /// <c>/card/budget/categories/{catId}</c>.
    /// </summary>
    [Fact]
    public async Task BudgetPurposeCard_Category_NavigatesToBudgetCategory()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "bp-cat-nav");

        var contact = await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            page,
            "/api/contacts",
            new ContactCreateRequest($"Budget Source {Guid.NewGuid():N}", ContactType.Organization, null, null, false));

        var category = await BrowserApiHelper.PostJsonAsync<BudgetCategoryCreateRequest, BudgetCategoryDto>(
            page,
            "/api/budget/categories",
            new BudgetCategoryCreateRequest($"Budget Kategorie {Guid.NewGuid():N}"));

        var purpose = await BrowserApiHelper.PostJsonAsync<BudgetPurposeCreateRequest, BudgetPurposeDto>(
            page,
            "/api/budget/purposes",
            new BudgetPurposeCreateRequest($"Budget Zweck {Guid.NewGuid():N}", BudgetSourceType.Contact, contact.Id, null, category.Id));

        await page.GotoAsync($"/card/budget/purposes/{purpose.Id}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var button = page.Locator("#Category");
        await TestAssert.WithContextAsync("the purpose has a budget category assigned", async () => Assert.False((await button.IsDisabledAsync())));
        await button.ClickAsync();

        await page.WaitForURLAsync(url => url.Contains($"/card/budget/categories/{category.Id}"));
        Assert.Contains($"/card/budget/categories/{category.Id}", page.Url, StringComparison.Ordinal);
        TestAssert.WithContext("the pre-fix implementation produced the broken list/budget/card/... route", () => Assert.DoesNotContain("list/budget", page.Url, StringComparison.Ordinal));
    }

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
