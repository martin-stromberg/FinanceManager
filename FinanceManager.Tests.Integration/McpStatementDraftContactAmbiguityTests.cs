using FinanceManager.Infrastructure;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Wire-level <c>tools/call</c> acceptance of the contact-ambiguity contract over the real
/// <c>/mcp</c> pipeline: seeded owner-isolated contacts/entries drive the ambiguous and the
/// unique-match cases of <c>fm_statement_draft_analyze</c> and the resolution mode of
/// <c>fm_contacts_suggest</c>, plus the write path of <c>fm_statement_draft_complete</c>
/// whose gap-filled contact must survive a later reclassification (manual provenance).
/// </summary>
public sealed class McpStatementDraftContactAmbiguityTests : McpIntegrationTestBase
{
    /// <summary>Initializes the suite with a dedicated factory where MCP is enabled.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public McpStatementDraftContactAmbiguityTests(TestWebApplicationFactory factory) : base(factory)
    {
    }

    private const string Iban = "DE90700500000007882001";

    /// <summary>
    /// Registers a fresh user, creates an account plus contacts with the given names and uploads
    /// a one-entry statement draft whose recipient matches every contact name as a substring.
    /// </summary>
    /// <param name="recipientName">The recipient text written to the seeded draft entry.</param>
    /// <param name="contactNames">The names of the contacts to create before uploading the draft.</param>
    /// <returns>Username, draft id, entry id and the contact ids in creation order.</returns>
    private async Task<(string Username, Guid DraftId, Guid EntryId, Guid[] ContactIds)> SeedAmbiguousDraftAsync(
        string recipientName, params string[] contactNames)
        => await SeedDraftWithSubjectAsync(recipientName, null, contactNames);

