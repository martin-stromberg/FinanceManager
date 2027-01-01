using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Portfolio;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Savings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Postings;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.InMemory.Infrastructure.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Postings;

/// <summary>
/// Unit tests for <see cref="PostingReversalService"/> covering postings without <c>AccountId</c>
/// (production-shaped Security-, Contact- and SavingsPlan-postings) and the multi-stage owner resolution.
/// Each test uses a fresh InMemory database to avoid state leakage.
/// </summary>
public sealed class PostingReversalServiceTests_OwnerlessPostings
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
        IPortfolioAnalysisReportCacheService? portfolioCache = null)
    {
        var aggService = aggregateService ?? Mock.Of<IPostingAggregateService>();
        return new PostingReversalService(context, aggService, NullLogger<PostingReversalService>.Instance, portfolioCache);
    }

    private static Account CreateAccount(Guid ownerId)
    {
        return new Account(ownerId, AccountType.Giro, "Test Account", null, Guid.NewGuid());
    }

    private static Security CreateSecurity(Guid ownerId)
    {
        return new Security(ownerId, "Test ETF", "DE000TEST001", null, null, "EUR", null);
    }

    private static Contact CreateContact(Guid ownerId)
    {
        return new Contact(ownerId, "Test Contact", ContactType.Self, null);
    }

    private static SavingsPlan CreateSavingsPlan(Guid ownerId)
    {
        return new SavingsPlan(ownerId, "Test Plan", SavingsPlanType.Recurring, null, null, SavingsPlanInterval.Monthly);
    }

    private static Posting CreateBankPosting(Guid accountId, Guid groupId, decimal amount = -1050m, string subject = "ETF Kauf")
    {
        var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null,
            new DateTime(2025, 5, 1), amount, subject, null, null, null);
        posting.SetGroup(groupId);
        return posting;
    }

    /// <summary>
    /// Creates a production-shaped security booking group: one bank posting carrying the account plus
    /// security buy/fee/tax postings without <c>AccountId</c>, all sharing one <c>GroupId</c>.
    /// </summary>
    /// <param name="accountId">The account referenced by the bank posting of the group.</param>
    /// <param name="securityId">The security referenced by the buy/fee/tax postings of the group.</param>
    /// <param name="groupId">The shared posting group ID assigned to every created posting.</param>
    /// <returns>The postings of the group: bank posting, security buy, fee and tax posting.</returns>
    private static List<Posting> CreateSecurityGroupWithoutAccountOnSecurityPostings(Guid accountId, Guid securityId, Guid groupId)
    {
        var bankPosting = CreateBankPosting(accountId, groupId);

        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 5, 1), -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 10m);
        securityPosting.SetGroup(groupId);

        var feePosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 5, 1), -30m, "Ordergebühr", null, null, SecurityPostingSubType.Fee);
        feePosting.SetGroup(groupId);

        var taxPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 5, 1), -20m, "Kapitalertragsteuer", null, null, SecurityPostingSubType.Tax);
        taxPosting.SetGroup(groupId);

        return new List<Posting> { bankPosting, securityPosting, feePosting, taxPosting };
    }

    /// <summary>
    /// Regression test for the reported bug: reversing a security posting without <c>AccountId</c> must not
    /// fail with "Cannot determine owner" when the owning security exists and a bank posting of the same
    /// group provides the account. The whole group must be reversed and the reversal statement draft must
    /// be based on the bank posting's account.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_SecurityPostingWithoutAccountInBankGroup_DoesNotFailWithCannotDetermineOwner()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var security = CreateSecurity(OwnerId);
        context.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var postings = CreateSecurityGroupWithoutAccountOnSecurityPostings(account.Id, security.Id, groupId);
        context.Postings.AddRange(postings);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var securityPosting = postings[1];
        var service = CreateService(context);

        // Act – reversal is requested directly on the account-less security posting
        var result = await service.ReversePostingAsync(securityPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert – the whole group is reversed with negated amounts in one shared new group
        Assert.Equal(4, result.ReversedPostingIds.Count);
        Assert.Equal(4, result.CreatedReversalIds.Count);
        var reversals = await context.Postings
            .Where(p => result.CreatedReversalIds.Contains(p.Id))
            .ToListAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.All(reversals, r => Assert.True(r.Amount > 0m));
        Assert.Single(reversals.Select(r => r.GroupId).Distinct());
        Assert.All(postings, p => Assert.True(p.IsReversed));

        // The reversal statement draft is based on the bank posting's account
        var draft = await context.StatementDrafts
            .Include(d => d.Entries)
            .FirstOrDefaultAsync(d => d.Id == result.StatementDraftId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
        Assert.Equal(account.Id, draft!.DetectedAccountId);
    }

    /// <summary>
    /// The validate-path returns a valid result for a production-shaped security posting without
    /// <c>AccountId</c> instead of throwing the owner resolution exception.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_SecurityPostingWithoutAccountInBankGroup_ReturnsValid()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var security = CreateSecurity(OwnerId);
        context.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var postings = CreateSecurityGroupWithoutAccountOnSecurityPostings(account.Id, security.Id, groupId);
        context.Postings.AddRange(postings);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var validation = await service.CanReverseAsync(postings[1].Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(validation.IsValid);
        Assert.Empty(validation.Errors);
    }

    /// <summary>
    /// Owner resolution through <c>Contact.OwnerUserId</c>: a contact posting without <c>AccountId</c>
    /// in a bank group can be reversed directly and the whole group is counter-booked.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_ContactPostingWithoutAccountInBankGroup_ReversesGroup()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var contact = CreateContact(OwnerId);
        context.Contacts.Add(contact);

        var groupId = Guid.NewGuid();
        var bankPosting = CreateBankPosting(account.Id, groupId, 200m, "Payment");
        var contactPosting = new Posting(Guid.NewGuid(), PostingKind.Contact, null, contact.Id, null, null,
            new DateTime(2025, 3, 1), -200m, "Payment", null, null, null);
        contactPosting.SetGroup(groupId);
        context.Postings.AddRange(bankPosting, contactPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act – reversal is requested directly on the account-less contact posting
        var result = await service.ReversePostingAsync(contactPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, result.ReversedPostingIds.Count);
        Assert.Equal(2, result.CreatedReversalIds.Count);
        Assert.True(bankPosting.IsReversed);
        Assert.True(contactPosting.IsReversed);
    }

    /// <summary>
    /// Owner resolution through <c>SavingsPlan.OwnerUserId</c>: a savings plan posting without
    /// <c>AccountId</c> in a bank group can be reversed directly and the whole group is counter-booked.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_SavingsPlanPostingWithoutAccountInBankGroup_ReversesGroup()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var savingsPlan = CreateSavingsPlan(OwnerId);
        context.SavingsPlans.Add(savingsPlan);

        var groupId = Guid.NewGuid();
        var bankPosting = CreateBankPosting(account.Id, groupId, 150m, "Sparrate");
        var spPosting = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, savingsPlan.Id, null,
            new DateTime(2025, 4, 1), -150m, "Sparrate", null, null, null);
        spPosting.SetGroup(groupId);
        context.Postings.AddRange(bankPosting, spPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act – reversal is requested directly on the account-less savings plan posting
        var result = await service.ReversePostingAsync(spPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, result.ReversedPostingIds.Count);
        Assert.Equal(2, result.CreatedReversalIds.Count);
        Assert.True(bankPosting.IsReversed);
        Assert.True(spPosting.IsReversed);
    }

    /// <summary>
    /// Fail-closed owner resolution: when the direct target entity of a posting reference no longer
    /// exists, the group can no longer be verified completely and the reversal is rejected with the
    /// OwnerNotResolvable kind — the missing entity is never silently skipped, because a partially
    /// verifiable group must not authorize the mutation of all its members.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_UnresolvableDirectEntity_FailsClosedDespiteResolvableBankOwner()
    {
        // Arrange – the referenced security is never added to the context (missing target entity)
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);

        var groupId = Guid.NewGuid();
        var bankPosting = CreateBankPosting(account.Id, groupId, -500m, "ETF Kauf");
        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, Guid.NewGuid(),
            new DateTime(2025, 6, 1), -500m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 5m);
        securityPosting.SetGroup(groupId);
        context.Postings.AddRange(bankPosting, securityPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var validation = await service.CanReverseAsync(securityPosting.Id, OwnerId, TestContext.Current.CancellationToken);
        var act = async () => await service.ReversePostingAsync(securityPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert – validation fails closed and no group member is mutated
        Assert.False(validation.IsValid);
        Assert.Contains(Shared.Dtos.Postings.ReversalValidationErrorKind.OwnerNotResolvable, validation.ErrorKinds);
        await Assert.ThrowsAnyAsync<InvalidOperationException>(act);
        Assert.False(bankPosting.IsReversed);
        Assert.False(securityPosting.IsReversed);
        Assert.Equal(2, await context.Postings.CountAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// An ungrouped savings plan actual report without any bank posting is owner-resolvable but not
    /// reversible, because no reversal statement draft basis exists (confirmed scope exclusion).
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_UngroupedSavingsPlanActualReportWithoutBankPosting_ReturnsInvalid()
    {
        // Arrange
        await using var context = CreateContext();
        var savingsPlan = CreateSavingsPlan(OwnerId);
        context.SavingsPlans.Add(savingsPlan);

        var posting = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, savingsPlan.Id, null,
            new DateTime(2025, 7, 1), 1000m, "Istmeldung", null, null, null);
        posting.SetSavingsPlanSubType(SavingsPlanPostingSubType.ActualReport);
        // intentionally ungrouped: no SetGroup call, no bank posting anywhere
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var validation = await service.CanReverseAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(validation.IsValid);
        TestAssert.ContainsWildcardMatch(validation.Errors, "*no bank posting*");
    }

    /// <summary>
    /// Reversing an ungrouped savings plan actual report without a bank posting is rejected cleanly:
    /// the original stays unchanged and neither reversal postings nor a draft are created.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_UngroupedSavingsPlanActualReportWithoutBankPosting_DoesNotCreatePartialReversal()
    {
        // Arrange
        await using var context = CreateContext();
        var savingsPlan = CreateSavingsPlan(OwnerId);
        context.SavingsPlans.Add(savingsPlan);

        var posting = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, savingsPlan.Id, null,
            new DateTime(2025, 7, 1), 1000m, "Istmeldung", null, null, null);
        posting.SetSavingsPlanSubType(SavingsPlanPostingSubType.ActualReport);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var act = async () => await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        await Assert.ThrowsAnyAsync<InvalidOperationException>(act);
        Assert.False(posting.IsReversed);
        Assert.Equal(1, await context.Postings.CountAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await context.StatementDrafts.ToListAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// The reversal statement draft mirrors the bank posting of the group (account, amount, subject, date),
    /// not the requested account-less security posting; the group-based security assignment incl. fee/tax
    /// is preserved.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_StatementDraftMirrorsGroupBankPosting_WhenSecurityPostingWasRequested()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var security = CreateSecurity(OwnerId);
        context.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var postings = CreateSecurityGroupWithoutAccountOnSecurityPostings(account.Id, security.Id, groupId);
        context.Postings.AddRange(postings);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var securityPosting = postings[1];
        var service = CreateService(context);

        // Act
        var result = await service.ReversePostingAsync(securityPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert – draft mirrors the bank posting of the group
        var draft = await context.StatementDrafts
            .Include(d => d.Entries)
            .FirstOrDefaultAsync(d => d.Id == result.StatementDraftId, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(draft);
        Assert.Equal(account.Id, draft!.DetectedAccountId);
        var entry = draft.Entries.Single();
        Assert.Equal(-1050m, entry.Amount);
        Assert.Equal("ETF Kauf", entry.Subject);
        Assert.Equal(new DateTime(2025, 5, 1), entry.BookingDate);
        // group-based security assignment incl. fee/tax is preserved
        Assert.Equal(security.Id, entry.SecurityId);
        Assert.Equal(SecurityTransactionType.Buy, entry.SecurityTransactionType);
        Assert.Equal(30m, entry.SecurityFeeAmount);
        Assert.Equal(20m, entry.SecurityTaxAmount);
    }

    /// <summary>
    /// Direct reversal of an account-less security posting invalidates the portfolio analysis cache
    /// for the owner after success.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_DirectSecurityPostingInvalidatesPortfolioCache()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var security = CreateSecurity(OwnerId);
        context.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var postings = CreateSecurityGroupWithoutAccountOnSecurityPostings(account.Id, security.Id, groupId);
        context.Postings.AddRange(postings);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var portfolioCache = new Mock<IPortfolioAnalysisReportCacheService>();
        var service = CreateService(context, portfolioCache: portfolioCache.Object);

        // Act
        await service.ReversePostingAsync(postings[1].Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        portfolioCache.Verify(c => c.InvalidateCacheAsync(OwnerId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
