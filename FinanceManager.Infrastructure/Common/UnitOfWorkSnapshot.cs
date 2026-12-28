using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace FinanceManager.Infrastructure.Common;

/// <summary>
/// Captures the tracking state and values of a shared <see cref="DbContext"/> before a transactional
/// operation so a rollback can remove operation-tracked entities without detaching caller-owned entities.
/// </summary>
internal sealed class UnitOfWorkSnapshot
{
    private readonly IReadOnlyDictionary<object, EntityStateSnapshot> _snapshots;

    private UnitOfWorkSnapshot(IReadOnlyDictionary<object, EntityStateSnapshot> snapshots)
    {
        _snapshots = snapshots;
    }

    /// <summary>
    /// Captures the state and values of every entity tracked when the operation starts. Entities in
    /// state <see cref="EntityState.Added"/> carry no original values — they are caller-owned pending
    /// inserts whose reset is deliberately skipped during restore.
    /// </summary>
    /// <param name="context">The context whose tracker is captured.</param>
    /// <returns>The immutable pre-operation snapshot.</returns>
    internal static UnitOfWorkSnapshot Capture(DbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var snapshots = new Dictionary<object, EntityStateSnapshot>();
        foreach (var entry in context.ChangeTracker.Entries())
        {
            var originalValues = entry.State == EntityState.Added
                ? null
                : entry.OriginalValues.Clone();
            snapshots[entry.Entity] = new EntityStateSnapshot(entry.State, originalValues, entry.CurrentValues.Clone());
        }
        return new UnitOfWorkSnapshot(snapshots);
    }

    /// <summary>
    /// Synchronizes the change tracker with the rolled-back database state: entities first tracked by
    /// the failed operation are detached, and pre-existing entities are restored to the exact state and
    /// values captured before the operation. Caller-owned entities already pending as <see cref="EntityState.Added"/>
    /// are deliberately not touched.
    /// </summary>
    /// <param name="context">The context whose tracker is restored.</param>
    internal void RestoreAfterRollback(DbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (!_snapshots.TryGetValue(entry.Entity, out var snapshot))
            {
                // Tracked first during the failed operation: detaching is always safe —
                // unmodified reference data loses nothing, pending inserts can never leak.
                entry.State = EntityState.Detached;
                continue;
            }

            if (snapshot.State is EntityState.Added or EntityState.Detached)
            {
                // Caller-owned pending insert of the enclosing unit of work: its discard is the
                // caller's responsibility — never touched here.
                continue;
            }

            // Restore the pre-operation values first: current values undo the in-memory mutation,
            // original values undo the accept-all-changes corruption of a completed inner save.
            entry.CurrentValues.SetValues(snapshot.CurrentValues);
            if (snapshot.OriginalValues != null)
            {
                entry.OriginalValues.SetValues(snapshot.OriginalValues);
            }
            entry.State = snapshot.State;
        }
    }

    /// <summary>
    /// Snapshot of one pre-operation tracked entity: its state plus detached copies of its original
    /// and current values, captured before the operation mutates anything.
    /// </summary>
    /// <param name="State">The tracked entity state at snapshot time.</param>
    /// <param name="OriginalValues">Detached copy of the original values, or <c>null</c> for entities in state <see cref="EntityState.Added"/>.</param>
    /// <param name="CurrentValues">Detached copy of the current values.</param>
    /// <returns>The snapshot of one tracked entity.</returns>
    private sealed record EntityStateSnapshot(
        EntityState State,
        PropertyValues? OriginalValues,
        PropertyValues CurrentValues);
}
