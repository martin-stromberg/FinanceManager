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
        /// opposing positive/negative series plus legend and total rows (opt-in);
        /// <see cref="ChartDataKind.SingleSeriesFromSplit"/> reads the same split response but renders one
        /// signed net bar per month of a calendar-year window (January shows the previous year) plus
        /// totals — without legend and without the opposing series of <see cref="ChartDataKind.MultiSeries"/>.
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

        /// <summary>
        /// Resource key of the format used for the optional <c>ChartTotalItem.InfoText</c> of
        /// <see cref="Totals"/>; <c>{0}</c> is replaced by the percent change vs. the comparison
        /// period. Defaults to the year-over-year format.
        /// </summary>
        public string TotalInfoResourceKey { get; set; } = "Chart_Total_Info_VsPriorYear";

        /// <summary>
        /// Optional sprite symbol id rendered next to the chart title when <see cref="RenderAsPanel"/>
        /// is enabled (<c>icons/sprite.svg#{TitleIcon}</c>).
        /// </summary>
        public string? TitleIcon { get; set; }

        /// <summary>
        /// When true the chart component wraps its content in a panel container including a header
        /// row (icon + title).
        /// </summary>
        public bool RenderAsPanel { get; set; }

        /// <summary>
        /// When true the chart opts into container-query based bar thinning on narrow widths instead
        /// of horizontal scrolling: below 30 rem container width every second bar cell and its label
        /// is hidden (the last position always stays visible — seven of twelve months), below 18 rem
        /// only every third position plus the last remains (four of twelve months); gaps, bars and
        /// the label font additionally shrink. When false the bar track keeps its horizontal
        /// scroll container so all data points stay reachable.
        /// </summary>
        public bool ThinBarsOnNarrow { get; set; }

        /// <summary>
        /// Optional sprite symbol ids per <see cref="Totals"/> index (e.g. download/upload for
        /// income/expense totals). Missing or short lists leave the icon empty.
        /// </summary>
        public IReadOnlyList<string?> TotalIconSymbols { get; set; } = [];

        /// <summary>
        /// Time seam used to determine the reference date of the calendar-year window in
        /// <see cref="ChartDataKind.SingleSeriesFromSplit"/> mode. Defaults to
        /// <see cref="DateTime.UtcNow"/>; tests may replace it to make the January→previous-year
        /// branch deterministic.
        /// </summary>
        /// <value>Provider returning the reference instant; defaults to <see cref="DateTime.UtcNow"/>.</value>
        public Func<DateTime> UtcNowProvider { get; set; } = () => DateTime.UtcNow;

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
        /// True after a successful load or an externally supplied complete data set, even when that
        /// data set contains no points. The component uses this state to avoid repeating an already
        /// answered request merely because the rendered series is empty.
        /// </summary>
        public bool HasLoadedData { get; private set; }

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
                    else if (DataKind == ChartDataKind.SingleSeriesFromSplit)
                    {
                        await LoadSingleSeriesFromSplitAsync(resp);
                    }
                    else
                    {
                        var list = await resp.Content.ReadFromJsonAsync<List<TimeSeriesResponse>>() ?? new List<TimeSeriesResponse>();
                        var pts = list.Select(x => new TimeSeriesPoint(x.PeriodStart, x.Amount)).ToList();
                        Data = pts;
                        MultipleYears = Data.Select(d => d.PeriodStart.Year).Distinct().Skip(1).Any();
                    }
                    HasLoadedData = true;
                }
                else
                {
                    Data = new List<TimeSeriesPoint>();
                    MultipleYears = false;
                    HasLoadedData = false;
                }
            }
            catch
            {
                Data = new List<TimeSeriesPoint>();
                MultipleYears = false;
                HasLoadedData = false;
            }
            finally
            {
                Loading = false; RaiseStateChanged();
            }
        }

        /// <summary>
        /// Supplies an already loaded split series in <see cref="ChartDataKind.SingleSeriesFromSplit"/> mode.
        /// Cards that need the same response for their key figures use this method to share the one
        /// canonical result with the embedded chart instead of issuing a second identical API request.
        /// The mapping is exactly the same as after a successful HTTP load.
        /// </summary>
        /// <param name="dto">Complete split-series response.</param>
        /// <exception cref="InvalidOperationException">Thrown when the chart is not in split-single-series mode.</exception>
        public void SetSingleSeriesFromSplitData(FinanceManager.Shared.Dtos.Common.AggregateSplitSeriesDto dto)
        {
            if (DataKind != ChartDataKind.SingleSeriesFromSplit)
            {
                throw new InvalidOperationException("Preloaded split data is only valid in SingleSeriesFromSplit mode.");
            }
            ArgumentNullException.ThrowIfNull(dto);
            ApplySingleSeriesFromSplitData(dto);
            HasLoadedData = true;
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
                new ChartTotalItem(incomeTotalTitle, TotalIcon(0), dto.YearToDateIncome.ToString("N2", culture), InfoValueTone.Positive),
                new ChartTotalItem(expenseTotalTitle, TotalIcon(1), dto.YearToDateExpense.ToString("N2", culture), InfoValueTone.Negative)
            };
        }

        /// <summary>
        /// Deserializes an <see cref="FinanceManager.Shared.Dtos.Common.AggregateSplitSeriesDto"/> response
        /// and maps it onto a fixed twelve-month calendar-year window of single-series
        /// <see cref="TimeSeriesPoint"/>s (net amount <c>Income + Expense</c>, missing months filled
        /// with 0) plus <see cref="Totals"/> summed from the window points. The reference date comes
        /// from <see cref="UtcNowProvider"/>; when the current month is January the window covers the
        /// previous calendar year so the chart never shows eleven empty months. No legend is produced.
        /// </summary>
        /// <param name="resp">Successful HTTP response of the split endpoint.</param>
        /// <returns>A task that completes when the data has been mapped.</returns>
        private async Task LoadSingleSeriesFromSplitAsync(HttpResponseMessage resp)
        {
            var dto = await resp.Content.ReadFromJsonAsync<FinanceManager.Shared.Dtos.Common.AggregateSplitSeriesDto>();
            if (dto == null)
            {
                Data = new List<TimeSeriesPoint>();
                MultipleYears = false;
                return;
            }

            ApplySingleSeriesFromSplitData(dto);
        }

        /// <summary>
        /// Maps a split-series DTO onto the fixed twelve-month calendar-year window used by
        /// <see cref="ChartDataKind.SingleSeriesFromSplit"/>.
        /// </summary>
        /// <param name="dto">Split-series response to map.</param>
        private void ApplySingleSeriesFromSplitData(FinanceManager.Shared.Dtos.Common.AggregateSplitSeriesDto dto)
        {
            var culture = System.Globalization.CultureInfo.CurrentUICulture;
            var now = UtcNowProvider();
            var referenceYear = now.Month == 1 ? now.Year - 1 : now.Year;
            var incomeTitle = ResolveTitle(SeriesTitleResourceKeys, 0, "Income");
            var expenseTitle = ResolveTitle(SeriesTitleResourceKeys, 1, "Expense");

            var pts = new List<TimeSeriesPoint>(12);
            var incomeSum = 0m;
            var expenseSum = 0m;
            for (var month = 1; month <= 12; month++)
            {
                var periodStart = new DateTime(referenceYear, month, 1, 0, 0, 0, DateTimeKind.Utc);
                var p = dto.Points.FirstOrDefault(x => x.PeriodStart.Year == referenceYear && x.PeriodStart.Month == month);
                var income = p?.Income ?? 0m;
                var expense = p?.Expense ?? 0m;
                // Value-neutral postings (internal transfers via the Self contact) are part of the
                // bar sums but excluded from the year totals.
                incomeSum += income - (p?.NeutralIncome ?? 0m);
                expenseSum += expense - (p?.NeutralExpense ?? 0m);

                var monthName = culture.DateTimeFormat.GetAbbreviatedMonthName(month);
                var shortLabel = month == 1
                    ? string.Concat(monthName, " ", periodStart.ToString("yy", culture))
                    : monthName;
                var longText = string.Format(culture, "{0}: {1} {2} · {3} {4}",
                    periodStart.ToString("d", culture),
                    incomeTitle, income.ToString("N2", culture),
                    expenseTitle, expense.ToString("N2", culture));
                pts.Add(new TimeSeriesPoint(periodStart, income + expense)
                {
                    Amounts = null,
                    ShortLabel = shortLabel,
                    LongText = longText
                });
            }

            Data = pts;
            MultipleYears = false;
            Legend = null;

            // Prior-year comparison basis: the twelve months before the window, taken from the same
            // response (the take window covers them). A missing prior year or a zero prior sum yields
            // no info text — no percentage on a zero base (same rule as the key-figure box).
            var priorYear = referenceYear - 1;
            var priorPoints = dto.Points.Where(x => x.PeriodStart.Year == priorYear).ToList();
            var priorIncomeSum = priorPoints.Count > 0 ? priorPoints.Sum(x => x.Income - x.NeutralIncome) : 0m;
            var priorExpenseSum = priorPoints.Count > 0 ? priorPoints.Sum(x => x.Expense - x.NeutralExpense) : 0m;
            var incomeInfo = priorPoints.Count > 0 && priorIncomeSum != 0m
                ? FormatPriorYearInfo(incomeSum, priorIncomeSum, culture)
                : null;
            var expenseInfo = priorPoints.Count > 0 && priorExpenseSum != 0m
                ? FormatPriorYearInfo(expenseSum, priorExpenseSum, culture)
                : null;

            Totals = new[]
            {
                new ChartTotalItem(FormatYearTitle(TotalTitleResourceKeys, 0, referenceYear),
                    TotalIcon(0), incomeSum.ToString("N2", culture), InfoValueTone.Positive, incomeInfo),
                new ChartTotalItem(FormatYearTitle(TotalTitleResourceKeys, 1, referenceYear),
                    TotalIcon(1), expenseSum.ToString("N2", culture), InfoValueTone.Negative, expenseInfo)
            };
        }

        private string FormatPriorYearInfo(decimal windowSum, decimal priorSum, System.Globalization.CultureInfo culture)
        {
            var pct = Math.Round((windowSum - priorSum) / Math.Abs(priorSum) * 100m, 1);
            var pctText = (pct > 0m ? "+" : string.Empty) + pct.ToString("0.0", culture) + " %";
            var format = ResolveTitle(new[] { TotalInfoResourceKey }, 0, "{0} vs. previous year");
            return string.Format(culture, format, pctText);
        }

        private string? TotalIcon(int index)
            => index < TotalIconSymbols.Count ? TotalIconSymbols[index] : null;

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
