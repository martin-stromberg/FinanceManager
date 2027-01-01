namespace FinanceManager.Domain.Accounts;

/// <summary>
/// Protocol entry of one account inside a reconciliation run. The baseline values captured before
/// any correction (previous balance, raw text of an unreadable balance, target balance and the
/// aggregate deviation counts) are immutable after creation. The single permitted exception is a
/// target balance that was missing because of an unreadable posting: it may be resolved exactly
/// once when the posting becomes readable later. Values that could not be read are represented
/// as <c>null</c> with the raw text evidence, never as zero.
/// </summary>
public sealed class AccountReconciliationEntry : Entity
{
    private const int MaxRawLength = 100;

    private AccountReconciliationEntry() { OwnerUserId = Guid.Empty; AccountName = string.Empty; }

    /// <summary>
    /// Captures the immutable baseline values of one account.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <param name="runId">Identifier of the owning reconciliation run.</param>
    /// <param name="accountId">Identifier of the captured account.</param>
    /// <param name="accountName">Account name snapshot at capture time.</param>
    /// <param name="previousBalance">Balance before any correction; null when unreadable.</param>
    /// <param name="previousBalanceRaw">Raw text evidence of an unreadable balance; truncated to 100 characters.</param>
    /// <param name="newBalance">Target balance computed from the postings; null when not computable.</param>
    /// <param name="baselineSource">Origin of the captured values.</param>
    /// <param name="wrongAggregateCount">Number of aggregate rows with a wrong amount.</param>
    /// <param name="missingAggregateCount">Number of missing aggregate rows.</param>
    /// <param name="surplusAggregateCount">Number of surplus aggregate rows.</param>
    /// <param name="unreadableAggregateCount">Number of unreadable aggregate rows.</param>
    /// <param name="largestAggregateDifference">Largest absolute aggregate difference, if any.</param>
    /// <returns>The result.</returns>
    public AccountReconciliationEntry(
        Guid ownerUserId,
        Guid runId,
        Guid accountId,
        string accountName,
        decimal? previousBalance,
        string? previousBalanceRaw,
        decimal? newBalance,
        AccountReconciliationBaselineSource baselineSource,
        int wrongAggregateCount = 0,
        int missingAggregateCount = 0,
        int surplusAggregateCount = 0,
        int unreadableAggregateCount = 0,
        decimal? largestAggregateDifference = null)
    {
        OwnerUserId = Guards.NotEmpty(ownerUserId, nameof(ownerUserId));
        RunId = Guards.NotEmpty(runId, nameof(runId));
        AccountId = Guards.NotEmpty(accountId, nameof(accountId));
        AccountName = Guards.NotNullOrWhiteSpace(accountName, nameof(accountName));
        PreviousBalance = previousBalance;
        PreviousBalanceRaw = Truncate(previousBalanceRaw);
        NewBalance = newBalance;
        Difference = newBalance.HasValue && previousBalance.HasValue ? newBalance.Value - previousBalance.Value : null;
        BaselineSource = baselineSource;
        WrongAggregateCount = wrongAggregateCount;
        MissingAggregateCount = missingAggregateCount;
        SurplusAggregateCount = surplusAggregateCount;
        UnreadableAggregateCount = unreadableAggregateCount;
        LargestAggregateDifference = largestAggregateDifference;
        Status = AccountReconciliationEntryStatus.Captured;
        CapturedUtc = DateTime.UtcNow;
    }

    private static string? Truncate(string? raw)
        => raw != null && raw.Length > MaxRawLength ? raw.Substring(0, MaxRawLength) : raw;

    /// <summary>
    /// Identifier of the user who owns this entry.
    /// </summary>
    public Guid OwnerUserId { get; private set; }

    /// <summary>
    /// Identifier of the owning reconciliation run.
    /// </summary>
    public Guid RunId { get; private set; }

    /// <summary>
    /// Identifier of the captured account. Kept as a plain value (no foreign key) so the entry
    /// survives the deletion of the account.
    /// </summary>
    public Guid AccountId { get; private set; }

    /// <summary>
    /// Account name snapshot at capture time.
    /// </summary>
    public string AccountName { get; private set; }

    /// <summary>
    /// Balance before any correction; null when the value could not be read.
    /// </summary>
    public decimal? PreviousBalance { get; private set; }

    /// <summary>
    /// Raw text evidence of the unreadable balance (at most 100 characters); only set when
    /// <see cref="PreviousBalance"/> is null because the value could not be read.
    /// </summary>
    public string? PreviousBalanceRaw { get; private set; }

