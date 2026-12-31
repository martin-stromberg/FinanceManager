using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Canonical tests for negative buy postings without any reversal reference. They are diagnosed as
/// unlinked reversals, but neither heuristic counterpart matching nor positional trimming is applied.
/// </summary>
public sealed class SecurityReversalResolverTests_UnlinkedReversals
{
    /// <summary>A standalone negative buy remains active with its original sign and produces a signed negative position.</summary>
    [Fact]
    public void Resolve_ShouldKeepNegativeBuyActiveWithoutTrimming()
    {
        var reversalBuy = Posting(1, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([reversalBuy]);
        var fifo = CalculateFifo(result);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(-60m, active.Quantity);
        Assert.Equal(600m, active.Amount);
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, inconsistency.Kind);
        Assert.Equal(-60m, fifo.TotalSharesHeld);
    }

    /// <summary>A matching positive buy is not inferred from amount, quantity or date when no explicit reversal reference exists.</summary>
    [Fact]
    public void Resolve_ShouldNotInferCounterpart_WhenPositiveAndNegativeBuyMatchExactly()
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversalBuy = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([buy, reversalBuy]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Equal([60m, -60m], result.ActiveTransactions.Select(t => t.Quantity).ToArray());
        Assert.Empty(result.EliminatedPairCounts);
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(reversalBuy.Id, inconsistency.PostingId);
        Assert.Equal(SecurityDataInconsistencyKind.UnlinkedReversal, inconsistency.Kind);
    }

    /// <summary>Positive and negative buy quantities are combined only by the signed positional sum, never by trimming lots.</summary>
    [Fact]
    public void Resolve_ShouldUseSignedNetPosition_WhenNegativeBuyFollowsLargerBuy()
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -1_000m, 100m);
        var reversalBuy = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([buy, reversalBuy]);
        var fifo = CalculateFifo(result);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Equal(40m, fifo.TotalSharesHeld);
        Assert.Equal(100m, Assert.Single(fifo.RemainingLots).Quantity);
        Assert.Single(result.Inconsistencies);
    }

    /// <summary>Negative quantities on non-buy postings do not use the unlinked-reversal diagnosis reserved for reversal buys.</summary>
    [Fact]
    public void Resolve_ShouldNotReportUnlinkedReversal_ForNegativeSellQuantity()
    {
        var sell = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([sell]);

        Assert.Single(result.ActiveTransactions);
        Assert.Empty(result.Inconsistencies);
    }
}
