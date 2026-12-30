using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Web;
using FinanceManager.Web.Services.Accounts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceManager.Tests.Web.Services.Accounts;

/// <summary>
/// Covers <see cref="AccountReconciliationTaskExecutor"/>: progress reporting, result
/// notification delivery after completion and failure, and the sanitized failure text that
/// contains only the technical error code — never amounts, account names or exception details.
/// </summary>
public sealed class AccountReconciliationTaskExecutorTests
{
    private sealed class FakeReconciliationService(AccountReconciliationRunOutcome outcome) : IAccountReconciliationService
    {
        public int RunCalls { get; private set; }

        public Task<AccountReconciliationRunOutcome> RunAsync(Guid userId, IProgress<AccountReconciliationProgress>? progress = null, CancellationToken ct = default)
        {
            RunCalls++;
            progress?.Report(new AccountReconciliationProgress(1, 2));
            return Task.FromResult(outcome);
        }

        public Task<AccountReconciliationRun?> GetRunAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<AccountReconciliationRun?>(null);

        public Task<(IReadOnlyList<AccountReconciliationEntry> Entries, int TotalCount)> GetEntriesAsync(Guid userId, int skip, int take, CancellationToken ct = default)
            => Task.FromResult<(IReadOnlyList<AccountReconciliationEntry>, int)>((Array.Empty<AccountReconciliationEntry>(), 0));

        public Task<AccountReconciliationEntry?> GetEntryAsync(Guid userId, Guid entryId, CancellationToken ct = default)
            => Task.FromResult<AccountReconciliationEntry?>(null);

        public Task<bool> EntryExistsAsync(Guid userId, Guid entryId, CancellationToken ct = default) => Task.FromResult(false);

        public Task<IReadOnlyList<AccountReconciliationAggregateEntry>> GetAggregateDetailsAsync(Guid userId, Guid entryId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<AccountReconciliationAggregateEntry>>(Array.Empty<AccountReconciliationAggregateEntry>());
    }

    private sealed class FakeNotifier : IAccountReconciliationNotifier
    {
        public int ResultDeliveries { get; private set; }

        public Task<bool> DeliverResultAsync(Guid userId, CancellationToken ct = default)
        {
            ResultDeliveries++;
            return Task.FromResult(true);
        }

        public Task<int> DeliverPendingAsync(CancellationToken ct = default) => Task.FromResult(0);

        public Task<bool> DeliverInterruptionAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(false);
    }

    private sealed class Harness
    {
        public FakeReconciliationService Service { get; }
        public FakeNotifier Notifier { get; } = new();
        public AccountReconciliationTaskExecutor Executor { get; }

        public Harness(AccountReconciliationRunOutcome outcome)
        {
            Service = new FakeReconciliationService(outcome);
            var services = new ServiceCollection();
            services.AddSingleton<IAccountReconciliationService>(Service);
            services.AddSingleton<IAccountReconciliationNotifier>(Notifier);
            services.AddSingleton<IBackgroundTaskManager, BackgroundTaskManager>();
            var provider = services.BuildServiceProvider();
            Executor = new AccountReconciliationTaskExecutor(
                provider.GetRequiredService<IServiceScopeFactory>(),
                NullLogger<AccountReconciliationTaskExecutor>.Instance,
                new AccountIntegrityTestHarness.RecordingLocalizer<Pages>());
        }
    }

    private static AccountReconciliationRunOutcome Outcome(AccountReconciliationStatus status, string? errorCode = null)
        => new(Guid.NewGuid(), status, errorCode, 1, 2, 1, 2, 0, true);

    private static (BackgroundTaskContext Context, List<string?> Messages) CreateContext(Guid userId)
    {
        var messages = new List<string?>();
        var context = new BackgroundTaskContext(Guid.NewGuid(), userId, null,
            (processed, total, message, _, _) => messages.Add(message));
        return (context, messages);
    }

