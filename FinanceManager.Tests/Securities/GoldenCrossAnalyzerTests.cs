using FinanceManager.Application.Securities.GoldenCross;
using FinanceManager.Domain.Securities;

namespace FinanceManager.Tests.Securities;

/// <summary>
/// Unit tests for <see cref="GoldenCrossAnalyzer"/> covering moving-average computation and phase classification.
/// </summary>
public sealed class GoldenCrossAnalyzerTests
{
    private static readonly GoldenCrossOptions Options = new() { ShortWindow = 3, LongWindow = 6, ApproachThresholdPercent = 3m };

    private static IReadOnlyList<(DateTime Date, decimal Close)> Series(params decimal[] closes)
    {
        var start = new DateTime(2024, 1, 1);
        return closes.Select((c, i) => (start.AddDays(i), c)).ToList();
    }

    /// <summary>Fewer prices than the long window yield <see cref="GoldenCrossPhase.InsufficientData"/>.</summary>
    [Fact]
    public void Analyze_WithTooFewPrices_ReturnsInsufficientData()
    {
        var result = GoldenCrossAnalyzer.Analyze(Series(10, 11, 12, 13, 14), Options);

        Assert.Equal(GoldenCrossPhase.InsufficientData, result.Phase);
        Assert.Null(result.ShortAverage);
        Assert.Null(result.LongAverage);
        Assert.Equal(new DateTime(2024, 1, 5), result.AsOfDate);
    }

    /// <summary>Averages are computed over the trailing windows of the series.</summary>
    [Fact]
    public void Analyze_ComputesTrailingMovingAverages()
    {
        // long window (6): 10,10,10,10,10,10 -> 10; short window (3): 10,10,10 -> 10
        var result = GoldenCrossAnalyzer.Analyze(Series(50, 50, 10, 10, 10, 10, 10, 10), Options);

        Assert.Equal(10m, result.ShortAverage);
        Assert.Equal(10m, result.LongAverage);
        Assert.Equal(0m, result.DistancePercent);
        Assert.Equal(GoldenCrossPhase.Crossed, result.Phase);
    }

    /// <summary>A short average far below the long average is classified as <see cref="GoldenCrossPhase.Far"/>.</summary>
    [Fact]
    public void Analyze_ShortWellBelowLong_ReturnsFar()
    {
        // long: (100+100+100+80+80+80)/6 = 90; short: 80 -> -11.1%
        var result = GoldenCrossAnalyzer.Analyze(Series(100, 100, 100, 80, 80, 80), Options);

        Assert.Equal(GoldenCrossPhase.Far, result.Phase);
        TestAssert.LessThan(result.DistancePercent, -3m);
        Assert.Null(result.CrossDate);
    }

    /// <summary>A short average slightly below the long average is classified as <see cref="GoldenCrossPhase.Approaching"/>.</summary>
    [Fact]
    public void Analyze_ShortSlightlyBelowLong_ReturnsApproaching()
    {
        // long: (102+102+102+99+99+99)/6 = 100.5; short: 99 -> -1.49%
        var result = GoldenCrossAnalyzer.Analyze(Series(102, 102, 102, 99, 99, 99), Options);

        Assert.Equal(GoldenCrossPhase.Approaching, result.Phase);
        Assert.NotNull(result.DistancePercent);
        Assert.InRange(result.DistancePercent!.Value, -3m, 0m);
    }

    /// <summary>When the short average rises above the long average the most recent crossing date is reported.</summary>
    [Fact]
    public void Analyze_ShortAboveLong_ReturnsCrossedWithCrossDate()
    {
        // Downtrend then strong recovery: day 7 short=90 < long=91.67, day 8 short=100 > long=95 -> cross on day 8.
        var result = GoldenCrossAnalyzer.Analyze(Series(100, 100, 100, 90, 90, 90, 90, 120, 130), Options);

        Assert.Equal(GoldenCrossPhase.Crossed, result.Phase);
        TestAssert.GreaterThan(result.ShortAverage, result.LongAverage!.Value);
        Assert.Equal(new DateTime(2024, 1, 8), result.CrossDate);
    }

    /// <summary>Invalid window configuration is rejected.</summary>
    [Fact]
    public void Analyze_WithShortWindowNotSmallerThanLong_Throws()
    {
        var bad = new GoldenCrossOptions { ShortWindow = 10, LongWindow = 10 };

        var act = () => GoldenCrossAnalyzer.Analyze(Series(1, 2, 3), bad);

        Assert.ThrowsAny<ArgumentException>(act);
    }

    private static readonly GoldenCrossOptions ExtendedOptions = new() { ShortWindow = 2, LongWindow = 10, ApproachThresholdPercent = 3m };

