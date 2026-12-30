namespace FinanceManager.Shared.Dtos.Accounts
{
    /// <summary>
    /// Origin of the captured baseline values of a reconciliation protocol entry.
    /// </summary>
    public enum AccountReconciliationBaselineSource
    {
        /// <summary>Account already existed when the capture ran.</summary>
        Existing,
        /// <summary>Account was captured after a completed restore.</summary>
        Restored,
        /// <summary>Account was captured while a restore interruption was pending; aggregate deviations are not itemized.</summary>
        InterruptedRestore
    }
}
