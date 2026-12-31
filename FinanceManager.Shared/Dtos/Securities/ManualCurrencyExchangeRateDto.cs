namespace FinanceManager.Shared.Dtos.Securities;

/// <summary>
/// User-owned manually entered foreign-exchange rate using the convention "foreign currency units per 1 EUR".
/// </summary>
/// <param name="Id">Identifier of the manual exchange-rate record.</param>
/// <param name="CurrencyCode">ISO-4217 currency code of the foreign currency (uppercase).</param>
/// <param name="Date">Date the rate applies to.</param>
/// <param name="RatePerEur">Foreign currency units per 1 EUR.</param>
/// <param name="CreatedUtc">UTC timestamp when the record was created.</param>
/// <param name="ModifiedUtc">UTC timestamp when the record was last modified, or <c>null</c>.</param>
/// <returns>A manual currency exchange-rate record.</returns>
public sealed record ManualCurrencyExchangeRateDto(
    Guid Id,
    string CurrencyCode,
    DateTime Date,
    decimal RatePerEur,
    DateTime CreatedUtc,
    DateTime? ModifiedUtc);