    private static IReadOnlyList<(DateTime Date, decimal Close)> CrossedSeries(params decimal[] afterCross)
    {
        // Short SMA (100) below long SMA (107) for the first ten prices; the jump to 130 crosses at index 10 (2024-01-11).
        var closes = Enumerable.Repeat(110m, 7).Concat(Enumerable.Repeat(100m, 3)).Concat(new[] { 130m }).Concat(afterCross).ToArray();
        return Series(closes);
    }

    /// <summary>Extended analysis is only populated when a cross date is known.</summary>
    [Fact]
    public void Analyze_WithoutCross_HasNoExtendedAnalysis()
    {
        var result = GoldenCrossAnalyzer.Analyze(Series(100, 100, 100, 80, 80, 80), Options);

        Assert.Empty(result.Windows);
        Assert.Null(result.Retest);
        Assert.Null(result.Trend);
        Assert.Null(result.DaysSinceCross);
    }

    /// <summary>The three entry windows are derived from the cross date with fixed calendar-day offsets.</summary>
    [Fact]
    public void Analyze_AfterCross_BuildsThreeEntryWindows()
    {
        var result = GoldenCrossAnalyzer.Analyze(CrossedSeries(131, 132), ExtendedOptions);
        var cross = new DateTime(2024, 1, 11);

        Assert.Equal(cross, result.CrossDate);
        Assert.Equal(2, result.DaysSinceCross);
        Assert.Equal(3, (result.Windows).Count());

        var early = result.Windows.Single(w => w.Scenario == GoldenCrossEntryScenario.Early);
        Assert.Equal(cross, early.StartDate);
        Assert.Equal(cross.AddDays(5), early.EndDate);
        Assert.Equal(GoldenCrossWindowStatus.Open, early.Status);
        Assert.True(early.Confirmed);
        Assert.Equal(cross, early.SignalDate);
        Assert.Equal(130m, early.LowClose);
        Assert.Equal(132m, early.HighClose);

        var average = result.Windows.Single(w => w.Scenario == GoldenCrossEntryScenario.Average);
        Assert.Equal(cross.AddDays(5), average.StartDate);
        Assert.Equal(cross.AddDays(30), average.EndDate);
        Assert.Equal(GoldenCrossWindowStatus.Upcoming, average.Status);
        Assert.False(average.Confirmed);

        var late = result.Windows.Single(w => w.Scenario == GoldenCrossEntryScenario.Late);
        Assert.Equal(cross.AddDays(30), late.StartDate);
        Assert.Equal(cross.AddDays(60), late.EndDate);
        Assert.Equal(GoldenCrossWindowStatus.Upcoming, late.Status);
    }

    /// <summary>Without a pullback the retest status is <see cref="GoldenCrossRetestStatus.None"/>.</summary>
    [Fact]
    public void Analyze_WithoutPullback_ReportsNoRetest()
    {
        var result = GoldenCrossAnalyzer.Analyze(CrossedSeries(135, 140, 145), ExtendedOptions);

        Assert.Equal(GoldenCrossRetestStatus.None, result.Retest!.Status);
        Assert.Null(result.Retest.Line);
    }

    /// <summary>A pullback to the short average that bounces back confirms the average entry scenario.</summary>
    [Fact]
    public void Analyze_PullbackToShortLineWithBounce_ReportsSuccessfulRetest()
    {
        // After the cross: 134, 138, then a dip to 130 (touching the short SMA, well above the long SMA) and recovery to 142/146.
        var result = GoldenCrossAnalyzer.Analyze(CrossedSeries(134, 138, 130, 142, 146), ExtendedOptions);

        Assert.Equal(GoldenCrossRetestStatus.Successful, result.Retest!.Status);
        Assert.Equal(GoldenCrossLine.Short, result.Retest.Line);
        Assert.Equal(new DateTime(2024, 1, 14), result.Retest.StartDate);
        Assert.Equal(130m, result.Retest.LowClose);
        Assert.Equal(new DateTime(2024, 1, 15), result.Retest.EndDate);

        var average = result.Windows.Single(w => w.Scenario == GoldenCrossEntryScenario.Average);
        Assert.True(average.Confirmed);
        Assert.Equal(result.Retest.EndDate, average.SignalDate);
    }

    /// <summary>A pullback that is still at or below the tested line is reported as in progress.</summary>
    [Fact]
    public void Analyze_OngoingPullback_ReportsInProgress()
    {
        var result = GoldenCrossAnalyzer.Analyze(CrossedSeries(134, 138, 130), ExtendedOptions);

        Assert.Equal(GoldenCrossRetestStatus.InProgress, result.Retest!.Status);
        Assert.Null(result.Retest.EndDate);
    }

