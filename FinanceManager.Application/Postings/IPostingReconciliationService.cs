using FinanceManager.Domain.Postings;

namespace FinanceManager.Application.Postings;

/// <summary>
/// Server-side reconciliation aggregation over raw bank postings of a single account.
/// This service is the independent verification path of the MCP reconciliation contract (#739):
/// it never uses precomputed <c>PostingAggregate</c> rows or <c>Account.CurrentBalance</c> as a
/// factual source but always aggregates the effective raw postings. Reversal pair resolution
/// follows the canonical link structure (<c>ReversedByPostingId</c>/<c>ReversalForPostingId</c>,
/// strictly bidirectional and isolated) of the reference definition
/// (Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md, chapters 2/3 as applied
/// to the reconciliation view of chapter 8). Incomplete or contradictory linkages are never
/// guessed: they stay effective and raise <see cref="PostingAggregationResult.IncompleteReversalsDetected"/>.
/// A structurally complete pair is eliminated by structure alone; when its amounts are not exactly
/// negated, it remains eliminated in <c>excludeReversalPairs</c> but raises the same warning as
/// contradictory data in every reversal mode.
/// </summary>
public interface IPostingReconciliationService
{
    /// <summary>
    /// Aggregates the bank postings of one account into calendar periods.
    /// </summary>
    /// <param name="accountId">Account to aggregate; ownership is verified against <paramref name="ownerUserId"/>.</param>
    /// <param name="from">Inclusive first calendar day of the queried range.</param>
    /// <param name="to">Inclusive last calendar day of the queried range.</param>
    /// <param name="interval">Calendar interval of the emitted periods.</param>
    /// <param name="reversalMode">Reversal handling mode.</param>
    /// <param name="dateKind">Posting date used for range filtering and period assignment; in the valuta view the unset-valuta sentinel <see cref="DateTime.MinValue"/> falls back to the booking date.</param>
    /// <param name="ownerUserId">Owner user id from the access context.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The aggregation result with one entry per calendar period of the range (empty periods
    /// included), or <see langword="null"/> when the account does not exist or is not owned —
    /// callers map both cases to the leak-free empty response.
    /// </returns>
    Task<PostingAggregationResult?> GetAccountAggregationAsync(
        Guid accountId, DateTime from, DateTime to, PostingAggregationInterval interval,
        PostingReversalMode reversalMode, PostingDateKind dateKind, Guid ownerUserId, CancellationToken ct);

    /// <summary>
    /// Computes the balance history of one account: per period the movement values plus the
    /// end balance as the pure posting sum since data begin (opening balances exist exclusively
    /// as postings — there is no opening-balance field by design decision of #739).
    /// Postings dated after "today" in the user time zone never enter any end balance; they are
    /// reported separately when they fall inside the queried range. Pair elimination never crosses
    /// this horizon: a future reversal cannot erase an already effective original from the as-of
    /// balance, while pairs lying completely on either side of the horizon keep the normal
    /// structural pair semantics of the selected reversal mode.
    /// </summary>
    /// <param name="accountId">Account to aggregate; ownership is verified against <paramref name="ownerUserId"/>.</param>
    /// <param name="from">Inclusive first calendar day of the queried range.</param>
    /// <param name="to">Inclusive last calendar day of the queried range.</param>
    /// <param name="interval">Calendar interval of the emitted periods.</param>
    /// <param name="reversalMode">Reversal handling mode.</param>
    /// <param name="dateKind">Posting date used for range filtering, period assignment and the "today" horizon; in the valuta view the unset-valuta sentinel <see cref="DateTime.MinValue"/> falls back to the booking date.</param>
    /// <param name="ownerUserId">Owner user id from the access context.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The balance history result with one entry per calendar period of the range (empty periods
    /// included, carrying the unchanged end balance), or <see langword="null"/> when the account
    /// does not exist or is not owned.
    /// </returns>
    Task<PostingBalanceHistoryResult?> GetAccountBalanceHistoryAsync(
        Guid accountId, DateTime from, DateTime to, PostingAggregationInterval interval,
        PostingReversalMode reversalMode, PostingDateKind dateKind, Guid ownerUserId, CancellationToken ct);
}

