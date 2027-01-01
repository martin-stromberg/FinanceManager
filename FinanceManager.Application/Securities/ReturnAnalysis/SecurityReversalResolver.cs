using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Application.Securities.ReturnAnalysis;

/// <summary>
/// Resolves the effective posting list for a single security by applying the canonical
/// reversal/filter semantics (Issue #740/#734) to the raw posting records:
/// <list type="number">
///   <item>Complete, mutually linked original↔reversal pairs are eliminated together, including anomalous pairs.</item>
///   <item>A pre-booking (amount 0) consistently reversed by a non-preliminary, amount-0,
///   quantity-null replacement is eliminated without a data-quality finding.</item>
///   <item>Fees/taxes of a fully reversed buy/sell/dividend group are inactive and are diagnosed.</item>
///   <item>Every non-pair posting that participates in a reversal reference remains active and is
///   diagnosed with exactly one of the linked inconsistency kinds, subject to the fee/tax group rule.</item>
///   <item>Negative buys without any reversal reference are treated as unlinked reversals but remain
///   active without positional trimming.</item>
/// </list>
/// Diagnostics are returned per posting; downstream report code aggregates them per security, kind and effectiveness.
/// </summary>
public sealed class SecurityReversalResolver
{
    private enum ReversalReferenceKind
    {
        ReversedBy,
        ReversalFor
    }

    private readonly struct ReversalReference(
        Guid sourceId,
        Guid targetId,
        ReversalReferenceKind sourceField)
    {
        public Guid SourceId { get; } = sourceId;
        public Guid TargetId { get; } = targetId;
        public ReversalReferenceKind SourceField { get; } = sourceField;
    }

    private sealed class PostingState
    {
        public bool IsEliminatedAsPair { get; set; }
        public bool IsInactiveByGroupRule { get; set; }
        public SecurityDataInconsistencyKind? InconsistencyKind { get; set; }
    }

    private readonly List<SecurityPostingSnapshot> _postings;
    private readonly Dictionary<Guid, SecurityPostingSnapshot> _byId;
    private readonly Dictionary<Guid, PostingState> _states;
    private readonly Dictionary<SecurityPostingSubType, int> _eliminatedPairCounts = new();
    private readonly Dictionary<Guid, HashSet<Guid>> _linkedCounterparties;
    private readonly Dictionary<Guid, List<ReversalReference>> _incidentReferences;

    /// <summary>
    /// Creates a resolver for the supplied postings. All subsequent calculations are deterministic:
    /// postings are processed in booking-date, sub-type and id order.
    /// </summary>
    /// <param name="postings">The raw postings for the security (all types included).</param>
    private SecurityReversalResolver(IReadOnlyList<SecurityPostingSnapshot> postings)
    {
        _postings = postings
            .OrderBy(p => p.Date)
            .ThenBy(p => p.Type)
            .ThenBy(p => p.Id)
            .ToList();

        _byId = _postings.ToDictionary(p => p.Id);
        _states = _postings.ToDictionary(p => p.Id, _ => new PostingState());

        var graph = BuildReferenceGraph(_postings, _byId);
        _linkedCounterparties = graph.Counterparties;
        _incidentReferences = graph.IncidentReferences;

        EliminateCompletePairs();
        MarkLinkedInconsistencies();
        ApplyGroupInactivityRule();
    }


    /// <summary>
    /// Applies the canonical reversal rule to all postings of a single security and returns the
    /// effective transaction basis together with eliminated-pair counts and data-quality diagnostics.
    /// </summary>
    /// <param name="postings">All postings of one security, in any order.</param>
    /// <returns>The resolution result; empty when there are no postings.</returns>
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

    private static (
        Dictionary<Guid, HashSet<Guid>> Counterparties,
        Dictionary<Guid, List<ReversalReference>> IncidentReferences) BuildReferenceGraph(
        IReadOnlyList<SecurityPostingSnapshot> postings,
        IReadOnlyDictionary<Guid, SecurityPostingSnapshot> postingsById)
    {
        var references = new List<ReversalReference>();
        var counterparties = postings.ToDictionary(p => p.Id, _ => new HashSet<Guid>());

        void AddReference(SecurityPostingSnapshot posting, Guid targetId, ReversalReferenceKind sourceField)
        {
            references.Add(new ReversalReference(posting.Id, targetId, sourceField));
            counterparties[posting.Id].Add(targetId);
            if (postingsById.ContainsKey(targetId))
            {
                counterparties[targetId].Add(posting.Id);
            }
        }

        foreach (var posting in postings)
        {
            if (posting.ReversedByPostingId is { } reversedById)
            {
                AddReference(posting, reversedById, ReversalReferenceKind.ReversedBy);
            }

            if (posting.ReversalForPostingId is { } reversalForId)
            {
                AddReference(posting, reversalForId, ReversalReferenceKind.ReversalFor);
            }
        }

        var incidentReferences = postings.ToDictionary(p => p.Id, _ => new List<ReversalReference>());
        foreach (var reference in references)
        {
            incidentReferences[reference.SourceId].Add(reference);
            if (postingsById.ContainsKey(reference.TargetId))
            {
                incidentReferences[reference.TargetId].Add(reference);
            }
        }

        return (counterparties, incidentReferences);
    }

