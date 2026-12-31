using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// Throws a controlled SQLITE_BUSY/SQLITE_LOCKED error when the configured commit starts. Real SQLite lock
/// contention after <c>BEGIN IMMEDIATE</c> is not reliably reproducible inside the same write
/// transaction, so the interceptor simulates the provider failure at the exact commit boundary.
/// </summary>
internal sealed class SimulatedSqliteBusyCommitInterceptor : DbTransactionInterceptor
{
    private readonly int _commitNumberToFail;
    private readonly int _sqliteErrorCode;
    private int _commitCount;
    private int _fired;

    public SimulatedSqliteBusyCommitInterceptor(int commitNumberToFail, int sqliteErrorCode = 5)
    {
        _commitNumberToFail = commitNumberToFail;
        _sqliteErrorCode = sqliteErrorCode;
    }

    public bool Fired => _fired != 0;

    public override InterceptionResult TransactionCommitting(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result)
    {
        ThrowOnConfiguredCommit();
        return base.TransactionCommitting(transaction, eventData, result);
    }

    public override ValueTask<InterceptionResult> TransactionCommittingAsync(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken = default)
    {
        ThrowOnConfiguredCommit();
        return base.TransactionCommittingAsync(transaction, eventData, result, cancellationToken);
    }

    private void ThrowOnConfiguredCommit()
    {
        if (Interlocked.Increment(ref _commitCount) != _commitNumberToFail)
        {
            return;
        }

        Interlocked.Exchange(ref _fired, 1);
        throw new SqliteException("Simulated SQLite lock contention at transaction commit.", _sqliteErrorCode);
    }
}
