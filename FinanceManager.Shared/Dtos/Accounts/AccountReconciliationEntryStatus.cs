namespace FinanceManager.Shared.Dtos.Accounts
{
    /// <summary>
    /// Lifecycle status of a single account protocol entry inside a reconciliation run.
    /// </summary>
    public enum AccountReconciliationEntryStatus
    {
        /// <summary>Baseline values were captured but no correction was applied yet.</summary>
        Captured,
        /// <summary>Correction was applied (or none was needed); final state.</summary>
        Completed,
        /// <summary>The account no longer exists; final state.</summary>
        AccountRemoved
    }
}