    /// <summary>
    /// Eliminates only isolated, mutually linked pairs. Value consistency determines solely whether an
    /// additional anomaly is diagnosed; it is never an elimination criterion. A pair is isolated when
    /// neither side has any additional reversal reference or linked counterparty. This deliberately
    /// prevents transitive resolution or cancellation inside reversal clusters: every non-pair posting
    /// remains active and receives a data-quality diagnosis instead.
    /// </summary>
    private void EliminateCompletePairs()
    {
        foreach (var original in _postings)
        {
            if (_states[original.Id].IsEliminatedAsPair || original.ReversedByPostingId is not { } reversalId)
            {
                continue;
            }

            if (!_byId.TryGetValue(reversalId, out var reversal) || _states[reversalId].IsEliminatedAsPair)
            {
                continue;
            }

            if (!IsIsolatedCompletePair(original, reversal))
            {
                continue;
            }

            var isConsistent = IsConsistentPair(original, reversal);
            _states[original.Id].IsEliminatedAsPair = true;
            _states[reversal.Id].IsEliminatedAsPair = true;
            _eliminatedPairCounts[original.Type] = _eliminatedPairCounts.TryGetValue(original.Type, out var count) ? count + 1 : 1;

            if (!isConsistent)
            {
                _states[original.Id].InconsistencyKind = SecurityDataInconsistencyKind.CounterpartMismatch;
                _states[reversal.Id].InconsistencyKind = SecurityDataInconsistencyKind.CounterpartMismatch;
            }
        }
    }

    private bool IsIsolatedCompletePair(SecurityPostingSnapshot original, SecurityPostingSnapshot reversal)
    {
        // Additional references make the shape ambiguous. They are diagnosed rather than resolved
        // transitively, regardless of whether their target still exists.
        return original.ReversalForPostingId is null
            && reversal.ReversedByPostingId is null
            && reversal.ReversalForPostingId == original.Id
            && IsOnlyCounterparty(original.Id, reversal.Id)
            && IsOnlyCounterparty(reversal.Id, original.Id);
    }

    private bool IsOnlyCounterparty(Guid postingId, Guid expectedCounterpartyId)
    {
        var counterparties = _linkedCounterparties[postingId];
        return counterparties.Count == 1 && counterparties.Contains(expectedCounterpartyId);
    }

    /// <summary>
    /// A pair is value-consistent when its amounts are opposite (or the pre-booking special case applies),
    /// its quantities are opposite (or both quantity-less) and both postings use the same sub-type.
    /// </summary>
    /// <param name="original">The original posting snapshot of the candidate pair.</param>
    /// <param name="reversal">The reversal posting snapshot of the candidate pair.</param>
    /// <returns><see langword="true"/> when the two postings form a value-consistent reversal pair; otherwise <see langword="false"/>.</returns>
    private static bool IsConsistentPair(SecurityPostingSnapshot original, SecurityPostingSnapshot reversal)
    {
        var isPreliminaryPair = original.IsPreliminary
            && !reversal.IsPreliminary
            && original.Amount == 0m
            && reversal.Amount == 0m
            && reversal.Quantity is null;

        var amountsMatch = original.Amount == -reversal.Amount;
        var quantitiesMatch = QuantitiesAreOpposite(original.Quantity, reversal.Quantity);

        return original.Type == reversal.Type && (isPreliminaryPair || (amountsMatch && quantitiesMatch));
    }

    private static bool QuantitiesAreOpposite(decimal? quantity, decimal? reversalQuantity)
    {
        return quantity is null && reversalQuantity is null
            || quantity is not null && reversalQuantity is not null && quantity.Value == -reversalQuantity.Value;
    }

