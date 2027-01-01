using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Explicit executable matrix for the canonical examples in
/// <c>Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md</c>, chapter 10.
/// The positions are calculated through the real resolver, FIFO calculator and valuation helper.
/// </summary>
public sealed class SecurityReversalResolverCanonicalMatrixTests
{
    private static readonly DateTime Day1 = new(2025, 1, 1);
    private static readonly DateTime Day2 = new(2025, 1, 2);
    private static readonly DateTime Day3 = new(2025, 1, 3);

    /// <summary>Matrix 1: an exactly consistent complete buy pair is eliminated without a finding.</summary>
    [Fact]
    public void CanonicalMatrix01_ShouldEliminateConsistentBuyPair()
    {
        var original = Posting(1, Day1, SecurityPostingSubType.Buy, -100m, 10m, reversedByPostingId: Id(2));
        var reversal = Posting(2, Day2, SecurityPostingSubType.Buy, 100m, -10m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Empty(result.Inconsistencies);
    }

    /// <summary>Matrix 2: a complete pair with the wrong quantity sign is still eliminated and diagnosed.</summary>
    [Fact]
    public void CanonicalMatrix02_ShouldEliminateAndDiagnoseQuantityAnomaly()
    {
        var original = Posting(1, Day1, SecurityPostingSubType.Buy, -100m, 10m, reversedByPostingId: Id(2));
        var reversal = Posting(2, Day2, SecurityPostingSubType.Buy, 100m, 10m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
        Assert.All(result.Inconsistencies, i => Assert.False(i.RemainsEffective));
    }

    /// <summary>Matrix 3: a complete pair with a subtype mismatch is still eliminated and diagnosed.</summary>
    [Fact]
    public void CanonicalMatrix03_ShouldEliminateAndDiagnoseSubtypeAnomaly()
    {
        var original = Posting(1, Day1, SecurityPostingSubType.Buy, -100m, 10m, reversedByPostingId: Id(2));
        var reversal = Posting(2, Day2, SecurityPostingSubType.Sell, 100m, -10m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
        Assert.All(result.Inconsistencies, i => Assert.False(i.RemainsEffective));
    }

    /// <summary>Matrix 4: historical positive sell quantities can form a regular complete pair with a negative reversal quantity.</summary>
    [Fact]
    public void CanonicalMatrix04_ShouldEliminateHistoricallyPositiveSellPair()
    {
        var original = Posting(1, Day1, SecurityPostingSubType.Sell, 100m, 5m, reversedByPostingId: Id(2));
        var reversal = Posting(2, Day2, SecurityPostingSubType.Sell, -100m, -5m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Sell]);
        Assert.Empty(result.Inconsistencies);
    }

    /// <summary>Matrix 5: a negative buy linked to a missing original remains active with quantity -10.</summary>
    [Fact]
    public void CanonicalMatrix05_ShouldKeepNegativeBuyWithMissingOriginalActive()
    {
        var reversal = Posting(1, Day1, SecurityPostingSubType.Buy, 100m, -10m, reversalForPostingId: Id(99));

        var result = SecurityReversalResolver.Resolve([reversal]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(-10m, active.Quantity);
        Assert.Equal(-10m, SecurityValuationHelper.PositionQuantity(result.ActiveTransactions));
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.CounterpartMissing, inconsistency.Kind);
        Assert.True(inconsistency.RemainsEffective);
    }

    /// <summary>Matrix 6: buy +10 plus unlinked buy -10 is a phantom zero, not a trimmed pair.</summary>
    [Fact]
    public void CanonicalMatrix06_ShouldReportPhantomZero_ForMatchingUnlinkedQuantities()
    {
        var buy = Posting(1, Day1, SecurityPostingSubType.Buy, -100m, 10m);
        var negativeBuy = Posting(2, Day2, SecurityPostingSubType.Buy, 100m, -10m);

        var result = SecurityReversalResolver.Resolve([buy, negativeBuy]);
        var fifo = CalculateFifo(result);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Equal(0m, fifo.TotalSharesHeld);
        Assert.NotNull(fifo.DiscardedLots);
        Assert.Single(fifo.DiscardedLots);
        Assert.Equal(0m, SecurityValuationHelper.PositionQuantity(result.ActiveTransactions));
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, inconsistency.Kind);
        Assert.True(inconsistency.RemainsEffective);
    }

    /// <summary>Matrix 7: every posting in an overlapping reversal cluster remains active.</summary>
    [Fact]
    public void CanonicalMatrix07_ShouldKeepOverlappingClusterActive()
    {
        var a = Posting(1, Day1, SecurityPostingSubType.Buy, -100m, 10m, reversedByPostingId: Id(2));
        var b = Posting(2, Day2, SecurityPostingSubType.Buy, 100m, -10m, reversedByPostingId: Id(3), reversalForPostingId: Id(1));
        var c = Posting(3, Day3, SecurityPostingSubType.Buy, -100m, 10m, reversalForPostingId: Id(2));

        var result = SecurityReversalResolver.Resolve([a, b, c]);

        Assert.Equal(3, result.ActiveTransactions.Count);
        Assert.Empty(result.EliminatedPairCounts);
        Assert.Equal(3, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
        Assert.All(result.Inconsistencies, i => Assert.True(i.RemainsEffective));
    }

    /// <summary>Matrix 8: a one-sided sell reversal remainder is active and counts as an outgoing quantity.</summary>
    [Fact]
    public void CanonicalMatrix08_ShouldCountOneSidedSellRemainderAsOutgoing()
    {
        var original = Posting(1, Day1, SecurityPostingSubType.Sell, 50m, -5m);
        var reversal = Posting(2, Day2, SecurityPostingSubType.Sell, -50m, 5m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Equal(-10m, SecurityValuationHelper.PositionQuantity(result.ActiveTransactions));
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, i.Kind));
        Assert.All(result.Inconsistencies, i => Assert.True(i.RemainsEffective));
    }

    /// <summary>Matrix 9: the narrow preliminary-replacement pair is eliminated without a finding.</summary>
    [Fact]
    public void CanonicalMatrix09_ShouldEliminatePreliminaryReplacementWithoutFinding()
    {
        var original = Posting(1, Day1, SecurityPostingSubType.Buy, 0m, 10m, reversedByPostingId: Id(2), isPreliminary: true);
        var replacement = Posting(2, Day2, SecurityPostingSubType.Buy, 0m, null, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, replacement]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Empty(result.Inconsistencies);
    }

    /// <summary>Matrix 10: buy +10, buy +20 and unlinked buy -10 yield net 20 while both positive lots remain unchanged.</summary>
    [Fact]
    public void CanonicalMatrix10_ShouldKeepUntrimmedLots_ForPositiveNetQuantity()
    {
        var buy10 = Posting(1, Day1, SecurityPostingSubType.Buy, -100m, 10m);
        var buy20 = Posting(2, Day2, SecurityPostingSubType.Buy, -200m, 20m);
        var negativeBuy = Posting(3, Day3, SecurityPostingSubType.Buy, 100m, -10m);

        var result = SecurityReversalResolver.Resolve([buy10, buy20, negativeBuy]);
        var fifo = CalculateFifo(result);

        Assert.Equal(20m, fifo.TotalSharesHeld);
        Assert.Equal([10m, 20m], fifo.RemainingLots.Select(l => l.Quantity).ToArray());
        Assert.Single(result.Inconsistencies);
        Assert.Null(fifo.DiscardedLots);
    }

    /// <summary>Matrix 11: a lone unlinked negative buy remains a visible negative position without phantom protection.</summary>
    [Fact]
    public void CanonicalMatrix11_ShouldKeepNegativePosition_WhenNoOpenLotsExist()
    {
        var negativeBuy = Posting(1, Day1, SecurityPostingSubType.Buy, 100m, -10m);

        var result = SecurityReversalResolver.Resolve([negativeBuy]);
        var fifo = CalculateFifo(result);

        Assert.Equal(-10m, fifo.TotalSharesHeld);
        Assert.Empty(fifo.RemainingLots);
        Assert.Null(fifo.DiscardedLots);
        Assert.Equal(-10m, SecurityValuationHelper.PositionQuantity(result.ActiveTransactions));
    }

    /// <summary>Matrix 12: buy +10 plus unlinked buy -20 yields net -10, but the remaining positive lot makes it a phantom zero.</summary>
    [Fact]
    public void CanonicalMatrix12_ShouldReportPhantomZero_ForNegativeNetQuantityWithOpenLot()
    {
        var buy = Posting(1, Day1, SecurityPostingSubType.Buy, -100m, 10m);
        var negativeBuy = Posting(2, Day2, SecurityPostingSubType.Buy, 200m, -20m);

        var result = SecurityReversalResolver.Resolve([buy, negativeBuy]);
        var fifo = CalculateFifo(result);

        Assert.Equal(0m, fifo.TotalSharesHeld);
        Assert.NotNull(fifo.DiscardedLots);
        Assert.Single(fifo.DiscardedLots);
        Assert.Equal(0m, SecurityValuationHelper.PositionQuantity(result.ActiveTransactions));
        Assert.Single(result.Inconsistencies);
    }
}
