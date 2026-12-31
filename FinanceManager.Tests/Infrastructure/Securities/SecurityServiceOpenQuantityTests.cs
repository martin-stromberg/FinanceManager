using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Securities;
using FinanceManager.Infrastructure.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Infrastructure.Securities;

/// <summary>
/// Verifies that <see cref="SecurityService"/> exposes the same canonical reversal-resolved position
/// quantity in list and detail APIs that the return-analysis and portfolio-report chains calculate.
/// </summary>
public sealed class SecurityServiceOpenQuantityTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly SecurityService _sut;
    private readonly User _owner;
    private readonly Security _security;

    /// <summary>Creates an isolated in-memory database with one owner and one security.</summary>
    public SecurityServiceOpenQuantityTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        _db = new AppDbContext(options);
        _sut = new SecurityService(
            _db,
            new EffectiveSecurityTransactionService(_db, NullLogger<EffectiveSecurityTransactionService>.Instance));
        _owner = new User($"owner-{Guid.NewGuid():N}", "hash", true);
        _db.Users.Add(_owner);
        _db.SaveChanges();
        _security = new Security(_owner.Id, "Canonical", "CANON", null, null, "EUR", null);
        _db.Securities.Add(_security);
        _db.SaveChanges();
    }

    /// <summary>Disposes the in-memory database context.</summary>
    public void Dispose() => _db.Dispose();

    /// <summary>A consistent reversal pair cancels out before the position quantity is calculated.</summary>
    [Fact]
    public async Task GetAsync_ShouldExcludeConsistentReversalPair_FromOpenQuantity()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        var (faultyBuy, reversal) = SecurityReversalTestData.CreateLinkedPair(
            _security.Id, date, SecurityPostingSubType.Buy, -500m, 50m, _owner.Id);
        _db.Postings.Add(faultyBuy);
        _db.Postings.Add(reversal);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Buy, -600m, 60m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var dto = await _sut.GetAsync(_security.Id, _owner.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(dto);
        Assert.Equal(60m, dto.OpenQuantity);
    }

    /// <summary>A one-sided inconsistent reversal remains effective; its signed negative buy quantity is not removed or trimmed.</summary>
    [Fact]
    public async Task ListAsync_ShouldKeepInconsistentOneSidedReversalEffective()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        var original = SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Buy, -600m, 60m);
        var reversal = SecurityReversalTestData.CreatePosting(_security.Id, date.AddDays(1), SecurityPostingSubType.Buy, 500m, -50m);
        reversal.SetReversalFor(original);
        _db.Postings.Add(original);
        _db.Postings.Add(reversal);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var list = await _sut.ListAsync(_owner.Id, true, TestContext.Current.CancellationToken);

        var dto = Assert.Single(list);
        Assert.Equal(10m, dto.OpenQuantity);
    }

    /// <summary>An unlinked negative reversal buy remains effective and contributes with its sign.</summary>
    [Fact]
    public async Task GetAsync_ShouldIncludeUnlinkedNegativeReversalBuy_WithSignedQuantity()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Buy, -1_000m, 100m));
        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(_security.Id, date.AddDays(1), 600m, 60m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var dto = await _sut.GetAsync(_security.Id, _owner.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(dto);
        Assert.Equal(40m, dto.OpenQuantity);
    }

    /// <summary>An oversell is preserved as a negative booking inconsistency instead of being clamped.</summary>
    [Fact]
    public async Task GetAsync_ShouldPreserveNegativeOpenQuantity_WhenSellExceedsBuy()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Buy, -500m, 5m));
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date.AddDays(1), SecurityPostingSubType.Sell, 1_000m, 10m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var dto = await _sut.GetAsync(_security.Id, _owner.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(dto);
        Assert.Equal(-5m, dto.OpenQuantity);
    }

    /// <summary>A sell before a same-sized later buy creates a phantom position, which is displayed as zero.</summary>
    [Fact]
    public async Task GetAsync_ShouldReturnZero_ForPhantomPosition()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Sell, 1_000m, 10m));
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date.AddDays(1), SecurityPostingSubType.Buy, -1_000m, 10m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var dto = await _sut.GetAsync(_security.Id, _owner.Id, TestContext.Current.CancellationToken);

        Assert.NotNull(dto);
        Assert.Equal(0m, dto.OpenQuantity);
    }

    /// <summary>Archiving is blocked for negative position inconsistencies just as it is for positive holdings.</summary>
    [Fact]
    public async Task ArchiveAsync_ShouldThrow_WhenOpenQuantityIsNegative()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Buy, -500m, 5m));
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date.AddDays(1), SecurityPostingSubType.Sell, 1_000m, 10m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.ArchiveAsync(_security.Id, _owner.Id, TestContext.Current.CancellationToken));
    }

    /// <summary>A phantom position has displayed quantity zero and therefore does not block archiving.</summary>
    [Fact]
    public async Task ArchiveAsync_ShouldSucceed_WhenOnlyPhantomPositionRemains()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Sell, 1_000m, 10m));
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date.AddDays(1), SecurityPostingSubType.Buy, -1_000m, 10m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var archived = await _sut.ArchiveAsync(_security.Id, _owner.Id, TestContext.Current.CancellationToken);

        Assert.True(archived);
        Assert.False(_security.IsActive);
    }

    /// <summary>Archiving is also blocked for a regular positive holding.</summary>
    [Fact]
    public async Task ArchiveAsync_ShouldThrow_WhenOpenQuantityIsPositive()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Buy, -500m, 5m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.ArchiveAsync(_security.Id, _owner.Id, TestContext.Current.CancellationToken));
    }

    /// <summary>The batched list path calculates each security independently from the shared effective basis.</summary>
    [Fact]
    public async Task ListAsync_ShouldCalculateIndependentCanonicalQuantities_ForMultipleSecurities()
    {
        var date = DateTime.UtcNow.Date.AddMonths(-2);
        var secondSecurity = new Security(_owner.Id, "Second", "SECOND", null, null, "EUR", null);
        _db.Securities.Add(secondSecurity);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        _db.Postings.Add(SecurityReversalTestData.CreatePosting(_security.Id, date, SecurityPostingSubType.Buy, -1_000m, 100m));
        _db.Postings.Add(SecurityReversalTestData.CreateUnlinkedReversalBuy(_security.Id, date.AddDays(1), 600m, 60m));
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(secondSecurity.Id, date, SecurityPostingSubType.Buy, -500m, 5m));
        _db.Postings.Add(SecurityReversalTestData.CreatePosting(secondSecurity.Id, date.AddDays(1), SecurityPostingSubType.Sell, 1_000m, 10m));
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var list = await _sut.ListAsync(_owner.Id, true, TestContext.Current.CancellationToken);

        Assert.Equal(2, list.Count);
        Assert.Equal(40m, list.Single(d => d.Id == _security.Id).OpenQuantity);
        Assert.Equal(-5m, list.Single(d => d.Id == secondSecurity.Id).OpenQuantity);
    }

    /// <summary>The batched list path resolves category names for multiple categorized securities without per-entity parallel context use.</summary>
    [Fact]
    public async Task ListAsync_ShouldResolveCategoryNames_ForMultipleCategorizedSecurities()
    {
        var firstCategory = new SecurityCategory(_owner.Id, "First category");
        var secondCategory = new SecurityCategory(_owner.Id, "Second category");
        _db.SecurityCategories.Add(firstCategory);
        _db.SecurityCategories.Add(secondCategory);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        _security.Update(_security.Name, _security.Identifier, _security.Description, _security.AlphaVantageCode, _security.CurrencyCode, firstCategory.Id);
        var secondSecurity = new Security(_owner.Id, "Second categorized", "SECOND-CAT", null, null, "EUR", secondCategory.Id);
        _db.Securities.Add(secondSecurity);
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var list = await _sut.ListAsync(_owner.Id, true, TestContext.Current.CancellationToken);

        Assert.Equal(2, list.Count);
        Assert.Equal(firstCategory.Name, list.Single(d => d.Id == _security.Id).CategoryName);
        Assert.Equal(secondCategory.Name, list.Single(d => d.Id == secondSecurity.Id).CategoryName);
    }

}
