using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using Xunit;

using ApiClientsPair = (FinanceManager.Shared.ApiClient, System.Net.Http.HttpClient);

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// Integration tests for the posting reversal API endpoints.
/// Tests cover the full HTTP stack including authentication, authorization, and business rules.
/// Each test creates an independent user and account to avoid cross-test state leakage.
/// </summary>
public sealed class ApiClientPostingsReversalTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>Initializes the test with the shared in-memory web application factory.</summary>
    /// <param name="factory">The shared in-memory test host used to spin up API clients.</param>
    public ApiClientPostingsReversalTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Infrastructure helpers
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a typed API client together with the underlying raw HttpClient
    /// so tests can inspect HTTP status codes directly when needed.
    /// </summary>
    /// <returns>The typed API client and the underlying HTTP client.</returns>
    private ApiClientsPair CreateClients()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        return (new FinanceManager.Shared.ApiClient(http), http);
    }

    /// <summary>
    /// Registers a fresh user (and auto-logs in via cookie) using a unique username.
    /// </summary>
    /// <param name="api">The API client used for registration.</param>
    /// <returns>The result.</returns>
    private static async Task<string> RegisterUserAsync(FinanceManager.Shared.ApiClient api)
    {
        var username = $"rev_user_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));
        return username;
    }

    /// <summary>
    /// Runs the full statement-import flow to produce a single booked posting.
    /// Returns the account id and the id of the first created posting.
    /// </summary>
    /// <param name="api">The API client used for the statement flow.</param>
    /// <returns>The result.</returns>
    private static async Task<(Guid accountId, Guid postingId)> BookPostingViaStatementAsync(
        FinanceManager.Shared.ApiClient api)
    {
        var iban = IbanTestHelper.NewUniqueIban();

        // Create an account with the unique IBAN
        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Reversal Test Account",
            Type: AccountType.Giro,
            Iban: iban,
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: true));
        Assert.NotNull(acc);

        // Build an ING-format CSV for the account's IBAN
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
            "02.12.2025;02.12.2025;Testempfänger;Überweisung;Reversal Test;1.000,00;EUR;-100,00;EUR\r\n";

        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "reversal_test.csv");
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        // Assign a contact to satisfy the booking validation
        var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: $"Rev Contact {Guid.NewGuid():N}",
            Description: null,
            Type: ContactType.Other,
            CategoryId: null,
            IsPaymentIntermediary: false));
        Assert.NotNull(contact);

        var draftDetail = await api.StatementDrafts_GetAsync(draft!.DraftId);
        Assert.NotNull(draftDetail);
        var firstEntryId = draftDetail!.Entries.First().Id;

        await api.StatementDrafts_SetEntryContactAsync(
            draft.DraftId, firstEntryId,
            new StatementDraftSetContactRequest(contact!.Id));

        var bookResult = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true);
        Assert.NotNull(bookResult);
        TestAssert.WithContext("booking must succeed to obtain a posting for reversal tests", () => Assert.True(bookResult!.Success));

        // Retrieve the created posting from the account
        var postings = await api.Postings_GetAccountAsync(acc.Id, 0, 10);
        TestAssert.WithContext("at least one posting must exist after booking", () =>
        {
            Assert.NotNull(postings);
            Assert.NotEmpty(postings);
        });
        var postingId = postings.First().Id;

        return (acc.Id, postingId);
    }

    /// <summary>
    /// Runs the full statement-import flow including a security assignment with fee and tax parts,
    /// producing the production-shaped posting group: one bank posting with an account plus
    /// security/fee/tax postings without <c>AccountId</c> in a shared group.
    /// Returns the account id, the bank posting id and the id of the security buy posting.
    /// </summary>
    /// <param name="api">The API client used for the statement flow.</param>
    /// <returns>The result.</returns>
    private static async Task<(Guid accountId, Guid bankPostingId, Guid securityPostingId, Guid securityId)> BookSecurityPostingViaStatementAsync(
        FinanceManager.Shared.ApiClient api)
    {
        var iban = IbanTestHelper.NewUniqueIban();

        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Security Reversal Test Account",
            Type: AccountType.Giro,
            Iban: iban,
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: true));
        Assert.NotNull(acc);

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
            "02.12.2025;02.12.2025;Broker;Wertpapierkauf;ETF Kauf;1.000,00;EUR;-1.050,00;EUR\r\n";

        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "reversal_security_test.csv");
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        var draftDetail = await api.StatementDrafts_GetAsync(draft!.DraftId);
        Assert.NotNull(draftDetail);
        var firstEntryId = draftDetail!.Entries.First().Id;

        // Security assignments require the entry contact to be the bank contact of the detected account
        await api.StatementDrafts_SetEntryContactAsync(
            draft.DraftId, firstEntryId,
            new StatementDraftSetContactRequest(acc.BankContactId));

        var security = await api.Securities_CreateAsync(new SecurityRequest
        {
            Name = $"Test ETF {Guid.NewGuid():N}",
            Identifier = $"DE{Guid.NewGuid():N}".Substring(0, 12),
            CurrencyCode = "EUR"
        }, TestContext.Current.CancellationToken);
        Assert.NotNull(security);

        var securityAssignment = await api.StatementDrafts_SetEntrySecurityAsync(
            draft.DraftId, firstEntryId,
            new StatementDraftSetEntrySecurityRequest(security!.Id, SecurityTransactionType.Buy, 10m, 30m, 20m),
            TestContext.Current.CancellationToken);
        Assert.NotNull(securityAssignment);

        var bookResult = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true);
        Assert.NotNull(bookResult);
        TestAssert.WithContext("booking must succeed to obtain a security posting group for reversal tests", () => Assert.True(bookResult!.Success));

        var accountPostings = await api.Postings_GetAccountAsync(acc.Id, 0, 10);
        TestAssert.WithContext("a bank posting must exist after booking", () =>
        {
            Assert.NotNull(accountPostings);
            Assert.NotEmpty(accountPostings);
        });
        var bankPostingId = accountPostings.First().Id;

        var securityPostings = await api.Postings_GetSecurityAsync(security.Id, 0, 10, ct: TestContext.Current.CancellationToken);
        TestAssert.WithContext("security postings must exist after booking", () =>
        {
            Assert.NotNull(securityPostings);
            Assert.NotEmpty(securityPostings);
        });
        var securityPostingId = securityPostings.First(p => p.SecuritySubType == SecurityPostingSubType.Buy).Id;

        return (acc.Id, bankPostingId, securityPostingId, security.Id);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Tests
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// L01 – Happy path: authenticated owner reverses a posting via POST /api/postings/{id}/reverse.
    /// Expects HTTP 200 with a ReversalResultDto containing valid ids.
    /// </summary>
    [Fact]
    public async Task ReversePosting_ShouldReturn200_WithReversalResult_ForOwner()
    {
        // Arrange
        var (api, _) = CreateClients();
        await RegisterUserAsync(api);
        var (_, postingId) = await BookPostingViaStatementAsync(api);

        // Act
        var result = await api.Postings_ReverseAsync(postingId, TestContext.Current.CancellationToken);

        // Assert
        TestAssert.WithContext("reverse must succeed for the posting owner", () =>
        Assert.NotNull(result));
        Assert.Contains(postingId, result!.ReversedPostingIds);
        Assert.NotEmpty(result.CreatedReversalIds);
        Assert.NotEqual(Guid.Empty, result.StatementDraftId);
    }

    /// <summary>
    /// L02 – Idempotency guard: reversing an already-reversed posting returns HTTP 409 Conflict.
    /// </summary>
    [Fact]
    public async Task ReversePosting_ShouldReturn409_WhenAlreadyReversed()
    {
        // Arrange
        var (api, http) = CreateClients();
        await RegisterUserAsync(api);
        var (_, postingId) = await BookPostingViaStatementAsync(api);

        // First reversal must succeed
        var first = await api.Postings_ReverseAsync(postingId, TestContext.Current.CancellationToken);
        TestAssert.WithContext("first reversal must succeed", () => Assert.NotNull(first));

        // Act – second reversal on the same posting
        var response = await http.PostAsync($"/api/postings/{postingId}/reverse", null, TestContext.Current.CancellationToken);

        // Assert
        TestAssert.WithContext("reversing an already-reversed posting must result in 409 Conflict", () =>
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var problem = System.Text.Json.JsonDocument.Parse(body);
        Assert.Equal("Err_AlreadyReversed", problem.RootElement.GetProperty("code").GetString());
        Assert.False(problem.RootElement.GetProperty("retryable").GetBoolean());

        var clientResult = await api.Postings_ReverseAsync(postingId, TestContext.Current.CancellationToken);
        Assert.Null(clientResult);
        Assert.Equal("Err_AlreadyReversed", api.LastErrorCode);
        Assert.DoesNotContain("\"code\"", api.LastError ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// L03 – Cross-user reversal attempt: user B cannot reverse a posting owned by user A.
    /// Existence normalization: a foreign posting is indistinguishable from a missing one —
    /// the controller answers HTTP 404 Not Found, never 403.
    /// </summary>
    [Fact]
    public async Task ReversePosting_ShouldReturn404_WhenUserIsNotOwner()
    {
        // Arrange – user A creates a posting
        var (apiA, _) = CreateClients();
        await RegisterUserAsync(apiA);
        var (_, postingId) = await BookPostingViaStatementAsync(apiA);

        // User B (different client = independent cookie/session)
        var (_, httpB) = CreateClients();
        // Register user B so the request is authenticated (just not as owner of the account)
        var apiBWrapper = new FinanceManager.Shared.ApiClient(httpB);
        await RegisterUserAsync(apiBWrapper);

        // Act – user B tries to reverse user A's posting
        var response = await httpB.PostAsync($"/api/postings/{postingId}/reverse", null, TestContext.Current.CancellationToken);

        // Assert – ownership violations normalize to 404 exactly like a missing posting
        TestAssert.WithContext("ownership violation must normalize to 404 Not Found", () =>
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
    }

    /// <summary>
    /// L04 – Reversing a non-existent posting id returns HTTP 404 Not Found — identical to the
    /// answer for a foreign posting, so existence cannot be probed.
    /// </summary>
    [Fact]
    public async Task ReversePosting_ShouldReturn404_WhenPostingNotFound()
    {
        // Arrange
        var (api, http) = CreateClients();
        await RegisterUserAsync(api);
        var nonExistentId = new Guid("FFFFFFFF-FFFF-FFFF-FFFF-000000000001");

        // Act
        var response = await http.PostAsync($"/api/postings/{nonExistentId}/reverse", null, TestContext.Current.CancellationToken);

        // Assert
        TestAssert.WithContext("a non-existent posting id results in 404 Not Found", () =>
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
    }

    /// <summary>
    /// L05 – GET /api/postings/{id}/validate-reversal returns HTTP 200 with IsValid = true
    /// for a posting that can be reversed by its owner.
    /// </summary>
    [Fact]
    public async Task ValidateReversal_ShouldReturn200WithIsValidTrue_ForReversiblePosting()
    {
        // Arrange
        var (api, _) = CreateClients();
        await RegisterUserAsync(api);
        var (_, postingId) = await BookPostingViaStatementAsync(api);

        // Act
        var validation = await api.Postings_ValidateReversalAsync(postingId, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(validation);
        TestAssert.WithContext("the owner should be able to reverse a fresh posting", () => Assert.True(validation!.IsValid));
        Assert.Empty(validation.Errors);
    }

    /// <summary>
    /// L06 – Unauthenticated call to POST /api/postings/{id}/reverse returns HTTP 401 Unauthorized.
    /// </summary>
    [Fact]
    public async Task ReversePosting_ShouldReturn401_WhenNotAuthenticated()
    {
        // Arrange – create HTTP client but do NOT authenticate
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        var anyId = new Guid("AAAAAAAA-0000-0000-0000-000000000001");

        // Act
        var response = await http.PostAsync($"/api/postings/{anyId}/reverse", null, TestContext.Current.CancellationToken);

        // Assert
        TestAssert.WithContext("unauthenticated requests must be rejected with 401", () =>
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    /// <summary>
    /// Full HTTP path for the reported bug: reversing a production-shaped security posting without
    /// <c>AccountId</c> (bank posting in the same group) returns HTTP 200; all group members are
    /// reversed and counter-postings exist.
    /// </summary>
    [Fact]
    public async Task ReversePosting_SecurityPostingWithoutAccountInBankGroup_Returns200()
    {
        // Arrange
        var (api, http) = CreateClients();
        await RegisterUserAsync(api);
        var (accountId, bankPostingId, securityPostingId, securityId) = await BookSecurityPostingViaStatementAsync(api);

        // Production shape proof: the security posting carries no account reference
        var securityPostingsBefore = await api.Postings_GetSecurityAsync(securityId, 0, 10, ct: TestContext.Current.CancellationToken);
        var securityPostingBefore = securityPostingsBefore.First(p => p.Id == securityPostingId);
        TestAssert.WithContext("the security posting must carry no account reference (production shape)", () =>
            Assert.Null(securityPostingBefore.AccountId));

        // Act
        var response = await http.PostAsync($"/api/postings/{securityPostingId}/reverse", null, TestContext.Current.CancellationToken);

        // Assert
        TestAssert.WithContext("reversing an account-less security posting in a bank group must return 200", () =>
            Assert.Equal(HttpStatusCode.OK, response.StatusCode));

        var bankPostings = await api.Postings_GetAccountAsync(accountId, 0, 50, ct: TestContext.Current.CancellationToken);
        var originalBank = bankPostings.First(p => p.Id == bankPostingId);
        TestAssert.WithContext("the original bank posting must be marked as reversed", () => Assert.True(originalBank.IsReversed));
        TestAssert.WithContext("a reversal bank posting must exist", () =>
            Assert.Contains(bankPostings, p => p.IsReversal && p.ReversalForPostingId == bankPostingId));
    }

    /// <summary>
    /// GET /validate-reversal for a production-shaped security posting without <c>AccountId</c> returns
    /// HTTP 200 with a regular <see cref="ReversalValidationDto"/> instead of a server error.
    /// </summary>
    [Fact]
    public async Task ValidateReversal_SecurityPostingWithoutAccountInBankGroup_Returns200WithDto()
    {
        // Arrange
        var (api, _) = CreateClients();
        await RegisterUserAsync(api);
        var (_, _, securityPostingId, _) = await BookSecurityPostingViaStatementAsync(api);

        // Act
        var validation = await api.Postings_ValidateReversalAsync(securityPostingId, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(validation);
        TestAssert.WithContext("an account-less security posting in a bank group must be reversible for the owner", () =>
            Assert.True(validation!.IsValid));
        Assert.Empty(validation.Errors);
    }

    /// <summary>
    /// GET /validate-reversal of a foreign account-less security posting stays a regular DTO response
    /// with IsValid = false — but existence normalization collapses the outcome to the same uniform
    /// negative answer a missing posting produces: no 'not authorized' detail, no distinguishing
    /// error kind.
    /// </summary>
    [Fact]
    public async Task ValidateReversal_SecurityPostingWithoutAccountForForeignUser_ReturnsInvalidDto()
    {
        // Arrange – user A creates the security booking
        var (apiA, _) = CreateClients();
        await RegisterUserAsync(apiA);
        var (_, _, securityPostingId, _) = await BookSecurityPostingViaStatementAsync(apiA);

        // User B (different client = independent cookie/session)
        var (apiB, _) = CreateClients();
        await RegisterUserAsync(apiB);

        // Act
        var validation = await apiB.Postings_ValidateReversalAsync(securityPostingId, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(validation);
        TestAssert.WithContext("a foreign posting must not be validatable as reversible", () => Assert.False(validation!.IsValid));
        TestAssert.WithContext("the normalized answer must not leak the ownership violation", () =>
            Assert.DoesNotContain(validation.Errors, e => e.Contains("not authorized", StringComparison.OrdinalIgnoreCase)));
        TestAssert.WithContext("the normalized answer carries exactly the collapsed NotFound kind", () =>
            Assert.Equal(new[] { FinanceManager.Shared.Dtos.Postings.ReversalValidationErrorKind.NotFound }, validation.ErrorKinds));
    }
}
