using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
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
/// Booking behavior for entries that must never produce a posting directly: announced entries and entries
/// whose terminal already-booked state is still present in the draft.
/// </summary>
public sealed class StatementDraftBookingTests_NonBookableEntries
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

    private static async Task<StatementDraft> CreateDraftAsync(AppDbContext db, Guid owner, Guid accountId, bool preliminary = false)
    {
        var draft = new StatementDraft(owner, "file.csv", "", "");
        draft.SetDetectedAccount(accountId);
        if (preliminary)
        {
            draft.MarkAsPreliminary();
        }
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return draft;
    }

    private static async Task<Contact> AddOrganizationAsync(AppDbContext db, Guid owner)
    {
        var contact = new Contact(owner, "Shop GmbH", ContactType.Organization, null, null, false);
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return contact;
    }

    private static async Task<StatementDraftEntry> AddEntryAsync(
        AppDbContext db,
        StatementDraft draft,
        Contact contact,
        string subject,
        bool isAnnounced = false,
        bool markAccounted = true)
    {
        var entry = draft.AddEntry(DateTime.Today, -12m, subject, contact.Name, DateTime.Today, "EUR", null, isAnnounced);
        db.Entry(entry).State = EntityState.Added;
        if (markAccounted)
        {
            entry.MarkAccounted(contact.Id);
        }
        else
        {
            entry.AssignContactWithoutAccounting(contact.Id);
        }
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return entry;
    }

    private static async Task<StatementDraftEntry> CreateActivePreliminaryPostingAsync(
        StatementDraftService sut,
        AppDbContext db,
        Guid owner,
        Account account,
        Contact contact)
    {
        var preliminaryDraft = await CreateDraftAsync(db, owner, account.Id, preliminary: true);
        var preliminaryEntry = await AddEntryAsync(db, preliminaryDraft, contact, "Preliminary");
        var preliminaryResult = await sut.BookAsync(preliminaryDraft.Id, preliminaryEntry.Id, owner, false, TestContext.Current.CancellationToken);
        Assert.True(preliminaryResult.Success);
        return preliminaryEntry;
    }

    private static async Task AssertPreliminaryPostingsUntouchedAsync(AppDbContext db, Guid preliminaryEntryId)
    {
        var preliminaryPostings = await db.Postings.AsNoTracking()
            .Where(p => p.SourceId == preliminaryEntryId)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.NotEmpty(preliminaryPostings);
        Assert.All(preliminaryPostings, p =>
        {
            Assert.False(p.IsReversed);
            Assert.NotEqual(0m, p.Amount);
        });
    }

    /// <summary>
    /// Explicit booking of an entry in status Announced is rejected before the preliminary replacement, so
    /// a zero-entry success cannot consume the active preliminary postings.
    /// </summary>
    [Fact]
    public async Task BookAsync_EntryWithAnnouncedStatus_RejectsBeforeReplacingPreliminaryPostings()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var contact = await AddOrganizationAsync(db, owner);
        var preliminaryEntry = await CreateActivePreliminaryPostingAsync(sut, db, owner, account, contact);
        var draft = await CreateDraftAsync(db, owner, account.Id);
        var entry = await AddEntryAsync(db, draft, contact, "Announced", isAnnounced: true, markAccounted: false);
        Assert.Equal(StatementDraftEntryStatus.Announced, entry.Status);

        var result = await sut.BookAsync(draft.Id, entry.Id, owner, true, TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Equal("BOOKING_ENTRY_ANNOUNCED", result.ErrorCode);
        Assert.False(result.Retryable);
        var message = Assert.Single(result.Validation.Messages, m => m.Code == "BOOKING_ENTRY_ANNOUNCED");
        Assert.Equal("Validation_BOOKING_ENTRY_ANNOUNCED", message.Message);
        Assert.Equal("Error", message.Severity);
        await AssertPreliminaryPostingsUntouchedAsync(db, preliminaryEntry.Id);
        Assert.Equal(0, await db.Postings.CountAsync(p => p.SourceId == entry.Id, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Contact assignment may move an announced entry to Accounted; the persistent IsAnnounced flag still
    /// keeps the explicit single booking non-bookable.
    /// </summary>
    [Fact]
    public async Task BookAsync_AnnouncedEntryWithAccountedStatus_RejectsAsAnnounced()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var contact = await AddOrganizationAsync(db, owner);
        var draft = await CreateDraftAsync(db, owner, account.Id);
        var entry = await AddEntryAsync(db, draft, contact, "Announced accounted", isAnnounced: true, markAccounted: true);
        Assert.True(entry.IsAnnounced);
        Assert.Equal(StatementDraftEntryStatus.Accounted, entry.Status);

        var result = await sut.BookAsync(draft.Id, entry.Id, owner, false, TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Equal("BOOKING_ENTRY_ANNOUNCED", result.ErrorCode);
        Assert.False(result.Retryable);
        Assert.Equal(0, await db.Postings.CountAsync(p => p.SourceId == entry.Id, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// A still-present entry marked AlreadyBooked is a terminal non-retryable state and is rejected before
    /// preliminary postings can be replaced by an otherwise empty booking run.
    /// </summary>
    [Fact]
    public async Task BookAsync_StillPresentAlreadyBookedEntry_RejectsBeforeReplacingPreliminaryPostings()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var contact = await AddOrganizationAsync(db, owner);
        var preliminaryEntry = await CreateActivePreliminaryPostingAsync(sut, db, owner, account, contact);
        var draft = await CreateDraftAsync(db, owner, account.Id);
        var entry = await AddEntryAsync(db, draft, contact, "Already booked");
        entry.MarkAlreadyBooked();
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.BookAsync(draft.Id, entry.Id, owner, true, TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Equal("BOOKING_ALREADY_PROCESSED", result.ErrorCode);
        Assert.False(result.Retryable);
        Assert.Contains(result.Validation.Messages, m => m.Code == "BOOKING_ALREADY_PROCESSED");
        await AssertPreliminaryPostingsUntouchedAsync(db, preliminaryEntry.Id);
    }

    /// <summary>
    /// Draft-wide booking still skips announced entries after contact assignment changed their status to
    /// Accounted, while regular entries in the same draft are booked normally.
    /// </summary>
    [Fact]
    public async Task BookAsync_FullDraft_SkipsAnnouncedAccountedEntryAndBooksRegularEntry()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var contact = await AddOrganizationAsync(db, owner);
        var draft = await CreateDraftAsync(db, owner, account.Id);
        var regularEntry = await AddEntryAsync(db, draft, contact, "Regular");
        var announcedEntry = await AddEntryAsync(db, draft, contact, "Announced accounted", isAnnounced: true, markAccounted: true);

        var result = await sut.BookAsync(draft.Id, null, owner, false, TestContext.Current.CancellationToken);

        Assert.True(result.Success);
        Assert.Equal(1, result.TotalEntries);
        Assert.True(await db.Postings.AnyAsync(p => p.SourceId == regularEntry.Id, TestContext.Current.CancellationToken));
        Assert.False(await db.Postings.AnyAsync(p => p.SourceId == announcedEntry.Id, TestContext.Current.CancellationToken));
    }
}
