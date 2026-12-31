namespace FinanceManager.Domain.Postings;

/// <summary>
/// Calendar interval of the reconciliation period aggregation.
/// </summary>
public enum PostingAggregationInterval
{
    /// <summary>One period per calendar day.</summary>
    Day = 0,

    /// <summary>One period per calendar month (primary reconciliation interval).</summary>
    Month = 1,

    /// <summary>One period per calendar year.</summary>
    Year = 2
}
