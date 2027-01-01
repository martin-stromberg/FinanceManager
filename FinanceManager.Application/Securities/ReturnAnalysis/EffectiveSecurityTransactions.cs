using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// Result of <see cref="SecurityReversalResolver.Resolve"/> for a single security: the active
/// transaction basis (complete reversal pairs eliminated, inconsistent remnants retained with
/// their original quantities), the number of eliminated pairs per posting sub-type, and the
/// diagnosed reversal data-quality inconsistencies.
/// </summary>
/// <param name="ActiveTransactions">Active transactions sorted by date, sub-type and id.</param>
/// <param name="EliminatedPairCounts">Number of eliminated complete reversal pairs, including anomalous pairs, keyed by posting sub-type.</param>
/// <param name="Inconsistencies">Postings diagnosed due to an inconsistent, unresolved or group-inactive reversal shape.</param>
/// <returns>The result.</returns>
public sealed record EffectiveSecurityTransactions(
    IReadOnlyList<SecurityTransaction> ActiveTransactions,
    IReadOnlyDictionary<SecurityPostingSubType, int> EliminatedPairCounts,
    IReadOnlyList<SecurityPostingInconsistency> Inconsistencies);
