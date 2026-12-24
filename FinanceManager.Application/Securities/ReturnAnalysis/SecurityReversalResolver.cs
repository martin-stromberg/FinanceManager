using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// Pure reversal-resolution rule for a single security's postings (Issue #740). Eliminates fully
/// consistent reversal pairs, excludes incomplete or contradictory reversal remnants, resolves
/// unlinked negative-quantity reversal buys against earlier (and, failing that, later) purchases,
/// reconciles the running holding against open reversal quantities to avoid phantom lots, and finally
/// excludes fees/taxes whose group no longer has an active main posting. Stateless from the caller's
/// point of view: <see cref="Resolve"/> is the sole entry point and every instance is private, scoped
/// to a single call; there is no database access.
/// </summary>
public sealed class SecurityReversalResolver
{
    private readonly List<SecurityPostingSnapshot> _postings;
    private readonly Dictionary<Guid, SecurityPostingSnapshot> _byId;
    private readonly Dictionary<Guid, PostingState> _state;
    private readonly Dictionary<SecurityPostingSubType, int> _eliminatedPairCounts = [];

    private SecurityReversalResolver(IReadOnlyList<SecurityPostingSnapshot> postings)
    {
        // Fixed, deterministic processing order (Date, then Id): the caller does not guarantee any
        // order, and several steps (linked-remnant propagation, the control-balance walk) depend on
        // the order in which postings are visited.
        _postings = postings.OrderBy(p => p.Date).ThenBy(p => p.Id).ToList();
        _byId = _postings.ToDictionary(p => p.Id);
        _state = _postings.ToDictionary(p => p.Id, _ => new PostingState());
    }

    /// <summary>
    /// Applies the reversal rule to all postings of a single security and returns the effective,
    /// cleaned-up transaction basis together with eliminated-pair counts and remaining inconsistencies.
    /// </summary>
    /// <param name="postings">All postings of one security (any order).</param>
    /// <returns>The result.</returns>
    public static EffectiveSecurityTransactions Resolve(IReadOnlyList<SecurityPostingSnapshot> postings)
    {
        if (postings is null || postings.Count == 0)
        {
            return new EffectiveSecurityTransactions(
                Array.Empty<SecurityTransaction>(),
                new Dictionary<SecurityPostingSubType, int>(),
                Array.Empty<SecurityPostingInconsistency>());
        }

        return new SecurityReversalResolver(postings).ResolveCore();
    }

