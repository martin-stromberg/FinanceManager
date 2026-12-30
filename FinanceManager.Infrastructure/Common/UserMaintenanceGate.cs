using System.Collections.Concurrent;
using FinanceManager.Application;

namespace FinanceManager.Infrastructure.Common;

/// <summary>
/// Process-wide singleton implementation of <see cref="IUserMaintenanceGate"/> using one
/// semaphore per user. The gate serializes reconciliation, restore and rebuild per user;
/// it is not reentrant and must not be acquired twice by the same operation chain.
/// </summary>
public sealed class UserMaintenanceGate : IUserMaintenanceGate
{
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _semaphores = new();
    private readonly ConcurrentDictionary<Guid, int> _activeCounts = new();

    /// <inheritdoc />
    public async Task<IUserMaintenanceLease> AcquireAsync(Guid userId, CancellationToken ct = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Value cannot be empty GUID.", nameof(userId));
        }
        var semaphore = _semaphores.GetOrAdd(userId, static _ => new SemaphoreSlim(1, 1));
        _activeCounts.AddOrUpdate(userId, 1, static (_, count) => count + 1);
        try
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            Decrement(userId);
            throw;
        }
        return new Lease(userId, semaphore, this);
    }

    /// <inheritdoc />
    public bool IsOccupied(Guid userId)
    {
        return _semaphores.TryGetValue(userId, out var semaphore) && semaphore.CurrentCount == 0;
    }

    /// <inheritdoc />
    public int GetActiveOperationCount(Guid userId)
    {
        return _activeCounts.TryGetValue(userId, out var count) ? count : 0;
    }

    private void Decrement(Guid userId)
    {
        _activeCounts.AddOrUpdate(userId, 0, static (_, count) => count > 0 ? count - 1 : 0);
    }

    private void Release(Guid userId, SemaphoreSlim semaphore)
    {
        semaphore.Release();
        Decrement(userId);
    }

    private sealed class Lease : IUserMaintenanceLease
    {
        private readonly SemaphoreSlim _semaphore;
        private readonly UserMaintenanceGate _gate;
        private int _released;

        internal Lease(Guid userId, SemaphoreSlim semaphore, UserMaintenanceGate gate)
        {
            UserId = userId;
            _semaphore = semaphore;
            _gate = gate;
        }

        /// <inheritdoc />
        public Guid UserId { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                _gate.Release(UserId, _semaphore);
            }
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
