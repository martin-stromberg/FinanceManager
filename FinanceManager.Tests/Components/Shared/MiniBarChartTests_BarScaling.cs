using Bunit;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceManager.Tests.Components.Shared;

/// <summary>
/// Tests for <see cref="MiniBarChart"/>'s bar-height scaling, which maps positive values into the upper
/// half of the available height and negative values into the lower half, mirrored around a zero line.
/// </summary>
public sealed class MiniBarChartTests_BarScaling : BunitContext
{
    /// <summary>
    /// Registers the no-op CSSOM bridge fake required by the component since the Issue #672 migration.
    /// </summary>
    public MiniBarChartTests_BarScaling()
    {
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
    }

    private static int ParseHeightPx(AngleSharp.Dom.IElement bar)
    {
        // CSP migration (Issue #672): the continuous bar height travels in the registered
        // data-fm-height-px attribute instead of an inline style.
        return int.Parse(bar.GetAttribute("data-fm-height-px")!);
    }

    /// <summary>
    /// A positive value equal to the largest absolute value in the series fills exactly half of the
    /// configured total height (the positive row).
    /// </summary>
    [Fact]
    public void Render_LargestPositiveValue_FillsHalfOfHeightPx()
    {
        var points = new List<MiniBarChart.MiniBarChartPoint> { new("Y1", 10m) };

        var cut = Render<MiniBarChart>(builder => builder
            .Add(c => c.Points, points)
            .Add(c => c.HeightPx, 100));

        var bar = cut.Find(".mini-bar-chart-bar.positive");
        Assert.Equal(50, ParseHeightPx(bar));
    }

    /// <summary>
    /// A negative value equal in magnitude to the largest absolute value fills half of the height in the
    /// negative row, while the corresponding positive row stays at zero height.
    /// </summary>
    [Fact]
    public void Render_LargestNegativeValue_FillsHalfOfHeightPxInNegativeRow()
    {
        var points = new List<MiniBarChart.MiniBarChartPoint> { new("Y1", -10m) };

        var cut = Render<MiniBarChart>(builder => builder
            .Add(c => c.Points, points)
            .Add(c => c.HeightPx, 100));

        var negativeBar = cut.Find(".mini-bar-chart-bar.negative");
        var positiveBar = cut.Find(".mini-bar-chart-bar.positive");
        Assert.Equal(50, ParseHeightPx(negativeBar));
        Assert.Equal(0, ParseHeightPx(positiveBar));
    }

    /// <summary>
    /// A smaller value is scaled proportionally relative to the largest absolute value in the series.
    /// </summary>
    [Fact]
    public void Render_SmallerValueRelativeToMax_ScalesProportionally()
    {
        var points = new List<MiniBarChart.MiniBarChartPoint>
        {
            new("Y1", 10m),
            new("Y2", 5m)
        };

        var cut = Render<MiniBarChart>(builder => builder
            .Add(c => c.Points, points)
            .Add(c => c.HeightPx, 100));

        var bars = cut.FindAll(".mini-bar-chart-bar.positive");
        Assert.Equal(50, ParseHeightPx(bars[0]));
        Assert.Equal(25, ParseHeightPx(bars[1]));
    }

    /// <summary>
    /// When every value is zero, the scaling factor is zero (avoiding division by zero) and every bar
    /// renders with zero height instead of throwing.
    /// </summary>
    [Fact]
    public void Render_AllValuesZero_RendersZeroHeightBarsWithoutThrowing()
    {
        var points = new List<MiniBarChart.MiniBarChartPoint> { new("Y1", 0m) };

        var cut = Render<MiniBarChart>(builder => builder
            .Add(c => c.Points, points)
            .Add(c => c.HeightPx, 100));

        var positiveBar = cut.Find(".mini-bar-chart-bar.positive");
        var negativeBar = cut.Find(".mini-bar-chart-bar.negative");
        Assert.Equal(0, ParseHeightPx(positiveBar));
        Assert.Equal(0, ParseHeightPx(negativeBar));
    }

    /// <summary>
    /// With no points at all, the configured empty-state text is rendered instead of any bars.
    /// </summary>
    [Fact]
    public void Render_NoPoints_RendersEmptyText()
    {
        var cut = Render<MiniBarChart>(builder => builder
            .Add(c => c.Points, Array.Empty<MiniBarChart.MiniBarChartPoint>())
            .Add(c => c.EmptyText, "No data"));

        Assert.Equal("No data", cut.Find(".mini-bar-chart-empty").TextContent);
        Assert.Empty(cut.FindAll(".mini-bar-chart-bar"));
    }
}
