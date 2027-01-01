using FinanceManager.Shared.Dtos.Accounts;

namespace FinanceManager.Application.Accounts;

/// <summary>
/// Outcome of one <c>RunAsync</c> execution of the account reconciliation. Contains only
/// technical state and counts: no amounts, account names or raw values.
/// </summary>
/// <param name="RunId">Identifier of the run, or null when no run exists for the user.</param>
/// <param name="Status">Status of the run after the execution; null when no run exists.</param>
/// <param name="ErrorCode">Technical error code when the run failed; see <see cref="AccountReconciliationErrorCodes"/>.</param>
/// <param name="AttemptCount">Number of started attempts after this execution.</param>
/// <param name="AccountCount">Number of accounts covered by the run, valid when completed.</param>
/// <param name="BalanceDeviationCount">Number of accounts whose balance deviated, valid when completed.</param>
/// <param name="AggregateDeviationCount">Number of diverging aggregate period values, valid when completed.</param>
/// <param name="UnresolvedAccountCount">Number of accounts that could not be reconciled, valid when completed.</param>
/// <param name="Started">
/// True when this execution actually started or continued the run; false when no run exists or
/// the run was already completed and nothing changed.
/// </param>
/// <value>Technisches Ergebnis einer Reconciliation-Ausführung einschließlich Zählerständen.</value>
public sealed record AccountReconciliationRunOutcome(
    Guid? RunId,
    AccountReconciliationStatus? Status,
    string? ErrorCode,
    int AttemptCount,
    int AccountCount,
    int BalanceDeviationCount,
    int AggregateDeviationCount,
    int UnresolvedAccountCount,
    bool Started);
