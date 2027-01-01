using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Securities;
using static FinanceManager.Tests.Application.Securities.ReturnAnalysis.SecurityReversalResolverTestHelpers;

namespace FinanceManager.Tests.Application.Securities.ReturnAnalysis;

/// <summary>
/// Tests for <see cref="SecurityReversalResolver.Resolve"/> covering step 1 (elimination of fully
/// consistent, mutually linked reversal pairs) for the regular criterion.
/// </summary>
public sealed class SecurityReversalResolverTests_ConsistentPairs
{
    /// <summary>A mutually linked buy/reversal pair with exactly opposite amount and quantity is eliminated and leaves no active transaction.</summary>
    [Fact]
    public void Resolve_ShouldEliminatePair_WhenBuyIsExactlyReversed()
    {
        var groupBuy = Guid.NewGuid();
        var groupReversal = Guid.NewGuid();
        var buy = Posting(1, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, -600m, 60m, groupBuy, reversedByPostingId: Id(2));
        var reversal = Posting(2, new DateTime(2025, 1, 15), SecurityPostingSubType.Buy, 600m, -60m, groupReversal, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([buy, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Empty(result.Inconsistencies);
    }

    /// <summary>The pair criterion ignores the booking date difference between original and reversal.</summary>
    [Fact]
    public void Resolve_ShouldEliminatePair_WhenDatesDiffer()
    {
        var sell = Posting(1, new DateTime(2025, 1, 1), SecurityPostingSubType.Sell, 550m, -50m, reversedByPostingId: Id(2));
        var reversal = Posting(2, new DateTime(2025, 6, 1), SecurityPostingSubType.Sell, -550m, 50m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([sell, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Sell]);
    }

    /// <summary>A dividend, fee, or tax posting that is exactly reversed is eliminated as a pair, same as any other subtype.</summary>
    /// <param name="subType">The cashflow posting subtype under test.</param>
    /// <param name="amount">The original posting's amount; the reversal uses the exact negation.</param>
    [Theory]
    [InlineData(SecurityPostingSubType.Dividend, 42.0)]
    [InlineData(SecurityPostingSubType.Fee, -7.29)]
    [InlineData(SecurityPostingSubType.Tax, -5.0)]
    public void Resolve_ShouldEliminatePair_WhenCashflowPostingIsExactlyReversed(SecurityPostingSubType subType, double amount)
    {
        var decimalAmount = (decimal)amount;
        var date = new DateTime(2025, 1, 1);
        var original = Posting(1, date, subType, decimalAmount, null, reversedByPostingId: Id(2));
        var reversal = Posting(2, date, subType, -decimalAmount, null, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([original, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[subType]);
    }

    /// <summary>A preliminary posting reversed by an exact, non-zero, exactly-negated counter-posting still
    /// satisfies the regular pair criterion (not the narrow zero-amount preliminary-replacement criterion):
    /// <see cref="SecurityPostingSnapshot.IsPreliminary"/> does not disqualify a posting from the regular path.</summary>
    [Fact]
    public void Resolve_ShouldEliminatePair_WhenPreliminaryBuyIsManuallyReversed()
    {
        var buy = Posting(1, new DateTime(2025, 1, 10), SecurityPostingSubType.Buy, -600m, 60m, reversedByPostingId: Id(2), isPreliminary: true);
        var reversal = Posting(2, new DateTime(2025, 1, 15), SecurityPostingSubType.Buy, 600m, -60m, reversalForPostingId: Id(1));

        var result = SecurityReversalResolver.Resolve([buy, reversal]);

        Assert.Empty(result.ActiveTransactions);
        Assert.Equal(1, result.EliminatedPairCounts[SecurityPostingSubType.Buy]);
        Assert.Empty(result.Inconsistencies);
    }
}
