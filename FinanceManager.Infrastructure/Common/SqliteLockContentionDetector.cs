using Microsoft.Data.Sqlite;

namespace FinanceManager.Infrastructure.Common;

/// <summary>
/// Detects expected SQLite write-lock contention (<c>SQLITE_BUSY</c>/<c>SQLITE_LOCKED</c>,
/// result codes 5/6) in an exception chain. These failures describe competing writers of a
/// still uncommitted unit of work and are therefore retryable concurrency outcomes rather than
/// unexpected persistence defects.
/// </summary>
internal static class SqliteLockContentionDetector
{
    /// <summary>
    /// Determines whether the exception or any inner exception is SQLite lock contention.
    /// </summary>
    /// <param name="exception">The exception chain to inspect.</param>
    /// <returns><see langword="true"/> for SQLITE_BUSY or SQLITE_LOCKED; otherwise <see langword="false"/>.</returns>
    public static bool IsContention(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        for (Exception? current = exception; current != null; current = current.InnerException)
        {
            if (current is SqliteException sqliteException
                && (sqliteException.SqliteErrorCode == 5 || sqliteException.SqliteErrorCode == 6))
            {
                return true;
            }
        }
        return false;
    }
}
