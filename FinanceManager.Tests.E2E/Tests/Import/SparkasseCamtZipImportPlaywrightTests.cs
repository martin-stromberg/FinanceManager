using FinanceManager.Shared.Dtos.Postings;
using System.IO.Compression;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for importing Sparkasse camt.052 ZIP archives (one ISO 20022 XML document per
/// booking day inside a ZIP container): uploading an in-memory built archive through the home
/// page's real import widget, verification of the created draft (one draft for all day reports,
/// account auto-detection via <c>Rpt/Acct/Id/IBAN</c>), the booking of its entries into postings,
/// duplicate marking on re-import and the review dialog for foreign ZIP containers. Reuses the
/// same browser/upload infrastructure as <see cref="SparkasseMt940ImportPlaywrightTests"/>.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class SparkasseCamtZipImportPlaywrightTests
{
    private const string Iban = "DE60400501500454091869";

    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="SparkasseCamtZipImportPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public SparkasseCamtZipImportPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Builds the evidenced three-day camt.052 archive (namespace v2): entries
    /// <c>2026.09.01.xml</c>/<c>2026.10.01.xml</c>/<c>2026.11.02.xml</c>, each a single-report
    /// document for <see cref="Iban"/> with one booked 139,00 EUR credit whose subject is the
    /// <c>FI-UMSATZ-ID</c> reference.
    /// </summary>
    /// <returns>The archive bytes.</returns>
    private static byte[] CreateCamtZip()
    {
        var days = new (string Name, string Booking, string Valuta, string Ref)[]
        {
            ("2026.09.01.xml", "2026-09-01", "2026-09-02", "2026-09-01-00.04.15.622214"),
            ("2026.10.01.xml", "2026-10-01", "2026-10-02", "2026-10-01-00.09.15.794691"),
            ("2026.11.02.xml", "2026-11-02", "2026-11-03", "2026-10-31-00.10.30.923086")
        };

        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var day in days)
            {
                var entry = zip.CreateEntry(day.Name);
                using var stream = entry.Open();
                var bytes = Encoding.UTF8.GetBytes(CreateDayXml(day.Booking, day.Valuta, day.Ref));
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        return memory.ToArray();
    }

    private static string CreateDayXml(string bookingDate, string valutaDate, string fiUmsatzRef)
        => "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
           + "<Document xmlns=\"urn:iso:std:iso:20022:tech:xsd:camt.052.001.02\""
           + " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\""
           + " xsi:schemaLocation=\"urn:iso:std:iso:20022:tech:xsd:camt.052.001.02 camt.052.001.02.xsd\">"
           + "<BkToCstmrAcctRpt><GrpHdr><MsgId>camt52_E2E</MsgId><CreDtTm>2026-11-21T11:55:07+01:00</CreDtTm></GrpHdr>"
           + "<Rpt><Id>camt052_E2E</Id><CreDtTm>2026-11-21T11:55:07+01:00</CreDtTm>"
           + $"<Acct><Id><IBAN>{Iban}</IBAN></Id><Ccy>EUR</Ccy>"
           + "<Svcr><FinInstnId><BIC>WELADED1MST</BIC><Nm>SPARKASSE MUENSTERLAND OST</Nm></FinInstnId></Svcr></Acct>"
           + $"<Bal><Tp><CdOrPrtry><Cd>PRCD</Cd></CdOrPrtry></Tp><Amt Ccy=\"EUR\">30653.36</Amt><CdtDbtInd>CRDT</CdtDbtInd><Dt><Dt>{bookingDate}</Dt></Dt></Bal>"
           + $"<Bal><Tp><CdOrPrtry><Cd>CLBD</Cd></CdOrPrtry></Tp><Amt Ccy=\"EUR\">30792.36</Amt><CdtDbtInd>CRDT</CdtDbtInd><Dt><Dt>{bookingDate}</Dt></Dt></Bal>"
           + $"<Ntry><Amt Ccy=\"EUR\">139.00</Amt><CdtDbtInd>CRDT</CdtDbtInd><Sts>BOOK</Sts>"
           + $"<BookgDt><Dt>{bookingDate}</Dt></BookgDt><ValDt><Dt>{valutaDate}</Dt></ValDt>"
           + "<AcctSvcrRef>NONREF</AcctSvcrRef><BkTxCd/>"
           + $"<NtryDtls><TxDtls><Refs><Prtry><Tp>FI-UMSATZ-ID</Tp><Ref>{fiUmsatzRef}</Ref></Prtry></Refs>"
           + "<BkTxCd><Prtry><Cd>NTRF+166+7035+000</Cd><Issr>DK</Issr></Prtry></BkTxCd>"
           + "<RltdPties><Dbtr><Nm>Stromberg, Martin</Nm></Dbtr>"
           + "<DbtrAcct><Id><IBAN>DE38500105175423366608</IBAN></Id></DbtrAcct>"
           + "<Cdtr><Nm>Martin Stromberg</Nm></Cdtr>"
           + $"<CdtrAcct><Id><IBAN>{Iban}</IBAN></Id></CdtrAcct></RltdPties>"
           + "<RltdAgts><DbtrAgt><FinInstnId><BIC>INGDDEFFXXX</BIC></FinInstnId></DbtrAgt>"
           + "<CdtrAgt><FinInstnId><BIC>WELADED1MST</BIC></FinInstnId></CdtrAgt></RltdAgts>"
           + "</TxDtls></NtryDtls><AddtlNtryInf>SONST.GUTSCHRIFT</AddtlNtryInf></Ntry>"
           + "</Rpt></BkToCstmrAcctRpt></Document>";

    /// <summary>
    /// Uploads a camt.052 ZIP archive through the home page's import widget and drives the created
    /// draft through booking: direct import without the review dialog, a single draft with the
    /// three booked movements (amounts, posting texts, counterparty names and the deterministic
    /// <c>FI-UMSATZ-ID</c> subjects), automatic account detection via the report IBAN, contact
    /// assignment and a successful booking that produces bank postings on the account.
    /// </summary>
    [Fact]
    public async Task UploadSparkasseCamtZip_ViaUi_ShouldImportAndBook()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var accountSeed = new AccountsApiSeedHelper(page);

        var username = $"import-sparkasse-camt-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var account = await accountSeed.CreateAccountAsync($"Sparkassen-Konto {Guid.NewGuid():N}", Iban);
        Assert.NotNull(account);
        await userSeed.EnsureSelfContactAsync(user.Id, $"Self {username}");

        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-camt52Booked.ZIP");
        await File.WriteAllBytesAsync(tempFile, CreateCamtZip(), TestContext.Current.CancellationToken);
        try
        {
            await page.GotoAsync("/");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("#Import").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await page.Locator("#Import input[type=file]").SetInputFilesAsync(tempFile);

            var success = page.Locator(".import-success");
            await success.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });

            await TestAssert.WithContextAsync("a recognized camt.052 archive must import directly without the review dialog", async () =>
            Assert.Equal(0, (await page.Locator(".mass-import-dialog").CountAsync())));
            var detailsLink = success.Locator("a.alert-link");
            var href = await detailsLink.GetAttributeAsync("href");
            Assert.Contains("card/statement-drafts/", href, StringComparison.Ordinal);

            var draftId = Guid.Parse(href!.Split('/').Last().Split('?')[0]);
            var draft = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{draftId}?headerOnly=false");

            TestAssert.WithContext("the report IBAN must auto-detect the seeded account", () =>
            Assert.Equal(account.Id, draft.DetectedAccountId));
            Assert.Equal(3, (draft.Entries).Count());
            Assert.All(draft.Entries, e =>
Assert.True(e.Amount == 139.00m
                && e.CurrencyCode == "EUR"
                && e.BookingDescription == "SONST.GUTSCHRIFT"
                && e.RecipientName == "Stromberg, Martin"));
            Assert.Equivalent(new[] { new DateTime(2026, 9, 1), new DateTime(2026, 10, 1), new DateTime(2026, 11, 2) }, draft.Entries.Select(e => e.BookingDate), strict: true);
            TestAssert.WithContext("the deterministic subject comes from the FI-UMSATZ-ID reference", () => Assert.Contains(draft.Entries, e => e.Subject == "2026-09-01-00.04.15.622214"));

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
    /// Re-uploading the same camt.052 archive after the first import was booked must flag every
    /// entry of the new draft as <see cref="StatementDraftEntryStatus.AlreadyBooked"/> (same
    /// booking date, subject and amount) instead of creating duplicate postings - the
    /// <c>FI-UMSATZ-ID</c> subject makes the duplicates deterministic.
    /// </summary>
    [Fact]
    public async Task UploadSparkasseCamtZip_Reimport_ShouldMarkDuplicates()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var accountSeed = new AccountsApiSeedHelper(page);

        var username = $"reimport-sparkasse-camt-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var account = await accountSeed.CreateAccountAsync($"Sparkassen-Konto {Guid.NewGuid():N}", Iban);
        Assert.NotNull(account);
        await userSeed.EnsureSelfContactAsync(user.Id, $"Self {username}");

        var camtZip = CreateCamtZip();
        var firstUpload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(page, "/api/statement-drafts/upload", "camt52Booked.ZIP", "application/zip", camtZip);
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

        var secondUpload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(page, "/api/statement-drafts/upload", "camt52Booked.ZIP", "application/zip", camtZip);
        Assert.NotNull(secondUpload.FirstDraft);
        var secondDraft = await BrowserApiHelper.GetJsonAsync<StatementDraftDetailDto>(page, $"/api/statement-drafts/{secondUpload.FirstDraft!.DraftId}?headerOnly=false");

        Assert.Equal(3, (secondDraft.Entries).Count());
        TestAssert.WithContext("re-imported rows identical to booked entries must be flagged as duplicates", () => Assert.All(secondDraft.Entries, e => Assert.True(e.Status == StatementDraftEntryStatus.AlreadyBooked)));
    }

    /// <summary>
    /// A foreign ZIP container without any camt.052 document must land in the mass-import review
    /// dialog as not recognized - the camt signature must not claim arbitrary archives.
    /// </summary>
    [Fact]
    public async Task UploadForeignZip_ViaUi_ShouldShowUnknownInReviewDialog()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"import-foreign-camt-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        byte[] foreignZip;
        using (var memory = new MemoryStream())
        {
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
            {
                var entry = zip.CreateEntry("notes.txt");
                using var stream = entry.Open();
                var bytes = Encoding.UTF8.GetBytes("Eine Textdatei ohne camt-Struktur.");
                stream.Write(bytes, 0, bytes.Length);
            }

            foreignZip = memory.ToArray();
        }

        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-foreign.zip");
        await File.WriteAllBytesAsync(tempFile, foreignZip, TestContext.Current.CancellationToken);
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
