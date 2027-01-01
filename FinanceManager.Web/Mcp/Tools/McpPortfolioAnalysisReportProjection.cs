using FinanceManager.Shared.Dtos.Portfolio;
using System.Globalization;

namespace FinanceManager.Web.Mcp.Tools;

/// <summary>
/// JSON projection of the shared <see cref="PortfolioAnalysisReportDto"/> into the MCP contract
/// of <c>fm_portfolio_analysis_report</c>. The projection is intentionally transport-only: it
/// performs no financial calculation and never exposes the unimplemented <c>Risk</c> placeholder.
/// </summary>
public static class McpPortfolioAnalysisReportProjection
{
    /// <summary>Canonical section name of the structure block.</summary>
    public const string SectionStructure = "structure";

    /// <summary>Canonical section name of the performance block.</summary>
    public const string SectionPerformance = "performance";

    /// <summary>Canonical section name of the cashflow block.</summary>
    public const string SectionCashflow = "cashflow";

    /// <summary>Canonical section name of the depot development block.</summary>
    public const string SectionDepotDevelopment = "depotDevelopment";

    /// <summary>Canonical section name of the FX quality block.</summary>
    public const string SectionFxQuality = "fxQuality";

    /// <summary>Canonical section name of the data quality block.</summary>
    public const string SectionDataQuality = "dataQuality";

    /// <summary>Canonical section order used for full reports and for the response metadata.</summary>
    public static readonly IReadOnlyList<string> CanonicalSections =
    [
        SectionStructure,
        SectionPerformance,
        SectionCashflow,
        SectionDepotDevelopment,
        SectionFxQuality,
        SectionDataQuality
    ];

    /// <summary>
    /// Projects a shared report DTO into the MCP contract shape. Only the supplied canonical
    /// sections are emitted; report metadata is always present.
    /// </summary>
    /// <param name="report">The shared report DTO.</param>
    /// <param name="sections">Canonical section names to include.</param>
    /// <param name="cacheHit">Whether the report was served from the shared cache.</param>
    /// <param name="refreshForced">Whether this response explicitly forced recalculation.</param>
    /// <returns>The structured MCP response object.</returns>
    public static object Project(
        PortfolioAnalysisReportDto report,
        IReadOnlyCollection<string> sections,
        bool cacheHit,
        bool refreshForced)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(sections);

        var selected = new HashSet<string>(sections, StringComparer.Ordinal);
        var emittedSections = CanonicalSections.Where(selected.Contains).ToList();
        var result = new Dictionary<string, object?>
        {
            ["contractVersion"] = 1,
            ["reportingCurrency"] = "EUR",
            ["valuationDate"] = IsoDate((report.ValuationDate ?? report.GeneratedUtc.Date).Date),
            ["generatedUtc"] = report.GeneratedUtc,
            ["cacheValidUntilUtc"] = report.CacheValidUntilUtc,
            ["cacheHit"] = cacheHit,
            ["refreshForced"] = refreshForced,
            ["sections"] = emittedSections
        };

        if (selected.Contains(SectionStructure))
        {
            result[SectionStructure] = ProjectStructure(report.Structure);
        }
        if (selected.Contains(SectionPerformance))
        {
            result[SectionPerformance] = ProjectPerformance(report.Performance);
        }
        if (selected.Contains(SectionCashflow))
        {
            result[SectionCashflow] = ProjectCashflow(report.Cashflow);
        }
        if (selected.Contains(SectionDepotDevelopment))
        {
            result[SectionDepotDevelopment] = ProjectDepotDevelopment(report.DepotDevelopment);
        }
        if (selected.Contains(SectionFxQuality))
        {
            result[SectionFxQuality] = ProjectFxQuality(report.FxQuality);
        }
        if (selected.Contains(SectionDataQuality))
        {
            result[SectionDataQuality] = ProjectDataQuality(report.DataQuality);
        }

