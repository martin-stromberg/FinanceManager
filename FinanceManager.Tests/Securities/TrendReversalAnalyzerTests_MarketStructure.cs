using FinanceManager.Application.Securities.TrendReversal;

namespace FinanceManager.Tests.Securities;

/// <summary>
/// Unit tests for the market structure (swing highs/lows) analysis of <see cref="TrendReversalAnalyzer"/>.
/// </summary>
public sealed class TrendReversalAnalyzerTests_MarketStructure
{
    private static readonly TrendReversalOptions Options = new()
    {
        ShortWindow = 3,
        LongWindow = 8,
        StructuralBreakDays = 3,
        MacdFastPeriod = 2,
        MacdSlowPeriod = 4,
        MacdSignalPeriod = 2,
        RsiPeriod = 3,
        MarketStructureLookbackDays = 30,
        SwingLookaround = 1,
        ReversalLikelyThreshold = 4
    };

    private static IReadOnlyList<(DateTime Date, decimal Close)> Series(params decimal[] closes)
    {
        var start = new DateTime(2024, 1, 1);
        return closes.Select((c, i) => (start.AddDays(i), c)).ToList();
    }

    /// <summary>Two lower swing highs and two lower swing lows classify an emerging downtrend.</summary>
    [Fact]
    public void Analyze_LowerHighsAndLows_EmergingDowntrend()
    {
        // Swing highs 105, 102, 100, 96 and swing lows 98, 95, 90 - all falling.
        var result = TrendReversalAnalyzer.Analyze(Series(100, 105, 98, 102, 95, 100, 90, 96, 85), Options);

        Assert.Equal(MarketStructureClassification.EmergingDowntrend, result.MarketStructure!.Classification);
        TestAssert.GreaterThanOrEqualTo(result.MarketStructure.SwingHighs, 2);
        TestAssert.GreaterThanOrEqualTo(result.MarketStructure.SwingLows, 2);
        TestAssert.GreaterThanOrEqualTo(result.MarketStructure.LowerHighs, 1);
        TestAssert.GreaterThanOrEqualTo(result.MarketStructure.LowerLows, 1);
        Assert.Contains(result.SignalList, s => s.Type == TrendReversalSignalType.BearishMarketStructure && s.Strength == TrendReversalSignalStrength.Strong);
    }

    /// <summary>Lower swing lows while swing highs keep rising classify a trend loss.</summary>
    [Fact]
    public void Analyze_LowerLowsOnly_TrendLoss()
    {
        // Swing highs 105, 110, 115, 120 rising; swing lows 98, 90, 85 falling.
        var result = TrendReversalAnalyzer.Analyze(Series(100, 105, 98, 110, 90, 115, 85, 120, 95), Options);

        Assert.Equal(MarketStructureClassification.TrendLoss, result.MarketStructure!.Classification);
        Assert.Contains(result.SignalList, s => s.Type == TrendReversalSignalType.BearishMarketStructure && s.Strength == TrendReversalSignalStrength.Moderate);
    }

    /// <summary>A negative drift without a lower-low sequence is classified as a bearish sideways phase.</summary>
    [Fact]
    public void Analyze_NegativeDriftWithoutStructure_SidewaysBearish()
    {
        // Swing highs falling (104, 102, 101, 100) but swing lows rising (96, 97, 98), overall change negative.
        var result = TrendReversalAnalyzer.Analyze(Series(100, 104, 96, 102, 97, 101, 98, 100, 97), Options);

        Assert.Equal(MarketStructureClassification.SidewaysBearish, result.MarketStructure!.Classification);
        TestAssert.LessThan(result.MarketStructure.ChangePercent, 0);
        Assert.Contains(result.SignalList, s => s.Type == TrendReversalSignalType.BearishMarketStructure && s.Strength == TrendReversalSignalStrength.Weak);
    }

    /// <summary>Higher highs and higher lows with a positive drift leave the structure intact.</summary>
    [Fact]
    public void Analyze_Uptrend_Intact()
    {
        var result = TrendReversalAnalyzer.Analyze(Series(90, 95, 92, 100, 97, 105, 102, 110, 108, 112), Options);

        Assert.Equal(MarketStructureClassification.Intact, result.MarketStructure!.Classification);
        Assert.DoesNotContain(result.SignalList, s => s.Type == TrendReversalSignalType.BearishMarketStructure);
    }
}
