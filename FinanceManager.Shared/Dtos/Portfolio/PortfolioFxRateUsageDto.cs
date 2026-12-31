namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// Describes one deduplicated FX-rate resolution performed while calculating a portfolio report.
/// Missing observations are included so incomplete report sections remain auditable.
/// </summary>
/// <param name="CurrencyCode">ISO-4217 foreign currency code.</param>
/// <param name="RequestedDate">Valuation date for which a rate was requested.</param>
/// <param name="RateDate">Date of the rate actually used, or <c>null</c> when no usable rate exists.</param>
/// <param name="RatePerEur">Foreign currency units per 1 EUR, or <c>null</c> when no usable rate exists.</param>
/// <param name="Source">Origin of the rate, or <c>null</c> when no usable rate exists.</param>
/// <param name="IsManual"><c>true</c> when the rate came from the current user's manual entries.</param>
/// <param name="IsFallback"><c>true</c> when <paramref name="RateDate"/> is older than <paramref name="RequestedDate"/>.</param>
/// <param name="StalenessDays">Number of days between requested and actual rate date, or <c>null</c> when missing.</param>
/// <param name="IsMissing"><c>true</c> when no usable rate exists for the requested date.</param>
/// <returns>An FX-rate usage metadata record.</returns>
public sealed record PortfolioFxRateUsageDto(
    string CurrencyCode,
    DateTime RequestedDate,
    DateTime? RateDate,
    decimal? RatePerEur,
    string? Source,
    bool IsManual,
    bool IsFallback,
    int? StalenessDays,
    bool IsMissing);