    /// <summary>
    /// A completed run reports progress and completion, and the executor delivers the result
    /// notification exactly once.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldCompleteAndNotify_WhenRunCompletes()
    {
        var harness = new Harness(Outcome(AccountReconciliationStatus.Completed));
        var userId = Guid.NewGuid();
        var (context, messages) = CreateContext(userId);

        await harness.Executor.ExecuteAsync(context, TestContext.Current.CancellationToken);

        Assert.Equal(1, harness.Service.RunCalls);
        Assert.Equal(1, harness.Notifier.ResultDeliveries);
        Assert.Contains(messages, m => m == "Reconciliation_Done");
    }

    /// <summary>
    /// A failed run delivers the failure notification and then throws an exception that
    /// contains only the technical error code — no amounts, account names or exception texts.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldReportSanitizedFailure_WhenRunFails()
    {
        var harness = new Harness(Outcome(AccountReconciliationStatus.Failed, AccountReconciliationErrorCodes.DatabaseLocked));
        var userId = Guid.NewGuid();
        var (context, _) = CreateContext(userId);

        var ex = await Assert.ThrowsAnyAsync<InvalidOperationException>(() => harness.Executor.ExecuteAsync(context, TestContext.Current.CancellationToken));

        Assert.Equal(1, harness.Notifier.ResultDeliveries);
        Assert.Contains(AccountReconciliationErrorCodes.DatabaseLocked, ex.Message);
        Assert.DoesNotContain("Exception", ex.Message);
        // the message is exactly the code-carrying technical text
        Assert.Equal($"AccountReconciliation failed: {AccountReconciliationErrorCodes.DatabaseLocked}", ex.Message);
    }

    /// <summary>
    /// A run failed with unreconciled accounts names their count in the task error text next to
    /// the technical error code (E4 failure transparency) — still without amounts, account names
    /// or raw values.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldNameUnresolvedCount_WhenRunFailsWithUnresolvedAccounts()
    {
        var outcome = new AccountReconciliationRunOutcome(Guid.NewGuid(), AccountReconciliationStatus.Failed,
            AccountReconciliationErrorCodes.TargetUnreadable, 1, 3, 1, 2, 2, true);
        var harness = new Harness(outcome);
        var (context, _) = CreateContext(Guid.NewGuid());

        var ex = await Assert.ThrowsAnyAsync<InvalidOperationException>(() => harness.Executor.ExecuteAsync(context, TestContext.Current.CancellationToken));

        Assert.Equal($"AccountReconciliation failed: {AccountReconciliationErrorCodes.TargetUnreadable} (unresolved accounts: 2)", ex.Message);
    }

    /// <summary>
    /// An unexpected exception escaping the service is logged and rethrown as the generic
    /// unexpected error code, so no unfiltered exception text reaches the task error message.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldSanitizeUnexpectedException_WhenServiceThrows()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAccountReconciliationService>(new ThrowingService());
        services.AddSingleton<IAccountReconciliationNotifier>(new FakeNotifier());
        services.AddSingleton<IBackgroundTaskManager, BackgroundTaskManager>();
        var provider = services.BuildServiceProvider();
        var executor = new AccountReconciliationTaskExecutor(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<AccountReconciliationTaskExecutor>.Instance,
            new AccountIntegrityTestHarness.RecordingLocalizer<Pages>());
        var (context, _) = CreateContext(Guid.NewGuid());

        var ex = await Assert.ThrowsAnyAsync<InvalidOperationException>(() => executor.ExecuteAsync(context, TestContext.Current.CancellationToken));

        Assert.Equal($"AccountReconciliation failed: {AccountReconciliationErrorCodes.Unexpected}", ex.Message);
        Assert.DoesNotContain("sensitive", ex.Message);
    }

    private sealed class ThrowingService : IAccountReconciliationService
    {
        public Task<AccountReconciliationRunOutcome> RunAsync(Guid userId, IProgress<AccountReconciliationProgress>? progress = null, CancellationToken ct = default)
            => Task.FromException<AccountReconciliationRunOutcome>(new InvalidOperationException("sensitive details 1234,56 EUR on account Max"));

