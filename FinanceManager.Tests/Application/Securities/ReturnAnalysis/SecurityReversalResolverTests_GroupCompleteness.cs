using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="SecurityReversalResolver.Resolve"/> covering step 7 (group completeness):
/// fees/taxes whose group's main posting(s) were all eliminated as reversal pairs are themselves inactive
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

    /// <summary>An unlinked reversal buy does not remove or complete any group; the group's buy and fee stay active.</summary>
    [Fact]
    public void Resolve_ShouldKeepGroupActive_WhenSeparateUnlinkedReversalBuyExists()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group);
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group);
        var reversalBuy = Posting(3, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([buy, fee, reversalBuy]);

        Assert.Equal(3, result.ActiveTransactions.Count);
        Assert.DoesNotContain(result.Inconsistencies, i => i.Kind == SecurityDataInconsistencyKind.GroupPartiallyReversed);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(3) && i.Kind == SecurityDataInconsistencyKind.UnlinkedReversal);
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

    /// <summary>A missing counterpart diagnoses the main buy but does not remove it; its group fee therefore stays active too.</summary>
    [Fact]
    public void Resolve_ShouldKeepFeeActive_WhenGroupMainBuyHasMissingCounterpart()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group, reversedByPostingId: Id(99));
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group);

        var result = SecurityReversalResolver.Resolve([buy, fee]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(1) && i.Kind == SecurityDataInconsistencyKind.CounterpartMissing);
        Assert.DoesNotContain(result.Inconsistencies, i => i.PostingId == Id(2));
    }

    /// <summary>A missing counterpart diagnoses the main sell but does not remove it; its group tax therefore stays active too.</summary>
    [Fact]
    public void Resolve_ShouldKeepTaxActive_WhenGroupMainSellHasMissingCounterpart()
    {
        var group = Guid.NewGuid();
        var sell = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 550m, -50m, group, reversedByPostingId: Id(99));
        var tax = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Tax, -10m, null, group);

        var result = SecurityReversalResolver.Resolve([sell, tax]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(1) && i.Kind == SecurityDataInconsistencyKind.CounterpartMissing);
        Assert.DoesNotContain(result.Inconsistencies, i => i.PostingId == Id(2));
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
    /// consistent reversal pair, is inactive as <see cref="SecurityDataInconsistencyKind.GroupPartiallyReversed"/>.
    /// This narrow trigger distinguishes the canonical group rule from active remnants, which keep fees/taxes effective.</summary>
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

    /// <summary>The group rule takes precedence over the ordinary remnant rule: a fee that is itself linked
    /// to a missing reversal is not an effective remnant when every main posting of its group was eliminated;
    /// it is inactive and visible only as a group inconsistency.</summary>
    [Fact]
    public void Resolve_ShouldApplyGroupRuleBeforeRemnantRule_WhenFeeItselfHasMissingCounterpart()
    {
        var group = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, group, reversedByPostingId: Id(3));
        var fee = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, group, reversedByPostingId: Id(99));
        var buyReversal = Posting(3, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([buy, fee, buyReversal]);

        Assert.Empty(result.ActiveTransactions);
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(Id(2), inconsistency.PostingId);
        Assert.Equal(SecurityDataInconsistencyKind.GroupPartiallyReversed, inconsistency.Kind);
        Assert.False(inconsistency.RemainsEffective);
    }
}
