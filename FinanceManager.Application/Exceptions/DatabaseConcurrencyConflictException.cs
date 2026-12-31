namespace FinanceManager.Application.Exceptions;

/// <summary>
/// Represents a transient database concurrency conflict caused by competing writers.
/// The failed unit of work was not committed; callers may retry the same operation after the
/// competing database work has finished. The original provider exception is preserved as
/// <see cref="Exception.InnerException"/> for infrastructure diagnostics without exposing a
/// provider dependency in the application contract.
/// </summary>
public sealed class DatabaseConcurrencyConflictException : Exception
{
    /// <summary>
    /// Creates a new retryable database concurrency conflict.
    /// </summary>
    /// <param name="message">A safe, operation-specific message describing the conflict.</param>
    /// <param name="innerException">The original persistence exception that exposed the lock contention.</param>
    public DatabaseConcurrencyConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