    /// <summary>
    /// Target balance computed from the raw postings; null when it could not be computed
    /// (e.g. unreadable posting). May be resolved exactly once via <see cref="ResolveTarget"/>.
    /// </summary>
    public decimal? NewBalance { get; private set; }

    /// <summary>
    /// Target minus previous balance at capture time; null when either value is missing.
    /// Not settable from outside.
    /// </summary>
    public decimal? Difference { get; private set; }

    /// <summary>
    /// Number of aggregate rows with a wrong amount.
    /// </summary>
    public int WrongAggregateCount { get; private set; }

    /// <summary>
    /// Number of missing aggregate rows.
    /// </summary>
    public int MissingAggregateCount { get; private set; }

    /// <summary>
    /// Number of surplus aggregate rows.
    /// </summary>
    public int SurplusAggregateCount { get; private set; }

    /// <summary>
    /// Number of aggregate rows whose value could not be read.
    /// </summary>
    public int UnreadableAggregateCount { get; private set; }

    /// <summary>
    /// Largest absolute aggregate difference of this account, if any.
    /// </summary>
    public decimal? LargestAggregateDifference { get; private set; }

    /// <summary>
    /// Origin of the captured baseline values.
    /// </summary>
    public AccountReconciliationBaselineSource BaselineSource { get; private set; }

    /// <summary>
    /// Lifecycle status of the entry.
    /// </summary>
    public AccountReconciliationEntryStatus Status { get; private set; }

    /// <summary>
    /// UTC time when the baseline values were captured.
    /// </summary>
    public DateTime CapturedUtc { get; private set; }

    /// <summary>
    /// UTC time when the correction was applied, if any.
    /// </summary>
    public DateTime? CorrectedUtc { get; private set; }

    /// <summary>
    /// Balance delta actually applied during correction. Differs from <see cref="Difference"/>
    /// when postings or a rebuild changed the balance between capture and correction.
    /// Null when no correction was applied or required.
    /// </summary>
    public decimal? AppliedBalanceDelta { get; private set; }

    /// <summary>
    /// Resolves a missing target balance exactly once, when a previously unreadable posting
    /// becomes readable. The previous balance stays unchanged.
    /// </summary>
    /// <param name="newBalance">Target balance computed from the postings.</param>
    /// <exception cref="InvalidOperationException">Thrown when a target balance already exists.</exception>
    /// <returns>The result.</returns>
    public void ResolveTarget(decimal newBalance)
    {
        if (NewBalance.HasValue)
        {
            throw new InvalidOperationException("The target balance is already resolved and immutable.");
        }
        if (Status != AccountReconciliationEntryStatus.Captured)
        {
            throw new InvalidOperationException("The target balance can only be resolved while the entry is captured.");
        }
        NewBalance = newBalance;
        Difference = PreviousBalance.HasValue ? newBalance - PreviousBalance.Value : null;
        Touch();
    }

    /// <summary>
    /// Marks the entry as completed after the correction was applied (or none was required).
    /// The baseline values stay unchanged. Final state.
    /// </summary>
    /// <param name="appliedBalanceDelta">The balance delta actually applied, or null when none was required.</param>
    /// <exception cref="InvalidOperationException">Thrown when the entry is already in a final state.</exception>
    /// <returns>The result.</returns>
    public void Complete(decimal? appliedBalanceDelta)
    {
        if (Status != AccountReconciliationEntryStatus.Captured)
        {
            throw new InvalidOperationException("Only a captured entry can be completed.");
        }
        Status = AccountReconciliationEntryStatus.Completed;
        CorrectedUtc = DateTime.UtcNow;
        AppliedBalanceDelta = appliedBalanceDelta;
        Touch();
    }

    /// <summary>
    /// Marks the entry as belonging to an account that no longer exists. Final state.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the entry is already in a final state.</exception>
    /// <returns>The result.</returns>
    public void MarkAccountRemoved()
    {
        if (Status != AccountReconciliationEntryStatus.Captured)
        {
            throw new InvalidOperationException("Only a captured entry can be marked as removed.");
        }
        Status = AccountReconciliationEntryStatus.AccountRemoved;
        Touch();
    }

