using FinanceManager.Application.Portfolio;
using FinanceManager.Application.Securities;
using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Shared.Dtos.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Portfolio;

/// <summary>
/// Computes aggregated portfolio-level KPIs across all securities, postings and prices owned by a user.
/// Mirrors the single-security aggregation pattern of <c>ReturnAnalysisService</c>, but sums FIFO-based
/// position results across every security held by the user instead of a single one.
/// </summary>
public sealed class PortfolioAnalysisReportService : IPortfolioAnalysisReportService
{
    private readonly AppDbContext _db;
    private readonly IFifoCostBasisCalculator _fifo;
    private readonly IReturnCalculationService _calc;
    private readonly IEffectiveSecurityTransactionService _effectiveTransactions;
    private readonly IFxRateService _fxRates;

    /// <summary>
    /// Initializes a new instance of the <see cref="PortfolioAnalysisReportService"/> class.
    /// </summary>
    /// <param name="db">Application database context.</param>
    /// <param name="fifo">FIFO cost basis calculator, reused per-position from the single-security return analysis.</param>
    /// <param name="calc">Pure financial calculation service, reused for chain-linked time-weighted return.</param>
    /// <param name="effectiveTransactions">Shared reversal-resolved transaction basis (Issue #740).</param>
    /// <param name="fxRates">Shared foreign-exchange rate service used for report-local stichtag conversions.</param>
    public PortfolioAnalysisReportService(
        AppDbContext db,
        IFifoCostBasisCalculator fifo,
        IReturnCalculationService calc,
        IEffectiveSecurityTransactionService effectiveTransactions,
        IFxRateService fxRates)
    {
        _db = db;
        _fifo = fifo;
        _calc = calc;
        _effectiveTransactions = effectiveTransactions;
        _fxRates = fxRates;
    }

    private const string UncategorizedLabel = "Ohne Kategorie";
    private const string UnknownRegionLabel = "Unbekannt";
    private const string UnknownSectorLabel = "Unbekannt";

    private sealed record PositionSnapshot(
        Guid SecurityId,
        string Name,
        Guid? CategoryId,
        string? CategoryName,
        string? Region,
        string? Sector,
        List<SecurityTransaction> Transactions,
        List<(DateTime Date, decimal Close)> Prices,
        FifoCostBasisResult Fifo,
        decimal CurrentPrice,
        string CurrencyCode,
        DateTime? CurrentPriceDate,
        decimal CurrentEurMarketValue = 0m);

    private sealed record PositionValuation(
        PositionSnapshot Position,
        decimal NativeMarketValue,
        decimal? EurMarketValue,
        PortfolioFxRateResolution FxRate,
        bool IsExcluded,
        bool IncludeInCurrentQuality);

    /// <inheritdoc />
    public async Task<PortfolioAnalysisReportDto> GetPortfolioAnalysisReportAsync(Guid ownerUserId, CancellationToken ct)
    {
        var reportDate = DateTime.UtcNow.Date;
        var (positions, dataQuality) = await LoadPositionsAsync(ownerUserId, reportDate, ct);
        var manualRates = await _db.ManualCurrencyExchangeRates
            .AsNoTracking()
            .Where(r => r.OwnerUserId == ownerUserId)
            .ToListAsync(ct);
        var fxResolver = new PortfolioFxRateResolver(_fxRates, manualRates);

        var valuations = await EvaluateCurrentPositionsAsync(positions, reportDate, fxResolver, ct);
        var includedPositions = valuations
            .Where(v => !v.IsExcluded)
            .Select(v => v.Position)
            .ToList();

        var activeGroupIds = includedPositions
            .SelectMany(p => p.Transactions)
            .Select(t => t.GroupId)
            .Where(g => g != Guid.Empty)
            .Distinct()
            .ToList();
        var depotCashBalance = await LoadDepotCashBalanceAsync(ownerUserId, activeGroupIds, ct);

        var structure = BuildStructure(includedPositions);
        var performance = await BuildPerformanceAsync(includedPositions, fxResolver, ct);
        var cashflow = BuildCashflow(includedPositions, depotCashBalance, structure.TotalMarketValue);
        var risk = new PortfolioRiskDto(null, null, null, null, null);
        var depotDevelopment = await BuildDepotDevelopmentAsync(includedPositions, fxResolver, ct);
        var fxQuality = BuildFxQuality(valuations, fxResolver.GetUsages(), reportDate);

        var now = DateTime.UtcNow;
        var validUntil = EndOfMonthUtc(now);

        return new PortfolioAnalysisReportDto(structure, performance, cashflow, risk, depotDevelopment, now, validUntil, dataQuality, fxQuality, reportDate);
    }

