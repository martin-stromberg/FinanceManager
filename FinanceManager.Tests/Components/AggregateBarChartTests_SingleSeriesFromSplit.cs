using Bunit;
using FinanceManager.Web;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Shared.Dtos.Common;
using System.Net;
using System.Net.Http;
using System.Text;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Covers the <see cref="ChartDataKind.SingleSeriesFromSplit"/> rendering of
/// <see cref="AggregateBarChart"/> (Issue #620 bank-account chart): a split income/expense
/// response is projected onto a fixed twelve-month calendar-year window of net-amount bars
/// without a legend, plus totals tiles that carry the year sums and a percent comparison
/// against the previous calendar year.
/// </summary>
public sealed class AggregateBarChartTests_SingleSeriesFromSplit : BunitContext
{
    /// <summary>
    /// Fixes the UI culture to en-US so abbreviated month names and the resolved resx
    /// formats ("Year total income {0}", "{0} vs. previous year") are deterministic.
    /// </summary>
    public AggregateBarChartTests_SingleSeriesFromSplit()
    {
        System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-US");
    }

    /// <summary>
    /// Pins <see cref="AggregateBarChartViewModel.UtcNowProvider"/> to a January date so the
    /// twelve-month window must cover the previous calendar year (2025): the chart still shows
    /// twelve filled months instead of one filled month plus eleven empty ones. Asserts the
    /// year window, the January label carrying the year suffix, the missing legend and the
    /// totals with the prior-year comparison info text.
    /// </summary>
    [Fact]
    public void AggregateBarChart_SingleSeriesFromSplit_JanuaryShowsPreviousYear()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        Services.AddSingleton(new HttpClient(new SplitSeriesHandler()) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/split", take: 36)
        {
            DataKind = ChartDataKind.SingleSeriesFromSplit,
            HideIntervalSelector = true,
            InitialPeriod = "Month",
            UtcNowProvider = () => new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)
        };

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            // The window is the twelve months of the previous calendar year.
            Assert.Equal(12, viewModel.Data.Count);
            Assert.All(viewModel.Data, p => Assert.Equal(2025, p.PeriodStart.Year));

            // January carries the year suffix so the reference year stays visible.
            var labels = cut.FindAll(".labels-row .lbl");
            Assert.Equal(12, labels.Count);
            Assert.Equal("Jan 25", labels[0].TextContent.Trim());

            // Single series: no legend, but the totals tiles are rendered.
            Assert.Empty(cut.FindAll(".chart-legend"));
            var totals = cut.FindAll(".chart-totals .chart-total");
            Assert.Equal(2, totals.Count);
            Assert.Contains("tone-pos", totals[0].ClassList);
            Assert.Contains("tone-neg", totals[1].ClassList);
            Assert.Contains("2025", totals[0].QuerySelector(".total-title")!.TextContent);
            Assert.Contains("2025", totals[1].QuerySelector(".total-title")!.TextContent);

            // 2025 income 1278 vs. 2024 income 600 -> +113.0 %;
            // expenses -720 (incl. June -500) vs. -120 -> -500.0 %.
            Assert.Contains("+113.0", totals[0].QuerySelector(".total-info")!.TextContent);
            Assert.Contains("-500.0", totals[1].QuerySelector(".total-info")!.TextContent);

