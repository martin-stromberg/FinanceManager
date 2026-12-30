using FinanceManager.Domain.Accounts;

namespace FinanceManager.Application.Accounts;

/// <summary>
/// Executes the one-time account reconciliation of a user: corrects diverging balances and
/// account-related posting aggregates per account in short transactions, verifies the result in
/// at most three passes and finishes the run with a completeness check. Also provides the
/// owner-filtered read queries of the protocol for the protocol view. The execution acquires the
/// <see cref="IUserMaintenanceGate"/> of the user exclusively; an interrupted run stays open and
/// is continued by the next execution without duplicating corrections.
/// </summary>
public interface IAccountReconciliationService
{
    /// <summary>
    /// Runs the reconciliation of the user. Does nothing when no run exists or the run is already
    /// completed. Corrects every captured account with a computable target in its own transaction,
    /// retries lock contention with bounded attempts and finishes either completed or failed with
    /// a technical error code. Accounts whose target is unreadable stay unchanged; the other
    /// accounts still finish.
    /// </summary>
    /// <param name="userId">Owner user identifier; determines the run, never taken from client input.</param>
    /// <param name="progress">Optional progress callback of the correction passes.</param>
    /// <param name="ct">Cancellation token. On cancellation the run stays open for continuation.</param>
    /// <returns>The outcome of this execution.</returns>
    Task<AccountReconciliationRunOutcome> RunAsync(Guid userId, IProgress<AccountReconciliationProgress>? progress = null, CancellationToken ct = default);

    /// <summary>
    /// Returns the reconciliation run of the user, or null when the user has none.
    /// </summary>
    /// <param name="userId">Owner user identifier from the auth context.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The run of the user, or null.</returns>
    Task<AccountReconciliationRun?> GetRunAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Returns a page of the protocol entries of the user's run, accounts with deviations first.
    /// </summary>
    /// <param name="userId">Owner user identifier from the auth context.</param>
    /// <param name="skip">Number of entries to skip; must be zero or positive.</param>
    /// <param name="take">Page size; must be between 1 and 200.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <remarks>Die erste Tupelkomponente <c>Entries</c> enthält die Einträge der Ergebnisseite. <![CDATA[<param name="Entries">Protokolleinträge der aktuellen Ergebnisseite.</param>]]></remarks>
    /// <returns>The page entries and the total count.</returns>
    Task<(IReadOnlyList<AccountReconciliationEntry> Entries, int TotalCount)> GetEntriesAsync(Guid userId, int skip, int take, CancellationToken ct = default);

    /// <summary>
    /// Returns one protocol entry of the user's run, owner-filtered: an entry of another user is
    /// never returned. Used by the protocol detail view to display the account context of the
    /// diverging period values.
    /// </summary>
    /// <param name="userId">Owner user identifier from the auth context.</param>
    /// <param name="entryId">Identifier of the protocol entry.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The entry, or null when it does not exist or belongs to another user.</returns>
    Task<AccountReconciliationEntry?> GetEntryAsync(Guid userId, Guid entryId, CancellationToken ct = default);

    /// <summary>
    /// Returns whether a protocol entry with the given identifier exists and belongs to the user.
    /// Used by the read API to answer details of a foreign or missing entry with HTTP 404 instead
    /// of an ambiguous empty result.
    /// </summary>
    /// <param name="userId">Owner user identifier from the auth context.</param>
    /// <param name="entryId">Identifier of the protocol entry.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the entry exists and belongs to the user.</returns>
    Task<bool> EntryExistsAsync(Guid userId, Guid entryId, CancellationToken ct = default);

    /// <summary>
    /// Returns the aggregate deviation details of one protocol entry, owner-filtered: details of
    /// another user's entry are never returned.
    /// </summary>
    /// <param name="userId">Owner user identifier from the auth context.</param>
    /// <param name="entryId">Identifier of the owning protocol entry.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The details of the entry; empty when the entry does not belong to the user.</returns>
    Task<IReadOnlyList<AccountReconciliationAggregateEntry>> GetAggregateDetailsAsync(Guid userId, Guid entryId, CancellationToken ct = default);
}
