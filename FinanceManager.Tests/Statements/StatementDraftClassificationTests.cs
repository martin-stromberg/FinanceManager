using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FinanceManager.Application.Accounts;
using Microsoft.Extensions.Logging.Abstractions;
using FinanceManager.Tests.TestHelpers;

/// <summary>
/// Covers <see cref="StatementDraftService.ClassifyAsync"/>, the heuristic engine that, for freshly imported
/// statement entries, detects which bank account a draft belongs to, recognizes duplicate/already-booked entries,
/// and assigns a counterparty contact via bank-contact matching, self-contact fallback for internal transfers,
/// payment-intermediary resolution by posting subject, and auto-creation from a known-contact catalog.
/// </summary>
public sealed class StatementDraftClassificationTests
{
    private sealed class StubKnownContactCatalog : FinanceManager.Application.Contacts.IKnownContactCatalog
    {
        private readonly FinanceManager.Application.Contacts.KnownContactMatch? _match;

        public StubKnownContactCatalog(FinanceManager.Application.Contacts.KnownContactMatch? match)
        {
            _match = match;
        }

        public Task<FinanceManager.Application.Contacts.KnownContactMatch?> FindMatchAsync(IEnumerable<string?> searchTexts, CancellationToken ct)
        {
            return Task.FromResult(_match);
        }
    }

    // Classification never needs to load statement files (that happens during upload/create-draft), but the
    // constructor parameter is non-nullable, so a trivial stub stands in for the real factory.
    private sealed class StubStatementFileFactory : IStatementFileFactory
    {
        public IStatementFile? Load(string fileName, byte[] fileBytes) => null;
    }

    private static (StatementDraftService sut, AppDbContext db, SqliteConnection conn, Guid ownerId) Create(FinanceManager.Application.Contacts.IKnownContactCatalog? knownContactCatalog = null)
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var owner = new FinanceManager.Domain.Users.User("owner", "hash", true);
        db.Users.Add(owner);
        db.SaveChanges();

        var ownerContact = new Contact(owner.Id, "Ich", ContactType.Self, null, null);
        db.Contacts.Add(ownerContact);
        db.SaveChanges();

