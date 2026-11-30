namespace FinanceManager.Web.ViewModels.Common
{
    /// <summary>
    /// Data contract kind of the aggregate bar chart: single value per time point (legacy/default),
    /// multiple values per time point (multi-series, opt-in) or a single net series derived from a
    /// split income/expense response.
    /// </summary>
    public enum ChartDataKind
    {
        /// <summary>
        /// One value per time point (<c>TimeSeriesPoint.Amount</c>) — the existing behaviour.
        /// </summary>
        SingleSeries,

        /// <summary>
        /// Multiple values per time point (<c>TimeSeriesPoint.Amounts</c>) rendered as opposing
        /// positive/negative bars, plus legend and total rows.
        /// </summary>
        MultiSeries,

        /// <summary>
        /// Deserializes an <see cref="FinanceManager.Shared.Dtos.Common.AggregateSplitSeriesDto"/>
        /// response and fills the calendar-year window (the previous year when the current month is
        /// January) up to twelve monthly points, rendered as single net bars (<c>Amount</c>, no
        /// <c>Amounts</c>) plus total rows — without a legend.
        /// </summary>
        SingleSeriesFromSplit
    }

    /// <summary>
    /// A legend entry of a multi-series chart. The order of legend items matches the order of
    /// values inside <c>TimeSeriesPoint.Amounts</c>.
    /// </summary>
    /// <param name="Title">Already localized series title.</param>
    /// <param name="Color">CSS color of the series bars.</param>
    /// <returns>The result.</returns>
    public sealed record ChartLegendItem(string Title, string Color);

    /// <summary>
    /// A total/aggregate value rendered under the chart (e.g. year-to-date sums).
    /// </summary>
    /// <param name="Title">Already localized title (may contain the year).</param>
    /// <param name="IconSymbol">Optional sprite symbol id displayed before the title.</param>
    /// <param name="Value">Already formatted display value.</param>
    /// <param name="ValueTone">Semantic color tone of the value.</param>
    /// <param name="InfoText">Optional secondary text displayed under the value.</param>
    /// <returns>The result.</returns>
    public sealed record ChartTotalItem(string Title, string? IconSymbol, string Value, InfoValueTone ValueTone = InfoValueTone.Neutral, string? InfoText = null);
}
