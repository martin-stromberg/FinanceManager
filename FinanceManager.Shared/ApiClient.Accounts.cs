using System.Net.Http.Json;

namespace FinanceManager.Shared;

public partial class ApiClient
{
    #region Accounts

    /// <summary>
    /// Lists accounts for the current user with optional pagination and bank contact filter.
    /// </summary>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="bankContactId">The bank contact id.</param>
    /// <param name="q">The q.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<IReadOnlyList<AccountDto>> GetAccountsAsync(int skip = 0, int take = 100, Guid? bankContactId = null, string? q = null, CancellationToken ct = default)
    {
        var query = new List<string>
        {
            $"skip={skip}",
            $"take={take}"
        };
        if (bankContactId.HasValue) query.Add($"bankContactId={Uri.EscapeDataString(bankContactId.Value.ToString())}");
        if (!string.IsNullOrWhiteSpace(q)) query.Add($"q={Uri.EscapeDataString(q.Trim())}");
        var url = $"api/accounts?{string.Join('&', query)}";
        var resp = await _http.GetAsync(url, ct);
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<IReadOnlyList<AccountDto>>(cancellationToken: ct) ?? Array.Empty<AccountDto>();
    }

    /// <summary>
    /// Gets account statistics for the current user and optional account search text.
    /// </summary>
    /// <param name="q">The q.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<AccountStatisticsDto> GetAccountStatisticsAsync(string? q = null, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(q)) query.Add($"q={Uri.EscapeDataString(q.Trim())}");
        var url = query.Count == 0 ? "api/accounts/statistics" : $"api/accounts/statistics?{string.Join('&', query)}";
        var resp = await _http.GetAsync(url, ct);
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<AccountStatisticsDto>(cancellationToken: ct) ?? AccountStatisticsDto.Empty;
    }

    /// <summary>
    /// Gets a single account by id or null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<AccountDto?> GetAccountAsync(Guid id, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/accounts/{id}", ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<AccountDto>(cancellationToken: ct);
    }

    /// <summary>
    /// Gets the monthly income/expense split series of a single account including
    /// current/previous month sums and year-to-date sums of the current calendar year.
    /// </summary>
    /// <param name="accountId">Identifier of the account.</param>
    /// <param name="take">Maximum number of months to return.</param>
    /// <param name="maxYearsBack">Optional maximum number of years to include.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<AggregateSplitSeriesDto?> Accounts_GetAggregateSplitAsync(Guid accountId, int take = 36, int? maxYearsBack = null, CancellationToken ct = default)
    {
        var url = $"api/accounts/{accountId}/aggregates/split?take={take}";
        if (maxYearsBack.HasValue) url += $"&maxYearsBack={maxYearsBack.Value}";
        var resp = await _http.GetAsync(url, ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<AggregateSplitSeriesDto>(cancellationToken: ct);
    }

    /// <summary>
    /// Creates a new account.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<AccountDto> CreateAccountAsync(AccountCreateRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("api/accounts", request, ct);
        await EnsureSuccessOrSetErrorAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<AccountDto>(cancellationToken: ct))!;
    }

    /// <summary>
    /// Updates an existing account. Returns null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<AccountDto?> UpdateAccountAsync(Guid id, AccountUpdateRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PutAsJsonAsync($"api/accounts/{id}", request, ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<AccountDto>(cancellationToken: ct);
    }

    /// <summary>
    /// Deletes an account. Returns false when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<bool> DeleteAccountAsync(Guid id, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/accounts/{id}", ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return false;
        await EnsureSuccessOrSetErrorAsync(resp);
        return true;
    }

    /// <summary>
    /// Assigns a symbol attachment to an account.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="attachmentId">The attachment id.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task SetAccountSymbolAsync(Guid id, Guid attachmentId, CancellationToken ct = default)
    {
        var resp = await _http.PostAsync($"api/accounts/{id}/symbol/{attachmentId}", content: null, ct);
        await EnsureSuccessOrSetErrorAsync(resp);
    }

    /// <summary>
    /// Clears the symbol attachment from an account.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task ClearAccountSymbolAsync(Guid id, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/accounts/{id}/symbol", ct);
        await EnsureSuccessOrSetErrorAsync(resp);
    }

    /// <summary>
    /// Returns the list of linked sub-IBANs for a collection account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    public async Task<IReadOnlyList<string>> GetLinkedIbansAsync(Guid accountId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/accounts/{accountId}/linked-ibans", ct);
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<IReadOnlyList<string>>(cancellationToken: ct) ?? Array.Empty<string>();
    }

    /// <summary>
    /// Adds a linked sub-IBAN to a collection account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task AddLinkedIbanAsync(Guid accountId, AccountLinkedIbanUpsertRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync($"api/accounts/{accountId}/linked-ibans", request, ct);
        await EnsureSuccessOrSetErrorAsync(resp);
    }

    /// <summary>
    /// Removes a linked sub-IBAN from a collection account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="iban">The iban.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task RemoveLinkedIbanAsync(Guid accountId, string iban, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/accounts/{accountId}/linked-ibans/{Uri.EscapeDataString(iban)}", ct);
        await EnsureSuccessOrSetErrorAsync(resp);
    }

    /// <summary>
    /// Returns the identifiers of the savings plans linked to the account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Read-only list of savings plan ids, or <c>null</c> when the account was not found.</returns>
    public async Task<IReadOnlyList<Guid>?> GetSavingsPlanLinksAsync(Guid accountId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/accounts/{accountId}/savings-plan-links", ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<IReadOnlyList<Guid>>(cancellationToken: ct) ?? Array.Empty<Guid>();
    }

    /// <summary>
    /// Returns the posting rules of the account ordered by their evaluation index.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Read-only list of <see cref="AccountPostingRuleDto"/>.</returns>
    public async Task<IReadOnlyList<AccountPostingRuleDto>> GetPostingRulesAsync(Guid accountId, CancellationToken ct = default)
    {
        var resp = await _http.GetAsync($"api/accounts/{accountId}/posting-rules", ct);
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<IReadOnlyList<AccountPostingRuleDto>>(cancellationToken: ct) ?? Array.Empty<AccountPostingRuleDto>();
    }

    /// <summary>
    /// Creates or updates a posting rule of the account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="request">Request payload with the rule data.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task UpsertPostingRuleAsync(Guid accountId, AccountPostingRuleUpsertRequest request, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync($"api/accounts/{accountId}/posting-rules", request, ct);
        await EnsureSuccessOrSetErrorAsync(resp);
    }

    /// <summary>
    /// Removes a posting rule of the account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="ruleId">Identifier of the rule to remove.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task RemovePostingRuleAsync(Guid accountId, Guid ruleId, CancellationToken ct = default)
    {
        var resp = await _http.DeleteAsync($"api/accounts/{accountId}/posting-rules/{ruleId}", ct);
        await EnsureSuccessOrSetErrorAsync(resp);
    }

    /// <summary>
    /// Enqueues a background task that re-evaluates the posting type of all bank postings of the account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The enqueued <see cref="BackgroundTaskInfo"/>.</returns>
    public async Task<BackgroundTaskInfo> EnqueuePostingTypeReevaluationAsync(Guid accountId, CancellationToken ct = default)
    {
        var resp = await _http.PostAsync($"api/accounts/{accountId}/posting-types/reclassify", content: null, ct);
        await EnsureSuccessOrSetErrorAsync(resp);
        return await resp.Content.ReadFromJsonAsync<BackgroundTaskInfo>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Missing background task info response.");
    }

    #endregion Accounts
}
