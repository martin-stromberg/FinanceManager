using System.Globalization;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end coverage for the localized "Status" column of a statement draft's entries table (Issue #641):
/// verifies that both desktop render paths - the normal list view (<c>GenericListPage</c>) and the quick-edit
/// grid (<c>QuickEditTable</c>) - show the localized status text from the real <c>Pages.de.resx</c>/
/// <c>Pages.en.resx</c> resources for every <see cref="StatementDraftEntryStatus"/> value, in both German and
/// English, including the muted row styling kept for <see cref="StatementDraftEntryStatus.AlreadyBooked"/>.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class StatementDraftEntriesStatusColumnE2ETests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatementDraftEntriesStatusColumnE2ETests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public StatementDraftEntriesStatusColumnE2ETests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Expected localized status texts per UI culture, keyed by <see cref="StatementDraftEntryStatus"/>.</summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<StatementDraftEntryStatus, string>> ExpectedTextsByCulture =
        new Dictionary<string, IReadOnlyDictionary<StatementDraftEntryStatus, string>>
        {
            ["de-DE"] = new Dictionary<StatementDraftEntryStatus, string>
            {
                [StatementDraftEntryStatus.Open] = "Offen",
                [StatementDraftEntryStatus.Announced] = "Angekündigt",
                [StatementDraftEntryStatus.Accounted] = "Kontiert",
                [StatementDraftEntryStatus.AlreadyBooked] = "Bereits gebucht"
            },
            ["en-US"] = new Dictionary<StatementDraftEntryStatus, string>
            {
                [StatementDraftEntryStatus.Open] = "Open",
                [StatementDraftEntryStatus.Announced] = "Announced",
                [StatementDraftEntryStatus.Accounted] = "Accounted",
                [StatementDraftEntryStatus.AlreadyBooked] = "Already booked"
            }
        };

    /// <summary>
    /// Verifies that the desktop entries table's "Status" column shows the localized status text - not the
    /// raw enum name - for every <see cref="StatementDraftEntryStatus"/> value, under German and English, and
    /// that the "Bereits gebucht"/"Already booked" row keeps its muted styling while the other rows stay plain.
    /// </summary>
    /// <param name="culture">The browser UI culture to render the table under.</param>
    [Theory]
    [InlineData("de-DE")]
    [InlineData("en-US")]
    public async Task EntriesTable_StatusColumn_ShowsLocalizedStatusTexts(string culture)
    {
        await using var session = await _fixture.CreateSessionAsync(new() { Locale = culture });
        var page = session.Page;
        var seeded = await CreateDraftWithAllStatusesAsync(page, $"status-desktop-{culture}");
        var expected = ExpectedTextsByCulture[culture];

        await page.GotoAsync($"{_fixture.BaseUrl}/card/statement-drafts/{seeded.DraftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Assertions.Expect(page.Locator(".card-embedded-list table.fm-table tbody tr")).ToHaveCountAsync(4, new() { Timeout = 15000 });

        var headerCell = page.Locator(".card-embedded-list table.fm-table thead tr th").Last;
        Assert.Equal("Status", (await headerCell.InnerTextAsync()).Trim());

        var actualTexts = new List<string>();
        foreach (var (status, entry) in seeded.Entries)
        {
            var text = (await DesktopStatusCell(page, entry.Recipient).InnerTextAsync()).Trim();
            Assert.Equal(expected[status], text);
            actualTexts.Add(text);
        }

        Assert.DoesNotContain("AlreadyBooked", actualTexts);
        if (culture == "de-DE")
        {
            Assert.DoesNotContain("Open", actualTexts);
            Assert.DoesNotContain("Announced", actualTexts);
            Assert.DoesNotContain("Accounted", actualTexts);
        }

        foreach (var (status, entry) in seeded.Entries)
        {
            var rowClass = await DesktopRow(page, entry.Recipient).GetAttributeAsync("class");
            if (status == StatementDraftEntryStatus.AlreadyBooked)
            {
                Assert.Contains("muted-row", (rowClass ?? string.Empty), StringComparison.Ordinal);
            }
            else
            {
                Assert.DoesNotContain("muted-row", (rowClass ?? string.Empty), StringComparison.Ordinal);
            }
        }
    }

    /// <summary>
    /// Verifies that the quick-edit grid's "Status" column shows the same localized status text as the
    /// normal list view for every <see cref="StatementDraftEntryStatus"/> value, under German and English,
    /// and that the already-booked row keeps its muted styling.
    /// </summary>
    /// <param name="culture">The browser UI culture to render the grid under.</param>
    [Theory]
    [InlineData("de-DE")]
    [InlineData("en-US")]
    public async Task QuickEdit_StatusColumn_ShowsLocalizedStatusTexts(string culture)
    {
        await using var session = await _fixture.CreateSessionAsync(new() { Locale = culture });
        var page = session.Page;
        var seeded = await CreateDraftWithAllStatusesAsync(page, $"status-quickedit-{culture}");
        var expected = ExpectedTextsByCulture[culture];

        await page.GotoAsync($"{_fixture.BaseUrl}/card/statement-drafts/{seeded.DraftId}?quickEdit=true");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        foreach (var entry in seeded.Entries.Values)
        {
            await page.Locator($"#qe_row_{entry.EntryId}").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        }

        foreach (var (status, entry) in seeded.Entries)
        {
            var text = (await QuickEditStatusCell(page, entry.EntryId).InnerTextAsync()).Trim();
            Assert.Equal(expected[status], text);
            if (!string.Equals(expected[status], status.ToString(), StringComparison.Ordinal))
            {
                Assert.NotEqual(status.ToString(), text);
            }
        }

        var alreadyBookedRowClass = await page.Locator($"#qe_row_{seeded.Entries[StatementDraftEntryStatus.AlreadyBooked].EntryId}").GetAttributeAsync("class");
        Assert.Contains("muted-row", (alreadyBookedRowClass ?? string.Empty), StringComparison.Ordinal);
    }

    private sealed record SeededStatusEntry(Guid EntryId, string Recipient);

    private sealed record SeededStatusDraft(Guid DraftId, IReadOnlyDictionary<StatementDraftEntryStatus, SeededStatusEntry> Entries);

    /// <summary>Seeds a statement draft whose four entries cover every <see cref="StatementDraftEntryStatus"/> value, by running the named steps in order and assembling the result.</summary>
    /// <param name="page">The Playwright page driving the seeding requests.</param>
    /// <param name="scenario">A scenario label used to keep usernames, accounts and the uploaded file unique per test run.</param>
    /// <returns>The seeded draft's id together with the entry id and recipient per status.</returns>
    private async Task<SeededStatusDraft> CreateDraftWithAllStatusesAsync(IPage page, string scenario)
    {
        await LoginWithNewUserAsync(page, scenario);

        var iban = CreateUniqueIban();
        await new AccountsApiSeedHelper(page).CreateAccountAsync($"E2E {scenario}", iban);

        var unique = Guid.NewGuid().ToString("N");
        var openRecipient = $"Open Recipient {unique}";
        var accountedRecipient = $"Accounted Recipient {unique}";
        var alreadyBookedRecipient = $"AlreadyBooked Recipient {unique}";
        var announcedRecipient = $"Announced Recipient {unique}";

        var rows = new[]
        {
            (openRecipient, $"Open Subject {unique}", DateTime.Today.AddDays(-10), -10.00m),
            (accountedRecipient, $"Accounted Subject {unique}", DateTime.Today.AddDays(-9), -20.00m),
            (alreadyBookedRecipient, $"AlreadyBooked Subject {unique}", DateTime.Today.AddDays(-8), -30.00m),
            (announcedRecipient, $"Announced Subject {unique}", DateTime.Today.AddDays(10), -40.00m)
        };

        var (draftId, detail) = await UploadDraftAsync(page, iban, scenario, rows);
        var openEntry = detail.Entries!.Single(e => e.RecipientName == openRecipient);
        var accountedEntry = detail.Entries!.Single(e => e.RecipientName == accountedRecipient);
        var alreadyBookedEntry = detail.Entries!.Single(e => e.RecipientName == alreadyBookedRecipient);
        var announcedEntry = detail.Entries!.Single(e => e.RecipientName == announcedRecipient);

        await MarkEntryAccountedAsync(page, draftId, accountedEntry.Id, $"E2E Contact {unique}");
        await MarkEntryAlreadyBookedAsync(page, draftId, alreadyBookedEntry.Id);

        await AssertSeedingPreconditionsAsync(page, draftId, new Dictionary<StatementDraftEntryStatus, string>
        {
            [StatementDraftEntryStatus.Open] = openRecipient,
            [StatementDraftEntryStatus.Announced] = announcedRecipient,
            [StatementDraftEntryStatus.Accounted] = accountedRecipient,
            [StatementDraftEntryStatus.AlreadyBooked] = alreadyBookedRecipient
        });

        return new SeededStatusDraft(draftId, new Dictionary<StatementDraftEntryStatus, SeededStatusEntry>
        {
            [StatementDraftEntryStatus.Open] = new(openEntry.Id, openRecipient),
            [StatementDraftEntryStatus.Announced] = new(announcedEntry.Id, announcedRecipient),
            [StatementDraftEntryStatus.Accounted] = new(accountedEntry.Id, accountedRecipient),
            [StatementDraftEntryStatus.AlreadyBooked] = new(alreadyBookedEntry.Id, alreadyBookedRecipient)
        });
    }

    /// <summary>Creates a new user, logs the page in as that user, and gives the user a self contact.</summary>
    /// <param name="page">The Playwright page to log in.</param>
    /// <param name="scenario">A scenario label used to build a unique username.</param>
    /// <returns>A task that completes once login and self-contact creation have finished.</returns>
    private async Task LoginWithNewUserAsync(IPage page, string scenario)
    {
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"{scenario}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await seeder.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);
        await seeder.EnsureSelfContactAsync(user.Id, $"Self {username}");
    }

    /// <summary>Builds the ING CSV for <paramref name="rows"/>, uploads it as a statement draft, and loads the resulting draft detail.</summary>
    /// <param name="page">The Playwright page used to call the upload and detail APIs.</param>
    /// <param name="iban">The IBAN the CSV header and the seeded account share.</param>
    /// <param name="scenario">A scenario label used as the uploaded file's base name.</param>
    /// <param name="rows">The booking rows to render into the CSV.</param>
    /// <returns>The id of the newly created draft and its detail, including all seeded entries.</returns>
    private static async Task<(Guid DraftId, StatementDraftDetailDto Detail)> UploadDraftAsync(
        IPage page,
        string iban,
        string scenario,
        IReadOnlyList<(string Recipient, string Subject, DateTime BookingDate, decimal Amount)> rows)
    {
        var csv = BuildIngCsv(iban, rows);

        var uploaded = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(
            page, "/api/statement-drafts/upload", $"{scenario}.csv", "text/csv", Encoding.UTF8.GetBytes(csv));
        var draftId = uploaded.FirstDraft!.DraftId;

        var detail = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{draftId}?headerOnly=false");
        return (draftId, detail);
    }

    /// <summary>Creates a new contact and assigns it to the given entry, moving it to status <see cref="StatementDraftEntryStatus.Accounted"/>.</summary>
    /// <param name="page">The Playwright page used to call the contact and assignment APIs.</param>
    /// <param name="draftId">The id of the draft that owns the entry.</param>
    /// <param name="entryId">The id of the entry to assign the new contact to.</param>
    /// <param name="contactName">The name to give the newly created contact.</param>
    /// <returns>A task that completes once the contact has been created and assigned.</returns>
    private static async Task MarkEntryAccountedAsync(IPage page, Guid draftId, Guid entryId, string contactName)
    {
        var contact = await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            page, "/api/contacts", new ContactCreateRequest(contactName, ContactType.Organization, null, null, false));
        await BrowserApiHelper.PostJsonAsync(page, $"/api/statement-drafts/{draftId}/entries/{entryId}/contact", new StatementDraftSetContactRequest(contact.Id));
    }

    /// <summary>Batch-updates the given entry to status <see cref="StatementDraftEntryStatus.AlreadyBooked"/>.</summary>
    /// <param name="page">The Playwright page used to call the batch-update API.</param>
    /// <param name="draftId">The id of the draft that owns the entry.</param>
    /// <param name="entryId">The id of the entry to mark as already booked.</param>
    /// <returns>A task that completes once the batch update has finished.</returns>
    private static async Task MarkEntryAlreadyBookedAsync(IPage page, Guid draftId, Guid entryId)
    {
        await BrowserApiHelper.PostJsonAsync(page, $"/api/statement-drafts/{draftId}/entries/batch-update", new
        {
            updates = new[]
            {
                new
                {
                    entryId,
                    fields = new Dictionary<string, object?> { ["Status"] = "AlreadyBooked" }
                }
            },
            creates = Array.Empty<object>(),
            deletes = Array.Empty<Guid>()
        });
    }

    /// <summary>Reloads the draft and asserts that every recipient's entry has the expected status before the scenario runs.</summary>
    /// <param name="page">The Playwright page used to reload the draft detail.</param>
    /// <param name="draftId">The id of the draft to reload.</param>
    /// <param name="recipientsByStatus">The recipient expected for each status.</param>
    /// <returns>A task that completes once every precondition has been checked.</returns>
    private static async Task AssertSeedingPreconditionsAsync(IPage page, Guid draftId, IReadOnlyDictionary<StatementDraftEntryStatus, string> recipientsByStatus)
    {
        var detail = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{draftId}?headerOnly=false");
        foreach (var (status, recipient) in recipientsByStatus)
        {
            AssertPreconditionStatus(detail, recipient, status);
        }
    }

    private static void AssertPreconditionStatus(StatementDraftDetailDto detail, string recipient, StatementDraftEntryStatus expectedStatus)
    {
        var entry = detail.Entries!.SingleOrDefault(e => e.RecipientName == recipient);
        if (entry == null)
        {
            throw new InvalidOperationException($"Seeding precondition failed: no entry found for recipient '{recipient}'.");
        }

        if (entry.Status != expectedStatus)
        {
            throw new InvalidOperationException($"Seeding precondition failed: entry for recipient '{recipient}' has status '{entry.Status}', expected '{expectedStatus}'.");
        }
    }

    private static string BuildIngCsv(string iban, IReadOnlyList<(string Recipient, string Subject, DateTime BookingDate, decimal Amount)> entries)
    {
        var sb = new StringBuilder();
        sb.Append("Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n");
        sb.Append("\r\n");
        sb.Append($"IBAN;{iban}\r\n");
        sb.Append("Kontoname;Girokonto\r\n");
        sb.Append("Bank;ING\r\n");
        sb.Append("Kunde;Admin\r\n");
        sb.Append("Zeitraum;01.01.2026 - 31.12.2026\r\n");
        sb.Append("Saldo;0,00;EUR\r\n");
        sb.Append("\r\n");
        sb.Append("Sortierung;Datum absteigend\r\n");
        sb.Append("\r\n");
        sb.Append("\r\n");
        sb.Append("Buchung;Valuta;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n");
        foreach (var entry in entries)
        {
            var bookingDate = entry.BookingDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            var amount = entry.Amount.ToString("0.00", CultureInfo.InvariantCulture).Replace(".", ",");
            sb.Append($"{bookingDate};{bookingDate};{entry.Recipient};Überweisung;{entry.Subject};0,00;EUR;{amount};EUR\r\n");
        }

        return sb.ToString();
    }

    private static string CreateUniqueIban()
    {
        var value = unchecked((uint)Guid.NewGuid().GetHashCode()) % 100000000;
        return string.Create(CultureInfo.InvariantCulture, $"DE507005000000{value:00000000}");
    }

    private static ILocator DesktopRow(IPage page, string recipient)
        => page.Locator(".card-embedded-list table.fm-table tbody tr").Filter(new() { HasText = recipient });

    private static ILocator DesktopStatusCell(IPage page, string recipient)
        => DesktopRow(page, recipient).Locator("td").Last;

    private static ILocator QuickEditStatusCell(IPage page, Guid entryId)
        => page.Locator($"#qe_row_{entryId} td.qe-status");
}
