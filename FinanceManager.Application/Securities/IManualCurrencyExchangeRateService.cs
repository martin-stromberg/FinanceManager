using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Application.Securities;

/// <summary>
/// Provides user-scoped access to manually entered foreign-exchange rates. Manual rates use the
/// convention "foreign currency units per 1 EUR" and are stored separately from the global reference pool.
/// </summary>
public interface IManualCurrencyExchangeRateService
{
    /// <summary>
    /// Lists all manual exchange rates owned by the given user.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user's manual exchange rates ordered by currency and date.</returns>
    Task<IReadOnlyList<ManualCurrencyExchangeRateDto>> ListAsync(Guid ownerUserId, CancellationToken ct);

    /// <summary>
    /// Creates or corrects the manual exchange rate owned by the given user for the requested currency and date.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier; never taken from the client payload.</param>
    /// <param name="request">Manual exchange-rate input.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The persisted manual exchange rate.</returns>
    Task<ManualCurrencyExchangeRateDto> UpsertAsync(Guid ownerUserId, ManualCurrencyExchangeRateRequest request, CancellationToken ct);
}
