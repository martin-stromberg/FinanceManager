using FinanceManager.Domain.Accounts;
using FinanceManager.Shared.Dtos.Accounts;

namespace FinanceManager.Web.Mappings;

/// <summary>
/// Pure mappings of the account reconciliation protocol entities to their read API DTOs.
/// Unreadable values stay null; they are never mapped to a numeric zero. The dimension enums
/// of the aggregate details are transported as their member names because the shared contract
/// layer must not reference the domain layer.
/// </summary>
public static class AccountReconciliationMapper
{
    /// <summary>
    /// Maps a reconciliation run entity to its read DTO.
    /// </summary>
    /// <param name="run">The run entity.</param>
    /// <returns>The result.</returns>
    public static AccountReconciliationRunDto ToDto(this AccountReconciliationRun run)
        => new AccountReconciliationRunDto(
            run.Id,
            run.Status,
            run.AttemptCount,
            run.RestoreStartedUtc,
            run.StartedUtc,
            run.FinishedUtc,
            run.AccountCount,
            run.BalanceDeviationCount,
            run.AggregateDeviationCount,
            run.UnresolvedAccountCount,
            run.LastErrorCode);

    /// <summary>
    /// Maps a reconciliation entry entity to its read DTO.
    /// </summary>
    /// <param name="entry">The entry entity.</param>
    /// <returns>The result.</returns>
    public static AccountReconciliationEntryDto ToDto(this AccountReconciliationEntry entry)
        => new AccountReconciliationEntryDto(
            entry.Id,
            entry.AccountId,
            entry.AccountName,
            entry.PreviousBalance,
            entry.PreviousBalanceRaw,
            entry.NewBalance,
            entry.Difference,
            entry.WrongAggregateCount,
            entry.MissingAggregateCount,
            entry.SurplusAggregateCount,
            entry.UnreadableAggregateCount,
            entry.LargestAggregateDifference,
            entry.BaselineSource,
            entry.Status,
            entry.CapturedUtc,
            entry.CorrectedUtc,
            entry.AppliedBalanceDelta);

    /// <summary>
    /// Maps an aggregate deviation detail entity to its read DTO. Date kind and period are
    /// transported as the member names of the domain enums; null dimensions stay null.
    /// </summary>
    /// <param name="detail">The detail entity.</param>
    /// <returns>The result.</returns>
    public static AccountReconciliationAggregateEntryDto ToDto(this AccountReconciliationAggregateEntry detail)
        => new AccountReconciliationAggregateEntryDto(
            detail.Id,
            detail.EntryId,
            detail.DateKind?.ToString(),
            detail.Period?.ToString(),
            detail.PeriodStart,
            detail.Kind,
            detail.PreviousAmount,
            detail.RawValue,
            detail.NewAmount,
            detail.Difference);
}
