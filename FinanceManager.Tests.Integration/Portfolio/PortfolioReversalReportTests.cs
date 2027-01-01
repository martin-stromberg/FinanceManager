using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

using ApiClientsPair = (FinanceManager.Shared.ApiClient, System.Net.Http.HttpClient);

namespace FinanceManager.Tests.Integration.Portfolio;

/// <summary>
/// Integration tests for Issue #740 (reversal semantics in the security analysis chain): proves that the
/// real HTTP paths for posting reversal and preliminary-posting replacement cooperate correctly with the
/// portfolio analysis report cache and resolver through the full stack (controller, cache service,
/// <c>EffectiveSecurityTransactionService</c>/<c>SecurityReversalResolver</c> and real EF persistence).
/// </summary>
public sealed class PortfolioReversalReportTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>Initializes the test with the shared in-memory web application factory.</summary>
    /// <param name="factory">The shared in-memory test host used to spin up API clients.</param>
    public PortfolioReversalReportTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private ApiClientsPair CreateClients()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        return (new FinanceManager.Shared.ApiClient(http), http);
    }

    private static async Task RegisterUserAsync(FinanceManager.Shared.ApiClient api)
    {
        var username = $"portrev_user_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));
    }

    /// <summary>
    /// Booking data for a single security movement passed to <see cref="BookSecurityMovementAsync"/>.
    /// </summary>
    /// <param name="AccountId">Identifier of the account receiving the statement movement.</param>
    /// <param name="Iban">IBAN of the account, used in the generated CSV payload.</param>
    /// <param name="ContactId">Identifier of the bank contact assigned to the draft entry.</param>
    /// <param name="SecurityId">Identifier of the security assigned to the draft entry.</param>
    /// <param name="BookingDate">Booking date of the generated movement.</param>
    /// <param name="BankAmount">Bank amount of the generated movement (negative for a buy).</param>
    /// <param name="Subject">Unique subject of the generated movement.</param>
    /// <param name="TxType">Security transaction type assigned to the draft entry.</param>
    /// <param name="Quantity">Security quantity assigned to the draft entry.</param>
    /// <param name="FeeAmount">Optional fee amount assigned to the draft entry.</param>
    /// <returns>A security movement booking record.</returns>
    private sealed record SecurityMovementBooking(
        Guid AccountId,
        string Iban,
        Guid ContactId,
        Guid SecurityId,
        DateTime BookingDate,
        decimal BankAmount,
        string Subject,
        SecurityTransactionType TxType,
        decimal Quantity,
        decimal? FeeAmount = null);

    /// <summary>
    /// Books a single security movement for the given account through the real statement upload flow
    /// (upload of a one-line ING CSV, contact assignment, security assignment, full booking).
    /// </summary>
    /// <param name="api">Authenticated API client used for the real HTTP flow.</param>
    /// <param name="booking">Booking data for the generated movement.</param>
    /// <param name="ct">Cancellation token.</param>
    private static async Task BookSecurityMovementAsync(
        FinanceManager.Shared.ApiClient api,
        SecurityMovementBooking booking,
        CancellationToken ct)
    {
        var dateText = booking.BookingDate.ToString("dd.MM.yyyy");
        var amountText = booking.BankAmount.ToString("0.00").Replace('.', ',');
        var csv =
            "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
            "\r\n" +
            $"IBAN;{booking.Iban}\r\n" +
            "Kontoname;Girokonto\r\n" +
            "Bank;ING\r\n" +
            "Kunde;TestUser\r\n" +
            "Zeitraum;02.11.2025 - 02.12.2025\r\n" +
            "Saldo;1.000,00;EUR\r\n" +
            "\r\n" +
            "Sortierung;Datum absteigend\r\n" +
            "\r\n" +
            "\r\n" +
            "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
            $"{dateText};{dateText};Broker;Wertpapierabrechnung;{booking.Subject};1.000,00;EUR;{amountText};EUR\r\n";

        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, $"portrev_{Guid.NewGuid():N}.csv", ct);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        var draftDetail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: ct);
        Assert.NotNull(draftDetail);
        var entryId = draftDetail!.Entries.First().Id;

        Assert.NotNull(await api.StatementDrafts_SetEntryContactAsync(
            draft.DraftId, entryId, new StatementDraftSetContactRequest(booking.ContactId), ct));
        Assert.NotNull(await api.StatementDrafts_SetEntrySecurityAsync(
            draft.DraftId, entryId,
            new StatementDraftSetEntrySecurityRequest(booking.SecurityId, booking.TxType, booking.Quantity, booking.FeeAmount, null), ct));

        var bookResult = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true, ct);
        Assert.NotNull(bookResult);
        TestAssert.WithContext($"booking of '{booking.Subject}' must succeed", () => Assert.True(bookResult!.Success));

        var postings = await api.Postings_GetAccountAsync(booking.AccountId, 0, 50, ct: ct);
        var bankPosting = postings.FirstOrDefault(p => p.Subject == booking.Subject);
        TestAssert.WithContext($"bank posting for '{booking.Subject}' must exist after booking", () => Assert.NotNull(bankPosting));
    }

    /// <summary>
    /// Real end-to-end path: book a security buy, confirm it contributes to the cached portfolio
    /// report, reverse it through the real HTTP posting-reversal endpoint, and confirm the cache is
    /// invalidated automatically (no extra cache-reset call) so the next report no longer shows the buy.
    /// </summary>
    [Fact]
    public async Task AnalysisReport_ShouldExcludeBuy_WhenReversedThroughApi()
    {
        var ct = TestContext.Current.CancellationToken;
        var (api, _) = CreateClients();
        await RegisterUserAsync(api);

        var iban = IbanTestHelper.NewUniqueIban();
        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Reversal Report Test Account",
            Type: AccountType.Giro,
            Iban: iban,
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: true), ct);
        Assert.NotNull(acc);

        var security = await api.Securities_CreateAsync(new SecurityRequest
        {
            Name = $"Reversal Report ETF {Guid.NewGuid():N}",
            Identifier = $"RR{Guid.NewGuid():N}".Substring(0, 12),
            CurrencyCode = "EUR"
        }, ct);
        Assert.NotNull(security);

        var subject = $"Reversal report buy {Guid.NewGuid():N}";
        await BookSecurityMovementAsync(api, new SecurityMovementBooking(
            acc!.Id, iban, acc.BankContactId, security!.Id,
            new DateTime(2025, 6, 1), -1000m, subject, SecurityTransactionType.Buy, 10m), ct);

        var securityPostings = await api.Postings_GetSecurityAsync(security.Id, 0, 10, ct: ct);
        var buyPostingId = securityPostings.First(p => p.SecuritySubType == SecurityPostingSubType.Buy).Id;

        var reportBefore = await api.Portfolio_GetAnalysisReportAsync(ct);
        Assert.NotNull(reportBefore);
        TestAssert.WithContext("the buy must contribute to the invested-capital breakdown before the reversal", () =>
            Assert.Contains(reportBefore!.Structure.InvestedCapitalBreakdown, p => p.SecurityId == security.Id));

        var reversal = await api.Postings_ReverseAsync(buyPostingId, ct);
        Assert.NotNull(reversal);

        var reportAfter = await api.Portfolio_GetAnalysisReportAsync(ct);
        Assert.NotNull(reportAfter);
        TestAssert.WithContext(
            "the real reversal must invalidate the report cache automatically; the reversed buy must no longer contribute to holdings",
            () => Assert.DoesNotContain(reportAfter!.Structure.InvestedCapitalBreakdown, p => p.SecurityId == security.Id));
        TestAssert.WithContext(
            "the report must actually have been recomputed between the two calls (no manual cache-reset call was made by this test)",
            () => Assert.NotEqual(reportBefore!.GeneratedUtc, reportAfter!.GeneratedUtc));
    }

    /// <summary>
    /// Real end-to-end path: book a preliminary security buy, confirm it shows as a position,
    /// then book a real bank statement for the same account and trade (which triggers
    /// <c>StatementDraftService.ReversePreliminaryPostingsAsync</c> and its "preliminary postings will be
    /// reversed" warning, confirmed here the same way the UI's confirm flow does: <c>forceWarnings</c>).
    /// The resulting report must show the position exactly once with the real booking's values, no
    /// inconsistency and exactly one eliminated pair, with the cache correctly refreshed in between.
    /// </summary>
    [Fact]
    public async Task AnalysisReport_ShouldCountBuyOnce_WhenPreliminaryBuyWasReplacedByStatement()
    {
        var ct = TestContext.Current.CancellationToken;
        var (api, _) = CreateClients();
        await RegisterUserAsync(api);

        var iban = IbanTestHelper.NewUniqueIban();
        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Preliminary Replace Test Account",
            Type: AccountType.Giro,
            Iban: iban,
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: true), ct);
        Assert.NotNull(acc);

        var security = await api.Securities_CreateAsync(new SecurityRequest
        {
            Name = $"Preliminary Replace ETF {Guid.NewGuid():N}",
            Identifier = $"PR{Guid.NewGuid():N}".Substring(0, 12),
            CurrencyCode = "EUR"
        }, ct);
        Assert.NotNull(security);

        var bookingDate = new DateTime(2025, 6, 10);

        // Book a preliminary buy via the real preliminary-draft flow (the same form
        // ReversePreliminaryPostingsAsync later reverses: IsPreliminary = true, non-zero amount/quantity).
        var preliminaryDraft = await api.StatementDrafts_CreatePreliminaryAsync(new CreatePreliminaryStatementDraftRequest(acc!.Id), ct);
        Assert.NotNull(preliminaryDraft);
        var preliminaryEntryId = preliminaryDraft!.Entries.First().Id;

        Assert.NotNull(await api.StatementDrafts_UpdateEntryCoreAsync(
            preliminaryDraft.DraftId, preliminaryEntryId,
            new StatementDraftUpdateEntryCoreRequest(bookingDate, null, -500m, "Preliminary buy", null, null, null), ct));
        Assert.NotNull(await api.StatementDrafts_SetEntryContactAsync(
            preliminaryDraft.DraftId, preliminaryEntryId, new StatementDraftSetContactRequest(acc.BankContactId), ct));
        Assert.NotNull(await api.StatementDrafts_SetEntrySecurityAsync(
            preliminaryDraft.DraftId, preliminaryEntryId,
            new StatementDraftSetEntrySecurityRequest(security!.Id, SecurityTransactionType.Buy, 5m, null, null), ct));

        var preliminaryBookResult = await api.StatementDrafts_BookAsync(preliminaryDraft.DraftId, forceWarnings: true, ct);
        Assert.NotNull(preliminaryBookResult);
        TestAssert.WithContext("the preliminary buy must book successfully", () => Assert.True(preliminaryBookResult!.Success));

        var reportWithPreliminary = await api.Portfolio_GetAnalysisReportAsync(ct);
        Assert.NotNull(reportWithPreliminary);
        TestAssert.WithContext("the preliminary buy must show as a position before the real statement replaces it", () =>
            Assert.Contains(reportWithPreliminary!.Structure.InvestedCapitalBreakdown, p => p.SecurityId == security.Id));

        // Book the real statement for the same account and trade - triggers ReversePreliminaryPostingsAsync
        // before the new (real) postings are created. Confirming the "preliminary postings will be reversed"
        // warning mirrors the real booking flow: the warning does not block isValid, and forceWarnings is how
        // every other test here books through it.
        await BookSecurityMovementAsync(api, new SecurityMovementBooking(
            acc.Id, iban, acc.BankContactId, security.Id,
            bookingDate, -520m, "Real buy", SecurityTransactionType.Buy, 5m, FeeAmount: 20m), ct);

        var reportAfterReplacement = await api.Portfolio_GetAnalysisReportAsync(ct);
        Assert.NotNull(reportAfterReplacement);

        TestAssert.WithContext("no inconsistency may remain after the preliminary buy was cleanly replaced", () =>
            Assert.Empty(reportAfterReplacement!.DataQuality.Inconsistencies));
        TestAssert.WithContext("exactly one pair (the preliminary buy and its reversal) must be reported as eliminated", () =>
            Assert.Equal(1, reportAfterReplacement!.DataQuality.EliminatedPairs.Sum(p => p.PairCount)));

        var breakdown = reportAfterReplacement!.Structure.InvestedCapitalBreakdown.Single(p => p.SecurityId == security.Id);
        TestAssert.WithContext("the position must appear exactly once, with the real booking's quantity", () =>
            Assert.Equal(5m, breakdown.Lots.Sum(l => l.Quantity)));
        TestAssert.WithContext("the position's cost basis must come from the real booking (bank 520, including the linked fee), not the preliminary one (500, no fee)", () =>
            Assert.Equal(520m, breakdown.InvestedCapital));
    }
}
