using FinanceManager.Shared.Dtos.Budget;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// End-to-end tests for the statement-draft API surface: mass-import analysis/confirmation, the full
/// upload-to-booking lifecycle of a single draft, bulk deletion, and how booking computes and returns
/// budget-impact information to the client.
/// </summary>
public class ApiClientStatementDraftsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientStatementDraftsTests"/> class.
    /// </summary>
    /// <param name="factory">Shared web application factory providing the in-memory test server.</param>
    public ApiClientStatementDraftsTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private FinanceManager.Shared.ApiClient CreateClient()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        return new FinanceManager.Shared.ApiClient(http);
    }

    private async Task EnsureAuthenticatedAsync(FinanceManager.Shared.ApiClient api)
    {
        var username = $"user_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));
    }

    /// <summary>
    /// Verifies the two-phase mass-import contract: an initial analysis-only call (no confirmation) flags
    /// an unrecognized file as requiring a user decision without executing anything, and a follow-up call
    /// carrying that decision and confirmation then actually executes (here, skipping) the file - so a
    /// caller can never accidentally execute an import without first reviewing what would happen.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_ProcessMassImport_ShouldSupportAnalysisAndConfirmationFlow()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        var fileId = Guid.NewGuid();
        var analyzeRequest = new MassImportBatchRequestDto
        {
            DialogPolicy = MassImportDialogPolicy.OnMissingInformation,
            ConfirmExecution = false,
            Files = new[]
            {
                new MassImportFileUploadDto
                {
                    FileId = fileId,
                    FileName = "unknown.bin",
                    ContentType = "application/octet-stream",
                    Content = [1, 2, 3, 4]
                }
            }
        };

        var analysis = await api.StatementDrafts_ProcessMassImportAsync(analyzeRequest, TestContext.Current.CancellationToken);

        Assert.NotNull(analysis);
        Assert.True(analysis!.RequiresConfirmation);
        Assert.True(analysis.DialogRequired);
        Assert.Single(analysis.Files);
        Assert.Equal(fileId, analysis.Files[0].FileId);
        Assert.Equal(MassImportFileType.Unknown, analysis.Files[0].FileType);
        Assert.Equal(MassImportFileExecutionStatus.Pending, analysis.Files[0].ExecutionStatus);

        var confirmRequest = new MassImportBatchRequestDto
        {
            DialogPolicy = MassImportDialogPolicy.OnMissingInformation,
            ConfirmExecution = true,
            Files = analyzeRequest.Files,
            Decisions = new[]
            {
                new MassImportFileDecisionDto
                {
                    FileId = fileId,
                    Excluded = true
                }
            }
        };

        var execution = await api.StatementDrafts_ProcessMassImportAsync(confirmRequest, TestContext.Current.CancellationToken);

        Assert.NotNull(execution);
        Assert.False(execution!.RequiresConfirmation);
        Assert.Single(execution.Files);
        Assert.Equal(MassImportFileExecutionStatus.Skipped, execution.Files[0].ExecutionStatus);
        Assert.Equal(MassImportDecisionSource.UserConfirmed, execution.Files[0].DecisionSource);
    }

    /// <summary>
    /// Exercises the full lifecycle of a single statement draft end to end - upload, listing, detail
    /// retrieval, reassigning the detected account, adding a manual entry, validation, a booking attempt
    /// that correctly fails for a missing contact, assigning that contact, and a successful re-booking
    /// that removes the draft from the open list - guarding the entire pipeline against a regression in
    /// any one step breaking the whole workflow.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_Flow_Upload_List_Get_SetAccount_AddEntry_Validate_Book_DeleteAll()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // Ensure account exists
        var accounts = await api.GetAccountsAsync(ct: TestContext.Current.CancellationToken);
        Guid accountId;
        string accountIban = "";
        if (accounts.Count == 0)
        {
            var acc = await api.CreateAccountAsync(new AccountCreateRequest(
                Name: "Test Account",
                Type: AccountType.Giro,
                Iban: "DE50700500000007882989",
                BankContactId: null,
                NewBankContactName: "Test Bank",
                SymbolAttachmentId: null,
                SavingsPlanExpectation: SavingsPlanExpectation.Optional,
                SecurityProcessingEnabled: true), TestContext.Current.CancellationToken);
            accountId = acc.Id;
            accountIban = acc.Iban ?? string.Empty;
        }
        else { accountId = accounts[0].Id; accountIban = accounts[0].Iban ?? string.Empty; }

        // Initially no drafts
        var open = await api.StatementDrafts_ListOpenAsync(0, 3, TestContext.Current.CancellationToken);
        Assert.NotNull(open);
        Assert.Empty(open);

        // Upload
        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n" +
            "\r\n" +
            $"IBAN;{accountIban}\r\n" +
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
            "02.12.2025;02.12.2025;Testempfänger;Überweisung;Ihr Einkauf;2.776,45;EUR;-206,44;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "statement.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var first = upload!.FirstDraft;
        Assert.NotNull(first);
        Assert.Equal(accountId, first!.DetectedAccountId);

        // List open drafts should have one
        open = await api.StatementDrafts_ListOpenAsync(0, 3, TestContext.Current.CancellationToken);
        Assert.Equal(1, (open).Count());

        // Get detail
        var detail = await api.StatementDrafts_GetAsync(first!.DraftId, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        Assert.Equal(first!.DraftId, detail!.DraftId);
        Assert.NotNull(detail.Entries);
        TestAssert.GreaterThan(detail.Entries.Count, 0);

        // Switch account
        var secondAccount = await api.CreateAccountAsync(new AccountCreateRequest(
                Name: "Second Account",
                Type: AccountType.Giro,
                Iban: "DE50700500000007882990",
                BankContactId: null,
                NewBankContactName: "Test Bank",
                SymbolAttachmentId: null,
                SavingsPlanExpectation: SavingsPlanExpectation.Optional,
                SecurityProcessingEnabled: true), TestContext.Current.CancellationToken);
        var afterAccount = await api.StatementDrafts_SetAccountAsync(first.DraftId, secondAccount.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(afterAccount);
        Assert.Equal(secondAccount.Id, afterAccount!.DetectedAccountId);

        // Add a manual entry
        var added = await api.StatementDrafts_AddEntryAsync(first.DraftId, new StatementDraftAddEntryRequest(DateTime.UtcNow.Date, 10.00m, "Manual"), TestContext.Current.CancellationToken);
        Assert.NotNull(added);
        Assert.NotNull(added!.Entries);
        Assert.True(added!.Entries.Any(e => e.Subject == "Manual"));

        // Validate draft
        var val = await api.StatementDrafts_ValidateAsync(first.DraftId, TestContext.Current.CancellationToken);
        Assert.NotNull(val);
        Assert.Equal(first.DraftId, val!.DraftId);

        // Attempt booking (expect warning/error due to missing contact on first entry)
        var book = await api.StatementDrafts_BookAsync(first.DraftId, forceWarnings: false, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(book);
        Assert.False(book!.Success);
        Assert.False(book.HasWarnings);
        Assert.True(book.Validation.Messages.Any(m => m.Code == "ENTRY_NO_CONTACT" || m.Message.Contains("Kein Kontakt")));

        // Assign a contact to the first entry then re-book
        var firstEntryId = detail.Entries.First().Id;
        // Create a real contact to assign
        var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Test Contact",
            Description: "For Statement Draft",
            Type: ContactType.Other,
            CategoryId: null,
            IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
        Assert.NotNull(contact);
        var assign = await api.StatementDrafts_SetEntryContactAsync(first.DraftId, firstEntryId, new StatementDraftSetContactRequest(contact!.Id), TestContext.Current.CancellationToken);
        Assert.NotNull(assign);
        Assert.Equal(contact.Id, assign.ContactId);

        var book2 = await api.StatementDrafts_BookAsync(first.DraftId, forceWarnings: true, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(book2);
        Assert.True(book2!.Success);

        // After successful booking, the draft should be gone
        open = await api.StatementDrafts_ListOpenAsync(0, 3, TestContext.Current.CancellationToken);
        Assert.NotNull(open);
        Assert.Empty(open);
    }

    /// <summary>
    /// Verifies that bulk-deleting all open statement drafts actually removes an uploaded draft from the
    /// open list, so users can clear out unwanted or duplicate uploads in one call instead of one at a time.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_Upload_And_DeleteAll_Works()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // ensure account
        var accounts = await api.GetAccountsAsync(ct: TestContext.Current.CancellationToken);
        Guid accountId;
        string accountIban = "";
        if (accounts.Count == 0)
        {
            var acc = await api.CreateAccountAsync(new AccountCreateRequest(
                Name: "Test Account",
                Type: AccountType.Giro,
                Iban: "DE50700500000007882991",
                BankContactId: null,
                NewBankContactName: "Test Bank",
                SymbolAttachmentId: null,
                SavingsPlanExpectation: SavingsPlanExpectation.Optional,
                SecurityProcessingEnabled: true), TestContext.Current.CancellationToken);
            accountId = acc.Id;
            accountIban = acc.Iban ?? string.Empty;
        }
        else { accountId = accounts[0].Id; accountIban = accounts[0].Iban ?? string.Empty; }

        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{accountIban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Testempfänger;Überweisung;Ihr Einkauf;2.776,45;EUR;-206,44;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "statement2.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var first = upload!.FirstDraft;
        Assert.NotNull(first);

        var open = await api.StatementDrafts_ListOpenAsync(0, 3, TestContext.Current.CancellationToken);
        Assert.NotNull(open);
        Assert.NotEmpty(open);

        var ok = await api.StatementDrafts_DeleteAllAsync(TestContext.Current.CancellationToken);
        Assert.True(ok);

        open = await api.StatementDrafts_ListOpenAsync(0, 3, TestContext.Current.CancellationToken);
        Assert.NotNull(open);
        Assert.Empty(open);
    }

    /// <summary>
    /// Verifies that <see cref="BookingResult.BudgetImpactSummary"/> is populated at the client after booking
    /// a full draft when a matching budget purpose with a rule exists for the booked contact.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_Book_ShouldReturnBudgetImpactSummary_WhenBudgetPurposeExistsForContact()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // Arrange: account
        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Budget Impact Test Account",
            Type: AccountType.Giro,
            Iban: "DE50700500000007882992",
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: false), TestContext.Current.CancellationToken);

        // Arrange: contact used as budget source and statement recipient
        var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Budget Contact",
            Description: null,
            Type: ContactType.Other,
            CategoryId: null,
            IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
        Assert.NotNull(contact);

        // Arrange: budget purpose linked to the contact with a monthly rule
        var today = DateOnly.FromDateTime(DateTime.Today);
        var purpose = await api.Budgets_CreatePurposeAsync(new BudgetPurposeCreateRequest(
            Name: "Budget Impact Test Purpose",
            SourceType: BudgetSourceType.Contact,
            SourceId: contact!.Id,
            Description: null,
            BudgetCategoryId: null), TestContext.Current.CancellationToken);
        Assert.NotNull(purpose);

        await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: purpose.Id,
            BudgetCategoryId: null,
            Amount: 500m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(today.Year, today.Month, 1),
            EndDate: null), TestContext.Current.CancellationToken);

        // Arrange: upload a statement draft with one entry for that contact
        var csvIban = acc.Iban;
        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{csvIban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Budget Contact;Überweisung;Einkauf;2.776,45;EUR;-50,00;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "budget_impact.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        // Assign the contact to the single entry
        var detail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        var entryId = detail!.Entries.First().Id;
        var assign = await api.StatementDrafts_SetEntryContactAsync(draft.DraftId, entryId, new StatementDraftSetContactRequest(contact.Id), TestContext.Current.CancellationToken);
        Assert.NotNull(assign);

        // Act: book the full draft
        var result = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true, ct: TestContext.Current.CancellationToken);

        // Assert: booking succeeded and BudgetImpactSummary is delivered to the client
        Assert.NotNull(result);
        Assert.True(result!.Success);
        Assert.NotNull(result.BudgetImpactSummary);
        Assert.Equal(draft.DraftId, result.BudgetImpactSummary!.DraftId);
        Assert.NotEmpty(result.BudgetImpactSummary.Items);
    }

    /// <summary>
    /// Verifies that budget impact checks respect purpose patterns on matching budget rules.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_Book_ShouldNotReturnImpactItems_WhenPurposePatternDoesNotMatch()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Budget Impact Pattern Test Account",
            Type: AccountType.Giro,
            Iban: "DE50700500000007882995",
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: false), TestContext.Current.CancellationToken);

        var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Pattern Contact",
            Description: null,
            Type: ContactType.Other,
            CategoryId: null,
            IsPaymentIntermediary: false), TestContext.Current.CancellationToken);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var purpose = await api.Budgets_CreatePurposeAsync(new BudgetPurposeCreateRequest(
            Name: "Pattern Purpose",
            SourceType: BudgetSourceType.Contact,
            SourceId: contact!.Id,
            Description: null,
            BudgetCategoryId: null), TestContext.Current.CancellationToken);

        await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: purpose.Id,
            BudgetCategoryId: null,
            Amount: 200m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(today.Year, today.Month, 1),
            EndDate: null,
            PurposePattern: "SM\\d{4}",
            UseRegex: true), TestContext.Current.CancellationToken);

        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{acc.Iban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Pattern Contact;Überweisung;Vertrag XX12;2.776,45;EUR;-50,00;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "budget_impact_pattern.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        var detail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        var entryId = detail!.Entries.First().Id;
        await api.StatementDrafts_SetEntryContactAsync(draft.DraftId, entryId, new StatementDraftSetContactRequest(contact.Id), TestContext.Current.CancellationToken);

        var result = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true, ct: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.True(result!.Success);
        if (result.BudgetImpactSummary != null)
        {
            Assert.Empty(result.BudgetImpactSummary.Items);
        }
    }

    /// <summary>
    /// Verifies that booking returns budget impact items when a regex purpose pattern matches.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_Book_ShouldReturnImpactItems_WhenPurposePatternRegexMatches()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Budget Impact Regex Match Account",
            Type: AccountType.Giro,
            Iban: "DE50700500000007882997",
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: false), TestContext.Current.CancellationToken);

        var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Pattern Contact Regex Match",
            Description: null,
            Type: ContactType.Other,
            CategoryId: null,
            IsPaymentIntermediary: false), TestContext.Current.CancellationToken);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var purpose = await api.Budgets_CreatePurposeAsync(new BudgetPurposeCreateRequest(
            Name: "Pattern Purpose Regex Match",
            SourceType: BudgetSourceType.Contact,
            SourceId: contact!.Id,
            Description: null,
            BudgetCategoryId: null), TestContext.Current.CancellationToken);

        await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: purpose.Id,
            BudgetCategoryId: null,
            Amount: 200m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(today.Year, today.Month, 1),
            EndDate: null,
            PurposePattern: "XX\\d{2}",
            UseRegex: true), TestContext.Current.CancellationToken);

        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{acc.Iban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Pattern Contact Regex Match;Überweisung;Vertrag XX12;2.776,45;EUR;-50,00;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "budget_impact_pattern_regex_match.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        var detail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        var entryId = detail!.Entries.First().Id;
        await api.StatementDrafts_SetEntryContactAsync(draft.DraftId, entryId, new StatementDraftSetContactRequest(contact.Id), TestContext.Current.CancellationToken);

        var result = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true, ct: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.True(result!.Success);
        Assert.NotNull(result.BudgetImpactSummary);
        Assert.NotEmpty(result.BudgetImpactSummary!.Items);
    }

    /// <summary>
    /// Verifies case-insensitive contains purpose pattern matching in statement budget impact checks.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_Book_ShouldReturnImpactItems_WhenPurposePatternContainsMatchesCaseInsensitive()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Budget Impact Contains Match Account",
            Type: AccountType.Giro,
            Iban: "DE50700500000007882998",
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: false), TestContext.Current.CancellationToken);

        var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Pattern Contact Contains Match",
            Description: null,
            Type: ContactType.Other,
            CategoryId: null,
            IsPaymentIntermediary: false), TestContext.Current.CancellationToken);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var purpose = await api.Budgets_CreatePurposeAsync(new BudgetPurposeCreateRequest(
            Name: "Pattern Purpose Contains Match",
            SourceType: BudgetSourceType.Contact,
            SourceId: contact!.Id,
            Description: null,
            BudgetCategoryId: null), TestContext.Current.CancellationToken);

        await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: purpose.Id,
            BudgetCategoryId: null,
            Amount: 200m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(today.Year, today.Month, 1),
            EndDate: null,
            PurposePattern: "vertragsnummer abc123",
            UseRegex: false), TestContext.Current.CancellationToken);

        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{acc.Iban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Pattern Contact Contains Match;Überweisung;Vertragsnummer ABC123;2.776,45;EUR;-50,00;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "budget_impact_pattern_contains_match.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        var detail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        var entryId = detail!.Entries.First().Id;
        await api.StatementDrafts_SetEntryContactAsync(draft.DraftId, entryId, new StatementDraftSetContactRequest(contact.Id), TestContext.Current.CancellationToken);

        var result = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true, ct: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.True(result!.Success);
        Assert.NotNull(result.BudgetImpactSummary);
        Assert.NotEmpty(result.BudgetImpactSummary!.Items);
    }

    /// <summary>
    /// Verifies that <see cref="BookingResult.BudgetImpactSummary"/> is populated at the client when booking
    /// a single entry (partial booking) that has a matching budget purpose for its contact.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_BookEntry_ShouldReturnBudgetImpactSummary_WhenBudgetPurposeExistsForContact()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // Arrange: account
        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Budget Impact Entry Test Account",
            Type: AccountType.Giro,
            Iban: "DE50700500000007882993",
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: false), TestContext.Current.CancellationToken);

        // Arrange: contact
        var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Budget Entry Contact",
            Description: null,
            Type: ContactType.Other,
            CategoryId: null,
            IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
        Assert.NotNull(contact);

        // Arrange: budget purpose + rule
        var today = DateOnly.FromDateTime(DateTime.Today);
        var purpose = await api.Budgets_CreatePurposeAsync(new BudgetPurposeCreateRequest(
            Name: "Budget Entry Test Purpose",
            SourceType: BudgetSourceType.Contact,
            SourceId: contact!.Id,
            Description: null,
            BudgetCategoryId: null), TestContext.Current.CancellationToken);

        await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: purpose.Id,
            BudgetCategoryId: null,
            Amount: 300m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(today.Year, today.Month, 1),
            EndDate: null), TestContext.Current.CancellationToken);

        // Arrange: draft with two entries — only the first will be booked individually
        var csvIban = acc.Iban;
        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{csvIban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;Budget Entry Contact;Überweisung;Einkauf 1;2.776,45;EUR;-30,00;EUR\r\n" +
                  "01.12.2025;01.12.2025;Budget Entry Contact;Überweisung;Einkauf 2;2.826,45;EUR;-20,00;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "budget_entry_impact.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        // Assign the contact to both entries
        var detail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        foreach (var entry in detail!.Entries)
        {
            await api.StatementDrafts_SetEntryContactAsync(draft.DraftId, entry.Id, new StatementDraftSetContactRequest(contact.Id), TestContext.Current.CancellationToken);
        }

        // Act: book only the first entry
        var firstEntryId = detail.Entries.First().Id;
        var result = await api.StatementDrafts_BookEntryAsync(draft.DraftId, firstEntryId, forceWarnings: true, ct: TestContext.Current.CancellationToken);

        // Assert: partial booking succeeded and BudgetImpactSummary is delivered to the client
        Assert.NotNull(result);
        Assert.True(result!.Success);
        Assert.NotNull(result.BudgetImpactSummary);
        Assert.Equal(draft.DraftId, result.BudgetImpactSummary!.DraftId);
        Assert.Equal(firstEntryId, result.BudgetImpactSummary.EntryId);
        Assert.NotEmpty(result.BudgetImpactSummary.Items);
    }

    /// <summary>
    /// Verifies that <see cref="BookingResult.BudgetImpactSummary"/> returns a neutral summary when no
    /// budget purpose exists for the booked contact.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_Book_ShouldReturnNullBudgetImpactSummary_WhenNoBudgetPurposeExists()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // Arrange: account
        var acc = await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "No Budget Account",
            Type: AccountType.Giro,
            Iban: "DE50700500000007882994",
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.Optional,
            SecurityProcessingEnabled: false), TestContext.Current.CancellationToken);

        // Arrange: contact without any budget purpose
        var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "No Budget Contact",
            Description: null,
            Type: ContactType.Other,
            CategoryId: null,
            IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
        Assert.NotNull(contact);

        // Arrange: upload draft
        var csvIban = acc.Iban;
        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{csvIban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;No Budget Contact;Überweisung;Zahlung;2.776,45;EUR;-10,00;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "no_budget.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);

        var detail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        var entryId = detail!.Entries.First().Id;
        await api.StatementDrafts_SetEntryContactAsync(draft.DraftId, entryId, new StatementDraftSetContactRequest(contact!.Id), TestContext.Current.CancellationToken);

        // Act
        var result = await api.StatementDrafts_BookAsync(draft.DraftId, forceWarnings: true, ct: TestContext.Current.CancellationToken);

        // Assert: booking succeeded and returned a neutral budget impact summary
        Assert.NotNull(result);
        Assert.True(result!.Success);
        if (result.BudgetImpactSummary != null)
        {
            Assert.Empty(result.BudgetImpactSummary.Items);
            Assert.Equal(BudgetImpactHintType.Neutral, result.BudgetImpactSummary.HighestSeverity);
        }
    }

    /// <summary>
    /// Exercises the CSV export endpoint end to end: a draft with entries created through the real API is
    /// exported via <c>GET /api/statement-drafts/{id}/export?format=csv</c>, returning 200 with a
    /// <c>text/csv</c> download whose body contains the header row and the entry values.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_ExportCsv_ShouldReturnFileWithEntries()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var api = new FinanceManager.Shared.ApiClient(http);
        await EnsureAuthenticatedAsync(api);

        var draft = await api.StatementDrafts_CreateAsync("export.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
        await api.StatementDrafts_AddEntryAsync(draft!.DraftId, new StatementDraftAddEntryRequest(new DateTime(2026, 1, 5), -42.5m, "Alpha"), TestContext.Current.CancellationToken);
        await api.StatementDrafts_AddEntryAsync(draft.DraftId, new StatementDraftAddEntryRequest(new DateTime(2026, 1, 10), 17m, "Beta"), TestContext.Current.CancellationToken);

        var resp = await http.GetAsync($"/api/statement-drafts/{draft.DraftId}/export?format=csv", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("text/csv", resp.Content.Headers.ContentType!.MediaType);
        var disposition = resp.Content.Headers.ContentDisposition?.ToString()
            ?? (resp.Headers.TryGetValues("Content-Disposition", out var cds) ? string.Join(";", cds) : string.Empty);
        Assert.Contains("StatementDraft_", disposition, StringComparison.Ordinal);
        Assert.Contains(".csv", disposition, StringComparison.Ordinal);
        var body = await resp.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("EntryNumber;BookingDate;ValutaDate;Amount;Currency;Subject", body, StringComparison.Ordinal);
        Assert.Contains("\"Alpha\"", body, StringComparison.Ordinal);
        Assert.Contains("\"Beta\"", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// Exercises the XLSX export endpoint end to end, asserting a 200 response with the spreadsheet content
    /// type and an <c>.xlsx</c> download file name.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_ExportXlsx_ShouldReturnSpreadsheet()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var api = new FinanceManager.Shared.ApiClient(http);
        await EnsureAuthenticatedAsync(api);

        var draft = await api.StatementDrafts_CreateAsync("export.xlsx.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
        await api.StatementDrafts_AddEntryAsync(draft!.DraftId, new StatementDraftAddEntryRequest(new DateTime(2026, 1, 5), -10m, "Alpha"), TestContext.Current.CancellationToken);

        var resp = await http.GetAsync($"/api/statement-drafts/{draft.DraftId}/export?format=xlsx", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", resp.Content.Headers.ContentType!.MediaType);
        var disposition = resp.Content.Headers.ContentDisposition?.ToString()
            ?? (resp.Headers.TryGetValues("Content-Disposition", out var cds) ? string.Join(";", cds) : string.Empty);
        Assert.Contains(".xlsx", disposition, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a draft owned by one user cannot be exported through the API by a different authenticated
    /// user - the endpoint must answer 404 so foreign drafts are indistinguishable from missing ones.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_Export_ShouldReturn404_ForForeignDraft()
    {
        var ownerHttp = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var ownerApi = new FinanceManager.Shared.ApiClient(ownerHttp);
        await EnsureAuthenticatedAsync(ownerApi);
        var draft = await ownerApi.StatementDrafts_CreateAsync("foreign.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(draft);

        var otherHttp = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var otherApi = new FinanceManager.Shared.ApiClient(otherHttp);
        await EnsureAuthenticatedAsync(otherApi);

        var resp = await otherHttp.GetAsync($"/api/statement-drafts/{draft!.DraftId}/export?format=csv", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.NotFound, resp.StatusCode);
    }

    /// <summary>
    /// Full API transport of the candidates contract: when two distinct contacts match the recipient of
    /// an entry ambiguously, the entry detail GET delivers exactly those contacts as
    /// <c>ContactCandidates</c> in the detail DTO, and the entry itself carries no automatic contact.
    /// </summary>
    [Fact]
    public async Task StatementDrafts_GetEntry_IncludesContactCandidates()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Candidates Test Account",
            Type: AccountType.Giro,
            Iban: "DE90700500000007882002",
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.None,
            SecurityProcessingEnabled: false), TestContext.Current.CancellationToken);

        var otto = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Otto", Description: null, Type: ContactType.Organization,
            CategoryId: null, IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
        var westlotto = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Westlotto", Description: null, Type: ContactType.Organization,
            CategoryId: null, IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
        Assert.NotNull(otto);
        Assert.NotNull(westlotto);

        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  "IBAN;DE90700500000007882002\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  "02.12.2025;02.12.2025;otto westlotto zahlung;Überweisung;Einkauf;2.776,45;EUR;-50,00;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "candidates.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);
        var detail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: TestContext.Current.CancellationToken);
        var entry = Assert.Single(detail!.Entries);

        var entryDetail = await api.StatementDrafts_GetEntryAsync(draft.DraftId, entry.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(entryDetail);
        var candidateIds = entryDetail!.ContactCandidates.Select(c => c.ContactId).ToList();
        Assert.Equal(2, candidateIds.Count);
        Assert.Contains(otto!.Id, candidateIds);
        Assert.Contains(westlotto!.Id, candidateIds);
        // Ambiguous: no automatic contact assigned.
        Assert.Null(entryDetail.Entry.ContactId);
        // The distinguishing metadata survives the real JSON transport roundtrip.
        var ottoCandidate = Assert.Single(entryDetail.ContactCandidates, c => c.ContactId == otto.Id);
        Assert.Equal(ContactType.Organization, ottoCandidate.Type);
        Assert.True(ottoCandidate.MatchedByName);
        Assert.False(ottoCandidate.MatchedByAlias);
    }
}
