using Bunit;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.Services;
using System.Net;
using System.Net.Http;
using System.Text;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Covers the multi-series (<see cref="ChartDataKind.MultiSeries"/>) rendering of
/// <see cref="AggregateBarChart"/>: a split income/expense response produces a legend with one
/// swatch per series, opposing positive/negative bars in the two half-rows around the zero line,
/// tooltips composed from the series values, and a year-to-date totals row under the chart.
/// </summary>
public sealed class AggregateBarChartTests : BunitContext
{
    /// <summary>
    /// Fixes the UI culture to en-US so formatted values (tooltips, totals) are deterministic.
    /// </summary>
    public AggregateBarChartTests()
    {
        System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-US");
    }

    /// <summary>
    /// Verifies the multi-series rendering end to end: the view model deserializes an
    /// <c>AggregateSplitSeriesDto</c>, the legend shows the (localized, here echoed-key) income and
    /// expense titles with the series colors, positive income bars appear in <c>.bar-row.pos</c>
    /// and negative expense bars in <c>.bar-row.neg</c>, and the totals row carries the
    /// year-to-date sums with tone classes.
    /// </summary>
    [Fact]
    public void AggregateBarChart_MultiSeries_RendersLegendAndTotals()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton(new HttpClient(new SplitSeriesHandler()) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/split", take: 36)
        {
            DataKind = ChartDataKind.MultiSeries,
            HideIntervalSelector = true,
            InitialPeriod = "Month"
        };

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            var legend = cut.FindAll(".chart-legend .legend-item");
            Assert.Equal(2, legend.Count);
            Assert.Contains("Chart_Legend_Income", legend[0].TextContent);
            Assert.Contains("Chart_Legend_Expense", legend[1].TextContent);
            Assert.Equal("#2d6cdf", legend[0].QuerySelector(".legend-swatch")!.GetAttribute("data-fm-bar-color"));

            Assert.Equal(2, cut.FindAll(".bar-row.pos .bar.bar-pos").Count);
            Assert.Equal(2, cut.FindAll(".bar-row.neg .bar.bar-neg").Count);

            var totals = cut.FindAll(".chart-totals .chart-total");
            Assert.Equal(2, totals.Count);
            Assert.Contains("tone-pos", totals[0].ClassList);
            Assert.Contains("tone-neg", totals[1].ClassList);
            Assert.Equal("250.00", totals[0].QuerySelector(".total-value")!.TextContent.Trim());
            Assert.Equal("-100.00", totals[1].QuerySelector(".total-value")!.TextContent.Trim());
        });
    }

    /// <summary>
    /// Verifies that a single-series view model (the default <see cref="ChartDataKind.SingleSeries"/>)
    /// renders neither the legend nor the totals row, keeping the pre-existing single-series visual
    /// unchanged.
    /// </summary>
    [Fact]
    public void AggregateBarChart_SingleSeries_RendersNoLegendOrTotals()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton(new HttpClient(new SingleSeriesHandler()) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/aggregate")
        {
            HideIntervalSelector = true,
            InitialPeriod = "Month"
        };

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            Assert.NotEmpty(cut.FindAll(".bar.bar-pos"));
            Assert.Empty(cut.FindAll(".chart-legend"));
            Assert.Empty(cut.FindAll(".chart-totals"));
        });
    }

    /// <summary>
    /// Verifies the panel mode (Issue #620): <see cref="AggregateBarChartViewModel.RenderAsPanel"/>
    /// plus <see cref="AggregateBarChartViewModel.TitleIcon"/> produce the <c>panel</c> wrapper
    /// class, a <c>.chart-panel</c> container and a header row carrying the configured sprite icon
    /// and the chart title.
    /// </summary>
    [Fact]
    public void AggregateBarChart_PanelMode_RendersHeaderWithIcon()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton(new HttpClient(new SingleSeriesHandler()) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/aggregate", title: "My chart")
        {
            HideIntervalSelector = true,
            InitialPeriod = "Month",
            RenderAsPanel = true,
            TitleIcon = "chart"
        };

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("panel", cut.Find(".aggregate-chart-wrapper").ClassList);
            var header = cut.Find(".chart-panel .chart-panel-header");
            Assert.Equal("icons/sprite.svg#chart", header.QuerySelector("svg.chart-title-icon use")!.GetAttribute("href"));
            Assert.Equal("My chart", header.QuerySelector(".chart-title")!.TextContent.Trim());
        });
    }

    /// <summary>
    /// Fake <see cref="HttpMessageHandler"/> answering with a two-month
    /// <c>AggregateSplitSeriesDto</c> JSON payload (income 100/150, expense −40/−60, year-to-date
    /// sums 250/−100 for 2026).
    /// </summary>
    private sealed class SplitSeriesHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            const string json = """
                {"points":[{"periodStart":"2026-01-01T00:00:00Z","income":100,"expense":-40},
                            {"periodStart":"2026-02-01T00:00:00Z","income":150,"expense":-60}],
                 "currentMonthIncome":150,"currentMonthExpense":-60,
                 "previousMonthIncome":100,"previousMonthExpense":-40,
                 "yearToDateIncome":250,"yearToDateExpense":-100,"year":2026}
                """;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    /// <summary>
    /// Fake <see cref="HttpMessageHandler"/> answering with a flat list of aggregate points
    /// (single-series contract).
    /// </summary>
    private sealed class SingleSeriesHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            const string json = """[{"periodStart":"2026-01-01T00:00:00Z","amount":60},{"periodStart":"2026-02-01T00:00:00Z","amount":90}]""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    /// <summary>
    /// Fake <see cref="IStringLocalizer{T}"/> that returns each resource key unchanged (or, for
    /// indexed lookups, the key formatted with the given arguments) so rendered text equals the
    /// resource keys.
    /// </summary>
    private sealed class TestStringLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments]
            => new(name, string.Format(name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();

        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }
}
