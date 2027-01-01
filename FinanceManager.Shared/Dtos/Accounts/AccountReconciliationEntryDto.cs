namespace FinanceManager.Shared.Dtos.Accounts;

/// <summary>
/// Read contract of one account protocol entry of the reconciliation run. Values that could not be
/// read are transported as <c>null</c> together with their raw text evidence, never as a wrong
/// numeric zero.
/// </summary>
/// <param name="Id">Identifier of the entry.</param>
/// <param name="AccountId">Identifier of the captured account; may reference a since-deleted account.</param>
/// <param name="AccountName">Account name snapshot at capture time.</param>
/// <param name="PreviousBalance">Balance before correction; null when unreadable.</param>
/// <param name="PreviousBalanceRaw">Raw text evidence of an unreadable balance; null when readable.</param>
/// <param name="NewBalance">Target balance computed from the postings; null when not computable.</param>
/// <param name="Difference">Target minus previous balance; null when either value is missing.</param>
/// <param name="WrongAggregateCount">Number of aggregate rows with a wrong amount.</param>
/// <param name="MissingAggregateCount">Number of missing aggregate rows.</param>
/// <param name="SurplusAggregateCount">Number of surplus aggregate rows.</param>
/// <param name="UnreadableAggregateCount">Number of unreadable aggregate rows.</param>
/// <param name="LargestAggregateDifference">Largest absolute aggregate difference, if any.</param>
/// <param name="BaselineSource">Origin of the captured baseline values.</param>
/// <param name="Status">Lifecycle status of the entry.</param>
/// <param name="CapturedUtc">UTC time of the baseline capture.</param>
/// <param name="CorrectedUtc">UTC time of the correction, if any.</param>
/// <param name="AppliedBalanceDelta">Actually applied balance delta, if any.</param>
/// <returns>The result.</returns>
public sealed record AccountReconciliationEntryDto(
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
    decimal? LargestAggregateDifference,
    AccountReconciliationBaselineSource BaselineSource,
    AccountReconciliationEntryStatus Status,
    DateTime CapturedUtc,
    DateTime? CorrectedUtc,
    decimal? AppliedBalanceDelta);
