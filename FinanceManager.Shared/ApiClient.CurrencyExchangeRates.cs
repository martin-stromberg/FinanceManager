using System.Net.Http.Json;

namespace FinanceManager.Shared;

public partial class ApiClient
{
    #region Manual Currency Exchange Rates

    /// <summary>
    /// Lists the current user's manually entered foreign-exchange rates.
    /// </summary>
    /// <param name="ct">Cancellation token used to cancel the HTTP request.</param>
    /// <returns>The user's manual exchange rates.</returns>
    /// <exception cref="HttpRequestException">Thrown when the HTTP request fails or the server returns a non-success status code.</exception>
    public async Task<IReadOnlyList<ManualCurrencyExchangeRateDto>> CurrencyExchangeRates_GetManualAsync(CancellationToken ct = default)
    {
        var resp = await _http.GetAsync("api/currency-exchange-rates/manual", ct);
        await EnsureSuccessOrSetErrorAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<IReadOnlyList<ManualCurrencyExchangeRateDto>>(cancellationToken: ct))!;
    }

    /// <summary>
    /// Creates or corrects one of the current user's manual foreign-exchange rates.
    /// Returns <c>null</c> when the request payload was rejected as invalid.
    /// </summary>
    /// <param name="request">Manual exchange-rate payload.</param>
    /// <param name="ct">Cancellation token used to cancel the HTTP request.</param>
    /// <returns>The persisted rate, or <c>null</c> on validation failure.</returns>
    /// <exception cref="HttpRequestException">Thrown when the HTTP request fails for reasons other than a validation (400) response.</exception>
    public async Task<ManualCurrencyExchangeRateDto?> CurrencyExchangeRates_UpsertManualAsync(ManualCurrencyExchangeRateRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PutAsJsonAsync("api/currency-exchange-rates/manual", request, ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            await TrySetErrorFromResponseAsync(resp);
            return null;
        }

        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<ManualCurrencyExchangeRateDto>(cancellationToken: ct);
    }

    #endregion Manual Currency Exchange Rates
}
