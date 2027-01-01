namespace FinanceManager.Application;

/// <summary>
/// Process-wide singleton gate serializing heavy per-user maintenance operations: the one-time
/// reconciliation run, backup restores and aggregate rebuilds acquire it exclusively per user.
/// The integrity monitor only observes occupation and the operation counter; it never acquires.
/// The gate is not reentrant: nested operations like the baseline capture inside a rebuild must
/// not acquire it again.
/// </summary>
public interface IUserMaintenanceGate
{
    /// <summary>
    /// Acquires the exclusive lease for the given user, waiting until a currently running
    /// maintenance operation of the same user finishes.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The lease to dispose at the end of the operation.</returns>
    Task<IUserMaintenanceLease> AcquireAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Returns whether a maintenance operation currently holds the lease of the user.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <returns>True when the gate is occupied for the user.</returns>
    bool IsOccupied(Guid userId);

    /// <summary>
    /// Returns the number of currently waiting or running maintenance operations of the user.
    /// </summary>
    /// <param name="userId">Owner user identifier.</param>
    /// <returns>The count of active operations including waiters.</returns>
    int GetActiveOperationCount(Guid userId);
}

/// <summary>
/// Exclusive maintenance lease of one user. Disposing releases the gate.
/// </summary>
public interface IUserMaintenanceLease : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Identifier of the user this lease belongs to.
    /// </summary>
    Guid UserId { get; }
}
