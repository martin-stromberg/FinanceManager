namespace FinanceManager.Shared.Dtos.Accounts
{
    /// <summary>
    /// Lifecycle status of a one-time account reconciliation run.
    /// </summary>
    public enum AccountReconciliationStatus
    {
        /// <summary>Run was created but never started.</summary>
        Pending,
        /// <summary>Run is currently executing or was interrupted while executing.</summary>
        Running,
        /// <summary>Run finished; final state, never reopened.</summary>
        Completed,
        /// <summary>Run failed; it is retried on the next application start.</summary>
        Failed
    }
}
