namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// Top-level DTO structuring the full portfolio analysis report for API responses and caching.
/// Groups all computed KPIs by tile category.
/// </summary>
/// <param name="Structure">Portfolio structure KPIs (market value, allocation, top positions).</param>
/// <param name="Performance">Performance KPIs (TWR, annual/monthly returns).</param>
/// <param name="Cashflow">Cashflow KPIs (deposits, dividends, realized gains, liquidity).</param>
/// <param name="Risk">Risk analysis KPIs (Phase 2 placeholder).</param>
/// <param name="DepotDevelopment">Year-over-year depot development series (year-end values and net dividends).</param>
/// <param name="GeneratedUtc">UTC timestamp when the report was computed.</param>
/// <param name="CacheValidUntilUtc">UTC timestamp until which the report is considered valid (end of the current month).</param>
/// <param name="DataQuality">Eliminated reversal pairs and remaining data inconsistencies (Issue #740).</param>
/// <param name="FxQuality">Machine-readable foreign-exchange valuation quality metadata (Issue #741). Optional for backwards-compatible deserialization of older payloads.</param>
/// <param name="ValuationDate">UTC calendar date on which current positions and FX rates were valued. Optional for backwards-compatible deserialization of older payloads; newer calculations always populate it.</param>
/// <returns>A portfolio analysis report record.</returns>
public sealed record PortfolioAnalysisReportDto(
    PortfolioStructureDto Structure,
    PortfolioPerformanceDto Performance,
    PortfolioCashflowDto Cashflow,
    PortfolioRiskDto Risk,
    PortfolioDepotDevelopmentDto DepotDevelopment,
    DateTime GeneratedUtc,
    DateTime CacheValidUntilUtc,
    PortfolioDataQualityDto DataQuality,
    PortfolioFxQualityDto? FxQuality = null,
    DateTime? ValuationDate = null);
