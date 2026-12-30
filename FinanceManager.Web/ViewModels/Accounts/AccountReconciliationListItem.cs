using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Web.ViewModels;

namespace FinanceManager.Web.ViewModels.Accounts;

/// <summary>
/// Presentation row of one account in the read-only reconciliation protocol list.
/// Numeric values remain nullable so unreadable or not computable values are never rendered as zero.
/// </summary>
/// <param name="Id">Identifier of the protocol entry.</param>
/// <param name="AccountId">Identifier of the captured account.</param>
/// <param name="AccountName">Account name snapshot at capture time.</param>
/// <param name="PreviousBalance">Balance before correction; null when unreadable.</param>
/// <param name="PreviousBalanceRaw">Raw evidence of an unreadable balance.</param>
/// <param name="NewBalance">Target balance computed from postings; null when not computable.</param>
/// <param name="Difference">Target minus previous balance; null when either value is missing.</param>
/// <param name="WrongAggregateCount">Number of wrong aggregate values.</param>
/// <param name="MissingAggregateCount">Number of missing aggregate values.</param>
/// <param name="SurplusAggregateCount">Number of surplus aggregate values.</param>
/// <param name="UnreadableAggregateCount">Number of unreadable aggregate values.</param>
/// <param name="BaselineSource">Origin of the captured baseline.</param>
/// <param name="Status">Lifecycle status of the entry.</param>
/// <param name="CapturedUtc">UTC capture time.</param>
/// <param name="CorrectedUtc">UTC correction time, if any.</param>
/// <param name="AppliedBalanceDelta">Actually applied balance delta, if any.</param>
/// <param name="ReturnUrl">Absolute or relative return URL of the enclosing protocol list.</param>
/// <value>Darstellungszeile eines Kontos im Reconciliation-Protokoll.</value>
public sealed record AccountReconciliationListItem(
    Guid Id,
    Guid AccountId,
    string AccountName,
    decimal? PreviousBalance,
    string? PreviousBalanceRaw,
    decimal? NewBalance,
    decimal? Difference,
    int WrongAggregateCount,
    int MissingAggregateCount,
    int SurplusAggregateCount,
    int UnreadableAggregateCount,
    AccountReconciliationBaselineSource BaselineSource,
    AccountReconciliationEntryStatus Status,
    DateTime CapturedUtc,
    DateTime? CorrectedUtc,
    decimal? AppliedBalanceDelta,
    string ReturnUrl) : IListItemNavigation
{
    /// <summary>
    /// Creates a presentation row from an API DTO.
    /// </summary>
    /// <param name="dto">API DTO of the protocol entry.</param>
    /// <param name="returnUrl">Return URL of the enclosing protocol list.</param>
    /// <returns>The presentation row.</returns>
    public static AccountReconciliationListItem FromDto(AccountReconciliationEntryDto dto, string returnUrl)
        => new(
            dto.Id,
            dto.AccountId,
            dto.AccountName,
            dto.PreviousBalance,
            dto.PreviousBalanceRaw,
            dto.NewBalance,
            dto.Difference,
            dto.WrongAggregateCount,
            dto.MissingAggregateCount,
            dto.SurplusAggregateCount,
            dto.UnreadableAggregateCount,
            dto.BaselineSource,
            dto.Status,
            dto.CapturedUtc,
            dto.CorrectedUtc,
            dto.AppliedBalanceDelta,
            returnUrl);

    /// <summary>
    /// Returns the relative URL of the period-value detail list of this protocol entry.
    /// </summary>
    /// <returns>A relative navigation URL.</returns>
    public string GetNavigateUrl()
        => $"list/accounts/reconciliation/{Id}?back={Uri.EscapeDataString(ReturnUrl)}";
}
