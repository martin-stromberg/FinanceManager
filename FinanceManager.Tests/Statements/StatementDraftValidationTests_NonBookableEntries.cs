using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Validation behavior for entries and drafts that are intentionally outside the directly bookable scope:
/// announced entries, already-booked entries and deleted drafts.
/// </summary>
public sealed class StatementDraftValidationTests_NonBookableEntries
{
    private sealed class StubStatementFileFactory : IStatementFileFactory
    {
        public IStatementFile? Load(string fileName, byte[] fileBytes) => null;
    }

    private static (StatementDraftService sut, AppDbContext db, SqliteConnection conn, Guid owner) Create()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var ownerUser = new FinanceManager.Domain.Users.User("owner", "hash", true);
        db.Users.Add(ownerUser);
        db.Contacts.Add(new Contact(ownerUser.Id, "Ich", ContactType.Self, null, null));
        db.SaveChanges();
        var sut = new StatementDraftService(db, new PostingAggregateService(db), new StubAccountService(), new StubStatementFileFactory(), null, NullLogger<StatementDraftService>.Instance, null);
        return (sut, db, conn, ownerUser.Id);
    }

    private static async Task<(Account account, Contact bank)> AddAccountAsync(AppDbContext db, Guid owner)
    {
        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bank);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var account = new Account(owner, AccountType.Giro, "Testkonto", "DE00", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (account, bank);
    }

    private static async Task<StatementDraft> CreateDraftAsync(AppDbContext db, Guid owner, Guid? accountId = null)
    {
        var draft = new StatementDraft(owner, "file.csv", "", "");
        if (accountId != null)
        {
            draft.SetDetectedAccount(accountId.Value);
        }
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return draft;
    }

    private static async Task<Contact> AddOrganizationAsync(AppDbContext db, Guid owner, string name = "Shop GmbH")
    {
        var contact = new Contact(owner, name, ContactType.Organization, null, null, false);
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return contact;
    }

    private static async Task<StatementDraftEntry> AddEntryAsync(
        AppDbContext db,
        StatementDraft draft,
        bool isAnnounced = false,
        Contact? contact = null,
        bool markAccounted = false)
    {
        var entry = draft.AddEntry(DateTime.Today, -12m, "Entry", contact?.Name, DateTime.Today, "EUR", null, isAnnounced);
        db.Entry(entry).State = EntityState.Added;
        if (contact != null)
        {
            if (markAccounted)
            {
                entry.MarkAccounted(contact.Id);
            }
            else
            {
                entry.AssignContactWithoutAccounting(contact.Id);
            }
        }
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return entry;
    }

    /// <summary>
    /// Explicit validation of an announced entry explains why it cannot be booked instead of reporting a
    /// false all-clear after the entry was scoped out of the regular checks.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ExplicitAnnouncedEntry_ReturnsAnnouncedValidationError()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var contact = await AddOrganizationAsync(db, owner);
        var draft = await CreateDraftAsync(db, owner, account.Id);
        var entry = await AddEntryAsync(db, draft, isAnnounced: true, contact: contact, markAccounted: true);

        var result = await sut.ValidateAsync(draft.Id, entry.Id, owner, TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        var message = Assert.Single(result.Messages, m => m.Code == "BOOKING_ENTRY_ANNOUNCED");
        Assert.Equal("Error", message.Severity);
        Assert.Equal("Validation_BOOKING_ENTRY_ANNOUNCED", message.Message);
        Assert.Equal(entry.Id, message.EntryId);
    }

    /// <summary>
    /// Explicit validation of an entry that is still present but marked as already booked reports the terminal
    /// processing state instead of an empty successful validation.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ExplicitAlreadyBookedEntry_ReturnsAlreadyProcessedValidationError()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var contact = await AddOrganizationAsync(db, owner);
        var draft = await CreateDraftAsync(db, owner, account.Id);
        var entry = await AddEntryAsync(db, draft, contact: contact, markAccounted: true);
        entry.MarkAlreadyBooked();
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(draft.Id, entry.Id, owner, TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        var message = Assert.Single(result.Messages, m => m.Code == "BOOKING_ALREADY_PROCESSED");
        Assert.Equal("Error", message.Severity);
        Assert.Equal("BOOKING_ALREADY_PROCESSED", message.Message);
        Assert.Equal(entry.Id, message.EntryId);
    }

    /// <summary>
    /// Draft-wide validation keeps announced entries outside the blocking scope even when contact assignment
    /// changed their status to Accounted.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_DraftWideAnnouncedAccountedEntry_DoesNotBlockValidation()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var contact = await AddOrganizationAsync(db, owner);
        var draft = await CreateDraftAsync(db, owner, account.Id);
        await AddEntryAsync(db, draft, isAnnounced: true, contact: contact, markAccounted: true);

        var result = await sut.ValidateAsync(draft.Id, null, owner, TestContext.Current.CancellationToken);

        Assert.DoesNotContain(result.Messages, m => m.Code == "BOOKING_ENTRY_ANNOUNCED");
        Assert.True(result.IsValid);
    }

    /// <summary>
    /// A draft deleted in another session produces an understandable error message instead of an invalid
    /// result without any visible reason.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_MissingDraft_ReturnsDraftNotFoundError()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var missingDraftId = Guid.NewGuid();

        var result = await sut.ValidateAsync(missingDraftId, null, owner, TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        var message = Assert.Single(result.Messages);
        Assert.Equal("DRAFT_NOT_FOUND", message.Code);
        Assert.Equal("Error", message.Severity);
        Assert.Equal("Validation_DRAFT_NOT_FOUND", message.Message);
        Assert.Equal(missingDraftId, message.DraftId);
    }
}
