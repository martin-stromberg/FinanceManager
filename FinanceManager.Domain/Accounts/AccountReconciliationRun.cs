namespace FinanceManager.Domain.Accounts;

/// <summary>
/// One-time reconciliation run of a single user. Captures and corrects diverging account balances
/// and account-related posting aggregates exactly once after the introducing deployment.
/// <see cref="AccountReconciliationStatus.Completed"/> is final: a completed run is never reopened,
/// not even by a backup restore.
/// </summary>
public sealed class AccountReconciliationRun : Entity, IAggregateRoot
{
    private AccountReconciliationRun() { OwnerUserId = Guid.Empty; }

    /// <summary>
    /// Creates a new pending run for the specified owner.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <returns>The result.</returns>
    public AccountReconciliationRun(Guid ownerUserId)
    {
        OwnerUserId = Guards.NotEmpty(ownerUserId, nameof(ownerUserId));
        Status = AccountReconciliationStatus.Pending;
    }

    /// <summary>
    /// Identifier of the user who owns this run.
    /// </summary>
    public Guid OwnerUserId { get; private set; }

    /// <summary>
    /// Lifecycle status of the run.
    /// </summary>
    public AccountReconciliationStatus Status { get; private set; }

    /// <summary>
    /// Number of started execution attempts.
    /// </summary>
    public int AttemptCount { get; private set; }

    /// <summary>
    /// UTC time recorded before user data was deleted for a restore while this run was open;
    /// null when no restore interruption is pending.
    /// </summary>
    public DateTime? RestoreStartedUtc { get; private set; }

    /// <summary>
    /// UTC time of the latest execution start.
    /// </summary>
    public DateTime? StartedUtc { get; private set; }

    /// <summary>
    /// UTC time when the run reached a finished state (completed or failed).
    /// </summary>
    public DateTime? FinishedUtc { get; private set; }

    /// <summary>
    /// Number of accounts covered by the run, set at completion.
    /// </summary>
    public int AccountCount { get; private set; }

    /// <summary>
    /// Number of accounts whose balance deviated, set at completion.
    /// </summary>
    public int BalanceDeviationCount { get; private set; }

    /// <summary>
    /// Number of corrected or diverging aggregate period values, set at completion.
    /// </summary>
    public int AggregateDeviationCount { get; private set; }

    /// <summary>
    /// Number of accounts that could not be reconciled (e.g. unreadable posting), set at completion.
    /// </summary>
    public int UnresolvedAccountCount { get; private set; }

    /// <summary>
    /// Technical error code of the last failure (no amounts, names or raw values).
    /// </summary>
    public string? LastErrorCode { get; private set; }

    /// <summary>
    /// UTC time when the result notification was durably delivered; null until then.
    /// </summary>
    public DateTime? NotifiedUtc { get; private set; }

    /// <summary>
    /// Starts or restarts the run. Allowed from pending, running (interrupted) and failed state;
    /// a completed run is final and throws.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the run is already completed.</exception>
    /// <returns>The result.</returns>
    public void Start()
    {
        if (Status == AccountReconciliationStatus.Completed)
        {
            throw new InvalidOperationException("A completed reconciliation run cannot be started again.");
        }
        Status = AccountReconciliationStatus.Running;
        AttemptCount += 1;
        StartedUtc = DateTime.UtcNow;
        FinishedUtc = null;
        LastErrorCode = null;
        // the failure key contains the attempt number, so every new attempt deserves its own
        // delivery; without the reset a repeated failure would never be reported again
        NotifiedUtc = null;
        Touch();
    }

    /// <summary>
    /// Completes the run with the final counts gathered from the protocol entries. Final state.
    /// </summary>
    /// <param name="accountCount">Number of accounts covered by the run.</param>
    /// <param name="balanceDeviationCount">Number of accounts whose balance deviated.</param>
    /// <param name="aggregateDeviationCount">Number of diverging aggregate period values.</param>
    /// <param name="unresolvedAccountCount">Number of accounts that could not be reconciled.</param>
    /// <exception cref="InvalidOperationException">Thrown when the run is already completed.</exception>
    /// <returns>The result.</returns>
    public void Complete(int accountCount, int balanceDeviationCount, int aggregateDeviationCount, int unresolvedAccountCount)
    {
        if (Status == AccountReconciliationStatus.Completed)
        {
            throw new InvalidOperationException("The reconciliation run is already completed.");
        }
        AccountCount = accountCount;
        BalanceDeviationCount = balanceDeviationCount;
        AggregateDeviationCount = aggregateDeviationCount;
        UnresolvedAccountCount = unresolvedAccountCount;
        Status = AccountReconciliationStatus.Completed;
        FinishedUtc = DateTime.UtcNow;
        Touch();
    }

