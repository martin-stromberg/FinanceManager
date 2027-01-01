namespace FinanceManager.Application.Accounts;

/// <summary>
/// Technical error codes of a failed reconciliation run. The codes distinguish the error classes
/// E1 to E5 of the reconciliation design: transient lock contention and write failures (E1),
/// unreadable aggregate values (E2), unreadable balances (E3), unreadable postings (E4) and
/// database corruption (E5). They never contain amounts, account names or raw values and are
/// therefore safe for logs, task error texts and notifications.
/// </summary>
public static class AccountReconciliationErrorCodes
{
    /// <summary>
    /// E1 transient: the database stayed write-locked beyond the bounded retries
    /// (<c>SQLITE_BUSY</c>/<c>SQLITE_LOCKED</c>). The next start retries the run.
    /// </summary>
    public const string DatabaseLocked = "DatabaseLocked";

    /// <summary>
    /// E1 persistent write failure: the protocol evidence itself could not be written
    /// (e.g. full disk, input/output error, rejected insert). Nothing was overwritten.
    /// </summary>
    public const string ProtocolNotWritable = "ProtocolNotWritable";

    /// <summary>
    /// E4: the target balance of at least one account could not be computed because a posting
    /// is unreadable. The affected accounts stay unchanged; the other accounts finish.
    /// </summary>
    public const string TargetUnreadable = "TargetUnreadable";

    /// <summary>
    /// E5: the database file is damaged (<c>SQLITE_CORRUPT</c>/<c>SQLITE_NOTADB</c>) or a row
    /// identity could not be read. The way out is a database restore by the operator.
    /// </summary>
    public const string DatabaseDamaged = "DatabaseDamaged";

    /// <summary>
    /// Any other unexpected failure, including a run that did not converge within the
    /// bounded number of verification passes.
    /// </summary>
    public const string Unexpected = "Unexpected";
}
