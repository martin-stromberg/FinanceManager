using FinanceManager.Application.Accounts;
using FinanceManager.Application.Postings;
using FinanceManager.Domain.Postings;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Postings;

/// <summary>
/// EF Core implementation of the reconciliation aggregation over raw bank postings.
/// Loads every bank posting of the account once (owner-scoped), resolves reversal pairs by the
/// canonical link structure and aggregates in memory — the response size is proportional to the
/// number of periods, not to the number of postings, and no posting objects or untrusted texts
/// leave the server.
/// </summary>
public sealed class PostingReconciliationService : IPostingReconciliationService
{
    private readonly AppDbContext _db;
    private readonly ITimeZoneResolver _timeZoneResolver;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostingReconciliationService"/> class.
    /// </summary>
    /// <param name="db">The application database context.</param>
    /// <param name="timeZoneResolver">Resolver of the user time zone (UTC fallback).</param>
    /// <param name="timeProvider">Clock used to determine "today" in the user time zone.</param>
    public PostingReconciliationService(AppDbContext db, ITimeZoneResolver timeZoneResolver, TimeProvider timeProvider)
    {
        _db = db;
        _timeZoneResolver = timeZoneResolver;
        _timeProvider = timeProvider;
    }

    private sealed record RawPosting(Guid Id, DateTime BookingDate, DateTime ValutaDate, decimal Amount, bool IsPreliminary, Guid? ReversedByPostingId, Guid? ReversalForPostingId);

    /// <inheritdoc />
    public async Task<PostingAggregationResult?> GetAccountAggregationAsync(
        Guid accountId, DateTime from, DateTime to, PostingAggregationInterval interval,
        PostingReversalMode reversalMode, PostingDateKind dateKind, Guid ownerUserId, CancellationToken ct)
    {
        var postings = await LoadPostingsAsync(accountId, ownerUserId, ct);
        if (postings is null)
        {
            return null;
        }
        var effective = ResolveEffective(postings, reversalMode, out var incomplete);
        var periods = PostingCalendarPeriods.Enumerate(from.Date, to.Date, interval)
            .Select(p => AggregatePeriod(effective, p.Start, p.End, dateKind))
            .ToList();
        return new PostingAggregationResult(periods, incomplete);
    }

    /// <inheritdoc />
    public async Task<PostingBalanceHistoryResult?> GetAccountBalanceHistoryAsync(
        Guid accountId, DateTime from, DateTime to, PostingAggregationInterval interval,
        PostingReversalMode reversalMode, PostingDateKind dateKind, Guid ownerUserId, CancellationToken ct)
    {
        var postings = await LoadPostingsAsync(accountId, ownerUserId, ct);
        if (postings is null)
        {
            return null;
        }

        var today = await ResolveTodayAsync(ownerUserId, ct);
        bool IsFuture(RawPosting posting) => SelectDate(posting, dateKind) > today;
        // Pair elimination must not cross the "today" horizon of an as-of balance view: a
        // future reversal is not yet effective at the bank and therefore must not erase its
        // already effective original. Pairs lying completely on either side of the horizon keep
        // the normal structural pair semantics; the future side is exposed through the future fields.
        var effective = ResolveEffective(
            postings,
            reversalMode,
            (first, second) => IsFuture(first) == IsFuture(second),
            out var incomplete);

        var futureInRange = effective
            .Where(p => SelectDate(p, dateKind) >= from.Date && SelectDate(p, dateKind) <= to.Date && SelectDate(p, dateKind) > today)
            .ToList();

        var sorted = effective.OrderBy(p => SelectDate(p, dateKind)).ToList();
        var periods = new List<PostingBalancePeriod>();
        decimal running = 0m;
        var index = 0;
        foreach (var (start, end) in PostingCalendarPeriods.Enumerate(from.Date, to.Date, interval))
        {
            var balanceCutoff = end < today ? end : today;
            while (index < sorted.Count && SelectDate(sorted[index], dateKind) <= balanceCutoff)
            {
                running += sorted[index].Amount;
                index++;
            }
            // Movement values follow the same "today" cap as the balance: a future-dated posting
            // has not happened at the bank, so it enters neither the balance nor the movements
            // that explain it — it is exposed separately through the future-postings fields.
            var movementCutoff = end < today ? end : today;
            var movement = movementCutoff >= start
                ? AggregatePeriod(effective, start, movementCutoff, dateKind)
                : new PostingPeriodAggregate(start, 0, 0m, 0, 0m);
            periods.Add(new PostingBalancePeriod(movement.PeriodStart, movement.Count, movement.SumAmount, movement.PreliminaryCount, movement.PreliminarySum, running));
        }

        return new PostingBalanceHistoryResult(
            periods,
            incomplete,
            today,
            futureInRange.Count > 0,
            futureInRange.Count,
            futureInRange.Sum(p => p.Amount));
    }