    /// <summary>
    /// Computes the UTC timestamp representing the end of the calendar month containing <paramref name="utcNow"/>.
    /// </summary>
    /// <param name="utcNow">Reference UTC timestamp.</param>
    /// <returns>UTC timestamp for 23:59:59.999 on the last day of the month.</returns>
    public static DateTime EndOfMonthUtc(DateTime utcNow)
    {
        var firstOfNextMonth = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
        return firstOfNextMonth.AddTicks(-1);
    }

    // Evaluates the current market value of every loaded position in its own currency and in EUR.
    // Positions without a usable current FX rate are retained in the returned valuation list (for
    // transparent quality output) but carry no EUR value and are excluded by the caller from every aggregate.
    private static async Task<List<PositionValuation>> EvaluateCurrentPositionsAsync(
        IReadOnlyList<PositionSnapshot> positions,
        DateTime reportDate,
        PortfolioFxRateResolver fxResolver,
        CancellationToken ct)
    {
        var valuations = new List<PositionValuation>(positions.Count);
        foreach (var position in positions)
        {
            var nativeMarketValue = position.Fifo.TotalSharesHeld * position.CurrentPrice;
            if (position.Fifo.TotalSharesHeld == 0m)
            {
                // A fully closed position has no current market value and therefore needs no current-day
                // FX coverage. It must remain in the calculation for historical values and cashflows, but
                // it is not a current-position quality row and must not exclude itself when the currency
                // has no rate today.
                var closedPosition = position with { CurrentEurMarketValue = 0m };
                valuations.Add(new PositionValuation(
                    closedPosition,
                    NativeMarketValue: 0m,
                    EurMarketValue: 0m,
                    FxRate: new PortfolioFxRateResolution(null, null, null, IsManual: false),
                    IsExcluded: false,
                    IncludeInCurrentQuality: false));
                continue;
            }

            var fxRate = await fxResolver.ResolveAsync(position.CurrencyCode, reportDate, ct);
            if (!fxRate.RatePerEur.HasValue || fxRate.RatePerEur.Value <= 0m)
            {
                valuations.Add(new PositionValuation(position, nativeMarketValue, null, fxRate, IsExcluded: true, IncludeInCurrentQuality: true));
                continue;
            }

            var eurMarketValue = nativeMarketValue / fxRate.RatePerEur.Value;
            var valuedPosition = position with { CurrentEurMarketValue = eurMarketValue };
            valuations.Add(new PositionValuation(valuedPosition, nativeMarketValue, eurMarketValue, fxRate, IsExcluded: false, IncludeInCurrentQuality: true));
        }

        return valuations;
    }

