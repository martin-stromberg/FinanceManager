using FinanceManager.Domain.Accounts;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Accounts;

/// <summary>
/// Small value type representing a signed balance delta for a single account.
/// Multiple entries for the same account are netted by <see cref="AccountBalanceDeltaApplier"/>.
/// </summary>
internal readonly struct AccountBalanceDelta
{
    /// <summary>
    /// Creates a new balance delta entry.
    /// </summary>
    /// <param name="accountId">Identifier of the affected account.</param>
    /// <param name="delta">Signed amount to add to the account balance.</param>
    public AccountBalanceDelta(Guid accountId, decimal delta)
    {
        AccountId = accountId;
        Delta = delta;
    }

    /// <summary>
    /// Identifier of the affected account.
    /// </summary>
    public Guid AccountId { get; }

    /// <summary>
    /// Signed amount to add to the account balance.
    /// </summary>
    public decimal Delta { get; }
}

/// <summary>
/// Internal helper that centralizes netting, validation and exactly-once application of account balance
/// deltas within the current <see cref="AppDbContext"/>. The helper never saves changes itself; the
/// surrounding transaction stays in charge of persistence.
/// </summary>
internal static class AccountBalanceDeltaApplier
{
    /// <summary>
    /// Nets the provided deltas per account and applies exactly one <see cref="Account.AdjustBalance"/>
    /// call per affected account. Accounts whose deltas net to zero are fully skipped. All non-zero
    /// accounts are loaded tracked from the same context; if any non-zero account is missing or the
    /// result count does not match, an <see cref="InvalidOperationException"/> is thrown before any
    /// balance is adjusted (fail-closed).
    /// </summary>
    /// <param name="db">The current application database context.</param>
    /// <param name="deltas">The balance deltas to net and apply.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="InvalidOperationException">Thrown when a non-zero account cannot be loaded.</exception>
    public static async Task ApplyAsync(AppDbContext db, IEnumerable<AccountBalanceDelta> deltas, CancellationToken ct)
    {
        var netted = new Dictionary<Guid, decimal>();
        foreach (var d in deltas)
        {
            netted.TryGetValue(d.AccountId, out var current);
            netted[d.AccountId] = current + d.Delta;
        }

        var nonZero = netted.Where(kvp => kvp.Value != 0m).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        if (nonZero.Count == 0) { return; }

        var accountIds = nonZero.Keys.ToList();
        var accounts = await db.Accounts.Where(a => accountIds.Contains(a.Id)).ToListAsync(ct);
        if (accounts.Count != accountIds.Count)
        {
            var found = accounts.Select(a => a.Id).ToHashSet();
            var missing = accountIds.Where(id => !found.Contains(id)).ToList();
            throw new InvalidOperationException($"AccountBalanceDeltaApplier: {missing.Count} account(s) with non-zero delta not found: {string.Join(", ", missing)}");
        }

        foreach (var account in accounts)
        {
            account.AdjustBalance(nonZero[account.Id]);
        }
    }
}