            // June 2025 is a negative net month (expense -500) and must render a bar
            // with real height in the lower half-row; all other months stay in the upper row.
            var negBars = cut.FindAll(".bar-row.neg .bar");
            Assert.Equal(12, negBars.Count); // every cell renders a bar element
            var nonZeroNeg = negBars.Count(b => b.GetAttribute("data-fm-height-px") != "0");
            Assert.Equal(1, nonZeroNeg);
            Assert.True(viewModel.Data[5].Amount < 0m);
        });
    }

    /// <summary>
    /// Pins <see cref="AggregateBarChartViewModel.UtcNowProvider"/> to a non-January date so the
    /// regular path covers the current calendar year (2026): twelve <c>.bar-cell</c> positions
    /// Jan–Dec render with the January label carrying the year suffix, a month missing from the
    /// response renders as a zero-height bar, no legend is produced and the totals carry the
    /// window year plus the prior-year comparison.
    /// </summary>
    [Fact]
    public void AggregateBarChart_SingleSeriesFromSplit_RendersTwelveMonthYearWindow()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        Services.AddSingleton(new HttpClient(new SplitSeriesHandler(year: 2026, skipMonth: 3)) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/split", take: 36)
        {
            DataKind = ChartDataKind.SingleSeriesFromSplit,
            HideIntervalSelector = true,
            InitialPeriod = "Month",
            UtcNowProvider = () => new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc)
        };

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            // The window is the twelve months of the current calendar year.
            Assert.Equal(12, viewModel.Data.Count);
            Assert.All(viewModel.Data, p => Assert.Equal(2026, p.PeriodStart.Year));
            Assert.Equal(12, cut.FindAll(".bar-row.pos .bar-cell").Count);
            Assert.Equal(12, cut.FindAll(".bar-row.neg .bar-cell").Count);

            // January carries the year suffix so the reference year stays visible.
            var labels = cut.FindAll(".labels-row .lbl");
            Assert.Equal(12, labels.Count);
            Assert.Equal("Jan 26", labels[0].TextContent.Trim());
            Assert.Equal("Dec", labels[11].TextContent.Trim());

            // March was not part of the response — it still renders as a zero-height bar.
            Assert.Equal(0m, viewModel.Data[2].Amount);
            var posBars = cut.FindAll(".bar-row.pos .bar");
            Assert.Equal("0", posBars[2].GetAttribute("data-fm-height-px"));

            // Single series: no legend, totals titled with the window year plus prior-year info.
            // March is skipped: income sum 1175 vs. 600 prior → +95.8 %;
            // expense -700 vs. -120 prior → -483.3 %.
            Assert.Empty(cut.FindAll(".chart-legend"));
            var totals = cut.FindAll(".chart-totals .chart-total");
            Assert.Equal(2, totals.Count);
            Assert.Contains("2026", totals[0].QuerySelector(".total-title")!.TextContent);
            Assert.Contains("+95.8", totals[0].QuerySelector(".total-info")!.TextContent);
            Assert.Contains("-483.3", totals[1].QuerySelector(".total-info")!.TextContent);
        });
    }

    /// <summary>
    /// Asserts that the two totals tiles of the year window carry the sums of the window points
    /// (not the DTO's year-to-date fields), the tone classes, the icons configured through
    /// <see cref="AggregateBarChartViewModel.TotalIconSymbols"/> and the prior-year comparison
    /// info text.
    /// </summary>
    [Fact]
    public void AggregateBarChart_SingleSeriesFromSplit_TotalsHaveIconsAndInfoText()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        Services.AddSingleton(new HttpClient(new SplitSeriesHandler(year: 2026)) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/split", take: 36)
        {
            DataKind = ChartDataKind.SingleSeriesFromSplit,
            HideIntervalSelector = true,
            InitialPeriod = "Month",
            TotalIconSymbols = new string?[] { "download", "upload" },
            UtcNowProvider = () => new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc)
        };

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            var totals = cut.FindAll(".chart-totals .chart-total");
            Assert.Equal(2, totals.Count);
            Assert.Contains("tone-pos", totals[0].ClassList);
            Assert.Contains("tone-neg", totals[1].ClassList);

            // Window sums of 2026: income 1278 (= sum of 101..112), expense -720.
            Assert.Equal("1,278.00", totals[0].QuerySelector(".total-value")!.TextContent.Trim());
            Assert.Equal("-720.00", totals[1].QuerySelector(".total-value")!.TextContent.Trim());

            var icons = cut.FindAll(".chart-total .total-icon use");
            Assert.Equal(2, icons.Count);
            Assert.Equal("icons/sprite.svg#download", icons[0].GetAttribute("href"));
            Assert.Equal("icons/sprite.svg#upload", icons[1].GetAttribute("href"));

            // Prior-year basis 2025: income 600 (+113.0 %), expense -120 (-500.0 %).
            Assert.Contains("+113.0", totals[0].QuerySelector(".total-info")!.TextContent);
            Assert.Contains("-500.0", totals[1].QuerySelector(".total-info")!.TextContent);
        });
    }

    /// <summary>
    /// A prior-year side sum of zero must suppress the percent info text on that side (no
    /// percentage on a zero base — same rule as <c>KeyValueInfoBox_ZeroPreviousMonth_HidesPercent</c>),
    /// while the other side with a non-zero prior sum still renders its comparison.
    /// </summary>
    [Fact]
    public void AggregateBarChart_SingleSeriesFromSplit_ZeroPriorYearSum_HidesInfoText()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        Services.AddSingleton(new HttpClient(new SplitSeriesHandler(year: 2026, zeroPriorIncome: true)) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/split", take: 36)
        {
            DataKind = ChartDataKind.SingleSeriesFromSplit,
            HideIntervalSelector = true,
            InitialPeriod = "Month",
            UtcNowProvider = () => new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc)
        };

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            var totals = cut.FindAll(".chart-totals .chart-total");
            Assert.Equal(2, totals.Count);

            // Prior-year income sums to zero → no .total-info on the income tile.
            Assert.Null(totals[0].QuerySelector(".total-info"));

            // Prior-year expense is -120 (non-zero) → the expense tile keeps its comparison.
            var expenseInfo = totals[1].QuerySelector(".total-info");
            Assert.NotNull(expenseInfo);
            Assert.Contains("-500.0", expenseInfo!.TextContent);
        });
    }

    /// <summary>
    /// Value-neutral amounts reported per point must be excluded from the two year totals while
    /// the bars keep showing the full income/expense sums (neutral postings stay inside them).
    /// </summary>
    [Fact]
    public void AggregateBarChart_SingleSeriesFromSplit_TotalsExcludeNeutralPostings()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        Services.AddSingleton(new HttpClient(new SplitSeriesHandler(year: 2026, neutrals: true)) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/split", take: 36)
        {
            DataKind = ChartDataKind.SingleSeriesFromSplit,
            HideIntervalSelector = true,
            InitialPeriod = "Month",
            UtcNowProvider = () => new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc)
        };

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            var totals = cut.FindAll(".chart-totals .chart-total");
            Assert.Equal(2, totals.Count);

            // Window sums of 2026 minus the neutral parts (12 x 10 income, 12 x -5 expense):
            // income 1278 - 120 = 1158, expense -720 + 60 = -660.
            Assert.Equal("1,158.00", totals[0].QuerySelector(".total-value")!.TextContent.Trim());
            Assert.Equal("-660.00", totals[1].QuerySelector(".total-value")!.TextContent.Trim());
        });
    }

    /// <summary>
    /// A chart supplied with the split DTO already loaded by its surrounding card must render that
    /// data without issuing the endpoint request a second time. The empty-points case is covered
    /// deliberately: <see cref="AggregateBarChartViewModel.HasLoadedData"/> rather than the point
    /// count decides whether the response is already complete.
    /// </summary>
    [Fact]
    public void AggregateBarChart_PreloadedSplit_DoesNotRequestEndpointAgain()
    {
        Services.AddSingleton<IStringLocalizer<AggregateBarChart>, TestStringLocalizer<AggregateBarChart>>();
        Services.AddSingleton<IFmCssVarsInterop, NoOpFmCssVarsInterop>();
        Services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        var handler = new SplitSeriesHandler(year: 2026);
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("http://localhost") });

        var viewModel = new AggregateBarChartViewModel(Services, "api/test/split", take: 36)
        {
            DataKind = ChartDataKind.SingleSeriesFromSplit,
            HideIntervalSelector = true,
            InitialPeriod = "Month",
            UtcNowProvider = () => new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc)
        };
        viewModel.SetSingleSeriesFromSplitData(new AggregateSplitSeriesDto(
            Points: Array.Empty<AggregateSplitPointDto>(),
            CurrentMonthIncome: 0m,
            CurrentMonthExpense: 0m,
            PreviousMonthIncome: null,
            PreviousMonthExpense: null,
            YearToDateIncome: 0m,
            YearToDateExpense: 0m,
            Year: 2026));

        var cut = Render<AggregateBarChart>(parameters => parameters
            .Add(p => p.ViewModel, viewModel));

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(0, handler.RequestCount);
            Assert.Equal(12, viewModel.Data.Count);
            Assert.Equal(24, cut.FindAll(".bar-cell").Count); // upper and lower half-row
        });
    }

    /// <summary>
    /// Fake <see cref="HttpMessageHandler"/> answering with an
    /// <c>AggregateSplitSeriesDto</c> JSON payload: twelve months of the configured window year
    /// (income 100+month, expense -20, June expense -500 producing a negative net month)
    /// plus twelve months of the previous year (income 50, expense -10) as the prior-year
    /// comparison basis.
    /// </summary>
    private sealed class SplitSeriesHandler : HttpMessageHandler
    {
        private readonly int _year;
        private readonly int _skipMonth;
        private readonly bool _zeroPriorIncome;
        private readonly bool _neutrals;

        /// <summary>Number of endpoint requests received by the handler.</summary>
        public int RequestCount { get; private set; }

        /// <summary>
        /// Initializes the handler with the payload parameters.
        /// </summary>
        /// <param name="year">The window year the payload covers.</param>
        /// <param name="skipMonth">Optional month (1–12) omitted from the window-year points.</param>
        /// <param name="zeroPriorIncome">When true the prior-year points carry income 0 so the
        /// prior income sum is zero.</param>
        /// <param name="neutrals">When true every window-year point carries a neutral income of 10
        /// and a neutral expense of -5 (parts of the regular income/expense sums).</param>
        public SplitSeriesHandler(int year = 2025, int skipMonth = 0, bool zeroPriorIncome = false, bool neutrals = false)
        {
            _year = year;
            _skipMonth = skipMonth;
            _zeroPriorIncome = zeroPriorIncome;
            _neutrals = neutrals;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            var priorIncome = _zeroPriorIncome ? 0 : 50;
            var neutralFields = _neutrals ? ",\"neutralIncome\":10,\"neutralExpense\":-5" : string.Empty;
            var points = new List<string>();
            for (var month = 1; month <= 12; month++)
            {
                if (month == _skipMonth) { continue; }
                var income = 100 + month;
                var expense = month == 6 ? -500 : -20;
                points.Add($$"""{"periodStart":"{{_year}}-{{month:D2}}-01T00:00:00Z","income":{{income}},"expense":{{expense}}{{neutralFields}}}""");
            }
            for (var month = 1; month <= 12; month++)
            {
                points.Add($$"""{"periodStart":"{{_year - 1}}-{{month:D2}}-01T00:00:00Z","income":{{priorIncome}},"expense":-10}""");
            }
            var json = "{\"points\":[" + string.Join(",", points) + "],"
                + "\"currentMonthIncome\":0,\"currentMonthExpense\":0,"
                + "\"previousMonthIncome\":null,\"previousMonthExpense\":null,"
                + "\"yearToDateIncome\":1266,\"yearToDateExpense\":-860,\"year\":" + _year + "}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    /// <summary>
    /// Fake <see cref="IStringLocalizer{T}"/> that returns each resource key unchanged (or, for
    /// indexed lookups, the key formatted with the given arguments) so rendered component texts
    /// equal the resource keys.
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
