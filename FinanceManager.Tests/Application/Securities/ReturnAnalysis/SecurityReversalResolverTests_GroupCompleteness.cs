using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="SecurityReversalResolver.Resolve"/> covering step 7 (group completeness):
/// fees/taxes whose group's main posting(s) were all eliminated or excluded are themselves excluded
/// as <see cref="SecurityDataInconsistencyKind.GroupPartiallyReversed"/>.
/// </summary>
public sealed class SecurityReversalResolverTests_GroupCompleteness
{
    /// <summary>A fee without any reversal, in a group whose main buy was also never reversed, stays active (no finding).</summary>
    [Fact]
    public void Resolve_ShouldKeepFeeActive_WhenGroupHasNoReversal()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group);
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group);

        var result = SecurityReversalResolver.Resolve([buy, fee]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Empty(result.Inconsistencies);
    }

    /// <summary>A fee in the group of an unlinked-reversal buy is excluded as <see cref="SecurityDataInconsistencyKind.GroupPartiallyReversed"/> once its main posting is gone.</summary>
    [Fact]
    public void Resolve_ShouldExcludeFee_WhenGroupMainPostingIsUnlinkedReversalBuy()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group);
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([buy, fee, reversalBuy]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(2) && i.Kind == SecurityDataInconsistencyKind.GroupPartiallyReversed);
    }

    /// <summary>An active main posting is never excluded merely because a reversed fee/tax shares its group.</summary>
    [Fact]
    public void Resolve_ShouldKeepMainPostingActive_WhenOnlyFeeIsReversed()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group);
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group, reversedByPostingId: Id(3));
        var feeReversal = Posting(3, new DateTime(2025, 1, 2), SecurityPostingSubType.Fee, 5m, null, group, reversalForPostingId: Id(2));

        var result = SecurityReversalResolver.Resolve([buy, fee, feeReversal]);

        Assert.Single(result.ActiveTransactions);
        Assert.Contains(result.ActiveTransactions, t => t.Id == Id(1));
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Fee]);
    }

    /// <summary>A standalone fee or tax in a group without any main posting (buy/sell/dividend) stays active regardless, with no finding.</summary>
    [Fact]
    public void Resolve_ShouldKeepStandaloneFee_WhenGroupHasNoMainPosting()
    {
        var group = Guid.NewGuid();
        var fee = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group);

        var result = SecurityReversalResolver.Resolve([fee]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(1), active.Id);
        Assert.Empty(result.Inconsistencies);
    }

    /// <summary>Postings with <see cref="Guid.Empty"/> as their GroupId are excluded from group-completeness checking entirely.</summary>
    [Fact]
    public void Resolve_ShouldKeepFeeActive_WhenGroupIdIsEmpty()
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, Guid.Empty);
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, Guid.Empty);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m, Guid.Empty);

        var result = SecurityReversalResolver.Resolve([buy, fee, reversalBuy]);

        Assert.Contains(result.ActiveTransactions, t => t.Id == Id(2));
        Assert.DoesNotContain(result.Inconsistencies, i => i.PostingId == Id(2));
    }

    /// <summary>A fee without any reversal of its own, in a group whose main buy was excluded for a different
    /// reason (here: a missing reversal counterpart on the buy itself), is excluded as
    /// <see cref="SecurityDataInconsistencyKind.GroupPartiallyReversed"/>.</summary>
    [Fact]
    public void Resolve_ShouldExcludeFeeWithoutOwnReversal_WhenGroupMainBuyWasExcluded()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group, reversedByPostingId: Id(99));
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group);

        var result = SecurityReversalResolver.Resolve([buy, fee]);

        Assert.DoesNotContain(result.ActiveTransactions, t => t.Id == Id(2));
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(2) && i.Kind == SecurityDataInconsistencyKind.GroupPartiallyReversed);
    }

    /// <summary>A tax without any reversal of its own, in a group whose main sell was excluded for a different
    /// reason (here: a missing reversal counterpart on the sell itself), is excluded as
    /// <see cref="SecurityDataInconsistencyKind.GroupPartiallyReversed"/>.</summary>
    [Fact]
    public void Resolve_ShouldExcludeTaxWithoutOwnReversal_WhenGroupMainSellWasExcluded()
    {
        var group = Guid.NewGuid();
        var sell = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 550m, -50m, group, reversedByPostingId: Id(99));
        var tax = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Tax, -10m, null, group);

        var result = SecurityReversalResolver.Resolve([sell, tax]);

        Assert.DoesNotContain(result.ActiveTransactions, t => t.Id == Id(2));
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(2) && i.Kind == SecurityDataInconsistencyKind.GroupPartiallyReversed);
    }

    /// <summary>A standalone tax whose group contains only the tax itself (no main posting at all) stays active, same as a standalone fee.</summary>
    [Fact]
    public void Resolve_ShouldKeepStandaloneTax_WhenGroupHasNoMainPosting()
    {
        var group = Guid.NewGuid();
        var tax = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Tax, -10m, null, group);

        var result = SecurityReversalResolver.Resolve([tax]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(1), active.Id);
        Assert.Empty(result.Inconsistencies);
    }

    /// <summary>A fee without any reversal of its own, in a group whose main buy was eliminated as a fully
    /// consistent reversal pair (step 1, not merely excluded for a different reason), is excluded as
    /// <see cref="SecurityDataInconsistencyKind.GroupPartiallyReversed"/> just the same - a gone main posting
    /// leaves the fee's group incomplete regardless of why the main posting is gone.</summary>
    [Fact]
    public void Resolve_ShouldExcludeFeeWithoutOwnReversal_WhenGroupMainBuyWasEliminatedAsConsistentPair()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group, reversedByPostingId: Id(3));
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group);
        var buyReversal = Posting(3, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([buy, fee, buyReversal]);

        Assert.DoesNotContain(result.ActiveTransactions, t => t.Id == Id(2));
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(2) && i.Kind == SecurityDataInconsistencyKind.GroupPartiallyReversed);
    }
}