        return result;
    }

    private static object ProjectStructure(PortfolioStructureDto structure)
    {
        return new
        {
            totalMarketValueEur = structure.TotalMarketValue,
            investedCapitalEur = structure.InvestedCapital,
            unrealizedGainLossEur = structure.UnrealizedGainLoss,
            assetAllocation = structure.AssetAllocation.Select(ProjectAllocationSlice).ToList(),
            regionalDistribution = structure.RegionalDistribution.Select(ProjectAllocationSlice).ToList(),
            sectorDistribution = structure.SectorDistribution.Select(ProjectAllocationSlice).ToList(),
            topPositions = structure.TopPositions.Select(ProjectPosition).ToList(),
            allPositions = structure.AllPositions.Select(ProjectPosition).ToList(),
            investedCapitalBreakdown = structure.InvestedCapitalBreakdown.Select(ProjectInvestedCapitalPosition).ToList()
        };
    }

    private static object ProjectAllocationSlice(PortfolioAllocationSlice slice)
    {
        return new
        {
            label = Untrusted(slice.Label),
            valueEur = slice.Value,
            percentage = slice.Percentage
        };
    }

    private static object ProjectPosition(PortfolioTopPosition position)
    {
        return new
        {
            securityId = position.SecurityId,
            securityName = Untrusted(position.Name),
            marketValueEur = position.MarketValue,
            percentage = position.Percentage,
            unrealizedGainLossEur = position.UnrealizedGainLoss
        };
    }

    private static object ProjectInvestedCapitalPosition(PortfolioInvestedCapitalPosition position)
    {
        return new
        {
            securityId = position.SecurityId,
            securityName = Untrusted(position.Name),
            investedCapitalEur = position.InvestedCapital,
            lots = position.Lots.Select(lot => new
            {
                purchaseDate = IsoDate(lot.PurchaseDate),
                quantity = lot.Quantity,
                costPerUnitEur = lot.CostPerUnit,
                totalCostEur = lot.TotalCost
            }).ToList()
        };
    }

    private static object ProjectPerformance(PortfolioPerformanceDto performance)
    {
        return new
        {
            timeWeightedReturn = performance.TimeWeightedReturn,
            ytdReturn = performance.YtdReturn,
            annualReturns = performance.AnnualReturns.Select(point => new
            {
                year = point.Year,
                returnPercent = point.ReturnPercent,
                isYtd = point.IsYtd
            }).ToList(),
            monthlyReturns = performance.MonthlyReturns.Select(point => new
            {
                year = point.Year,
                month = point.Month,
                returnPercent = point.ReturnPercent
            }).ToList()
        };
    }

    private static object ProjectCashflow(PortfolioCashflowDto cashflow)
    {
        return new
        {
            netDepositsCurrentYearEur = cashflow.NetDepositsCurrentYear,
            netDividendsCurrentYearEur = cashflow.NetDividendsCurrentYear,
            realizedGainsCurrentYearEur = cashflow.RealizedGainsCurrentYear,
            liquidityRatio = cashflow.LiquidityRatio,
            liquidityCashBalanceEur = cashflow.LiquidityCashBalance,
            liquidityTotalMarketValueEur = cashflow.LiquidityTotalMarketValue
        };
    }

    private static object ProjectDepotDevelopment(PortfolioDepotDevelopmentDto depotDevelopment)
    {
        return new
        {
            years = depotDevelopment.Years.Select(year => new
            {
                year = year.Year,
                isYtd = year.IsYtd,
                yearStartValueEur = year.YearStartValue,
                yearEndValueEur = year.YearEndValue,
                netDividendsEur = year.NetDividends,
                cumulativeInvestedCapitalEur = year.CumulativeInvestedCapital,
                netFlowEur = year.NetFlow
            }).ToList()
        };
    }

    private static object ProjectFxQuality(PortfolioFxQualityDto? fxQuality)
    {
        if (fxQuality is null)
        {
            return new
            {
                isComplete = false,
                excludedPositionCount = 0,
                positions = Array.Empty<object>(),
                rateUsages = Array.Empty<object>()
            };
        }

        return new
        {
            isComplete = fxQuality.IsComplete,
            excludedPositionCount = fxQuality.ExcludedPositionCount,
            positions = fxQuality.Positions.Select(position => new
            {
                securityId = position.SecurityId,
                securityName = Untrusted(position.SecurityName),
                priceCurrency = position.CurrencyCode,
                price = position.CurrentSecurityPrice,
                priceAsOf = IsoDate(position.SecurityPriceDate),
                value = position.NativeMarketValue,
                valueEur = position.EurMarketValue,
                fxRate = position.FxRatePerEur,
                fxAsOf = IsoDate(position.FxRateDate),
                fxStale = position.FxRateIsFallback,
                fxRateIsManual = position.FxRateIsManual,
                fxSource = position.FxRateSource,
                isExcluded = position.IsExcluded,
                missingFxRate = position.MissingFxRate
            }).ToList(),
            rateUsages = fxQuality.RateUsages.Select(usage => new
            {
                currency = usage.CurrencyCode,
                requestedDate = IsoDate(usage.RequestedDate),
                rateDate = IsoDate(usage.RateDate),
                ratePerEur = usage.RatePerEur,
                source = usage.Source,
                isManual = usage.IsManual,
                isFallback = usage.IsFallback,
                stalenessDays = usage.StalenessDays,
                isMissing = usage.IsMissing
            }).ToList()
        };
    }

    private static object ProjectDataQuality(PortfolioDataQualityDto dataQuality)
    {
        return new
        {
            eliminatedReversalPairs = dataQuality.EliminatedPairs.Select(pair => new
            {
                postingType = pair.Type.ToString(),
                pairCount = pair.PairCount
            }).ToList(),
            inconsistencies = dataQuality.Inconsistencies.Select(row => new
            {
                securityId = row.SecurityId,
                securityName = Untrusted(row.SecurityName),
                kind = row.Kind.ToString(),
                postingCount = row.PostingCount,
                firstDate = IsoDate(row.FirstDate),
                lastDate = IsoDate(row.LastDate),
                remainsEffective = row.RemainsEffective
            }).ToList()
        };
    }

    private static object Untrusted(string? value)
        => new { untrusted_data = value };

    private static string IsoDate(DateTime value)
        => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? IsoDate(DateTime? value)
        => value.HasValue ? IsoDate(value.Value) : null;
}
