namespace FinanceManager.Domain.Accounts;

using FinanceManager.Domain.Postings;

/// <summary>
/// Protocol detail of one diverging posting aggregate period value inside a reconciliation entry.
/// Only diverging rows are recorded; consistent rows are never copied. The dimension fields
/// (<see cref="DateKind"/>, <see cref="Period"/>, <see cref="PeriodStart"/>) and
/// <see cref="NewAmount"/> may only be empty when the deviation kind is
/// <see cref="AggregateDeviationKind.Unreadable"/>; in that case the raw text evidence names the
/// defect field. Unreadable values are never represented as zero.
/// </summary>
public sealed class AccountReconciliationAggregateEntry : Entity
{
    private const int MaxRawLength = 100;

    private AccountReconciliationAggregateEntry() { OwnerUserId = Guid.Empty; }

    /// <summary>
    /// Creates a protocol detail for one diverging aggregate period value.
    /// </summary>
    /// <param name="ownerUserId">Owner user identifier.</param>
    /// <param name="entryId">Identifier of the owning reconciliation entry.</param>
    /// <param name="dateKind">Date kind of the aggregate row; null only when unreadable.</param>
    /// <param name="period">Period granularity of the aggregate row; null only when unreadable.</param>
    /// <param name="periodStart">Period start of the aggregate row; null only when unreadable.</param>
    /// <param name="kind">Kind of the deviation.</param>
    /// <param name="previousAmount">Amount before correction; null when the row was missing or unreadable.</param>
    /// <param name="rawValue">Raw text evidence of an unreadable value; truncated to 100 characters.</param>
    /// <param name="newAmount">Correct amount computed from the postings; null only when unreadable.</param>
    /// <exception cref="ArgumentException">Thrown when dimension fields or the new amount are missing for a readable deviation.</exception>
    /// <returns>The result.</returns>
    public AccountReconciliationAggregateEntry(
        Guid ownerUserId,
        Guid entryId,
        AggregateDateKind? dateKind,
        AggregatePeriod? period,
        DateTime? periodStart,
        AggregateDeviationKind kind,
        decimal? previousAmount,
        string? rawValue,
        decimal? newAmount)
    {
        OwnerUserId = Guards.NotEmpty(ownerUserId, nameof(ownerUserId));
        EntryId = Guards.NotEmpty(entryId, nameof(entryId));
        if (kind != AggregateDeviationKind.Unreadable)
        {
            var dimensionsComplete = dateKind.HasValue && period.HasValue && periodStart.HasValue && newAmount.HasValue;
            if (!dimensionsComplete)
            {
                throw new ArgumentException("Date kind, period, period start and the corrected amount are required unless the value is unreadable.", nameof(kind));
            }
        }
        DateKind = dateKind;
        Period = period;
        PeriodStart = periodStart;
        Kind = kind;
        PreviousAmount = previousAmount;
        RawValue = Truncate(rawValue);
        NewAmount = newAmount;
        Difference = newAmount.HasValue && previousAmount.HasValue ? newAmount.Value - previousAmount.Value : null;
    }

    private static string? Truncate(string? raw)
        => raw != null && raw.Length > MaxRawLength ? raw.Substring(0, MaxRawLength) : raw;

    /// <summary>
    /// Identifier of the user who owns this detail.
    /// </summary>
    public Guid OwnerUserId { get; private set; }

    /// <summary>
    /// Identifier of the owning reconciliation entry.
    /// </summary>
    public Guid EntryId { get; private set; }

    /// <summary>
    /// Date kind of the aggregate row; null only for unreadable values when the field itself is defect.
    /// </summary>
    public AggregateDateKind? DateKind { get; private set; }

    /// <summary>
    /// Period granularity of the aggregate row; null only for unreadable values when the field itself is defect.
    /// </summary>
    public AggregatePeriod? Period { get; private set; }

