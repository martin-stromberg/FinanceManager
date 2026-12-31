using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests the shared canonical position calculation used by the security API, the return analysis and
/// the portfolio report: signed quantities without clamping, absolute sell quantities and the narrow
/// phantom-position zero rule.
/// </summary>
public sealed class SecurityValuationHelperTests
{
    private static SecurityTransaction Tx(int idSeed, DateTime date, SecurityPostingSubType type, decimal quantity)
        => new(new Guid(idSeed, 0, 0, new byte[8]), date, type, type == SecurityPostingSubType.Buy ? -100m : 100m, quantity, Guid.Empty);

    /// <summary>An oversold position remains visibly negative instead of being clamped to zero.</summary>
    [Fact]
    public void PositionQuantity_ShouldPreserveNegativeNetQuantity()
    {
        var transactions = new[]
        {
            Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, 5m),
            Tx(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Sell, 10m)
        };

        Assert.Equal(-5m, SecurityValuationHelper.PositionQuantity(transactions));
        Assert.Equal(-5m, SecurityValuationHelper.SharesHeldOnDate(transactions, new DateTime(2025, 1, 2)));
    }

    /// <summary>A sell before a same-sized later buy creates a phantom position: positive open lots exist although the net quantity is zero.</summary>
    [Fact]
    public void PositionQuantity_ShouldReturnZero_WhenPositiveOpenLotsArePhantom()
    {
        var transactions = new[]
        {
            Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 10m),
            Tx(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 10m)
        };

        Assert.Equal(0m, SecurityValuationHelper.PositionQuantity(transactions));
        Assert.Equal(0m, SecurityValuationHelper.SharesHeldOnDate(transactions, new DateTime(2025, 1, 2)));
    }

    /// <summary>The date-based evaluation does not use the later buy to hide the negative inconsistency already visible before that buy.</summary>
    [Fact]
    public void SharesHeldOnDate_ShouldUseOnlyTransactionsUpToReferenceDate()
    {
        var transactions = new[]
        {
            Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 10m),
            Tx(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 10m)
        };

        Assert.Equal(-10m, SecurityValuationHelper.SharesHeldOnDate(transactions, new DateTime(2025, 1, 1)));
    }

    /// <summary>Regular partial positions remain the positive signed net quantity.</summary>
    [Fact]
    public void PositionQuantity_ShouldReturnPositiveNetQuantity_ForRegularPartialPosition()
    {
        var transactions = new[]
        {
            Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, 100m),
            Tx(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Sell, -60m)
        };

        Assert.Equal(40m, SecurityValuationHelper.PositionQuantity(transactions));
    }

    /// <summary>Negative reversal-buy quantities contribute with their sign to the net position without normalisation.</summary>
    [Fact]
    public void PositionQuantity_ShouldIncludeNegativeBuyWithItsSign()
    {
        var transactions = new[]
        {
            Tx(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, 100m),
            Tx(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, -60m)
        };

        Assert.Equal(40m, SecurityValuationHelper.PositionQuantity(transactions));
    }
}
