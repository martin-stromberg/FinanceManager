using System.Text.RegularExpressions;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end verification that linked-information ribbon actions honor the effective (including
/// unsaved) field value of their reference field: changing the bank contact on an account card, the
/// assigned account on a statement draft card, or the contact on a statement draft entry card via
/// the lookup field without saving makes the corresponding ribbon action navigate to the newly
/// selected entity.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class LinkedActionsEffectiveValuePlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="LinkedActionsEffectiveValuePlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public LinkedActionsEffectiveValuePlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// On an account card with bank contact A, switching the contact lookup to bank contact B
    /// without saving makes "#OpenBankContact" navigate to <c>/card/contacts/{B}</c> with a
    /// <c>back</c> parameter.
    /// </summary>
    [Fact]
    public async Task BankAccountCard_OpenBankContact_UsesUnsavedContact()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acct-bankcontact");

        var seed = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var account = await seed.CreateAccountWithBalanceAsync(
            $"Konto {Guid.NewGuid():N}",
            "DE50700500000007882994",
            AccountType.Giro,
            100m,
            $"Bank A {Guid.NewGuid():N}");
        var secondContactName = $"Bank B {Guid.NewGuid():N}";
        var secondContactId = await seed.CreateBankContactAsync(secondContactName);

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await SelectInLookupRowAsync(page, new Regex("Bankkontakt|Bank contact"), secondContactName);

        var button = page.Locator("#OpenBankContact");
        await TestAssert.WithContextAsync("an unsaved bank contact selection counts as the effective value", async () => Assert.False((await button.IsDisabledAsync())));
        await button.ClickAsync();

        await page.WaitForURLAsync(url => url.Contains($"/card/contacts/{secondContactId}"));
        Assert.Contains($"/card/contacts/{secondContactId}", page.Url, StringComparison.Ordinal);
        Assert.Contains("back=", page.Url, StringComparison.Ordinal);
        TestAssert.WithContext("the persisted bank contact must not be the navigation target", () => Assert.DoesNotContain(account.BankContactId.ToString(), page.Url, StringComparison.Ordinal));
    }

    /// <summary>
    /// On a statement draft card assigned to account A, switching the assigned-account lookup to
    /// account B without saving makes "#OpenAccountDetails" navigate to <c>/card/accounts/{B}</c>
    /// with a <c>back</c> parameter.
    /// </summary>
    [Fact]
    public async Task StatementDraftCard_OpenAccountDetails_UsesUnsavedAccount()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "draft-openaccount");

        var seed = new AccountsApiSeedHelper(page);
        var accountA = await seed.CreateAccountAsync($"Konto A {Guid.NewGuid():N}", "DE50700500000007882995");
        var accountB = await seed.CreateAccountAsync($"Konto B {Guid.NewGuid():N}", "DE50700500000007882996");

        var draft = await BrowserApiHelper.PostJsonAsync<CreatePreliminaryStatementDraftRequest, StatementDraftDto>(
            page,
            "/api/statement-drafts/preliminary",
            new CreatePreliminaryStatementDraftRequest(accountA.Id));

        await page.GotoAsync($"/card/statement-drafts/{draft.DraftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await SelectInLookupRowAsync(page, new Regex("Bankkonto|Bank account"), accountB.Name);

        var button = page.Locator("#OpenAccountDetails");
        await TestAssert.WithContextAsync("an unsaved account selection counts as the effective value", async () => Assert.False((await button.IsDisabledAsync())));
        await button.ClickAsync();

        await page.WaitForURLAsync(url => url.Contains($"/card/accounts/{accountB.Id}"));
        Assert.Contains($"/card/accounts/{accountB.Id}", page.Url, StringComparison.Ordinal);
        Assert.Contains("back=", page.Url, StringComparison.Ordinal);
        TestAssert.WithContext("the persisted detected account must not be the navigation target", () => Assert.DoesNotContain(accountA.Id.ToString(), page.Url, StringComparison.Ordinal));
    }

    /// <summary>
    /// On a statement draft entry card with contact A, switching the contact lookup to contact B
    /// without saving makes "#OpenContact" navigate to <c>/card/contacts/{B}</c> with a
    /// <c>back</c> parameter.
    /// </summary>
    [Fact]
    public async Task StatementDraftEntryCard_OpenContact_UsesUnsavedContact()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "entry-opencontact");

        var account = await new AccountsApiSeedHelper(page).CreateAccountAsync($"Konto {Guid.NewGuid():N}", "DE50700500000007882997");
        var contactA = await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            page,
            "/api/contacts",
            new ContactCreateRequest($"Entry Kontakt A {Guid.NewGuid():N}", ContactType.Organization, null, null, false));
        var contactB = await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            page,
            "/api/contacts",
            new ContactCreateRequest($"Entry Kontakt B {Guid.NewGuid():N}", ContactType.Organization, null, null, false));

        var draft = await BrowserApiHelper.PostJsonAsync<CreatePreliminaryStatementDraftRequest, StatementDraftDto>(
            page,
            "/api/statement-drafts/preliminary",
            new CreatePreliminaryStatementDraftRequest(account.Id));
        var entryId = draft.Entries!.Single().Id;

        await BrowserApiHelper.PostJsonAsync(
            page,
            $"/api/statement-drafts/{draft.DraftId}/entries/{entryId}/contact",
            new StatementDraftSetContactRequest(contactA.Id));

        await page.GotoAsync($"/card/statement-drafts/entries/{entryId}?draftId={draft.DraftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await SelectInLookupRowAsync(page, new Regex("Kontakt|Contact"), contactB.Name);

        var button = page.Locator("#OpenContact");
        await TestAssert.WithContextAsync("an unsaved contact selection counts as the effective value", async () => Assert.False((await button.IsDisabledAsync())));
        await button.ClickAsync();

        await page.WaitForURLAsync(url => url.Contains($"/card/contacts/{contactB.Id}"));
        Assert.Contains($"/card/contacts/{contactB.Id}", page.Url, StringComparison.Ordinal);
        Assert.Contains("back=", page.Url, StringComparison.Ordinal);
        TestAssert.WithContext("the persisted contact must not be the navigation target", () => Assert.DoesNotContain(contactA.Id.ToString(), page.Url, StringComparison.Ordinal));
    }

    private static async Task SelectInLookupRowAsync(IPage page, Regex labelPattern, string itemName)
    {
        // Wait for the card table to render before probing the layout (it is async-loaded).
        await page.Locator("table.card-table").WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15_000 });
        // Row layout (issue #620): label lives in .card-cell-label inside td.card-row-cell.
        var input = page.Locator("td.card-row-cell")
            .Filter(new() { Has = page.Locator(".card-cell-label").Filter(new() { HasTextRegex = labelPattern }) })
            .Locator("input.card-input");
        if (await input.CountAsync() == 0)
        {
            // Legacy flat layout: label in <th>, input in the sibling <td> of the same row.
            input = page.Locator("table.fm-table tbody tr")
                .Filter(new() { Has = page.Locator("th").Filter(new() { HasTextRegex = labelPattern }) })
                .Locator("input.card-input");
        }
        await input.FillAsync(itemName);
        var lookupItem = page.Locator(".lookup-item").Filter(new() { HasText = itemName }).First;
        await lookupItem.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await lookupItem.ClickAsync();
    }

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