    /// <summary>
    /// Marks the run as failed with a technical error code. The counts gathered from the protocol
    /// entries are persisted as well, so the failure transparency (how many accounts could not be
    /// reconciled) survives the failure instead of resetting to zero.
    /// </summary>
    /// <param name="errorCode">Technical error code without amounts, account names or raw values.</param>
    /// <param name="accountCount">Number of accounts covered by the run so far.</param>
    /// <param name="balanceDeviationCount">Number of accounts whose balance deviated.</param>
    /// <param name="aggregateDeviationCount">Number of diverging aggregate period values.</param>
    /// <param name="unresolvedAccountCount">Number of accounts that could not be reconciled.</param>
    /// <returns>The result.</returns>
    public void Fail(string errorCode, int accountCount = 0, int balanceDeviationCount = 0, int aggregateDeviationCount = 0, int unresolvedAccountCount = 0)
    {
        Status = AccountReconciliationStatus.Failed;
        FinishedUtc = DateTime.UtcNow;
        LastErrorCode = errorCode;
        AccountCount = accountCount;
        BalanceDeviationCount = balanceDeviationCount;
        AggregateDeviationCount = aggregateDeviationCount;
        UnresolvedAccountCount = unresolvedAccountCount;
        Touch();
    }

    /// <summary>
    /// Records that the result notification was durably delivered.
    /// </summary>
    /// <returns>The result.</returns>
    public void MarkNotified()
    {
        NotifiedUtc = DateTime.UtcNow;
        Touch();
    }

    /// <summary>
    /// Records the start of a restore while this run is open. Stored before user data is deleted.
    /// </summary>
    /// <returns>The result.</returns>
    public void SetRestoreStarted()
    {
        RestoreStartedUtc = DateTime.UtcNow;
        Touch();
    }

    /// <summary>
    /// Clears the restore interruption marker after the restored accounts were captured.
    /// </summary>
    /// <returns>The result.</returns>
    public void ClearRestoreStarted()
    {
        if (RestoreStartedUtc.HasValue)
        {
            RestoreStartedUtc = null;
            Touch();
        }
    }

    /// <summary>
    /// DTO carrying the serializable state of an <see cref="AccountReconciliationRun"/> for backup purposes.
    /// </summary>
    /// <param name="Id">Entity identifier.</param>
    /// <param name="OwnerUserId">Owner user identifier.</param>
    /// <param name="Status">Lifecycle status.</param>
    /// <param name="AttemptCount">Number of started attempts.</param>
    /// <param name="RestoreStartedUtc">Restore interruption marker, if any.</param>
    /// <param name="StartedUtc">Latest execution start, if any.</param>
    /// <param name="FinishedUtc">Finish timestamp, if any.</param>
    /// <param name="AccountCount">Number of covered accounts.</param>
    /// <param name="BalanceDeviationCount">Number of deviating balances.</param>
    /// <param name="AggregateDeviationCount">Number of diverging aggregate values.</param>
    /// <param name="UnresolvedAccountCount">Number of accounts that could not be reconciled.</param>
    /// <param name="LastErrorCode">Technical error code of the last failure.</param>
    /// <param name="NotifiedUtc">Notification delivery timestamp, if any.</param>
    /// <param name="CreatedUtc">Entity creation timestamp UTC.</param>
    /// <param name="ModifiedUtc">Entity last modified timestamp UTC, if any.</param>
    /// <returns>The result.</returns>
    public sealed record AccountReconciliationRunBackupDto(
        Guid Id,
        Guid OwnerUserId,
        AccountReconciliationStatus Status = AccountReconciliationStatus.Pending,
        int AttemptCount = 0,
        DateTime? RestoreStartedUtc = null,
        DateTime? StartedUtc = null,
        DateTime? FinishedUtc = null,
        int AccountCount = 0,
        int BalanceDeviationCount = 0,
        int AggregateDeviationCount = 0,
        int UnresolvedAccountCount = 0,
        string? LastErrorCode = null,
        DateTime? NotifiedUtc = null,
        DateTime CreatedUtc = default,
        DateTime? ModifiedUtc = null);

    /// <summary>
    /// Creates a backup DTO representing the serializable state of this run.
    /// </summary>
    /// <returns>The result.</returns>
    public AccountReconciliationRunBackupDto ToBackupDto()
        => new AccountReconciliationRunBackupDto(
            Id, OwnerUserId, Status, AttemptCount, RestoreStartedUtc, StartedUtc, FinishedUtc,
            AccountCount, BalanceDeviationCount, AggregateDeviationCount, UnresolvedAccountCount,
            LastErrorCode, NotifiedUtc, CreatedUtc, ModifiedUtc);

    /// <summary>
    /// Applies values from a backup DTO to this run instance. Import rules such as mapping
    /// running or failed runs back to pending are applied by the importer before this call.
    /// </summary>
    /// <param name="dto">The backup DTO to apply to this entity.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dto"/> is <c>null</c>.</exception>
    /// <returns>The result.</returns>
    public void AssignBackupDto(AccountReconciliationRunBackupDto dto)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        Status = dto.Status;
        AttemptCount = dto.AttemptCount;
        RestoreStartedUtc = dto.RestoreStartedUtc;
        StartedUtc = dto.StartedUtc;
        FinishedUtc = dto.FinishedUtc;
        AccountCount = dto.AccountCount;
        BalanceDeviationCount = dto.BalanceDeviationCount;
        AggregateDeviationCount = dto.AggregateDeviationCount;
        UnresolvedAccountCount = dto.UnresolvedAccountCount;
        LastErrorCode = dto.LastErrorCode;
        NotifiedUtc = dto.NotifiedUtc;
        SetDates(dto.CreatedUtc, dto.ModifiedUtc);
    }
}
