namespace FinanceManager.Application.Accounts;

/// <summary>
/// Machine-readable discrimination of the operation stage at which a single-shot caller
/// (aggregate rebuild or backup restore) aborted because the baseline capture stayed incomplete.
/// The stage decides which user-facing explanation is state-truthful: before the first mutation
/// no data was changed, while a restore aborted at the post-import capture has already applied
/// the backup data and only the final rebuild is still outstanding.
/// </summary>
public enum AccountBaselineCaptureAbortStage
{
    /// <summary>
    /// The abort happened before any mutation of the operation ran — neither user data nor
    /// derived data was changed. Retrying the operation once the concurrent writes end is safe.
    /// </summary>
    BeforeDataChanges = 0,

    /// <summary>
    /// The abort happened at the post-import capture of a backup restore: the backup data is
    /// already applied and the restore marker stays set, but the final aggregate rebuild did not
    /// run. The open reconciliation is re-enqueued and continues automatically; the user should
    /// retry the restore once the concurrent writes end.
    /// </summary>
    AfterDataImport = 1
}