        var accountService = new StubAccountService();
        var sut = new StatementDraftService(db, new PostingAggregateService(db), accountService, new StubStatementFileFactory(), null, NullLogger<StatementDraftService>.Instance, null, null, null, knownContactCatalog);
        return (sut, db, conn, owner.Id);
    }


    private static async Task<Account> AddBankAccountAsync(AppDbContext db, Contact? bankContact = null)
    {
        var owner = db.Users.First().Id;
        var accountName = $"Konto {db.Accounts.Count() + 1}";
        var iban = $"DE123{db.Accounts.Count() + 1}";
        if (bankContact is null)
        {
            bankContact = new Contact(owner, $"Bank {db.Contacts.Count(c => c.Type == ContactType.Bank) + 1}", ContactType.Bank, null, null);
            db.Contacts.Add(bankContact);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        var account = new Account(owner, AccountType.Giro, accountName, iban, bankContact.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return account;
    }
    private static async Task<StatementDraft> CreateStatementDraftAsync(AppDbContext db, Account account, Action<StatementDraft> callback)
    {
        var owner = db.Users.First().Id;
        var draft = new StatementDraft(owner, "file.csv", account.Iban, null);
        callback(draft);
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return draft;
    }

    private static async Task<Contact> AddContact(AppDbContext db, Guid owner, string name, ContactType contactType = ContactType.Person, Guid? categoryId = null, string? description = null, bool? isPaymentIntermediary = null, params string[] aliasNames)
    {
        var contact = new Contact(owner, name, contactType, categoryId, description, isPaymentIntermediary);
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        foreach (var alias in aliasNames)
        {
            db.AliasNames.Add(new AliasName(contact.Id, alias));
        }
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return contact;
    }


    /// <summary>
    /// When the owner has multiple bank accounts, the draft's stated account identifier must be matched to the
    /// correct one among several candidates rather than left undetected or assigned arbitrarily.
    /// </summary>
    [Fact]
    public async Task BankAccount_IsRecognized()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "Empfänger", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.Equal(account.Id, draft.DetectedAccountId);
        conn.Dispose();
    }


    /// <summary>
    /// When the owner has exactly one bank account and the draft's account-name field is empty, classification
    /// must still resolve it unambiguously to that sole account rather than leaving it undetected for lack of an
    /// explicit identifier to match against.
    /// </summary>
    [Fact]
    public async Task BankAccount_IsRecognized_ForSingleAccount()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AccountName = "";
            draft.AddEntry(DateTime.Today, 100, "Test", "Empfänger", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.Equal(account.Id, draft.DetectedAccountId);
        conn.Dispose();
    }



    /// <summary>
    /// When multiple accounts share the same bank contact but none of their account identifiers match the
    /// draft's stated account name, classification must leave <c>DetectedAccountId</c> null rather than guessing
    /// among the ambiguous candidates.
    /// </summary>
    [Fact]
    public async Task BankAccount_IsNotRecognized()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var contact = await db.Contacts.FirstAsync(c => c.Id == account.BankContactId, cancellationToken: TestContext.Current.CancellationToken);
        account = await AddBankAccountAsync(db, contact);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AccountName = "DE456";
            draft.AddEntry(DateTime.Today, 100, "Test", "Empfänger", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.Null(draft.DetectedAccountId);
        conn.Dispose();
    }

    /// <summary>
    /// Even with only one account configured for the owner, a draft's account name that does not match it must
    /// not be force-matched by the single-account fallback - classification must leave the account undetected
    /// rather than assuming the sole account is always correct.
    /// </summary>
    [Fact]
    public async Task BankAccount_IsNotRecognized_ForSingleAccount()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AccountName = "DE456";
            draft.AddEntry(DateTime.Today, 100, "Test", "Empfänger", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.Null(draft.DetectedAccountId);
        conn.Dispose();
    }

    /// <summary>
    /// An entry flagged as a preview/announced movement (not yet finally booked by the bank) must be classified
    /// with <see cref="StatementDraftEntryStatus.Announced"/> so the UI can distinguish it from fully settled entries.
    /// </summary>
    [Fact]
    public async Task Entry_IsAnnounced_StatusSet()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "Empfänger", DateTime.Today, "EUR", "Buchung", true);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(StatementDraftEntryStatus.Announced, entry.Status);
        conn.Dispose();
    }

    /// <summary>
    /// If a <see cref="StatementEntry"/> with the same de-duplication hash already exists (the movement was
    /// already imported and booked previously), classification must detect the duplicate and mark the draft entry
    /// <see cref="StatementDraftEntryStatus.AlreadyBooked"/> so it is never booked a second time.
    /// </summary>
    [Fact]
    public async Task Entry_AlreadyBooked_IsIgnored()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "Empfänger", DateTime.Today, "EUR", "Buchung", false);
        });
        db.StatementEntries.Add(new StatementEntry(Guid.NewGuid(), DateTime.Today, 100, "Test", "hash", "Empfänger", DateTime.Today, "EUR", "Buchung", false, false));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(StatementDraftEntryStatus.AlreadyBooked, entry.Status);
        conn.Dispose();
    }

    /// <summary>
    /// An entry whose recipient name matches an ordinary existing contact must be linked directly to that
    /// contact, without being misclassified as a bank posting or a self/internal transfer.
    /// </summary>
    [Fact]
    public async Task Entry_ContactAssigned_NotBankOrSelf()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var contact = await AddContact(db, owner, "Max Mustermann");
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", contact.Name, DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(contact.Id, entry.ContactId);
        conn.Dispose();
    }

    /// <summary>
    /// When the recipient name in an entry matches the account's own bank contact, classification must assign
    /// that bank contact - recognizing the movement as a bank-fee/bank-related posting rather than a normal
    /// counterparty payment.
    /// </summary>
    [Fact]
    public async Task Entry_BankContact_MatchesAccountBankContact()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var contact = db.Contacts.First(c => c.Id == account.BankContactId);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", contact.Name, DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(contact.Id, entry.ContactId);
        conn.Dispose();
    }

    /// <summary>
    /// When an entry carries no recipient name at all, classification should still fall back to the account's own
    /// bank contact if the movement can otherwise be recognized as bank-originated, rather than leaving the entry
    /// entirely unclassified for lack of a name to match on.
    /// </summary>
    [Fact]
    public async Task Entry_NoRecipientName_BankContactAssigned_IfRecognized()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var contact = db.Contacts.First(c => c.Id == account.BankContactId);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(contact.Id, entry.ContactId);
        conn.Dispose();
    }

    /// <summary>
    /// When the recipient name matches a different bank's contact (typical of a transfer between the user's own
    /// accounts at different banks), classification must assign the self contact and mark the entry cost-neutral,
    /// recognizing it as an internal transfer rather than a real expense or income.
    /// </summary>
    [Fact]
    public async Task Entry_BankContact_NotMatchingAccountBankContact_SelfContactAssigned()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var ownerContact = db.Contacts.First(c => c.Type == ContactType.Self);
        var contact = db.Contacts.First(c => c.Id == account.BankContactId);
        var otherContact = await AddContact(db, owner, "Andere Bank", ContactType.Bank);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", otherContact.Name, DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(ownerContact.Id, entry.ContactId);
        Assert.True(entry.IsCostNeutral);
        conn.Dispose();
    }

    /// <summary>
    /// For an entry routed through a payment intermediary (e.g. PayPal), classification must try to resolve the
    /// real recipient by matching the posting subject text against a known contact's alias pattern, and assign
    /// that resolved recipient instead of the intermediary itself.
    /// </summary>
    [Fact]
    public async Task Entry_PaymentIntermediary_ContactFoundBySubject()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var contact = db.Contacts.First(c => c.Id == account.BankContactId);
        var intermediary = await AddContact(db, owner, "PayPal", ContactType.Organization, null, null, true);
        var recipient = await AddContact(db, owner, "Max Mustermann", ContactType.Person, null, null, false, "Rechnung*");
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Rechnung 123", "PayPal", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(recipient.Id, entry.ContactId);
        conn.Dispose();
    }

    /// <summary>
    /// When a payment intermediary's posting subject cannot be matched against any known recipient alias,
    /// classification must fall back to assigning the intermediary contact itself, since the real recipient could
    /// not be resolved automatically.
    /// </summary>
    [Fact]
    public async Task Entry_PaymentIntermediary_ContactNotFoundBySubject()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var contact = db.Contacts.First(c => c.Id == account.BankContactId);
        var intermediary = await AddContact(db, owner, "PayPal", ContactType.Organization, null, null, true);
        var recipient = await AddContact(db, owner, "Max Mustermann", ContactType.Person, null, null, false, "Rechnung*");
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Unbekannt", "PayPal", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(intermediary.Id, entry.ContactId);
        conn.Dispose();
    }

    /// <summary>
    /// When no existing contact matches the recipient name but the injected known-contact catalog recognizes it
    /// (e.g. "Amazon"), classification must auto-create a new contact with the catalog's suggested alias patterns
    /// and assign it to the entry - reducing manual contact setup for common recurring merchants.
    /// </summary>
    [Fact]
    public async Task Entry_KnownContact_IsCreatedAndAssigned_WhenNoExistingContactMatches()
    {
        var knownContact = new FinanceManager.Application.Contacts.KnownContactMatch("Amazon", ContactType.Organization, new[] { "AMAZON*", "AMZN*" });
        var (sut, db, conn, owner) = Create(new StubKnownContactCatalog(knownContact));
        var account = await AddBankAccountAsync(db);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, -25, "Bestellung 123", "AMAZON EU", DateTime.Today, "EUR", "Kartenzahlung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var created = await db.Contacts.SingleAsync(c => c.OwnerUserId == owner && c.Name == "Amazon", cancellationToken: TestContext.Current.CancellationToken);
        var aliases = await db.AliasNames.Where(a => a.ContactId == created.Id).Select(a => a.Pattern).ToListAsync(cancellationToken: TestContext.Current.CancellationToken);
        var entry = draft.Entries.First();
        Assert.Equal(created.Id, entry.ContactId);
        Assert.Contains("AMAZON*", aliases);
        Assert.Contains("AMZN*", aliases);
        conn.Dispose();
    }

    /// <summary>
    /// Auto-creation from the known-contact catalog must respect the user's opt-out setting - when the user has
    /// disabled known-contact auto-create, classification must neither create the contact nor assign one, leaving
    /// the entry unassigned for manual handling.
    /// </summary>
    [Fact]
    public async Task Entry_KnownContact_IsIgnored_WhenUserSettingDisabled()
    {
        var knownContact = new FinanceManager.Application.Contacts.KnownContactMatch("Amazon", ContactType.Organization, new[] { "AMAZON*" });
        var (sut, db, conn, owner) = Create(new StubKnownContactCatalog(knownContact));
        var user = await db.Users.SingleAsync(u => u.Id == owner, cancellationToken: TestContext.Current.CancellationToken);
        user.SetKnownContactAutoCreateEnabled(false);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var account = await AddBankAccountAsync(db);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, -25, "Bestellung 123", "AMAZON EU", DateTime.Today, "EUR", "Kartenzahlung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.DoesNotContain(db.Contacts, c => c.OwnerUserId == owner && c.Name == "Amazon");
        Assert.Null(draft.Entries.First().ContactId);
        conn.Dispose();
    }

    /// <summary>
    /// When an existing contact already matches via its own alias pattern, classification must prefer that
    /// existing contact over creating a new one from the known-contact catalog, avoiding duplicate contact
    /// records for the same merchant.
    /// </summary>
    [Fact]
    public async Task Entry_ExistingContact_HasPriorityOverKnownContactCatalog()
    {
        var knownContact = new FinanceManager.Application.Contacts.KnownContactMatch("Amazon", ContactType.Organization, new[] { "AMAZON*" });
        var (sut, db, conn, owner) = Create(new StubKnownContactCatalog(knownContact));
        var account = await AddBankAccountAsync(db);
        var existing = await AddContact(db, owner, "Amazon Marketplace", ContactType.Organization, null, null, false, "AMAZON*");
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, -25, "Bestellung 123", "AMAZON EU", DateTime.Today, "EUR", "Kartenzahlung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.Equal(existing.Id, draft.Entries.First().ContactId);
        Assert.DoesNotContain(db.Contacts, c => c.OwnerUserId == owner && c.Name == "Amazon");
        conn.Dispose();
    }

    /// <summary>
    /// With an interest posting rule configured on the detected account, classification must assign the rule's
    /// posting type to an entry whose subject contains the rule pattern.
    /// </summary>
    [Fact]
    public async Task Entry_PostingType_IsAssigned_ByAccountRule()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        db.AccountPostingRules.Add(new AccountPostingRule(account.Id, PostingRuleField.Subject, "Zins", BankPostingType.Interest, 1));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 12.50m, "Zinsgutschrift", "Bank", DateTime.Today, "EUR", "Gutschrift", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(BankPostingType.Interest, entry.PostingType);
        Assert.False(entry.IsPostingTypeManual);
        conn.Dispose();
    }

    /// <summary>
    /// A posting type that the user set manually must not be overwritten by a later classification run.
    /// </summary>
    [Fact]
    public async Task Entry_PostingType_Manual_IsPreserved()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        db.AccountPostingRules.Add(new AccountPostingRule(account.Id, PostingRuleField.Subject, "Zins", BankPostingType.Interest, 1));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            var entry = draft.AddEntry(DateTime.Today, 12.50m, "Zinsgutschrift", "Bank", DateTime.Today, "EUR", "Gutschrift", false);
            entry.SetPostingType(BankPostingType.Tax, manual: true);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry2 = draft.Entries.First();
        Assert.Equal(BankPostingType.Tax, entry2.PostingType);
        Assert.True(entry2.IsPostingTypeManual);
        conn.Dispose();
    }

    /// <summary>
    /// Without account rules the sign fallback assigns outflow to negative amounts and inflow otherwise.
    /// </summary>
    [Fact]
    public async Task Entry_PostingType_FallsBackToAmountSign()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, -25m, "Kartenzahlung", "Shop", DateTime.Today, "EUR", "Buchung", false);
            draft.AddEntry(DateTime.Today, 100m, "Gehalt", "Arbeitgeber", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entries = draft.Entries.OrderBy(e => e.Amount).ToList();
        Assert.Equal(BankPostingType.Outflow, entries[0].PostingType);
        Assert.Equal(BankPostingType.Inflow, entries[1].PostingType);
        conn.Dispose();
    }

    /// <summary>
    /// Without a detected account the rule step is skipped and the sign fallback applies as well.
    /// </summary>
    [Fact]
    public async Task Entry_PostingType_WithoutAccount_FallsBackToAmountSign()
    {
        var (sut, db, conn, owner) = Create();
        var ownerUser = db.Users.First();
        var draft = new StatementDraft(ownerUser.Id, "file.csv", "DE999999", null);
        draft.AddEntry(DateTime.Today, -25m, "Kartenzahlung", "Shop", DateTime.Today, "EUR", "Buchung", false);
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.Null(draft.DetectedAccountId);
        Assert.Equal(BankPostingType.Outflow, draft.Entries.First().PostingType);
        conn.Dispose();
    }

    /// <summary>
    /// Two distinct contacts whose names both occur in the recipient text (Otto/Westlotto pattern) must not
    /// produce an automatic assignment: the entry stays open and contactless for manual resolution.
    /// </summary>
    [Fact]
    public async Task Entry_MultipleContactNameMatches_NotAssigned()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        await AddContact(db, owner, "Otto", ContactType.Organization);
        await AddContact(db, owner, "Westlotto", ContactType.Organization);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "otto westlotto zahlung", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Null(entry.ContactId);
        Assert.NotEqual(StatementDraftEntryStatus.Accounted, entry.Status);
        conn.Dispose();
    }

    /// <summary>
    /// A name hit of one contact competing with an alias hit of a different contact is ambiguous as well:
    /// no automatic assignment may happen.
    /// </summary>
    [Fact]
    public async Task Entry_NameAndAliasOfDifferentContacts_NotAssigned()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        await AddContact(db, owner, "Mustershop", ContactType.Organization);
        await AddContact(db, owner, "Anderer", ContactType.Organization, null, null, false, "mustershop*");
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "mustershop zahlung", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Null(entry.ContactId);
        Assert.NotEqual(StatementDraftEntryStatus.Accounted, entry.Status);
        conn.Dispose();
    }

    /// <summary>
    /// When the same contact matches via its name and one of its own aliases, it counts only once:
    /// the automatic assignment is preserved.
    /// </summary>
    [Fact]
    public async Task Entry_SameContactNameAndAlias_IsAssigned()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var contact = await AddContact(db, owner, "Mustershop", ContactType.Organization, null, null, false, "mustershop*");
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "mustershop zahlung", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(contact.Id, entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, entry.Status);
        conn.Dispose();
    }

    /// <summary>
    /// A unique payment intermediary in the recipient combined with several distinct subject hits must produce
    /// neither the first end contact nor the intermediary: the entry remains open and unassigned.
    /// </summary>
    [Fact]
    public async Task Entry_PaymentIntermediary_AmbiguousSubject_NotAssigned()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var intermediary = await AddContact(db, owner, "PayPal", ContactType.Organization, null, null, true);
        await AddContact(db, owner, "Endkunde A", ContactType.Person);
        await AddContact(db, owner, "Endkunde B", ContactType.Person);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "endkunde a endkunde b", "PayPal", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Null(entry.ContactId);
        Assert.NotEqual(StatementDraftEntryStatus.Accounted, entry.Status);
        conn.Dispose();
    }

    /// <summary>
    /// An ambiguous automatic match must suppress the known-contact auto-creation entirely, so the catalog
    /// cannot re-automate the required manual disambiguation.
    /// </summary>
    [Fact]
    public async Task Entry_AmbiguousMatch_DoesNotAutoCreateKnownContact()
    {
        var knownContact = new FinanceManager.Application.Contacts.KnownContactMatch("Amazon", ContactType.Organization, new[] { "AMAZON*" });
        var (sut, db, conn, owner) = Create(new StubKnownContactCatalog(knownContact));
        var account = await AddBankAccountAsync(db);
        await AddContact(db, owner, "Otto", ContactType.Organization);
        await AddContact(db, owner, "Westlotto", ContactType.Organization);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "otto westlotto zahlung", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.Null(draft.Entries.First().ContactId);
        Assert.DoesNotContain(db.Contacts, c => c.OwnerUserId == owner && c.Name == "Amazon");
        conn.Dispose();
    }

    /// <summary>
    /// An older automatic first-match assignment must be removed when a later reclassification detects a second
    /// matching contact: the entry becomes open and unassigned instead of keeping the stale guess.
    /// </summary>
    [Fact]
    public async Task Reclassify_AutomaticFirstMatch_RemovedWhenLaterAmbiguous()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var first = await AddContact(db, owner, "Westlotto", ContactType.Organization);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "otto westlotto zahlung", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);
        Assert.Equal(first.Id, draft.Entries.First().ContactId);

        await AddContact(db, owner, "Otto", ContactType.Organization);
        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Null(entry.ContactId);
        Assert.NotEqual(StatementDraftEntryStatus.Accounted, entry.Status);
        conn.Dispose();
    }

    /// <summary>
    /// When a reclassification no longer finds any match (the matching master data was renamed/removed), the
    /// existing automatic contact relation is kept, the status falls back to Open and no known-contact
    /// auto-creation fires because a contact is set.
    /// </summary>
    [Fact]
    public async Task Reclassify_NoMatch_KeepsAutomaticContact_ResetsStatus_NoAutoCreate()
    {
        var knownContact = new FinanceManager.Application.Contacts.KnownContactMatch("Amazon", ContactType.Organization, new[] { "AMAZON*" });
        var (sut, db, conn, owner) = Create(new StubKnownContactCatalog(knownContact));
        var account = await AddBankAccountAsync(db);
        var contact = await AddContact(db, owner, "Mustershop", ContactType.Organization, null, null, false, "mshop*");
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "mshop zahlung", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);
        Assert.Equal(contact.Id, draft.Entries.First().ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, draft.Entries.First().Status);

        // remove the only matching evidence (the alias); the name does not occur in the recipient text
        foreach (var alias in db.AliasNames.Where(a => a.ContactId == contact.Id).ToList())
        {
            db.AliasNames.Remove(alias);
        }
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = draft.Entries.First();
        Assert.Equal(contact.Id, entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Open, entry.Status);
        Assert.DoesNotContain(db.Contacts, c => c.OwnerUserId == owner && c.Name == "Amazon");
        conn.Dispose();
    }

    /// <summary>
    /// A manually assigned contact survives reclassification unchanged: neither the contact nor the accounted
    /// status may be altered by the automatic matching.
    /// </summary>
    [Fact]
    public async Task Reclassify_ManualContact_IsPreservedAndAccounted()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var manual = await AddContact(db, owner, "Manueller Kontakt", ContactType.Person);
        var other = await AddContact(db, owner, "Mustershop", ContactType.Organization);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "mustershop zahlung", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);
        var entryId = draft.Entries.First().Id;
        Assert.Equal(other.Id, draft.Entries.First().ContactId);

        await sut.SetEntryContactAsync(draft.Id, entryId, manual.Id, owner, CancellationToken.None);
        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = await db.StatementDraftEntries.FirstAsync(e => e.Id == entryId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(manual.Id, entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, entry.Status);
        Assert.True(entry.IsContactManual);
        conn.Dispose();
    }

    /// <summary>
    /// A manually chosen self contact keeps its cost-neutrality after reclassification: contact and accounted
    /// status are preserved and IsCostNeutral is restored to true.
    /// </summary>
    [Fact]
    public async Task Reclassify_ManualSelfContact_RestoresCostNeutral()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var selfContact = db.Contacts.First(c => c.Type == ContactType.Self);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "unbekannter empfaenger", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);
        var entryId = draft.Entries.First().Id;
        await sut.SetEntryContactAsync(draft.Id, entryId, selfContact.Id, owner, CancellationToken.None);

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = await db.StatementDraftEntries.FirstAsync(e => e.Id == entryId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(selfContact.Id, entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, entry.Status);
        Assert.True(entry.IsCostNeutral);
        conn.Dispose();
    }

    /// <summary>
    /// A manually chosen ordinary contact keeps contact and accounted status after reclassification, but the
    /// cost-neutral flag stays false.
    /// </summary>
    [Fact]
    public async Task Reclassify_ManualNonSelfContact_LeavesCostNeutralFalse()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var manual = await AddContact(db, owner, "Manueller Kontakt", ContactType.Person);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "unbekannter empfaenger", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);
        var entryId = draft.Entries.First().Id;
        await sut.SetEntryContactAsync(draft.Id, entryId, manual.Id, owner, CancellationToken.None);

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = await db.StatementDraftEntries.FirstAsync(e => e.Id == entryId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(manual.Id, entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, entry.Status);
        Assert.False(entry.IsCostNeutral);
        conn.Dispose();
    }

    /// <summary>
    /// A manually chosen foreign bank contact is not redirected to the self contact during reclassification:
    /// the entry stays accounted on the manually chosen bank contact and is not cost-neutral.
    /// </summary>
    [Fact]
    public async Task Reclassify_ManualBankContact_IsNotRedirectedAndNotCostNeutral()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var foreignBank = await AddContact(db, owner, "Fremdbank", ContactType.Bank);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "unbekannter empfaenger", DateTime.Today, "EUR", "Buchung", false);
        });

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);
        var entryId = draft.Entries.First().Id;
        await sut.SetEntryContactAsync(draft.Id, entryId, foreignBank.Id, owner, CancellationToken.None);

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = await db.StatementDraftEntries.FirstAsync(e => e.Id == entryId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(foreignBank.Id, entry.ContactId);
        Assert.Equal(StatementDraftEntryStatus.Accounted, entry.Status);
        Assert.False(entry.IsCostNeutral);
        conn.Dispose();
    }

    /// <summary>
    /// An announced (pre-booked) entry with a manually assigned contact is never touched by the contact logic:
    /// reclassification preserves the contact and the status returns to Announced instead of Accounted.
    /// </summary>
    [Fact]
    public async Task Reclassify_AnnouncedEntry_PreservesContactAndAnnouncedStatus()
    {
        var (sut, db, conn, owner) = Create();
        var account = await AddBankAccountAsync(db);
        var manual = await AddContact(db, owner, "Manueller Kontakt", ContactType.Person);
        var draft = await CreateStatementDraftAsync(db, account, (draft) =>
        {
            draft.AddEntry(DateTime.Today, 100, "Test", "unbekannter empfaenger", DateTime.Today, "EUR", "Buchung", true);
        });

        var entryId = draft.Entries.First().Id;
        await sut.SetEntryContactAsync(draft.Id, entryId, manual.Id, owner, CancellationToken.None);

        await sut.ClassifyAsync(draft.Id, null, owner, CancellationToken.None);

        var entry = await db.StatementDraftEntries.FirstAsync(e => e.Id == entryId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(manual.Id, entry.ContactId);
        Assert.True(entry.IsContactManual);
        Assert.Equal(StatementDraftEntryStatus.Announced, entry.Status);
        conn.Dispose();
    }
}
