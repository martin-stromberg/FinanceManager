using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Shared.Dtos.Accounts;

namespace FinanceManager.Infrastructure.Accounts;

/// <summary>
/// Shared exact three-level comparison used by both the one-time reconciliation and the integrity
/// monitor. Compares raw bank postings (the canonical truth, reversal signs already inverted in the
/// stored amounts) against the account-related posting aggregate rows and the carried-forward
/// balance. Exact decimal equality per account × <see cref="AggregateDateKind"/> ×
/// <see cref="AggregatePeriod"/> × period start; no tolerance. The valuta fallback
/// (<see cref="DateTime.MinValue"/> falls back to the booking date) follows the upsert semantics.
/// </summary>
internal static class AccountIntegrityComparer
{
    /// <summary>
    /// Minimal posting projection required for the comparison.
    /// </summary>
    /// <param name="BookingDate">Booking date of the posting.</param>
    /// <param name="ValutaDate">Valuta date of the posting; <see cref="DateTime.MinValue"/> falls back to the booking date.</param>
    /// <param name="Amount">Signed amount; reversal postings already carry the negated amount.</param>
    /// <value>Minimale Buchungsprojektion für den Integritätsvergleich.</value>
    internal readonly record struct PostingRow(DateTime BookingDate, DateTime ValutaDate, decimal Amount);

    /// <summary>
    /// Minimal aggregate row projection required for the comparison.
    /// </summary>
    /// <param name="DateKind">Date kind of the aggregate row.</param>
    /// <param name="Period">Period granularity.</param>
    /// <param name="PeriodStart">Period start.</param>
    /// <param name="Amount">Stored aggregate amount.</param>
    /// <param name="RowId">Identifier of the aggregate row.</param>
    /// <value>Minimale Aggregatprojektion für den Integritätsvergleich.</value>
    internal readonly record struct AggregateRow(AggregateDateKind DateKind, AggregatePeriod Period, DateTime PeriodStart, decimal Amount, Guid RowId);

    /// <summary>
    /// One detected aggregate deviation.
    /// </summary>
    /// <param name="DateKind">Date kind of the diverging period.</param>
    /// <param name="Period">Period granularity.</param>
    /// <param name="PeriodStart">Period start.</param>
    /// <param name="Kind">Kind of the deviation.</param>
    /// <param name="PreviousAmount">Stored amount; null when the row is missing.</param>
    /// <param name="NewAmount">Correct amount computed from the postings; zero for surplus rows.</param>
    /// <param name="RowId">Identifier of the existing row, if any.</param>
    /// <value>Beschreibung einer erkannten Aggregatabweichung.</value>
    internal readonly record struct Deviation(
        AggregateDateKind DateKind,
        AggregatePeriod Period,
        DateTime PeriodStart,
        AggregateDeviationKind Kind,
        decimal? PreviousAmount,
        decimal NewAmount,
        Guid? RowId);

    private static readonly AggregatePeriod[] _periods =
    {
        AggregatePeriod.Month, AggregatePeriod.Quarter, AggregatePeriod.HalfYear, AggregatePeriod.Year
    };

    /// <summary>
    /// Computes the target balance of an account as the plain sum of its bank posting amounts.
    /// </summary>
    /// <param name="postings">Bank postings of the account.</param>
    /// <returns>The canonical target balance.</returns>
    internal static decimal ComputeTargetBalance(IReadOnlyList<PostingRow> postings)
    {
        decimal sum = 0m;
        foreach (var posting in postings)
        {
            sum += posting.Amount;
        }
        return sum;
    }

    /// <summary>
    /// Compares the expected period sums derived from the postings with the stored aggregate rows.
    /// Rows with a zero amount and no posting are no deviation, because they arise regularly from
    /// posting and reversal. Perpendicular errors are not netted: every period is compared exactly.
    /// </summary>
    /// <param name="postings">Bank postings of the account.</param>
    /// <param name="aggregates">Stored bank aggregate rows of the account.</param>
    /// <returns>All detected deviations, ordered deterministically.</returns>
    internal static IReadOnlyList<Deviation> CompareAggregates(
        IReadOnlyList<PostingRow> postings,
        IReadOnlyList<AggregateRow> aggregates)
    {
        var expected = new Dictionary<(AggregateDateKind, AggregatePeriod, DateTime), decimal>();
        foreach (var posting in postings)
        {
            var valuta = posting.ValutaDate == DateTime.MinValue ? posting.BookingDate : posting.ValutaDate;
            foreach (var period in _periods)
            {
                var bookingStart = PostingAggregateService.GetPeriodStart(posting.BookingDate, period);
                var valutaStart = PostingAggregateService.GetPeriodStart(valuta, period);
                Add(expected, (AggregateDateKind.Booking, period, bookingStart), posting.Amount);
                Add(expected, (AggregateDateKind.Valuta, period, valutaStart), posting.Amount);
            }
        }

        // zero sums are never written by the rebuild and therefore not expected
        var expectedNonZero = new Dictionary<(AggregateDateKind, AggregatePeriod, DateTime), decimal>();
        foreach (var kv in expected)
        {
            if (kv.Value != 0m)
            {
                expectedNonZero[kv.Key] = kv.Value;
            }
        }

        var deviations = new List<Deviation>();
        var matchedKeys = new HashSet<(AggregateDateKind, AggregatePeriod, DateTime)>();

        foreach (var row in aggregates)
        {
            var key = (row.DateKind, row.Period, row.PeriodStart);
            if (expectedNonZero.TryGetValue(key, out var expectedAmount))
            {
                matchedKeys.Add(key);
                if (row.Amount != expectedAmount)
                {
                    deviations.Add(new Deviation(row.DateKind, row.Period, row.PeriodStart,
                        AggregateDeviationKind.WrongAmount, row.Amount, expectedAmount, row.RowId));
                }
            }
            else
            {
                matchedKeys.Add(key);
                if (row.Amount != 0m)
                {
                    deviations.Add(new Deviation(row.DateKind, row.Period, row.PeriodStart,
                        AggregateDeviationKind.Surplus, row.Amount, 0m, row.RowId));
                }
            }
        }

        foreach (var kv in expectedNonZero)
        {
            if (!matchedKeys.Contains(kv.Key))
            {
                deviations.Add(new Deviation(kv.Key.Item1, kv.Key.Item2, kv.Key.Item3,
                    AggregateDeviationKind.Missing, null, kv.Value, null));
            }
        }

        return deviations
            .OrderBy(d => d.DateKind)
            .ThenBy(d => d.Period)
            .ThenBy(d => d.PeriodStart)
            .ToList();
    }

    private static void Add(
        Dictionary<(AggregateDateKind, AggregatePeriod, DateTime), decimal> map,
        (AggregateDateKind, AggregatePeriod, DateTime) key,
        decimal amount)
    {
        map.TryGetValue(key, out var current);
        map[key] = current + amount;
    }
}
