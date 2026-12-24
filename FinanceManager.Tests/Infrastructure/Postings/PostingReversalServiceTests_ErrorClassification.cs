using FinanceManager.Application.Aggregates;
using FinanceManager.Application.Postings;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Postings;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.InMemory.Infrastructure.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Postings;

/// <summary>
/// Machine-readable error classification tests for <see cref="PostingReversalService"/>: validation
/// failures carry a stable <see cref="ReversalValidationErrorKind"/> per error, and the already-reversed
/// execution failure surfaces as the type-safe <see cref="PostingAlreadyReversedException"/>.
/// </summary>
public sealed class PostingReversalServiceTests_ErrorClassification
{
    private static readonly Guid OwnerId = new("11111111-0000-0000-0000-000000000001");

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
    /// The validation result for a missing posting carries the machine-readable NotFound kind.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_WhenPostingNotFound_ReportsNotFoundKind()
    {
        // Arrange
        await using var context = CreateContext();
        var service = CreateService(context);

        // Act
        var result = await service.CanReverseAsync(Guid.NewGuid(), OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(result.Errors.Count, result.ErrorKinds.Count);
        Assert.Contains(ReversalValidationErrorKind.NotFound, result.ErrorKinds);
    }

    /// <summary>
    /// The validation result for an already reversed posting carries the machine-readable AlreadyReversed kind.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_WhenAlreadyReversed_ReportsAlreadyReversedKind()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 100m, "Original");
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);
        await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Act
        var result = await service.CanReverseAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(result.Errors.Count, result.ErrorKinds.Count);
        Assert.Contains(ReversalValidationErrorKind.AlreadyReversed, result.ErrorKinds);
    }

    /// <summary>
    /// The validation result for a foreign-owned posting carries the machine-readable NotAuthorized kind.
    /// </summary>
    [Fact]
    public async Task CanReverseAsync_WhenUserIsNotOwner_ReportsNotAuthorizedKind()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 100m);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);

        // Act
        var result = await service.CanReverseAsync(posting.Id, Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(ReversalValidationErrorKind.NotAuthorized, result.ErrorKinds);
    }

    /// <summary>
    /// Reversing an already reversed posting throws the type-safe exception so consumers can classify
    /// the failure without matching message texts.
    /// </summary>
    [Fact]
    public async Task ReversePostingAsync_WhenAlreadyReversed_ThrowsPostingAlreadyReversedException()
    {
        // Arrange
        await using var context = CreateContext();
        var account = CreateAccount(OwnerId);
        context.Accounts.Add(account);
        var posting = CreatePosting(account.Id, 50m);
        context.Postings.Add(posting);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = CreateService(context);
        await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Act
        var act = async () => await service.ReversePostingAsync(posting.Id, OwnerId, TestContext.Current.CancellationToken);

        // Assert
        await Assert.ThrowsAsync<PostingAlreadyReversedException>(act);
    }
}
