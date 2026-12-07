namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for collection accounts: creating a collection account through the account
/// creation form, and adding or removing linked IBANs through the account detail page's
/// LinkedIbansPanel.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class CollectionAccountPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="CollectionAccountPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public CollectionAccountPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Verifies that a new collection account can be created through the UI form:
    /// fills name and IBAN, enables the collection-account toggle, saves and asserts
    /// that the browser navigates to the new account's detail page.
    /// </summary>
    [Fact]
    public async Task CreateCollectionAccount_ViaUi_ShouldNavigateToDetailPage()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"coll-create-ui-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seeder.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        // Pre-create a bank contact via API so the lookup field can be filled
        var bankContact = await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            page,
            "/api/contacts",
            new ContactCreateRequest("UI Spar Bank", ContactType.Bank, null, null, false));

        // Navigate to the "new account" card form
        await page.GotoAsync("/card/accounts/new");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var accountName = $"UI Sammelkonto {Guid.NewGuid():N}";

        // Fill the Name field (label "Name" in the card cell)
        await page.Locator("td.card-row-cell")
            .Filter(new() { Has = page.Locator(".card-cell-label").Filter(new() { HasText = "Name" }) })
            .Locator("input.card-input")
            .FillAsync(accountName);

        // Fill the IBAN field
        await page.Locator("td.card-row-cell")
            .Filter(new() { Has = page.Locator(".card-cell-label").Filter(new() { HasText = "IBAN" }) })
            .Locator("input.card-input")
            .FillAsync("DE50700500000007882999");

        // Select the bank contact via the lookup field on the fixed account-card cell order
        // (row 3 — the balance field was removed from the master-data panel, Issue #620).
        var contactInput = page.Locator("td.card-row-cell").Nth(3).Locator("input.card-input");
        await contactInput.FillAsync("UI Spar Bank");
        var lookupItem = page.Locator(".lookup-item").Filter(new() { HasText = "UI Spar Bank" }).First;
        await lookupItem.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await lookupItem.ClickAsync();

        // Enable the "Collection account" checkbox (row 5, right cell — after the balance-field
        // removal the two boolean fields sit in cells 5 and 6, Issue #620).
        await page.Locator("td.card-row-cell").Nth(6).Locator("input.card-input-checkbox").CheckAsync();

        // Click the Save ribbon button
        await page.Locator("button#Save").ClickAsync();

        // After a successful save the page must leave the create route and land on the detail page.
        await page.WaitForURLAsync(url => url.Contains("/card/accounts/") && !url.Contains("/new"), new() { Timeout = 15_000 });
        Assert.Contains("/card/accounts/", page.Url, StringComparison.Ordinal);
        Assert.DoesNotContain("/new", page.Url, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that typing a new IBAN into the LinkedIbansPanel and clicking "Add"
    /// makes the IBAN appear in the panel's list.
    /// </summary>
    [Fact]
    public async Task AddLinkedIban_ViaUi_ShouldAppearInPanel()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"coll-add-iban-ui-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seeder.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        // Seed a collection account via API
        var account = await BrowserApiHelper.PostJsonAsync<AccountCreateRequest, AccountDto>(
            page,
            "/api/accounts",
            new AccountCreateRequest(
                Name: $"Sammelkonto AddIban {Guid.NewGuid():N}",
                Type: AccountType.Giro,
                Iban: "DE50700500000007882980",
                BankContactId: null,
                NewBankContactName: "Spar Bank",
                SymbolAttachmentId: null,
                SavingsPlanExpectation: SavingsPlanExpectation.Optional,
                SecurityProcessingEnabled: false,
                IsCollectionAccount: true));

        const string linkedIban = "DE12500105170648489870";

        // Navigate to the account detail page
        await page.GotoAsync($"/card/accounts/{account.Id}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Wait for the LinkedIbansPanel to render
        var panel = page.Locator(".linked-ibans-panel");
        await panel.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        // Type the IBAN into the input field and click "Add"
        await panel.Locator("input.card-input").FillAsync(linkedIban);
        await panel.Locator("button.btn-primary").ClickAsync();

        // The IBAN should now be visible as a row in the panel
        await panel.GetByText(linkedIban)
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        Assert.Contains(linkedIban, (await panel.InnerTextAsync()), StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that clicking the "Remove" button next to a linked IBAN
    /// causes it to disappear from the LinkedIbansPanel.
    /// </summary>
    [Fact]
    public async Task RemoveLinkedIban_ViaUi_ShouldDisappearFromPanel()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"coll-rem-iban-ui-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seeder.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        // Seed: collection account + a pre-linked IBAN
        var account = await BrowserApiHelper.PostJsonAsync<AccountCreateRequest, AccountDto>(
            page,
            "/api/accounts",
            new AccountCreateRequest(
                Name: $"Sammelkonto RemIban {Guid.NewGuid():N}",
                Type: AccountType.Giro,
                Iban: "DE50700500000007882981",
                BankContactId: null,
                NewBankContactName: "Spar Bank",
                SymbolAttachmentId: null,
                SavingsPlanExpectation: SavingsPlanExpectation.Optional,
                SecurityProcessingEnabled: false,
                IsCollectionAccount: true));

        const string linkedIban = "DE12500105170648489871";
        await BrowserApiHelper.PostJsonAsync(
            page,
            $"/api/accounts/{account.Id}/linked-ibans",
            new AccountLinkedIbanUpsertRequest(linkedIban));

        // Navigate to the account detail page
        await page.GotoAsync($"/card/accounts/{account.Id}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Wait for the IBAN to appear in the panel
        var panel = page.Locator(".linked-ibans-panel");
        await panel.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await panel.GetByText(linkedIban)
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });

        // Click the "Remove" button in the row that shows this IBAN
        await panel.Locator("tr")
            .Filter(new() { HasText = linkedIban })
            .Locator("button.btn-danger")
            .ClickAsync();

        // The IBAN row should disappear from the panel
        await panel.GetByText(linkedIban)
            .WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 10_000 });
        Assert.DoesNotContain(linkedIban, (await panel.InnerTextAsync()), StringComparison.Ordinal);
    }
}
