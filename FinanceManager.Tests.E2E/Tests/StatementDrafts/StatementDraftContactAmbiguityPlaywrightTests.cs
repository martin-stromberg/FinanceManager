using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using FinanceManager.Shared.Dtos.Statements;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Primary functional proof of the contact-ambiguity feature (issue #682): the candidate-driven
/// contact lookup on the statement-draft entry card — empty focus shows exactly the ambiguous
/// candidates, typed input falls back to the generic search, entries without candidates keep the
/// generic alphabetical list, and a manually chosen contact survives the ribbon-triggered
/// reclassification of the draft.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class StatementDraftContactAmbiguityPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>Initializes a new instance of the test class.</summary>
    /// <param name="fixture">Shared Playwright web app fixture providing browser and test server.</param>
    public StatementDraftContactAmbiguityPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    private const string Iban = "DE90700500000007882010";

    private async Task<IPage> LoginNewUserOnPageAsync(IPage page, string prefix)
    {
        var username = $"{prefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        await seeder.EnsureUserAsync(username, password, timeZoneId: "UTC");
        await auth.LoginAsync(username, password);
        return page;
    }

    private static byte[] BuildIngCsv(string iban, string recipientName, DateTime? bookingDate = null)
    {
        var date = (bookingDate ?? new DateTime(2025, 12, 2)).ToString("dd.MM.yyyy");
        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{iban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  $"{date};{date};{recipientName};Überweisung;Einkauf;2.776,45;EUR;-50,00;EUR\r\n";
        return Encoding.UTF8.GetBytes(csv);
    }

    private static async Task<ContactDto> CreateContactAsync(IPage page, string name, ContactType type = ContactType.Organization, string? description = null)
        => await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            page, "/api/contacts", new ContactCreateRequest(name, type, null, description, false));

    private static async Task<(Guid DraftId, Guid EntryId)> UploadSingleEntryDraftAsync(IPage page, string recipientName, DateTime? bookingDate = null)
    {
        var upload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(
            page, "/api/statement-drafts/upload", "ambiguity.csv", "text/csv", BuildIngCsv(Iban, recipientName, bookingDate));
        Assert.NotNull(upload.FirstDraft);
        var detail = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(
            page, $"/api/statement-drafts/{upload.FirstDraft!.DraftId}?headerOnly=false");
        var entry = Assert.Single(detail.Entries);
        return (upload.FirstDraft.DraftId, entry.Id);
    }

    private static async Task<ILocator> OpenEntryCardAndFocusContactInputAsync(IPage page, Guid draftId, Guid entryId)
    {
        await page.GotoAsync($"/card/statement-drafts/entries/{entryId}?draftId={draftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator("table.card-table").WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15_000 });
        var input = page.Locator("td.card-row-cell")
            .Filter(new() { Has = page.Locator(".card-cell-label").Filter(new() { HasTextRegex = new Regex("Kontakt|Contact") }) })
            .Locator("input.card-input");
        if (await input.CountAsync() == 0)
        {
            input = page.Locator("table.fm-table tbody tr")
                .Filter(new() { Has = page.Locator("th").Filter(new() { HasTextRegex = new Regex("Kontakt|Contact") }) })
                .Locator("input.card-input");
        }
        await input.ClickAsync();
        return input;
    }

    private static async Task<StatementDraftEntryDetailDto> WaitForEntryContactAsync(IPage page, Guid draftId, Guid entryId, Guid expectedContactId)
    {
        // InteractiveServer: the save is a websocket round-trip followed by the server write — poll the
        // API until the assignment is persisted instead of relying on ribbon-button state timing.
        StatementDraftEntryDetailDto? detail = null;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            detail = await BrowserApiHelper.GetJsonAsync<StatementDraftEntryDetailDto>(
                page, $"/api/statement-drafts/{draftId}/entries/{entryId}");
            if (detail.Entry.ContactId == expectedContactId)
            {
                return detail;
            }
            await page.WaitForTimeoutAsync(250);
        }
        return detail!;
    }

    private static async Task<StatementDraftEntryDetailDto> WaitForEntryContactAndStatusAsync(
        IPage page,
        Guid draftId,
        Guid entryId,
        Guid expectedContactId,
        StatementDraftEntryStatus expectedStatus)
    {
        StatementDraftEntryDetailDto? detail = null;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            detail = await BrowserApiHelper.GetJsonAsync<StatementDraftEntryDetailDto>(
                page, $"/api/statement-drafts/{draftId}/entries/{entryId}");
            if (detail.Entry.ContactId == expectedContactId && detail.Entry.Status == expectedStatus)
            {
                return detail;
            }
            await page.WaitForTimeoutAsync(250);
        }
        return detail!;
    }

    /// <summary>
    /// Happy path: the ambiguous entry (both contacts match the recipient) carries no automatic
    /// contact; focusing the empty contact input offers exactly the two candidates (inside the
    /// viewport), selecting one and saving accounts the entry with that contact.
    /// </summary>
    [Fact]
    public async Task AmbiguousEntry_FocusEmptyContactInput_ShowsExactlyCandidates_AndSelectionAccounts()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = await LoginNewUserOnPageAsync(session.Page, "amb-happy");
        await new AccountsApiSeedHelper(page).CreateAccountAsync("Giro Ambiguität", Iban);
        var otto = await CreateContactAsync(page, "Otto", ContactType.Person, "Privatperson Otto");
        var westlotto = await CreateContactAsync(page, "Westlotto");
        await CreateContactAsync(page, "Unbeteiligter Dritter");
        var (draftId, entryId) = await UploadSingleEntryDraftAsync(page, "otto westlotto zahlung");

        var input = await OpenEntryCardAndFocusContactInputAsync(page, draftId, entryId);

        var items = page.Locator(".lookup-item");
        await items.First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        // wait for the full candidate set to render (exactly two, no generic contacts)
        await page.WaitForFunctionAsync(
            "expected => document.querySelectorAll('.lookup-item').length === expected", 2,
            new() { Timeout = 10_000 });
        var names = page.Locator(".lookup-item .lookup-item-name");
        var texts = (await names.AllTextContentsAsync()).Select(t => t.Trim()).ToList();
        TestAssert.WithContext("exactly the two ambiguous candidates are offered",
            () => Assert.Equal(new[] { "Otto", "Westlotto" }, texts.OrderBy(x => x).ToArray()));

        // secondary detail line: the candidates carry distinguishing context below the display name.
        var ottoDetail = page.Locator(".lookup-item")
            .Filter(new() { Has = page.Locator(".lookup-item-name").Filter(new() { HasTextRegex = new Regex("^Otto$") }) })
            .Locator(".lookup-item-detail");
        await ottoDetail.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        var detailText = (await ottoDetail.TextContentAsync())?.Trim() ?? string.Empty;
        TestAssert.WithContext("the detail line contains the contact description",
            () => Assert.Contains("Privatperson Otto", detailText));

        // Geometric assertion: every visible lookup item lies inside the viewport.
        var viewport = page.ViewportSize!;
        foreach (var item in await items.AllAsync())
        {
            var box = await item.BoundingBoxAsync();
            Assert.NotNull(box);
            Assert.True(box!.X >= 0 && box.Y >= 0, "lookup item must not overflow the viewport top/left");
            Assert.True(box.X + box.Width <= viewport.Width, "lookup item must not overflow the viewport width");
            Assert.True(box.Y + box.Height <= viewport.Height, "lookup item must not overflow the viewport height");
        }

        // Geometric assertion against the dropdown and card containers: every visible lookup item lies
        // inside the dropdown (.lookup-overlay) bounds, and the dropdown stays horizontally inside the
        // card table — no clipped or overflowing candidate rendering.
        const float tolerance = 2f;
        var overlay = page.Locator(".lookup-overlay").First;
        var overlayBox = await overlay.BoundingBoxAsync();
        Assert.NotNull(overlayBox);
        var cardTable = page.Locator("table.card-table, table.fm-table").First;
        var cardBox = await cardTable.BoundingBoxAsync();
        Assert.NotNull(cardBox);
        Assert.True(overlayBox!.X >= cardBox!.X - tolerance,
            $"dropdown must not overflow the card left edge (overlay x={overlayBox.X}, card x={cardBox.X})");
        Assert.True(overlayBox.X + overlayBox.Width <= cardBox.X + cardBox.Width + tolerance,
            "dropdown must not overflow the card right edge");
        foreach (var item in await items.AllAsync())
        {
            var box = await item.BoundingBoxAsync();
            Assert.NotNull(box);
            Assert.True(box!.X >= overlayBox.X - tolerance && box.X + box.Width <= overlayBox.X + overlayBox.Width + tolerance,
                "lookup item must lie horizontally within the dropdown bounds");
            Assert.True(box.Y >= overlayBox.Y - tolerance && box.Y + box.Height <= overlayBox.Y + overlayBox.Height + tolerance,
                "lookup item must lie vertically within the dropdown bounds");
        }

        await page.Locator(".lookup-item").Filter(new() { Has = page.Locator(".lookup-item-name").Filter(new() { HasTextRegex = new Regex("^Otto$") }) }).First.ClickAsync();
        // InteractiveServer: the selection is a websocket round-trip — wait until the dirty state
        // actually enables the save button instead of clicking a still-disabled button.
        await Microsoft.Playwright.Assertions.Expect(page.Locator("button#Save")).ToBeEnabledAsync(new() { Timeout = 10_000 });
        await page.Locator("button#Save").ClickAsync();

        var detail = await WaitForEntryContactAsync(page, draftId, entryId, otto.Id);
        Assert.Equal(otto.Id, detail.Entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, detail.Entry.Status);
        Assert.NotEqual(westlotto.Id, detail.Entry.ContactId);
    }

    /// <summary>
    /// Typed input on an entry with candidates delegates to the generic free-text contact search —
    /// a differently named contact becomes findable.
    /// </summary>
    [Fact]
    public async Task AmbiguousEntry_TypedQuery_UsesGenericContactSearch()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = await LoginNewUserOnPageAsync(session.Page, "amb-typed");
        await new AccountsApiSeedHelper(page).CreateAccountAsync("Giro Ambiguität", Iban);
        await CreateContactAsync(page, "Otto");
        await CreateContactAsync(page, "Westlotto");
        var karin = await CreateContactAsync(page, "Karin Sonstige");
        var (draftId, entryId) = await UploadSingleEntryDraftAsync(page, "otto westlotto zahlung");

        var input = await OpenEntryCardAndFocusContactInputAsync(page, draftId, entryId);
        await input.FillAsync("Karin");

        var item = page.Locator(".lookup-item").Filter(new() { HasText = karin.Name }).First;
        await item.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        Assert.True(await item.IsVisibleAsync());
    }

    /// <summary>
    /// Fallback: an entry without ambiguity candidates shows the generic contact list on focus —
    /// the existing lookup behaviour is unchanged for the majority of entries.
    /// </summary>
    [Fact]
    public async Task UnambiguousEntry_FocusEmptyContactInput_ShowsGenericContactList()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = await LoginNewUserOnPageAsync(session.Page, "amb-fallback");
        await new AccountsApiSeedHelper(page).CreateAccountAsync("Giro Normal", Iban);
        var alpha = await CreateContactAsync(page, "Alpha Lieferant");
        await CreateContactAsync(page, "Beta Lieferant");
        // Recipient matches nothing: no contact, but also no candidates.
        var (draftId, entryId) = await UploadSingleEntryDraftAsync(page, "völlig unbekannter zahler");

        var input = await OpenEntryCardAndFocusContactInputAsync(page, draftId, entryId);

        var item = page.Locator(".lookup-item").Filter(new() { HasText = alpha.Name }).First;
        await item.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        var texts = (await page.Locator(".lookup-item").AllTextContentsAsync()).Select(t => t.Trim()).ToList();
        Assert.Contains("Alpha Lieferant", texts);
        Assert.Contains("Beta Lieferant", texts);
    }

    /// <summary>
    /// Materiality of the manual choice: after selecting a candidate and saving, the ribbon-triggered
    /// reclassification of the draft (synchronous request on the draft card page) keeps both the
    /// manually chosen contact and the accounted status.
    /// </summary>
    [Fact]
    public async Task ManualSelection_SurvivesRibbonReclassification()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = await LoginNewUserOnPageAsync(session.Page, "amb-reclassify");
        await new AccountsApiSeedHelper(page).CreateAccountAsync("Giro Reklassifikation", Iban);
        var otto = await CreateContactAsync(page, "Otto");
        await CreateContactAsync(page, "Westlotto");
        var (draftId, entryId) = await UploadSingleEntryDraftAsync(page, "otto westlotto zahlung");

        var input = await OpenEntryCardAndFocusContactInputAsync(page, draftId, entryId);
        var ottoItem = page.Locator(".lookup-item").Filter(new() { Has = page.Locator(".lookup-item-name").Filter(new() { HasTextRegex = new Regex("^Otto$") }) }).First;
        await ottoItem.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await ottoItem.ClickAsync();
        await Microsoft.Playwright.Assertions.Expect(page.Locator("button#Save")).ToBeEnabledAsync(new() { Timeout = 10_000 });
        await page.Locator("button#Save").ClickAsync();
        _ = await WaitForEntryContactAsync(page, draftId, entryId, otto.Id);

        // Ribbon reclassification on the draft card page — synchronous POST, no polling needed.
        await page.GotoAsync($"/card/statement-drafts/{draftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var classify = page.Locator("button#Classify");
        await classify.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await classify.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        // wait for the re-rendered entry list after the synchronous classify response
        await page.Locator("table").First.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15_000 });

        var detail = await BrowserApiHelper.GetJsonAsync<StatementDraftEntryDetailDto>(
            page, $"/api/statement-drafts/{draftId}/entries/{entryId}");
        Assert.Equal(otto.Id, detail.Entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, detail.Entry.Status);

        // Visible end state in the browser: reopening the entry card after the reclassification still
        // shows the manually chosen contact in the contact input — not only the API state.
        var reopenedInput = await OpenEntryCardAndFocusContactInputAsync(page, draftId, entryId);
        await Microsoft.Playwright.Assertions.Expect(reopenedInput).ToHaveValueAsync("Otto", new() { Timeout = 10_000 });
    }

    /// <summary>
    /// Announced entries keep their announced pipeline state: a manually chosen contact survives
    /// ribbon reclassification and the entry returns to/visibly remains <c>Announced</c> instead of
    /// becoming an ordinary accounted entry.
    /// </summary>
    [Fact]
    public async Task AnnouncedEntry_ManualContactAssignment_SurvivesReclassificationAsAnnounced()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = await LoginNewUserOnPageAsync(session.Page, "amb-announced");
        await new AccountsApiSeedHelper(page).CreateAccountAsync("Giro Vorgemerkt", Iban);
        var contact = await CreateContactAsync(page, "Vorgemerkt Kontakt");
        var (draftId, entryId) = await UploadSingleEntryDraftAsync(
            page,
            "unbekannter zukünftiger zahler",
            DateTime.Today.AddDays(5));

        var initial = await BrowserApiHelper.GetJsonAsync<StatementDraftEntryDetailDto>(
            page, $"/api/statement-drafts/{draftId}/entries/{entryId}");
        Assert.Equal(StatementDraftEntryStatus.Announced, initial.Entry.Status);

        // Announced entries are intentionally read-only in the card UI. The explicit contact endpoint
        // is the same manual-assignment write path the UI uses for editable entries; the browser part of
        // this test is the ribbon reclassification and the visible end state.
        await BrowserApiHelper.PostJsonAsync(
            page,
            $"/api/statement-drafts/{draftId}/entries/{entryId}/contact",
            new StatementDraftSetContactRequest(contact.Id));
        _ = await WaitForEntryContactAsync(page, draftId, entryId, contact.Id);

        await page.GotoAsync($"/card/statement-drafts/{draftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var classify = page.Locator("button#Classify");
        await classify.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await classify.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var detail = await WaitForEntryContactAndStatusAsync(
            page, draftId, entryId, contact.Id, StatementDraftEntryStatus.Announced);
        Assert.Equal(contact.Id, detail.Entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Announced, detail.Entry.Status);

        // Visible end state in the browser: reopening the entry card still shows the chosen contact.
        await page.GotoAsync($"/card/statement-drafts/entries/{entryId}?draftId={draftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator($"text={contact.Name}").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
    }

    /// <summary>
    /// Real create-and-assign browser flow: the lookup add button opens the contact create card with
    /// parent context, saving the new contact assigns it immediately, and a later reclassification
    /// keeps both the created contact and the accounted state.
    /// </summary>
    [Fact]
    public async Task CreateAndAssignContact_FromEntryLookup_SurvivesReclassification()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = await LoginNewUserOnPageAsync(session.Page, "amb-create-assign");
        await new AccountsApiSeedHelper(page).CreateAccountAsync("Giro Neu Kontakt", Iban);
        var recipient = $"Neuer Zahlungspartner {Guid.NewGuid():N}";
        var contactName = $"{recipient} Kontakt";
        var (draftId, entryId) = await UploadSingleEntryDraftAsync(page, recipient);

        _ = await OpenEntryCardAndFocusContactInputAsync(page, draftId, entryId);
        var contactRow = page.Locator("table.card-table tr")
            .Filter(new() { Has = page.Locator("th").Filter(new() { HasTextRegex = new Regex("Kontakt|Contact") }) }).First;
        if (await contactRow.CountAsync() == 0)
        {
            contactRow = page.Locator("table.card-table tr")
                .Filter(new() { Has = page.Locator(".card-cell-label").Filter(new() { HasTextRegex = new Regex("Kontakt|Contact") }) }).First;
        }
        var addButton = contactRow.Locator("button.lookup-add-btn");
        await addButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await addButton.ClickAsync();

        await page.WaitForURLAsync(url => url.Contains("/card/contacts/new")
            && url.Contains($"parentId={entryId}")
            && url.Contains("parentField=ContactId"), new() { Timeout = 15_000 });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var nameInput = page.Locator("table.card-table tr:has(th:text-is(\"Name\")) td .card-input").First;
        await nameInput.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await nameInput.FillAsync(contactName);
        await Microsoft.Playwright.Assertions.Expect(page.Locator("button#Save")).ToBeEnabledAsync(new() { Timeout = 10_000 });
        await page.Locator("button#Save").ClickAsync();

        await page.WaitForURLAsync(url => url.Contains($"/card/statement-drafts/entries/{entryId}"), new() { Timeout = 15_000 });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var contacts = await BrowserApiHelper.GetJsonAsync<List<ContactDto>>(page, "/api/contacts");
        var created = Assert.Single(contacts.Where(c => c.Name == contactName));
        var assigned = await WaitForEntryContactAsync(page, draftId, entryId, created.Id);
        Assert.Equal(created.Id, assigned.Entry.ContactId);

        await page.GotoAsync($"/card/statement-drafts/{draftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var classify = page.Locator("button#Classify");
        await classify.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await classify.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var detail = await WaitForEntryContactAndStatusAsync(
            page, draftId, entryId, created.Id, StatementDraftEntryStatus.Accounted);
        Assert.Equal(created.Id, detail.Entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, detail.Entry.Status);
    }

    /// <summary>
    /// Completeness proof for large ambiguities: with more candidates than the generic lookup page
    /// size (ten), the empty focus still offers every single candidate — none is silently cut off —
    /// while the overlay itself stays height-bounded and scrolls instead of growing without limit.
    /// </summary>
    [Fact]
    public async Task AmbiguousEntry_MoreThanTenCandidates_AllOfferedInScrollableOverlay()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = await LoginNewUserOnPageAsync(session.Page, "amb-many");
        await new AccountsApiSeedHelper(page).CreateAccountAsync("Giro Viele", Iban);
        const int candidateCount = 12;
        var tokens = Enumerable.Range(1, candidateCount).Select(i => $"k{i:D2}").ToArray();
        foreach (var token in tokens)
        {
            await CreateContactAsync(page, token.ToUpperInvariant());
        }
        var recipient = string.Join(" ", tokens) + " zahlung";
        var (draftId, entryId) = await UploadSingleEntryDraftAsync(page, recipient);

        _ = await OpenEntryCardAndFocusContactInputAsync(page, draftId, entryId);

        // all twelve candidates are rendered — beyond the former silent ten-item cut.
        await page.WaitForFunctionAsync(
            "expected => document.querySelectorAll('.lookup-item').length === expected", candidateCount,
            new() { Timeout = 10_000 });
        var names = (await page.Locator(".lookup-item .lookup-item-name").AllTextContentsAsync())
            .Select(t => t.Trim().ToLowerInvariant()).ToList();
        foreach (var token in tokens)
        {
            Assert.Contains(token, names);
        }

        // the overlay remains height-bounded and scrollable instead of growing past the viewport.
        var metrics = await page.EvaluateAsync<System.Text.Json.JsonElement>(
            @"() => { const o = document.querySelector('.lookup-overlay'); return { client: o.clientHeight, scroll: o.scrollHeight }; }");
        var clientHeight = metrics.GetProperty("client").GetDouble();
        var scrollHeight = metrics.GetProperty("scroll").GetDouble();
        Assert.True(scrollHeight > clientHeight, "overlay must scroll when all candidates exceed its height");
        Assert.True(clientHeight <= 210, $"overlay must stay height-bounded (clientHeight={clientHeight})");
    }
}
