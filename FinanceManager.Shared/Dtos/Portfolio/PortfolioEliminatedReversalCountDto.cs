using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// Number of fully consistent reversal pairs eliminated from the calculation basis, for one posting sub-type.
/// </summary>
/// <param name="Type">Security posting sub-type (Buy, Sell, Dividend, Fee or Tax).</param>
/// <param name="PairCount">Number of eliminated pairs of this sub-type.</param>
/// <returns>The result.</returns>
public sealed record PortfolioEliminatedReversalCountDto(SecurityPostingSubType Type, int PairCount);
