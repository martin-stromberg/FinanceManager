using FinanceManager.Application.Securities.ReturnAnalysis;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="FifoCostBasisCalculator"/> covering the phantom-lot discard rule (Issue #740):
/// when the net active quantity (buys minus absolute sells, across all transactions) is zero or
/// negative while FIFO still has open lots, those lots are discarded rather than reported as a position.
/// </summary>
public sealed class FifoCostBasisCalculatorTests_PhantomLots
{
    private readonly FifoCostBasisCalculator _sut = new(NullLogger<FifoCostBasisCalculator>.Instance);

    private static SecurityTransaction Buy(DateTime date, decimal amount, decimal quantity, Guid? groupId = null)
        => new(Guid.NewGuid(), date, SecurityPostingSubType.Buy, -Math.Abs(amount), quantity, groupId ?? Guid.NewGuid());

    private static SecurityTransaction Sell(DateTime date, decimal amount, decimal quantity)
        => new(Guid.NewGuid(), date, SecurityPostingSubType.Sell, Math.Abs(amount), -Math.Abs(quantity), Guid.NewGuid());

    /// <summary>A sell booked before its covering buys (net quantity 0, but FIFO still has open lots from the later buys) discards those lots instead of reporting a position.</summary>
    [Fact]
    public void Calculate_ShouldDiscardLots_WhenNetQuantityIsNotPositive()
    {
        var sell = Sell(new DateTime(2025, 1, 1), 100m, 10m);
        var buy1 = Buy(new DateTime(2025, 1, 2), 40m, 4m);
        var buy2 = Buy(new DateTime(2025, 1, 3), 60m, 6m);

        var result = _sut.Calculate([sell, buy1, buy2]);

        Assert.True(result.HasPhantomLots);
        Assert.Empty(result.RemainingLots);
        Assert.Equal(0m, result.TotalSharesHeld);
        Assert.Equal(0m, result.TotalCostBasis);
        Assert.NotNull(result.DiscardedLots);
        Assert.Equal(2, result.DiscardedLots!.Count);
        Assert.Equal(new DateTime(2025, 1, 2), result.DiscardedLots.Min(l => l.PurchaseDate));
        Assert.Equal(new DateTime(2025, 1, 3), result.DiscardedLots.Max(l => l.PurchaseDate));
    }

    /// <summary>A positive net quantity with matching open lots keeps the position and reports no phantom lots.</summary>
    [Fact]
    public void Calculate_ShouldKeepLots_WhenNetQuantityIsPositive()
    {
        var buy = Buy(new DateTime(2025, 1, 1), 600m, 60m);
        var sell = Sell(new DateTime(2025, 1, 10), 250m, 25m);

        var result = _sut.Calculate([buy, sell]);

        Assert.False(result.HasPhantomLots);
        Assert.Null(result.DiscardedLots);
        Assert.Equal(35m, result.TotalSharesHeld);
        Assert.Single(result.RemainingLots);
    }

    /// <summary>Standalone fees remain part of the cost basis even when the position is discarded as a phantom.</summary>
    [Fact]
    public void Calculate_ShouldKeepStandaloneFee_WhenLotsAreDiscarded()
    {
        var sell = Sell(new DateTime(2025, 1, 1), 100m, 10m);
        var buy = Buy(new DateTime(2025, 1, 2), 40m, 4m);
        var fee = new SecurityTransaction(Guid.NewGuid(), new DateTime(2025, 1, 2), SecurityPostingSubType.Fee, -2m, null, Guid.NewGuid());

        var result = _sut.Calculate([sell, buy, fee]);

        Assert.True(result.HasPhantomLots);
        Assert.Equal(2m, result.TotalCostBasis);
        Assert.Equal(2m, result.StandaloneFeeTotal);
    }
}