    /// <summary>
    /// Period start of the aggregate row; null only for unreadable values when the field itself is defect.
    /// </summary>
    public DateTime? PeriodStart { get; private set; }

    /// <summary>
    /// Kind of the deviation.
    /// </summary>
    public AggregateDeviationKind Kind { get; private set; }

    /// <summary>
    /// Amount before correction; null when the row was missing or its value could not be read.
    /// </summary>
    public decimal? PreviousAmount { get; private set; }

    /// <summary>
    /// Raw text evidence of an unreadable value (at most 100 characters); only set for
    /// unreadable values and never written to logs.
    /// </summary>
    public string? RawValue { get; private set; }

    /// <summary>
    /// Correct amount computed from the postings; null only for unreadable values.
    /// For surplus rows this is the target sum of the period (zero).
    /// </summary>
    public decimal? NewAmount { get; private set; }

    /// <summary>
    /// Correct minus previous amount; null when either value is missing. Not settable from outside.
    /// </summary>
    public decimal? Difference { get; private set; }

    /// <summary>
    /// DTO carrying the serializable state of an <see cref="AccountReconciliationAggregateEntry"/> for backup purposes.
    /// </summary>
    /// <param name="Id">Entity identifier.</param>
    /// <param name="OwnerUserId">Owner user identifier.</param>
    /// <param name="EntryId">Owning entry identifier.</param>
    /// <param name="DateKind">Date kind of the aggregate row.</param>
    /// <param name="Period">Period granularity.</param>
    /// <param name="PeriodStart">Period start.</param>
    /// <param name="Kind">Kind of the deviation.</param>
    /// <param name="PreviousAmount">Amount before correction.</param>
    /// <param name="RawValue">Raw text evidence of an unreadable value.</param>
    /// <param name="NewAmount">Corrected amount.</param>
    /// <param name="Difference">Corrected minus previous amount.</param>
    /// <param name="CreatedUtc">Entity creation timestamp UTC.</param>
    /// <param name="ModifiedUtc">Entity last modified timestamp UTC, if any.</param>
    /// <returns>The result.</returns>
    public sealed record AccountReconciliationAggregateEntryBackupDto(
        Guid Id,
        Guid OwnerUserId,
        Guid EntryId,
        AggregateDateKind? DateKind = null,
        AggregatePeriod? Period = null,
        DateTime? PeriodStart = null,
        AggregateDeviationKind Kind = AggregateDeviationKind.WrongAmount,
        decimal? PreviousAmount = null,
        string? RawValue = null,
        decimal? NewAmount = null,
        decimal? Difference = null,
        DateTime CreatedUtc = default,
        DateTime? ModifiedUtc = null);

    /// <summary>
    /// Creates a backup DTO representing the serializable state of this detail.
    /// </summary>
    /// <returns>The result.</returns>
    public AccountReconciliationAggregateEntryBackupDto ToBackupDto()
        => new AccountReconciliationAggregateEntryBackupDto(
            Id, OwnerUserId, EntryId, DateKind, Period, PeriodStart, Kind, PreviousAmount, RawValue,
            NewAmount, Difference, CreatedUtc, ModifiedUtc);

    /// <summary>
    /// Applies values from a backup DTO to this detail instance.
    /// </summary>
    /// <param name="dto">The backup DTO to apply to this entity.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dto"/> is <c>null</c>.</exception>
    /// <returns>The result.</returns>
    public void AssignBackupDto(AccountReconciliationAggregateEntryBackupDto dto)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        DateKind = dto.DateKind;
        Period = dto.Period;
        PeriodStart = dto.PeriodStart;
        Kind = dto.Kind;
        PreviousAmount = dto.PreviousAmount;
        RawValue = Truncate(dto.RawValue);
        NewAmount = dto.NewAmount;
        Difference = dto.Difference;
        SetDates(dto.CreatedUtc, dto.ModifiedUtc);
    }
}
