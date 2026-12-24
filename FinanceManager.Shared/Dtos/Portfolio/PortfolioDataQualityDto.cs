namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// Compact data-quality diagnosis for the portfolio analysis report (Issue #740): how many fully
/// consistent reversal pairs were eliminated before the calculation, and which inconsistencies
/// (unresolved reversal remnants or phantom positions) remain excluded from it.
/// </summary>
/// <param name="EliminatedPairs">Eliminated consistent reversal pairs, per posting sub-type.</param>
/// <param name="Inconsistencies">Remaining inconsistencies, one row per security and kind.</param>
/// <returns>The result.</returns>
public sealed record PortfolioDataQualityDto(
    IReadOnlyList<PortfolioEliminatedReversalCountDto> EliminatedPairs,
    IReadOnlyList<PortfolioDataInconsistencyDto> Inconsistencies);