        public Task<AccountReconciliationRun?> GetRunAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<AccountReconciliationRun?>(null);

        public Task<(IReadOnlyList<AccountReconciliationEntry> Entries, int TotalCount)> GetEntriesAsync(Guid userId, int skip, int take, CancellationToken ct = default)
            => Task.FromResult<(IReadOnlyList<AccountReconciliationEntry>, int)>((Array.Empty<AccountReconciliationEntry>(), 0));

        public Task<AccountReconciliationEntry?> GetEntryAsync(Guid userId, Guid entryId, CancellationToken ct = default)
            => Task.FromResult<AccountReconciliationEntry?>(null);

        public Task<bool> EntryExistsAsync(Guid userId, Guid entryId, CancellationToken ct = default) => Task.FromResult(false);

        public Task<IReadOnlyList<AccountReconciliationAggregateEntry>> GetAggregateDetailsAsync(Guid userId, Guid entryId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<AccountReconciliationAggregateEntry>>(Array.Empty<AccountReconciliationAggregateEntry>());
    }

    /// <summary>
    /// Cancellation is reported and propagated without a notification: the run stays open and
    /// is continued by the next execution.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldPropagateCancellation_WhenCancelled()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAccountReconciliationService>(new CancellingService());
        services.AddSingleton<IAccountReconciliationNotifier>(new FakeNotifier());
        services.AddSingleton<IBackgroundTaskManager, BackgroundTaskManager>();
        var provider = services.BuildServiceProvider();
        var executor = new AccountReconciliationTaskExecutor(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<AccountReconciliationTaskExecutor>.Instance,
            new AccountIntegrityTestHarness.RecordingLocalizer<Pages>());
        var (context, _) = CreateContext(Guid.NewGuid());

        await Assert.ThrowsAsync<OperationCanceledException>(() => executor.ExecuteAsync(context, TestContext.Current.CancellationToken));
    }

    private sealed class CancellingService : IAccountReconciliationService
    {
        public Task<AccountReconciliationRunOutcome> RunAsync(Guid userId, IProgress<AccountReconciliationProgress>? progress = null, CancellationToken ct = default)
            => Task.FromException<AccountReconciliationRunOutcome>(new OperationCanceledException());

        public Task<AccountReconciliationRun?> GetRunAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<AccountReconciliationRun?>(null);

        public Task<(IReadOnlyList<AccountReconciliationEntry> Entries, int TotalCount)> GetEntriesAsync(Guid userId, int skip, int take, CancellationToken ct = default)
            => Task.FromResult<(IReadOnlyList<AccountReconciliationEntry>, int)>((Array.Empty<AccountReconciliationEntry>(), 0));

        public Task<AccountReconciliationEntry?> GetEntryAsync(Guid userId, Guid entryId, CancellationToken ct = default)
            => Task.FromResult<AccountReconciliationEntry?>(null);

        public Task<bool> EntryExistsAsync(Guid userId, Guid entryId, CancellationToken ct = default) => Task.FromResult(false);

        public Task<IReadOnlyList<AccountReconciliationAggregateEntry>> GetAggregateDetailsAsync(Guid userId, Guid entryId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<AccountReconciliationAggregateEntry>>(Array.Empty<AccountReconciliationAggregateEntry>());
    }

    /// <summary>
    /// When no run exists or the run was already completed, nothing is executed or notified.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ShouldDoNothing_WhenNothingStarted()
    {
        var harness = new Harness(new AccountReconciliationRunOutcome(null, null, null, 0, 0, 0, 0, 0, false));
        var (context, _) = CreateContext(Guid.NewGuid());

        await harness.Executor.ExecuteAsync(context, TestContext.Current.CancellationToken);

        Assert.Equal(0, harness.Notifier.ResultDeliveries);
    }
}