/// <summary>
/// Aggregation values of one calendar period.
/// </summary>
/// <param name="PeriodStart">First calendar day of the period.</param>
/// <param name="Count">Number of effective postings in the period.</param>
/// <param name="SumAmount">Amount sum of the effective postings in the period.</param>
/// <param name="PreliminaryCount">Number of preliminary postings contained in <paramref name="Count"/>.</param>
/// <param name="PreliminarySum">Amount sum of the preliminary postings contained in <paramref name="SumAmount"/>.</param>
/// <returns>The result.</returns>
public sealed record PostingPeriodAggregate(DateTime PeriodStart, int Count, decimal SumAmount, int PreliminaryCount, decimal PreliminarySum);

/// <summary>
/// Result of the period aggregation of one account.
/// </summary>
/// <param name="Periods">One entry per calendar period of the queried range, empty periods included.</param>
/// <param name="IncompleteReversalsDetected">
/// True when linked postings exist that do not form a complete strictly bidirectional isolated pair,
/// or when such a pair is value-contradictory because its amounts are not exactly negated.
/// Incomplete postings are never guessed and remain effective; value-contradictory complete pairs
/// are still eliminated by structure in <c>excludeReversalPairs</c> and reported through this warning.
/// </param>
/// <returns>The result.</returns>
public sealed record PostingAggregationResult(IReadOnlyList<PostingPeriodAggregate> Periods, bool IncompleteReversalsDetected);

/// <summary>
/// Balance values of one calendar period: the movement values plus the end balance.
/// </summary>
/// <param name="PeriodStart">First calendar day of the period.</param>
/// <param name="Count">Number of effective postings in the period, capped at "today" like the end balance — future-dated postings enter neither movements nor balances and are exposed separately.</param>
/// <param name="SumAmount">Amount sum of the effective postings in the period (same "today" cap as <paramref name="Count"/>).</param>
/// <param name="PreliminaryCount">Number of preliminary postings contained in <paramref name="Count"/>.</param>
/// <param name="PreliminarySum">Amount sum of the preliminary postings contained in <paramref name="SumAmount"/>.</param>
/// <param name="EndBalance">
/// Pure posting sum since data begin up to the period end — capped at "today" in the user time
/// zone: postings dated after today never enter any end balance. Periods without movement carry
/// the unchanged previous end balance.
/// </param>
/// <returns>The result.</returns>
public sealed record PostingBalancePeriod(DateTime PeriodStart, int Count, decimal SumAmount, int PreliminaryCount, decimal PreliminarySum, decimal EndBalance);

/// <summary>
/// Result of the balance history of one account.
/// </summary>
/// <param name="Periods">One entry per calendar period of the queried range, empty periods included.</param>
/// <param name="IncompleteReversalsDetected">True when incomplete or contradictory reversal linkages exist.</param>
/// <param name="AsOfDate">The calendar day used as "today" (user time zone) for the future cap.</param>
/// <param name="FuturePostingsExcluded">True when effective postings dated after <paramref name="AsOfDate"/> exist inside the queried range.</param>
/// <param name="FuturePostingsCount">Number of those future postings inside the queried range.</param>
/// <param name="FuturePostingsSum">Amount sum of those future postings inside the queried range.</param>
/// <returns>The result.</returns>
public sealed record PostingBalanceHistoryResult(
    IReadOnlyList<PostingBalancePeriod> Periods,
    bool IncompleteReversalsDetected,
    DateTime AsOfDate,
    bool FuturePostingsExcluded,
    int FuturePostingsCount,
    decimal FuturePostingsSum);