    private async Task<(string Username, Guid DraftId, Guid EntryId, Guid[] ContactIds)> SeedDraftWithSubjectAsync(
        string recipientName, string? subject, params string[] contactNames)
    {
        var api = CreateApiClient();
        var username = $"mcpamb_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));

        await api.CreateAccountAsync(new AccountCreateRequest(
            Name: "Giro Ambiguity",
            Type: AccountType.Giro,
            Iban: Iban,
            BankContactId: null,
            NewBankContactName: "Test Bank",
            SymbolAttachmentId: null,
            SavingsPlanExpectation: SavingsPlanExpectation.None,
            SecurityProcessingEnabled: false), TestContext.Current.CancellationToken);

        var contactIds = new List<Guid>();
        foreach (var name in contactNames)
        {
            var contact = await api.Contacts_CreateAsync(new ContactCreateRequest(
                Name: name,
                Description: null,
                Type: ContactType.Organization,
                CategoryId: null,
                IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
            Assert.NotNull(contact);
            contactIds.Add(contact!.Id);
        }

        var csv = "Umsatzanzeige;Datei erstellt am: 02.12.2025 19:04\r\n\r\n" +
                  $"IBAN;{Iban}\r\n" +
                  "Kontoname;Girokonto\r\nBank;ING\r\nKunde;Admin\r\n" +
                  "Zeitraum;02.11.2025 - 02.12.2025\r\nSaldo;2.776,45;EUR\r\n\r\n" +
                  "Sortierung;Datum absteigend\r\n\r\n\r\n" +
                  "Buchung;Wertstellungsdatum;Auftraggeber/Empfänger;Buchungstext;Verwendungszweck;Saldo;Währung;Betrag;Währung\r\n" +
                  $"02.12.2025;02.12.2025;{recipientName};Überweisung;{subject ?? "Einkauf"};2.776,45;EUR;-50,00;EUR\r\n";
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var upload = await api.StatementDrafts_UploadAsync(ms, "ambiguity.csv", TestContext.Current.CancellationToken);
        Assert.NotNull(upload);
        var draft = upload!.FirstDraft;
        Assert.NotNull(draft);
        var detail = await api.StatementDrafts_GetAsync(draft!.DraftId, ct: TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        var entry = Assert.Single(detail!.Entries);
        return (username, draft.DraftId, entry.Id, contactIds.ToArray());
    }

    private async Task<HttpClient> CreatePatClientAsync(string username, short level, short approvalMode)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level, approvalMode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);
        return client;
    }

    private static JsonElement FirstEntrySuggestions(JsonElement toolResult)
        => toolResult.GetProperty("structuredContent").GetProperty("analysis").GetProperty("entries")[0].GetProperty("suggestions");

    /// <summary>
    /// Captures a fingerprint of the persisted domain state the read-only analyzer/suggest calls must
    /// never mutate: the full entry state plus every contact and alias of the entry owner's isolated
    /// user. Comparing the fingerprint before/after a <c>tools/call</c> is the wire-level proof of the
    /// read-only persistence invariant.
    /// </summary>
    /// <param name="entryId">The identifier of the statement draft entry whose owner state is captured.</param>
    /// <returns>A stable textual fingerprint of the entry, its owner's contacts and their aliases.</returns>
    private async Task<string> CaptureOwnerStateFingerprintAsync(Guid entryId)
    {
        var ct = TestContext.Current.CancellationToken;
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entry = await db.StatementDraftEntries.AsNoTracking().SingleAsync(e => e.Id == entryId, ct);
        var draft = await db.StatementDrafts.AsNoTracking().SingleAsync(d => d.Id == entry.DraftId, ct);
        var contacts = await db.Contacts.AsNoTracking()
            .Where(c => c.OwnerUserId == draft.OwnerUserId)
            .OrderBy(c => c.Id)
            .Select(c => new { c.Id, c.Name, c.Type, c.IsPaymentIntermediary, c.Description, c.CategoryId })
            .ToListAsync(ct);
        var contactIds = contacts.Select(c => c.Id).ToList();
        var aliases = await db.AliasNames.AsNoTracking()
            .Where(a => contactIds.Contains(a.ContactId))
            .OrderBy(a => a.Id)
            .Select(a => new { a.Id, a.ContactId, a.Pattern })
            .ToListAsync(ct);

        var sb = new System.Text.StringBuilder();
        sb.Append($"entry:{entry.ContactId}|{entry.IsContactManual}|{entry.Status}|{entry.IsCostNeutral}|{entry.IsAnnounced}|{entry.PostingType}|{entry.IsPostingTypeManual}|{entry.Amount}|{entry.Subject}|{entry.RecipientName}|{entry.BookingDescription}|{entry.SavingsPlanId}|{entry.SplitDraftId}|{entry.SecurityId}");
        foreach (var c in contacts)
        {
            sb.Append($"|c:{c.Id},{c.Name},{c.Type},{c.IsPaymentIntermediary},{c.Description},{c.CategoryId}");
        }
        foreach (var a in aliases)
        {
            sb.Append($"|a:{a.Id},{a.ContactId},{a.Pattern}");
        }
        return sb.ToString();
    }

    /// <summary>
    /// Ambiguity acceptance: several distinct contacts match the recipient — the analyzer emits one
    /// low-confidence, ambiguous-flagged candidate suggestion per contact, no high-confidence single
    /// suggestion and no <c>new_contact</c>/known-contact suggestion.
    /// </summary>
    [Fact]
    public async Task ToolsCall_StatementDraftAnalyze_AmbiguousMatch_EmitsLowConfidenceCandidates()
    {
        var (username, draftId, entryId, contactIds) = await SeedAmbiguousDraftAsync("otto westlotto zahlung", "Otto", "Westlotto");

        using var client = await CreatePatClientAsync(username, level: 1 /* Assistent */, approvalMode: 0);
        var stateBefore = await CaptureOwnerStateFingerprintAsync(entryId);
        var result = await CallToolAsync(client, "fm_statement_draft_analyze", new { draftId = draftId.ToString() }, id: 1);

        var suggestions = FirstEntrySuggestions(result).EnumerateArray().ToList();
        var contactSuggestions = suggestions.Where(x => x.GetProperty("kind").GetString() == "contact").ToList();
        Assert.Equal(2, contactSuggestions.Count);
        Assert.All(contactSuggestions, x =>
        {
            Assert.Equal("low", x.GetProperty("confidence").GetString());
            Assert.True(x.GetProperty("ambiguous").GetBoolean());
        });
        Assert.Contains(contactSuggestions, x => x.GetProperty("proposedContactId").GetString() == contactIds[0].ToString());
        Assert.Contains(contactSuggestions, x => x.GetProperty("proposedContactId").GetString() == contactIds[1].ToString());
        Assert.DoesNotContain(suggestions, x => x.GetProperty("kind").GetString() == "new_contact");

        // read-only persistence invariant on wire level: nothing in the database may have changed
        Assert.Equal(stateBefore, await CaptureOwnerStateFingerprintAsync(entryId));
    }

    /// <summary>
    /// Unique-match happy path: exactly one distinct contact matches — the analyzer emits a
    /// high-confidence contact suggestion (no ambiguity flag).
    /// </summary>
    [Fact]
    public async Task ToolsCall_StatementDraftAnalyze_UniqueMatch_EmitsHighConfidenceSuggestion()
    {
        // The unique-match suggestion only appears when the entry is still unassigned — so the matching
        // contact is created after the upload classification already ran (otherwise the pipeline would
        // have auto-assigned it and the analyzer would correctly stay silent).
        var (username, draftId, entryId, _) = await SeedAmbiguousDraftAsync("otto versand zahlung");
        var api = CreateApiClient();
        await api.Auth_LoginAsync(new LoginRequest(username, "Secret123", null, null), TestContext.Current.CancellationToken);
        var otto = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Otto", Description: null, Type: ContactType.Organization,
            CategoryId: null, IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
        Assert.NotNull(otto);
        var contactIds = new[] { otto!.Id };

        using var client = await CreatePatClientAsync(username, level: 1 /* Assistent */, approvalMode: 0);
        var stateBefore = await CaptureOwnerStateFingerprintAsync(entryId);
        var result = await CallToolAsync(client, "fm_statement_draft_analyze", new { draftId = draftId.ToString() }, id: 1);

        var suggestions = FirstEntrySuggestions(result).EnumerateArray().ToList();
        var contact = Assert.Single(suggestions.Where(x => x.GetProperty("kind").GetString() == "contact"));
        Assert.Equal("high", contact.GetProperty("confidence").GetString());
        Assert.Equal(contactIds[0].ToString(), contact.GetProperty("proposedContactId").GetString());
        Assert.Equal("nameOrAlias", contact.GetProperty("matchBasis").GetString());
        Assert.False(contact.TryGetProperty("ambiguous", out var amb) && amb.ValueKind == JsonValueKind.True);

        // read-only persistence invariant on wire level
        Assert.Equal(stateBefore, await CaptureOwnerStateFingerprintAsync(entryId));
    }

    /// <summary>
    /// Resolution mode of <c>fm_contacts_suggest</c> over the wire: several distinct matching contacts
    /// produce low-confidence, ambiguous-flagged candidates without any alias or new-contact suggestion.
    /// </summary>
    [Fact]
    public async Task ToolsCall_ContactsSuggest_ResolutionMode_AmbiguousMatch_EmitsCandidates()
    {
        var (username, _, entryId, contactIds) = await SeedAmbiguousDraftAsync("irrelevant recipient", "Otto", "Westlotto");

        using var client = await CreatePatClientAsync(username, level: 1 /* Assistent */, approvalMode: 0);
        var stateBefore = await CaptureOwnerStateFingerprintAsync(entryId);
        var result = await CallToolAsync(client, "fm_contacts_suggest", new { referenceText = "otto westlotto zahlung" }, id: 1);

        var suggestions = result.GetProperty("structuredContent").GetProperty("suggestions").EnumerateArray().ToList();
        Assert.Equal(2, suggestions.Count);
        Assert.All(suggestions, x =>
        {
            Assert.Equal("resolve_contact", x.GetProperty("kind").GetString());
            Assert.Equal("low", x.GetProperty("confidence").GetString());
            Assert.True(x.GetProperty("ambiguous").GetBoolean());
        });
        Assert.Contains(suggestions, x => x.GetProperty("proposedContactId").GetString() == contactIds[0].ToString());
        Assert.Contains(suggestions, x => x.GetProperty("proposedContactId").GetString() == contactIds[1].ToString());

        // read-only persistence invariant on wire level
        Assert.Equal(stateBefore, await CaptureOwnerStateFingerprintAsync(entryId));
    }

    /// <summary>
    /// Protocol-level coverage of the domain edge cases: nested contact names (one name is a substring
    /// of another) and colliding wildcard alias patterns of distinct contacts both produce ambiguity —
    /// never a high-confidence single assignment.
    /// </summary>
    [Fact]
    public async Task ToolsCall_StatementDraftAnalyze_SubstringNameAndWildcardCollision_Handled()
    {
        // Nested names: both contacts match the recipient as substrings.
        var nested = await SeedAmbiguousDraftAsync("otto versand zahlung", "Otto", "Otto Versand");
        using (var client = await CreatePatClientAsync(nested.Username, level: 1 /* Assistent */, approvalMode: 0))
        {
            var stateBefore = await CaptureOwnerStateFingerprintAsync(nested.EntryId);
            var result = await CallToolAsync(client, "fm_statement_draft_analyze", new { draftId = nested.DraftId.ToString() }, id: 1);
            var contactSuggestions = FirstEntrySuggestions(result).EnumerateArray()
                .Where(x => x.GetProperty("kind").GetString() == "contact").ToList();
            Assert.Equal(2, contactSuggestions.Count);
            Assert.All(contactSuggestions, x =>
            {
                Assert.Equal("low", x.GetProperty("confidence").GetString());
                Assert.True(x.GetProperty("ambiguous").GetBoolean());
                Assert.Equal("ambiguousRecipient", x.GetProperty("matchBasis").GetString());
            });
            Assert.Contains(contactSuggestions, x => x.GetProperty("proposedContactId").GetString() == nested.ContactIds[0].ToString());
            Assert.Contains(contactSuggestions, x => x.GetProperty("proposedContactId").GetString() == nested.ContactIds[1].ToString());

            // read-only persistence invariant on wire level
            Assert.Equal(stateBefore, await CaptureOwnerStateFingerprintAsync(nested.EntryId));
        }

        // Wildcard collision: neither contact name matches, but both owners' alias patterns match
        // the same recipient text — still ambiguity across distinct contacts.
        var wildcard = await SeedAmbiguousDraftAsync("beliebige zahlung an aliasinhaber", "Alpha", "Beta");
        var ownerApi = CreateApiClient();
        await ownerApi.Auth_LoginAsync(new LoginRequest(wildcard.Username, "Secret123", null, null), TestContext.Current.CancellationToken);
        Assert.True(await ownerApi.Contacts_AddAliasAsync(wildcard.ContactIds[0], new AliasCreateRequest("*zahlung*"), TestContext.Current.CancellationToken));
        Assert.True(await ownerApi.Contacts_AddAliasAsync(wildcard.ContactIds[1], new AliasCreateRequest("*aliasinhaber*"), TestContext.Current.CancellationToken));

        using (var client = await CreatePatClientAsync(wildcard.Username, level: 1 /* Assistent */, approvalMode: 0))
        {
            var stateBefore = await CaptureOwnerStateFingerprintAsync(wildcard.EntryId);
            var result = await CallToolAsync(client, "fm_statement_draft_analyze", new { draftId = wildcard.DraftId.ToString() }, id: 2);
            var contactSuggestions = FirstEntrySuggestions(result).EnumerateArray()
                .Where(x => x.GetProperty("kind").GetString() == "contact").ToList();
            Assert.Equal(2, contactSuggestions.Count);
            Assert.All(contactSuggestions, x =>
            {
                Assert.Equal("low", x.GetProperty("confidence").GetString());
                Assert.True(x.GetProperty("ambiguous").GetBoolean());
            });
            Assert.Contains(contactSuggestions, x => x.GetProperty("proposedContactId").GetString() == wildcard.ContactIds[0].ToString());
            Assert.Contains(contactSuggestions, x => x.GetProperty("proposedContactId").GetString() == wildcard.ContactIds[1].ToString());

            // read-only persistence invariant on wire level
            Assert.Equal(stateBefore, await CaptureOwnerStateFingerprintAsync(wildcard.EntryId));
        }
    }

    /// <summary>
    /// Pipeline parity of the payment-subject mode over the wire: an umlaut-bearing subject is not
    /// umlaut-normalized. An ASCII-transliterated contact name therefore does not match by name; an
    /// exactly matching umlaut-bearing alias still resolves the end contact.
    /// </summary>
    [Fact]
    public async Task ToolsCall_StatementDraftAnalyze_UmlautSubject_UsesPipelineParity()
    {
        // Upload before the contacts exist so the entry remains unassigned and the analyzer can predict it.
        var (username, draftId, entryId, _) = await SeedDraftWithSubjectAsync("zyxpay zahlung", "Müller GmbH");
        var api = CreateApiClient();
        await api.Auth_LoginAsync(new LoginRequest(username, "Secret123", null, null), TestContext.Current.CancellationToken);
        var intermediary = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "ZyxPay", Description: null, Type: ContactType.Organization,
            CategoryId: null, IsPaymentIntermediary: true), TestContext.Current.CancellationToken);
        var endContact = await api.Contacts_CreateAsync(new ContactCreateRequest(
            Name: "Mueller GmbH", Description: null, Type: ContactType.Organization,
            CategoryId: null, IsPaymentIntermediary: false), TestContext.Current.CancellationToken);
        Assert.NotNull(intermediary);
        Assert.NotNull(endContact);

