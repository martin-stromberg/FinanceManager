namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Delivers the persistent user notifications of the one-time account reconciliation:
/// the completion or failure result after the run finishes, and the interruption hint when an
/// open run has no queued or running task. Notifications contain counts only — never amounts,
/// account names or raw values — and are written in the preferred language of the owning user.
/// </summary>
public interface IAccountReconciliationNotifier
{
    /// <summary>
    /// Delivers the result notification of the user's finished run exactly once. The notification
    /// row, its read-back proof and the <c>NotifiedUtc</c> marker of the run are written in a
    /// single transaction, so a crash can neither lose nor duplicate the notification.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a notification was delivered; false when there was nothing to deliver.</returns>
    Task<bool> DeliverResultAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Delivers all due result notifications of every user: finished runs whose
    /// <c>NotifiedUtc</c> is still empty. Used by the integrity monitor to catch up deliveries
    /// that were lost between run completion and notification.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The number of delivered notifications.</returns>
    Task<int> DeliverPendingAsync(CancellationToken ct = default);

    /// <summary>
    /// Delivers the interruption hint once per attempt when the user's run is still open
    /// (pending or running) but no queued or running reconciliation task exists for the user.
    /// At most one notification per attempt is created; the deduplication key contains the
    /// attempt count. A failed run is not reported here because its failure notification
    /// was already delivered.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a notification was delivered; false otherwise.</returns>
    Task<bool> DeliverInterruptionAsync(Guid userId, CancellationToken ct = default);
}
