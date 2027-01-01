using FinanceManager.Application.Accounts;

namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Delivers the persistent divergence notifications of the account integrity monitor to the
/// owning user. Notifications are keyed by account and finding fingerprint, so a repeated
/// identical finding is reported at most once every 24 hours while a changed finding is
/// reported immediately. An existing notification of the same key is reused — never duplicated.
/// </summary>
public interface IAccountIntegrityNotifier
{
    /// <summary>
    /// Delivers one notification per confirmed finding of the user, respecting the
    /// 24-hour repetition rule per unchanged fingerprint.
    /// </summary>
    /// <param name="userId">Owner user identifier; receives all findings of the own accounts.</param>
    /// <param name="findings">Confirmed findings of the second measurement.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The number of delivered or refreshed notifications.</returns>
    Task<int> NotifyAsync(Guid userId, IReadOnlyList<AccountIntegrityFinding> findings, CancellationToken ct = default);
}
