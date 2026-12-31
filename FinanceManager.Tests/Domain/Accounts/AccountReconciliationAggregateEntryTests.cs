using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Postings;
using FinanceManager.Shared.Dtos.Accounts;
using System;
using Xunit;

namespace FinanceManager.Tests.Accounts
{
    /// <summary>
    /// Verifies the deviation-kind dependent rules of <see cref="AccountReconciliationAggregateEntry"/>:
    /// dimension fields and the corrected amount are required unless the value is unreadable.
    /// </summary>
    public sealed class AccountReconciliationAggregateEntryTests
    {
        private static readonly DateTime _periodStart = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Verifies that a missing previous amount is allowed when the row was missing.
        /// </summary>
        [Fact]
        public void Constructor_ShouldAllowMissingPreviousAmount_WhenKindIsMissing()
        {
            var detail = new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), AggregateDateKind.Booking, AggregatePeriod.Month, _periodStart,
                AggregateDeviationKind.Missing, null, null, 42m);
            Assert.Null(detail.PreviousAmount);
            Assert.Equal(42m, detail.NewAmount);
            Assert.Null(detail.Difference);
        }

        /// <summary>
        /// Verifies that the difference is corrected minus previous amount when both exist.
        /// </summary>
        [Fact]
        public void Constructor_ShouldCalculateDifference_WhenAmountsDiffer()
        {
            var detail = new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), AggregateDateKind.Valuta, AggregatePeriod.Year, _periodStart,
                AggregateDeviationKind.WrongAmount, 10m, null, 25m);
            Assert.Equal(15m, detail.Difference);
        }

        /// <summary>
        /// Verifies that readable deviation kinds reject empty dimension fields or a missing corrected amount.
        /// </summary>
        [Fact]
        public void Constructor_ShouldThrow_WhenReadableKindLacksDimensions()
        {
            Assert.Throws<ArgumentException>(() => new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), null, AggregatePeriod.Month, _periodStart,
                AggregateDeviationKind.WrongAmount, 10m, null, 25m));
            Assert.Throws<ArgumentException>(() => new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), AggregateDateKind.Booking, null, _periodStart,
                AggregateDeviationKind.Surplus, 10m, null, 0m));
            Assert.Throws<ArgumentException>(() => new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), AggregateDateKind.Booking, AggregatePeriod.Month, null,
                AggregateDeviationKind.Surplus, 10m, null, 0m));
            Assert.Throws<ArgumentException>(() => new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), AggregateDateKind.Booking, AggregatePeriod.Month, _periodStart,
                AggregateDeviationKind.Missing, null, null, null));
        }

        /// <summary>
        /// Verifies that unreadable values may leave dimension fields and the corrected amount empty,
        /// keeping the raw text evidence instead of a zero.
        /// </summary>
        [Fact]
        public void Constructor_ShouldAllowEmptyDimensions_WhenUnreadable()
        {
            var detail = new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), null, null, null,
                AggregateDeviationKind.Unreadable, null, "defekt", null);
            Assert.Null(detail.DateKind);
            Assert.Null(detail.Period);
            Assert.Null(detail.PeriodStart);
            Assert.Null(detail.NewAmount);
            Assert.Equal("defekt", detail.RawValue);
            Assert.Null(detail.Difference);
        }

        /// <summary>
        /// Verifies that the raw text evidence is truncated to at most 100 characters.
        /// </summary>
        [Fact]
        public void Constructor_ShouldTruncateRawText_WhenTooLong()
        {
            var detail = new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), null, null, null,
                AggregateDeviationKind.Unreadable, null, new string('y', 300), null);
            Assert.Equal(100, detail.RawValue!.Length);
        }

        /// <summary>
        /// Verifies the backup roundtrip of a detail including empty values.
        /// </summary>
        [Fact]
        public void BackupDto_ShouldRoundtrip_WhenUnreadable()
        {
            var detail = new AccountReconciliationAggregateEntry(
                Guid.NewGuid(), Guid.NewGuid(), null, null, null,
                AggregateDeviationKind.Unreadable, null, "rohtext", null);
            var dto = detail.ToBackupDto();
            var restored = new AccountReconciliationAggregateEntry(
                dto.OwnerUserId, dto.EntryId, AggregateDateKind.Booking, AggregatePeriod.Month, _periodStart,
                AggregateDeviationKind.WrongAmount, 1m, null, 2m);
            restored.AssignBackupDto(dto);
            var dto2 = restored.ToBackupDto();
            Assert.Null(dto2.DateKind);
            Assert.Null(dto2.NewAmount);
            Assert.Equal("rohtext", dto2.RawValue);
            Assert.Equal(AggregateDeviationKind.Unreadable, dto2.Kind);
        }
    }
}
