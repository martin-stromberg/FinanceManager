namespace FinanceManager.Shared.Dtos.Common;

/// <summary>
/// A single aggregate data point of a split time series: income and expense sums separated by sign.
/// </summary>
/// <param name="PeriodStart">Start date of the aggregation period.</param>
/// <param name="Income">Sum of positive amounts of the period (always &gt;= 0).</param>
/// <param name="Expense">Sum of negative amounts of the period (always &lt;= 0, same sign convention as <see cref="AggregatePointDto.Amount"/>).</param>
/// <param name="NeutralIncome">Sum of positive amounts of the period belonging to value-neutral postings
/// (grouped postings attributed to the Self contact, e.g. internal transfers). These amounts are part
/// of <see cref="Income"/> and may be subtracted by consumers that need value-effective sums.</param>
/// <param name="NeutralExpense">Sum of negative amounts of the period belonging to value-neutral postings
/// (same definition as <see cref="NeutralIncome"/>; part of <see cref="Expense"/>).</param>
/// <returns>The result.</returns>
public sealed record AggregateSplitPointDto(DateTime PeriodStart, decimal Income, decimal Expense, decimal NeutralIncome = 0m, decimal NeutralExpense = 0m);