    /// <summary>
    /// DTO carrying the serializable state of an <see cref="AccountReconciliationEntry"/> for backup purposes.
    /// </summary>
    /// <param name="Id">Entity identifier.</param>
    /// <param name="OwnerUserId">Owner user identifier.</param>
    /// <param name="RunId">Owning run identifier.</param>
    /// <param name="AccountId">Captured account identifier.</param>
    /// <param name="AccountName">Account name snapshot.</param>
    /// <param name="PreviousBalance">Balance before correction; null when unreadable.</param>
    /// <param name="PreviousBalanceRaw">Raw text evidence of an unreadable balance.</param>
    /// <param name="NewBalance">Target balance; null when not computable.</param>
    /// <param name="Difference">Target minus previous balance; null when either is missing.</param>
    /// <param name="WrongAggregateCount">Number of wrong aggregate rows.</param>
    /// <param name="MissingAggregateCount">Number of missing aggregate rows.</param>
    /// <param name="SurplusAggregateCount">Number of surplus aggregate rows.</param>
    /// <param name="UnreadableAggregateCount">Number of unreadable aggregate rows.</param>
    /// <param name="LargestAggregateDifference">Largest absolute aggregate difference.</param>
    /// <param name="BaselineSource">Origin of the captured values.</param>
    /// <param name="Status">Lifecycle status.</param>
    /// <param name="CapturedUtc">Capture timestamp.</param>
    /// <param name="CorrectedUtc">Correction timestamp, if any.</param>
    /// <param name="AppliedBalanceDelta">Actually applied balance delta, if any.</param>
    /// <param name="CreatedUtc">Entity creation timestamp UTC.</param>
    /// <param name="ModifiedUtc">Entity last modified timestamp UTC, if any.</param>
    /// <returns>The result.</returns>
    public sealed record AccountReconciliationEntryBackupDto(
        Guid Id,
        Guid OwnerUserId,
        Guid RunId,
        Guid AccountId,
        string AccountName,
        decimal? PreviousBalance = null,
        string? PreviousBalanceRaw = null,
        decimal? NewBalance = null,
        decimal? Difference = null,
        int WrongAggregateCount = 0,
        int MissingAggregateCount = 0,
        int SurplusAggregateCount = 0,
        int UnreadableAggregateCount = 0,
        decimal? LargestAggregateDifference = null,
        AccountReconciliationBaselineSource BaselineSource = AccountReconciliationBaselineSource.Existing,
        AccountReconciliationEntryStatus Status = AccountReconciliationEntryStatus.Captured,
        DateTime CapturedUtc = default,
        DateTime? CorrectedUtc = null,
        decimal? AppliedBalanceDelta = null,
        DateTime CreatedUtc = default,
        DateTime? ModifiedUtc = null);

    /// <summary>
    /// Creates a backup DTO representing the serializable state of this entry.
    /// </summary>
    /// <returns>The result.</returns>
    public AccountReconciliationEntryBackupDto ToBackupDto()
        => new AccountReconciliationEntryBackupDto(
            Id, OwnerUserId, RunId, AccountId, AccountName, PreviousBalance, PreviousBalanceRaw,
            NewBalance, Difference, WrongAggregateCount, MissingAggregateCount, SurplusAggregateCount,
            UnreadableAggregateCount, LargestAggregateDifference, BaselineSource, Status, CapturedUtc,
            CorrectedUtc, AppliedBalanceDelta, CreatedUtc, ModifiedUtc);

    /// <summary>
    /// Applies values from a backup DTO to this entry instance. The importer maps run and account
    /// references before constructing or applying; baseline immutability is intentionally bypassed
    /// here because a backup restore re-establishes the captured evidence verbatim.
    /// </summary>
    /// <param name="dto">The backup DTO to apply to this entity.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dto"/> is <c>null</c>.</exception>
    /// <returns>The result.</returns>
    public void AssignBackupDto(AccountReconciliationEntryBackupDto dto)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        AccountName = dto.AccountName;
        PreviousBalance = dto.PreviousBalance;
        PreviousBalanceRaw = Truncate(dto.PreviousBalanceRaw);
        NewBalance = dto.NewBalance;
        Difference = dto.Difference;
        WrongAggregateCount = dto.WrongAggregateCount;
        MissingAggregateCount = dto.MissingAggregateCount;
        SurplusAggregateCount = dto.SurplusAggregateCount;
        UnreadableAggregateCount = dto.UnreadableAggregateCount;
        LargestAggregateDifference = dto.LargestAggregateDifference;
        BaselineSource = dto.BaselineSource;
        Status = dto.Status;
        CapturedUtc = dto.CapturedUtc;
        CorrectedUtc = dto.CorrectedUtc;
        AppliedBalanceDelta = dto.AppliedBalanceDelta;
        SetDates(dto.CreatedUtc, dto.ModifiedUtc);
    }
}