        using var client = await CreatePatClientAsync(username, level: 1 /* Assistent */, approvalMode: 0);
        var stateBeforeFirst = await CaptureOwnerStateFingerprintAsync(entryId);
        var withoutAlias = await CallToolAsync(client, "fm_statement_draft_analyze", new { draftId = draftId.ToString() }, id: 1);
        var suggestionsWithoutAlias = FirstEntrySuggestions(withoutAlias).EnumerateArray()
            .Where(x => x.GetProperty("kind").GetString() == "contact").ToList();
        Assert.DoesNotContain(suggestionsWithoutAlias, x => x.GetProperty("proposedContactId").GetString() == endContact!.Id.ToString());
        var fallback = Assert.Single(suggestionsWithoutAlias);
        Assert.Equal(intermediary!.Id.ToString(), fallback.GetProperty("proposedContactId").GetString());
        Assert.Equal("paymentIntermediaryFallback", fallback.GetProperty("matchBasis").GetString());
        // read-only persistence invariant on wire level
        Assert.Equal(stateBeforeFirst, await CaptureOwnerStateFingerprintAsync(entryId));

        Assert.True(await api.Contacts_AddAliasAsync(endContact.Id, new AliasCreateRequest("Müller GmbH"), TestContext.Current.CancellationToken));
        var stateBeforeSecond = await CaptureOwnerStateFingerprintAsync(entryId);
        var withAlias = await CallToolAsync(client, "fm_statement_draft_analyze", new { draftId = draftId.ToString() }, id: 2);
        var endContactSuggestion = Assert.Single(FirstEntrySuggestions(withAlias).EnumerateArray()
            .Where(x => x.GetProperty("kind").GetString() == "contact"));
        Assert.Equal(endContact.Id.ToString(), endContactSuggestion.GetProperty("proposedContactId").GetString());
        Assert.Equal("paymentIntermediarySubject", endContactSuggestion.GetProperty("matchBasis").GetString());
        Assert.Equal("high", endContactSuggestion.GetProperty("confidence").GetString());
        // read-only persistence invariant on wire level
        Assert.Equal(stateBeforeSecond, await CaptureOwnerStateFingerprintAsync(entryId));
    }

    /// <summary>
    /// Write path: a contact gap filled through <c>fm_statement_draft_complete</c> counts as an explicit
    /// (manual) assignment — a later reclassification must not remove contact or accounting status.
    /// </summary>
    [Fact]
    public async Task ToolsCall_StatementDraftComplete_FillsContact_MarksManualAndSurvivesReclassification()
    {
        var (username, draftId, entryId, contactIds) = await SeedAmbiguousDraftAsync("otto westlotto zahlung", "Otto", "Westlotto");

        using var client = await CreatePatClientAsync(username, level: 3 /* Buchhalter */, approvalMode: 1 /* PreApproved */);
        var result = await CallToolAsync(client, "fm_statement_draft_complete", new
        {
            draftId = draftId.ToString(),
            entries = new[]
            {
                new { entryId = entryId.ToString(), contactId = contactIds[0].ToString() }
            }
        }, id: 1);
        var applied = result.GetProperty("structuredContent");
        Assert.False(applied.GetProperty("dryRun").GetBoolean());
        Assert.True(applied.GetProperty("result").GetProperty("appliedFieldCount").GetInt32() >= 1);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var persisted = await db.StatementDraftEntries.AsNoTracking().SingleAsync(e => e.Id == entryId, TestContext.Current.CancellationToken);
            Assert.True(persisted.IsContactManual);
        }

        // Reclassify the draft through the owner API — the manual contact must survive.
        var ownerClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var api = new FinanceManager.Shared.ApiClient(ownerClient);
        await api.Auth_LoginAsync(new LoginRequest(username, "Secret123", null, null), TestContext.Current.CancellationToken);
        await api.StatementDrafts_ClassifyAsync(draftId, ct: TestContext.Current.CancellationToken);

        var detail = await api.StatementDrafts_GetEntryAsync(draftId, entryId, TestContext.Current.CancellationToken);
        Assert.NotNull(detail);
        Assert.Equal(contactIds[0], detail!.Entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, detail.Entry.Status);
    }
}
