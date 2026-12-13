using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Infrastructure.Contacts;
using FinanceManager.Infrastructure.Statements;
using FinanceManager.Infrastructure.Statements.Files;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Covers <see cref="ContactService.MergeAsync"/>: reassigning all references from a duplicate ("source") contact to
/// the surviving ("target") contact and then deleting the source, including the aggregate-table bookkeeping where a
/// naive reassignment would create duplicate rows or lose the source's accumulated amounts.
/// </summary>
public sealed class ContactServiceMergeTests
{
    private sealed class StubStatementFileFactory : IStatementFileFactory
    {
        public IStatementFile? Load(string fileName, byte[] fileBytes) => null;
    }

    private static StatementDraftService CreateStatementDraftService(AppDbContext db)
        => new(db,
            new PostingAggregateService(db),
            new StubAccountService(),
            new StubStatementFileFactory(),
            null,
            NullLogger<StatementDraftService>.Instance);

    private static AppDbContext CreateSqliteContext()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    /// <summary>
    /// Verifies that merging repoints both <see cref="FinanceManager.Domain.Postings.Posting"/> and
    /// <see cref="FinanceManager.Domain.Statements.StatementEntry"/> records from the source contact to the target
    /// contact, and that the now-orphaned source contact is deleted - a merge must not leave any transaction history
    /// dangling on a contact the user believed was consolidated away.
    /// </summary>
    [Fact]
    public async Task Merge_ShouldReassign_Postings_And_StatementEntries_ToTarget()
    {
        using var db = CreateSqliteContext();
        var owner = Guid.NewGuid();
        var src = new FinanceManager.Domain.Contacts.Contact(owner, "Source", ContactType.Person, null, null, false);
        var tgt = new FinanceManager.Domain.Contacts.Contact(owner, "Target", ContactType.Person, null, null, false);
        db.Contacts.AddRange(src, tgt);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Seed a posting that references the source contact
        var posting = new FinanceManager.Domain.Postings.Posting(Guid.NewGuid(), PostingKind.Contact,
            accountId: null, contactId: src.Id, savingsPlanId: null, securityId: null,
            bookingDate: DateTime.UtcNow.Date, amount: 10m, subject: "S", recipientName: null, description: null, securitySubType: null);
        db.Postings.Add(posting);

        // Seed a statement entry that references the source contact (via EF entry since private setter)
        var se = new FinanceManager.Domain.Statements.StatementEntry(Guid.NewGuid(), DateTime.UtcNow.Date, 10m, "Subj", Guid.NewGuid().ToString(), null, null, "EUR", null, false, false);
        db.StatementEntries.Add(se);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        db.Entry(se).Property<Guid?>("ContactId").CurrentValue = src.Id;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var svc = new ContactService(db);
        await svc.MergeAsync(owner, src.Id, tgt.Id, CancellationToken.None);

        // Posting now references target
        var reloadedPosting = await db.Postings.AsNoTracking().FirstAsync(p => p.Id == posting.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(tgt.Id, reloadedPosting.ContactId);

        // StatementEntry now references target
        var reloadedSe = await db.StatementEntries.AsNoTracking().FirstAsync(x => x.Id == se.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(tgt.Id, reloadedSe.ContactId);

        // Source removed
        Assert.Null(await db.Contacts.FindAsync(new object?[] { src.Id }, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Verifies the aggregate-table merge logic: when both the source and target contact already have a
    /// <see cref="FinanceManager.Domain.Postings.PostingAggregate"/> for the same kind/period, the amounts are
    /// summed into the target row and the source row is removed (rather than left as a duplicate key), while a
    /// source aggregate for a period the target does not yet have is simply reassigned - the unique-key constraint
    /// on (kind, dimension, period) would otherwise be violated by a naive contact-id rewrite.
    /// </summary>
    [Fact]
    public async Task Merge_ShouldMergeAndReassign_PostingAggregates_WithoutDuplicates()
    {
        using var db = CreateSqliteContext();
        var owner = Guid.NewGuid();
        var src = new FinanceManager.Domain.Contacts.Contact(owner, "Source", ContactType.Person, null, null, false);
        var tgt = new FinanceManager.Domain.Contacts.Contact(owner, "Target", ContactType.Person, null, null, false);
        db.Contacts.AddRange(src, tgt);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var keyPeriodStart = new DateTime(2024, 1, 1);
        var period = FinanceManager.Domain.Postings.AggregatePeriod.Month;

        // Existing target aggregate for Contact kind at period
        var targetAgg = new FinanceManager.Domain.Postings.PostingAggregate(
            PostingKind.Contact,
            accountId: null,
            contactId: tgt.Id,
            savingsPlanId: null,
            securityId: null,
            periodStart: keyPeriodStart,
            period: period);
        // bump to 100
        targetAgg.Add(100m);
        db.PostingAggregates.Add(targetAgg);

        // Source aggregate with same key (should merge into targetAgg)
        var srcAggSameKey = new FinanceManager.Domain.Postings.PostingAggregate(
            PostingKind.Contact,
            accountId: null,
            contactId: src.Id,
            savingsPlanId: null,
            securityId: null,
            periodStart: keyPeriodStart,
            period: period);
        srcAggSameKey.Add(50m);
        db.PostingAggregates.Add(srcAggSameKey);

        // Another source aggregate with different period (should be reassigned without merge)
        var srcAggOther = new FinanceManager.Domain.Postings.PostingAggregate(
            PostingKind.Contact,
            accountId: null,
            contactId: src.Id,
            savingsPlanId: null,
            securityId: null,
            periodStart: new DateTime(2024, 2, 1),
            period: period);
        srcAggOther.Add(30m);
        db.PostingAggregates.Add(srcAggOther);

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var svc = new ContactService(db);
        await svc.MergeAsync(owner, src.Id, tgt.Id, CancellationToken.None);

        var aggs = await db.PostingAggregates.AsNoTracking().Where(a => a.Kind == PostingKind.Contact).ToListAsync(cancellationToken: TestContext.Current.CancellationToken);
        // Source aggregate with same key should be removed, target amount summed (100 + 50)
        var merged = aggs.Single(a => a.ContactId == tgt.Id && a.PeriodStart == keyPeriodStart && a.Period == period);
        Assert.Equal(150m, merged.Amount);
        // The other source agg should be reassigned to target
        Assert.DoesNotContain(aggs, a => a.ContactId == src.Id);
        Assert.Contains(aggs, a => a.ContactId == tgt.Id && a.PeriodStart == new DateTime(2024, 2, 1));
    }

    /// <summary>
    /// Merging a contact changes only the target id of draft-entry assignments, not their provenance:
    /// a manual assignment remains manual on the target and survives reclassification, while an automatic
    /// assignment remains automatic and is therefore still removed when the reclassification is ambiguous.
    /// </summary>
    [Fact]
    public async Task ContactMerge_PreservesManualProvenance_OnTargetContact()
    {
        using var db = CreateSqliteContext();
        var ownerUser = new User("merge-owner", "hash", false);
        db.Users.Add(ownerUser);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var owner = ownerUser.Id;

        var self = new Contact(owner, "Ich", ContactType.Self, null, null, false);
        var src = new Contact(owner, "Source", ContactType.Person, null, null, false);
        var tgt = new Contact(owner, "Target", ContactType.Person, null, null, false);
        var otto = new Contact(owner, "Otto", ContactType.Organization, null, null, false);
        var westlotto = new Contact(owner, "Westlotto", ContactType.Organization, null, null, false);
        db.Contacts.AddRange(self, src, tgt, otto, westlotto);

        var draft = new StatementDraft(owner, "merge.csv", null, null);
        var manualEntry = draft.AddEntry(DateTime.Today, 10m, "Manual", "otto westlotto zahlung", DateTime.Today, "EUR", null, false);
        manualEntry.AssignContactWithoutAccounting(src.Id, manual: true);
        var automaticEntry = draft.AddEntry(DateTime.Today.AddDays(1), 20m, "Automatic", "otto westlotto zahlung", DateTime.Today, "EUR", null, false);
        automaticEntry.AssignContactWithoutAccounting(src.Id, manual: false);
        db.StatementDrafts.Add(draft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var svc = new ContactService(db);
        await svc.MergeAsync(owner, src.Id, tgt.Id, TestContext.Current.CancellationToken);

        var manualAfterMerge = await db.StatementDraftEntries.AsNoTracking().SingleAsync(e => e.Id == manualEntry.Id, cancellationToken: TestContext.Current.CancellationToken);
        var automaticAfterMerge = await db.StatementDraftEntries.AsNoTracking().SingleAsync(e => e.Id == automaticEntry.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(tgt.Id, manualAfterMerge.ContactId);
        Assert.True(manualAfterMerge.IsContactManual);
        Assert.Equal(tgt.Id, automaticAfterMerge.ContactId);
        Assert.False(automaticAfterMerge.IsContactManual);

        var classification = CreateStatementDraftService(db);
        await classification.ClassifyAsync(draft.Id, null, owner, TestContext.Current.CancellationToken);

        manualAfterMerge = await db.StatementDraftEntries.AsNoTracking().SingleAsync(e => e.Id == manualEntry.Id, cancellationToken: TestContext.Current.CancellationToken);
        automaticAfterMerge = await db.StatementDraftEntries.AsNoTracking().SingleAsync(e => e.Id == automaticEntry.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(tgt.Id, manualAfterMerge.ContactId);
        Assert.True(manualAfterMerge.IsContactManual);
        Assert.Equal(StatementDraftEntryStatus.Accounted, manualAfterMerge.Status);
        Assert.Null(automaticAfterMerge.ContactId);
        Assert.False(automaticAfterMerge.IsContactManual);
        Assert.NotEqual(StatementDraftEntryStatus.Accounted, automaticAfterMerge.Status);
    }
}
