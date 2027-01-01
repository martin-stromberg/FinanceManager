namespace FinanceManager.Shared.Dtos.Accounts;

/// <summary>
/// Read contract of one diverging aggregate period value inside a reconciliation protocol entry.
/// The dimension fields are transported as the member names of the underlying domain enums
/// (the shared layer must not reference the domain layer, matching the existing query-string
/// precedent of the aggregate series endpoints). Dimensions, the corrected amount and the raw
/// text evidence are null only when the deviation kind is unreadable; unreadable values are
/// never transported as a wrong numeric zero.
/// </summary>
/// <param name="Id">Identifier of the detail.</param>
/// <param name="EntryId">Identifier of the owning protocol entry.</param>
/// <param name="DateKind">Member name of the aggregate date kind; null only when unreadable.</param>
/// <param name="Period">Member name of the aggregate period granularity; null only when unreadable.</param>
/// <param name="PeriodStart">Period start of the aggregate row; null only when unreadable.</param>
/// <param name="Kind">Kind of the deviation.</param>
/// <param name="PreviousAmount">Amount before correction; null when the row was missing or unreadable.</param>
/// <param name="RawValue">Raw text evidence of an unreadable value; null otherwise.</param>
/// <param name="NewAmount">Correct amount computed from the postings; null only when unreadable.</param>
/// <param name="Difference">Correct minus previous amount; null when either value is missing.</param>
/// <returns>The result.</returns>
public sealed record AccountReconciliationAggregateEntryDto(
    Guid Id,
    Guid EntryId,
    string? DateKind,
    string? Period,
    DateTime? PeriodStart,
    AggregateDeviationKind Kind,
    decimal? PreviousAmount,
    string? RawValue,
    decimal? NewAmount,
    decimal? Difference);
