using FinanceManager.Shared.Dtos.Portfolio;

namespace FinanceManager.Application.Portfolio;

/// <summary>
/// Result of the detailed portfolio analysis report cache query, including the provenance metadata
/// required by machine-facing report contracts.
/// </summary>
/// <param name="Report">The portfolio analysis report payload.</param>
/// <param name="CacheHit"><c>true</c> when the returned report was served from a valid cache entry without recalculation.</param>
/// <param name="RefreshForced"><c>true</c> when the caller explicitly forced a recalculation for this response.</param>
/// <returns>A detailed portfolio report cache query result record.</returns>
public sealed record PortfolioAnalysisReportCacheResult(
    PortfolioAnalysisReportDto Report,
    bool CacheHit,
    bool RefreshForced);
