using FinanceManager.Application.Aggregates;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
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
/// Owner-consistency tests for <see cref="PostingReversalService"/>: mixed or contradictory ownership
/// across posting references and posting groups must fail closed instead of authorizing one partial owner.
/// </summary>
public sealed class PostingReversalServiceTests_OwnerConsistency
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");
    private static readonly Guid OtherOwnerId = new("22222222-0000-0000-0000-000000000002");

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options);
    }

    private static PostingReversalService CreateService(AppDbContext context)
    {
        return new PostingReversalService(context, Mock.Of<IPostingAggregateService>(), NullLogger<PostingReversalService>.Instance);
    }

    private static Account CreateAccount(Guid ownerId)
    {
        return new Account(ownerId, AccountType.Giro, "Test Account", null, Guid.NewGuid());
    }

    private static Security CreateSecurity(Guid ownerId)
    {
        return new Security(ownerId, "Test ETF", $"DE{Guid.NewGuid():N}".Substring(0, 12), null, null, "EUR", null);
    }

    private static Posting CreateBankPosting(Guid accountId, Guid groupId)
    {
        var posting = new Posting(Guid.NewGuid(), PostingKind.Bank, accountId, null, null, null,
            new DateTime(2025, 5, 1), -1050m, "ETF Kauf", null, null, null);
        posting.SetGroup(groupId);
        return posting;
    }

    private static Posting CreateSecurityPosting(Guid securityId, Guid groupId)
    {
        var posting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, securityId,
            new DateTime(2025, 5, 1), -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 10m);
        posting.SetGroup(groupId);
        return posting;
    }

    /// <summary>
    /// A group whose bank posting belongs to another user than the security posting must not validate
    /// as reversible for the security owner.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_GroupMembersOwnedByDifferentUsers_ReturnsInvalid()
    {
        // Arrange
        await using var context = CreateContext();
        var ownerAccount = CreateAccount(OtherOwnerId);
        context.Accounts.Add(ownerAccount);
        var ownerSecurity = CreateSecurity(OwnerId);
        context.Securities.Add(ownerSecurity);

        var groupId = Guid.NewGuid();
        var bankPosting = CreateBankPosting(ownerAccount.Id, groupId);
        var securityPosting = CreateSecurityPosting(ownerSecurity.Id, groupId);
        context.Postings.AddRange(bankPosting, securityPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var validation = await service.CanReverseAsync(securityPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(validation.IsValid);
    }

    /// <summary>
    /// A mixed-owner group must fail closed without reversing any member, even when the requested
    /// account-less posting itself resolves to the calling owner.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_GroupMembersOwnedByDifferentUsers_DoesNotReverseAnyMember()
    {
        // Arrange
        await using var context = CreateContext();
        var foreignAccount = CreateAccount(OtherOwnerId);
        context.Accounts.Add(foreignAccount);
        var ownerSecurity = CreateSecurity(OwnerId);
        context.Securities.Add(ownerSecurity);

        var groupId = Guid.NewGuid();
        var bankPosting = CreateBankPosting(foreignAccount.Id, groupId);
        var securityPosting = CreateSecurityPosting(ownerSecurity.Id, groupId);
        context.Postings.AddRange(bankPosting, securityPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var act = async () => await service.ReversePostingAsync(securityPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        await Assert.ThrowsAnyAsync<InvalidOperationException>(act);
        Assert.False(bankPosting.IsReversed);
        Assert.False(securityPosting.IsReversed);
        Assert.Equal(2, await context.Postings.CountAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Contradictory owners of multiple references on the requested posting itself must fail closed
    /// instead of using only the first resolvable reference.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_RequestedPostingReferencesDifferentOwners_ReturnsInvalid()
    {
        // Arrange
        await using var context = CreateContext();
        var ownerAccount = CreateAccount(OwnerId);
        var foreignAccount = CreateAccount(OtherOwnerId);
        context.Accounts.AddRange(ownerAccount, foreignAccount);
        var foreignSecurity = CreateSecurity(OtherOwnerId);
        context.Securities.Add(foreignSecurity);

        var groupId = Guid.NewGuid();
        var bankPosting = CreateBankPosting(ownerAccount.Id, groupId);
        var contradictoryPosting = new Posting(Guid.NewGuid(), PostingKind.Security, ownerAccount.Id, null, null, foreignSecurity.Id,
            new DateTime(2025, 5, 1), -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 10m);
        contradictoryPosting.SetGroup(groupId);
        context.Postings.AddRange(bankPosting, contradictoryPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var validation = await service.CanReverseAsync(contradictoryPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(validation.IsValid);
    }

    /// <summary>
    /// A reference whose target entity no longer exists must fail closed with the machine-readable
    /// OwnerNotResolvable kind, even when every resolvable reference consistently belongs to the caller.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_UnresolvableReferenceInGroup_ReturnsInvalidWithOwnerNotResolvableKind()
    {
        // Arrange
        await using var context = CreateContext();
        var ownerAccount = CreateAccount(OwnerId);
        context.Accounts.Add(ownerAccount);

        var groupId = Guid.NewGuid();
        var bankPosting = CreateBankPosting(ownerAccount.Id, groupId);
        // Security posting referencing a security that does not exist (anymore) in the database
        var orphanSecurityPosting = CreateSecurityPosting(Guid.NewGuid(), groupId);
        context.Postings.AddRange(bankPosting, orphanSecurityPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var validation = await service.CanReverseAsync(bankPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(validation.IsValid);
        Assert.Contains(Shared.Dtos.Postings.ReversalValidationErrorKind.OwnerNotResolvable, validation.ErrorKinds);
    }

    /// <summary>
    /// Regression test for the cross-tenant group collision attack: two users imported the same backup
    /// and therefore share GroupIds. After the foreign user deleted their master data, the foreign
    /// references can no longer be resolved. The caller must not be able to reverse their own posting,
    /// because the group can no longer be verified completely — and the foreign members must stay untouched.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_SharedGroupIdWithDeletedForeignEntities_DoesNotReverseAnyMember()
    {
        // Arrange
        await using var context = CreateContext();
        var ownerAccount = CreateAccount(OwnerId);
        context.Accounts.Add(ownerAccount);

        var sharedGroupId = Guid.NewGuid();
        var ownBankPosting = CreateBankPosting(ownerAccount.Id, sharedGroupId);
        // Foreign posting from the colliding import: its security entity was deleted by the foreign user
        var foreignSecurityPosting = CreateSecurityPosting(Guid.NewGuid(), sharedGroupId);
        // Foreign bank posting of the colliding group: its account entity was deleted as well
        var foreignBankPosting = CreateBankPosting(Guid.NewGuid(), sharedGroupId);
        context.Postings.AddRange(ownBankPosting, foreignSecurityPosting, foreignBankPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var act = async () => await service.ReversePostingAsync(ownBankPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        await Assert.ThrowsAnyAsync<InvalidOperationException>(act);
        Assert.False(ownBankPosting.IsReversed);
        Assert.False(foreignSecurityPosting.IsReversed);
        Assert.False(foreignBankPosting.IsReversed);
        Assert.Equal(3, await context.Postings.CountAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Ownerless references must fail closed even when the remaining resolvable owner is the caller:
    /// a partially verifiable group is never enough to authorize the mutation of all its members.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_OwnGroupWithDeletedContactReference_FailsClosed()
    {
        // Arrange
        await using var context = CreateContext();
        var ownerAccount = CreateAccount(OwnerId);
        context.Accounts.Add(ownerAccount);

        var groupId = Guid.NewGuid();
        var bankPosting = CreateBankPosting(ownerAccount.Id, groupId);
        // Contact posting whose contact entity was deleted after the posting was created
        var orphanContactPosting = new Posting(Guid.NewGuid(), PostingKind.Contact, null, Guid.NewGuid(), null, null,
            new DateTime(2025, 5, 1), -50m, "Kontaktbuchung", null, null, null);
        orphanContactPosting.SetGroup(groupId);
        context.Postings.AddRange(bankPosting, orphanContactPosting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var validation = await service.CanReverseAsync(bankPosting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(validation.IsValid);
        Assert.Contains(Shared.Dtos.Postings.ReversalValidationErrorKind.OwnerNotResolvable, validation.ErrorKinds);
    }
}
