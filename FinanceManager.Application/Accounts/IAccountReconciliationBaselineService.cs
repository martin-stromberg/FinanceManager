namespace FinanceManager.Application.Accounts;

/// <summary>
/// Captures the immutable baseline values of accounts before any correction, rebuild or restore
/// may overwrite them, and creates the one-time reconciliation runs of the introducing deployment.
/// Without a durably stored evidence neither a rebuild nor a restore may change any data.
/// </summary>
public interface IAccountReconciliationBaselineService
{
    /// <summary>
    /// Creates one pending reconciliation run per existing user inside a single transaction when the
    /// installation-wide bootstrap marker is still open, and completes the marker. Idempotent: does
    /// nothing once the marker is completed. Users created afterwards never receive a run.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the bootstrap has finished or was already completed.</returns>
    Task EnsureBootstrapAsync(CancellationToken ct = default);

    /// <summary>
    /// Captures the baseline values of every account of the user that has no protocol entry yet,
    /// each in its own short write transaction. Runs while the reconciliation run is open;
    /// ends immediately when no run exists or the run is completed. Calls
    /// <see cref="EnsureBootstrapAsync"/> first so a missing bootstrap is caught up.
    /// Accounts whose capture repeatedly conflicts with concurrent writes are retried in bounded
    /// completeness rounds inside the call; accounts still missing afterwards are reported in
    /// <see cref="AccountBaselineCaptureResult.AccountsMissingCapture"/>. Single-shot callers
    /// (aggregate rebuild, backup restore) must abort before their first mutation when that list
    /// is not empty — without durably stored evidence they may not change any data. The multi-pass
    /// reconciliation instead tolerates the deferral and captures the accounts in its next pass.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accounts with unreadable balances, accounts without a computable target and existing accounts still missing a protocol entry.</returns>
    Task<AccountBaselineCaptureResult> EnsureCapturedAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Captures the accounts restored by a backup import that have no protocol entry yet, using the
    /// balance from the backup, and clears the restore interruption marker of the run afterwards —
    /// but only when the capture is complete: while any existing account lacks an entry the marker
    /// stays set, so the continuation of the open run captures the missing accounts with the correct
    /// interrupted-restore provenance. Callers must abort the restore before its final mutations
    /// when <see cref="AccountBaselineCaptureResult.AccountsMissingCapture"/> is not empty.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accounts with unreadable balances, accounts without a computable target and existing accounts still missing a protocol entry.</returns>
    Task<AccountBaselineCaptureResult> CaptureRestoredAsync(Guid userId, CancellationToken ct = default);
}
