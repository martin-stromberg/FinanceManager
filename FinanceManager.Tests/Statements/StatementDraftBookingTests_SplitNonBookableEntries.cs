using FinanceManager.Application.Statements;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Booking behavior for non-bookable entries nested inside split-draft groups. The recursive booking path
/// must apply the same announced-entry exclusion as the draft-level booking selection.
/// </summary>
public sealed class StatementDraftBookingTests_SplitNonBookableEntries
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

    private static async Task<Account> AddAccountAsync(AppDbContext db, Guid owner)
    {
        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        db.Contacts.Add(bank);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var account = new Account(owner, AccountType.Giro, "Testkonto", "DE00", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return account;
    }

    private static async Task<Contact> AddContactAsync(AppDbContext db, Guid owner, string name, bool isPaymentIntermediary = false)
    {
        var contact = new Contact(owner, name, ContactType.Organization, null, null, isPaymentIntermediary);
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return contact;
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

    private static async Task<StatementDraftEntry> AddEntryAsync(
        AppDbContext db,
        StatementDraft draft,
        Contact contact,
        string subject,
        bool isAnnounced = false)
    {
        var entry = draft.AddEntry(DateTime.Today, -12m, subject, contact.Name, DateTime.Today, "EUR", null, isAnnounced);
        db.Entry(entry).State = EntityState.Added;
        entry.MarkAccounted(contact.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return entry;
    }

    /// <summary>
    /// Directly booking an upload-group sibling of an assigned split child is rejected with the same
    /// parent-booking explanation as booking the explicitly assigned child itself.
    /// </summary>
    [Fact]
    public async Task BookAsync_UploadGroupSiblingOfAssignedSplitChild_RejectsDirectBooking()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var parent = await CreateDraftAsync(db, owner);
        var assignedChild = await CreateDraftAsync(db, owner);
        var sibling = await CreateDraftAsync(db, owner);
        var uploadGroupId = Guid.NewGuid();
        assignedChild.SetUploadGroup(uploadGroupId);
        sibling.SetUploadGroup(uploadGroupId);
        var parentEntry = parent.AddEntry(DateTime.Today, -24m, "Split root", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(assignedChild.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.BookAsync(sibling.Id, null, owner, false, TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Equal("BOOKING_SPLIT_CHILD_DIRECT", result.ErrorCode);
        Assert.False(result.Retryable);
        var message = Assert.Single(result.Validation.Messages, m => m.Code == "BOOKING_SPLIT_CHILD_DIRECT");
        Assert.Equal("Error", message.Severity);
        Assert.Equal("Validation_BOOKING_SPLIT_CHILD_DIRECT", message.Message);
    }

    /// <summary>
    /// Recursive split booking skips an announced child entry even after contact assignment moved it to
    /// Accounted, while the regular child entry in the same split group is still booked.
    /// </summary>
    [Fact]
    public async Task BookAsync_SplitGroup_SkipsAnnouncedAccountedChildEntryAndBooksRegularChildEntry()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var account = await AddAccountAsync(db, owner);
        var intermediary = await AddContactAsync(db, owner, "Kreditkartenabrechnung", isPaymentIntermediary: true);
        var shop = await AddContactAsync(db, owner, "Shop GmbH");
        var parent = await CreateDraftAsync(db, owner, account.Id);
        var child = await CreateDraftAsync(db, owner);
        var parentEntry = parent.AddEntry(DateTime.Today, -24m, "Kartenabrechnung", intermediary.Name, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.MarkAccounted(intermediary.Id);
        parentEntry.AssignSplitDraft(child.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var regularEntry = await AddEntryAsync(db, child, shop, "Regular child");
        var announcedEntry = await AddEntryAsync(db, child, shop, "Announced child", isAnnounced: true);
        Assert.True(announcedEntry.IsAnnounced);
        Assert.Equal(StatementDraftEntryStatus.Accounted, announcedEntry.Status);

        var result = await sut.BookAsync(parent.Id, null, owner, false, TestContext.Current.CancellationToken);

        Assert.True(result.Success);
        Assert.True(await db.Postings.AnyAsync(p => p.SourceId == regularEntry.Id, TestContext.Current.CancellationToken));
        Assert.False(await db.Postings.AnyAsync(p => p.SourceId == announcedEntry.Id, TestContext.Current.CancellationToken));
    }
}
