using System.ComponentModel.DataAnnotations;

namespace FinanceManager.Shared.Dtos.Securities;

/// <summary>
/// Request payload to create or correct a user-owned manual foreign-exchange rate.
/// The rate uses the convention "foreign currency units per 1 EUR".
/// </summary>
public sealed class ManualCurrencyExchangeRateRequest
{
    /// <summary>ISO-4217 currency code of the foreign currency. EUR is not accepted because its rate is fixed at 1.</summary>
    [Required, StringLength(3, MinimumLength = 3)]
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>Date the manual rate applies to.</summary>
    [Required]
    public DateTime Date { get; set; } = DateTime.Today;

    /// <summary>Foreign currency units per 1 EUR. Must be positive; validated by the application service so no artificial upper or lower precision bound is imposed here.</summary>
    public decimal RatePerEur { get; set; }
}
