using FinanceManager.Shared.Dtos.Accounts;

namespace FinanceManager.Web.ViewModels.Accounts;

/// <summary>
/// Presentation row of one diverging aggregate period value in the reconciliation protocol.
/// Amounts and dimensions remain nullable so unreadable values are never rendered as zero.
/// </summary>
/// <param name="Id">Identifier of the detail row.</param>
/// <param name="EntryId">Identifier of the owning protocol entry.</param>
/// <param name="DateKind">Member name of the aggregate date kind.</param>
/// <param name="Period">Member name of the aggregate period granularity.</param>
/// <param name="PeriodStart">Start of the aggregate period.</param>
/// <param name="Kind">Kind of the deviation.</param>
/// <param name="PreviousAmount">Amount before correction.</param>
/// <param name="RawValue">Raw evidence of an unreadable value.</param>
/// <param name="NewAmount">Corrected amount computed from postings.</param>
/// <param name="Difference">Correct minus previous amount.</param>
/// <value>Darstellungszeile einer abweichenden Aggregatperiode im Protokoll.</value>
public sealed record AccountReconciliationAggregateListItem(
    Guid Id,
    Guid EntryId,
    string? DateKind,
    string? Period,
    DateTime? PeriodStart,
    AggregateDeviationKind Kind,
    decimal? PreviousAmount,
    string? RawValue,
    decimal? NewAmount,
    decimal? Difference)
{
    /// <summary>
    /// Creates a presentation row from an API DTO.
    /// </summary>
    /// <param name="dto">API DTO of the aggregate detail.</param>
    /// <returns>The presentation row.</returns>
    public static AccountReconciliationAggregateListItem FromDto(AccountReconciliationAggregateEntryDto dto)
        => new(
            dto.Id,
            dto.EntryId,
            dto.DateKind,
            dto.Period,
            dto.PeriodStart,
            dto.Kind,
            dto.PreviousAmount,
            dto.RawValue,
            dto.NewAmount,
            dto.Difference);
}
