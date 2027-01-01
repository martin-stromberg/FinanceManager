using FinanceManager.Application.Securities;
using FinanceManager.Domain.Securities;
using FinanceManager.Shared.Dtos.Portfolio;

namespace FinanceManager.Infrastructure.Portfolio;

/// <summary>
/// Result of one report-local FX resolution. A missing result is represented by <see cref="RatePerEur"/>
/// being <c>null</c> rather than by throwing, because reports must remain partially calculable.
/// </summary>
/// <param name="RatePerEur">Foreign currency units per 1 EUR, or <c>null</c> when missing.</param>
/// <param name="RateDate">Date of the rate actually used, or <c>null</c> when missing.</param>
/// <param name="Source">Origin of the rate, or <c>null</c> when missing.</param>
/// <param name="IsManual"><c>true</c> when the rate came from user-owned manual entries.</param>
/// <returns>An FX-resolution result.</returns>
public sealed record PortfolioFxRateResolution(decimal? RatePerEur, DateTime? RateDate, string? Source, bool IsManual);

/// <summary>
/// Resolves FX rates for one portfolio-report calculation. The resolver enforces the report-specific
/// rule that only rates dated on or before the requested valuation date may be used, falls back to
/// user-owned manual rates when no objective rate satisfies that rule, buffers resolutions per
/// calculation and records every distinct currency/date usage for quality reporting.
/// </summary>
public sealed class PortfolioFxRateResolver
{
    private const string ManualSource = "Manual";
    private readonly IFxRateService _fxRates;
    private readonly Dictionary<string, List<(DateTime Date, decimal RatePerEur)>> _manualRates;
    private readonly Dictionary<(string CurrencyCode, DateTime RequestedDate), PortfolioFxRateResolution> _cache = [];
    private readonly Dictionary<(string CurrencyCode, DateTime RequestedDate), PortfolioFxRateUsageDto> _usages = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="PortfolioFxRateResolver"/> class.
    /// </summary>
    /// <param name="fxRates">Shared objective FX-rate service.</param>
    /// <param name="manualRates">Manual rates owned by the report user; they are copied and normalized for this calculation.</param>
    public PortfolioFxRateResolver(IFxRateService fxRates, IEnumerable<ManualCurrencyExchangeRate> manualRates)
    {
        _fxRates = fxRates ?? throw new ArgumentNullException(nameof(fxRates));
        _manualRates = (manualRates ?? [])
            .GroupBy(r => r.CurrencyCode.Trim().ToUpperInvariant())
            .ToDictionary(
                g => g.Key,
                g => g.Select(r => (r.Date.Date, r.RatePerEur)).OrderBy(r => r.Date).ToList(),
                StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Resolves the FX rate for one currency and valuation date. EUR short-circuits to the fixed identity rate.
    /// Future-dated generic fallback rates from <see cref="IFxRateService"/> are rejected in the report context.
    /// </summary>
    /// <param name="currencyCode">ISO-4217 currency code.</param>
    /// <param name="requestedDate">Valuation date (date component only).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The usable rate or a missing result.</returns>
    public async Task<PortfolioFxRateResolution> ResolveAsync(string currencyCode, DateTime requestedDate, CancellationToken ct)
    {
        var currency = (currencyCode ?? string.Empty).Trim().ToUpperInvariant();
        var date = requestedDate.Date;
        var key = (currency, date);
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        PortfolioFxRateResolution resolved;
        if (currency == "EUR")
        {
            resolved = new PortfolioFxRateResolution(1m, date, "Fixed", IsManual: false);
        }
        else
        {
            var objective = await _fxRates.GetRateAsync(currency, date, ct);
            if (IsUsable(objective, date))
            {
                resolved = new PortfolioFxRateResolution(objective!.RatePerEur, objective.Date.Date, objective.Source, IsManual: false);
            }
            else
            {
                resolved = ResolveManual(currency, date) ?? new PortfolioFxRateResolution(null, null, null, IsManual: false);
            }
        }

        _cache[key] = resolved;
        if (currency != "EUR")
        {
            _usages[key] = CreateUsage(currency, date, resolved);
        }
        return resolved;
    }

    /// <summary>
    /// Gets the deduplicated usage observations collected so far in deterministic order.
    /// </summary>
    /// <returns>Deduplicated FX-rate usage metadata.</returns>
    public IReadOnlyList<PortfolioFxRateUsageDto> GetUsages()
    {
        return _usages.Values
            .OrderBy(u => u.CurrencyCode, StringComparer.Ordinal)
            .ThenBy(u => u.RequestedDate)
            .ToList();
    }

    private static bool IsUsable(FxRate? rate, DateTime requestedDate)
        => rate != null && rate.RatePerEur > 0m && rate.Date.Date <= requestedDate.Date;

    private PortfolioFxRateResolution? ResolveManual(string currency, DateTime requestedDate)
    {
        if (!_manualRates.TryGetValue(currency, out var rates))
        {
            return null;
        }

        var rate = rates
            .Where(r => r.Date <= requestedDate && r.RatePerEur > 0m)
            .OrderByDescending(r => r.Date)
            .Select(r => (PortfolioFxRateResolution?)new PortfolioFxRateResolution(r.RatePerEur, r.Date, ManualSource, IsManual: true))
            .FirstOrDefault();
        return rate;
    }

    private static PortfolioFxRateUsageDto CreateUsage(string currency, DateTime requestedDate, PortfolioFxRateResolution resolved)
    {
        var isFallback = resolved.RateDate.HasValue && resolved.RateDate.Value.Date < requestedDate.Date;
        int? staleness = resolved.RateDate.HasValue ? (requestedDate.Date - resolved.RateDate.Value.Date).Days : null;
        return new PortfolioFxRateUsageDto(
            currency,
            requestedDate,
            resolved.RateDate,
            resolved.RatePerEur,
            resolved.Source,
            resolved.IsManual,
            isFallback,
            staleness,
            IsMissing: !resolved.RatePerEur.HasValue);
    }
}
