namespace FinanceManager.Application.Accounts;

/// <summary>
/// Thrown when a single-shot caller (aggregate rebuild or backup restore) cannot continue because
/// the baseline capture is incomplete: at least one existing account has no durably stored protocol
/// entry after the bounded capture retries. Without that evidence neither a rebuild nor a restore
/// may overwrite values, so the operation aborts. The <see cref="AbortStage"/> discriminates
/// machine-readably whether the abort happened before any mutation of the operation (rebuild and
/// restore pre-capture) or at the post-import capture of a restore, where the backup data is
/// already applied and only the final rebuild is outstanding. The cause is transient concurrency
/// on the affected accounts; retrying the operation after the concurrent writes end succeeds.
/// The exception is safe to handle as a user-visible "please retry later" condition and never
/// carries amounts, account names or raw values. The message is a technical diagnostic in English;
/// the localized user-facing text is keyed by the abort stage at the API/UI boundary.
/// </summary>
public sealed class AccountBaselineCaptureIncompleteException : InvalidOperationException
{
    /// <summary>
    /// Creates the exception.
    /// </summary>
    /// <param name="userId">Owner user identifier whose capture is incomplete.</param>
    /// <param name="missingAccountCount">Number of existing accounts without a protocol entry.</param>
    /// <param name="abortStage">Operation stage at which the abort happened; decides the state-truthful user explanation.</param>
    public AccountBaselineCaptureIncompleteException(Guid userId, int missingAccountCount, AccountBaselineCaptureAbortStage abortStage = AccountBaselineCaptureAbortStage.BeforeDataChanges)
        : this(userId, missingAccountCount, abortStage, null)
    {
    }

    /// <summary>
    /// Creates the exception wrapping an inner exception. Used when an operation context rethrows
    /// a captured abort with a corrected <see cref="AbortStage"/> (for example the embedded final
    /// rebuild of a restore): the original exception carries the actual throw site of the inner
    /// operation and must be preserved as the inner exception for diagnostics.
    /// </summary>
    /// <param name="userId">Owner user identifier whose capture is incomplete.</param>
    /// <param name="missingAccountCount">Number of existing accounts without a protocol entry.</param>
    /// <param name="abortStage">Operation stage at which the abort happened; decides the state-truthful user explanation.</param>
    /// <param name="innerException">The original abort exception whose throw site and stack are preserved.</param>
    public AccountBaselineCaptureIncompleteException(Guid userId, int missingAccountCount, AccountBaselineCaptureAbortStage abortStage, Exception? innerException)
        : base(BuildMessage(missingAccountCount, abortStage), innerException)
    {
        UserId = userId;
        MissingAccountCount = missingAccountCount;
        AbortStage = abortStage;
    }

    private static string BuildMessage(int missingAccountCount, AccountBaselineCaptureAbortStage abortStage)
        => abortStage == AccountBaselineCaptureAbortStage.AfterDataImport
            ? $"The baseline capture is incomplete: {missingAccountCount} account(s) could not be captured because of sustained concurrent writes. The restore aborted before the final rebuild: the backup data is already applied, the derived data rebuild is still outstanding and the open reconciliation continues automatically; retry the restore when the conflicting writes have ended."
            : $"The baseline capture is incomplete: {missingAccountCount} account(s) could not be captured because of sustained concurrent writes. No data was changed; retry the operation when the conflicting writes have ended.";

    /// <summary>
    /// Owner user identifier whose capture is incomplete.
    /// </summary>
    public Guid UserId { get; }

    /// <summary>
    /// Number of existing accounts without a protocol entry.
    /// </summary>
    public int MissingAccountCount { get; }

    /// <summary>
    /// Operation stage at which the abort happened. Determines whether the operation already
    /// changed user data (<see cref="AccountBaselineCaptureAbortStage.AfterDataImport"/>) or
    /// aborted before any mutation (<see cref="AccountBaselineCaptureAbortStage.BeforeDataChanges"/>).
    /// </summary>
    public AccountBaselineCaptureAbortStage AbortStage { get; }

    /// <summary>
    /// Machine-readable error code of the backup restore abort derived from <see cref="AbortStage"/>
    /// (<c>Err_Backup_RestoreAbortedBeforeChanges</c> or <c>Err_Backup_RestoreInterruptedAfterImport</c>).
    /// The API boundary forwards it as the <c>ApiErrorDto</c> code; the localized user-facing text
    /// of the same resource key is the state-truthful explanation of the interruption. Only
    /// meaningful for the restore path — the aggregate rebuild uses its own localized key because
    /// it is a different user-facing operation.
    /// </summary>
    public string RestoreErrorCode
        => AbortStage == AccountBaselineCaptureAbortStage.AfterDataImport
            ? "Err_Backup_RestoreInterruptedAfterImport"
            : "Err_Backup_RestoreAbortedBeforeChanges";
}
