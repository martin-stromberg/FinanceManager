using FinanceManager.Application.Accounts;
using FinanceManager.Infrastructure.Common;
using Microsoft.Data.Sqlite;

namespace FinanceManager.Infrastructure.Accounts;

/// <summary>
/// Classifies exceptions of the reconciliation capture and correction into the technical error
/// codes of the error classes E1 to E5. The classification never inspects or propagates message
/// text that could contain amounts, account names or raw values; only the SQLite result codes
/// are evaluated.
/// </summary>
internal static class AccountReconciliationErrorClassifier
{
    // SQLite primary result codes relevant for the error classes.
    private const int SqliteCorrupt = 11;
    private const int SqliteNotADB = 26;

    /// <summary>
    /// Classifies an exception chain into a technical error code.
    /// </summary>
    /// <param name="exception">The exception chain to inspect.</param>
    /// <returns>
    /// <see cref="AccountReconciliationErrorCodes.DatabaseDamaged"/> for corruption result codes (E5),
    /// <see cref="AccountReconciliationErrorCodes.DatabaseLocked"/> for lock contention after the
    /// bounded retries (E1 transient), <see cref="AccountReconciliationErrorCodes.ProtocolNotWritable"/>
    /// for any other SQLite failure (E1 persistent write failure) and
    /// <see cref="AccountReconciliationErrorCodes.Unexpected"/> otherwise.
    /// </returns>
    public static string Classify(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var sawSqlite = false;
        for (Exception? current = exception; current != null; current = current.InnerException)
        {
            if (current is SqliteException sqliteException)
            {
                sawSqlite = true;
                if (sqliteException.SqliteErrorCode == SqliteCorrupt || sqliteException.SqliteErrorCode == SqliteNotADB)
                {
                    return AccountReconciliationErrorCodes.DatabaseDamaged;
                }
            }
        }
        if (SqliteLockContentionDetector.IsContention(exception))
        {
            return AccountReconciliationErrorCodes.DatabaseLocked;
        }
        if (sawSqlite)
        {
            return AccountReconciliationErrorCodes.ProtocolNotWritable;
        }
        return AccountReconciliationErrorCodes.Unexpected;
    }
}
