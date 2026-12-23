using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="SecurityReversalResolver.Resolve"/> covering step 2 (exclusion of incomplete
/// or contradictory linked reversal remnants): missing counterpart, one-sided linkage in either
/// direction, and mismatched amount/quantity/subtype despite mutual linkage.
/// </summary>
public sealed class SecurityReversalResolverTests_LinkedRemnants
{
    /// <summary>A reversal reference pointing to a non-existent posting is excluded as <see cref="SecurityDataInconsistencyKind.CounterpartMissing"/>.</summary>
    [Fact]
    public void Resolve_ShouldExcludeAsCounterpartMissing_WhenReversalTargetDoesNotExist()
    {
        var buy = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(99));

        var result = SecurityReversalResolver.Resolve([buy]);

        Assert.Empty(result.ActiveTransactions);
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.CounterpartMissing, inconsistency.Kind);
    }

    /// <summary>The reversal side links to the original, but the original carries no reciprocal reference: both sides are excluded as a single remnant.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBothSides_WhenOnlyReversalIsLinked()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, i.Kind));
    }

    /// <summary>The original side links to the reversal, but the reversal carries no reciprocal reference: both sides are excluded as a single remnant.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBothSides_WhenOnlyOriginalIsMarked()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(2));
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m);

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, i.Kind));
    }

    /// <summary>A dividend reversal with only a one-sided link is excluded together with its unmarked original.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBothSides_WhenDividendReversalIsOneSided()
    {
        var original = Posting(1, new DateTime(2025, 3, 1), SecurityPostingSubType.Dividend, 42m, null);
        var reversal = Posting(2, new DateTime(2025, 3, 2), SecurityPostingSubType.Dividend, -42m, null, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, i.Kind));
    }

    /// <summary>A sell reversal with only a one-sided link is excluded together with its unmarked original.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBothSides_WhenSellReversalIsOneSided()
    {
        var original = Posting(1, new DateTime(2025, 3, 1), SecurityPostingSubType.Sell, 550m, -50m);
        var reversal = Posting(2, new DateTime(2025, 3, 2), SecurityPostingSubType.Sell, -550m, 50m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, i.Kind));
    }

    /// <summary>A reversal whose <c>ReversalForPostingId</c> (the reversal-side reference) points to no posting at all is excluded as <see cref="SecurityDataInconsistencyKind.CounterpartMissing"/>, and an unrelated active posting next to it is left untouched.</summary>
    [Fact]
    public void Resolve_ShouldExcludeAsCounterpartMissing_WhenReversalSideReferencesNonExistentOriginal()
    {
        var reversal = Posting(1, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(99));
        // Large enough that the control-balance walk (steps 5/6) never needs to touch it: the open reversal
        // quantity (60) stays well below this buy's quantity (1,000), so the control balance stays positive.
        var unrelated = Posting(2, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -10000m, 1000m);

        var result = SecurityReversalResolver.Resolve([reversal, unrelated]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(Id(2), active.Id);
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(Id(1), inconsistency.PostingId);
        Assert.Equal(SecurityDataInconsistencyKind.CounterpartMissing, inconsistency.Kind);
    }

    /// <summary>A one-sided-linked fee (not a buy) referencing an unrelated posting that does not link back is excluded together with that posting as <see cref="SecurityDataInconsistencyKind.CounterpartNotLinkedBack"/>.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBothSides_WhenFeeReferenceIsOneSided()
    {
        var fee = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Fee, -5m, null, reversedByPostingId: Id(2));
        var unmarked = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Fee, 5m, null);

        var result = SecurityReversalResolver.Resolve([fee, unmarked]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, i.Kind));
    }

    /// <summary>Mutually linked postings whose quantity is not exactly opposite (the Xtrackers data-ruin pattern) are both excluded as a mismatch.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBothSides_WhenQuantityMismatchesDespiteMutualLink()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(2));
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, 60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
    }

    /// <summary>Mutually linked postings whose amount is not exactly opposite are both excluded as a mismatch.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBothSides_WhenAmountMismatchesDespiteMutualLink()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(2));
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 601m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
    }

    /// <summary>Mutually linked postings of different subtypes are both excluded as a mismatch.</summary>
    [Fact]
    public void Resolve_ShouldExcludeBothSides_WhenSubtypeMismatchesDespiteMutualLink()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(2));
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Sell, 600m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
    }

    /// <summary>A second reversal pointing at an already-eliminated original is excluded as a one-sided link (the
    /// original links back to the first reversal, not to this second one) instead of being accepted as a second
    /// pair or reported as a value mismatch.</summary>
    [Fact]
    public void Resolve_ShouldExcludeSecondReversal_WhenTargetingAlreadyEliminatedOriginal()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(2));
        var firstReversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(1));
        var secondReversal = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, firstReversal, secondReversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(Id(3), inconsistency.PostingId);
        Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, inconsistency.Kind);
    }

    /// <summary>A posting carrying both reversal references at once (e.g. imported or backup-restored data)
    /// must have each reference evaluated, not just one: B's <c>ReversedByPostingId</c> points to a missing
    /// posting (excluding B as <see cref="SecurityDataInconsistencyKind.CounterpartMissing"/>), while its
    /// independent <c>ReversalForPostingId</c> points to the unmarked A, which must also be excluded (as
    /// <see cref="SecurityDataInconsistencyKind.CounterpartNotLinkedBack"/>) instead of staying active. Checked
    /// with the postings in two different input orders to confirm the result does not depend on visiting order.</summary>
    [Fact]
    public void Resolve_ShouldExcludeUnmarkedTarget_WhenAPostingCarriesBothReversalReferences()
    {
        var a = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var b = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(1), reversedByPostingId: Id(99));

        var resultForwardOrder = SecurityReversalResolver.Resolve([a, b]);
        var resultSwappedOrder = SecurityReversalResolver.Resolve([b, a]);

        foreach (var result in new[] { resultForwardOrder, resultSwappedOrder })
        {
            Assert.Empty(result.ActiveTransactions);
            Assert.Equal(2, result.Inconsistencies.Count);
            Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(1) && i.Kind == SecurityDataInconsistencyKind.CounterpartNotLinkedBack);
            Assert.Contains(result.Inconsistencies, i => i.PostingId == Id(2) && i.Kind == SecurityDataInconsistencyKind.CounterpartMissing);
        }
    }

    /// <summary>A three-link reference chain (A is reversed by B, B is itself reversed by C, and C carries no
    /// reference of its own) excludes all three postings, including C: B's own reference to C must still be
    /// evaluated even though B was already excluded as the target of A's reference.</summary>
    [Fact]
    public void Resolve_ShouldExcludeEntireChain_WhenReversalReferencesFormAThreeLinkChain()
    {
        var a = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(2));
        var b = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m, reversedByPostingId: Id(3));
        var c = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, -600m, 60m);

        var result = SecurityReversalResolver.Resolve([a, b, c]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(3, result.Inconsistencies.Count);
        var cInconsistency = Assert.Single(result.Inconsistencies, i => i.PostingId == Id(3));
        Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, cInconsistency.Kind);
    }
}
