namespace FinanceManager.Domain.Postings;

/// <summary>
/// Calendar period enumeration of the reconciliation contract: every calendar period
/// overlapping the inclusive day range is emitted exactly once, edge periods clipped to the
/// range. Interior periods are calendar-aligned (first-of-month/January-first/the day itself).
/// </summary>
public static class PostingCalendarPeriods
{
    /// <summary>
    /// Enumerates the clipped calendar periods of the inclusive day range <paramref name="from"/>–<paramref name="to"/>.
    /// </summary>
    /// <param name="from">Inclusive first calendar day.</param>
    /// <param name="to">Inclusive last calendar day; when before <paramref name="from"/> the sequence is empty.</param>
    /// <param name="interval">Calendar interval.</param>
    /// <returns>Sequence of (start, end) inclusive day pairs in chronological order.</returns>
    public static IEnumerable<(DateTime Start, DateTime End)> Enumerate(DateTime from, DateTime to, PostingAggregationInterval interval)
    {
        var current = from.Date;
        var last = to.Date;
        while (current <= last)
        {
            var calendarEnd = interval switch
            {
                PostingAggregationInterval.Day => current,
                PostingAggregationInterval.Year => new DateTime(current.Year, 12, 31),
                _ => new DateTime(current.Year, current.Month, DateTime.DaysInMonth(current.Year, current.Month)),
            };
            var end = calendarEnd < last ? calendarEnd : last;
            yield return (current, end);
            current = end.AddDays(1);
        }
    }
}
