using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="SecurityReversalResolver.Resolve"/> covering the narrow preliminary-replacement
/// pair criterion produced by <c>StatementDraftService.ReversePreliminaryPostingsAsync</c>: original
/// preliminary posting with zero amount, non-preliminary counter-posting with zero amount and no quantity.
/// </summary>
public sealed class SecurityReversalResolverTests_PreliminaryReplacement
{
    /// <summary>Subtype/original-quantity combinations exercising every subtype under the narrow preliminary-replacement criterion.</summary>
    /// <returns>Theory data of subtype and original-posting quantity pairs.</returns>
    public static TheoryData<SecurityPostingSubType, decimal?> PreliminaryReplacementCases => new()
    {
        { SecurityPostingSubType.Buy, 5m },
        { SecurityPostingSubType.Sell, -5m },
        { SecurityPostingSubType.Dividend, null },
        { SecurityPostingSubType.Fee, null },
        { SecurityPostingSubType.Tax, null },
    };

    /// <summary>A preliminary zero-amount posting replaced by a zero-amount, quantity-less counter-posting is eliminated for every subtype.</summary>
    /// <param name="type">Security posting subtype under test.</param>
    /// <param name="originalQuantity">Quantity of the preliminary original posting.</param>
    [Theory]
    [MemberData(nameof(PreliminaryReplacementCases))]
    public void Resolve_ShouldEliminatePair_WhenPreliminaryPostingWasReplaced(SecurityPostingSubType type, decimal? originalQuantity)
    {
        var original = Posting(1, new DateTime(2025, 5, 1), type, 0m, originalQuantity, reversedByPostingId: Id(2), isPreliminary: true);
        var replacement = Posting(2, new DateTime(2025, 5, 2), type, 0m, null, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, replacement]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[type]);
        Assert.Empty(result.Inconsistencies);
    }

    /// <summary>A zero-amount original that is not flagged preliminary does not qualify for the narrow criterion and is reported as a mismatch.</summary>
    [Fact]
    public void Resolve_ShouldReportMismatch_WhenZeroAmountOriginalIsNotPreliminary()
    {
        var original = Posting(1, new DateTime(2025, 5, 1), SecurityPostingSubType.Buy, 0m, 5m, reversedByPostingId: Id(2), isPreliminary: false);
        var replacement = Posting(2, new DateTime(2025, 5, 2), SecurityPostingSubType.Buy, 0m, null, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, replacement]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
    }

    /// <summary>A preliminary original with a non-zero amount does not qualify for the narrow criterion and is reported as a mismatch.</summary>
    [Fact]
    public void Resolve_ShouldReportMismatch_WhenPreliminaryOriginalHasNonZeroAmount()
    {
        var original = Posting(1, new DateTime(2025, 5, 1), SecurityPostingSubType.Buy, -50m, 5m, reversedByPostingId: Id(2), isPreliminary: true);
        var replacement = Posting(2, new DateTime(2025, 5, 2), SecurityPostingSubType.Buy, 0m, null, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, replacement]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
    }

    /// <summary>A zero-amount, quantity-less counter-posting that is itself still preliminary is an anomalous pair, not the narrow replacement form.</summary>
    [Fact]
    public void Resolve_ShouldReportMismatch_WhenReplacementIsStillPreliminary()
    {
        var original = Posting(1, new DateTime(2025, 5, 1), SecurityPostingSubType.Buy, 0m, 5m, reversedByPostingId: Id(2), isPreliminary: true);
        var replacement = Posting(2, new DateTime(2025, 5, 2), SecurityPostingSubType.Buy, 0m, null, reversalForPostingId: Id(1), isPreliminary: true);

        var result = SecurityReversalResolver.Resolve([original, replacement]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Equal(2, result.Inconsistencies.Count);
        Assert.All(result.Inconsistencies, i => Assert.Equal(SecurityDataInconsistencyKind.CounterpartMismatch, i.Kind));
    }
}