    /// <summary>Too few prices since the cross leave the trend structure unknown.</summary>
    [Fact]
    public void Analyze_ShortlyAfterCross_TrendIsUnknown()
    {
        var result = GoldenCrossAnalyzer.Analyze(CrossedSeries(131, 132), ExtendedOptions);

        Assert.Equal(GoldenCrossTrendStructure.Unknown, result.Trend!.Structure);
        Assert.False(result.Windows.Single(w => w.Scenario == GoldenCrossEntryScenario.Late).Confirmed);
    }

    /// <summary>Higher highs and higher lows classify a stable uptrend and confirm the late entry scenario.</summary>
    [Fact]
    public void Analyze_HigherHighsAndLows_ReportsStableUptrend()
    {
        // Swing highs 140 -> 148 -> 155 and swing lows 135 -> 142 -> 149; shallow pullbacks keep the short SMA above the long SMA.
        var result = GoldenCrossAnalyzer.Analyze(
            CrossedSeries(132, 134, 136, 138, 140, 137, 135, 139, 142, 145, 148, 144, 142, 146, 149, 152, 155, 151, 149, 153, 156, 160),
            ExtendedOptions);

        Assert.Equal(GoldenCrossTrendStructure.StableUptrend, result.Trend!.Structure);
        TestAssert.GreaterThanOrEqualTo(result.Trend.HigherHighs, 1);
        TestAssert.GreaterThanOrEqualTo(result.Trend.HigherLows, 1);
        Assert.NotNull(result.Trend.ConfirmedDate);
        TestAssert.GreaterThan(result.Trend.ChangeSinceCrossPercent, 0);

        var late = result.Windows.Single(w => w.Scenario == GoldenCrossEntryScenario.Late);
        Assert.True(late.Confirmed);
        Assert.Equal(result.Trend.ConfirmedDate, late.SignalDate);
    }

    /// <summary>Prices without meaningful progress since the cross are classified as a sideways phase.</summary>
    [Fact]
    public void Analyze_NoProgressSinceCross_ReportsSideways()
    {
        var result = GoldenCrossAnalyzer.Analyze(
            CrossedSeries(130, 130, 130, 130, 130, 130, 130, 130, 130, 130, 130, 130, 131),
            ExtendedOptions);

        Assert.Equal(GoldenCrossTrendStructure.Sideways, result.Trend!.Structure);
    }

    /// <summary>A pullback to the long average that never recovers and ends below it is a failed retest.</summary>
    [Fact]
    public void Analyze_PullbackNeverRecovering_ReportsFailedRetest()
    {
        // After the cross the price collapses to 60 (touching the long SMA); a brief spike to 200
        // keeps the short SMA above the long SMA so the cross stays the most recent one, while the
        // final close of 50 ends below the long SMA.
        var result = GoldenCrossAnalyzer.Analyze(
            CrossedSeries(130, 135, 60, 60, 60, 60, 60, 60, 200, 50),
            ExtendedOptions);

        Assert.Equal(GoldenCrossRetestStatus.Failed, result.Retest!.Status);
        Assert.Equal(GoldenCrossLine.Long, result.Retest.Line);
        Assert.Null(result.Retest.EndDate);
    }

    /// <summary>Once the latest price lies beyond all three entry windows they are reported as closed.</summary>
    [Fact]
    public void Analyze_LongAfterCross_AllWindowsAreClosed()
    {
        var afterCross = Enumerable.Repeat(140m, 61).ToArray();

        var result = GoldenCrossAnalyzer.Analyze(CrossedSeries(afterCross), ExtendedOptions);

        Assert.Equal(61, result.DaysSinceCross);
        Assert.All(result.Windows, w => Assert.True(w.Status == GoldenCrossWindowStatus.Closed));
    }

    /// <summary>Rising prices without a clean swing structure are classified as a weak uptrend.</summary>
    [Fact]
    public void Analyze_RisingWithoutSwingStructure_ReportsWeakUptrend()
    {
        // Monotonic rise: no swing highs/lows can form, but the gain since the cross exceeds 1%.
        var result = GoldenCrossAnalyzer.Analyze(
            CrossedSeries(131, 132, 133, 134, 135, 136, 137, 138, 139, 140, 141),
            ExtendedOptions);

        Assert.Equal(GoldenCrossTrendStructure.WeakUptrend, result.Trend!.Structure);
        TestAssert.GreaterThan(result.Trend.ChangeSinceCrossPercent, 1m);
        Assert.Null(result.Trend.ConfirmedDate);
    }
}
