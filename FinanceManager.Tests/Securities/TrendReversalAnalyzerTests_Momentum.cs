using FinanceManager.Application.Securities.TrendReversal;

namespace FinanceManager.Tests.Securities;

/// <summary>
/// Unit tests for the indicator-based signals (MACD crossover, RSI divergence) of <see cref="TrendReversalAnalyzer"/>.
/// </summary>
public sealed class TrendReversalAnalyzerTests_Momentum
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

    /// <summary>A MACD line crossing from above to below the signal line yields a bearish crossover signal.</summary>
    [Fact]
    public void Analyze_MacdCrossesBelowSignal_BearishCrossover()
    {
        // Rise over ten days, then a decline: the fast EMA falls below the slow EMA and the MACD
        // line crosses below its signal line near the end of the series.
        var result = TrendReversalAnalyzer.Analyze(
            Series(100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 107, 105, 103, 101, 99, 97), Options);

        Assert.NotNull(result.Macd);
        Assert.True(result.Macd!.BearishCrossover);
        TestAssert.LessThan(result.Macd.Histogram, 0);
        Assert.NotNull(result.Macd.CrossoverDate);
        Assert.Contains(result.SignalList, s => s.Type == TrendReversalSignalType.MacdBearishCrossover && s.Strength == TrendReversalSignalStrength.Moderate);
    }

    /// <summary>A steadily rising series keeps the MACD line above the signal line - no crossover signal.</summary>
    [Fact]
    public void Analyze_MacdAboveSignal_NoCrossover()
    {
        var result = TrendReversalAnalyzer.Analyze(
            Series(90, 91, 92, 93, 94, 95, 96, 97, 98, 99, 100, 101), Options);

        Assert.False(result.Macd!.BearishCrossover);
        Assert.DoesNotContain(result.SignalList, s => s.Type == TrendReversalSignalType.MacdBearishCrossover);
    }

    /// <summary>A higher price swing high at a lower RSI value yields a bearish divergence signal.</summary>
    [Fact]
    public void Analyze_RsiLowerHighAtHigherPriceHigh_BearishDivergence()
    {
        // Strong rally to the first swing high (110), shallow pullback, weak grind to a slightly higher
        // high (111) with clearly lower RSI at the second high.
        var result = TrendReversalAnalyzer.Analyze(
            Series(90, 95, 100, 105, 110, 104, 106, 108, 111, 105, 100), Options);

        Assert.NotNull(result.Rsi);
        Assert.True(result.Rsi!.BearishDivergence);
        Assert.Equal(new DateTime(2024, 1, 9), result.Rsi.DivergenceDate);
        Assert.Contains(result.SignalList, s => s.Type == TrendReversalSignalType.RsiBearishDivergence && s.Strength == TrendReversalSignalStrength.Moderate);
    }

    /// <summary>When the RSI confirms the higher price high there is no divergence signal.</summary>
    [Fact]
    public void Analyze_RsiConfirmsHighs_NoDivergence()
    {
        // First swing high arrives after a decline (low RSI), second higher high after fresh gains
        // (higher RSI) - the RSI confirms the price high.
        var result = TrendReversalAnalyzer.Analyze(
            Series(110, 105, 100, 108, 112, 106, 110, 114, 118, 116), Options);

        Assert.False(result.Rsi!.BearishDivergence);
        Assert.DoesNotContain(result.SignalList, s => s.Type == TrendReversalSignalType.RsiBearishDivergence);
    }
}
