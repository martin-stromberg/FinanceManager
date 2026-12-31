namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// Compact data-quality diagnosis for the portfolio analysis report (Issues #740/#734): how many complete
/// reversal pairs were eliminated before the calculation, and which reversal/group inconsistencies or
/// phantom positions were diagnosed. Inconsistent reversal remnants remain effective in the calculation.
/// </summary>
/// <param name="EliminatedPairs">Eliminated complete reversal pairs, including anomalous pairs, per posting sub-type.</param>
/// <param name="Inconsistencies">Diagnosed inconsistencies, one row per security, kind and effectiveness state.</param>
/// <returns>The result.</returns>
public sealed record PortfolioDataQualityDto(
    IReadOnlyList<PortfolioEliminatedReversalCountDto> EliminatedPairs,
    IReadOnlyList<PortfolioDataInconsistencyDto> Inconsistencies);
