namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// Loads the reversal-resolved ("effective") security transaction basis for a user, shared by the
/// portfolio analysis report, the single-security return analysis and the security position API so
/// all calculate on identical canonical data (Issues #740/#734).
/// </summary>
public interface IEffectiveSecurityTransactionService
{
    /// <summary>
    /// Loads and resolves the effective transactions for every security owned by the user, or for a
    /// single security when <paramref name="securityId"/> is given.
    /// </summary>
    /// <param name="ownerUserId">Owner user id; all postings are scoped to this user via the owning security.</param>
    /// <param name="securityId">Optional security id to restrict the result to a single security.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Effective transactions per security id.</returns>
    Task<IReadOnlyDictionary<Guid, EffectiveSecurityTransactions>> LoadAsync(Guid ownerUserId, Guid? securityId, CancellationToken ct);
}
