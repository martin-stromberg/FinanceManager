using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Securities;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.Infrastructure.Securities;

/// <summary>
/// Tests persistence, normalization, owner scoping, upsert semantics and validation of
/// <see cref="ManualCurrencyExchangeRateService"/>.
/// </summary>
public sealed class ManualCurrencyExchangeRateServiceTests
{
    private static (AppDbContext Db, ManualCurrencyExchangeRateService Sut) CreateSut()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        return (db, new ManualCurrencyExchangeRateService(db));
    }

    /// <summary>
    /// Verifies that a new valid rate is persisted normalized and scoped to the requesting owner.
    /// </summary>
    [Fact]
    public async Task UpsertAsync_NewRate_PersistsUserScopedRate()
    {
        var (db, sut) = CreateSut();
        await using var _ = db;
        var owner = Guid.NewGuid();
        var date = DateTime.Today.AddDays(-2);

        var saved = await sut.UpsertAsync(owner, new ManualCurrencyExchangeRateRequest { CurrencyCode = "usd", Date = date, RatePerEur = 1.25m }, CancellationToken.None);

        Assert.Equal(owner, db.ManualCurrencyExchangeRates.Single().OwnerUserId);
        Assert.Equal("USD", saved.CurrencyCode);
        Assert.Equal(date.Date, saved.Date);
        Assert.Equal(1.25m, saved.RatePerEur);
    }

    /// <summary>
    /// Verifies that upserting the same owner/currency/date updates the existing row instead of duplicating it.
    /// </summary>
    [Fact]
    public async Task UpsertAsync_ExistingRate_UpdatesInsteadOfDuplicating()
    {
        var (db, sut) = CreateSut();
        await using var _ = db;
        var owner = Guid.NewGuid();
        var date = DateTime.Today.AddDays(-2);
        var request = new ManualCurrencyExchangeRateRequest { CurrencyCode = "USD", Date = date, RatePerEur = 1.25m };
        var first = await sut.UpsertAsync(owner, request, CancellationToken.None);

        var second = await sut.UpsertAsync(owner, new ManualCurrencyExchangeRateRequest { CurrencyCode = "USD", Date = date, RatePerEur = 1.30m }, CancellationToken.None);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(1.30m, second.RatePerEur);
        Assert.Single(db.ManualCurrencyExchangeRates);
    }

    /// <summary>
    /// Verifies validation of EUR, future dates and non-positive rates.
    /// </summary>
    /// <param name="currency">Currency code under test.</param>
    /// <param name="dayOffset">Relative day offset from today used to build the tested rate date.</param>
    /// <param name="rate">Rate under test.</param>
    [Theory]
    [InlineData("EUR", -1, 1.2)]
    [InlineData("USD", 1, 1.2)]
    [InlineData("USD", -1, 0)]
    public async Task UpsertAsync_InvalidInput_Throws(string currency, int dayOffset, double rate)
    {
        var (db, sut) = CreateSut();
        await using var _ = db;

        await Assert.ThrowsAnyAsync<ArgumentException>(() => sut.UpsertAsync(
            Guid.NewGuid(),
            new ManualCurrencyExchangeRateRequest { CurrencyCode = currency, Date = DateTime.Today.AddDays(dayOffset), RatePerEur = (decimal)rate },
            CancellationToken.None));
    }

    /// <summary>
    /// Verifies that listing returns only rates owned by the requested user.
    /// </summary>
    [Fact]
    public async Task ListAsync_MultipleOwners_ReturnsOnlyRequestedOwnerRates()
    {
        var (db, sut) = CreateSut();
        await using var _ = db;
        var owner = Guid.NewGuid();
        await sut.UpsertAsync(owner, new ManualCurrencyExchangeRateRequest { CurrencyCode = "USD", Date = DateTime.Today, RatePerEur = 1.25m }, CancellationToken.None);
        await sut.UpsertAsync(Guid.NewGuid(), new ManualCurrencyExchangeRateRequest { CurrencyCode = "GBP", Date = DateTime.Today, RatePerEur = 0.85m }, CancellationToken.None);

        var list = await sut.ListAsync(owner, CancellationToken.None);

        var row = Assert.Single(list);
        Assert.Equal("USD", row.CurrencyCode);
    }
}
