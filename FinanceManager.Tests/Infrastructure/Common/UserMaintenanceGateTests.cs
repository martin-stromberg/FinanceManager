using FinanceManager.Infrastructure.Common;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace FinanceManager.Tests.Infrastructure.Common
{
    /// <summary>
    /// Covers <see cref="UserMaintenanceGate"/>: per-user exclusivity of concurrent acquisitions,
    /// the active-operation counter including waiters, the release on cancellation and the
    /// independence of different users.
    /// </summary>
    public sealed class UserMaintenanceGateTests
    {
        /// <summary>
        /// Verifies that two concurrent acquisitions of the same user never overlap: the second
        /// lease is only granted after the first one is disposed.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task AcquireAsync_ShouldSerializePerUser_WhenCalledConcurrently()
        {
            var gate = new UserMaintenanceGate();
            var userId = Guid.NewGuid();
            var ct = TestContext.Current.CancellationToken;

            using var first = await gate.AcquireAsync(userId, ct);
            Assert.True(gate.IsOccupied(userId));

            var secondStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var secondAcquired = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var secondTask = Task.Run(async () =>
            {
                secondStarted.SetResult();
                await using var second = await gate.AcquireAsync(userId, ct);
                secondAcquired.SetResult();
            }, ct);

            await secondStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            // the waiter is already counted although it does not hold the lease yet. The signal fires
            // before the task reaches AcquireAsync, so the counter increment is only guaranteed to happen
            // eventually - on saturated CI runners the continuation may lag behind. Poll the condition
            // instead of asserting against wall-clock scheduling.
            await WaitForActiveOperationCountAsync(gate, userId, 2, ct);
            Assert.Equal(2, gate.GetActiveOperationCount(userId));
            await Task.Delay(150, ct);
            Assert.False(secondAcquired.Task.IsCompleted);

            first.Dispose();
            await secondAcquired.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            await secondTask.WaitAsync(TimeSpan.FromSeconds(5), ct);

            Assert.False(gate.IsOccupied(userId));
            Assert.Equal(0, gate.GetActiveOperationCount(userId));
        }

        /// <summary>
        /// Verifies that acquisitions of different users never block each other.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task AcquireAsync_ShouldNotBlockOtherUsers_WhenOneUserIsOccupied()
        {
            var gate = new UserMaintenanceGate();
            var ct = TestContext.Current.CancellationToken;

            using var first = await gate.AcquireAsync(Guid.NewGuid(), ct);
            var otherUser = Guid.NewGuid();
            using var other = await gate.AcquireAsync(otherUser, ct);

            Assert.True(gate.IsOccupied(otherUser));
            Assert.Equal(otherUser, other.UserId);
        }

        /// <summary>
        /// Verifies that a cancelled acquisition releases neither the running lease nor keeps a
        /// phantom count: the waiter is removed from the counter and a later acquisition succeeds.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task AcquireAsync_ShouldReleaseWaiter_WhenCancelled()
        {
            var gate = new UserMaintenanceGate();
            var userId = Guid.NewGuid();
            var ct = TestContext.Current.CancellationToken;

            using var first = await gate.AcquireAsync(userId, ct);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var waiting = gate.AcquireAsync(userId, cts.Token);

            await WaitForActiveOperationCountAsync(gate, userId, 2, ct);
            Assert.Equal(2, gate.GetActiveOperationCount(userId));

            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);

            Assert.Equal(1, gate.GetActiveOperationCount(userId));
            Assert.True(gate.IsOccupied(userId)); // the first lease is unaffected

            first.Dispose();
            using var third = await gate.AcquireAsync(userId, ct);
            Assert.Equal(1, gate.GetActiveOperationCount(userId));
        }

        /// <summary>
        /// Verifies that disposing a lease twice releases the gate exactly once.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task Lease_ShouldReleaseExactlyOnce_WhenDisposedTwice()
        {
            var gate = new UserMaintenanceGate();
            var userId = Guid.NewGuid();
            var ct = TestContext.Current.CancellationToken;

            var lease = await gate.AcquireAsync(userId, ct);
            lease.Dispose();
            lease.Dispose();
            await lease.DisposeAsync();

            Assert.False(gate.IsOccupied(userId));
            Assert.Equal(0, gate.GetActiveOperationCount(userId));

            // the semaphore is fully released: a new acquisition succeeds immediately
            using var next = await gate.AcquireAsync(userId, ct);
            Assert.True(gate.IsOccupied(userId));
        }

        private static async Task WaitForActiveOperationCountAsync(UserMaintenanceGate gate, Guid userId, int expected, CancellationToken ct)
        {
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            while (gate.GetActiveOperationCount(userId) != expected)
            {
                if (DateTime.UtcNow > deadline)
                {
                    break;
                }
                await Task.Delay(20, ct);
            }
        }

        /// <summary>
        /// Verifies the guard against an empty user identifier.
        /// </summary>
        /// <returns>The result.</returns>
        [Fact]
        public async Task AcquireAsync_ShouldThrow_WhenUserIdIsEmpty()
        {
            var gate = new UserMaintenanceGate();
            await Assert.ThrowsAsync<ArgumentException>(() => gate.AcquireAsync(Guid.Empty, TestContext.Current.CancellationToken));
        }
    }
}