    // Builds the machine-readable FX-quality section after all current and historical resolutions have run.
    // Historical missing-rate observations are included through the resolver usage list, even when the
    // affected positions themselves are not excluded from the current valuation.
    private static PortfolioFxQualityDto BuildFxQuality(
        IReadOnlyList<PositionValuation> valuations,
        IReadOnlyList<PortfolioFxRateUsageDto> usages,
        DateTime reportDate)
    {
        var positions = valuations
            .Where(v => v.IncludeInCurrentQuality)
            .Select(v =>
            {
                var rateDate = v.FxRate.RateDate;
                var isFallback = rateDate.HasValue && rateDate.Value.Date < reportDate.Date;
                return new PortfolioFxPositionQualityDto(
                    v.Position.SecurityId,
                    v.Position.Name,
                    v.Position.CurrencyCode,
                    v.Position.CurrentPrice,
                    v.Position.CurrentPriceDate,
                    v.NativeMarketValue,
                    v.FxRate.RatePerEur,
                    rateDate,
                    v.FxRate.Source,
                    v.FxRate.IsManual,
                    isFallback,
                    v.EurMarketValue,
                    v.IsExcluded,
                    MissingFxRate: !v.FxRate.RatePerEur.HasValue);
            })
            .OrderBy(p => p.SecurityName, StringComparer.Ordinal)
            .ThenBy(p => p.SecurityId)
            .ToList();

        var excludedCount = positions.Count(p => p.IsExcluded);
        var isComplete = excludedCount == 0 && !positions.Any(p => p.MissingFxRate) && !usages.Any(u => u.IsMissing);
        return new PortfolioFxQualityDto(isComplete, excludedCount, positions, usages);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Data loading
    // ─────────────────────────────────────────────────────────────────────────

    private async Task<(List<PositionSnapshot> Positions, PortfolioDataQualityDto DataQuality)> LoadPositionsAsync(Guid ownerUserId, DateTime reportDate, CancellationToken ct)
    {
        var securities = await _db.Securities
            .AsNoTracking()
            .Where(s => s.OwnerUserId == ownerUserId)
            .Select(s => new { s.Id, s.Name, s.CategoryId, s.Region, s.Sector, s.CurrencyCode })
            .ToListAsync(ct);

        if (securities.Count == 0) { return ([], new PortfolioDataQualityDto([], [])); }

        var categoryNames = await _db.SecurityCategories
            .AsNoTracking()
            .Where(c => c.OwnerUserId == ownerUserId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        var securityIds = securities.Select(s => s.Id).ToList();

        var effectiveBySecurity = await _effectiveTransactions.LoadAsync(ownerUserId, securityId: null, ct);

        var allPrices = await _db.SecurityPrices
            .AsNoTracking()
            .Where(p => securityIds.Contains(p.SecurityId))
            .OrderBy(p => p.Date)
            .Select(p => new { p.SecurityId, p.Date, p.Close })
            .ToListAsync(ct);

        var pricesBySecurity = allPrices
            .GroupBy(p => p.SecurityId)
            .ToDictionary(g => g.Key, g => g.Select(p => (p.Date, p.Close)).ToList());

        var positions = new List<PositionSnapshot>(securities.Count);
        var dataQuality = new DataQualityAccumulator();

        foreach (var s in securities)
        {
            if (!effectiveBySecurity.TryGetValue(s.Id, out var effective)) { continue; }

            var transactions = effective.ActiveTransactions.ToList();
            var fifo = _fifo.Calculate(transactions);

            dataQuality.Add(s.Id, s.Name, effective, fifo);

            if (transactions.Count == 0) { continue; }

            var prices = pricesBySecurity.TryGetValue(s.Id, out var pr) ? pr : [];
            var currentPriceEntry = prices.LastOrDefault(p => p.Date.Date <= reportDate);
            var currentPrice = currentPriceEntry != default ? currentPriceEntry.Close : 0m;
            DateTime? currentPriceDate = currentPriceEntry != default ? currentPriceEntry.Date : null;
            string? categoryName = s.CategoryId.HasValue && categoryNames.TryGetValue(s.CategoryId.Value, out var cn) ? cn : null;

            positions.Add(new PositionSnapshot(s.Id, s.Name, s.CategoryId, categoryName, s.Region, s.Sector, transactions, prices, fifo, currentPrice, s.CurrencyCode, currentPriceDate));
        }

        return (positions, dataQuality.ToDto());
    }

    /// <summary>Report-wide data-quality figures accumulated per security while positions are loaded: eliminated
    /// reversal-pair counts by sub-type, and inconsistency rows (including phantom positions).</summary>
    private sealed class DataQualityAccumulator
    {
        private readonly Dictionary<SecurityPostingSubType, int> _eliminatedTotals = [];
        private readonly List<PortfolioDataInconsistencyDto> _inconsistencyRows = [];

        /// <summary>
        /// Accumulates one security's eliminated-pair counts and inconsistency rows (including phantom
        /// positions, derived from the already-computed <paramref name="fifo"/> result). Pure diagnostics
        /// aggregation - FIFO itself is computed by the caller, not here.
        /// </summary>
        /// <param name="securityId">Id of the security.</param>
        /// <param name="securityName">Name of the security.</param>
        /// <param name="effective">Effective transactions and diagnosis loaded for this security.</param>
        /// <param name="fifo">FIFO cost-basis result already computed for the security's active transactions.</param>
        public void Add(
            Guid securityId,
            string securityName,
            EffectiveSecurityTransactions effective,
            FifoCostBasisResult fifo)
        {
            foreach (var (type, count) in effective.EliminatedPairCounts)
            {
                _eliminatedTotals[type] = _eliminatedTotals.GetValueOrDefault(type) + count;
            }

            foreach (var group in effective.Inconsistencies.GroupBy(i => new { i.Kind, i.RemainsEffective }))
            {
                var items = group.ToList();
                _inconsistencyRows.Add(new PortfolioDataInconsistencyDto(
                    securityId, securityName, group.Key.Kind, items.Count, items.Min(i => i.Date), items.Max(i => i.Date), group.Key.RemainsEffective));
            }

            if (fifo.HasPhantomLots)
            {
                var discarded = fifo.DiscardedLots!;
                _inconsistencyRows.Add(new PortfolioDataInconsistencyDto(
                    securityId, securityName, SecurityDataInconsistencyKind.PhantomPosition, discarded.Count,
                    discarded.Min(l => l.PurchaseDate), discarded.Max(l => l.PurchaseDate), RemainsEffective: true));
            }
        }

        /// <summary>Condenses the accumulated eliminated-pair totals and inconsistency rows into the report's data-quality diagnosis.</summary>
        /// <returns>The data-quality diagnosis for the report.</returns>
        public PortfolioDataQualityDto ToDto()
        {
            var eliminatedDtos = _eliminatedTotals
                .Select(kv => new PortfolioEliminatedReversalCountDto(kv.Key, kv.Value))
                .OrderBy(d => d.Type)
                .ToList();

            // Deterministic row order: the effective-transaction loader does not guarantee any particular
            // security order, so the diagnosis rows are sorted explicitly instead of relying on incidental
            // dictionary/load order.
            var sortedInconsistencyRows = _inconsistencyRows
                .OrderBy(r => r.SecurityName, StringComparer.Ordinal)
                .ThenBy(r => r.SecurityId)
                .ThenBy(r => r.Kind)
                .ThenBy(r => r.RemainsEffective)
                .ThenBy(r => r.FirstDate)
                .ThenBy(r => r.LastDate)
                .ToList();

            return new PortfolioDataQualityDto(eliminatedDtos, sortedInconsistencyRows);
        }
    }

    private async Task<decimal> LoadDepotCashBalanceAsync(Guid ownerUserId, IReadOnlyCollection<Guid> activeSecurityGroupIds, CancellationToken ct)
    {
        if (activeSecurityGroupIds.Count == 0)
        {
            return 0m;
        }

        var accountIds = await _db.Postings
            .AsNoTracking()
            .Where(p => p.Kind == PostingKind.Bank
                        && p.AccountId != null
                        && activeSecurityGroupIds.Contains(p.GroupId))
            .Select(p => p.AccountId!.Value)
            .Distinct()
            .ToListAsync(ct);

        if (accountIds.Count == 0)
        {
            return 0m;
        }

        return await _db.Accounts
            .AsNoTracking()
            .Where(a => a.OwnerUserId == ownerUserId && accountIds.Contains(a.Id))
            .SumAsync(a => (decimal?)a.CurrentBalance, ct) ?? 0m;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Structure
    // ─────────────────────────────────────────────────────────────────────────

    private static PortfolioStructureDto BuildStructure(IReadOnlyList<PositionSnapshot> positions)
    {
        if (positions.Count == 0)
        {
            return new PortfolioStructureDto(0m, 0m, 0m, [], [], [], [], [], []);
        }

        decimal totalMarketValue = 0m;
        decimal totalInvestedCapital = 0m;

        var byCategory = new Dictionary<string, decimal>();
        var byRegion = new Dictionary<string, decimal>();
        var bySector = new Dictionary<string, decimal>();
        var allPositions = new List<PortfolioTopPosition>();
        var investedCapitalBreakdown = new List<PortfolioInvestedCapitalPosition>();

        foreach (var p in positions)
        {
            decimal marketValue = p.CurrentEurMarketValue;
            decimal investedCapital = p.Fifo.TotalCostBasis - p.Fifo.StandaloneFeeTotal;

            totalMarketValue += marketValue;
            totalInvestedCapital += investedCapital;

            var categoryLabel = p.CategoryName ?? UncategorizedLabel;
            byCategory[categoryLabel] = byCategory.GetValueOrDefault(categoryLabel) + marketValue;

            var regionLabel = string.IsNullOrWhiteSpace(p.Region) ? UnknownRegionLabel : p.Region;
            byRegion[regionLabel] = byRegion.GetValueOrDefault(regionLabel) + marketValue;

            var sectorLabel = string.IsNullOrWhiteSpace(p.Sector) ? UnknownSectorLabel : p.Sector;
            bySector[sectorLabel] = bySector.GetValueOrDefault(sectorLabel) + marketValue;

            if (marketValue != 0m)
            {
                allPositions.Add(new PortfolioTopPosition(p.SecurityId, p.Name, marketValue, 0m, marketValue - investedCapital));
            }

            var breakdownEntry = BuildInvestedCapitalBreakdown(p.SecurityId, p.Name, p.Fifo, investedCapital);
            if (breakdownEntry is not null)
            {
                investedCapitalBreakdown.Add(breakdownEntry);
            }
        }

        var allPositionsSorted = allPositions
            .OrderByDescending(t => t.MarketValue)
            .Select(t => t with { Percentage = totalMarketValue != 0m ? t.MarketValue / totalMarketValue : 0m })
            .ToList();

        var top10 = allPositionsSorted.Take(10).ToList();

        investedCapitalBreakdown = investedCapitalBreakdown
            .OrderByDescending(i => i.InvestedCapital)
            .ToList();

        return new PortfolioStructureDto(
            totalMarketValue,
            totalInvestedCapital,
            totalMarketValue - totalInvestedCapital,
            ToSlices(byCategory, totalMarketValue),
            ToSlices(byRegion, totalMarketValue),
            ToSlices(bySector, totalMarketValue),
            top10,
            allPositionsSorted,
            investedCapitalBreakdown);
    }

    private static IReadOnlyList<PortfolioAllocationSlice> ToSlices(Dictionary<string, decimal> values, decimal total)
    {
        return values
            .Select(kv => new PortfolioAllocationSlice(kv.Key, kv.Value, total != 0m ? kv.Value / total : 0m))
            .OrderByDescending(s => s.Value)
            .ToList();
    }

    private static PortfolioInvestedCapitalPosition? BuildInvestedCapitalBreakdown(
        Guid securityId, string name, FifoCostBasisResult fifo, decimal investedCapital)
    {
        if (investedCapital == 0m && fifo.RemainingLots.Count == 0)
        {
            return null;
        }

        var lots = fifo.RemainingLots
            .Select(l => new PortfolioInvestedCapitalLot(l.PurchaseDate, l.Quantity, l.CostPerUnit, l.Quantity * l.CostPerUnit))
            .OrderByDescending(l => l.PurchaseDate)
            .ToList();

        return new PortfolioInvestedCapitalPosition(securityId, name, investedCapital, lots);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Performance
    // ─────────────────────────────────────────────────────────────────────────

    private async Task<PortfolioPerformanceDto> BuildPerformanceAsync(
        IReadOnlyList<PositionSnapshot> positions,
        PortfolioFxRateResolver fxResolver,
        CancellationToken ct)
    {
        if (positions.Count == 0)
        {
            return new PortfolioPerformanceDto(null, null, [], []);
        }

        var (firstYear, lastYear, today, hasOpenPositionToday) = GetSeriesYearRange(positions);

        var annualReturns = new List<PortfolioAnnualReturnPoint>();
        var monthlyReturns = new List<PortfolioMonthlyReturnPoint>();
        var twrPeriods = new List<TwrPeriodInput>();
        decimal? ytdReturn = null;

        for (int year = firstYear; year <= lastYear; year++)
        {
            var (isYtd, yearEnd) = GetYearReferenceDate(year, today, hasOpenPositionToday);
            var yearStart = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var (startValue, endValue, cashflow, periodReturn) = await ComputePeriodMetricsAsync(positions, yearStart, yearEnd, fxResolver, ct);

            decimal yearReturn = periodReturn ?? 0m;
            annualReturns.Add(new PortfolioAnnualReturnPoint(year, yearReturn, isYtd));
            twrPeriods.Add(new TwrPeriodInput(yearStart, yearEnd, startValue, endValue, cashflow));
            if (isYtd) { ytdReturn = yearReturn; }

            int lastMonth = isYtd ? today.Month : 12;
            for (int month = 1; month <= lastMonth; month++)
            {
                var monthStart = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
                var monthEnd = isYtd && month == today.Month
                    ? today
                    : new DateTime(year, month, DateTime.DaysInMonth(year, month), 0, 0, 0, DateTimeKind.Utc);

                var (_, _, _, monthReturn) = await ComputePeriodMetricsAsync(positions, monthStart, monthEnd, fxResolver, ct);

                monthlyReturns.Add(new PortfolioMonthlyReturnPoint(year, month, monthReturn));
            }
        }

        decimal? twr = _calc.CalculateTwr(twrPeriods);

        return new PortfolioPerformanceDto(twr, ytdReturn, annualReturns, monthlyReturns);
    }

    /// <summary>
    /// Sums the market value of all positions on the given date using shares held and the latest known price at that date.
    /// Reuses <see cref="SecurityValuationHelper"/> so the underlying per-security calculation stays identical to
    /// the single-security return analysis.
    /// </summary>
    /// <param name="positions">All positions to sum.</param>
    /// <param name="date">Reference date (inclusive).</param>
    /// <param name="fxResolver">Report-local FX-rate resolver used for each position's stichtag conversion.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Total portfolio market value in EUR on the given date.</returns>
    private static async Task<decimal> GetPortfolioValueOnDateAsync(
        IReadOnlyList<PositionSnapshot> positions,
        DateTime date,
        PortfolioFxRateResolver fxResolver,
        CancellationToken ct)
    {
        decimal total = 0m;
        foreach (var p in positions)
        {
            decimal shares = SecurityValuationHelper.SharesHeldOnDate(p.Transactions, date);
            if (shares == 0m) { continue; }

            decimal close = SecurityValuationHelper.LatestPriceOnOrBefore(p.Prices, date);
            if (close == 0m) { continue; }

            var fxRate = await fxResolver.ResolveAsync(p.CurrencyCode, date, ct);
            if (!fxRate.RatePerEur.HasValue || fxRate.RatePerEur.Value <= 0m)
            {
                // No silent 1:1 fallback: the contribution is omitted and the resolver's missing-rate
                // usage entry marks the affected report period as incomplete.
                continue;
            }

            total += shares * close / fxRate.RatePerEur.Value;
        }
        return total;
    }

    /// <summary>
    /// Sums external cashflows (Buy/Fee as inflow, Sell as outflow) across all positions within the given period (inclusive).
    /// Sign convention matches <see cref="IReturnCalculationService.CalculateTwr"/>: positive = capital committed to the portfolio.
    /// </summary>
    /// <param name="positions">All positions to sum.</param>
    /// <param name="start">Start of the period (inclusive).</param>
    /// <param name="end">End of the period (inclusive).</param>
    /// <returns>Net external cashflow across all positions within the period.</returns>
    private static decimal ExternalCashflowInPeriod(IReadOnlyList<PositionSnapshot> positions, DateTime start, DateTime end)
    {
        decimal cf = 0m;
        foreach (var p in positions)
        {
            cf += SecurityCashflowHelper.ExternalCashflow(p.Transactions.Where(t => t.Date.Date >= start.Date && t.Date.Date <= end.Date));
        }
        return cf;
    }

    /// <summary>
    /// Modified Dietz single-period return: (EndValue - StartValue - Cashflow) / (StartValue + 0.5 * Cashflow).
    /// Returns <c>null</c> when the denominator is zero (no capital deployed in the period).
    /// </summary>
    /// <param name="startValue">Portfolio value at the start of the period.</param>
    /// <param name="endValue">Portfolio value at the end of the period.</param>
    /// <param name="cashflow">Net external cashflow during the period (mid-period weighted).</param>
    /// <returns>Period return as a fraction, or <c>null</c> when the denominator is zero.</returns>
    private static decimal? ComputePeriodReturn(decimal startValue, decimal endValue, decimal cashflow)
    {
        decimal denominator = startValue + 0.5m * cashflow;
        if (denominator == 0m) { return null; }
        return (endValue - startValue - cashflow) / denominator;
    }

    // Computes the start value, end value, net external cashflow and Modified Dietz return for a single period.
    // Shared by the annual and monthly loops in BuildPerformance so both use identical start-/end-value,
    // cashflow and return computation logic. Returns (start value, end value, net cashflow, period return);
    // period return is null when undefined.
    private static async Task<(decimal, decimal, decimal, decimal?)> ComputePeriodMetricsAsync(
        IReadOnlyList<PositionSnapshot> positions,
        DateTime periodStart,
        DateTime periodEnd,
        PortfolioFxRateResolver fxResolver,
        CancellationToken ct)
    {
        decimal startValue = await GetPortfolioValueOnDateAsync(positions, periodStart.AddDays(-1), fxResolver, ct);
        decimal endValue = await GetPortfolioValueOnDateAsync(positions, periodEnd, fxResolver, ct);
        decimal cashflow = ExternalCashflowInPeriod(positions, periodStart, periodEnd);
        decimal? periodReturn = ComputePeriodReturn(startValue, endValue, cashflow);
        return (startValue, endValue, cashflow, periodReturn);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Shared series year range
    // ─────────────────────────────────────────────────────────────────────────

    // Computes the shared series bounds for the per-year KPI builders: the year of the first
    // transaction, the last year of the series (the current year while at least one signed position
    // is still open, otherwise the year of the last transaction) and whether such a position exists.
    // Positive and negative positions of different securities must not cancel each other for this
    // visibility decision. Returns (first series year, last series year, today's date, open-position flag).
    private static (int, int, DateTime, bool) GetSeriesYearRange(
        IReadOnlyList<PositionSnapshot> positions)
    {
        var firstDate = positions.SelectMany(p => p.Transactions).Min(t => t.Date).Date;
        var today = DateTime.UtcNow.Date;

        bool hasOpenPositionToday = positions.Any(p => SecurityValuationHelper.SharesHeldOnDate(p.Transactions, today) != 0m);
        int lastYear = hasOpenPositionToday
            ? today.Year
            : positions.SelectMany(p => p.Transactions).Max(t => t.Date).Year;

        return (firstDate.Year, lastYear, today, hasOpenPositionToday);
    }

    // Determines whether a series year is the still-running current year (YTD) and the reference date
    // its values are evaluated on: today for the YTD year, otherwise December 31st of that year.
    // Returns (YTD flag, year's reference date).
    private static (bool, DateTime) GetYearReferenceDate(
        int year, DateTime today, bool hasOpenPositionToday)
    {
        bool isYtd = year == today.Year && hasOpenPositionToday;
        return (isYtd, isYtd ? today : new DateTime(year, 12, 31, 0, 0, 0, DateTimeKind.Utc));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Cashflow
    // ─────────────────────────────────────────────────────────────────────────

    private PortfolioCashflowDto BuildCashflow(
        IReadOnlyList<PositionSnapshot> positions,
        decimal depotCashBalance,
        decimal totalMarketValue)
    {
        if (positions.Count == 0)
        {
            return new PortfolioCashflowDto(0m, 0m, 0m, CalculateLiquidityRatio(depotCashBalance, totalMarketValue), depotCashBalance, totalMarketValue);
        }

        int currentYear = DateTime.UtcNow.Year;
        var yearStart = new DateTime(currentYear, 1, 1);

        decimal netDeposits = 0m;
        decimal netDividends = 0m;
        decimal realizedGains = 0m;

        foreach (var p in positions)
        {
            var currentYearTx = p.Transactions.Where(t => t.Date.Year == currentYear).ToList();

            netDeposits += SecurityCashflowHelper.NetTradeFlow(currentYearTx);
            netDividends += SecurityCashflowHelper.NetDividends(currentYearTx);

            // Realized gains this year = delta between FIFO realized gains up to now and FIFO realized gains
            // computed on transactions strictly before the current year (isolates sells within the year).
            var beforeYear = p.Transactions.Where(t => t.Date < yearStart).ToList();
            decimal realizedBeforeYear = beforeYear.Count > 0 ? _fifo.Calculate(beforeYear).RealizedGains : 0m;
            realizedGains += p.Fifo.RealizedGains - realizedBeforeYear;
        }

        return new PortfolioCashflowDto(
            netDeposits,
            netDividends,
            realizedGains,
            CalculateLiquidityRatio(depotCashBalance, totalMarketValue),
            depotCashBalance,
            totalMarketValue);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Depot development
    // ─────────────────────────────────────────────────────────────────────────

    // Builds the year-over-year depot development series: for every calendar year from the first
    // transaction year up to the current year (or the last transaction year when nothing is held
    // anymore) one row with the year-end market value, the year's net dividends and the FIFO-based
    // cumulative invested capital at that reference date. The start value of the first year is the
    // year's own cumulative invested capital; later years reuse the previous year's end value.
    private async Task<PortfolioDepotDevelopmentDto> BuildDepotDevelopmentAsync(
        IReadOnlyList<PositionSnapshot> positions,
        PortfolioFxRateResolver fxResolver,
        CancellationToken ct)
    {
        if (positions.Count == 0)
        {
            return new PortfolioDepotDevelopmentDto([]);
        }

        var (firstYear, lastYear, today, hasOpenPositionToday) = GetSeriesYearRange(positions);

        var years = new List<PortfolioDepotDevelopmentYear>();
        decimal previousYearEndValue = 0m;

        for (int year = firstYear; year <= lastYear; year++)
        {
            var (isYtd, referenceDate) = GetYearReferenceDate(year, today, hasOpenPositionToday);

            decimal yearEndValue = await GetPortfolioValueOnDateAsync(positions, referenceDate, fxResolver, ct);
            decimal netDividends = 0m;
            decimal netFlow = 0m;
            decimal cumulativeInvestedCapital = 0m;

            foreach (var p in positions)
            {
                var yearTx = p.Transactions.Where(t => t.Date.Year == year).ToList();
                netDividends += SecurityCashflowHelper.NetDividends(yearTx);
                netFlow += SecurityCashflowHelper.NetTradeFlow(yearTx);

                var fifo = _fifo.Calculate(p.Transactions.Where(t => t.Date.Date <= referenceDate).ToList());
                cumulativeInvestedCapital += fifo.TotalCostBasis - fifo.StandaloneFeeTotal;
            }

            decimal yearStartValue = year == firstYear ? cumulativeInvestedCapital : previousYearEndValue;

            years.Add(new PortfolioDepotDevelopmentYear(year, isYtd, yearStartValue, yearEndValue, netDividends, cumulativeInvestedCapital, netFlow));
            previousYearEndValue = yearEndValue;
        }

        return new PortfolioDepotDevelopmentDto(years);
    }

    private static decimal? CalculateLiquidityRatio(decimal depotCashBalance, decimal totalMarketValue)
    {
        if (depotCashBalance < 0m || totalMarketValue <= 0m)
        {
            return null;
        }

        var denominator = totalMarketValue + depotCashBalance;
        return denominator > 0m ? depotCashBalance / denominator : null;
    }
}
