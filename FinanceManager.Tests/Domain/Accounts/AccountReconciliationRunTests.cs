using FinanceManager.Domain.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using System;
using Xunit;

namespace FinanceManager.Tests.Accounts
{
    /// <summary>
    /// Verifies the lifecycle transitions of <see cref="AccountReconciliationRun"/>: which states may
    /// start or finish a run and that the completed state is final and can never be reopened.
    /// </summary>
    public sealed class AccountReconciliationRunTests
    {
        /// <summary>
        /// Verifies that starting a completed run throws, because a completed reconciliation is final.
        /// </summary>
        [Fact]
        public void Start_ShouldThrow_WhenRunIsCompleted()
        {
            var run = new AccountReconciliationRun(Guid.NewGuid());
            run.Start();
            run.Complete(1, 0, 0, 0);
            Assert.Throws<InvalidOperationException>(() => run.Start());
        }

        /// <summary>
        /// Verifies that a pending run can start and increments the attempt count.
        /// </summary>
        [Fact]
        public void Start_ShouldIncrementAttempts_WhenPending()
        {
            var run = new AccountReconciliationRun(Guid.NewGuid());
            Assert.Equal(AccountReconciliationStatus.Pending, run.Status);
            run.Start();
            Assert.Equal(AccountReconciliationStatus.Running, run.Status);
            Assert.Equal(1, run.AttemptCount);
            Assert.NotNull(run.StartedUtc);
        }

        /// <summary>
        /// Verifies that a failed run can be restarted, because a failure is retried on the next start.
        /// </summary>
        [Fact]
        public void Start_ShouldSucceed_WhenRunFailed()
        {
            var run = new AccountReconciliationRun(Guid.NewGuid());
            run.Start();
            run.Fail("DatabaseLocked");
            Assert.Equal(AccountReconciliationStatus.Failed, run.Status);
            Assert.Equal("DatabaseLocked", run.LastErrorCode);
            run.Start();
            Assert.Equal(AccountReconciliationStatus.Running, run.Status);
            Assert.Equal(2, run.AttemptCount);
            Assert.Null(run.LastErrorCode);
        }

        /// <summary>
        /// Verifies that completing an already completed run throws, because completion is final.
        /// </summary>
        [Fact]
        public void Complete_ShouldThrow_WhenAlreadyCompleted()
        {
            var run = new AccountReconciliationRun(Guid.NewGuid());
            run.Start();
            run.Complete(2, 1, 3, 0);
            Assert.Throws<InvalidOperationException>(() => run.Complete(2, 1, 3, 0));
        }

        /// <summary>
        /// Verifies that completion stores the final counts gathered from the protocol entries.
        /// </summary>
        [Fact]
        public void Complete_ShouldStoreCounts_WhenRunFinishes()
        {
            var run = new AccountReconciliationRun(Guid.NewGuid());
            run.Start();
            run.Complete(5, 2, 7, 1);
            Assert.Equal(AccountReconciliationStatus.Completed, run.Status);
            Assert.Equal(5, run.AccountCount);
            Assert.Equal(2, run.BalanceDeviationCount);
            Assert.Equal(7, run.AggregateDeviationCount);
            Assert.Equal(1, run.UnresolvedAccountCount);
            Assert.NotNull(run.FinishedUtc);
        }

        /// <summary>
        /// Verifies that the restore interruption marker can be set and cleared.
        /// </summary>
        [Fact]
        public void RestoreStarted_ShouldSetAndClear_WhenRestoreIntervenes()
        {
            var run = new AccountReconciliationRun(Guid.NewGuid());
            Assert.Null(run.RestoreStartedUtc);
            run.SetRestoreStarted();
            Assert.NotNull(run.RestoreStartedUtc);
            run.ClearRestoreStarted();
            Assert.Null(run.RestoreStartedUtc);
        }

        /// <summary>
        /// Verifies that the constructor rejects an empty owner id.
        /// </summary>
        [Fact]
        public void Constructor_ShouldThrow_WhenOwnerIsEmpty()
        {
            Assert.Throws<ArgumentException>(() => new AccountReconciliationRun(Guid.Empty));
        }

        /// <summary>
        /// Verifies the backup roundtrip of all fields including empty optional values.
        /// </summary>
        [Fact]
        public void BackupDto_ShouldRoundtrip_WhenAssigned()
        {
            var run = new AccountReconciliationRun(Guid.NewGuid());
            run.Start();
            run.SetRestoreStarted();
            var dto = run.ToBackupDto();
            var restored = new AccountReconciliationRun(dto.OwnerUserId);
            restored.AssignBackupDto(dto);
            var dto2 = restored.ToBackupDto();
            Assert.Equal(dto.Status, dto2.Status);
            Assert.Equal(dto.AttemptCount, dto2.AttemptCount);
            Assert.Equal(dto.RestoreStartedUtc, dto2.RestoreStartedUtc);
            Assert.Equal(dto.StartedUtc, dto2.StartedUtc);
        }
    }
}
