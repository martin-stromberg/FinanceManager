using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// Input to <see cref="SecurityReversalResolver"/>: a single security posting with both reversal
/// references and its preliminary flag, in addition to the plain transaction data already carried by
/// <see cref="SecurityTransaction"/>. Kept separate from <see cref="SecurityTransaction"/> so that
/// downstream calculations (FIFO, cashflow, dividends) can never see complete reversal pairs
/// individually; inconsistent reversal remnants deliberately remain visible as effective postings.
/// </summary>
/// <param name="Id">Unique posting id.</param>
/// <param name="Date">Booking date.</param>
/// <param name="Type">Security posting sub-type.</param>
/// <param name="Amount">Monetary amount (negative for outflows, positive for inflows).</param>
/// <param name="Quantity">Share quantity, when applicable.</param>
/// <param name="GroupId">Group identifier linking related postings (e.g. buy + fee).</param>
/// <param name="ReversedByPostingId">Id of the posting that reverses this one, when this posting is the original.</param>
/// <param name="ReversalForPostingId">Id of the posting this one reverses, when this posting is the reversal.</param>
/// <param name="IsPreliminary">Whether this posting is a preliminary (provisional) booking.</param>
/// <returns>The result.</returns>
public sealed record SecurityPostingSnapshot(
    Guid Id,
    DateTime Date,
    SecurityPostingSubType Type,
    decimal Amount,
    decimal? Quantity,
    Guid GroupId,
    Guid? ReversedByPostingId,
    Guid? ReversalForPostingId,
    bool IsPreliminary);
