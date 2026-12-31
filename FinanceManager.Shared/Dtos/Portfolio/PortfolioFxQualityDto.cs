namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// Describes the foreign-exchange valuation quality of a portfolio analysis report. The section makes
/// missing rates, fallback rates, manual rates, security-price dates and excluded positions machine-readable.
/// </summary>
/// <param name="IsComplete"><c>true</c> when no position is excluded and neither current nor historical FX usage is missing; otherwise <c>false</c>.</param>
/// <param name="ExcludedPositionCount">Number of positions excluded from all report aggregates because no usable current FX rate exists.</param>
/// <param name="Positions">Current per-position valuation metadata in deterministic order.</param>
/// <param name="RateUsages">Deduplicated FX-rate usages or missing-rate observations per currency and requested date.</param>
/// <returns>A portfolio FX quality metadata record.</returns>
public sealed record PortfolioFxQualityDto(
    bool IsComplete,
    int ExcludedPositionCount,
    IReadOnlyList<PortfolioFxPositionQualityDto> Positions,
    IReadOnlyList<PortfolioFxRateUsageDto> RateUsages);
