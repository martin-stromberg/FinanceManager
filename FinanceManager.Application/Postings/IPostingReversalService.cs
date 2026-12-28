using FinanceManager.Application.Exceptions;
using FinanceManager.Domain.Postings;
using FinanceManager.Shared.Dtos.Postings;

namespace FinanceManager.Application.Postings;

/// <summary>
/// Service responsible for posting reversal operations, including validation, creation of reversal postings,
/// and updating related aggregates.
/// </summary>
public interface IPostingReversalService
{
    /// <summary>
    /// Reverses a posting by creating a reversal posting with negated amount and updating all related postings in the group.
    /// All operations are performed within a database transaction to ensure atomicity.
    /// </summary>
    /// <param name="postingId">The ID of the posting to reverse.</param>
    /// <param name="userId">The ID of the user initiating the reversal.</param>
    /// <param name="ct">Cancellation token to cancel the operation.</param>
    /// <returns>A result containing the reversed and created posting IDs, and the statement import ID.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the posting cannot be reversed (is a reversal itself, partially reversed group, etc.).
    /// </exception>
    /// <exception cref="PostingAlreadyReversedException">
    /// Thrown when the posting has already been reversed — including the loss of a concurrency race
    /// against a competing reversal. Derives from <see cref="InvalidOperationException"/>; the
    /// specific type allows type-safe classification without matching message texts.
    /// </exception>
    /// <exception cref="PostingReversalTargetNotVerifiableException">
    /// Thrown when the existence or ownership of the posting cannot be verified for the caller:
    /// the posting does not exist, it verifiably belongs to another owner, or the ownership of its
    /// posting group is not fully resolvable. These cases are deliberately indistinguishable for the
    /// caller — public surfaces normalize them to 404 semantics (REST 404, MCP <c>Err_TargetGone</c>)
    /// so the existence of foreign postings cannot be probed. Derives from
    /// <see cref="InvalidOperationException"/>; consumers that need the normalized existence
    /// representation must catch this specific type.
    /// </exception>
    /// <exception cref="DatabaseConcurrencyConflictException">
    /// Thrown when SQLite write-lock contention prevents the reversal transaction from starting or
    /// completing before commit. The unit of work was not committed, rollback and tracker restoration
    /// have run where a transaction existed, and callers may retry the same reversal.
    /// </exception>
    Task<ReversalResultDto> ReversePostingAsync(Guid postingId, Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Validates whether a posting can be reversed by the specified user.
    /// Domain-level failures — including an owner that cannot be resolved through any of the posting's
    /// references or a posting group without a bank posting as reversal statement draft basis — are
    /// reported as <see cref="ReversalValidationDto"/> with <c>IsValid = false</c>, not as exceptions.
    /// </summary>
    /// <param name="postingId">The ID of the posting to validate.</param>
    /// <param name="userId">The ID of the user requesting the reversal.</param>
    /// <param name="ct">Cancellation token to cancel the operation.</param>
    /// <returns>A validation result indicating whether the reversal is valid and any validation errors.</returns>
    Task<ReversalValidationDto> CanReverseAsync(Guid postingId, Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Gets all related postings that would be affected by reversing the specified posting.
    /// Related postings are identified by the same GroupId.
    /// </summary>
    /// <param name="postingId">The ID of the posting to get related postings for.</param>
    /// <param name="ct">Cancellation token to cancel the operation.</param>
    /// <returns>A read-only list of related postings (excluding the original posting itself).</returns>
    Task<IReadOnlyList<Posting>> GetRelatedPostingsAsync(Guid postingId, CancellationToken ct = default);

    /// <summary>
    /// Gets the complete posting group of the specified posting <b>including the posting itself</b>.
    /// A posting with <c>GroupId == Guid.Empty</c> forms a single-element group. The caller needs the
    /// full group because a reversal always affects every member (all-or-nothing).
    /// </summary>
    /// <param name="postingId">The ID of the posting whose group is requested.</param>
    /// <param name="ct">Cancellation token to cancel the operation.</param>
    /// <returns>A read-only list containing the posting and all its group members, or an empty list when the posting does not exist.</returns>
    Task<IReadOnlyList<Posting>> GetPostingGroupAsync(Guid postingId, CancellationToken ct = default);
}
