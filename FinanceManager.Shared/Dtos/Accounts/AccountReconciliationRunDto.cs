namespace FinanceManager.Shared.Dtos.Accounts;

/// <summary>
/// Read contract of the one-time account reconciliation run of the current user for the protocol view.
/// Contains no financial details of single accounts; those are exposed per protocol entry.
/// </summary>
/// <param name="Id">Identifier of the run.</param>
/// <param name="Status">Lifecycle status of the run.</param>
/// <param name="AttemptCount">Number of started execution attempts.</param>
/// <param name="RestoreStartedUtc">UTC time of a restore interruption pending while the run was open; null when none.</param>
/// <param name="StartedUtc">UTC time of the latest execution start; null when never started.</param>
/// <param name="FinishedUtc">UTC time when the run reached a finished state; null while open.</param>
/// <param name="AccountCount">Number of accounts covered by the run.</param>
/// <param name="BalanceDeviationCount">Number of accounts whose balance deviated.</param>
/// <param name="AggregateDeviationCount">Number of corrected or diverging aggregate period values.</param>
/// <param name="UnresolvedAccountCount">Number of accounts that could not be reconciled.</param>
/// <param name="LastErrorCode">Technical error code of the last failure, if any; never contains amounts or names.</param>
/// <returns>The result.</returns>
public sealed record AccountReconciliationRunDto(
    Guid Id,
    AccountReconciliationStatus Status,
    int AttemptCount,
    DateTime? RestoreStartedUtc,
    DateTime? StartedUtc,
    DateTime? FinishedUtc,
    int AccountCount,
    int BalanceDeviationCount,
    int AggregateDeviationCount,
    int UnresolvedAccountCount,
    string? LastErrorCode);
