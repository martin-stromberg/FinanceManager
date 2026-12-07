using FinanceManager.Shared.Dtos.Postings;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for importing Sparkasse transaction CSV exports: uploading a fully quoted
/// semicolon CSV through the home page's real import widget, verification of the created draft, the
/// booking of its entries into postings, duplicate marking on re-import, the review dialog for foreign
/// CSVs that only look similar, and the MT940-as-CSV variant whose purpose column carries the MREF+ token.
/// Reuses the same browser/upload infrastructure as <see cref="HomeMassImportPlaywrightTests"/>.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class SparkasseCsvImportPlaywrightTests
{
    private const string Iban = "DE44500105170648489890";
    private const string Mt940Token = "MREF+E000000000001.01.20200001CRED+DE00ZZZ00000000000";

    private const string Header17 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\";\"Kategorie\"";

    private const string Header11 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer\";\"BLZ\";\"Betrag\";\"Waehrung\";\"Info\"";

    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="SparkasseCsvImportPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public SparkasseCsvImportPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    private static string Row17(string iban = Iban, string bookingDate = "02.11.26")
        => $"\"{iban}\";\"{bookingDate}\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"139,00\";\"EUR\";\"Umsatz gebucht\";\"\"";

    private static string Row11(string iban = Iban, string bookingDate = "02.11.26")
        => $"\"{iban}\";\"{bookingDate}\";\"03.11.26\";\"SONST.GUTSCHRIFT\";\"{Mt940Token}\";\"Musterperson, Max\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"139,00\";\"EUR\";\"Umsatz gebucht\"";

    private static string CreateSparkasseCsv17(string iban = Iban)
        => Header17 + "\r\n"
           + Row17(iban, "02.11.26") + "\r\n"
           + Row17(iban, "01.10.26") + "\r\n"
           + Row17(iban, "01.09.26") + "\r\n";

    private static string CreateSparkasseCsv11(string iban = Iban)
        => Header11 + "\r\n"
           + Row11(iban, "02.11.26") + "\r\n"
           + Row11(iban, "01.10.26") + "\r\n"
           + Row11(iban, "01.09.26") + "\r\n";

    /// <summary>
    /// Uploads a Sparkasse transaction CSV (full export layout) through the home page's import widget and
    /// drives the created draft through booking: direct import without the review dialog, three entries
    /// mapped from the file, automatic account detection via the <c>Auftragskonto</c> IBAN, contact
    /// assignment and a successful booking that produces bank postings on the account.
    /// </summary>
    [Fact]
    public async Task UploadSparkasseCsv_ViaUi_ShouldImportAndBook()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var accountSeed = new AccountsApiSeedHelper(page);

        var username = $"import-sparkasse-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var account = await accountSeed.CreateAccountAsync($"Sparkassen-Konto {Guid.NewGuid():N}", Iban);
        Assert.NotNull(account);
        await userSeed.EnsureSelfContactAsync(user.Id, $"Self {username}");

        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-umsatz-csv.csv");
        await File.WriteAllTextAsync(tempFile, CreateSparkasseCsv17(), TestContext.Current.CancellationToken);
        try
        {
            await page.GotoAsync("/");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("#Import").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await page.Locator("#Import input[type=file]").SetInputFilesAsync(tempFile);

            var success = page.Locator(".import-success");
            await success.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });

            await TestAssert.WithContextAsync("a recognized Sparkasse CSV must import directly without the review dialog", async () =>
            Assert.Equal(0, (await page.Locator(".mass-import-dialog").CountAsync())));
            var detailsLink = success.Locator("a.alert-link");
            var href = await detailsLink.GetAttributeAsync("href");
            Assert.Contains("card/statement-drafts/", href, StringComparison.Ordinal);

            var draftId = Guid.Parse(href!.Split('/').Last().Split('?')[0]);
            var draft = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{draftId}?headerOnly=false");

            TestAssert.WithContext("the Auftragskonto IBAN must auto-detect the seeded account", () =>
            Assert.Equal(account.Id, draft.DetectedAccountId));
            Assert.Equal(3, (draft.Entries).Count());
            Assert.All(draft.Entries, e =>
Assert.True(e.Amount == 139.00m
                && e.CurrencyCode == "EUR"
                && e.BookingDescription == "SONST.GUTSCHRIFT"
                && e.RecipientName == "Musterperson, Max"));
            Assert.Equivalent(new[] { new DateTime(2026, 11, 2), new DateTime(2026, 10, 1), new DateTime(2026, 9, 1) }, draft.Entries.Select(e => e.BookingDate), strict: true);

            var selfContact = (await BrowserApiHelper.GetJsonAsync<IReadOnlyList<ContactDto>>(page, "/api/contacts?all=true"))
                .Single(x => x.Type == ContactType.Self);
            foreach (var entry in draft.Entries)
            {
                await BrowserApiHelper.PostJsonAsync(page, $"/api/statement-drafts/{draftId}/entries/{entry.Id}/contact", new StatementDraftSetContactRequest(selfContact.Id));
            }

            var booked = await BookDraftAsync(page, draftId);
            Assert.True(booked.Success);

            var postings = await BrowserApiHelper.GetJsonAsync<IReadOnlyList<PostingServiceDto>>(page, $"/api/postings/account/{account.Id}?skip=0&take=50");
            Assert.NotEmpty(postings);
            Assert.Contains(postings, x => x.Amount == 139.00m);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    /// <summary>
    /// Re-uploading the same Sparkasse CSV after the first import was booked must flag every entry of the
    /// new draft as <see cref="StatementDraftEntryStatus.AlreadyBooked"/> (same booking date, subject and
    /// amount) instead of creating duplicate postings.
    /// </summary>
    [Fact]
    public async Task UploadSparkasseCsv_Reimport_ShouldMarkDuplicates()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var accountSeed = new AccountsApiSeedHelper(page);

        var username = $"reimport-sparkasse-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var account = await accountSeed.CreateAccountAsync($"Sparkassen-Konto {Guid.NewGuid():N}", Iban);
        Assert.NotNull(account);
        await userSeed.EnsureSelfContactAsync(user.Id, $"Self {username}");

        var csvBytes = Encoding.UTF8.GetBytes(CreateSparkasseCsv17());
        var firstUpload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(page, "/api/statement-drafts/upload", "umsatz-csv.csv", "text/csv", csvBytes);
        Assert.NotNull(firstUpload.FirstDraft);
        var firstDraftId = firstUpload.FirstDraft!.DraftId;

        var firstDraft = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{firstDraftId}?headerOnly=false");
        var selfContact = (await BrowserApiHelper.GetJsonAsync<IReadOnlyList<ContactDto>>(page, "/api/contacts?all=true"))
            .Single(x => x.Type == ContactType.Self);
        foreach (var entry in firstDraft.Entries)
        {
            await BrowserApiHelper.PostJsonAsync(page, $"/api/statement-drafts/{firstDraftId}/entries/{entry.Id}/contact", new StatementDraftSetContactRequest(selfContact.Id));
        }

        var booked = await BookDraftAsync(page, firstDraftId);
        Assert.True(booked.Success);

        var secondUpload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(page, "/api/statement-drafts/upload", "umsatz-csv.csv", "text/csv", csvBytes);
        Assert.NotNull(secondUpload.FirstDraft);
        var secondDraft = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{secondUpload.FirstDraft!.DraftId}?headerOnly=false");

        Assert.Equal(3, (secondDraft.Entries).Count());
        TestAssert.WithContext("re-imported rows identical to booked entries must be flagged as duplicates", () => Assert.All(secondDraft.Entries, e => Assert.True(e.Status == StatementDraftEntryStatus.AlreadyBooked)));
    }

    /// <summary>
    /// A fully quoted CSV that lacks the required Sparkasse header core must land in the mass-import review
    /// dialog as not recognized - the new signature must not claim arbitrary quoted CSVs.
    /// </summary>
    [Fact]
    public async Task UploadForeignCsv_ViaUi_ShouldShowUnknownInReviewDialog()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"import-foreign-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var foreignCsv = "\"Datum\";\"Text\";\"Summe\"\r\n\"02.11.26\";\"Einkauf\";\"-9,99\"\r\n";
        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-foreign.csv");
        await File.WriteAllTextAsync(tempFile, foreignCsv, TestContext.Current.CancellationToken);
        try
        {
            await page.GotoAsync("/");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("#Import").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await page.Locator("#Import input[type=file]").SetInputFilesAsync(tempFile);

            var dialog = page.Locator(".mass-import-dialog");
            await dialog.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

            var fileName = Path.GetFileName(tempFile);
            await TestAssert.WithContextAsync("the review dialog must list the unrecognized file so the user sees what was uploaded", async () => Assert.Contains(fileName, (await dialog.InnerTextAsync()), StringComparison.Ordinal));
            var errorMessage = dialog.Locator(".mass-import-entry .error");
            await errorMessage.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
            await TestAssert.WithContextAsync("the review dialog must surface a localized reason why the file cannot be imported", async () => Assert.False(string.IsNullOrWhiteSpace((await errorMessage.InnerTextAsync()))));
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    /// <summary>
    /// The MT940-as-CSV variant must import through the regular upload endpoint as well; the MREF+
    /// reference token in its <c>Verwendungszweck</c> column must land unchanged as each entry's subject.
    /// </summary>
    [Fact]
    public async Task UploadSparkasseMt940Csv_ViaApi_ShouldCreateDraft()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"import-sparkasse-mt940-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);
        await userSeed.EnsureSelfContactAsync(user.Id, $"Self {username}");

        var upload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(
            page,
            "/api/statement-drafts/upload",
            "umsatz-mt940.csv",
            "text/csv",
            Encoding.UTF8.GetBytes(CreateSparkasseCsv11()));
        Assert.NotNull(upload.FirstDraft);

        var draft = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{upload.FirstDraft!.DraftId}?headerOnly=false");
        Assert.Equal(3, (draft.Entries).Count());
        TestAssert.WithContext("the MT940 reference token must be carried over unchanged as the duplicate-detection subject", () => Assert.All(draft.Entries, e => Assert.True(e.Subject == Mt940Token)));
    }

    private static async Task<BookingResult> BookDraftAsync(IPage page, Guid draftId)
    {
        var result = await BrowserApiHelper.PostWithStatusAsync<BookingResult>(page, $"/api/statement-drafts/{draftId}/book?forceWarnings=false");
        if (result.Status == 428)
        {
            result = await BrowserApiHelper.PostWithStatusAsync<BookingResult>(page, $"/api/statement-drafts/{draftId}/book?forceWarnings=true");
        }

        Assert.Equal(200, result.Status);
        Assert.NotNull(result.Value);
        return result.Value!;
    }
}
