using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// A single posting that <see cref="SecurityReversalResolver"/> excluded from, or only partially counted
/// into, the effective transaction basis, together with the reason.
/// </summary>
/// <param name="PostingId">Id of the affected posting.</param>
/// <param name="Type">Security posting sub-type.</param>
/// <param name="Date">Booking date of the affected posting.</param>
/// <param name="Kind">Reason the posting was excluded or trimmed.</param>
/// <returns>The result.</returns>
public sealed record SecurityPostingInconsistency(
    Guid PostingId,
    SecurityPostingSubType Type,
    DateTime Date,
    SecurityDataInconsistencyKind Kind);
