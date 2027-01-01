namespace FinanceManager.Application.Accounts;

/// <summary>
/// Progress of a running reconciliation pass: how many accounts of the run have been processed
/// in the current correction pass. Contains no amounts or account names.
/// </summary>
/// <param name="ProcessedAccounts">Number of accounts already processed in the current pass.</param>
/// <param name="TotalAccounts">Number of accounts covered by the current pass.</param>
/// <value>Fortschrittswert des aktuellen Reconciliation-Durchlaufs.</value>
public sealed record AccountReconciliationProgress(int ProcessedAccounts, int TotalAccounts);