    private EffectiveSecurityTransactions ResolveCore()
    {
        EliminateConsistentPairs();
        ExcludeLinkedRemnants();

        var reversalPool = CollectUnlinkedReversalBuys();
        MatchReversalsToEarlierBuys(reversalPool);

        if (reversalPool.Any(r => r.RemainingOpenQuantity > 0m))
        {
            RunControlBalanceWithLaterRebooking(reversalPool);
        }

        CompleteGroups();

        var inconsistencies = BuildInconsistencies();
        var active = BuildActiveTransactions();

        return new EffectiveSecurityTransactions(active, _eliminatedPairCounts, inconsistencies);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Step 1: consistent pairs
    // ─────────────────────────────────────────────────────────────────────────

    private void EliminateConsistentPairs()
    {
        foreach (var original in _postings)
        {
            if (_state[original.Id].EliminatedAsPair) { continue; }
            if (original.ReversedByPostingId is not { } reversalId) { continue; }
            if (!_byId.TryGetValue(reversalId, out var reversal)) { continue; }
            if (reversal.ReversalForPostingId != original.Id) { continue; }
            if (_state[reversal.Id].EliminatedAsPair) { continue; }

            if (!IsConsistentPair(original, reversal)) { continue; }

            _state[original.Id].EliminatedAsPair = true;
            _state[reversal.Id].EliminatedAsPair = true;
            _eliminatedPairCounts[original.Type] = _eliminatedPairCounts.GetValueOrDefault(original.Type) + 1;
        }
    }

    private static bool IsConsistentPair(SecurityPostingSnapshot original, SecurityPostingSnapshot reversal)
    {
        if (original.Type != reversal.Type) { return false; }

        bool regular = reversal.Amount == -original.Amount && QuantitiesAreOpposite(original.Quantity, reversal.Quantity);
        if (regular) { return true; }

        return original.IsPreliminary
            && !reversal.IsPreliminary
            && original.Amount == 0m
            && reversal.Amount == 0m
            && reversal.Quantity is null;
    }

    private static bool QuantitiesAreOpposite(decimal? a, decimal? b)
    {
        if (a is null && b is null) { return true; }
        if (a is null || b is null) { return false; }
        return b == -a;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Step 2: linked remnants
    // ─────────────────────────────────────────────────────────────────────────

    private void ExcludeLinkedRemnants()
    {
        foreach (var p in _postings)
        {
            var pState = _state[p.Id];
            // Every marked, not-eliminated-as-pair posting is evaluated for its own reference, even
            // when it was already excluded as the target of another posting's reference: a chain
            // A→B, B→C must still exclude C through B's own reference, regardless of visiting order.
            if (pState.EliminatedAsPair) { continue; }

            // A posting can carry both reversal references at once (e.g. imported or backup-restored
            // data); each referenced counterpart must be excluded, not just the one picked by `??`.
            if (p.ReversedByPostingId is { } reversedById)
            {
                ExcludeByReference(p, reversedById, target => target.ReversalForPostingId == p.Id);
            }

            if (p.ReversalForPostingId is { } reversalForId)
            {
                ExcludeByReference(p, reversalForId, target => target.ReversedByPostingId == p.Id);
            }
        }
    }

    private void ExcludeByReference(SecurityPostingSnapshot p, Guid targetId, Func<SecurityPostingSnapshot, bool> linksBack)
    {
        var pState = _state[p.Id];

        if (!_byId.TryGetValue(targetId, out var target))
        {
            if (pState.ExcludedKind is null) { Exclude(p.Id, SecurityDataInconsistencyKind.CounterpartMissing); }
            return;
        }

        var targetState = _state[target.Id];
        if (targetState.EliminatedAsPair)
        {
            // The target is already eliminated as part of a different, consistent pair: it does
            // not reference p back, so this is a one-sided link, not a value mismatch.
            if (pState.ExcludedKind is null) { Exclude(p.Id, SecurityDataInconsistencyKind.CounterpartNotLinkedBack); }
            return;
        }

        var kind = linksBack(target) ? SecurityDataInconsistencyKind.CounterpartMismatch : SecurityDataInconsistencyKind.CounterpartNotLinkedBack;

        if (pState.ExcludedKind is null) { Exclude(p.Id, kind); }
        if (targetState.ExcludedKind is null)
        {
            Exclude(target.Id, kind);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Step 3: collect unlinked reversal buys
    // ─────────────────────────────────────────────────────────────────────────

    private List<ReversalBuy> CollectUnlinkedReversalBuys()
    {
        var pool = new List<ReversalBuy>();

        foreach (var p in _postings)
        {
            if (p.Type != SecurityPostingSubType.Buy) { continue; }
            if (!(p.Quantity < 0m)) { continue; }

            var pState = _state[p.Id];
            if (pState.EliminatedAsPair) { continue; }

            if (p.ReversalForPostingId is { } originalId && !_byId.ContainsKey(originalId))
            {
                pool.Add(new ReversalBuy(p, SecurityDataInconsistencyKind.CounterpartMissing, Math.Abs(p.Quantity!.Value)));
                continue;
            }

            if (pState.ExcludedKind is not null) { continue; }

            if (p.ReversedByPostingId is null && p.ReversalForPostingId is null)
            {
                Exclude(p.Id, SecurityDataInconsistencyKind.UnlinkedReversal);
                pool.Add(new ReversalBuy(p, SecurityDataInconsistencyKind.UnlinkedReversal, Math.Abs(p.Quantity!.Value)));
            }
        }

        // Already in (Date, Id) order: the pool is built by iterating `_postings`, which the
        // constructor sorts once and no step here reorders.
        return pool;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Step 4: match to a buy on or before the reversal date
    // ─────────────────────────────────────────────────────────────────────────

    private void MatchReversalsToEarlierBuys(List<ReversalBuy> pool)
    {
        foreach (var reversal in pool)
        {
            if (TryMatchReversal(reversal, reversal.RemainingOpenQuantity, laterThanReversalDate: false))
            {
                reversal.RemainingOpenQuantity = 0m;
            }
        }
    }

    private bool TryMatchReversal(ReversalBuy reversal, decimal neededQty, bool laterThanReversalDate)
    {
        if (neededQty <= 0m) { return false; }

        var reversalDate = reversal.Source.Date.Date;

        bool DateMatches(DateTime candidateDate) => laterThanReversalDate
            ? candidateDate.Date > reversalDate
            : candidateDate.Date <= reversalDate;

        var alreadyExcludedCandidates = _postings
            .Where(p => p.Type == SecurityPostingSubType.Buy
                        && p.Quantity == neededQty
                        && DateMatches(p.Date)
                        && _state[p.Id].ExcludedKind == SecurityDataInconsistencyKind.CounterpartMissing
                        && p.ReversedByPostingId.HasValue
                        && !_state[p.Id].ConsumedAsReversalCandidate)
            .ToList();

        var activeCandidates = _postings
            .Where(p => p.Type == SecurityPostingSubType.Buy
                        && p.Quantity == neededQty
                        && DateMatches(p.Date)
                        && _state[p.Id].IsActive
                        && _state[p.Id].TrimmedQuantity is null
                        && !_state[p.Id].ConsumedAsReversalCandidate)
            .ToList();

        var match = PickBestCandidate(alreadyExcludedCandidates, reversal.Source)
            ?? PickBestCandidate(activeCandidates, reversal.Source);

        if (match is null) { return false; }

        _state[match.Id].ConsumedAsReversalCandidate = true;
        if (_state[match.Id].ExcludedKind is null)
        {
            Exclude(match.Id, reversal.Kind);
        }

        return true;
    }

    private static SecurityPostingSnapshot? PickBestCandidate(List<SecurityPostingSnapshot> candidates, SecurityPostingSnapshot reversal)
    {
        if (candidates.Count == 0) { return null; }

        return candidates
            .OrderByDescending(c => c.Amount == -reversal.Amount)
            .ThenBy(c => Math.Abs((c.Date.Date - reversal.Date.Date).TotalDays))
            .ThenBy(c => c.Id)
            .First();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Steps 5 & 6: control balance walk with iterative later-buy rebooking
    // ─────────────────────────────────────────────────────────────────────────

    private void RunControlBalanceWithLaterRebooking(List<ReversalBuy> pool)
    {
        var openPool = pool.Where(r => r.RemainingOpenQuantity > 0m).ToList();
        if (openPool.Count == 0) { return; }

        while (true)
        {
            ResetControlBalanceTrims();
            foreach (var r in openPool) { r.RemainingOpenQuantity = Math.Abs(r.Source.Quantity!.Value); }

            RunControlBalanceWalk(openPool);

            // Already in (Date, Id) order, inherited from `openPool`'s own construction.
            var stillOpen = openPool
                .Where(r => r.RemainingOpenQuantity > 0m)
                .ToList();

            if (stillOpen.Count == 0) { break; }

            ReversalBuy? matchedReversal = null;
            foreach (var reversal in stillOpen)
            {
                if (TryMatchReversal(reversal, Math.Abs(reversal.Source.Quantity!.Value), laterThanReversalDate: true))
                {
                    matchedReversal = reversal;
                    break;
                }
            }

            if (matchedReversal is null) { break; }

            openPool.Remove(matchedReversal);
            if (openPool.Count == 0)
            {
                ResetControlBalanceTrims();
                break;
            }
        }
    }

    private void RunControlBalanceWalk(List<ReversalBuy> openPool)
    {
        // Order is irrelevant here: the result only feeds `postingsByDay` (re-sorted per day by
        // `BookDay`) and the distinct/sorted `days` list below.
        var activeBuysAndSells = _postings
            .Where(p => (p.Type == SecurityPostingSubType.Buy || p.Type == SecurityPostingSubType.Sell)
                        && _state[p.Id].IsActive)
            .ToList();

        // Already in (Date, Id) order, inherited from `openPool`.
        var sortedReversals = openPool;

        // Every calendar day with a posting must be checked, not only days with an active buy/sell:
        // a reversal's own date can fall on a day with no active posting at all, and the control
        // balance must still be evaluated there.
        var days = activeBuysAndSells.Select(p => p.Date.Date)
            .Concat(sortedReversals.Select(r => r.Source.Date.Date))
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        if (days.Count == 0) { return; }

        var postingsByDay = activeBuysAndSells.ToLookup(p => p.Date.Date);
        var ledger = new OpenLotLedger();

        // Running shortfall of sells that found no open lot at all (e.g. a sell dated before any
        // buy exists). The control balance is "active buys − |active sells|", which such a sell
        // still reduces even though the lot ledger below has nothing to consume: without tracking
        // this shortfall separately, the ledger's total would overstate the true open quantity and
        // the control balance would never trigger a removal.
        decimal oversoldShortfall = 0m;

        foreach (var day in days)
        {
            oversoldShortfall += BookDay(postingsByDay[day], ledger);

            decimal openReversalQty = SumOpenReversalQuantityThroughDay(sortedReversals, day);
            decimal fifoTotal = ledger.Total;
            // Active buys minus active sells, not the ledger's lot total, drives the control
            // balance, so an unmatched sell still lowers it even though it left no lot to trim.
            decimal openShares = fifoTotal - oversoldShortfall;
            decimal controlBalance = openShares - openReversalQty;
            if (controlBalance > 0m) { continue; }

            RemovePhantomShares(ledger, sortedReversals, openReversalQty);
        }
    }

    /// <summary>Books one calendar day's active buys (opening new lots) and sells (consuming open lots
    /// oldest-first) into <paramref name="ledger"/>.</summary>
    /// <param name="dayPostings">The day's active buy/sell postings, in booking order.</param>
    /// <param name="ledger">Open lot ledger to update.</param>
    /// <returns>The quantity of this day's sells that found no open lot at all.</returns>
    private static decimal BookDay(IEnumerable<SecurityPostingSnapshot> dayPostings, OpenLotLedger ledger)
    {
        decimal shortfall = 0m;

        foreach (var p in dayPostings.OrderBy(x => x.Type).ThenBy(x => x.Id))
        {
            if (p.Type == SecurityPostingSubType.Buy)
            {
                decimal qty = p.Quantity ?? 0m;
                if (qty <= 0m) { continue; }
                ledger.AddLot(p.Id, qty);
            }
            else
            {
                decimal toSell = Math.Abs(p.Quantity ?? 0m);
                shortfall += ledger.Consume(toSell);
            }
        }

        return shortfall;
    }

    private static decimal SumOpenReversalQuantityThroughDay(List<ReversalBuy> sortedReversals, DateTime day)
    {
        decimal openReversalQty = 0m;
        foreach (var reversal in sortedReversals)
        {
            if (reversal.Source.Date.Date > day) { break; }
            openReversalQty += reversal.RemainingOpenQuantity;
        }

        return openReversalQty;
    }

    /// <summary>Removes phantom open lot units (newest-first) once the control balance is no longer
    /// positive, charging each removal against the open reversal quantity and trimming or excluding the
    /// affected postings.</summary>
    /// <param name="ledger">Open lot ledger to remove units from.</param>
    /// <param name="sortedReversals">Open reversals, charged oldest-first as lots are removed.</param>
    /// <param name="openReversalQty">Current total open reversal quantity.</param>
    private void RemovePhantomShares(OpenLotLedger ledger, List<ReversalBuy> sortedReversals, decimal openReversalQty)
    {
        // The open reversal quantity is the only upper bound on how many open lot units to remove;
        // bounding by openShares as well left too few units removed when a sell had already exceeded
        // the open lots.
        decimal toRemove = Math.Min(ledger.Total, openReversalQty);

        ledger.RemoveNewest(toRemove, (lotId, removeFromLot) =>
        {
            var kind = ChargeReversal(sortedReversals, removeFromLot);
            ApplyTrim(lotId, removeFromLot, ledger.WasSoldFrom(lotId), kind);
        });
    }

    private static SecurityDataInconsistencyKind ChargeReversal(List<ReversalBuy> sortedReversals, decimal amount)
    {
        SecurityDataInconsistencyKind? firstKind = null;

        foreach (var reversal in sortedReversals)
        {
            if (amount <= 0m) { break; }
            if (reversal.RemainingOpenQuantity <= 0m) { continue; }

            firstKind ??= reversal.Kind;
            decimal consume = Math.Min(reversal.RemainingOpenQuantity, amount);
            reversal.RemainingOpenQuantity -= consume;
            amount -= consume;
        }

        return firstKind ?? SecurityDataInconsistencyKind.UnlinkedReversal;
    }

    private void ApplyTrim(Guid lotId, decimal removedQuantity, bool everSoldFrom, SecurityDataInconsistencyKind kind)
    {
        var posting = _byId[lotId];
        var pState = _state[lotId];

        decimal originalQty = posting.Quantity!.Value;
        decimal alreadyRemoved = originalQty - (pState.TrimmedQuantity ?? originalQty);
        decimal totalRemoved = alreadyRemoved + removedQuantity;
        decimal remainingQty = originalQty - totalRemoved;

        bool nothingSoldAndNothingRemains = !everSoldFrom && remainingQty <= 0m;

        if (nothingSoldAndNothingRemains)
        {
            pState.ExcludedKind = kind;
            pState.ExcludedByControlBalance = true;
            pState.TrimmedQuantity = null;
            pState.TrimmedAmount = null;
            pState.TrimKind = null;
            return;
        }

        pState.TrimmedQuantity = remainingQty;
        pState.TrimmedAmount = posting.Amount * remainingQty / originalQty;
        pState.TrimKind = kind;
    }

    private void ResetControlBalanceTrims()
    {
        foreach (var p in _postings)
        {
            var s = _state[p.Id];
            if (s.ExcludedByControlBalance)
            {
                s.ExcludedKind = null;
                s.ExcludedByControlBalance = false;
            }

            s.TrimmedQuantity = null;
            s.TrimmedAmount = null;
            s.TrimKind = null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Step 7: group completeness
    // ─────────────────────────────────────────────────────────────────────────

    private void CompleteGroups()
    {
        var groups = _postings.Where(p => p.GroupId != Guid.Empty).GroupBy(p => p.GroupId);

        foreach (var group in groups)
        {
            var mainPostings = group
                .Where(p => p.Type is SecurityPostingSubType.Buy or SecurityPostingSubType.Sell or SecurityPostingSubType.Dividend)
                .ToList();

            if (mainPostings.Count == 0) { continue; }
            if (mainPostings.Any(p => _state[p.Id].IsActive)) { continue; }

            foreach (var p in group.Where(p => p.Type is SecurityPostingSubType.Fee or SecurityPostingSubType.Tax))
            {
                var s = _state[p.Id];
                if (s.EliminatedAsPair || s.ExcludedKind is not null) { continue; }
                s.ExcludedKind = SecurityDataInconsistencyKind.GroupPartiallyReversed;
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Result assembly
    // ─────────────────────────────────────────────────────────────────────────

    private List<SecurityPostingInconsistency> BuildInconsistencies()
    {
        var result = new List<SecurityPostingInconsistency>();

        foreach (var p in _postings)
        {
            var s = _state[p.Id];
            if (s.EliminatedAsPair) { continue; }

            if (s.ExcludedKind is { } excludedKind)
            {
                result.Add(new SecurityPostingInconsistency(p.Id, p.Type, p.Date, excludedKind));
            }
            else if (s.TrimKind is { } trimKind && s.TrimmedQuantity is not null)
            {
                result.Add(new SecurityPostingInconsistency(p.Id, p.Type, p.Date, trimKind));
            }
        }

        return result;
    }

    private List<SecurityTransaction> BuildActiveTransactions()
    {
        var result = new List<SecurityTransaction>();

        foreach (var p in _postings)
        {
            var s = _state[p.Id];
            if (s.EliminatedAsPair || s.ExcludedKind is not null) { continue; }

            decimal? quantity = s.TrimmedQuantity ?? p.Quantity;
            decimal amount = s.TrimmedAmount ?? p.Amount;

            result.Add(new SecurityTransaction(p.Id, p.Date, p.Type, amount, quantity, p.GroupId));
        }

        return result.OrderBy(t => t.Date).ThenBy(t => t.Id).ToList();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Internal working types
    // ─────────────────────────────────────────────────────────────────────────

    private void Exclude(Guid id, SecurityDataInconsistencyKind kind) => _state[id].ExcludedKind = kind;

    private sealed class PostingState
    {
        public bool EliminatedAsPair { get; set; }

        public SecurityDataInconsistencyKind? ExcludedKind { get; set; }

        public bool ExcludedByControlBalance { get; set; }

        public decimal? TrimmedQuantity { get; set; }

        public decimal? TrimmedAmount { get; set; }

        public SecurityDataInconsistencyKind? TrimKind { get; set; }

        public bool ConsumedAsReversalCandidate { get; set; }

        public bool IsActive => !EliminatedAsPair && ExcludedKind is null;
    }

    private sealed class ReversalBuy(SecurityPostingSnapshot source, SecurityDataInconsistencyKind kind, decimal remainingOpenQuantity)
    {
        public SecurityPostingSnapshot Source { get; } = source;

        public SecurityDataInconsistencyKind Kind { get; } = kind;

        public decimal RemainingOpenQuantity { get; set; } = remainingOpenQuantity;
    }

    /// <summary>
    /// Tracks open buy lots in booking order for the control-balance walk (steps 5/6): which lots are
    /// still open, how much of each remains, and whether a lot was ever sold from at all (distinct from
    /// having zero remaining quantity, since a lot can be fully removed as a phantom without ever having
    /// been sold from).
    /// </summary>
    private sealed class OpenLotLedger
    {
        private readonly List<Guid> _order = [];
        private readonly Dictionary<Guid, decimal> _remaining = [];
        private readonly HashSet<Guid> _everSoldFrom = [];

        /// <summary>Total remaining quantity across all open lots.</summary>
        /// <value>Sum of the remaining quantities of every open lot.</value>
        public decimal Total => _remaining.Values.Sum();

        /// <summary>Opens a new lot of <paramref name="quantity"/> units, booked after every lot already present.</summary>
        /// <param name="lotId">Id of the buy posting the lot belongs to.</param>
        /// <param name="quantity">Opening quantity of the lot.</param>
        public void AddLot(Guid lotId, decimal quantity)
        {
            _order.Add(lotId);
            _remaining[lotId] = quantity;
        }

        /// <summary>Consumes <paramref name="quantity"/> from the oldest open lots first (FIFO).</summary>
        /// <param name="quantity">Quantity to sell.</param>
        /// <returns>The portion of <paramref name="quantity"/> that no open lot could cover.</returns>
        public decimal Consume(decimal quantity)
        {
            foreach (var lotId in _order)
            {
                if (quantity <= 0m) { break; }
                if (!_remaining.TryGetValue(lotId, out var rem) || rem <= 0m) { continue; }

                decimal consume = Math.Min(rem, quantity);
                _remaining[lotId] = rem - consume;
                quantity -= consume;
                if (consume > 0m) { _everSoldFrom.Add(lotId); }
            }

            return quantity;
        }

        /// <summary>Whether <paramref name="lotId"/> was ever consumed from by <see cref="Consume"/>.</summary>
        /// <param name="lotId">Id of the lot to check.</param>
        /// <returns><c>true</c> if the lot was ever sold from.</returns>
        public bool WasSoldFrom(Guid lotId) => _everSoldFrom.Contains(lotId);

        /// <summary>Removes up to <paramref name="amount"/> units from the newest open lots first, invoking
        /// <paramref name="onRemove"/> with each affected lot's id and the quantity removed from it, before
        /// that quantity is deducted from the lot's remaining balance.</summary>
        /// <param name="amount">Total quantity to remove.</param>
        /// <param name="onRemove">Callback invoked per affected lot, before its balance is updated.</param>
        public void RemoveNewest(decimal amount, Action<Guid, decimal> onRemove)
        {
            for (int i = _order.Count - 1; i >= 0 && amount > 0m; i--)
            {
                var lotId = _order[i];
                if (!_remaining.TryGetValue(lotId, out var rem) || rem <= 0m) { continue; }

                decimal removeFromLot = Math.Min(rem, amount);
                onRemove(lotId, removeFromLot);

                _remaining[lotId] = rem - removeFromLot;
                amount -= removeFromLot;
            }
        }
    }
}
