using FinanceManager.Domain.Budget.ReportCalculation;
using FinanceManager.Shared.Dtos.Budget;
using Xunit;
using static FinanceManager.Tests.Budget.Domain.BudgetberichtTestFixtures;

namespace FinanceManager.Tests.Budget.Domain;

/// <summary>
/// Tests for <c>Budgetbericht.GetCumulativeResult()</c> (Output phase): interval bucket aggregation.
/// </summary>
public sealed class BudgetberichtTests_CumulativeResult
{
    /// <summary>
    /// Verifies that with a monthly reporting interval, each month of the report gets its own bucket
    /// labeled "MM/yyyy" and carries the monthly rule's amount unchanged - the baseline case before
    /// any cross-month aggregation is involved.
    /// </summary>
    [Fact]
    public void GetCumulativeResult_AggregatesByMonth()
    {
        var purpose = CreatePurpose("Rent", BudgetSourceType.Contact, Guid.NewGuid());
        var rule = CreatePurposeRule(purpose.Id, -500m, BudgetIntervalType.Monthly, new DateOnly(2026, 1, 1));

        var budgetbericht = new Budgetbericht(new DateOnly(2026, 1, 1), 3, BudgetReportInterval.Month, BudgetReportDateBasis.BookingDate);
        budgetbericht.SetPlanung(Array.Empty<BudgetCategoryDto>(), new[] { purpose }, new[] { rule });
        budgetbericht.Finish();

        var buckets = budgetbericht.GetCumulativeResult();

        Assert.Equal(3, (buckets).Count());
        Assert.Equal(new[] { "01/2026", "02/2026", "03/2026" }, buckets.Select(b => b.IntervalLabel));
        Assert.All(buckets, b => Assert.True(b.BudgetedAmount == -500m));
    }

    /// <summary>
    /// Verifies that with a quarterly reporting interval, a monthly rule's amount is summed across the
    /// three months belonging to each quarter into a single "QN/yyyy" bucket, rather than being reported
    /// per month or averaged.
    /// </summary>
    [Fact]
    public void GetCumulativeResult_AggregatesByQuarter()
    {
        var purpose = CreatePurpose("Rent", BudgetSourceType.Contact, Guid.NewGuid());
        var rule = CreatePurposeRule(purpose.Id, -500m, BudgetIntervalType.Monthly, new DateOnly(2026, 1, 1));

        var budgetbericht = new Budgetbericht(new DateOnly(2026, 1, 1), 6, BudgetReportInterval.Quarter, BudgetReportDateBasis.BookingDate);
        budgetbericht.SetPlanung(Array.Empty<BudgetCategoryDto>(), new[] { purpose }, new[] { rule });
        budgetbericht.Finish();

        var buckets = budgetbericht.GetCumulativeResult();

        Assert.Equal(2, (buckets).Count());
        Assert.Equal(new[] { "Q1/2026", "Q2/2026" }, buckets.Select(b => b.IntervalLabel));
        TestAssert.WithContext("each quarter bucket sums 3 monthly occurrences of -500", () => Assert.All(buckets, b => Assert.True(b.BudgetedAmount == -1500m)));
    }

    /// <summary>
    /// Verifies that with a yearly reporting interval, a report period spanning a calendar-year boundary
    /// (Nov 2025 - Feb 2026) is split into buckets keyed by actual calendar year - each getting only the
    /// months that fall within it (two months each) - rather than one bucket per report-relative year.
    /// </summary>
    [Fact]
    public void GetCumulativeResult_AggregatesByYear()
    {
        var purpose = CreatePurpose("Rent", BudgetSourceType.Contact, Guid.NewGuid());
        var rule = CreatePurposeRule(purpose.Id, -500m, BudgetIntervalType.Monthly, new DateOnly(2025, 11, 1));

        var budgetbericht = new Budgetbericht(new DateOnly(2025, 11, 1), 4, BudgetReportInterval.Year, BudgetReportDateBasis.BookingDate);
        budgetbericht.SetPlanung(Array.Empty<BudgetCategoryDto>(), new[] { purpose }, new[] { rule });
        budgetbericht.Finish();

        var buckets = budgetbericht.GetCumulativeResult();

        Assert.Equal(2, (buckets).Count());
        var bucket2025 = buckets.Single(b => b.IntervalLabel == "2025");
        var bucket2026 = buckets.Single(b => b.IntervalLabel == "2026");
        TestAssert.WithContext("Nov + Dec 2025", () => Assert.Equal(-1000m, bucket2025.BudgetedAmount));
        TestAssert.WithContext("Jan + Feb 2026", () => Assert.Equal(-1000m, bucket2026.BudgetedAmount));
    }

    /// <summary>
    /// Verifies that a bucket's <c>Deviation</c> and <c>DeviationPercentage</c> reflect the gap between
    /// budgeted and actual amount for that specific bucket (here: 50 of 500, i.e. 10%), confirming the
    /// deviation is computed per bucket rather than only on the overall report total.
    /// </summary>
    [Fact]
    public void GetCumulativeResult_CalculatesDeviationAndPercentagePerBucket()
    {
        var contactId = Guid.NewGuid();
        var purpose = CreatePurpose("Rent", BudgetSourceType.Contact, contactId);
        var rule = CreatePurposeRule(purpose.Id, -500m, BudgetIntervalType.Monthly, new DateOnly(2026, 1, 1));

        var budgetbericht = new Budgetbericht(new DateOnly(2026, 1, 1), 1, BudgetReportInterval.Month, BudgetReportDateBasis.BookingDate);
        budgetbericht.SetPlanung(Array.Empty<BudgetCategoryDto>(), new[] { purpose }, new[] { rule });
        budgetbericht.AddPosting(CreateContactPosting(-450m, new DateTime(2026, 1, 5), contactId), BudgetReportDateBasis.BookingDate);
        budgetbericht.Finish();

        var bucket = budgetbericht.GetCumulativeResult().Single();

        Assert.Equal(50m, bucket.Deviation);
        Assert.Equal(10m, bucket.DeviationPercentage);
    }

    /// <summary>
    /// Verifies that a posting which matches no purpose or category (routed as unbudgeted) still counts
    /// toward the bucket's <c>ActualAmount</c> - the cumulative view must reflect all real money movement,
    /// not only the postings that were successfully matched to a budget expectation.
    /// </summary>
    [Fact]
    public void GetCumulativeResult_IncludesUnbudgetedPostings_InActualAmount()
    {
        var budgetbericht = new Budgetbericht(new DateOnly(2026, 1, 1), 1, BudgetReportInterval.Month, BudgetReportDateBasis.BookingDate);
        budgetbericht.SetPlanung(Array.Empty<BudgetCategoryDto>(), Array.Empty<BudgetPurposeDto>(), Array.Empty<BudgetRuleDto>());
        budgetbericht.AddPosting(CreateUnattributedPosting(-25m, new DateTime(2026, 1, 5)), BudgetReportDateBasis.BookingDate);
        budgetbericht.Finish();

        var bucket = budgetbericht.GetCumulativeResult().Single();

        Assert.Equal(-25m, bucket.ActualAmount);
    }
}
