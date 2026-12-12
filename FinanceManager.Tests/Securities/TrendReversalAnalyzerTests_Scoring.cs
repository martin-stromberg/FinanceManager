using FinanceManager.Application.Securities.TrendReversal;
using FinanceManager.Domain.Securities;

namespace FinanceManager.Tests.Securities;

/// <summary>
/// Unit tests for the signal score aggregation and status classification of <see cref="TrendReversalAnalyzer"/>.
/// </summary>
public sealed class TrendReversalAnalyzerTests_Scoring
{
    private static readonly TrendReversalOptions Options = new()
    {
        ShortWindow = 3,
        LongWindow = 6,
        StructuralBreakDays = 3,
        // MACD/RSI deliberately inactive for the scoring fixtures (periods longer than the series).
        MacdFastPeriod = 2,
        MacdSlowPeriod = 10,
        MacdSignalPeriod = 2,
        RsiPeriod = 10,
        MarketStructureLookbackDays = 30,
        SwingLookaround = 1,
        ReversalLikelyThreshold = 4
    };

    private static IReadOnlyList<(DateTime Date, decimal Close)> Series(params decimal[] closes)
    {
        var start = new DateTime(2024, 1, 1);
        return closes.Select((c, i) => (start.AddDays(i), c)).ToList();
    }

    /// <summary>A series without any signal yields score 0 and <see cref="TrendStatus.Intact"/>.</summary>
    [Fact]
    public void Analyze_NoSignals_StatusIntact()
    {
        // Monotone rise: short average above long average, close above the line, no swing structure,
        // no bearish indicator signal.
        var result = TrendReversalAnalyzer.Analyze(Series(90, 92, 94, 96, 98, 100, 102), Options);

        Assert.Equal(TrendStatus.Intact, result.Status);
        Assert.Empty(result.SignalList);
        Assert.Equal(0, result.SignalScore);
    }

    /// <summary>A single weak signal yields a score below the threshold and <see cref="TrendStatus.Weakened"/>.</summary>
    [Fact]
    public void Analyze_SingleWeakSignal_StatusWeakened()
    {
        // Only the latest close dropped below the long average (one day, below the structural threshold):
        // short-term weakness, score 1.
        var result = TrendReversalAnalyzer.Analyze(Series(90, 100, 110, 110, 110, 90), Options);

        Assert.Equal(TrendStatus.Weakened, result.Status);
        Assert.Equal((int)TrendReversalSignalStrength.Weak, result.SignalScore);
        Assert.Single(result.SignalList);
        Assert.Equal(TrendReversalSignalType.LongTermLineBreak, result.SignalList[0].Type);
        Assert.Equal(TrendReversalSignalStrength.Weak, result.SignalList[0].Strength);
    }

    /// <summary>Combined strong signals reach the threshold and yield <see cref="TrendStatus.ReversalLikely"/>.</summary>
    [Fact]
    public void Analyze_CombinedStrongSignals_StatusReversalLikely()
    {
        // Oscillating decline: death cross plus structural line break plus emerging downtrend.
        var result = TrendReversalAnalyzer.Analyze(Series(100, 105, 98, 102, 95, 100, 90, 96, 85), Options);

        Assert.Equal(TrendStatus.ReversalLikely, result.Status);
        TestAssert.GreaterThanOrEqualTo(result.SignalScore, Options.ReversalLikelyThreshold);
        Assert.Contains(result.SignalList, s => s.Type == TrendReversalSignalType.DeathCross);
        Assert.Contains(result.SignalList, s => s.Type == TrendReversalSignalType.LongTermLineBreak);
        Assert.Contains(result.SignalList, s => s.Type == TrendReversalSignalType.BearishMarketStructure);
    }
}
