using FinanceManager.Shared.Dtos.Postings;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for importing Sparkasse MT940 (SWIFT) text exports: uploading a <c>.TXT</c> file
/// with the tag structure through the home page's real import widget, verification of the created draft
/// (one draft for all day blocks, account auto-detection via the mod-97 derived IBAN), the booking of
/// its entries into postings, duplicate marking on re-import, and the review dialog for foreign text
/// files without the SWIFT tag signature. Reuses the same browser/upload infrastructure as
/// <see cref="SparkasseCsvImportPlaywrightTests"/>.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class SparkasseMt940ImportPlaywrightTests
{
    private const string AccountIdentification = "40050150/0454091869";
    private const string DerivedIban = "DE60400501500454091869";
    private const string SubjectToken = "MREF+E045409186905.12.20170001CRED+DE47ZZZ00000078566";

    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="SparkasseMt940ImportPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public SparkasseMt940ImportPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    private static string CreateMt940Content()
        => "\r\n"
           + ":20:STARTUMSE\r\n"
           + ":25:" + AccountIdentification + "\r\n"
           + ":28C:00000/001\r\n"
           + ":60F:C260803EUR30653,36\r\n"
           + ":61:2609020901CR139,00N071NONREF\r\n"
           + ":86:166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2\r\n"
           + "1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336\r\n"
           + "6608?32Stromberg, Martin\r\n"
           + ":62F:C260901EUR30792,36\r\n"
           + "-\r\n"
           + ":20:STARTUMSE\r\n"
           + ":25:" + AccountIdentification + "\r\n"
           + ":28C:00000/001\r\n"
           + ":60F:C260901EUR30792,36\r\n"
           + ":61:2610021001CR139,00N071NONREF\r\n"
           + ":86:166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2\r\n"
           + "1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336\r\n"
           + "6608?32Stromberg, Martin\r\n"
           + ":62F:C261001EUR30931,36\r\n"
           + "-\r\n"
           + ":20:STARTUMSE\r\n"
           + ":25:" + AccountIdentification + "\r\n"
           + ":28C:00000/001\r\n"
           + ":60F:C261001EUR30931,36\r\n"
           + ":61:2611031102CR139,00N071NONREF\r\n"
           + ":86:166?00SONST.GUTSCHRIFT?107035?20MREF+E045409186905.12.20170?2\r\n"
           + "1001?22CRED+DE47ZZZ00000078566?30INGDDEFFXXX?31DE3850010517542336\r\n"
           + "6608?32Stromberg, Martin\r\n"
           + ":62F:C261102EUR31070,36\r\n"
           + "-";

    /// <summary>
    /// Uploads a Sparkasse MT940 text export through the home page's import widget and drives the created
    /// draft through booking: direct import without the review dialog, a single draft with the three
    /// movements of all day blocks mapped from the file, automatic account detection via the derived
    /// IBAN, contact assignment and a successful booking that produces bank postings on the account.
    /// </summary>
    [Fact]
    public async Task UploadSparkasseMt940_ViaUi_ShouldImportAndBook()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var accountSeed = new AccountsApiSeedHelper(page);

        var username = $"import-sparkasse-mt940-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var account = await accountSeed.CreateAccountAsync($"Sparkassen-Konto {Guid.NewGuid():N}", DerivedIban);
        Assert.NotNull(account);
        await userSeed.EnsureSelfContactAsync(user.Id, $"Self {username}");

        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-umsMT940.TXT");
        await File.WriteAllTextAsync(tempFile, CreateMt940Content(), TestContext.Current.CancellationToken);
        try
        {
            await page.GotoAsync("/");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("#Import").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await page.Locator("#Import input[type=file]").SetInputFilesAsync(tempFile);

            var success = page.Locator(".import-success");
            await success.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });

            await TestAssert.WithContextAsync("a recognized Sparkasse MT940 export must import directly without the review dialog", async () =>
            Assert.Equal(0, (await page.Locator(".mass-import-dialog").CountAsync())));
            var detailsLink = success.Locator("a.alert-link");
            var href = await detailsLink.GetAttributeAsync("href");
            Assert.Contains("card/statement-drafts/", href, StringComparison.Ordinal);

            var draftId = Guid.Parse(href!.Split('/').Last().Split('?')[0]);
            var draft = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{draftId}?headerOnly=false");

            TestAssert.WithContext("the IBAN derived from the :25: BLZ/Kontonummer must auto-detect the seeded account", () =>
            Assert.Equal(account.Id, draft.DetectedAccountId));
            Assert.Equal(3, (draft.Entries).Count());
            Assert.All(draft.Entries, e =>
Assert.True(e.Amount == 139.00m
                && e.CurrencyCode == "EUR"
                && e.BookingDescription == "SONST.GUTSCHRIFT"
                && e.Subject == SubjectToken
                && e.RecipientName == "Stromberg, Martin"));
            Assert.Equivalent(new[] { new DateTime(2026, 9, 1), new DateTime(2026, 10, 1), new DateTime(2026, 11, 2) }, draft.Entries.Select(e => e.BookingDate), strict: true);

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
    /// Re-uploading the same MT940 export after the first import was booked must flag every entry of the
    /// new draft as <see cref="StatementDraftEntryStatus.AlreadyBooked"/> (same booking date, subject and
    /// amount) instead of creating duplicate postings.
    /// </summary>
    [Fact]
    public async Task UploadSparkasseMt940_Reimport_ShouldMarkDuplicates()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var accountSeed = new AccountsApiSeedHelper(page);

        var username = $"reimport-sparkasse-mt940-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var account = await accountSeed.CreateAccountAsync($"Sparkassen-Konto {Guid.NewGuid():N}", DerivedIban);
        Assert.NotNull(account);
        await userSeed.EnsureSelfContactAsync(user.Id, $"Self {username}");

        var mt940Bytes = Encoding.UTF8.GetBytes(CreateMt940Content());
        var firstUpload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(page, "/api/statement-drafts/upload", "umsMT940.TXT", "text/plain", mt940Bytes);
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

        var secondUpload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(page, "/api/statement-drafts/upload", "umsMT940.TXT", "text/plain", mt940Bytes);
        Assert.NotNull(secondUpload.FirstDraft);
        var secondDraft = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{secondUpload.FirstDraft!.DraftId}?headerOnly=false");

        Assert.Equal(3, (secondDraft.Entries).Count());
        TestAssert.WithContext("re-imported rows identical to booked entries must be flagged as duplicates", () => Assert.All(secondDraft.Entries, e => Assert.True(e.Status == StatementDraftEntryStatus.AlreadyBooked)));
    }

    /// <summary>
    /// A text file without the SWIFT tag structure must land in the mass-import review dialog as not
    /// recognized - the MT940 signature must not claim arbitrary text files.
    /// </summary>
    [Fact]
    public async Task UploadForeignText_ViaUi_ShouldShowUnknownInReviewDialog()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"import-foreign-mt940-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var foreignText = "Dies ist eine beliebige Textdatei ohne SWIFT-Tags.\r\nZweite Zeile.\r\n";
        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-foreign.txt");
        await File.WriteAllTextAsync(tempFile, foreignText, TestContext.Current.CancellationToken);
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
