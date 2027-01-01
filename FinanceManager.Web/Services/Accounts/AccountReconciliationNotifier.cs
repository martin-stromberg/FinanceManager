using FinanceManager.Application;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Notifications;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Default implementation of <see cref="IAccountReconciliationNotifier"/>. Writes the
/// notification row directly inside one database transaction together with the read-back proof
/// and the <c>NotifiedUtc</c> marker, because the shared notification writer swallows errors:
/// only this atomic form guarantees that a crash can neither lose nor duplicate the result
/// notification. Texts contain counts only — never amounts, account names or raw values — and
/// are formatted in the preferred language of the owning user.
/// </summary>
public sealed class AccountReconciliationNotifier : IAccountReconciliationNotifier
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly IBackgroundTaskManager _taskManager;
    private readonly IStringLocalizer<Pages> _localizer;
    private readonly ILogger<AccountReconciliationNotifier> _logger;

    /// <summary>
    /// Creates the notifier.
    /// </summary>
    /// <param name="dbContextFactory">Factory for short-lived contexts with their own transactions.</param>
    /// <param name="taskManager">Process-wide task queue, consulted for interruption detection.</param>
    /// <param name="localizer">Pages localizer for the notification texts.</param>
    /// <param name="logger">Logger.</param>
    /// <returns>The result.</returns>
    public AccountReconciliationNotifier(
        IDbContextFactory<AppDbContext> dbContextFactory,
        IBackgroundTaskManager taskManager,
        IStringLocalizer<Pages> localizer,
        ILogger<AccountReconciliationNotifier> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _taskManager = taskManager ?? throw new ArgumentNullException(nameof(taskManager));
        _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Task<bool> DeliverResultAsync(Guid userId, CancellationToken ct = default)
    {
        // bounded retry on lock contention: a concurrent delivery or writer loses the race
        // with SQLITE_BUSY, then re-reads the already notified state instead of duplicating
        return FinanceManager.Infrastructure.Common.SqliteRetry.ExecuteAsync(
            () => DeliverResultCoreAsync(userId, ct), _logger, "reconciliation-notification", ct);
    }

    private async Task<bool> DeliverResultCoreAsync(Guid userId, CancellationToken ct)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        // Serializable maps to BEGIN IMMEDIATE on SQLite: the write lock is acquired before the
        // first read of the run, so a concurrent delivery either waits and re-reads the already
        // notified state or fails fast with a lock error and is retried by the next pass.
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct).ConfigureAwait(false);

        var run = await db.AccountReconciliationRuns
            .SingleOrDefaultAsync(r => r.OwnerUserId == userId, ct).ConfigureAwait(false);
        if (run == null || run.NotifiedUtc.HasValue
            || (run.Status != AccountReconciliationStatus.Completed && run.Status != AccountReconciliationStatus.Failed))
        {
            return false;
        }

        var key = run.Status == AccountReconciliationStatus.Completed
            ? $"account-reconciliation:completed:{run.Id}"
            : $"account-reconciliation:failed:{run.Id}:{run.AttemptCount}";

        // reuse an existing notification of the same key: no duplicates even when a previous
        // attempt wrote the row but crashed before marking the run
        var existing = await db.Notifications
            .FirstOrDefaultAsync(n => n.OwnerUserId == userId && n.TriggerEventKey == key, ct).ConfigureAwait(false);
        if (existing == null)
        {
            var preferredLanguage = await LoadPreferredLanguageAsync(db, userId, ct).ConfigureAwait(false);
            var (title, message, type) = ComposeResultText(run, preferredLanguage);
            db.Notifications.Add(new Notification
            {
                OwnerUserId = userId,
                Title = title,
                Message = message,
                Type = type,
                Target = NotificationTarget.HomePage,
                ScheduledDateUtc = DateTime.UtcNow,
                IsEnabled = true,
                IsDismissed = false,
                CreatedUtc = DateTime.UtcNow,
                TriggerEventKey = key
            });
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
        }

        // read-back proof inside the same transaction: without a durably written notification
        // the run must never be marked as notified
        var delivered = await db.Notifications
            .AnyAsync(n => n.OwnerUserId == userId && n.TriggerEventKey == key, ct).ConfigureAwait(false);
        if (!delivered)
        {
            throw new InvalidOperationException($"The reconciliation notification of run {run.Id} could not be written.");
        }

        run.MarkNotified();
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);

        _logger.LogInformation("Reconciliation result notification delivered for run {RunId} of user {UserId} (status {Status})",
            run.Id, userId, run.Status);
        return true;
    }

    /// <inheritdoc />
    public async Task<int> DeliverPendingAsync(CancellationToken ct = default)
    {
        List<Guid> userIds;
        await using (var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false))
        {
            userIds = await db.AccountReconciliationRuns.AsNoTracking()
                .Where(r => r.NotifiedUtc == null
                    && (r.Status == AccountReconciliationStatus.Completed || r.Status == AccountReconciliationStatus.Failed))
                .Select(r => r.OwnerUserId)
                .ToListAsync(ct).ConfigureAwait(false);
        }

        var deliveredCount = 0;
        foreach (var userId in userIds)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (await DeliverResultAsync(userId, ct).ConfigureAwait(false))
                {
                    deliveredCount++;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // a lost race or a transient write failure must not stop the remaining users;
                // the next pass retries the delivery
                _logger.LogWarning(ex, "Pending reconciliation notification of user {UserId} could not be delivered yet", userId);
            }
        }
        return deliveredCount;
    }

    /// <inheritdoc />
    public async Task<bool> DeliverInterruptionAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var run = await db.AccountReconciliationRuns.AsNoTracking()
            .SingleOrDefaultAsync(r => r.OwnerUserId == userId, ct).ConfigureAwait(false);
        if (run == null
            || (run.Status != AccountReconciliationStatus.Pending && run.Status != AccountReconciliationStatus.Running))
        {
            return false;
        }

        // a queued or running reconciliation task means the run is not interrupted;
        // the queue is process-local, exactly like the tasks it tracks
        var hasActiveTask = _taskManager.GetAll().Any(t =>
            t.UserId == userId
            && t.Type == BackgroundTaskType.AccountReconciliation
            && (t.Status == BackgroundTaskStatus.Queued || t.Status == BackgroundTaskStatus.Running));
        if (hasActiveTask)
        {
            return false;
        }

        var key = $"account-reconciliation:interrupted:{run.Id}:{run.AttemptCount}";
        var alreadyNotified = await db.Notifications.AsNoTracking()
            .AnyAsync(n => n.OwnerUserId == userId && n.TriggerEventKey == key, ct).ConfigureAwait(false);
        if (alreadyNotified)
        {
            return false;
        }

        var preferredLanguage = await LoadPreferredLanguageAsync(db, userId, ct).ConfigureAwait(false);
        var title = BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Interrupted_Title");
        var message = BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Interrupted_Message");
        if (run.RestoreStartedUtc.HasValue)
        {
            message += " " + BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_InterruptedRestorePart");
        }

        db.Notifications.Add(new Notification
        {
            OwnerUserId = userId,
            Title = title,
            Message = message,
            Type = NotificationType.SystemAlert,
            Target = NotificationTarget.HomePage,
            ScheduledDateUtc = DateTime.UtcNow,
            IsEnabled = true,
            IsDismissed = false,
            CreatedUtc = DateTime.UtcNow,
            TriggerEventKey = key
        });
        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        _logger.LogInformation("Reconciliation interruption notification delivered for run {RunId} of user {UserId} (attempt {Attempt})",
            run.Id, userId, run.AttemptCount);
        return true;
    }

    private (string Title, string Message, NotificationType Type) ComposeResultText(AccountReconciliationRun run, string? preferredLanguage)
    {
        if (run.Status == AccountReconciliationStatus.Failed)
        {
            var failedMessage = BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Failed_Message");
            if (run.UnresolvedAccountCount > 0)
            {
                failedMessage += " " + BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Failed_UnresolvedPart", run.UnresolvedAccountCount);
            }
            if (run.LastErrorCode == FinanceManager.Application.Accounts.AccountReconciliationErrorCodes.TargetUnreadable)
            {
                // E4 durable: the hint names the backup restore as the way out — counts only,
                // never amounts, account names or raw values
                failedMessage += " " + BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Failed_BackupHint");
            }
            return (
                BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Failed_Title"),
                failedMessage,
                NotificationType.SystemAlert);
        }

        string message;
        if (run.BalanceDeviationCount == 0 && run.AggregateDeviationCount == 0)
        {
            message = BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Completed_NoDeviations", run.AccountCount);
        }
        else
        {
            message = BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Completed_Message",
                run.AccountCount, run.BalanceDeviationCount, run.AggregateDeviationCount);
        }
        if (run.UnresolvedAccountCount > 0)
        {
            message += " " + BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_UnresolvedPart", run.UnresolvedAccountCount);
        }
        if (run.RestoreStartedUtc.HasValue)
        {
            message += " " + BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_InterruptedRestorePart");
        }
        return (
            BackgroundTextFormatter.Format(_localizer, preferredLanguage, "Reconciliation_Completed_Title"),
            message,
            NotificationType.EventDriven);
    }

    private static async Task<string?> LoadPreferredLanguageAsync(AppDbContext db, Guid userId, CancellationToken ct)
    {
        return await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.PreferredLanguage)
            .FirstOrDefaultAsync(ct).ConfigureAwait(false);
    }
}
