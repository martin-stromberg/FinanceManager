namespace FinanceManager.Shared.Dtos.Common;

/// <summary>
/// Response of the split aggregate endpoint: a chronological series of income/expense split points
/// plus the current/previous calendar month sums and year-to-date sums of the current calendar year.
/// </summary>
/// <param name="Points">Chronologically ascending split points of the requested series.</param>
/// <param name="CurrentMonthIncome">Income sum of the current calendar month (always &gt;= 0).</param>
/// <param name="CurrentMonthExpense">Expense sum of the current calendar month (always &lt;= 0).</param>
/// <param name="PreviousMonthIncome">Income sum of the previous calendar month, or <c>null</c> when the previous month has no data.</param>
/// <param name="PreviousMonthExpense">Expense sum of the previous calendar month, or <c>null</c> when the previous month has no data.</param>
/// <param name="YearToDateIncome">Income sum of the current calendar year up to and including today.</param>
/// <param name="YearToDateExpense">Expense sum of the current calendar year up to and including today.</param>
/// <param name="Year">Calendar year the year-to-date sums refer to.</param>
/// <returns>The result.</returns>
public sealed record AggregateSplitSeriesDto(
    IReadOnlyList<AggregateSplitPointDto> Points,
    decimal CurrentMonthIncome,
    decimal CurrentMonthExpense,
    decimal? PreviousMonthIncome,
    decimal? PreviousMonthExpense,
    decimal YearToDateIncome,
    decimal YearToDateExpense,
    int Year);