    private async Task<List<RawPosting>?> LoadPostingsAsync(Guid accountId, Guid ownerUserId, CancellationToken ct)
    {
        var owned = await _db.Accounts.AsNoTracking().AnyAsync(a => a.Id == accountId && a.OwnerUserId == ownerUserId, ct);
        if (!owned)
        {
            return null;
        }
        return await _db.Postings.AsNoTracking()
            .Where(p => p.AccountId == accountId && p.Kind == PostingKind.Bank)
            .Select(p => new RawPosting(p.Id, p.BookingDate, p.ValutaDate, p.Amount, p.IsPreliminary, p.ReversedByPostingId, p.ReversalForPostingId))
            .ToListAsync(ct);
    }

    private async Task<DateTime> ResolveTodayAsync(Guid ownerUserId, CancellationToken ct)
    {
        var timeZoneId = await _db.Users.AsNoTracking()
            .Where(u => u.Id == ownerUserId)
            .Select(u => u.TimeZoneId)
            .FirstOrDefaultAsync(ct);
        var timeZone = _timeZoneResolver.ResolveOrUtc(timeZoneId);
        var localNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), timeZone);
        return localNow.Date;
    }

    /// <summary>
    /// Selects the effective calendar day of a posting. <see cref="DateTime.MinValue"/> is the
    /// system-wide sentinel for an unset valuta date (legacy rows and exact restores of old
    /// backups); matching the established reporting semantics it falls back to the booking date.
    /// Keeping this fallback in the read path covers every persistence source without requiring
    /// a data migration or normalization during backup restore.
    /// </summary>
    /// <param name="posting">Raw posting projection.</param>
    /// <param name="dateKind">Requested posting date kind.</param>
    /// <returns>The effective calendar day without a time component.</returns>
    private static DateTime SelectDate(RawPosting posting, PostingDateKind dateKind)
    {
        var selected = dateKind == PostingDateKind.Valuta && posting.ValutaDate != DateTime.MinValue
            ? posting.ValutaDate
            : posting.BookingDate;
        return selected.Date;
    }

    /// <summary>
    /// Resolves the effective posting set for the reversal mode. Complete pairs are strictly
    /// bidirectional isolated two-posting clusters (original <c>ReversedByPostingId</c> → reversal,
    /// reversal <c>ReversalForPostingId</c> → original). Every other linked posting — missing
    /// counterpart, one-sided, chain, overlap or duplicate-linkage cluster — stays effective and
    /// raises the incomplete-reversals warning. Elimination in
    /// <see cref="PostingReversalMode.ExcludeReversalPairs"/> applies across period and window
    /// boundaries because the resolution runs over all postings of the account.
    /// </summary>
    /// <param name="postings">All raw postings of the account (the resolution scope).</param>
    /// <param name="mode">The reversal mode to apply.</param>
    /// <param name="incompleteReversalsDetected">Receives whether incomplete or contradictory linkages exist — computed in every mode, because it is a data-quality statement.</param>
    /// <returns>The effective postings after pair elimination according to <paramref name="mode"/>.</returns>
    private static List<RawPosting> ResolveEffective(List<RawPosting> postings, PostingReversalMode mode, out bool incompleteReversalsDetected)
        => ResolveEffective(postings, mode, static (_, _) => true, out incompleteReversalsDetected);

    /// <summary>
    /// Resolves the effective posting set with a caller-specific boundary for pair elimination.
    /// The structural completeness and value consistency of a pair are always evaluated globally;
    /// <paramref name="canEliminatePair"/> only controls whether a structurally complete pair may
    /// disappear from the caller's effective set. This lets the balance history protect the
    /// "today" horizon without weakening the cross-period and cross-window pair semantics.
    /// </summary>
    /// <param name="postings">All raw postings of the account (the resolution scope).</param>
    /// <param name="mode">The reversal mode to apply.</param>
    /// <param name="canEliminatePair">Whether a structurally complete pair may be eliminated in the caller's view.</param>
    /// <param name="incompleteReversalsDetected">Receives whether incomplete or contradictory linkages exist — computed in every mode, because it is a data-quality statement.</param>
    /// <returns>The effective postings after pair elimination according to <paramref name="mode"/>.</returns>
    private static List<RawPosting> ResolveEffective(
        List<RawPosting> postings,
        PostingReversalMode mode,
        Func<RawPosting, RawPosting, bool> canEliminatePair,
        out bool incompleteReversalsDetected)
    {
        if (mode != PostingReversalMode.ExcludeReversalPairs)
        {
            // The warning is a data-quality statement and is computed in every mode.
            incompleteReversalsDetected = HasIncompleteLinkages(postings);
            return postings;
        }

        var byId = postings.ToDictionary(p => p.Id);
        var eliminated = new HashSet<Guid>();
        var incomplete = false;

        // Cluster linkages in both directions; a cluster is the transitive closure over any
        // reversal reference regardless of direction.
        var adjacency = postings.ToDictionary(p => p.Id, _ => new HashSet<Guid>());
        foreach (var p in postings)
        {
            foreach (var target in new[] { p.ReversedByPostingId, p.ReversalForPostingId })
            {
                if (target.HasValue)
                {
                    adjacency[p.Id].Add(target.Value);
                    if (byId.ContainsKey(target.Value))
                    {
                        adjacency[target.Value].Add(p.Id);
                    }
                }
            }
        }

        var visited = new HashSet<Guid>();
        foreach (var p in postings)
        {
            if (!visited.Add(p.Id))
            {
                continue;
            }
            var cluster = new List<RawPosting>();
            var queue = new Queue<Guid>();
            queue.Enqueue(p.Id);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (byId.TryGetValue(current, out var posting))
                {
                    cluster.Add(posting);
                }
                if (adjacency.TryGetValue(current, out var edges))
                {
                    foreach (var next in edges)
                    {
                        if (visited.Add(next))
                        {
                            queue.Enqueue(next);
                        }
                    }
                }
            }

            if (cluster.Count == 1 && adjacency[cluster[0].Id].Count == 0)
            {
                continue; // unlinked posting — no pair semantics involved
            }

            if (IsCompletePair(cluster, out var first, out var second))
            {
                // The canonical reference definition eliminates a structurally complete pair by
                // structure alone. Value equality is not an elimination criterion: a non-negated
                // amount sum is a contradictory but still eliminated pair and must raise the warning.
                if (first!.Amount + second!.Amount != 0m)
                {
                    incomplete = true;
                }
                if (canEliminatePair(first, second))
                {
                    eliminated.Add(first.Id);
                    eliminated.Add(second.Id);
                }
            }
            else
            {
                incomplete = true;
            }
        }

        incompleteReversalsDetected = incomplete;
        return postings.Where(p => !eliminated.Contains(p.Id)).ToList();
    }

    private static bool HasIncompleteLinkages(List<RawPosting> postings)
    {
        // Same structural resolution as ExcludeReversalPairs, only the warning matters here.
        ResolveEffective(postings, PostingReversalMode.ExcludeReversalPairs, out var incomplete);
        return incomplete;
    }

    private static bool IsCompletePair(List<RawPosting> cluster, out RawPosting? first, out RawPosting? second)
    {
        first = null;
        second = null;
        if (cluster.Count != 2)
        {
            return false;
        }
        var a = cluster[0];
        var b = cluster[1];
        // Strict direction: exactly one posting references the other through ReversedByPostingId
        // and nothing else; the other references back through ReversalForPostingId and nothing else.
        var ab = a.ReversedByPostingId == b.Id && a.ReversalForPostingId is null
                 && b.ReversalForPostingId == a.Id && b.ReversedByPostingId is null;
        var ba = b.ReversedByPostingId == a.Id && b.ReversalForPostingId is null
                 && a.ReversalForPostingId == b.Id && a.ReversedByPostingId is null;
        if (!ab && !ba)
        {
            return false;
        }
        first = a;
        second = b;
        return true;
    }


    private static PostingPeriodAggregate AggregatePeriod(List<RawPosting> effective, DateTime start, DateTime end, PostingDateKind dateKind)
    {
        var inPeriod = effective.Where(p => SelectDate(p, dateKind) >= start && SelectDate(p, dateKind) <= end).ToList();
        var preliminary = inPeriod.Where(p => p.IsPreliminary).ToList();
        return new PostingPeriodAggregate(
            start,
            inPeriod.Count,
            inPeriod.Sum(p => p.Amount),
            preliminary.Count,
            preliminary.Sum(p => p.Amount));
    }
}
