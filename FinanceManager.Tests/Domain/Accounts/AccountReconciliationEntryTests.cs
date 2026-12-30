using FinanceManager.Domain.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using System;
using Xunit;

namespace FinanceManager.Tests.Accounts
{
    /// <summary>
    /// Verifies the invariants of <see cref="AccountReconciliationEntry"/>: the computed difference,
    /// mandatory fields, the immutability of the captured baseline values and the exactly-once
    /// resolution of a missing target balance.
    /// </summary>
    public sealed class AccountReconciliationEntryTests
    {
        private static AccountReconciliationEntry CreateEntry(decimal? previous = 100m, decimal? target = 150m)
            => new AccountReconciliationEntry(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Konto",
                previous, null, target, AccountReconciliationBaselineSource.Existing);

        /// <summary>
        /// Verifies that the difference is target minus previous balance at capture time.
        /// </summary>
        [Fact]
        public void Constructor_ShouldCalculateDifference_WhenBalancesDiffer()
        {
            var entry = CreateEntry(100m, 150m);
            Assert.Equal(50m, entry.Difference);
        }

        /// <summary>
        /// Verifies that the difference is null when one of the values is missing, never zero.
        /// </summary>
        [Fact]
        public void Constructor_ShouldKeepDifferenceEmpty_WhenValueIsUnreadable()
        {
            var entry = new AccountReconciliationEntry(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Konto",
                null, "unlesbar", 150m, AccountReconciliationBaselineSource.Existing);
            Assert.Null(entry.PreviousBalance);
            Assert.Equal("unlesbar", entry.PreviousBalanceRaw);
            Assert.Null(entry.Difference);
        }

        /// <summary>
        /// Verifies that the raw text evidence is truncated to at most 100 characters.
        /// </summary>
        [Fact]
        public void Constructor_ShouldTruncateRawText_WhenTooLong()
        {
            var raw = new string('x', 250);
            var entry = new AccountReconciliationEntry(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Konto",
                null, raw, 150m, AccountReconciliationBaselineSource.Existing);
            Assert.Equal(100, entry.PreviousBalanceRaw!.Length);
        }

        /// <summary>
        /// Verifies that mandatory references are guarded.
        /// </summary>
        [Fact]
        public void Constructor_ShouldThrow_WhenMandatoryFieldsAreEmpty()
        {
            Assert.Throws<ArgumentException>(() => new AccountReconciliationEntry(
                Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), "Konto", 1m, null, 1m, AccountReconciliationBaselineSource.Existing));
            Assert.Throws<ArgumentException>(() => new AccountReconciliationEntry(
                Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), "Konto", 1m, null, 1m, AccountReconciliationBaselineSource.Existing));
            Assert.Throws<ArgumentException>(() => new AccountReconciliationEntry(
                Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, "Konto", 1m, null, 1m, AccountReconciliationBaselineSource.Existing));
            Assert.Throws<ArgumentException>(() => new AccountReconciliationEntry(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " ", 1m, null, 1m, AccountReconciliationBaselineSource.Existing));
        }

        /// <summary>
        /// Verifies that completion does not overwrite the captured baseline values even when the
        /// applied delta differs from the captured difference.
        /// </summary>
        [Fact]
        public void Complete_ShouldKeepBaseline_WhenAppliedDeltaDiffers()
        {
            var entry = CreateEntry(100m, 150m);
            entry.Complete(30m);
            Assert.Equal(100m, entry.PreviousBalance);
            Assert.Equal(150m, entry.NewBalance);
            Assert.Equal(50m, entry.Difference);
            Assert.Equal(30m, entry.AppliedBalanceDelta);
            Assert.Equal(AccountReconciliationEntryStatus.Completed, entry.Status);
            Assert.NotNull(entry.CorrectedUtc);
        }

        /// <summary>
        /// Verifies that a completed entry cannot be completed again or marked removed.
        /// </summary>
        [Fact]
        public void Complete_ShouldThrow_WhenAlreadyFinal()
        {
            var entry = CreateEntry();
            entry.Complete(null);
            Assert.Throws<InvalidOperationException>(() => entry.Complete(null));
            Assert.Throws<InvalidOperationException>(() => entry.MarkAccountRemoved());
        }

        /// <summary>
        /// Verifies that a missing target balance can be resolved exactly once.
        /// </summary>
        [Fact]
        public void ResolveTarget_ShouldSucceedOnce_WhenTargetWasMissing()
        {
            var entry = new AccountReconciliationEntry(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Konto",
                100m, null, null, AccountReconciliationBaselineSource.Existing);
            Assert.Null(entry.NewBalance);
            Assert.Null(entry.Difference);
            entry.ResolveTarget(140m);
            Assert.Equal(140m, entry.NewBalance);
            Assert.Equal(40m, entry.Difference);
            Assert.Equal(100m, entry.PreviousBalance);
            Assert.Throws<InvalidOperationException>(() => entry.ResolveTarget(141m));
        }

        /// <summary>
        /// Verifies that a present target balance can never be overwritten.
        /// </summary>
        [Fact]
        public void ResolveTarget_ShouldThrow_WhenTargetAlreadyExists()
        {
            var entry = CreateEntry(100m, 150m);
            Assert.Throws<InvalidOperationException>(() => entry.ResolveTarget(151m));
        }

        /// <summary>
        /// Verifies that marking a captured entry as removed is final.
        /// </summary>
        [Fact]
        public void MarkAccountRemoved_ShouldBeFinal_WhenCalled()
        {
            var entry = CreateEntry();
            entry.MarkAccountRemoved();
            Assert.Equal(AccountReconciliationEntryStatus.AccountRemoved, entry.Status);
            Assert.Throws<InvalidOperationException>(() => entry.Complete(null));
        }

        /// <summary>
        /// Verifies the backup roundtrip including empty values and raw text evidence.
        /// </summary>
        [Fact]
        public void BackupDto_ShouldRoundtrip_WhenValuesAreUnreadable()
        {
            var entry = new AccountReconciliationEntry(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Konto",
                null, "abc", null, AccountReconciliationBaselineSource.InterruptedRestore,
                wrongAggregateCount: 1, missingAggregateCount: 2, surplusAggregateCount: 3, unreadableAggregateCount: 4,
                largestAggregateDifference: 12.5m);
            var dto = entry.ToBackupDto();
            var restored = new AccountReconciliationEntry(
                dto.OwnerUserId, dto.RunId, dto.AccountId, dto.AccountName, 0m, null, 0m, AccountReconciliationBaselineSource.Existing);
            restored.AssignBackupDto(dto);
            var dto2 = restored.ToBackupDto();
            Assert.Null(dto2.PreviousBalance);
            Assert.Equal("abc", dto2.PreviousBalanceRaw);
            Assert.Null(dto2.NewBalance);
            Assert.Equal(1, dto2.WrongAggregateCount);
            Assert.Equal(2, dto2.MissingAggregateCount);
            Assert.Equal(3, dto2.SurplusAggregateCount);
            Assert.Equal(4, dto2.UnreadableAggregateCount);
            Assert.Equal(12.5m, dto2.LargestAggregateDifference);
            Assert.Equal(AccountReconciliationBaselineSource.InterruptedRestore, dto2.BaselineSource);
        }
    }
}
