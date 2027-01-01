using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

using ApiClientsPair = (FinanceManager.Shared.ApiClient, System.Net.Http.HttpClient);

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// HTTP end-to-end regression test for issue #708: the per-security return/statistics cache must be
/// invalidated selectively when a statement draft with security reference is booked or reversed.
/// Reproduces the original error scenario: a sale of all shares mistakenly booked as a purchase,
/// cache primed on the wrong holdings, reversal of the wrong booking, corrected rebooking as a sale.
/// Before the fix, the cached summary keeps serving the stale share count because neither booking
/// nor reversal invalidates the return cache.
/// </summary>
public sealed class ApiClientSecurityReturnCacheInvalidationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>Initializes the test with the shared in-memory web application factory.</summary>
    /// <param name="factory">The shared in-memory test host used to spin up API clients.</param>
    public ApiClientSecurityReturnCacheInvalidationTests(TestWebApplicationFactory factory)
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
        var username = $"retcache_user_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));
    }

    /// <summary>
    /// Books a single security movement for the given account through the real statement upload flow:
    /// upload of a one-line ING CSV, contact assignment, security assignment, full booking.
    /// Returns the id of the resulting bank posting.
    /// </summary>
    /// <param name="api">Authenticated API client used for the real HTTP flow.</param>
    /// <param name="accountId">Identifier of the account receiving the statement movement.</param>
    /// <param name="iban">IBAN of the account, used in the generated CSV payload.</param>
    /// <param name="contactId">Identifier of the bank contact assigned to the draft entry.</param>
    /// <param name="securityId">Identifier of the security assigned to the draft entry.</param>
    /// <param name="bookingDate">Booking date of the generated movement.</param>
    /// <param name="amount">Bank amount of the generated movement.</param>
    /// <param name="subject">Unique subject of the generated movement.</param>
    /// <param name="txType">Security transaction type assigned to the draft entry.</param>
    /// <param name="quantity">Security quantity assigned to the draft entry.</param>
    /// <returns>The identifier of the resulting bank posting.</returns>
    private static async Task<Guid> BookSecurityMovementAsync(
        FinanceManager.Shared.ApiClient api,
        Guid accountId,
        string iban,
        Guid contactId,
        Guid securityId,
        DateTime bookingDate,
        decimal amount,
        string subject,
        SecurityTransactionType txType,
        decimal quantity)
    {
        var dateText = bookingDate.ToString("dd.MM.yyyy");
        var amountText = amount.ToString("0.00").Replace('.', ',');
        var csv =
            "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
            "\r\n" +
            $"IBAN;{iban}\r\n" +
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
            $"{dateText};{dateText};Wertpapierabrechnung;Wertpapierabrechnung;{subject};1.000,00;EUR;{amountText};EUR\r\n";

        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, $"sec_move_{Guid.NewGuid():N}.csv");
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        var draftDetail = await api.StatementDrafts_GetAsync(draft!.DraftId);
        Assert.NotNull(draftDetail);
        var entryId = draftDetail!.Entries.First().Id;

        Assert.NotNull(await api.StatementDrafts_SetEntryContactAsync(
            draft.DraftId, entryId, new StatementDraftSetContactRequest(contactId)));
        Assert.NotNull(await api.StatementDrafts_SetEntrySecurityAsync(
            draft.DraftId, entryId, new StatementDraftSetEntrySecurityRequest(securityId, txType, quantity, null, null)));

        var bookResult = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true);
        Assert.NotNull(bookResult);
        TestAssert.WithContext($"booking of '{subject}' must succeed", () => Assert.True(bookResult!.Success));

        var postings = await api.Postings_GetAccountAsync(accountId, 0, 50);
        var bankPosting = postings.FirstOrDefault(p => p.Subject == subject);
        TestAssert.WithContext($"bank posting for '{subject}' must exist after booking", () => Assert.NotNull(bankPosting));
        return bankPosting!.Id;
    }

    /// <summary>
    /// Regression test for the issue #708 error scenario:
    /// 1. initial purchase of 10 shares,
    /// 2. erroneous booking of the sale of all 10 shares as a purchase (wrong transaction type),
    /// 3. return summary cache primed on the wrong share count (20 instead of 0),
    /// 4. reversal of the erroneous booking - the cache must be invalidated and the summary
    ///    must reflect only active transactions (10 shares),
    /// 5. corrected rebooking of the reversal draft entry as a sale - the summary must finally
    ///    show 0 shares without any manual cache reset.
    /// At each state the securities API's <c>openQuantity</c> must equal the return summary's share count.
    /// </summary>
    [Fact]
    public async Task Securities_GetReturnSummaryAfterRebooking_WhenCacheWasPrimed_DoesNotReturnStaleSharesHeld()
    {
        var ct = TestContext.Current.CancellationToken;
        var (api, _) = CreateClients();
        await RegisterUserAsync(api);

        var iban = IbanTestHelper.NewUniqueIban();
        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Return Cache Test Account",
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
            Name = $"ReturnCache AG {Guid.NewGuid():N}",
            Identifier = $"RC{Guid.NewGuid():N}".Substring(0, 12),
            CurrencyCode = "EUR",
            AlphaVantageCode = null,
            CategoryId = null
        }, ct);
        Assert.NotNull(security);

        // Security assignments require the entry contact to be the bank contact of the detected account.
        var bankContactId = acc!.BankContactId;

        // 1. initial purchase of 10 shares
        var buySubject = $"Kauf initial {Guid.NewGuid():N}";
        await BookSecurityMovementAsync(api, acc.Id, iban, bankContactId, security!.Id,
            new DateTime(2025, 11, 3), -1000m, buySubject, SecurityTransactionType.Buy, 10m);

        // 2. erroneous booking: sale of all shares booked as a purchase (the original user error)
        var wrongSubject = $"Fehlbuchung {Guid.NewGuid():N}";
        var wrongPostingId = await BookSecurityMovementAsync(api, acc.Id, iban, bankContactId, security.Id,
            new DateTime(2025, 11, 10), 1000m, wrongSubject, SecurityTransactionType.Buy, 10m);

        // 3. prime the return summary cache on the wrong share count (10 + 10 = 20 instead of 0)
        var primed = await api.Securities_GetReturnSummaryAsync(security.Id, ct);
        Assert.NotNull(primed);
        TestAssert.WithContext("primed cache must show the wrong share count of the erroneous booking",
            () => Assert.Equal(20m, primed!.TotalSharesHeld));
        var primedSecurity = await api.Securities_GetAsync(security.Id, ct);
        Assert.NotNull(primedSecurity);
        Assert.Equal(primed.TotalSharesHeld, primedSecurity!.OpenQuantity);

        // 4. reverse the erroneous booking; the cache must be invalidated selectively
        var reversal = await api.Postings_ReverseAsync(wrongPostingId, ct);
        Assert.NotNull(reversal);

        var afterReversal = await api.Securities_GetReturnSummaryAsync(security.Id, ct);
        Assert.NotNull(afterReversal);
        TestAssert.WithContext(
            "after the reversal the summary must be recomputed from active transactions only (10 shares of the initial purchase)",
            () => Assert.Equal(10m, afterReversal!.TotalSharesHeld));
        var reversedSecurity = await api.Securities_GetAsync(security.Id, ct);
        Assert.NotNull(reversedSecurity);
        Assert.Equal(afterReversal.TotalSharesHeld, reversedSecurity!.OpenQuantity);

        // 5. correct the reversal draft entry to a sale of all 10 shares and book it again
        var reversalDraft = await api.StatementDrafts_GetAsync(reversal!.StatementDraftId, ct: ct);
        Assert.NotNull(reversalDraft);
        var reversalEntryId = reversalDraft!.Entries.First().Id;

        Assert.NotNull(await api.StatementDrafts_SetEntrySecurityAsync(
            reversal.StatementDraftId, reversalEntryId,
            new StatementDraftSetEntrySecurityRequest(security.Id, SecurityTransactionType.Sell, 10m, null, null), ct));

        // the reversal draft entry is only pre-assigned (status Open); confirming the contact mirrors the
        // user reviewing and confirming the corrected entry before booking it again
        var reversalEntry = reversalDraft.Entries.First();
        Assert.NotNull(reversalEntry.ContactId);
        Assert.NotNull(await api.StatementDrafts_SetEntryContactAsync(
            reversal.StatementDraftId, reversalEntryId,
            new StatementDraftSetContactRequest(reversalEntry.ContactId!.Value), ct));

        var rebookResult = await api.StatementDrafts_BookAsync(reversal.StatementDraftId, forceWarnings: true, ct);
        Assert.NotNull(rebookResult);
        var rebookMessages = rebookResult!.Validation?.Messages == null
            ? string.Empty
            : string.Join(" | ", rebookResult.Validation.Messages.Select(m => $"{m.Code}:{m.Severity}"));
        TestAssert.WithContext($"rebooking of the corrected sale must succeed (messages: {rebookMessages})", () => Assert.True(rebookResult!.Success));

        // final: no manual cache reset - the summary must show the correct final share count of 0
        var final = await api.Securities_GetReturnSummaryAsync(security.Id, ct);
        Assert.NotNull(final);
        TestAssert.WithContext(
            "after the corrected rebooking the summary must show 0 shares held without manual cache reset",
            () => Assert.Equal(0m, final!.TotalSharesHeld));
        var finalSecurity = await api.Securities_GetAsync(security.Id, ct);
        Assert.NotNull(finalSecurity);
        Assert.Equal(final.TotalSharesHeld, finalSecurity!.OpenQuantity);
    }
}
