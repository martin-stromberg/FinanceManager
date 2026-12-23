using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="EffectiveSecurityTransactionService"/> covering ownership scoping and
/// consistency between loading all securities and loading a single one.
/// </summary>
public sealed class EffectiveSecurityTransactionServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly EffectiveSecurityTransactionService _sut;

    /// <summary>Sets up a fresh in-memory database and the service under test.</summary>
    public EffectiveSecurityTransactionServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);
        _sut = new EffectiveSecurityTransactionService(_db, NullLogger<EffectiveSecurityTransactionService>.Instance);
    }

    /// <summary>Releases the in-memory <see cref="AppDbContext"/> used by each test.</summary>
    public void Dispose() => _db.Dispose();

    private User CreateUser()
    {
        var user = new User($"user-{Guid.NewGuid():N}", "hash");
        _db.Users.Add(user);
        return user;
    }

    private Security CreateSecurity(Guid ownerUserId, string name)
    {
        var security = new Security(ownerUserId, name, name.ToUpperInvariant(), null, null, "EUR", null);
        _db.Securities.Add(security);
        return security;
    }

    private Posting CreateBuy(Guid securityId, DateTime date, decimal amount, decimal quantity)
    {
        var posting = SecurityReversalTestData.CreatePosting(securityId, date, SecurityPostingSubType.Buy, amount, quantity);
        _db.Postings.Add(posting);
        return posting;
    }

    /// <summary>A user must never see another user's security postings, even when loading without a security filter.</summary>
    [Fact]
    public async Task LoadAsync_ShouldReturnOnlyOwnSecurities_WhenOtherUserHasPostings()
    {
        var owner = CreateUser();
        var otherUser = CreateUser();
        var ownSecurity = CreateSecurity(owner.Id, "Owned");
        var otherSecurity = CreateSecurity(otherUser.Id, "NotOwned");
        CreateBuy(ownSecurity.Id, new DateTime(2025, 1, 1), -600m, 60m);
        CreateBuy(otherSecurity.Id, new DateTime(2025, 1, 1), -600m, 60m);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await _sut.LoadAsync(owner.Id, securityId: null, TestContext.Current.CancellationToken);

        Assert.Single(result);
        Assert.True(result.ContainsKey(ownSecurity.Id));
    }

    /// <summary>Loading for a single security returns the exact same effective transactions, eliminated-pair
    /// counts and inconsistencies as loading for all securities of that owner. The security has both a fully
    /// consistent reversal pair (eliminated) and an unlinked reversal remainder (reported), so neither
    /// diagnostic is trivially empty on both sides.</summary>
    [Fact]
    public async Task LoadAsync_ShouldReturnSameResult_WhenLoadedForAllOrSingleSecurity()
    {
        var owner = CreateUser();
        var security = CreateSecurity(owner.Id, "Apple");
        CreateBuy(security.Id, new DateTime(2025, 1, 1), -600m, 60m);
        var (faultyBuy, reversal) = SecurityReversalTestData.CreateLinkedPair(
            security.Id, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -500m, 50m, owner.Id);
        _db.Postings.Add(faultyBuy);
        _db.Postings.Add(reversal);
        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, new DateTime(2025, 1, 3), 100m, 10m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var all = await _sut.LoadAsync(owner.Id, securityId: null, TestContext.Current.CancellationToken);
        var single = await _sut.LoadAsync(owner.Id, security.Id, TestContext.Current.CancellationToken);

        var fromAll = all[security.Id];
        var fromSingle = single[security.Id];
        Assert.Single(fromAll.ActiveTransactions);
        Assert.Single(fromSingle.ActiveTransactions);
        Assert.Equal(fromAll.ActiveTransactions[0].Id, fromSingle.ActiveTransactions[0].Id);
        Assert.Equal(fromAll.ActiveTransactions[0].Amount, fromSingle.ActiveTransactions[0].Amount);
        Assert.Equal(fromAll.ActiveTransactions[0].Quantity, fromSingle.ActiveTransactions[0].Quantity);
        Assert.Equal(1, fromAll.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Equal(fromAll.EliminatedPairCounts, fromSingle.EliminatedPairCounts);
        Assert.Single(fromAll.Inconsistencies);
        Assert.Equal(fromAll.Inconsistencies.Count, fromSingle.Inconsistencies.Count);
    }

    /// <summary>When a security's resolved transactions contain any inconsistency, the service logs a warning
    /// naming the security and the inconsistency count, so the condition is observable in production logs.</summary>
    [Fact]
    public async Task LoadAsync_ShouldLogWarning_WhenInconsistenciesExist()
    {
        var owner = CreateUser();
        var security = CreateSecurity(owner.Id, "Apple");
        CreateBuy(security.Id, new DateTime(2025, 1, 1), -600m, 60m);
        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(security.Id, new DateTime(2025, 1, 2), 100m, 10m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var loggerMock = new Mock<ILogger<EffectiveSecurityTransactionService>>();
        var sut = new EffectiveSecurityTransactionService(_db, loggerMock.Object);

        await sut.LoadAsync(owner.Id, securityId: null, TestContext.Current.CancellationToken);

        loggerMock.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
