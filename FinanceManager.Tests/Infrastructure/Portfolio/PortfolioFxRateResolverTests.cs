using FinanceManager.Application.Securities;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure.Portfolio;
using FinanceManager.Tests.TestHelpers;

namespace FinanceManager.Tests.Infrastructure.Portfolio;

/// <summary>
/// Tests the report-local FX resolver: calculation-local caching, rejection of future-dated generic
/// fallbacks, manual fallback behavior and missing-rate reporting.
/// </summary>
public sealed class PortfolioFxRateResolverTests
{
    /// <summary>
    /// Verifies that repeated resolution of the same currency/date pair uses the calculation-local cache.
    /// </summary>
    [Fact]
    public async Task ResolveAsync_CalledForRepeatedCurrencyDate_UsesCalculationLocalCache()
    {
        var fx = new TestFxRateService((_, date) => new FxRate(date, 1.25m, "Test"));
        var sut = new PortfolioFxRateResolver(fx, []);
        var date = new DateTime(2026, 12, 31);

        var first = await sut.ResolveAsync("USD", date, CancellationToken.None);
        var second = await sut.ResolveAsync("USD", date, CancellationToken.None);

        Assert.Equal(1, fx.CallCount);
        Assert.Equal(first, second);
        Assert.Single(sut.GetUsages());
    }

    /// <summary>
    /// Verifies that a generic future-dated fallback is rejected and an older manual rate closes the gap.
    /// </summary>
    [Fact]
    public async Task ResolveAsync_FutureStoredFallback_IsRejectedAndManualRateUsed()
    {
        var requested = new DateTime(2026, 12, 31);
        var fx = new TestFxRateService((_, _) => new FxRate(requested.AddDays(2), 1.30m, "Test"));
        var manual = new ManualCurrencyExchangeRate(Guid.NewGuid(), "USD", requested.AddDays(-3), 1.20m);
        var sut = new PortfolioFxRateResolver(fx, [manual]);

        var resolved = await sut.ResolveAsync("USD", requested, CancellationToken.None);

        Assert.True(resolved.IsManual);
        Assert.Equal(1.20m, resolved.RatePerEur);
        Assert.Equal(requested.AddDays(-3), resolved.RateDate);
        var usage = Assert.Single(sut.GetUsages());
        Assert.True(usage.IsManual);
        Assert.True(usage.IsFallback);
        Assert.Equal(3, usage.StalenessDays);
    }

    /// <summary>
    /// Verifies that a valid objective rate takes precedence over manual rates.
    /// </summary>
    [Fact]
    public async Task ResolveAsync_ObjectiveRateExists_UsesObjectiveRateBeforeManual()
    {
        var requested = new DateTime(2026, 12, 31);
        var fx = new TestFxRateService((_, _) => new FxRate(requested.AddDays(-1), 1.25m, "Test"));
        var manual = new ManualCurrencyExchangeRate(Guid.NewGuid(), "USD", requested, 1.20m);
        var sut = new PortfolioFxRateResolver(fx, [manual]);

        var resolved = await sut.ResolveAsync("USD", requested, CancellationToken.None);

        Assert.False(resolved.IsManual);
        Assert.Equal(1.25m, resolved.RatePerEur);
        Assert.Equal("Test", resolved.Source);
    }

    /// <summary>
    /// Verifies that missing objective and manual data produce a non-throwing missing result and usage entry.
    /// </summary>
    [Fact]
    public async Task ResolveAsync_NoRateAvailable_ReturnsMissingUsage()
    {
        var fx = new TestFxRateService((_, _) => null);
        var sut = new PortfolioFxRateResolver(fx, []);
        var requested = new DateTime(2026, 12, 31);

        var resolved = await sut.ResolveAsync("USD", requested, CancellationToken.None);

        Assert.Null(resolved.RatePerEur);
        var usage = Assert.Single(sut.GetUsages());
        Assert.True(usage.IsMissing);
        Assert.Null(usage.RatePerEur);
    }
}
