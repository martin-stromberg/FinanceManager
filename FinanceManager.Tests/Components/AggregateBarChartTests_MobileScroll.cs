using Bunit;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Components;
using System.Net;
using System.Net.Http;
using System.Text;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Covers the narrow-container layout of <see cref="AggregateBarChart"/>: with
/// <see cref="AggregateBarChartViewModel.ThinBarsOnNarrow"/> enabled the chart drops the
/// ".bars-scroll" container and lets container queries thin out bar cells and their labels
/// (Issue #620); without the opt-in the scrollable ".bars-scroll" track with its data-driven
/// min-width is preserved so all data points stay reachable.
/// </summary>
public sealed class AggregateBarChartTests_MobileScroll : BunitContext
{
    /// <summary>
    /// Verifies that a chart with many monthly data points (24 months) and
    /// <see cref="AggregateBarChartViewModel.ThinBarsOnNarrow"/> enabled renders no
    /// ".bars-scroll" container and no explicit "min-width" on ".bars-track" — the
    /// "thin-bars" class on the wrapper activates the container-query rules that hide bar
    /// cells and labels on narrow widths.
    /// </summary>
    [Fact]
    public void Chart_ThinBars_RendersTrackWithoutScrollContainer()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton(new HttpClient(new AggregateChartHandler()) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "/api/test/aggregate")
        {
            HideIntervalSelector = true,
            InitialPeriod = "Month",
            ThinBarsOnNarrow = true
        };

        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(AggregateBarChart));
            builder.AddAttribute(1, "ViewModel", viewModel);
            builder.CloseComponent();
        };

        var cut = Render(fragment);

        cut.WaitForAssertion(() =>
        {
            var wrapper = cut.Find(".aggregate-chart-wrapper");
            Assert.Contains("thin-bars", wrapper.ClassList);
            Assert.Empty(cut.FindAll(".bars-scroll"));
            var barsTrack = cut.Find(".bars-track");
            Assert.DoesNotContain("min-width", barsTrack.GetAttribute("style") ?? string.Empty);
            // All 24 bars stay in the DOM — the CSS container queries hide cell positions on
            // narrow containers; bUnit cannot evaluate them, so the markup keeps every point.
            Assert.Equal(24, cut.FindAll(".bar-row.pos .bar").Count);
        });
    }

    /// <summary>
    /// Verifies the opposite mode: without <see cref="AggregateBarChartViewModel.ThinBarsOnNarrow"/>
    /// the chart keeps its scrollable ".bars-scroll" container and the data-driven "min-width"
    /// on ".bars-track" (24 points × 28px = 672px) — charts outside the bank-card/home-KPI scope
    /// stay reachable by scrolling instead of dropping data points.
    /// </summary>
    [Fact]
    public void Chart_RendersScrollContainer_WhenThinBarsNotSet()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton(new HttpClient(new AggregateChartHandler()) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "/api/test/aggregate")
        {
            HideIntervalSelector = true,
            InitialPeriod = "Month"
        };

        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(AggregateBarChart));
            builder.AddAttribute(1, "ViewModel", viewModel);
            builder.CloseComponent();
        };

        var cut = Render(fragment);

        cut.WaitForAssertion(() =>
        {
            var wrapper = cut.Find(".aggregate-chart-wrapper");
            Assert.DoesNotContain("thin-bars", wrapper.ClassList);
            Assert.Single(cut.FindAll(".bars-scroll"));
            var barsTrack = cut.Find(".bars-track");
            // CSP migration (Issue #672): the data-driven inline min-width is replaced by static
            // CSS (non-shrinking flex basis per bar cell + max-content track); the markup carries
            // no inline style at all anymore.
            Assert.True(string.IsNullOrEmpty(barsTrack.GetAttribute("style")));
            Assert.Equal(24, cut.FindAll(".bar-row.pos .bar").Count);
        });
    }

    /// <summary>
    /// Fake <see cref="HttpMessageHandler"/> that answers any request with 24 synthetic monthly
    /// aggregate data points (one per month starting January 2024, with increasing amounts) as JSON,
    /// so the chart under test always has enough bars to exercise the narrow-container layout
    /// without depending on a real API or database.
    /// </summary>
    private sealed class AggregateChartHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var start = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var points = Enumerable.Range(0, 24)
                .Select(i =>
                {
                    var pointDate = start.AddMonths(i);
                    return $$"""{"periodStart":"{{pointDate:O}}","amount":{{(i + 1) * 10}}}""";
                });
            var json = "[" + string.Join(",", points) + "]";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    /// <summary>
    /// Fake <see cref="IStringLocalizer{T}"/> that returns each resource key unchanged (or, for
    /// indexed lookups, the key formatted with the given arguments), avoiding a dependency on real
    /// localization resources for the chart's captions and labels.
    /// </summary>
    private sealed class TestStringLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, false);

        public LocalizedString this[string name, params object[] arguments]
            => new(name, string.Format(name, arguments), false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();

        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }
}
