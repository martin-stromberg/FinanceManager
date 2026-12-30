using Microsoft.Data.Sqlite;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Shared helpers for file-backed integration tests: polling a condition with a deadline and
/// executing SQL directly against the test database file (state preparation and effect-based
/// assertions that must observe the real persisted state, independent of the host's contexts).
/// </summary>
internal static class IntegrationTestHelper
{
    /// <summary>
    /// Polls the condition every 100 ms until it holds or the timeout expires.
    /// </summary>
    /// <param name="condition">The condition to observe; must be cheap and side-effect free.</param>
    /// <param name="timeout">Maximum waiting time.</param>
    /// <returns>True when the condition held before the deadline.</returns>
    public static async Task<bool> WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return true;
            }

            await Task.Delay(100);
        }

        return condition();
    }

    /// <summary>
    /// Polls the asynchronous condition every 150 ms until it holds or the timeout expires.
    /// </summary>
    /// <param name="condition">The asynchronous condition to observe.</param>
    /// <param name="timeout">Maximum waiting time.</param>
    /// <returns>True when the condition held before the deadline.</returns>
    public static async Task<bool> WaitUntilAsync(Func<Task<bool>> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (await condition().ConfigureAwait(false))
            {
                return true;
            }

            await Task.Delay(150);
        }

        return await condition().ConfigureAwait(false);
    }

    /// <summary>
    /// Executes one or more SQL statements against the database file through a short-lived,
    /// unpooled connection.
    /// </summary>
    /// <param name="databasePath">The database file path.</param>
    /// <param name="sql">The SQL to execute.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the statements have been executed.</returns>
    public static async Task ExecuteSqlAsync(string databasePath, string sql, CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// Executes a scalar long query against the database file through a short-lived,
    /// unpooled connection.
    /// </summary>
    /// <param name="databasePath">The database file path.</param>
    /// <param name="sql">The SQL query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The scalar result converted to long.</returns>
    public static async Task<long> ScalarLongAsync(string databasePath, string sql, CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(await command.ExecuteScalarAsync(ct), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Executes a scalar query against the database file through a short-lived, unpooled
    /// connection and returns the raw value (null when the result is null or DBNull).
    /// </summary>
    /// <param name="databasePath">The database file path.</param>
    /// <param name="sql">The SQL query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The scalar value or null.</returns>
    public static async Task<object?> ScalarAsync(string databasePath, string sql, CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync(ct);
        return value is null or DBNull ? null : value;
    }
}
