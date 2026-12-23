using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// Result of <see cref="SecurityReversalResolver.Resolve"/> for a single security: the active
/// transaction basis (consistent reversal pairs eliminated, reduced purchases trimmed to their
/// remaining quantity), the number of eliminated pairs per posting sub-type, and the remaining
/// inconsistencies excluded from the basis.
/// </summary>
/// <param name="ActiveTransactions">Active transactions sorted by date, then by id.</param>
/// <param name="EliminatedPairCounts">Number of eliminated consistent reversal pairs, keyed by posting sub-type.</param>
/// <param name="Inconsistencies">Postings excluded or trimmed due to an inconsistent or unresolved reversal.</param>
/// <returns>The result.</returns>
public sealed record EffectiveSecurityTransactions(
    IReadOnlyList<SecurityTransaction> ActiveTransactions,
    IReadOnlyDictionary<SecurityPostingSubType, int> EliminatedPairCounts,
    IReadOnlyList<SecurityPostingInconsistency> Inconsistencies);
