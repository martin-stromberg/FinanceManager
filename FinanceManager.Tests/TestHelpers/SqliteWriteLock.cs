using Microsoft.Data.Sqlite;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// Holds a real SQLite write transaction on a file-backed database until disposal.
/// </summary>
internal sealed class SqliteWriteLock : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private SqliteWriteLock(SqliteConnection connection)
    {
        _connection = connection;
    }

    /// <summary>
    /// Opens an independent connection and acquires the database write lock with <c>BEGIN IMMEDIATE</c>.
    /// </summary>
    /// <param name="databasePath">The file-backed SQLite database path.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The held write lock.</returns>
    public static async Task<SqliteWriteLock> AcquireAsync(string databasePath, CancellationToken ct)
    {
        var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        try
        {
            await connection.OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandText = "BEGIN IMMEDIATE";
            await command.ExecuteNonQueryAsync(ct);
            return new SqliteWriteLock(connection);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Rolls back the empty write transaction and releases the connection.
    /// </summary>
    /// <returns>A task that completes when the lock has been released.</returns>
    public async ValueTask DisposeAsync()
    {
        try
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = "ROLLBACK";
            await command.ExecuteNonQueryAsync(CancellationToken.None);
        }
        catch (InvalidOperationException)
        {
        }
        catch (SqliteException)
        {
        }
        finally
        {
            await _connection.DisposeAsync();
        }
    }
}