    /// <summary>
    /// Marks every active posting incident to a reversal reference with a linked inconsistency kind.
    /// Diagnosis never removes such a posting from the effective basis. Postings without references are
    /// not scanned for heuristic counterparties, apart from the explicitly specified negative-buy case.
    /// </summary>
    private void MarkLinkedInconsistencies()
    {
        foreach (var posting in _postings)
        {
            var state = _states[posting.Id];
            if (state.IsEliminatedAsPair)
            {
                continue;
            }

            var incidentReferences = _incidentReferences[posting.Id];
            if (incidentReferences.Count == 0)
            {
                if (posting.Type == SecurityPostingSubType.Buy && posting.Quantity < 0m)
                {
                    state.InconsistencyKind = SecurityDataInconsistencyKind.UnlinkedReversal;
                }

                continue;
            }

            var hasMissingCounterpart = incidentReferences.Any(reference =>
                reference.SourceId == posting.Id && !_byId.ContainsKey(reference.TargetId));

            var hasNonReciprocalReference = incidentReferences.Any(reference => !HasCorrectBackReference(reference));

            state.InconsistencyKind = hasMissingCounterpart
                ? SecurityDataInconsistencyKind.CounterpartMissing
                : hasNonReciprocalReference
                    ? SecurityDataInconsistencyKind.CounterpartNotLinkedBack
                    : SecurityDataInconsistencyKind.CounterpartMismatch;
        }
    }

    private bool HasCorrectBackReference(ReversalReference reference)
    {
        if (!_byId.TryGetValue(reference.TargetId, out var target))
        {
            return false;
        }

        return reference.SourceField switch
        {
            ReversalReferenceKind.ReversedBy => target.ReversalForPostingId == reference.SourceId,
            ReversalReferenceKind.ReversalFor => target.ReversedByPostingId == reference.SourceId,
            _ => false
        };
    }

    /// <summary>
    /// Applies the group rule independently of posting order: when every buy/sell/dividend posting of a
    /// group was eliminated as part of a reversal pair, every otherwise active fee/tax in that group is
    /// inactive and diagnosed as <see cref="SecurityDataInconsistencyKind.GroupPartiallyReversed"/>.
    /// </summary>
    private void ApplyGroupInactivityRule()
    {
        foreach (var group in _postings.Where(p => p.GroupId != Guid.Empty).GroupBy(p => p.GroupId))
        {
            var mainTypes = group
                .Where(p => p.Type is SecurityPostingSubType.Buy or SecurityPostingSubType.Sell or SecurityPostingSubType.Dividend)
                .ToList();

            if (mainTypes.Count == 0 || !mainTypes.All(p => _states[p.Id].IsEliminatedAsPair))
            {
                continue;
            }

            foreach (var posting in group.Where(p => p.Type is SecurityPostingSubType.Fee or SecurityPostingSubType.Tax))
            {
                var state = _states[posting.Id];
                if (state.IsEliminatedAsPair)
                {
                    continue;
                }

                state.IsInactiveByGroupRule = true;
                state.InconsistencyKind = SecurityDataInconsistencyKind.GroupPartiallyReversed;
            }
        }
    }

    /// <summary>
    /// Builds the immutable resolution result used by all downstream calculation chains.
    /// </summary>
    /// <returns>Active transactions plus deterministic diagnostics and the successful pair counts.</returns>
    private EffectiveSecurityTransactions ResolveCore()
    {
        var activeTransactions = new List<SecurityTransaction>();
        foreach (var posting in _postings)
        {
            var state = _states[posting.Id];
            if (state.IsEliminatedAsPair || state.IsInactiveByGroupRule)
            {
                continue;
            }

            // The original quantity and amount are preserved verbatim. There is deliberately no
            // sign normalisation and no positional trimming: inconsistent or unlinked reversals stay
            // visible in the calculation instead of being silently corrected.
            activeTransactions.Add(new SecurityTransaction(
                posting.Id,
                posting.Date,
                posting.Type,
                posting.Amount,
                posting.Quantity,
                posting.GroupId));
        }

        return new EffectiveSecurityTransactions(
            activeTransactions,
            new Dictionary<SecurityPostingSubType, int>(_eliminatedPairCounts),
            BuildInconsistencies());
    }

    private List<SecurityPostingInconsistency> BuildInconsistencies()
    {
        return _postings
            .Select(posting => (Posting: posting, State: _states[posting.Id]))
            .Where(item => item.State.InconsistencyKind.HasValue)
            .Select(item => new SecurityPostingInconsistency(
                item.Posting.Id,
                item.Posting.Type,
                item.Posting.Date,
                item.State.InconsistencyKind!.Value,
                RemainsEffective: !item.State.IsEliminatedAsPair && !item.State.IsInactiveByGroupRule))
            .ToList();
    }
}
