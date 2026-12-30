using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Common;

/// <summary>
/// Bounded retry for SQLite operations: five attempts in total with pauses of 0.5/1/2/4 seconds
/// between them. Only lock contention (<c>SQLITE_BUSY</c>/<c>SQLITE_LOCKED</c>, detected via
/// <see cref="SqliteLockContentionDetector"/>) is retried; every other exception escapes
/// immediately. The overall duration is bounded to roughly 33 seconds because the connection
/// default timeout applies per attempt.
/// </summary>
public static class SqliteRetry
{
    private static readonly int[] _retryDelaysMs = { 500, 1000, 2000, 4000 };

    /// <summary>
    /// Executes the operation with bounded retries on lock contention.
    /// </summary>
    /// <typeparam name="T">Result type of the operation.</typeparam>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="logger">Logger for retry warnings; must not disclose financial data.</param>
    /// <param name="operationName">Technical operation name for the log message.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The operation result.</returns>
    public static async Task<T> ExecuteAsync<T>(Func<Task<T>> operation, ILogger logger, string operationName, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await operation().ConfigureAwait(false);
            }
            catch (Exception ex) when (SqliteLockContentionDetector.IsContention(ex) && attempt < _retryDelaysMs.Length)
            {
                logger.LogWarning("SQLite lock contention during {Operation}, retry {Attempt} of {Max}", operationName, attempt + 1, _retryDelaysMs.Length);
                await Task.Delay(_retryDelaysMs[attempt], ct).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Executes the operation with bounded retries on lock contention.
    /// </summary>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="logger">Logger for retry warnings; must not disclose financial data.</param>
    /// <param name="operationName">Technical operation name for the log message.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the operation succeeded.</returns>
    public static async Task ExecuteAsync(Func<Task> operation, ILogger logger, string operationName, CancellationToken ct)
    {
        await ExecuteAsync(async () =>
        {
            await operation().ConfigureAwait(false);
            return true;
        }, logger, operationName, ct).ConfigureAwait(false);
    }
}
