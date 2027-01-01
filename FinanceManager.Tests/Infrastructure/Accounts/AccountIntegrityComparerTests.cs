using FinanceManager.Domain.Postings;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using System;
using System.Linq;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Accounts
{
    /// <summary>
    /// Verifies the exact three-level comparison of <see cref="AccountIntegrityComparer"/>:
    /// per period and date kind, without tolerance, without netting of perpendicular errors,
    /// and with the established valuta fallback.
    /// </summary>
    public sealed class AccountIntegrityComparerTests
    {
        private static readonly DateTime _jan = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _jan15 = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Verifies that consistent data produces no deviation at all.
        /// </summary>
        [Fact]
        public void Compare_ShouldReportNothing_WhenDataIsConsistent()
        {
            var postings = new[] { new AccountIntegrityComparer.PostingRow(_jan15, DateTime.MinValue, 100m) };
            var rows = new[]
            {
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Month, _jan, 100m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Quarter, _jan, 100m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.HalfYear, _jan, 100m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Year, _jan, 100m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Valuta, AggregatePeriod.Month, _jan, 100m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Valuta, AggregatePeriod.Quarter, _jan, 100m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Valuta, AggregatePeriod.HalfYear, _jan, 100m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Valuta, AggregatePeriod.Year, _jan, 100m, Guid.NewGuid())
            };
            var deviations = AccountIntegrityComparer.CompareAggregates(postings, rows);
            Assert.Empty(deviations);
        }

        /// <summary>
        /// Verifies that a wrong period amount is detected exactly once, for the diverging combination only.
        /// </summary>
        [Fact]
        public void Compare_ShouldReportDeviation_WhenPeriodValueDiverges()
        {
            var postings = new[] { new AccountIntegrityComparer.PostingRow(_jan15, DateTime.MinValue, 100m) };
            var rows = new[]
            {
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Month, _jan, 99m, Guid.NewGuid())
            };
            var deviations = AccountIntegrityComparer.CompareAggregates(postings, rows);
            var wrong = Assert.Single(deviations, d => d.Kind == AggregateDeviationKind.WrongAmount);
            Assert.Equal(99m, wrong.PreviousAmount);
            Assert.Equal(100m, wrong.NewAmount);
        }

        /// <summary>
        /// Verifies that missing rows are reported with a null previous amount, never zero.
        /// </summary>
        [Fact]
        public void Compare_ShouldReportMissing_WhenRowIsAbsent()
        {
            var postings = new[] { new AccountIntegrityComparer.PostingRow(_jan15, DateTime.MinValue, 100m) };
            var deviations = AccountIntegrityComparer.CompareAggregates(postings, Array.Empty<AccountIntegrityComparer.AggregateRow>());
            Assert.Equal(8, deviations.Count);
            Assert.All(deviations, d =>
            {
                Assert.Equal(AggregateDeviationKind.Missing, d.Kind);
                Assert.Null(d.PreviousAmount);
                Assert.Equal(100m, d.NewAmount);
            });
        }

        /// <summary>
        /// Verifies that a surplus row with a non-zero amount is reported, while a zero row without
        /// postings is no deviation because it arises regularly from posting and reversal.
        /// </summary>
        [Fact]
        public void Compare_ShouldReportSurplus_WhenRowIsNotRequired()
        {
            var rows = new[]
            {
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Month, _jan, 50m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Quarter, _jan, 0m, Guid.NewGuid())
            };
            var deviations = AccountIntegrityComparer.CompareAggregates(Array.Empty<AccountIntegrityComparer.PostingRow>(), rows);
            var surplus = Assert.Single(deviations);
            Assert.Equal(AggregateDeviationKind.Surplus, surplus.Kind);
            Assert.Equal(50m, surplus.PreviousAmount);
            Assert.Equal(0m, surplus.NewAmount);
        }

        /// <summary>
        /// Verifies that perpendicular errors in different periods are not netted against each other.
        /// </summary>
        [Fact]
        public void Compare_ShouldReportDeviation_WhenPeriodErrorsCancelOut()
        {
            var postings = new[]
            {
                new AccountIntegrityComparer.PostingRow(_jan15, DateTime.MinValue, 100m),
                new AccountIntegrityComparer.PostingRow(_jan15.AddDays(1), DateTime.MinValue, -100m)
            };
            // postings cancel to zero for the year but both months are January — use two different months instead
            var postings2 = new[]
            {
                new AccountIntegrityComparer.PostingRow(_jan15, DateTime.MinValue, 100m),
                new AccountIntegrityComparer.PostingRow(new DateTime(2025, 2, 15, 0, 0, 0, DateTimeKind.Utc), DateTime.MinValue, -100m)
            };
            var rows = new[]
            {
                // January row correct (+100), February row wrong (says 0 net effect, but should be -100)
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Month, _jan, 100m, Guid.NewGuid()),
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Month, new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc), 0m, Guid.NewGuid())
            };
            var deviations = AccountIntegrityComparer.CompareAggregates(postings2, rows);
            Assert.Contains(deviations, d => d.Kind == AggregateDeviationKind.WrongAmount && d.PeriodStart == new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            Assert.DoesNotContain(deviations, d => d.PeriodStart == _jan && d.Period == AggregatePeriod.Month && d.DateKind == AggregateDateKind.Booking);
        }

        /// <summary>
        /// Verifies that a single cent of difference is detected: exact comparison without tolerance.
        /// </summary>
        [Fact]
        public void Compare_ShouldBeExact_WhenDifferenceIsOneCent()
        {
            var postings = new[] { new AccountIntegrityComparer.PostingRow(_jan15, DateTime.MinValue, 100.00m) };
            var rows = new[]
            {
                new AccountIntegrityComparer.AggregateRow(AggregateDateKind.Booking, AggregatePeriod.Month, _jan, 100.01m, Guid.NewGuid())
            };
            var deviations = AccountIntegrityComparer.CompareAggregates(postings, rows);
            Assert.Contains(deviations, d => d.Kind == AggregateDeviationKind.WrongAmount);
        }

        /// <summary>
        /// Verifies the valuta fallback: a valuta date of <see cref="DateTime.MinValue"/> aggregates on the booking date.
        /// </summary>
        [Fact]
        public void Compare_ShouldUseBookingDate_WhenValutaIsMinValue()
        {
            var postings = new[] { new AccountIntegrityComparer.PostingRow(_jan15, DateTime.MinValue, 100m) };
            var deviations = AccountIntegrityComparer.CompareAggregates(postings, Array.Empty<AccountIntegrityComparer.AggregateRow>());
            Assert.Contains(deviations, d => d.DateKind == AggregateDateKind.Valuta && d.Period == AggregatePeriod.Month && d.PeriodStart == _jan);
        }

        /// <summary>
        /// Verifies that a distinct valuta date aggregates into its own period.
        /// </summary>
        [Fact]
        public void Compare_ShouldUseValutaDate_WhenValutaIsSet()
        {
            var valuta = new DateTime(2025, 3, 5, 0, 0, 0, DateTimeKind.Utc);
            var postings = new[] { new AccountIntegrityComparer.PostingRow(_jan15, valuta, 100m) };
            var deviations = AccountIntegrityComparer.CompareAggregates(postings, Array.Empty<AccountIntegrityComparer.AggregateRow>());
            Assert.Contains(deviations, d => d.DateKind == AggregateDateKind.Valuta && d.Period == AggregatePeriod.Month && d.PeriodStart == new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc));
            Assert.Contains(deviations, d => d.DateKind == AggregateDateKind.Booking && d.Period == AggregatePeriod.Month && d.PeriodStart == _jan);
        }

        /// <summary>
        /// Verifies the target balance as plain sum including already inverted reversal signs.
        /// </summary>
        [Fact]
        public void ComputeTargetBalance_ShouldSumAmounts_WhenReversalsExist()
        {
            var postings = new[]
            {
                new AccountIntegrityComparer.PostingRow(_jan15, DateTime.MinValue, 100m),
                new AccountIntegrityComparer.PostingRow(_jan15.AddDays(1), DateTime.MinValue, -40m)
            };
            Assert.Equal(60m, AccountIntegrityComparer.ComputeTargetBalance(postings));
            Assert.Equal(0m, AccountIntegrityComparer.ComputeTargetBalance(Array.Empty<AccountIntegrityComparer.PostingRow>()));
        }
    }
}
