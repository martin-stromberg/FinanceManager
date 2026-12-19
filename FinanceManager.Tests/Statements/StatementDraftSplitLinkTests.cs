using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Statements;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using FinanceManager.Tests.TestHelpers;
using Moq;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers split-draft linking edge cases: how postings from a parent (intermediary) entry and its linked child
/// draft get their booking/valuta dates on booking, duplicate/already-booked detection when the parent's
/// intermediary posting is re-imported, and the upload-group constraint governing which drafts may legitimately
/// be linked as parent and child via <c>SetEntrySplitDraftAsync</c>.
/// </summary>
public sealed class StatementDraftSplitLinkTests
{
    // Split-linking never needs to load statement files (that happens during upload/create-draft), but the
    // constructor parameter is non-nullable, so a trivial stub stands in for the real factory.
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
        var owner = new User("owner", "hash", true);
        db.Users.Add(owner);
        db.SaveChanges();
        var self = new Contact(owner.Id, "Ich", ContactType.Self, null, null);
        db.Contacts.Add(self);
        db.SaveChanges();

        var accountService = new StubAccountService();
        var sut = new StatementDraftService(db, new PostingAggregateService(db), accountService, new StubStatementFileFactory(), null, NullLogger<StatementDraftService>.Instance, null);
        return (sut, db, conn, owner.Id);
    }


    /// <summary>
    /// Ensures split-draft postings use the parent booking date and child booking dates as valuta dates.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldUseParentBookingDateAndChildBookingAsValuta_WhenSplitDraftsLinked()
    {
        var (sut, db, conn, owner) = Create();

        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        var intermediary = new Contact(owner, "CardProvider", ContactType.Organization, null, null, isPaymentIntermediary: true);
        var contactA = new Contact(owner, "Shop A", ContactType.Organization, null, null);
        var contactB = new Contact(owner, "Shop B", ContactType.Organization, null, null);
        var contactC = new Contact(owner, "Shop C", ContactType.Organization, null, null);
        db.Contacts.AddRange(bank, intermediary, contactA, contactB, contactC);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var account = new Account(owner, AccountType.Giro, "Giro", "DE12500105170648489890", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var childDraft = new StatementDraft(owner, "child.pdf", null, null);
        childDraft.SetUploadGroup(Guid.NewGuid());
        var parentDraft = new StatementDraft(owner, "parent.pdf", null, null);
        parentDraft.SetUploadGroup(Guid.NewGuid());
        parentDraft.SetDetectedAccount(account.Id);
        db.StatementDrafts.AddRange(childDraft, parentDraft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var childEntry1 = childDraft.AddEntry(new DateTime(2026, 1, 10), -30m, "Child A", contactA.Name, new DateTime(2026, 1, 11), "EUR", null, false);
        childEntry1.MarkAccounted(contactA.Id);
        db.Entry(childEntry1).State = EntityState.Added;

        var childEntry2 = childDraft.AddEntry(new DateTime(2026, 1, 12), -40m, "Child B", contactB.Name, null, "EUR", null, false);
        childEntry2.MarkAccounted(contactB.Id);
        db.Entry(childEntry2).State = EntityState.Added;

        var childEntry3 = childDraft.AddEntry(new DateTime(2026, 1, 20), -50m, "Child C", contactC.Name, new DateTime(2026, 1, 21), "EUR", null, false);
        childEntry3.MarkAccounted(contactC.Id);
        db.Entry(childEntry3).State = EntityState.Added;

        var parentBookingDate = new DateTime(2026, 2, 5);
        var parentEntry = parentDraft.AddEntry(parentBookingDate, -120m, "Card Statement", intermediary.Name, parentBookingDate, "EUR", null, false);
        parentEntry.MarkAccounted(intermediary.Id);
        db.Entry(parentEntry).State = EntityState.Added;

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await sut.SetEntrySplitDraftAsync(parentDraft.Id, parentEntry.Id, childDraft.Id, owner, CancellationToken.None);

        var result = await sut.BookAsync(parentDraft.Id, null, owner, forceWarnings: true, CancellationToken.None);
        Assert.True(result.Success);

        var childEntries = await db.StatementDraftEntries.AsNoTracking()
            .Where(e => e.DraftId == childDraft.Id)
            .ToListAsync(cancellationToken: TestContext.Current.CancellationToken);
        var childBookings = childEntries.ToDictionary(e => e.Id, e => e.BookingDate);

        var childPostings = await db.Postings.AsNoTracking()
            .Where(p => p.SourceId != Guid.Empty && childBookings.Keys.Contains(p.SourceId))
            .ToListAsync(cancellationToken: TestContext.Current.CancellationToken);

        var parentZeroPostings = await db.Postings.AsNoTracking()
            .Where(p => p.SourceId == parentEntry.Id && p.Amount == 0m)
            .ToListAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotEmpty(childPostings);
        Assert.NotEmpty(parentZeroPostings);
        foreach (var posting in childPostings)
        {
            Assert.Equal(parentBookingDate.Date, posting.BookingDate.Date);
            Assert.Equal(childBookings[posting.SourceId].Date, posting.ValutaDate.Date);
        }

        foreach (var posting in parentZeroPostings)
        {
            Assert.Equal(parentEntry.Amount, posting.OriginalAmount);
        }

        conn.Dispose();
    }

    /// <summary>
    /// Ensures split-draft entries are not marked as already booked when the amount differs.
    /// </summary>
    [Fact]
    public async Task ClassifyAsync_ShouldKeepOpen_WhenSplitDraftEntryAmountDiffers()
    {
        var (sut, db, conn, owner) = Create();

        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        var intermediary = new Contact(owner, "CardProvider", ContactType.Organization, null, null, isPaymentIntermediary: true);
        var contactA = new Contact(owner, "Shop A", ContactType.Organization, null, null);
        var contactB = new Contact(owner, "Shop B", ContactType.Organization, null, null);
        var contactC = new Contact(owner, "Shop C", ContactType.Organization, null, null);
        db.Contacts.AddRange(bank, intermediary, contactA, contactB, contactC);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var account = new Account(owner, AccountType.Giro, "Giro", "DE12500105170648489890", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var childDraft = new StatementDraft(owner, "child.pdf", null, null);
        childDraft.SetUploadGroup(Guid.NewGuid());
        var parentDraft = new StatementDraft(owner, "parent.pdf", null, null);
        parentDraft.SetUploadGroup(Guid.NewGuid());
        parentDraft.SetDetectedAccount(account.Id);
        db.StatementDrafts.AddRange(childDraft, parentDraft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var childEntry1 = childDraft.AddEntry(new DateTime(2026, 1, 10), -30m, "Child A", contactA.Name, new DateTime(2026, 1, 11), "EUR", null, false);
        childEntry1.MarkAccounted(contactA.Id);
        db.Entry(childEntry1).State = EntityState.Added;

        var childEntry2 = childDraft.AddEntry(new DateTime(2026, 1, 12), -40m, "Child B", contactB.Name, null, "EUR", null, false);
        childEntry2.MarkAccounted(contactB.Id);
        db.Entry(childEntry2).State = EntityState.Added;

        var childEntry3 = childDraft.AddEntry(new DateTime(2026, 1, 20), -50m, "Child C", contactC.Name, new DateTime(2026, 1, 21), "EUR", null, false);
        childEntry3.MarkAccounted(contactC.Id);
        db.Entry(childEntry3).State = EntityState.Added;

        var parentBookingDate = new DateTime(2026, 2, 5);
        var parentEntry = parentDraft.AddEntry(parentBookingDate, -120m, "Card Statement", intermediary.Name, parentBookingDate, "EUR", null, false);
        parentEntry.MarkAccounted(intermediary.Id);
        db.Entry(parentEntry).State = EntityState.Added;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await sut.SetEntrySplitDraftAsync(parentDraft.Id, parentEntry.Id, childDraft.Id, owner, CancellationToken.None);

        var booked = await sut.BookAsync(parentDraft.Id, null, owner, forceWarnings: true, CancellationToken.None);
        Assert.True(booked.Success);

        var secondParent = new StatementDraft(owner, "parent-2.pdf", null, null);
        secondParent.SetUploadGroup(Guid.NewGuid());
        secondParent.SetDetectedAccount(account.Id);
        db.StatementDrafts.Add(secondParent);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var secondEntry = secondParent.AddEntry(parentBookingDate, parentEntry.Amount - 1m, parentEntry.Subject, intermediary.Name, parentBookingDate, "EUR", null, false);
        secondEntry.MarkAccounted(intermediary.Id);
        db.Entry(secondEntry).State = EntityState.Added;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var classified = await sut.ClassifyAsync(secondParent.Id, null, owner, CancellationToken.None);
        Assert.NotNull(classified);

        var updatedEntry = await db.StatementDraftEntries.AsNoTracking()
            .FirstAsync(e => e.Id == secondEntry.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotEqual(StatementDraftEntryStatus.AlreadyBooked, updatedEntry.Status);

        conn.Dispose();
    }

    /// <summary>
    /// Ensures split-draft duplicates are detected when re-importing the parent statement entry.
    /// </summary>
    [Fact]
    public async Task ClassifyAsync_ShouldMarkAlreadyBooked_WhenSplitDraftEntryReimported()
    {
        var (sut, db, conn, owner) = Create();

        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        var intermediary = new Contact(owner, "CardProvider", ContactType.Organization, null, null, isPaymentIntermediary: true);
        var contactA = new Contact(owner, "Shop A", ContactType.Organization, null, null);
        var contactB = new Contact(owner, "Shop B", ContactType.Organization, null, null);
        var contactC = new Contact(owner, "Shop C", ContactType.Organization, null, null);
        db.Contacts.AddRange(bank, intermediary, contactA, contactB, contactC);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var account = new Account(owner, AccountType.Giro, "Giro", "DE12500105170648489890", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var childDraft = new StatementDraft(owner, "child.pdf", null, null);
        childDraft.SetUploadGroup(Guid.NewGuid());
        var parentDraft = new StatementDraft(owner, "parent.pdf", null, null);
        parentDraft.SetUploadGroup(Guid.NewGuid());
        parentDraft.SetDetectedAccount(account.Id);
        db.StatementDrafts.AddRange(childDraft, parentDraft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var childEntry1 = childDraft.AddEntry(new DateTime(2026, 1, 10), -30m, "Child A", contactA.Name, new DateTime(2026, 1, 11), "EUR", null, false);
        childEntry1.MarkAccounted(contactA.Id);
        db.Entry(childEntry1).State = EntityState.Added;

        var childEntry2 = childDraft.AddEntry(new DateTime(2026, 1, 12), -40m, "Child B", contactB.Name, null, "EUR", null, false);
        childEntry2.MarkAccounted(contactB.Id);
        db.Entry(childEntry2).State = EntityState.Added;

        var childEntry3 = childDraft.AddEntry(new DateTime(2026, 1, 20), -50m, "Child C", contactC.Name, new DateTime(2026, 1, 21), "EUR", null, false);
        childEntry3.MarkAccounted(contactC.Id);
        db.Entry(childEntry3).State = EntityState.Added;

        var parentBookingDate = new DateTime(2026, 2, 5);
        var parentEntry = parentDraft.AddEntry(parentBookingDate, -120m, "Card Statement", intermediary.Name, parentBookingDate, "EUR", null, false);
        parentEntry.MarkAccounted(intermediary.Id);
        db.Entry(parentEntry).State = EntityState.Added;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await sut.SetEntrySplitDraftAsync(parentDraft.Id, parentEntry.Id, childDraft.Id, owner, CancellationToken.None);

        var booked = await sut.BookAsync(parentDraft.Id, null, owner, forceWarnings: true, CancellationToken.None);
        Assert.True(booked.Success);

        var secondParent = new StatementDraft(owner, "parent-2.pdf", null, null);
        secondParent.SetUploadGroup(Guid.NewGuid());
        secondParent.SetDetectedAccount(account.Id);
        db.StatementDrafts.Add(secondParent);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var secondEntry = secondParent.AddEntry(parentBookingDate, parentEntry.Amount, parentEntry.Subject, intermediary.Name, parentBookingDate, "EUR", null, false);
        secondEntry.MarkAccounted(intermediary.Id);
        db.Entry(secondEntry).State = EntityState.Added;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var classified = await sut.ClassifyAsync(secondParent.Id, null, owner, CancellationToken.None);
        Assert.NotNull(classified);

        var updatedEntry = await db.StatementDraftEntries.AsNoTracking()
            .FirstAsync(e => e.Id == secondEntry.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(StatementDraftEntryStatus.AlreadyBooked, updatedEntry.Status);

        conn.Dispose();
    }

    /// <summary>
    /// Linking a parent entry to a child draft must succeed when the two drafts originate from different upload
    /// groups (imported as separate files/batches) - the normal case for pairing an intermediary statement with a
    /// separately imported detail statement.
    /// </summary>
    [Fact]
    public async Task SetEntrySplitDraftAsync_ShouldLink_WhenUploadGroupIdDiffers()
    {
        var (sut, db, conn, owner) = Create();

        var parent = new StatementDraft(owner, "parent.pdf", null, null);
        parent.SetUploadGroup(Guid.NewGuid());
        db.StatementDrafts.Add(parent);
        var child = new StatementDraft(owner, "child.pdf", null, null);
        child.SetUploadGroup(Guid.NewGuid()); // different group -> should be allowed now
        db.StatementDrafts.Add(child);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var intermediary = new Contact(owner, "PayService", ContactType.Organization, null, null, isPaymentIntermediary: true);
        db.Contacts.Add(intermediary);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var pEntry = parent.AddEntry(DateTime.Today, 100m, "Root", intermediary.Name, DateTime.Today, "EUR", null, false);
        db.Entry(pEntry).State = EntityState.Added;
        pEntry.MarkAccounted(intermediary.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await sut.SetEntrySplitDraftAsync(parent.Id, pEntry.Id, child.Id, owner, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        var updated = await db.StatementDraftEntries.FirstAsync(e => e.Id == pEntry.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(child.Id, updated.SplitDraftId);

        conn.Dispose();
    }

    /// <summary>
    /// Linking must be rejected with an <see cref="InvalidOperationException"/> when the parent and child drafts
    /// share the same upload group id, since a draft from the very same upload batch cannot legitimately be its
    /// own split detail - guards against accidentally linking two entries produced by the same import run.
    /// </summary>
    [Fact]
    public async Task SetEntrySplitDraftAsync_ShouldThrow_WhenUploadGroupIdSame()
    {
        var (sut, db, conn, owner) = Create();

        var uploadId = Guid.NewGuid();
        var parent = new StatementDraft(owner, "parent.pdf", null, null);
        parent.SetUploadGroup(uploadId);
        db.StatementDrafts.Add(parent);
        var child = new StatementDraft(owner, "child.pdf", null, null);
        child.SetUploadGroup(uploadId); // same group -> should now fail
        db.StatementDrafts.Add(child);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var intermediary = new Contact(owner, "PayService", ContactType.Organization, null, null, isPaymentIntermediary: true);
        db.Contacts.Add(intermediary);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var pEntry = parent.AddEntry(DateTime.Today, 100m, "Root", intermediary.Name, DateTime.Today, "EUR", null, false);
        db.Entry(pEntry).State = EntityState.Added;
        pEntry.MarkAccounted(intermediary.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var act = async () => await sut.SetEntrySplitDraftAsync(parent.Id, pEntry.Id, child.Id, owner, CancellationToken.None);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Contains("must NOT originate from the same upload", ex.Message, StringComparison.OrdinalIgnoreCase);

        conn.Dispose();
    }

    /// <summary>
    /// Credit-card rule: a card statement draft keeps its CreditCard account assignment when
    /// linked as a split child — the postings still book on the parent giro account.
    /// </summary>
    [Fact]
    public async Task SetEntrySplitDraftAsync_ShouldLink_WhenChildHasCreditCardAccount()
    {
        var (sut, db, conn, owner) = Create();

        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        var intermediary = new Contact(owner, "CardProvider", ContactType.Organization, null, null, isPaymentIntermediary: true);
        db.Contacts.AddRange(bank, intermediary);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var giro = new Account(owner, AccountType.Giro, "Giro", "DE12500105170648489890", bank.Id);
        var card = new Account(owner, AccountType.CreditCard, "Karte", null, bank.Id);
        db.Accounts.AddRange(giro, card);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var child = new StatementDraft(owner, "card.pdf", null, null);
        child.SetUploadGroup(Guid.NewGuid());
        child.SetDetectedAccount(card.Id);
        db.StatementDrafts.Add(child);
        var parent = new StatementDraft(owner, "giro.pdf", null, null);
        parent.SetUploadGroup(Guid.NewGuid());
        parent.SetDetectedAccount(giro.Id);
        db.StatementDrafts.Add(parent);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var pEntry = parent.AddEntry(DateTime.Today, -120m, "Card debit", intermediary.Name, DateTime.Today, "EUR", null, false);
        db.Entry(pEntry).State = EntityState.Added;
        pEntry.MarkAccounted(intermediary.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.SetEntrySplitDraftAsync(parent.Id, pEntry.Id, child.Id, owner, CancellationToken.None);

        Assert.NotNull(result);
        var updated = await db.StatementDraftEntries.FirstAsync(e => e.Id == pEntry.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(child.Id, updated.SplitDraftId);

        conn.Dispose();
    }

    /// <summary>
    /// Credit-card rule: linking still fails when the child draft is bound to a non-card
    /// account — only CreditCard keeps the assignment.
    /// </summary>
    [Fact]
    public async Task SetEntrySplitDraftAsync_ShouldThrow_WhenChildHasNonCardAccount()
    {
        var (sut, db, conn, owner) = Create();

        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        var intermediary = new Contact(owner, "PayService", ContactType.Organization, null, null, isPaymentIntermediary: true);
        db.Contacts.AddRange(bank, intermediary);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var giro = new Account(owner, AccountType.Giro, "Giro", null, bank.Id);
        var savings = new Account(owner, AccountType.Savings, "Spar", null, bank.Id);
        db.Accounts.AddRange(giro, savings);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var child = new StatementDraft(owner, "savings.pdf", null, null);
        child.SetUploadGroup(Guid.NewGuid());
        child.SetDetectedAccount(savings.Id);
        db.StatementDrafts.Add(child);
        var parent = new StatementDraft(owner, "giro.pdf", null, null);
        parent.SetUploadGroup(Guid.NewGuid());
        parent.SetDetectedAccount(giro.Id);
        db.StatementDrafts.Add(parent);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var pEntry = parent.AddEntry(DateTime.Today, -50m, "Transfer", intermediary.Name, DateTime.Today, "EUR", null, false);
        db.Entry(pEntry).State = EntityState.Added;
        pEntry.MarkAccounted(intermediary.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var act = async () => await sut.SetEntrySplitDraftAsync(parent.Id, pEntry.Id, child.Id, owner, CancellationToken.None);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Contains("must not have an account", ex.Message, StringComparison.OrdinalIgnoreCase);

        conn.Dispose();
    }

    /// <summary>
    /// Credit-card rule: a standalone card-bound draft fails pipeline validation with
    /// CARD_REQUIRES_PARENT — it can never be booked standalone.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ShouldFail_WhenCreditCardDraftHasNoParent()
    {
        var (sut, db, conn, owner) = Create();

        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        var shop = new Contact(owner, "Shop", ContactType.Organization, null, null);
        db.Contacts.AddRange(bank, shop);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var card = new Account(owner, AccountType.CreditCard, "Karte", null, bank.Id);
        db.Accounts.Add(card);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var draft = new StatementDraft(owner, "card.pdf", null, null);
        draft.SetDetectedAccount(card.Id);
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var entry = draft.AddEntry(new DateTime(2026, 1, 10), -30m, "Shop", shop.Name, null, "EUR", null, false);
        db.Entry(entry).State = EntityState.Added;
        entry.MarkAccounted(shop.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(draft.Id, null, owner, CancellationToken.None);

        Assert.Contains(result.Messages, m => m.Code == "CARD_REQUIRES_PARENT" && m.Severity == "Error");

        conn.Dispose();
    }

    /// <summary>
    /// Credit-card rule: standalone booking of a card-bound draft fails.
    /// </summary>
    [Fact]
    public async Task BookAsync_ShouldFail_WhenCreditCardDraftBookedStandalone()
    {
        var (sut, db, conn, owner) = Create();

        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        var shop = new Contact(owner, "Shop", ContactType.Organization, null, null);
        db.Contacts.AddRange(bank, shop);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var card = new Account(owner, AccountType.CreditCard, "Karte", null, bank.Id);
        db.Accounts.Add(card);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var draft = new StatementDraft(owner, "card.pdf", null, null);
        draft.SetDetectedAccount(card.Id);
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var entry = draft.AddEntry(new DateTime(2026, 1, 10), -30m, "Shop", shop.Name, null, "EUR", null, false);
        db.Entry(entry).State = EntityState.Added;
        entry.MarkAccounted(shop.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.BookAsync(draft.Id, null, owner, forceWarnings: true, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Empty(await db.Postings.ToListAsync(cancellationToken: TestContext.Current.CancellationToken));

        conn.Dispose();
    }

    /// <summary>
    /// When a parent/split-draft group is booked, a security assigned to a booked child-draft entry is part of
    /// the same booking operation: its return-analysis cache must be invalidated exactly once for the owner,
    /// and the user-wide reset must never be used (issue #708).
    /// </summary>
    [Fact]
    public async Task BookAsync_SplitChildSecurityBooking_InvalidatesChildSecurityReturnCache()
    {
        var (_, db, conn, owner) = Create();

        var bank = new Contact(owner, "Bank", ContactType.Bank, null, null);
        var intermediary = new Contact(owner, "CardProvider", ContactType.Organization, null, null, isPaymentIntermediary: true);
        db.Contacts.AddRange(bank, intermediary);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var account = new Account(owner, AccountType.Giro, "Giro", "DE12500105170648489890", bank.Id);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var security = new FinanceManager.Domain.Securities.Security(owner, "Child ETF", "DE000CH", null, null, "EUR", null);
        db.Securities.Add(security);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var childDraft = new StatementDraft(owner, "child.pdf", null, null);
        childDraft.SetUploadGroup(Guid.NewGuid());
        var parentDraft = new StatementDraft(owner, "parent.pdf", null, null);
        parentDraft.SetUploadGroup(Guid.NewGuid());
        parentDraft.SetDetectedAccount(account.Id);
        db.StatementDrafts.AddRange(childDraft, parentDraft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var childEntry = childDraft.AddEntry(new DateTime(2026, 1, 10), -100m, "Child security buy", bank.Name, new DateTime(2026, 1, 10), "EUR", null, false);
        childEntry.MarkAccounted(bank.Id);
        childEntry.SetSecurity(security.Id, FinanceManager.Shared.Dtos.Securities.SecurityTransactionType.Buy, 1m, null, null);
        db.Entry(childEntry).State = EntityState.Added;

        var parentEntry = parentDraft.AddEntry(new DateTime(2026, 2, 5), -100m, "Card Statement", intermediary.Name, new DateTime(2026, 2, 5), "EUR", null, false);
        parentEntry.MarkAccounted(intermediary.Id);
        db.Entry(parentEntry).State = EntityState.Added;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var returnAnalysis = new Mock<FinanceManager.Application.Securities.ReturnAnalysis.IReturnAnalysisService>();
        var sut = new StatementDraftService(
            db,
            new PostingAggregateService(db),
            new StubAccountService(),
            new StubStatementFileFactory(),
            null,
            NullLogger<StatementDraftService>.Instance,
            null,
            null,
            null,
            null,
            null,
            returnAnalysis.Object);

        await sut.SetEntrySplitDraftAsync(parentDraft.Id, parentEntry.Id, childDraft.Id, owner, CancellationToken.None);

        var result = await sut.BookAsync(parentDraft.Id, null, owner, forceWarnings: true, CancellationToken.None);

        Assert.True(result.Success);
        returnAnalysis.Verify(r => r.InvalidateCacheAsync(security.Id, owner), Times.Once);
        returnAnalysis.Verify(r => r.InvalidateAllUserCachesAsync(It.IsAny<Guid>()), Times.Never);

        conn.Dispose();
    }
}
