using System.Net.Http.Json;

namespace FinanceManager.Shared;

public partial class ApiClient
{
    #region AccountReconciliation

    /// <summary>
    /// Gets the one-time account reconciliation run of the current user.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<AccountReconciliationRunDto?> AccountReconciliation_GetRunAsync(CancellationToken ct = default)
    {
        var resp = await _http.GetAsync("api/accounts/reconciliation", ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<AccountReconciliationRunDto>(cancellationToken: ct);
    }

    /// <summary>
    /// Lists a page of the reconciliation protocol entries of the current user, accounts with deviations first.
    /// </summary>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<IReadOnlyList<AccountReconciliationEntryDto>> AccountReconciliation_ListEntriesAsync(int skip = 0, int take = 100, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/accounts/reconciliation/entries?skip={skip}&take={take}", ct);
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<IReadOnlyList<AccountReconciliationEntryDto>>(cancellationToken: ct) ?? Array.Empty<AccountReconciliationEntryDto>();
    }

    /// <summary>
    /// Gets one reconciliation protocol entry of the current user.
    /// Returns null when the entry does not exist or does not belong to the current user.
    /// </summary>
    /// <param name="entryId">Identifier of the protocol entry.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<AccountReconciliationEntryDto?> AccountReconciliation_GetEntryAsync(Guid entryId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/accounts/reconciliation/entries/{entryId}", ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<AccountReconciliationEntryDto>(cancellationToken: ct);
    }

    /// <summary>
    /// Lists the diverging aggregate period values of one reconciliation protocol entry of the current user.
    /// Returns null when the entry does not exist or does not belong to the current user.
    /// </summary>
    /// <param name="entryId">Identifier of the protocol entry.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<IReadOnlyList<AccountReconciliationAggregateEntryDto>?> AccountReconciliation_ListAggregatesAsync(Guid entryId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/accounts/reconciliation/entries/{entryId}/aggregates", ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<IReadOnlyList<AccountReconciliationAggregateEntryDto>>(cancellationToken: ct) ?? Array.Empty<AccountReconciliationAggregateEntryDto>();
    }

    #endregion AccountReconciliation
}
