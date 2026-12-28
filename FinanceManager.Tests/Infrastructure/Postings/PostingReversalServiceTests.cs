using FinanceManager.Application.Postings;
using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Portfolio;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Postings;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.InMemory.Infrastructure.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Postings;

/// <summary>
/// Unit tests for <see cref="PostingReversalService"/>.
/// Each test uses a fresh InMemory database to avoid state leakage.
/// </summary>
public sealed class PostingReversalServiceTests
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");
    private static readonly Guid OtherId = new("22222222-0000-0000-0000-000000000002");

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options);
    }

    private static PostingReversalService CreateService(
        AppDbContext context,
        IPostingAggregateService? aggregateService = null,
        IPortfolioAnalysisReportCacheService? portfolioCache = null,
        FinanceManager.Application.Securities.ReturnAnalysis.IReturnAnalysisService? returnAnalysisService = null)
    {
        var aggService = aggregateService ?? Mock.Of<IPostingAggregateService>();
        return new PostingReversalService(context, aggService, NullLogger<PostingReversalService>.Instance, portfolioCache, returnAnalysisService);
    }

    private static Account CreateAccount(Guid ownerId)
    {
        return new Account(ownerId, AccountType.Giro, "Test Account", null, Guid.NewGuid());
    }

    private static Posting CreatePosting(Guid accountId, decimal amount = 100m, string subject = "Test")
    {
        var posting = new Posting(
            sourceId: Guid.NewGuid(),
            kind: PostingKind.Bank,
            accountId: accountId,
            contactId: null,
            savingsPlanId: null,
            securityId: null,
            bookingDate: new DateTime(2025, 1, 15),
            amount: amount,
            subject: subject,
            recipientName: "Recipient",
            description: null,
            securitySubType: null);
        posting.SetGroup(Guid.NewGuid());
        return posting;
    }

    /// <summary>
    /// Happy path: a single posting owned by the user is reversed successfully.
    /// Verifies that a new reversal posting is created with negated amount and
    /// the original is marked as reversed.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldCreateReversalPosting_WhenCalledByOwner()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 250m, "Salary");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);

        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        Assert.Contains(posting.Id, result.ReversedPostingIds);
        Assert.Equal(1, (result.CreatedReversalIds).Count());
        var reversalId = result.CreatedReversalIds.Single();
        var reversal = await context.Postings.FindAsync(new object?[] { reversalId }, TestContext.Current.CancellationToken);
        Assert.NotNull(reversal);
        Assert.Equal(-250m, reversal!.Amount);
        Assert.StartsWith("REVERSAL:", reversal.Subject, StringComparison.Ordinal);
        Assert.Equal(posting.Id, reversal.ReversalForPostingId);

        var updated = await context.Postings.FindAsync(new object?[] { posting.Id }, TestContext.Current.CancellationToken);
        Assert.Equal(reversalId, updated!.ReversedByPostingId);
        Assert.Equal(OwnerId, updated.ReversedByUserId);
    }

    /// <summary>
    /// Group reversal: all postings sharing the same GroupId are reversed together (all-or-nothing).
    /// Verifies that two postings in a group both get reversed.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldReverseEntireGroup_WhenPostingBelongsToGroup()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var posting1 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 2, 1), 100m, "GroupA", null, null, null);
        posting1.SetGroup(groupId);
        var posting2 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 2, 1), -100m, "GroupB", null, null, null);
        posting2.SetGroup(groupId);
        context.Postings.AddRange(posting1, posting2);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);

        var result = await service.ReversePostingAsync(posting1.Id, OwnerId, TestContext.Current.CancellationToken);

        Assert.Equal(2, (result.ReversedPostingIds).Count());
        Assert.Equal(2, (result.CreatedReversalIds).Count());

        var updated1 = await context.Postings.FindAsync(new object?[] { posting1.Id }, TestContext.Current.CancellationToken);
        var updated2 = await context.Postings.FindAsync(new object?[] { posting2.Id }, TestContext.Current.CancellationToken);
        Assert.True(updated1!.IsReversed);
        Assert.True(updated2!.IsReversed);
    }

    /// <summary>
    /// Already reversed: reversing a posting that has already been reversed must throw.
    /// Verifies the all-or-nothing guard prevents double-reversal.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldThrow_WhenPostingAlreadyReversed()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 50m);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);
        await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        var act = async () => await service.ReversePostingAsync(posting.Id, OwnerId);
        await Assert.ThrowsAnyAsync<InvalidOperationException>(act);
    }

    /// <summary>
    /// Unauthorized user: a user who does not own the posting's account must not be able to reverse it.
    /// The ownership conflict surfaces as the normalized <see cref="PostingReversalTargetNotVerifiableException"/> —
    /// indistinguishable from a missing or unverifiable posting (existence normalization).
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_UserIsNotOwner_ThrowsTargetNotVerifiableException()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 75m);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);

        var act = async () => await service.ReversePostingAsync(posting.Id, OtherId);
        await Assert.ThrowsAsync<PostingReversalTargetNotVerifiableException>(act);
    }

    /// <summary>
    /// Missing posting: reversing a non-existent posting surfaces the same normalized exception
    /// type as a foreign posting — the two cases must stay indistinguishable for the caller.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_PostingMissing_ThrowsTargetNotVerifiableException()
    {
        await using var context = CreateContext();
        var service = CreateService(context);

        var act = async () => await service.ReversePostingAsync(Guid.NewGuid(), OwnerId);
        await Assert.ThrowsAsync<PostingReversalTargetNotVerifiableException>(act);
    }

    /// <summary>
    /// Reversal of reversal: a posting that is itself a reversal (IsReversal = true) must not be reversed again.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldThrow_WhenPostingIsReversal()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var original = CreatePosting(account.Id, 100m, "Original");
        var reversal = CreatePosting(account.Id, -100m, "REVERSAL: Original");
        reversal.SetReversalFor(original);
        context.Postings.AddRange(original, reversal);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);

        var act = async () => await service.ReversePostingAsync(reversal.Id, OwnerId);
        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(act);
        Assert.Contains("reversal", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Partially reversed group: if any member of the group is already reversed, the whole reversal must fail.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldThrow_WhenGroupIsPartiallyReversed()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var posting1 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 3, 1), 100m, "P1", null, null, null);
        posting1.SetGroup(groupId);
        var posting2 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 3, 1), -100m, "P2", null, null, null);
        posting2.SetGroup(groupId);
        // Mark posting2 as already reversed
        var dummyReversal = CreatePosting(account.Id, 100m, "REVERSAL: P2");
        dummyReversal.SetReversalFor(posting2);
        posting2.SetReversedBy(dummyReversal, OwnerId);

        context.Postings.AddRange(posting1, posting2, dummyReversal);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);

        var act = async () => await service.ReversePostingAsync(posting1.Id, OwnerId);
        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(act);
        Assert.Contains("partially reversed", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Not found: reversing a non-existent posting ID must fail validation.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldThrow_WhenPostingNotFound()
    {
        await using var context = CreateContext();
        var service = CreateService(context);

        var nonExistentId = Guid.NewGuid();
        var act = async () => await service.ReversePostingAsync(nonExistentId, OwnerId);
        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(act);
        Assert.Contains($"{nonExistentId}", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// CanReverseAsync returns valid for an owner with a reversible posting.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_ShouldReturnValid_WhenOwnerAndReversible()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 200m);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);

        var validation = await service.CanReverseAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        Assert.True(validation.IsValid);
        Assert.Empty(validation.Errors);
    }

    /// <summary>
    /// GetRelatedPostingsAsync returns all group members except the queried posting itself.
    /// Postings in different groups must not be included.
    /// </summary>
    [Fact]
    public async Task GetRelatedPostingsAsync_ShouldReturnGroupMembers_ExcludingQueriedPosting()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var posting1 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 4, 1), 100m, "G1", null, null, null);
        posting1.SetGroup(groupId);
        var posting2 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 4, 1), -100m, "G2", null, null, null);
        posting2.SetGroup(groupId);
        var posting3 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 4, 1), 50m, "Other", null, null, null);
        posting3.SetGroup(Guid.NewGuid()); // different group
        context.Postings.AddRange(posting1, posting2, posting3);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);

        var related = await service.GetRelatedPostingsAsync(posting1.Id, TestContext.Current.CancellationToken);

        Assert.Equal(1, (related).Count());
        Assert.Equal(posting2.Id, related.Single().Id);
    }

    // ─── L07–L21: Additional service tests ───────────────────────────────────

    /// <summary>
    /// L07 – CanReverseAsync returns invalid (not found) for a posting that does not exist.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_ShouldReturnInvalid_WhenPostingNotFound()
    {
        // Arrange
        await using var context = CreateContext();
        var service = CreateService(context);
        var nonExistentId = new Guid("99999999-0000-0000-0000-000000000001");

        // Act
        var result = await service.CanReverseAsync(nonExistentId, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsValid);
        TestAssert.ContainsWildcardMatch(result.Errors, $"*{nonExistentId}*");
    }

    /// <summary>
    /// L08 – CanReverseAsync returns invalid (not authorized) when the user does not own the posting's account.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_ShouldReturnInvalid_WhenUserIsNotOwner()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 100m, "Owned by OwnerId");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.CanReverseAsync(posting.Id, OtherId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsValid);
        TestAssert.ContainsWildcardMatch(result.Errors, $"*{OtherId}*");
    }

    /// <summary>
    /// L09 – CanReverseAsync returns invalid (already reversed) when the posting has been reversed.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_ShouldReturnInvalid_WhenAlreadyReversed()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 100m, "Original");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);
        // Reverse once to mark it as already reversed
        await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Act
        var result = await service.CanReverseAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsValid);
        TestAssert.ContainsWildcardMatch(result.Errors, "*already been reversed*");
    }

    /// <summary>
    /// L10 – CanReverseAsync returns invalid (is reversal) when the posting is itself a reversal.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_ShouldReturnInvalid_WhenPostingIsReversal()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var original = CreatePosting(account.Id, 100m, "Original");
        var reversalPosting = CreatePosting(account.Id, -100m, "REVERSAL: Original");
        reversalPosting.SetReversalFor(original);
        context.Postings.AddRange(original, reversalPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.CanReverseAsync(reversalPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsValid);
        TestAssert.ContainsWildcardMatch(result.Errors, "*reversal*");
    }

    /// <summary>
    /// L11 – CanReverseAsync returns invalid (partially reversed) when only some members of the group are reversed.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_ShouldReturnInvalid_WhenGroupIsPartiallyReversed()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var p1 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 5, 1), 100m, "GP1", null, null, null);
        p1.SetGroup(groupId);
        var p2 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 5, 1), -100m, "GP2", null, null, null);
        p2.SetGroup(groupId);

        var dummyReversal = CreatePosting(account.Id, 100m, "REVERSAL: GP2");
        dummyReversal.SetReversalFor(p2);
        p2.SetReversedBy(dummyReversal, OwnerId);

        context.Postings.AddRange(p1, p2, dummyReversal);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.CanReverseAsync(p1.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsValid);
        TestAssert.ContainsWildcardMatch(result.Errors, "*partially reversed*");
    }

    /// <summary>
    /// L12 – ReversePostingAsync creates a reversal posting with negated amount and correct subject prefix.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldCreateReversalWithNegatedAmount()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 500m, "Salary Payment");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        var reversalId = result.CreatedReversalIds.Single();
        var reversal = await context.Postings.FindAsync(new object?[] { reversalId }, TestContext.Current.CancellationToken);
        Assert.NotNull(reversal);
        Assert.Equal(-500m, reversal!.Amount);
        Assert.StartsWith("REVERSAL:", reversal.Subject, StringComparison.Ordinal);
    }

    /// <summary>
    /// L13 – ReversePostingAsync marks the original posting with ReversedByPostingId and ReversedByUserId.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldMarkOriginalPostingAsReversed()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 300m, "Test");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        var updated = await context.Postings.FindAsync(new object?[] { posting.Id }, TestContext.Current.CancellationToken);
        Assert.True(updated!.IsReversed);
        Assert.Equal(result.CreatedReversalIds.Single(), updated.ReversedByPostingId);
        Assert.Equal(OwnerId, updated.ReversedByUserId);
    }

    /// <summary>
    /// L14 – ReversePostingAsync links the new reversal posting back to the original via ReversalForPostingId.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldSetReversalForPostingId_OnReversalPosting()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 200m, "Original");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        var reversalId = result.CreatedReversalIds.Single();
        var reversal = await context.Postings.FindAsync(new object?[] { reversalId }, TestContext.Current.CancellationToken);
        Assert.True(reversal!.IsReversal);
        Assert.Equal(posting.Id, reversal.ReversalForPostingId);
    }

    /// <summary>
    /// L15 – ReversePostingAsync creates a StatementDraft record for the reversal.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldCreateStatementDraft()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 100m, "Test");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotEqual(Guid.Empty, result.StatementDraftId);
        var draft = await context.StatementDrafts.FindAsync(new object?[] { result.StatementDraftId }, TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
    }

    /// <summary>
    /// L15b – The StatementDraftEntry created during reversal reflects the original posting (same amount, same subject).
    /// The entry must NOT be negated and must NOT carry the "REVERSAL:" prefix.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_StatementDraftEntry_ShouldMirrorOriginalPosting()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 100m, "Gehalt Januar");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert – StatementDraftEntry must mirror the original, not the counter-booking
        var draft = await context.StatementDrafts
            .Include(d => d.Entries)
            .FirstOrDefaultAsync(d => d.Id == result.StatementDraftId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
        var entry = draft!.Entries.Single();
        TestAssert.WithContext("the entry amount must equal the original posting amount", () => Assert.Equal(100m, entry.Amount));
        TestAssert.WithContext("the entry subject must equal the original posting subject without any prefix", () => Assert.Equal("Gehalt Januar", entry.Subject));
    }

    /// <summary>
    /// L16 – ReversePostingAsync result contains the IDs of all reversed original postings.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldReturnReversedPostingIds_InResult()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 150m, "ToReverse");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(posting.Id, Assert.Single(result.ReversedPostingIds));
        Assert.Single(result.CreatedReversalIds);
    }

    /// <summary>
    /// L17 – When no owner can be resolved through any reference of the posting (no account, the referenced
    /// contact does not exist and the group contains no bank posting), CanReverseAsync must not throw but
    /// return an invalid validation result with an understandable owner error message.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_PostingWithoutResolvableOwner_ReturnsInvalidInsteadOfThrowing()
    {
        // Arrange
        await using var context = CreateContext();
        // Posting without accountId – the contact reference targets a non-existent contact and there is no group
        var posting = new Posting(
            sourceId: Guid.NewGuid(),
            kind: PostingKind.Bank,
            accountId: null,
            contactId: Guid.NewGuid(),
            savingsPlanId: null,
            securityId: null,
            bookingDate: new DateTime(2025, 6, 1),
            amount: 100m,
            subject: "NoAccount",
            recipientName: null,
            description: null,
            securitySubType: null);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.CanReverseAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert – no exception, but a regular invalid validation result
        Assert.False(result.IsValid);
        TestAssert.ContainsWildcardMatch(result.Errors, "*Cannot determine owner*");
    }

    /// <summary>
    /// L18 – ReversePostingAsync for a group assigns a new shared GroupId to all reversal postings.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldAssignSharedGroupId_ToAllReversalPostings()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var p1 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 7, 1), 100m, "G1", null, null, null);
        p1.SetGroup(groupId);
        var p2 = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 7, 1), -100m, "G2", null, null, null);
        p2.SetGroup(groupId);
        context.Postings.AddRange(p1, p2);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(p1.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, (result.CreatedReversalIds).Count());
        var reversals = await context.Postings
            .Where(p => result.CreatedReversalIds.Contains(p.Id))
            .ToListAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.All(reversals, r => Assert.NotEqual(Guid.Empty, r.GroupId));
        TestAssert.WithContext("all reversals share one GroupId", () => Assert.Single(reversals.Select(r => r.GroupId).Distinct()));
    }

    /// <summary>
    /// L19 – ReversePostingAsync books the reversal into a new StatementImport in the same account.
    /// The created StatementImport must reference the account of the original posting.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldBookReversalIntoSameAccount()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 250m, "AccountCheck");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        var reversalId = result.CreatedReversalIds.Single();
        var reversal = await context.Postings.FindAsync(new object?[] { reversalId }, TestContext.Current.CancellationToken);
        Assert.Equal(account.Id, reversal!.AccountId);
    }

    /// <summary>
    /// L20 – ReversePostingAsync on a solo posting (no GroupId) reverses exactly one posting.
    /// A posting created without SetGroup() is treated as ungrouped.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldReverseExactlyOnePosting_WhenPostingHasNoGroup()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        // Create a posting WITHOUT calling SetGroup – ungrouped
        var posting = new Posting(
            sourceId: Guid.NewGuid(),
            kind: PostingKind.Bank,
            accountId: account.Id,
            contactId: null,
            savingsPlanId: null,
            securityId: null,
            bookingDate: new DateTime(2025, 8, 1),
            amount: 75m,
            subject: "SoloPosing",
            recipientName: null,
            description: null,
            securitySubType: null);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result.ReversedPostingIds);
        Assert.Single(result.CreatedReversalIds);
    }

    /// <summary>
    /// L21 – GetRelatedPostingsAsync with GroupId == Guid.Empty must return an empty list,
    /// because a posting with no GroupId has no related postings.
    /// </summary>
    [Fact]
    public async Task GetRelatedPostingsAsync_ShouldReturnEmpty_WhenPostingHasGroupIdEmpty()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        // A posting whose GroupId is Guid.Empty (ungrouped, never had SetGroup called)
        var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 9, 1), 50m, "Solo", null, null, null);
        // A second ungrouped posting – the bug causes it to be returned as a "related" posting
        var unrelated = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, new DateTime(2025, 9, 1), 60m, "Unrelated", null, null, null);
        context.Postings.AddRange(posting, unrelated);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var related = await service.GetRelatedPostingsAsync(posting.Id, TestContext.Current.CancellationToken);

        // Assert – regression guard: the GroupId == Guid.Empty query must not match other ungrouped postings
        TestAssert.WithContext("a posting with no GroupId should have no related postings", () =>
            Assert.Empty(related));
    }

    /// <summary>
    /// L22 – When a bank posting is reversed together with a contact posting in the same group,
    /// the created StatementDraftEntry is assigned to the contact from the contact posting.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_StatementDraftEntry_ShouldAssignContact_FromContactPosting()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var contact = new FinanceManager.Domain.Contacts.Contact(OwnerId, "Test Contact", FinanceManager.Shared.Dtos.Contacts.ContactType.Self, null);
        context.Contacts.Add(contact);
        var contactId = contact.Id;

        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 3, 1), 200m, "Payment", null, null, null);
        bankPosting.SetGroup(groupId);

        var contactPosting = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contactId, null, null,
            new DateTime(2025, 3, 1), -200m, "Payment", null, null, null);
        contactPosting.SetGroup(groupId);

        context.Postings.AddRange(bankPosting, contactPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(bankPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert – draft entry must carry the contact assignment
        var draft = await context.StatementDrafts
            .Include(d => d.Entries)
            .FirstOrDefaultAsync(d => d.Id == result.StatementDraftId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
        var entry = draft!.Entries.Single();
        TestAssert.WithContext("contact must be derived from the related contact posting", () => Assert.Equal(contactId, entry.ContactId));
    }

    /// <summary>
    /// The contact derived from booked contact postings is system-generated provenance, not a user choice:
    /// the reversal draft entry must therefore remain non-manual and reclassifiable.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldMarkDerivedContactAutomaticAndAccounted_WhenContactPostingExists()
    {
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var contact = new FinanceManager.Domain.Contacts.Contact(OwnerId, "Test Contact", FinanceManager.Shared.Dtos.Contacts.ContactType.Self, null);
        context.Contacts.Add(contact);
        var contactId = contact.Id;
        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 3, 1), 200m, "Payment", null, null, null);
        bankPosting.SetGroup(groupId);
        var contactPosting = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contactId, null, null,
            new DateTime(2025, 3, 1), -200m, "Payment", null, null, null);
        contactPosting.SetGroup(groupId);
        context.Postings.AddRange(bankPosting, contactPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        var result = await service.ReversePostingAsync(bankPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        var draft = await context.StatementDrafts
            .Include(d => d.Entries)
            .FirstAsync(d => d.Id == result.StatementDraftId, cancellationToken: TestContext.Current.CancellationToken);
        var entry = draft.Entries.Single();
        Assert.Equal(contactId, entry.ContactId);
        Assert.False(entry.IsContactManual);
        Assert.Equal(FinanceManager.Shared.Dtos.Statements.StatementDraftEntryStatus.Accounted, entry.Status);
    }

    /// <summary>
    /// L23 – When a bank posting is reversed together with a savings plan posting in the same group,
    /// the created StatementDraftEntry is assigned to the savings plan.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_StatementDraftEntry_ShouldAssignSavingsPlan_FromSavingsPlanPosting()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var savingsPlan = new FinanceManager.Domain.Savings.SavingsPlan(OwnerId, "Test Plan", FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanType.Recurring, null, null, FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanInterval.Monthly);
        context.SavingsPlans.Add(savingsPlan);
        var savingsPlanId = savingsPlan.Id;

        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 4, 1), 150m, "Sparrate", null, null, null);
        bankPosting.SetGroup(groupId);

        var spPosting = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, savingsPlanId, null,
            new DateTime(2025, 4, 1), -150m, "Sparrate", null, null, null);
        spPosting.SetGroup(groupId);

        context.Postings.AddRange(bankPosting, spPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(bankPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        var draft = await context.StatementDrafts
            .Include(d => d.Entries)
            .FirstOrDefaultAsync(d => d.Id == result.StatementDraftId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
        var entry = draft!.Entries.Single();
        TestAssert.WithContext("savings plan must be derived from the related savings plan posting", () => Assert.Equal(savingsPlanId, entry.SavingsPlanId));
    }

    /// <summary>
    /// L24 – When a bank posting is reversed together with a security buy posting (with fees/taxes)
    /// in the same group, the created StatementDraftEntry carries the full security assignment.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_StatementDraftEntry_ShouldAssignSecurity_WithFeesAndTaxes()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var security = new FinanceManager.Domain.Securities.Security(OwnerId, "Test ETF", "DE000TEST001", null, null, "EUR", null);
        context.Securities.Add(security);
        var securityId = security.Id;

        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 5, 1), -1050m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);

        // Production shape: security/fee/tax postings carry no account reference
        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 5, 1), -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 10m);
        securityPosting.SetGroup(groupId);

        var feePosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 5, 1), -30m, "Ordergebühr", null, null, SecurityPostingSubType.Fee);
        feePosting.SetGroup(groupId);

        var taxPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 5, 1), -20m, "Kapitalertragsteuer", null, null, SecurityPostingSubType.Tax);
        taxPosting.SetGroup(groupId);

        context.Postings.AddRange(bankPosting, securityPosting, feePosting, taxPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act – reversal is requested directly on the account-less security posting
        var result = await service.ReversePostingAsync(securityPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        var draft = await context.StatementDrafts
            .Include(d => d.Entries)
            .FirstOrDefaultAsync(d => d.Id == result.StatementDraftId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
        var entry = draft!.Entries.Single();
        TestAssert.WithContext("security must be derived from the security posting", () => Assert.Equal(securityId, entry.SecurityId));
        Assert.Equal(SecurityTransactionType.Buy, entry.SecurityTransactionType);
        Assert.Equal(10m, entry.SecurityQuantity);
        TestAssert.WithContext("fee amount must be the absolute value of the fee posting", () => Assert.Equal(30m, entry.SecurityFeeAmount));
        TestAssert.WithContext("tax amount must be the absolute value of the tax posting", () => Assert.Equal(20m, entry.SecurityTaxAmount));
    }

    /// <summary>
    /// L25 – When the reversed group contains a security posting and a portfolio cache service is supplied,
    /// the portfolio analysis report cache for the owner is invalidated after a successful reversal.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldInvalidatePortfolioCache_WhenReversalIncludesSecurityPosting()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var security = new FinanceManager.Domain.Securities.Security(OwnerId, "Test ETF", "DE000TEST002", null, null, "EUR", null);
        context.Securities.Add(security);
        var securityId = security.Id;

        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 6, 1), -500m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);

        // Production shape: the security posting carries no account reference
        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 6, 1), -500m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 5m);
        securityPosting.SetGroup(groupId);

        context.Postings.AddRange(bankPosting, securityPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var portfolioCache = new Mock<IPortfolioAnalysisReportCacheService>();
        var service = CreateService(context, portfolioCache: portfolioCache.Object);

        // Act – reversal is requested directly on the account-less security posting
        await service.ReversePostingAsync(securityPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        portfolioCache.Verify(c => c.InvalidateCacheAsync(OwnerId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// L26 – When the reversed group contains no security posting, the portfolio analysis report cache
    /// must not be invalidated even though a cache service is supplied.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldNotInvalidatePortfolioCache_WhenReversalHasNoSecurityPosting()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 100m, "NoSecurity");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var portfolioCache = new Mock<IPortfolioAnalysisReportCacheService>();
        var service = CreateService(context, portfolioCache: portfolioCache.Object);

        // Act
        await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        portfolioCache.Verify(c => c.InvalidateCacheAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// L27 – When no portfolio cache service is supplied (optional dependency left at its default of <c>null</c>),
    /// reversing a security posting completes successfully without throwing.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ShouldNotThrow_WhenPortfolioCacheServiceIsNull()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var security = new FinanceManager.Domain.Securities.Security(OwnerId, "Test ETF", "DE000TEST003", null, null, "EUR", null);
        context.Securities.Add(security);
        var securityId = security.Id;

        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 6, 1), -500m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);

        // Production shape: the security posting carries no account reference
        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 6, 1), -500m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 5m);
        securityPosting.SetGroup(groupId);

        context.Postings.AddRange(bankPosting, securityPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = CreateService(context);

        // Act
        var act = async () => await service.ReversePostingAsync(securityPosting.Id, OwnerId);

        // Assert
        await TestAssert.DoesNotThrowAsync(act);
    }

    /// <summary>
    /// Issue #708: reversing a group whose trade/fee/tax postings all reference the same security must
    /// invalidate the return-analysis cache of exactly that security exactly once for the owner; no
    /// user-wide reset and no uninvolved security may be touched. Security postings are created without
    /// an account reference, matching the production booking shape.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_SecurityReversal_InvalidatesReturnCacheOnceForSecurityAndOwner()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var security = new FinanceManager.Domain.Securities.Security(OwnerId, "Test ETF", "DE000TEST708", null, null, "EUR", null);
        context.Securities.Add(security);
        var securityId = security.Id;
        var uninvolvedSecurityId = Guid.NewGuid();

        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 6, 1), -1050m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);

        var tradePosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 6, 1), -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 5m);
        tradePosting.SetGroup(groupId);

        var feePosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 6, 1), -30m, "Ordergebühr", null, null, SecurityPostingSubType.Fee);
        feePosting.SetGroup(groupId);

        var taxPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 6, 1), -20m, "Kapitalertragsteuer", null, null, SecurityPostingSubType.Tax);
        taxPosting.SetGroup(groupId);

        context.Postings.AddRange(bankPosting, tradePosting, feePosting, taxPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var returnAnalysis = new Mock<FinanceManager.Application.Securities.ReturnAnalysis.IReturnAnalysisService>();
        var service = CreateService(context, returnAnalysisService: returnAnalysis.Object);

        // Act
        await service.ReversePostingAsync(bankPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        returnAnalysis.Verify(r => r.InvalidateCacheAsync(securityId, OwnerId), Times.Once);
        returnAnalysis.Verify(r => r.InvalidateCacheAsync(uninvolvedSecurityId, It.IsAny<Guid>()), Times.Never);
        returnAnalysis.Verify(r => r.InvalidateAllUserCachesAsync(It.IsAny<Guid>()), Times.Never);
    }

    /// <summary>
    /// Issue #708 negative case: reversing a group without any security posting must not invalidate any
    /// security return-analysis cache — neither selectively nor via the user-wide reset.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ReversalWithoutSecurity_DoesNotInvalidateReturnCache()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 100m, "NoSecurity");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var returnAnalysis = new Mock<FinanceManager.Application.Securities.ReturnAnalysis.IReturnAnalysisService>();
        var service = CreateService(context, returnAnalysisService: returnAnalysis.Object);

        // Act
        await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        returnAnalysis.Verify(r => r.InvalidateCacheAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        returnAnalysis.Verify(r => r.InvalidateAllUserCachesAsync(It.IsAny<Guid>()), Times.Never);
    }
    /// <summary>
    /// Review-Nacharbeit Befund 2 (issue #708): wirft die Return-Cache-Invalidierung nach erfolgreichem
    /// Commit, muss das Storno dennoch persistent bleiben und die urspruengliche Cache-Ausnahme den Aufrufer
    /// erreichen - kein Rollback auf eine bereits committete Transaktion. Echte SQLite-Transaktionen, damit
    /// Commit/Rollback realistisch wirken.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_CommittedReversalSurvivesCacheInvalidationFailure()
    {
        // Arrange
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var security = new FinanceManager.Domain.Securities.Security(OwnerId, "Test ETF", "DE000TEST709", null, null, "EUR", null);
        context.Securities.Add(security);
        var securityId = security.Id;

        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 6, 1), -500m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);

        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 6, 1), -500m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 5m);
        securityPosting.SetGroup(groupId);

        context.Postings.AddRange(bankPosting, securityPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var returnAnalysis = new Mock<FinanceManager.Application.Securities.ReturnAnalysis.IReturnAnalysisService>();
        returnAnalysis
            .Setup(r => r.InvalidateCacheAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("cache backend down"));
        var service = CreateService(context, returnAnalysisService: returnAnalysis.Object);

        // Act
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ReversePostingAsync(bankPosting.Id, OwnerId, TestContext.Current.CancellationToken));

        // Assert: the original cache exception reaches the caller unmasked, and the committed reversal survives.
        Assert.Equal("cache backend down", ex.Message);
        var reversalCount = await context.Postings.CountAsync(p => p.ReversalForPostingId.HasValue, TestContext.Current.CancellationToken);
        Assert.Equal(2, reversalCount);
        var updatedBank = await context.Postings.FindAsync(new object?[] { bankPosting.Id }, TestContext.Current.CancellationToken);
        Assert.True(updatedBank!.IsReversed);
    }
}
