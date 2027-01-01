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
/// Validation behavior for statement drafts that are assigned as split children. The tests pin the
/// informational parent-booking explanation and the owner boundary of that exemption.
/// </summary>
public sealed class StatementDraftValidationTests_SplitChildren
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

    private static async Task<Contact> AddOrganizationAsync(AppDbContext db, Guid owner, string name = "Shop GmbH", bool isPaymentIntermediary = false)
    {
        var contact = new Contact(owner, name, ContactType.Organization, null, null, isPaymentIntermediary);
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
    /// An accountless draft that is assigned as another draft entry's split is in its valid target state:
    /// validation explains the parent booking instead of sending the user into the missing-account dead end.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_AssignedSplitChildWithoutAccount_ReturnsInformationInsteadOfNoAccount()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var parent = await CreateDraftAsync(db, owner);
        var child = await CreateDraftAsync(db, owner);
        var parentEntry = parent.AddEntry(DateTime.Today, -30m, "Split root", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(child.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(child.Id, null, owner, TestContext.Current.CancellationToken);

        Assert.DoesNotContain(result.Messages, m => m.Code == "NO_ACCOUNT");
        var message = Assert.Single(result.Messages, m => m.Code == "SPLIT_CHILD_BOOKED_WITH_PARENT");
        Assert.Equal("Information", message.Severity);
        Assert.Equal("Validation_SPLIT_CHILD_BOOKED_WITH_PARENT", message.Message);
        Assert.Equal(child.Id, message.DraftId);
        Assert.Null(message.EntryId);
        Assert.Equal("statement-drafts", message.RelatedRecordKind);
        Assert.Equal(parent.Id, message.RelatedRecordId);
        Assert.True(result.IsValid);
    }

    /// <summary>
    /// The parent-booking explanation is not limited to accountless drafts: an assigned split child with a
    /// detected account is still validated and booked through its parent and therefore carries the same
    /// informational message instead of appearing as an independently bookable draft.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_AssignedSplitChildWithAccount_ReturnsParentBookingInformation()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var parent = await CreateDraftAsync(db, owner);
        var child = await CreateDraftAsync(db, owner, account.Id);
        var parentEntry = parent.AddEntry(DateTime.Today, -30m, "Split root", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(child.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(child.Id, null, owner, TestContext.Current.CancellationToken);

        var message = Assert.Single(result.Messages, m => m.Code == "SPLIT_CHILD_BOOKED_WITH_PARENT");
        Assert.Equal("Information", message.Severity);
        Assert.Equal(child.Id, message.DraftId);
        Assert.Equal("statement-drafts", message.RelatedRecordKind);
        Assert.Equal(parent.Id, message.RelatedRecordId);
        Assert.DoesNotContain(result.Messages, m => m.Code == "NO_ACCOUNT");
    }

    /// <summary>
    /// The split-child exemption is owner-scoped: a foreign parent draft referencing the child id does not
    /// suppress the missing-account error for the real owner.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_SplitReferenceOwnedByOtherUser_DoesNotSuppressNoAccount()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var otherUser = new FinanceManager.Domain.Users.User("other", "hash", true);
        db.Users.Add(otherUser);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var foreignParent = await CreateDraftAsync(db, otherUser.Id);
        var child = await CreateDraftAsync(db, owner);
        var parentEntry = foreignParent.AddEntry(DateTime.Today, -30m, "Foreign split root", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(child.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(child.Id, null, owner, TestContext.Current.CancellationToken);

        Assert.Contains(result.Messages, m => m.Code == "NO_ACCOUNT" && m.Severity == "Error");
        Assert.DoesNotContain(result.Messages, m => m.Code == "SPLIT_CHILD_BOOKED_WITH_PARENT");
        Assert.False(result.IsValid);
    }

    /// <summary>
    /// An unassigned-looking sibling in the same upload group is still part of the assigned split draft:
    /// validation explains the parent booking instead of reporting a missing standalone account.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_UploadGroupSiblingOfAssignedSplitChild_ReturnsParentBookingInformation()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var parent = await CreateDraftAsync(db, owner);
        var assignedChild = await CreateDraftAsync(db, owner);
        var sibling = await CreateDraftAsync(db, owner);
        var uploadGroupId = Guid.NewGuid();
        assignedChild.SetUploadGroup(uploadGroupId);
        sibling.SetUploadGroup(uploadGroupId);
        var parentEntry = parent.AddEntry(DateTime.Today, -30m, "Split root", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(assignedChild.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(sibling.Id, null, owner, TestContext.Current.CancellationToken);

        Assert.DoesNotContain(result.Messages, m => m.Code == "NO_ACCOUNT");
        var message = Assert.Single(result.Messages, m => m.Code == "SPLIT_CHILD_BOOKED_WITH_PARENT");
        Assert.Equal("Information", message.Severity);
        Assert.Equal(sibling.Id, message.DraftId);
        Assert.Equal("statement-drafts", message.RelatedRecordKind);
        Assert.Equal(parent.Id, message.RelatedRecordId);
    }

    /// <summary>
    /// A shared upload group alone does not make drafts split children; without an assignment the
    /// standalone missing-account validation remains unchanged.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_UnassignedUploadGroupSibling_KeepsMissingAccountError()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var firstPart = await CreateDraftAsync(db, owner);
        var sibling = await CreateDraftAsync(db, owner);
        var uploadGroupId = Guid.NewGuid();
        firstPart.SetUploadGroup(uploadGroupId);
        sibling.SetUploadGroup(uploadGroupId);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(sibling.Id, null, owner, TestContext.Current.CancellationToken);

        Assert.Contains(result.Messages, m => m.Code == "NO_ACCOUNT" && m.Severity == "Error");
        Assert.DoesNotContain(result.Messages, m => m.Code == "SPLIT_CHILD_BOOKED_WITH_PARENT");
        Assert.False(result.IsValid);
    }

    /// <summary>
    /// The draft DTO of an upload-group sibling carries the same split-child marker and parent reference
    /// as the explicitly assigned part, allowing cards to disable direct booking consistently.
    /// </summary>
    [Fact]
    public async Task GetDraftAsync_UploadGroupSiblingOfAssignedSplitChild_MarksDtoAsSplitChild()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var parent = await CreateDraftAsync(db, owner);
        var assignedChild = await CreateDraftAsync(db, owner);
        var sibling = await CreateDraftAsync(db, owner);
        var uploadGroupId = Guid.NewGuid();
        assignedChild.SetUploadGroup(uploadGroupId);
        sibling.SetUploadGroup(uploadGroupId);
        var parentEntry = parent.AddEntry(DateTime.Today, -30m, "Split root", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(assignedChild.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var dto = await sut.GetDraftAsync(sibling.Id, owner, TestContext.Current.CancellationToken);

        Assert.NotNull(dto);
        Assert.True(dto!.IsSplitDraft);
        Assert.Equal(parent.Id, dto.ParentDraftId);
        Assert.Equal(parentEntry.Id, dto.ParentEntryId);
        Assert.Equal(parentEntry.Amount, dto.ParentEntryAmount);
    }

    /// <summary>
    /// Paged open-draft projection uses the same upload-group split-child expansion as the detail
    /// projection, so the overview does not present a sibling as independently bookable either.
    /// </summary>
    [Fact]
    public async Task GetOpenDraftsAsync_UploadGroupSiblingOfAssignedSplitChild_MarksListDtoAsSplitChild()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var parent = await CreateDraftAsync(db, owner);
        var assignedChild = await CreateDraftAsync(db, owner);
        var sibling = await CreateDraftAsync(db, owner);
        var uploadGroupId = Guid.NewGuid();
        assignedChild.SetUploadGroup(uploadGroupId);
        sibling.SetUploadGroup(uploadGroupId);
        var parentEntry = parent.AddEntry(DateTime.Today, -30m, "Split root", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(assignedChild.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var drafts = await sut.GetOpenDraftsAsync(owner, 0, 10, TestContext.Current.CancellationToken);

        var dto = Assert.Single(drafts, d => d.DraftId == sibling.Id);
        Assert.True(dto.IsSplitDraft);
        Assert.Equal(parent.Id, dto.ParentDraftId);
        Assert.Equal(parentEntry.Id, dto.ParentEntryId);
    }

    /// <summary>
    /// Upload-group expansion remains owner-scoped: a foreign user's assignment in the same group id does
    /// not turn the owner's sibling draft into a split child or hide its missing-account error.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ForeignUploadGroupAssignment_DoesNotSuppressNoAccountForOwnedSibling()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var otherUser = new FinanceManager.Domain.Users.User("other", "hash", true);
        db.Users.Add(otherUser);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var foreignParent = await CreateDraftAsync(db, otherUser.Id);
        var foreignAssignedChild = await CreateDraftAsync(db, otherUser.Id);
        var ownedSibling = await CreateDraftAsync(db, owner);
        var uploadGroupId = Guid.NewGuid();
        foreignAssignedChild.SetUploadGroup(uploadGroupId);
        ownedSibling.SetUploadGroup(uploadGroupId);
        var parentEntry = foreignParent.AddEntry(DateTime.Today, -30m, "Foreign split root", null, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.AssignSplitDraft(foreignAssignedChild.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(ownedSibling.Id, null, owner, TestContext.Current.CancellationToken);

        Assert.Contains(result.Messages, m => m.Code == "NO_ACCOUNT" && m.Severity == "Error");
        Assert.DoesNotContain(result.Messages, m => m.Code == "SPLIT_CHILD_BOOKED_WITH_PARENT");
    }

    /// <summary>
    /// In nested splits the amount-mismatch message belongs to the child draft that owns the nested parent
    /// entry. Anchoring it to that draft keeps the foreign-entry message visible in the validating draft's
    /// panel instead of hiding it as a supposedly local list hint.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_NestedSplitAmountMismatch_AnchorsMessageToOwningChildDraft()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var intermediary = await AddOrganizationAsync(db, owner, "Kreditkartenabrechnung", isPaymentIntermediary: true);
        var nestedIntermediary = await AddOrganizationAsync(db, owner, "Zahlungsdienst", isPaymentIntermediary: true);
        var shop = await AddOrganizationAsync(db, owner);
        var parent = await CreateDraftAsync(db, owner, account.Id);
        var child = await CreateDraftAsync(db, owner);
        var grandchild = await CreateDraftAsync(db, owner);

        var parentEntry = parent.AddEntry(DateTime.Today, -50m, "Kartenabrechnung", intermediary.Name, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.MarkAccounted(intermediary.Id);
        parentEntry.AssignSplitDraft(child.Id);

        var nestedEntry = child.AddEntry(DateTime.Today, -50m, "Zahlungsdienst", nestedIntermediary.Name, DateTime.Today, "EUR", null, false);
        db.Entry(nestedEntry).State = EntityState.Added;
        nestedEntry.MarkAccounted(nestedIntermediary.Id);
        nestedEntry.AssignSplitDraft(grandchild.Id);

        var grandchildEntry = grandchild.AddEntry(DateTime.Today, -40m, "Shop", shop.Name, DateTime.Today, "EUR", null, false);
        db.Entry(grandchildEntry).State = EntityState.Added;
        grandchildEntry.MarkAccounted(shop.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await sut.ValidateAsync(parent.Id, null, owner, TestContext.Current.CancellationToken);

        var mismatch = Assert.Single(result.Messages, m => m.Code == "SPLIT_AMOUNT_MISMATCH");
        Assert.Equal(child.Id, mismatch.DraftId);
        Assert.Equal(nestedEntry.Id, mismatch.EntryId);
        Assert.False(result.IsValid);
    }

    /// <summary>
    /// Draft-wide validation of a split branch does not let an announced child entry block booking when
    /// contact assignment is still incomplete; its amount remains part of the split-sum consistency check.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_SplitBranchWithAnnouncedChildEntry_DoesNotValidateEntryAsBookable()
    {
        var (sut, db, conn, owner) = Create();
        await using var _ = conn;
        var (account, _) = await AddAccountAsync(db, owner);
        var intermediary = await AddOrganizationAsync(db, owner, "Kreditkartenabrechnung", isPaymentIntermediary: true);
        var shop = await AddOrganizationAsync(db, owner);
        var parent = await CreateDraftAsync(db, owner, account.Id);
        var child = await CreateDraftAsync(db, owner);
        var parentEntry = parent.AddEntry(DateTime.Today, -24m, "Kartenabrechnung", intermediary.Name, DateTime.Today, "EUR", null, false);
        db.Entry(parentEntry).State = EntityState.Added;
        parentEntry.MarkAccounted(intermediary.Id);
        parentEntry.AssignSplitDraft(child.Id);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        await AddEntryAsync(db, child, contact: shop, markAccounted: true);
        await AddEntryAsync(db, child, isAnnounced: true);

        var result = await sut.ValidateAsync(parent.Id, null, owner, TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
        Assert.DoesNotContain(result.Messages, m => m.Code == "ENTRY_NO_CONTACT");
    }
}
