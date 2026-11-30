namespace FinanceManager.Web.ViewModels.Common
{
    /// <summary>
    /// View model that loads and holds aggregated time-series data for rendering a bar chart component.
    /// </summary>
    public sealed class AggregateBarChartViewModel : BaseViewModel
    {
        private readonly HttpClient _http;
        private readonly string _endpointBase;
        private readonly int? _take;
        private readonly int? _maxYearsBack;
        private readonly string _title;

        /// <summary>
        /// Initializes a new instance of the <see cref="AggregateBarChartViewModel"/> class.
        /// </summary>
        /// <param name="services">Service provider used to resolve dependencies (must provide <see cref="HttpClient"/>).</param>
        /// <param name="endpointBase">Base endpoint URL used to fetch the time series data. May be empty or null, in which case loading is a no-op.</param>
        /// <param name="title">Optional chart title.</param>
        /// <param name="take">Optional maximum number of points to request from the API.</param>
        /// <param name="maxYearsBack">Optional maximum number of years to include in the response.</param>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="HttpClient"/> cannot be resolved from <paramref name="services"/>.</exception>
        public AggregateBarChartViewModel(IServiceProvider services, string endpointBase, string? title = null, int? take = null, int? maxYearsBack = null)
            : base(services)
        {
            _http = services.GetRequiredService<HttpClient>();
            _endpointBase = endpointBase ?? string.Empty;
            _title = title ?? string.Empty;
            _take = take;
            _maxYearsBack = maxYearsBack;
            Data = new List<TimeSeriesPoint>();
            // defaults matching previous component defaults
            PositiveColor = "#2d6cdf";
            NegativeColor = "#c94";
            AxisColor = "#555";
            HideIntervalSelector = false;
            InitialPeriod = "Month";
            AutoFit = true;
            MaxVisibleLabels = 18;
            Compact = false;
            BarsHeightPx = null;
        }

        /// <summary>
        /// Chart title displayed in the UI.
        /// </summary>
        public override string Title => _title;

        /// <summary>
        /// Color used to render positive bars (hex string).
        /// </summary>
        public string PositiveColor { get; set; }

        /// <summary>
        /// Color used to render negative bars (hex string).
        /// </summary>
        public string NegativeColor { get; set; }

        /// <summary>
        /// Color used for chart axis and tick marks (hex string).
        /// </summary>
        public string AxisColor { get; set; }

        /// <summary>
        /// Optional maximum number of items to request from the API.
        /// </summary>
        public int? Take => _take;

        /// <summary>
        /// Optional maximum number of years to include in the response.
        /// </summary>
        public int? MaxYearsBack => _maxYearsBack;

        /// <summary>
        /// When true the UI hides the interval selector control.
        /// </summary>
        public bool HideIntervalSelector { get; set; }

        /// <summary>
        /// Initial period string (e.g. "Month", "Quarter").
        /// </summary>
        public string? InitialPeriod { get; set; }

        /// <summary>
        /// When true the chart attempts to auto-fit labels and scaling.
        /// </summary>
        public bool AutoFit { get; set; }

        /// <summary>
        /// Maximum number of visible labels on the x-axis before simplification occurs.
        /// </summary>
        public int MaxVisibleLabels { get; set; }

        /// <summary>
        /// When true a compact rendering mode is used.
        /// </summary>
        public bool Compact { get; set; }

        /// <summary>
        /// Optional fixed bar height in pixels. When <c>null</c> a responsive height is used.
        /// </summary>
        public int? BarsHeightPx { get; set; }

        /// <summary>
        /// Data contract kind of the chart. <see cref="ChartDataKind.SingleSeries"/> (default) loads a flat
        /// list of aggregate points; <see cref="ChartDataKind.MultiSeries"/> deserializes an
        /// <see cref="FinanceManager.Shared.Dtos.Common.AggregateSplitSeriesDto"/> response and renders
        /// opposing positive/negative series plus legend and total rows (opt-in).
        /// </summary>
        public ChartDataKind DataKind { get; set; } = ChartDataKind.SingleSeries;

        /// <summary>
        /// Legend entries of a multi-series chart (order matches <see cref="TimeSeriesPoint.Amounts"/>).
        /// Set by <see cref="LoadAsync(string)"/> in multi mode; <c>null</c> for single series.
        /// </summary>
        public IReadOnlyList<ChartLegendItem>? Legend { get; private set; }

        /// <summary>
        /// Total rows rendered under a multi-series chart (e.g. year-to-date sums).
        /// Set by <see cref="LoadAsync(string)"/> in multi mode; <c>null</c> for single series.
        /// </summary>
        public IReadOnlyList<ChartTotalItem>? Totals { get; private set; }

        /// <summary>
        /// Resource keys of the series titles used to build <see cref="Legend"/> in multi mode.
        /// Defaults to income/expense.
        /// </summary>
        public IReadOnlyList<string> SeriesTitleResourceKeys { get; set; } = new[] { "Chart_Legend_Income", "Chart_Legend_Expense" };

        /// <summary>
        /// Resource keys of the two total titles used to build <see cref="Totals"/> in multi mode;
        /// <c>{0}</c> is replaced by the calendar year. Defaults to year-to-date income/expense.
        /// </summary>
        public IReadOnlyList<string> TotalTitleResourceKeys { get; set; } = new[] { "Chart_Total_YearIncome", "Chart_Total_YearExpense" };

        // Loading is inherited from BaseViewModel (protected set) - no local redeclaration needed.

        /// <summary>
        /// True when the loaded data contains points from more than one year.
        /// </summary>
        public bool MultipleYears { get; private set; }

        /// <summary>
        /// The loaded time series data points used by the chart component.
        /// </summary>
        public IReadOnlyList<TimeSeriesPoint> Data { get; private set; }

        /// <summary>
        /// Represents a single time series data point (start of period and aggregated amount).
        /// </summary>
        /// <param name="PeriodStart">Start date/time of the period.</param>
        /// <param name="Amount">Aggregated amount for the period (net amount — sum of <see cref="Amounts"/> in multi mode).</param>
        /// <returns>The result.</returns>
        public record TimeSeriesPoint(DateTime PeriodStart, decimal Amount)
        {
            /// <summary>
            /// Optional per-series values of the point (multi-series mode). Order matches the chart legend.
            /// When <c>null</c> the point is a single-series point rendered from <see cref="Amount"/>.
            /// </summary>
            public IReadOnlyList<decimal>? Amounts { get; init; }

            /// <summary>
            /// Optional short axis label overriding the default period-based formatting.
            /// </summary>
            public string? ShortLabel { get; init; }

            /// <summary>
            /// Optional long text used as tooltip (e.g. with the individual series values).
            /// </summary>
            public string? LongText { get; init; }
        }

        /// <summary>
        /// Loads time series data for the specified period from the configured endpoint and updates <see cref="Data"/>
        /// </summary>
        /// <param name="period">Period identifier used by the API (e.g. "Month" or "Quarter").</param>
        /// <returns>A task that completes when the load operation has finished. On failure the <see cref="Data"/> collection is cleared.</returns>
        public async Task LoadAsync(string period)
        {
            if (string.IsNullOrWhiteSpace(_endpointBase)) return;
            Loading = true; RaiseStateChanged();
            try
            {
                // Clear the multi-series chrome up front so a failed/empty reload or a single-series
                // load never shows a stale legend or totals row of the previous data set.
                Legend = null;
                Totals = null;
                var url = _endpointBase.Contains('?') ? $"{_endpointBase}&period={period}" : $"{_endpointBase}?period={period}";
                if (_take.HasValue && _take.Value > 0) url += $"&take={_take.Value}";
                if (_maxYearsBack.HasValue && _maxYearsBack.Value > 0) url += $"&maxYearsBack={_maxYearsBack.Value}";
                var resp = await _http.GetAsync(url);
                if (resp.IsSuccessStatusCode)
                {
                    if (DataKind == ChartDataKind.MultiSeries)
                    {
                        await LoadMultiSeriesAsync(resp);
                    }
                    else
                    {
                        var list = await resp.Content.ReadFromJsonAsync<List<TimeSeriesResponse>>() ?? new List<TimeSeriesResponse>();
                        var pts = list.Select(x => new TimeSeriesPoint(x.PeriodStart, x.Amount)).ToList();
                        Data = pts;
                        MultipleYears = Data.Select(d => d.PeriodStart.Year).Distinct().Skip(1).Any();
                    }
                }
                else
                {
                    Data = new List<TimeSeriesPoint>();
                    MultipleYears = false;
                }
            }
            catch
            {
                Data = new List<TimeSeriesPoint>();
                MultipleYears = false;
            }
            finally
            {
                Loading = false; RaiseStateChanged();
            }
        }

        /// <summary>
        /// Deserializes an <see cref="FinanceManager.Shared.Dtos.Common.AggregateSplitSeriesDto"/> response,
        /// maps the points onto multi-series <see cref="TimeSeriesPoint"/>s and populates <see cref="Legend"/>
        /// and <see cref="Totals"/>.
        /// </summary>
        /// <param name="resp">Successful HTTP response of the split endpoint.</param>
        /// <returns>A task that completes when the data has been mapped.</returns>
        private async Task LoadMultiSeriesAsync(HttpResponseMessage resp)
        {
            var dto = await resp.Content.ReadFromJsonAsync<FinanceManager.Shared.Dtos.Common.AggregateSplitSeriesDto>();
            if (dto == null)
            {
                Data = new List<TimeSeriesPoint>();
                MultipleYears = false;
                return;
            }

            var culture = System.Globalization.CultureInfo.CurrentUICulture;
            var incomeTitle = ResolveTitle(SeriesTitleResourceKeys, 0, "Income");
            var expenseTitle = ResolveTitle(SeriesTitleResourceKeys, 1, "Expense");

            var pts = dto.Points.Select(p =>
            {
                var monthName = culture.DateTimeFormat.GetAbbreviatedMonthName(p.PeriodStart.Month);
                var longText = string.Format(culture, "{0}: {1} {2} · {3} {4}",
                    p.PeriodStart.ToString("d", culture),
                    incomeTitle, p.Income.ToString("N2", culture),
                    expenseTitle, p.Expense.ToString("N2", culture));
                return new TimeSeriesPoint(p.PeriodStart, p.Income + p.Expense)
                {
                    Amounts = new[] { p.Income, p.Expense },
                    ShortLabel = monthName,
                    LongText = longText
                };
            }).ToList();

            Data = pts;
            MultipleYears = Data.Select(d => d.PeriodStart.Year).Distinct().Skip(1).Any();
            if (MultipleYears)
            {
                // Add the year to short labels when the series spans multiple years (same rule as the
                // default month formatting: year suffix on January and on multi-year series).
                Data = Data.Select(p => p with
                {
                    ShortLabel = string.Concat(p.ShortLabel, " ", p.PeriodStart.ToString("yy", culture))
                }).ToList();
            }

            Legend = new[]
            {
                new ChartLegendItem(incomeTitle, PositiveColor),
                new ChartLegendItem(expenseTitle, NegativeColor)
            };

            var incomeTotalTitle = FormatYearTitle(TotalTitleResourceKeys, 0, dto.Year);
            var expenseTotalTitle = FormatYearTitle(TotalTitleResourceKeys, 1, dto.Year);
            Totals = new[]
            {
                new ChartTotalItem(incomeTotalTitle, null, dto.YearToDateIncome.ToString("N2", culture), InfoValueTone.Positive),
                new ChartTotalItem(expenseTotalTitle, null, dto.YearToDateExpense.ToString("N2", culture), InfoValueTone.Negative)
            };
        }

        private string ResolveTitle(IReadOnlyList<string> keys, int index, string fallback)
        {
            var key = keys.Count > index ? keys[index] : null;
            if (string.IsNullOrWhiteSpace(key)) { return fallback; }
            var localized = Localizer?[key];
            return localized != null && !localized.ResourceNotFound && !string.IsNullOrWhiteSpace(localized.Value) ? localized.Value : key;
        }

        private string FormatYearTitle(IReadOnlyList<string> keys, int index, int year)
        {
            var template = ResolveTitle(keys, index, "Year total {0}");
            return string.Format(System.Globalization.CultureInfo.CurrentUICulture, template, year);
        }

        private sealed class TimeSeriesResponse { public DateTime PeriodStart { get; set; } public decimal Amount { get; set; } }
    }
}
