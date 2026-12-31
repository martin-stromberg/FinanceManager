namespace FinanceManager.Shared.Dtos.Portfolio;

/// <summary>
/// Carries the current valuation metadata of one portfolio position, including the native market value,
/// the security-price date, the FX rate actually used and the resulting EUR market value.
/// </summary>
/// <param name="SecurityId">Identifier of the security.</param>
/// <param name="SecurityName">Display name of the security.</param>
/// <param name="CurrencyCode">Currency in which the security price is quoted.</param>
/// <param name="CurrentSecurityPrice">Latest security price used for the current valuation.</param>
/// <param name="SecurityPriceDate">Date of the latest security price, or <c>null</c> when no price exists.</param>
/// <param name="NativeMarketValue">Current market value in the security's own currency before FX conversion.</param>
/// <param name="FxRatePerEur">Foreign currency units per 1 EUR used for conversion, or <c>null</c> when missing.</param>
/// <param name="FxRateDate">Date of the FX rate used, or <c>null</c> when missing.</param>
/// <param name="FxRateSource">Origin of the FX rate (for example provider/source name or manual), or <c>null</c> when missing.</param>
/// <param name="FxRateIsManual"><c>true</c> when a user-entered manual fallback rate was used.</param>
/// <param name="FxRateIsFallback"><c>true</c> when the FX rate date is older than the requested valuation date.</param>
/// <param name="EurMarketValue">Current market value after conversion to EUR, or <c>null</c> when the position was excluded.</param>
/// <param name="IsExcluded"><c>true</c> when the position is excluded from all report aggregates because no usable FX rate exists.</param>
/// <param name="MissingFxRate"><c>true</c> when no usable FX rate exists for the current valuation.</param>
/// <returns>A per-position FX quality metadata record.</returns>
public sealed record PortfolioFxPositionQualityDto(
    Guid SecurityId,
    string SecurityName,
    string CurrencyCode,
    decimal CurrentSecurityPrice,
    DateTime? SecurityPriceDate,
    decimal NativeMarketValue,
    decimal? FxRatePerEur,
    DateTime? FxRateDate,
    string? FxRateSource,
    bool FxRateIsManual,
    bool FxRateIsFallback,
    decimal? EurMarketValue,
    bool IsExcluded,
    bool MissingFxRate);
