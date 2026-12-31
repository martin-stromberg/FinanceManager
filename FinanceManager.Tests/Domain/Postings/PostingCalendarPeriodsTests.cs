using FinanceManager.Domain.Postings;
using Xunit;

namespace FinanceManager.Tests.Postings;

/// <summary>
/// Guards the calendar period enumeration of the reconciliation contract: every calendar period
/// overlapping the inclusive day range is emitted exactly once — empty periods included —
/// edge periods clipped to the range, interior periods calendar-aligned.
/// </summary>
public sealed class PostingCalendarPeriodsTests
{
    /// <summary>
    /// Full calendar months are emitted unclipped.
    /// </summary>
    [Fact]
    public void Enumerate_ShouldEmitFullMonths_WhenRangeAligned()
    {
        var periods = PostingCalendarPeriods.Enumerate(new DateTime(2025, 1, 1), new DateTime(2025, 3, 31), PostingAggregationInterval.Month).ToList();
        Assert.Equal(3, periods.Count);
        Assert.Equal((new DateTime(2025, 1, 1), new DateTime(2025, 1, 31)), periods[0]);
        Assert.Equal((new DateTime(2025, 2, 1), new DateTime(2025, 2, 28)), periods[1]);
        Assert.Equal((new DateTime(2025, 3, 1), new DateTime(2025, 3, 31)), periods[2]);
    }

    /// <summary>
    /// Edge periods are clipped to the range while interior periods stay calendar-aligned;
    /// the periods tile the range without gaps or overlaps.
    /// </summary>
    [Fact]
    public void Enumerate_ShouldClipEdges_WhenRangeUnaligned()
    {
        var periods = PostingCalendarPeriods.Enumerate(new DateTime(2025, 1, 15), new DateTime(2025, 3, 10), PostingAggregationInterval.Month).ToList();
        Assert.Equal(3, periods.Count);
        Assert.Equal((new DateTime(2025, 1, 15), new DateTime(2025, 1, 31)), periods[0]);
        Assert.Equal((new DateTime(2025, 2, 1), new DateTime(2025, 2, 28)), periods[1]);
        Assert.Equal((new DateTime(2025, 3, 1), new DateTime(2025, 3, 10)), periods[2]);

        // tiling invariant: each period starts the day after the previous end
        for (var i = 1; i < periods.Count; i++)
        {
            Assert.Equal(periods[i - 1].End.AddDays(1), periods[i].Start);
        }
    }

    /// <summary>
    /// Leap-year February closes on the 29th.
    /// </summary>
    [Fact]
    public void Enumerate_ShouldCloseFebruary29_WhenLeapYear()
    {
        var periods = PostingCalendarPeriods.Enumerate(new DateTime(2024, 2, 1), new DateTime(2024, 2, 29), PostingAggregationInterval.Month).ToList();
        Assert.Single(periods);
        Assert.Equal(new DateTime(2024, 2, 29), periods[0].End);
    }

    /// <summary>
    /// The year interval tiles calendar years with clipped edges.
    /// </summary>
    [Fact]
    public void Enumerate_ShouldEmitYears_WhenYearInterval()
    {
        var periods = PostingCalendarPeriods.Enumerate(new DateTime(2024, 6, 15), new DateTime(2026, 3, 1), PostingAggregationInterval.Year).ToList();
        Assert.Equal(3, periods.Count);
        Assert.Equal((new DateTime(2024, 6, 15), new DateTime(2024, 12, 31)), periods[0]);
        Assert.Equal((new DateTime(2025, 1, 1), new DateTime(2025, 12, 31)), periods[1]);
        Assert.Equal((new DateTime(2026, 1, 1), new DateTime(2026, 3, 1)), periods[2]);
    }

    /// <summary>
    /// The day interval emits one period per calendar day of the range.
    /// </summary>
    [Fact]
    public void Enumerate_ShouldEmitDays_WhenDayInterval()
    {
        var periods = PostingCalendarPeriods.Enumerate(new DateTime(2025, 1, 30), new DateTime(2025, 2, 1), PostingAggregationInterval.Day).ToList();
        Assert.Equal(3, periods.Count);
        Assert.Equal((new DateTime(2025, 1, 30), new DateTime(2025, 1, 30)), periods[0]);
        Assert.Equal((new DateTime(2025, 2, 1), new DateTime(2025, 2, 1)), periods[2]);
    }

    /// <summary>
    /// An inverted range yields no periods at all.
    /// </summary>
    [Fact]
    public void Enumerate_ShouldYieldEmpty_WhenToBeforeFrom()
    {
        var periods = PostingCalendarPeriods.Enumerate(new DateTime(2025, 2, 1), new DateTime(2025, 1, 1), PostingAggregationInterval.Month).ToList();
        Assert.Empty(periods);
    }

    /// <summary>
    /// Time components of the input are irrelevant — the enumeration works on calendar days.
    /// </summary>
    [Fact]
    public void Enumerate_ShouldIgnoreTimeComponents()
    {
        var periods = PostingCalendarPeriods.Enumerate(new DateTime(2025, 1, 1, 23, 59, 0), new DateTime(2025, 1, 31, 0, 1, 0), PostingAggregationInterval.Month).ToList();
        Assert.Single(periods);
        Assert.Equal(new DateTime(2025, 1, 1), periods[0].Start);
        Assert.Equal(new DateTime(2025, 1, 31), periods[0].End);
    }
}
