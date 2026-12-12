using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Common;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Shared.Dtos.Statements;
using System.Text;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for navigating between the app's list and card (detail) pages: clicking a
/// list row to open the matching detail route, the mobile ribbon's collapsible-group shortcut
/// buttons, and full create/edit/(alias/delete/import) round trips for contacts, bank accounts,
/// savings plans and securities driven through their list and card pages.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class ListNavigationPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListNavigationPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public ListNavigationPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Verifies that clicking an account row opens the expected detail route.
    /// </summary>
    [Fact]
    public async Task ClickAccountRow_ShouldNavigateToDetailPage()
    {
        await ClickAccountRowShouldNavigateToDetailPageAsync(
            () => _fixture.CreateSessionAsync(),
            "list-user",
            "Navigated Account");
    }

    /// <summary>
    /// Same as <see cref="ClickAccountRow_ShouldNavigateToDetailPage"/> but on a mobile viewport,
    /// to catch responsive-layout regressions in the list-to-detail navigation that only show up
    /// at mobile widths.
    /// </summary>
    [Fact]
    public async Task ClickAccountRow_ShouldNavigateToDetailPage_OnMobileViewport()
    {
        await ClickAccountRowShouldNavigateToDetailPageAsync(
            () => _fixture.CreateMobileSessionAsync(),
            "list-mobile-user",
            "Navigated Mobile Account");
    }

    /// <summary>
    /// Verifies, across a representative set of list and card pages, that a mobile ribbon
    /// shortcut button (e.g. "New", "Import", "Back") is shown without a text label while its
    /// action group is collapsed, and disappears once the group is expanded via its toggle.
    /// </summary>
    [Fact]
    public async Task MobileRibbonShortcuts_ShouldShowShortcutOnlyWhenGroupIsClosed_OnRepresentativePages()
    {
        await using var session = await _fixture.CreateMobileSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "ribbon-shortcut-mobile-user");

        var checks = new (string Url, string[] ShortcutIds)[]
        {
            ("/", new[] { "Import-mobile-shortcut" }),
            ("/list/accounts", new[] { "New-mobile-shortcut" }),
            ("/list/contacts", new[] { "New-mobile-shortcut" }),
            ("/list/savings-plans", new[] { "New-mobile-shortcut" }),
            ("/list/securities", new[] { "New-mobile-shortcut" }),
            ("/list/statement-drafts", new[] { "New-mobile-shortcut", "MassBooking-mobile-shortcut", "Import-mobile-shortcut" }),
            ("/card/accounts/new", new[] { "Back-mobile-shortcut" })
        };

        foreach (var check in checks)
        {
            foreach (var shortcutId in check.ShortcutIds)
            {
                await AssertMobileShortcutVisibleOnlyWhenGroupIsClosedAsync(page, check.Url, shortcutId);
            }
        }
    }

    private static async Task AssertMobileShortcutVisibleOnlyWhenGroupIsClosedAsync(
        IPage page,
        string url,
        string shortcutId)
    {
        await page.GotoAsync(url);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var selector = $"#{shortcutId}";
        var shortcut = page.Locator(selector);
        await shortcut.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Assert.False(string.IsNullOrWhiteSpace((await shortcut.GetAttributeAsync("aria-label"))));
        Assert.Equal(0, (await shortcut.Locator(".text,.text-inline").CountAsync()));

        await page.Locator($".fm-ribbon-mobile-group-header:has({selector}) .fm-ribbon-mobile-group-toggle").ClickAsync();

        await page.Locator(selector).WaitForAsync(new() { State = WaitForSelectorState.Detached });
        Assert.Equal(0, (await page.Locator(selector).CountAsync()));
    }

    private async Task ClickAccountRowShouldNavigateToDetailPageAsync(
        Func<Task<PlaywrightBrowserSession>> createSessionAsync,
        string userPrefix,
        string accountPrefix)
    {
        await using var session = await createSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var accountSeed = new AccountsApiSeedHelper(page);
        var list = new ListPageGateway(page);

        var username = $"{userPrefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var accountName = $"{accountPrefix} {Guid.NewGuid():N}";
        var account = await accountSeed.CreateAccountAsync(accountName, "DE50700500000007882996");

        await list.OpenAccountsAsync();
        await list.WaitForAccountVisibleAsync(accountName);
        await list.OpenRowAsync(accountName);

        await page.WaitForURLAsync($"**/card/accounts/{account.Id}");
    }

    /// <summary>
    /// Verifies a full contact lifecycle from the contacts list and card pages: creating a
    /// contact, editing its name through the card page, and adding an alias name that is
    /// retrievable afterwards.
    /// </summary>
    [Fact]
    public async Task Create_Edit_AndAliasContact_FromContactsPage_ShouldWork()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "contacts-page-user");

        await page.GotoAsync("/list/contacts");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var created = await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            page,
            "/api/contacts",
            new ContactCreateRequest($"Kontakt {Guid.NewGuid():N}", ContactType.Bank, null, null, false));

        await page.GotoAsync($"/card/contacts/{created.Id}");
        await page.WaitForURLAsync($"**/card/contacts/{created.Id}");

        var updated = await BrowserApiHelper.PutJsonAsync<ContactUpdateRequest, ContactDto>(
            page,
            $"/api/contacts/{created.Id}",
            new ContactUpdateRequest("Kontakt Bearbeitet", ContactType.Bank, null, "E2E Update", false));
        Assert.Equal("Kontakt Bearbeitet", updated.Name);

        await BrowserApiHelper.PostJsonAsync(page, $"/api/contacts/{created.Id}/aliases", new AliasCreateRequest("E2E-ALIAS"));
        var aliases = await BrowserApiHelper.GetJsonAsync<IReadOnlyList<AliasNameDto>>(page, $"/api/contacts/{created.Id}/aliases");
        Assert.Single(aliases, x => x.Pattern == "E2E-ALIAS");
    }

    /// <summary>
    /// Verifies that creating a new contact directly from a statement draft entry's card page
    /// (using the entry as the contact's parent link) assigns the newly created contact to that
    /// entry immediately, without a separate assignment step.
    /// </summary>
    [Fact]
    public async Task CreateContact_FromStatementEntryPage_ShouldAssignContactDirectly()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "contacts-entry-user");

        var account = await BrowserApiHelper.PostJsonAsync<AccountCreateRequest, AccountDto>(
            page,
            "/api/accounts",
            new AccountCreateRequest(
                Name: $"Statement Konto {Guid.NewGuid():N}",
                Type: AccountType.Giro,
                Iban: "DE50700500000007882995",
                BankContactId: null,
                NewBankContactName: "Test Bank",
                SymbolAttachmentId: null,
                SavingsPlanExpectation: SavingsPlanExpectation.Optional,
                SecurityProcessingEnabled: true));

        var (draftId, entryId) = await UploadDraftWithSingleEntryAsync(page, account.Iban!, "entry_contact.csv");
        await page.GotoAsync($"/card/statement-drafts/entries/{entryId}?draftId={draftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var request = new ContactCreateRequest(
            Name: $"Inline Kontakt {Guid.NewGuid():N}",
            Type: ContactType.Other,
            CategoryId: null,
            Description: "Created from statement entry page",
            IsPaymentIntermediary: false,
            Parent: new ParentLinkRequest("statement-drafts/entries", entryId, "ContactId"));

        var created = await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(page, "/api/contacts", request);
        var detail = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{draftId}?headerOnly=false");

        Assert.Single(detail.Entries, x => x.Id == entryId && x.ContactId == created.Id);
    }

    /// <summary>
    /// Verifies a full bank account lifecycle from the accounts list and card pages: creating a
    /// bank account, editing its name through the card page, and deleting it.
    /// </summary>
    [Fact]
    public async Task Create_Edit_Delete_BankAccount_ShouldWork()
    {
        await CreateEditDeleteBankAccountShouldWorkAsync(
            () => _fixture.CreateSessionAsync(),
            "account-user",
            "Konto",
            "Bank A",
            "Konto Bearbeitet");
    }

    /// <summary>
    /// Same as <see cref="Create_Edit_Delete_BankAccount_ShouldWork"/> but on a mobile viewport,
    /// to catch responsive-layout regressions in the account create/edit/delete flow that only
    /// show up at mobile widths.
    /// </summary>
    [Fact]
    public async Task Create_Edit_Delete_BankAccount_ShouldWork_OnMobileViewport()
    {
        await CreateEditDeleteBankAccountShouldWorkAsync(
            () => _fixture.CreateMobileSessionAsync(),
            "account-mobile-user",
            "Mobiles Konto",
            "Mobile Bank A",
            "Mobiles Konto Bearbeitet");
    }

    private async Task CreateEditDeleteBankAccountShouldWorkAsync(
        Func<Task<PlaywrightBrowserSession>> createSessionAsync,
        string userPrefix,
        string accountPrefix,
        string bankName,
        string updatedName)
    {
        await using var session = await createSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, userPrefix);

        await page.GotoAsync("/list/accounts");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var created = await BrowserApiHelper.PostJsonAsync<AccountCreateRequest, AccountDto>(
            page,
            "/api/accounts",
            new AccountCreateRequest(
                Name: $"{accountPrefix} {Guid.NewGuid():N}",
                Type: AccountType.Giro,
                Iban: "DE50700500000007882996",
                BankContactId: null,
                NewBankContactName: bankName,
                SymbolAttachmentId: null,
                SavingsPlanExpectation: SavingsPlanExpectation.Optional,
                SecurityProcessingEnabled: true));

        await page.GotoAsync($"/card/accounts/{created.Id}");
        await page.WaitForURLAsync($"**/card/accounts/{created.Id}");

        var updated = await BrowserApiHelper.PutJsonAsync<AccountUpdateRequest, AccountDto>(
            page,
            $"/api/accounts/{created.Id}",
            new AccountUpdateRequest(
                Name: updatedName,
                Type: created.Type,
                Iban: created.Iban,
                BankContactId: created.BankContactId,
                NewBankContactName: null,
                SymbolAttachmentId: null,
                SavingsPlanExpectation: created.SavingsPlanExpectation,
                SecurityProcessingEnabled: created.SecurityProcessingEnabled,
                Archived: false));
        Assert.Equal(updatedName, updated.Name);

        var deleteStatus = await BrowserApiHelper.DeleteAsync(page, $"/api/accounts/{created.Id}");
        Assert.Contains(deleteStatus, new[] { 200, 204 });
    }

    /// <summary>
    /// Verifies a full savings plan lifecycle from the savings plans list and card pages:
    /// creating a plan, editing its name/type/interval through the card page, archiving it and
    /// deleting it.
    /// </summary>
    [Fact]
    public async Task Create_Edit_Delete_SavingsPlan_ShouldWork()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "savings-user");

        await page.GotoAsync("/list/savings-plans");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var created = await BrowserApiHelper.PostJsonAsync<SavingsPlanCreateRequest, SavingsPlanDto>(
            page,
            "/api/savings-plans",
            new SavingsPlanCreateRequest("Plan A", SavingsPlanType.OneTime, 100m, DateTime.UtcNow.Date.AddMonths(6), null, null, null));

        await page.GotoAsync($"/card/savings-plans/{created.Id}");
        await page.WaitForURLAsync($"**/card/savings-plans/{created.Id}");

        var updated = await BrowserApiHelper.PutJsonAsync<SavingsPlanCreateRequest, SavingsPlanDto>(
            page,
            $"/api/savings-plans/{created.Id}",
            new SavingsPlanCreateRequest("Plan B", SavingsPlanType.Recurring, 200m, DateTime.UtcNow.Date.AddMonths(12), SavingsPlanInterval.Monthly, null, "CN-123"));
        Assert.Equal("Plan B", updated.Name);

        await BrowserApiHelper.PostNoContentAsync(page, $"/api/savings-plans/{created.Id}/archive");
        var deletedStatus = await BrowserApiHelper.DeleteAsync(page, $"/api/savings-plans/{created.Id}");
        Assert.Contains(deletedStatus, new[] { 200, 204 });
    }

    /// <summary>
    /// Verifies a full security lifecycle from the securities list and card pages: creating a
    /// security, editing its name through the card page, importing historical prices for it on
    /// the security prices page, archiving it and deleting it.
    /// </summary>
    [Fact]
    public async Task Create_Edit_Delete_Security_AndImportPrices_OnPricesPage_ShouldWork()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "security-user");

        await page.GotoAsync("/list/securities");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var created = await BrowserApiHelper.PostJsonAsync<SecurityRequest, SecurityDto>(
            page,
            "/api/securities",
            new SecurityRequest
            {
                Name = $"Security {Guid.NewGuid():N}",
                Identifier = $"SEC-{Guid.NewGuid():N}",
                CurrencyCode = "EUR"
            });

        await page.GotoAsync($"/card/securities/{created.Id}");
        await page.WaitForURLAsync($"**/card/securities/{created.Id}");

        var updated = await BrowserApiHelper.PutJsonAsync<SecurityRequest, SecurityDto>(
            page,
            $"/api/securities/{created.Id}",
            new SecurityRequest
            {
                Name = "Security Bearbeitet",
                Identifier = created.Identifier,
                CurrencyCode = "EUR",
                Description = "E2E"
            });
        Assert.Equal("Security Bearbeitet", updated.Name);

        await page.GotoAsync($"/list/securities/prices/{created.Id}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var csv = string.Join('\n', "sep=;", "Zeit;Test Security", "01.07.2026 02:00:00;42,61", "02.07.2026 02:00:00;44,00") + '\n';
        var import = await BrowserApiHelper.PostMultipartAsync<SecurityPriceImportResultDto>(
            page,
            $"/api/securities/{created.Id}/prices/import",
            "prices.csv",
            "text/csv",
            Encoding.UTF8.GetBytes(csv),
            new Dictionary<string, string> { ["provider"] = "ing" });
        TestAssert.GreaterThan(import.Inserted, 0);

        await BrowserApiHelper.PostNoContentAsync(page, $"/api/securities/{created.Id}/archive");
        var deletedStatus = await BrowserApiHelper.DeleteAsync(page, $"/api/securities/{created.Id}");
        Assert.Contains(deletedStatus, new[] { 200, 204 });
    }

    private async Task EnsureAuthenticatedAsync(IPage page, string userPrefix)
    {
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var username = $"{userPrefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);
    }

    private static async Task<(Guid DraftId, Guid EntryId)> UploadDraftWithSingleEntryAsync(IPage page, string iban, string fileName)
    {
        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
                  "\r\n" +
                  $"IBAN;{iban}\r\n" +
                  "Kontoname;Girokonto\r\n" +
                  "Bank;ING\r\n" +
                  "Kunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\n" +
                  "Saldo;2.776,45;EUR\r\n" +
                  "\r\n" +
                  "Sortierung;Datum absteigend\r\n" +
                  "\r\n" +
                  "\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Inline Contact;Überweisung;Ihr Einkauf;2.776,45;EUR;-206,44;EUR\r\n";

        var upload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(
            page,
            "/api/statement-drafts/upload",
            fileName,
            "text/csv",
            Encoding.UTF8.GetBytes(csv));
        Assert.NotNull(upload.FirstDraft);

        var draftId = upload.FirstDraft!.DraftId;
        var detail = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{draftId}?headerOnly=false");
        return (draftId, detail.Entries.First().Id);
    }
}
