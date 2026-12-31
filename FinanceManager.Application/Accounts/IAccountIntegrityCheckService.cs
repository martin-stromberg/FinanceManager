namespace FinanceManager.Application.Accounts;

/// <summary>
/// Read-only integrity check of the monitor: compares raw bank postings, bank posting aggregates
/// and the carried-forward balance of every account of a user and reports divergences without
/// ever correcting them. Uses one short deferred read transaction per account so writers are
/// never blocked.
/// </summary>
public interface IAccountIntegrityCheckService
{
    /// <summary>
    /// Checks every account of the user and returns the findings of the diverging accounts.
    /// Unreadable values are reported as findings with a null balance difference, never as zero.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One finding per diverging account; empty when everything is consistent.</returns>
    Task<IReadOnlyList<AccountIntegrityFinding>> CheckUserAsync(Guid userId, CancellationToken ct = default);
}
