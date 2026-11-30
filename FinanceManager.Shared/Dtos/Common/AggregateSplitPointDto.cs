namespace FinanceManager.Shared.Dtos.Common;

/// <summary>
/// A single aggregate data point of a split time series: income and expense sums separated by sign.
/// </summary>
/// <param name="PeriodStart">Start date of the aggregation period.</param>
/// <param name="Income">Sum of positive amounts of the period (always &gt;= 0).</param>
/// <param name="Expense">Sum of negative amounts of the period (always &lt;= 0, same sign convention as <see cref="AggregatePointDto.Amount"/>).</param>
/// <returns>The result.</returns>
public sealed record AggregateSplitPointDto(DateTime PeriodStart, decimal Income, decimal Expense);
