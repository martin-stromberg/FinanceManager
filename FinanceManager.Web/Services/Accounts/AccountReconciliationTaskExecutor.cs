using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Admin;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Background task executor of the one-time account reconciliation. Runs the reconciliation
/// service for the task owner, reports sanitized progress, delivers the result notification
/// after completion or failure and throws only a technical error code on failure — the task
/// error text never contains amounts, account names, raw values or unfiltered exception texts.
/// </summary>
public sealed class AccountReconciliationTaskExecutor : IBackgroundTaskExecutor
{
    /// <inheritdoc />
    public BackgroundTaskType Type => BackgroundTaskType.AccountReconciliation;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AccountReconciliationTaskExecutor> _logger;
    private readonly IStringLocalizer<Pages> _localizer;

    /// <summary>
    /// Creates the executor.
    /// </summary>
    /// <param name="scopeFactory">Factory used to create a scoped service provider per execution.</param>
    /// <param name="logger">Logger.</param>
    /// <param name="localizer">Pages localizer for progress messages.</param>
    /// <returns>The result.</returns>
    public AccountReconciliationTaskExecutor(
        IServiceScopeFactory scopeFactory,
        ILogger<AccountReconciliationTaskExecutor> logger,
        IStringLocalizer<Pages> localizer)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <inheritdoc />
    public async Task ExecuteAsync(BackgroundTaskContext context, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAccountReconciliationService>();
        var notifier = scope.ServiceProvider.GetRequiredService<IAccountReconciliationNotifier>();
        var taskMgr = scope.ServiceProvider.GetRequiredService<IBackgroundTaskManager>();

        context.ReportProgress(0, null, _localizer["Reconciliation_Start"], 0, 0);
        try
        {
            var progress = new Progress<AccountReconciliationProgress>(p =>
            {
                var prev = taskMgr.Get(context.TaskId);
                if (prev != null)
                {
                    var updated = prev with
                    {
                        Processed = p.ProcessedAccounts,
                        Total = p.TotalAccounts,
                        Message = _localizer["Reconciliation_Progress", p.ProcessedAccounts, p.TotalAccounts]
                    };
                    taskMgr.UpdateTaskInfo(updated);
                }
            });

            var outcome = await service.RunAsync(context.UserId, progress, ct).ConfigureAwait(false);

            if (outcome.Started && outcome.Status is AccountReconciliationStatus.Completed or AccountReconciliationStatus.Failed)
            {
                // the delivery is part of the run completion; the monitor catches up a lost
                // delivery when the process ends between completion and notification
                await notifier.DeliverResultAsync(context.UserId, ct).ConfigureAwait(false);
            }

            if (outcome.Status == AccountReconciliationStatus.Failed)
            {
                context.ReportProgress(0, 1, _localizer["Reconciliation_Failed"], 0, 1);
                // sanitized failure: only the technical error code, never amounts, account
                // names, raw values or unfiltered exception texts. Thrown outside the catch
                // blocks below so a service exception of the same type can never slip through.
                throw new ReconciliationRunFailedException(outcome.ErrorCode ?? AccountReconciliationErrorCodes.Unexpected, outcome.UnresolvedAccountCount);
            }

            context.ReportProgress(1, 1, _localizer["Reconciliation_Done"], 0, 0);
        }
        catch (OperationCanceledException)
        {
            // the run stays open and is continued by the next execution; no notification yet
            context.ReportProgress(0, 1, _localizer["Reconciliation_Canceled"], 0, 0);
            throw;
        }
        catch (ReconciliationRunFailedException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // unexpected failure escaping the service: log the details, report only the code
            _logger.LogError(ex, "Account reconciliation of user {UserId} failed unexpectedly", context.UserId);
            context.ReportProgress(0, 1, _localizer["Reconciliation_Failed"], 0, 1);
            throw new InvalidOperationException($"AccountReconciliation failed: {AccountReconciliationErrorCodes.Unexpected}");
        }
    }

    /// <summary>
    /// Sanitized failure of the reconciliation run: the message contains only the technical
    /// error code and — when positive — the number of accounts that could not be reconciled
    /// (E4 failure transparency: the task names the count). Neither amounts, account names nor
    /// raw values ever appear. The distinct type lets the executor pass it through untouched
    /// while any exception escaping the service is wrapped into the generic unexpected code.
    /// </summary>
    private sealed class ReconciliationRunFailedException : InvalidOperationException
    {
        public ReconciliationRunFailedException(string errorCode, int unresolvedAccountCount)
            : base(unresolvedAccountCount > 0
                ? $"AccountReconciliation failed: {errorCode} (unresolved accounts: {unresolvedAccountCount})"
                : $"AccountReconciliation failed: {errorCode}")
        {
        }
    }
}
