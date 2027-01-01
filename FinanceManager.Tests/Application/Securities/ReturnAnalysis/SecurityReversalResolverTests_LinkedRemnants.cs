using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Canonical tests for postings that participate in reversal references without forming an isolated,
/// value-consistent pair. Such postings are never transitively cancelled or excluded: they remain in the
/// effective basis and are surfaced as exactly one linked data-quality inconsistency.
/// </summary>
public sealed class SecurityReversalResolverTests_LinkedRemnants
{
    /// <summary>A one-sided reversal reference keeps original and reversal active and diagnoses both sides.</summary>
    [Fact]
    public void Resolve_ShouldKeepBothActive_WhenOnlyReversalIsLinked()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m);
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Equal(60m, result.ActiveTransactions[0].Quantity);
        Assert.Equal(-60m, result.ActiveTransactions[1].Quantity);
        Assert.Empty(result.EliminatedPairCounts);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, i.Kind));
    }

    /// <summary>A reference to a posting that does not exist is diagnosed as a missing counterpart and never excluded.</summary>
    [Fact]
    public void Resolve_ShouldKeepActiveAndReportMissing_WhenCounterpartDoesNotExist()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(99));

        var result = SecurityReversalResolver.Resolve([original]);

        var active = Assert.Single(result.ActiveTransactions);
        Assert.Equal(60m, active.Quantity);
        var inconsistency = Assert.Single(result.Inconsistencies);
        Assert.Equal(SecurityDataInconsistencyKind.CounterpartMissing, inconsistency.Kind);
        Assert.Equal(original.Id, inconsistency.PostingId);
    }

    /// <summary>An isolated mutually linked pair is eliminated even when its values are contradictory, but both sides are diagnosed.</summary>
    [Fact]
    public void Resolve_ShouldEliminateAndReportMismatch_WhenCompletePairHasDifferentAmounts()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(2));
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 500m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
    }

    /// <summary>A chain or cluster of reversal references is ambiguous and must not be resolved transitively.</summary>
    [Fact]
    public void Resolve_ShouldNotCancelTransitively_WhenReversalReferencesFormACluster()
    {
        var first = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -100m, 10m, reversedByPostingId: Id(2));
        var second = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m,
            reversedByPostingId: Id(3), reversalForPostingId: Id(1));
        var third = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, -100m, 10m, reversalForPostingId: Id(2));

        var result = SecurityReversalResolver.Resolve([first, second, third]);

        Assert.Equal(3, result.ActiveTransactions.Count);
        Assert.Empty(result.EliminatedPairCounts);
        Assert.Equal(3, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
    }
    /// <summary>Using the same reference field on both sides is not a reciprocal link; both postings remain effective.</summary>
    [Fact]
    public void Resolve_ShouldKeepBothActive_WhenBothSidesUseReversedBy()
    {
        var first = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -100m, 10m, reversedByPostingId: Id(2));
        var second = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m, reversedByPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([first, second]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Empty(result.EliminatedPairCounts);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartNotLinkedBack, i.Kind));
    }

    /// <summary>A posting carrying both reversal reference fields creates contradictory double encoding and is never treated as an isolated pair.</summary>
    [Fact]
    public void Resolve_ShouldKeepBothActive_WhenPostingCarriesBothReferenceFields()
    {
        var first = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -100m, 10m,
            reversedByPostingId: Id(2), reversalForPostingId: Id(2));
        var second = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([first, second]);

        Assert.Equal(2, result.ActiveTransactions.Count);
        Assert.Empty(result.EliminatedPairCounts);
        Assert.Equal(2, result.Inconsistencies.Count);
    }

    /// <summary>An additional overlapping reversal reference makes even an otherwise exact mutual pair ambiguous, so nothing in the cluster is eliminated.</summary>
    [Fact]
    public void Resolve_ShouldKeepEntireClusterActive_WhenThirdPostingOverlapsOtherwiseExactPair()
    {
        var original = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Buy, -100m, 10m, reversedByPostingId: Id(2));
        var reversal = Posting(2, new DateTime(2025, 1, 2), SecurityPostingSubType.Buy, 100m, -10m, reversalForPostingId: Id(1));
        var overlapping = Posting(3, new DateTime(2025, 1, 3), SecurityPostingSubType.Buy, 50m, -5m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal, overlapping]);

        Assert.Equal(3, result.ActiveTransactions.Count);
        Assert.Empty(result.EliminatedPairCounts);
        Assert.Equal(3, result.Inconsistencies.Count);
        Assert.Equal(3, result.Inconsistencies.Select(i => i.PostingId).Distinct().Count());
    }

}
