using System.Collections.Concurrent;
using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Periodic, strictly read-only integrity monitor: compares raw bank postings, bank posting
/// aggregates and carried-forward balances of every account of every active user and reports
/// confirmed divergences to the owning user. The monitor never corrects data and never starts
/// a rebuild. A divergence is reported only when two measurements taken
/// <c>ConfirmationDelaySeconds</c> apart produce identical findings; users with overlapping
/// maintenance work (reconciliation, restore, rebuild, demo data) are deferred, and the third
/// consecutive deferral marks the pass as unsuccessful. Only a fully successful pass updates
/// <see cref="AccountIntegrityMonitorState.LastCompletedUtc"/> for the watchdog.
/// </summary>
public sealed class AccountIntegrityMonitor : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<AccountIntegrityMonitorOptions> _options;
    private readonly AccountIntegrityMonitorState _state;
    private readonly IUserMaintenanceGate _gate;
    private readonly IBackgroundTaskManager _taskManager;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AccountIntegrityMonitor> _logger;

    private readonly ConcurrentDictionary<Guid, int> _consecutiveDeferrals = new();

    /// <summary>
    /// Creates the monitor.
    /// </summary>
    /// <param name="scopeFactory">Factory for a scope per pass.</param>
    /// <param name="options">Validated monitor configuration.</param>
    /// <param name="state">Shared runtime state observed by the watchdog.</param>
    /// <param name="gate">Maintenance gate, only observed, never acquired.</param>
    /// <param name="taskManager">Process-wide task queue, only observed.</param>
    /// <param name="timeProvider">Time source of schedule and delays.</param>
    /// <param name="logger">Logger.</param>
    /// <returns>The result.</returns>
    public AccountIntegrityMonitor(
        IServiceScopeFactory scopeFactory,
        IOptions<AccountIntegrityMonitorOptions> options,
        AccountIntegrityMonitorState state,
        IUserMaintenanceGate gate,
        IBackgroundTaskManager taskManager,
        TimeProvider timeProvider,
        ILogger<AccountIntegrityMonitor> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _taskManager = taskManager ?? throw new ArgumentNullException(nameof(taskManager));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Enabled is read at service start (not at registration time) so test hosts can
        // override the configuration value; a disabled monitor is an operational decision
        // and therefore logged as a warning
        var options = _options.Value;
        if (!options.Enabled)
        {
            _logger.LogWarning("Account integrity monitor is disabled (Workers:AccountIntegrityMonitor:Enabled=false). Divergences are not detected.");
            return;
        }

        _state.RecordServiceStart(_timeProvider.GetUtcNow().UtcDateTime);

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(options.InitialDelaySeconds), _timeProvider, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        var interval = TimeSpan.FromSeconds(options.IntervalSeconds);
        var nextScheduled = _timeProvider.GetUtcNow() + interval;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var success = await RunPassAsync(stoppingToken).ConfigureAwait(false);
                if (success)
                {
                    _state.RecordSuccessfulPass(_timeProvider.GetUtcNow().UtcDateTime);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Account integrity monitor pass failed unexpectedly");
            }

            // the next pass starts one interval after the scheduled start of the previous one;
            // slots missed because a pass overran are skipped, not caught up
            var now = _timeProvider.GetUtcNow();
            while (nextScheduled <= now)
            {
                nextScheduled += interval;
            }
            var delay = nextScheduled - now;
            if (delay > TimeSpan.Zero)
            {
                try
                {
                    await Task.Delay(delay, _timeProvider, stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    private enum UserOutcome
    {
        Clean,
        Findings,
        Deferred,
        Failed
    }

    private sealed class FirstRoundResult
    {
        public UserOutcome Outcome { get; set; }
        public List<AccountIntegrityFinding> Findings { get; set; } = new();
    }

    /// <summary>
    /// Executes one full pass over all active users: first measurement per user with overlap
    /// checks before and after, the confirming second measurement after the configured delay,
    /// divergence notifications for identical findings, and the catch-up delivery of pending
    /// reconciliation notifications including the once-per-attempt interruption hint.
    /// </summary>
    /// <param name="ct">Cancellation token of the hosting service.</param>
    /// <returns>True when the pass was fully successful; false when any user check failed,
    /// hit the time limit or was deferred for the third consecutive time.</returns>
    internal async Task<bool> RunPassAsync(CancellationToken ct)
    {
        var options = _options.Value;
        var passSuccessful = true;

        using var passCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        passCts.CancelAfter(options.PassTimeLimit);
        var passToken = passCts.Token;
        var passDeadline = _timeProvider.GetUtcNow() + options.PassTimeLimit;

        using var scope = _scopeFactory.CreateScope();
        var checkService = scope.ServiceProvider.GetRequiredService<IAccountIntegrityCheckService>();
        var integrityNotifier = scope.ServiceProvider.GetRequiredService<IAccountIntegrityNotifier>();
        var reconciliationNotifier = scope.ServiceProvider.GetRequiredService<IAccountReconciliationNotifier>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var userIds = await db.Users.AsNoTracking()
            .Where(u => u.Active)
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .ToListAsync(ct).ConfigureAwait(false);

        var firstRound = new Dictionary<Guid, FirstRoundResult>();
        foreach (var userId in userIds)
        {
            if (ct.IsCancellationRequested)
            {
                throw new OperationCanceledException(ct);
            }
            var result = await MeasureUserAsync(checkService, userId, passDeadline, passToken).ConfigureAwait(false);
            if (result.Outcome == UserOutcome.Failed)
            {
                passSuccessful = false;
            }
            firstRound[userId] = result;
        }

        var affected = firstRound.Where(kv => kv.Value.Outcome is UserOutcome.Findings or UserOutcome.Deferred).Select(kv => kv.Key).ToList();
        if (affected.Count > 0)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(options.ConfirmationDelaySeconds), _timeProvider, passToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                // pass time limit hit during the confirmation delay: no second measurement
                _logger.LogWarning("Account integrity pass hit its time limit during the confirmation delay");
                return false;
            }

            foreach (var userId in affected)
            {
                if (ct.IsCancellationRequested)
                {
                    throw new OperationCanceledException(ct);
                }
                var first = firstRound[userId];
                var second = await MeasureUserAsync(checkService, userId, passDeadline, passToken).ConfigureAwait(false);

                if (second.Outcome == UserOutcome.Deferred)
                {
                    var count = _consecutiveDeferrals.AddOrUpdate(userId, 1, (_, c) => c + 1);
                    if (count >= 3)
                    {
                        passSuccessful = false;
                        _logger.LogWarning("User {UserId} was deferred for the {Count} consecutive time; pass counts as unsuccessful", userId, count);
                    }
                    continue;
                }
                _consecutiveDeferrals.TryRemove(userId, out _);

                if (second.Outcome == UserOutcome.Failed)
                {
                    passSuccessful = false;
                    continue;
                }

                if (first.Outcome == UserOutcome.Findings && second.Findings.Count > 0)
                {
                    var secondFingerprints = second.Findings.Select(f => f.Fingerprint).ToHashSet(StringComparer.Ordinal);
                    var confirmed = first.Findings.Where(f => secondFingerprints.Contains(f.Fingerprint)).ToList();
                    if (confirmed.Count > 0)
                    {
                        try
                        {
                            await integrityNotifier.NotifyAsync(userId, confirmed, passToken).ConfigureAwait(false);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            passSuccessful = false;
                            _logger.LogError(ex, "Integrity notification of user {UserId} failed", userId);
                        }
                    }
                }
                // a user deferred in the first round is only re-measured here: a single
                // measurement confirms nothing, so findings of this measurement are not
                // reported; the next regular pass confirms them with a second measurement
            }
        }

        // catch up reconciliation notifications lost between completion and delivery and the
        // once-per-attempt interruption hint of open runs without an active task
        try
        {
            await reconciliationNotifier.DeliverPendingAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            passSuccessful = false;
            _logger.LogError(ex, "Pending reconciliation notifications could not be delivered");
        }

        var openRunUsers = await db.AccountReconciliationRuns.AsNoTracking()
            .Where(r => r.Status == AccountReconciliationStatus.Pending
                || r.Status == AccountReconciliationStatus.Running)
            .Select(r => r.OwnerUserId)
            .ToListAsync(ct).ConfigureAwait(false);
        foreach (var userId in openRunUsers)
        {
            try
            {
                await reconciliationNotifier.DeliverInterruptionAsync(userId, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                passSuccessful = false;
                _logger.LogError(ex, "Reconciliation interruption notification of user {UserId} failed", userId);
            }
        }

        if (passToken.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // the pass did not finish within its time limit
            passSuccessful = false;
        }

        return passSuccessful;
    }

    private async Task<FirstRoundResult> MeasureUserAsync(
        IAccountIntegrityCheckService checkService,
        Guid userId,
        DateTimeOffset passDeadline,
        CancellationToken passToken)
    {
        var result = new FirstRoundResult();
        try
        {
            if (IsMaintenanceActive(userId))
            {
                result.Outcome = UserOutcome.Deferred;
                return result;
            }

            // a check that ignores cancellation must not hang the pass: bound the wait by the
            // remaining pass time. The underlying task keeps running detached and harmless
            // because the check service is strictly read-only.
            var remaining = passDeadline - _timeProvider.GetUtcNow();
            if (remaining <= TimeSpan.Zero)
            {
                result.Outcome = UserOutcome.Failed;
                return result;
            }

            IReadOnlyList<AccountIntegrityFinding> findings;
            try
            {
                var checkTask = checkService.CheckUserAsync(userId, passToken);
                findings = await checkTask.WaitAsync(remaining, CancellationToken.None).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                _logger.LogError("Integrity check of user {UserId} did not return within the pass time limit", userId);
                result.Outcome = UserOutcome.Failed;
                return result;
            }

            if (IsMaintenanceActive(userId))
            {
                // maintenance overlapped the measurement: discard it and defer the user
                result.Outcome = UserOutcome.Deferred;
                return result;
            }

            result.Findings = findings.ToList();
            result.Outcome = result.Findings.Count > 0 ? UserOutcome.Findings : UserOutcome.Clean;
            return result;
        }
        catch (OperationCanceledException) when (passToken.IsCancellationRequested)
        {
            // time limit or shutdown during this user's check
            result.Outcome = UserOutcome.Failed;
            return result;
        }
        catch (Exception ex)
        {
            // an error of one user stops neither the pass nor the other users
            _logger.LogError(ex, "Integrity check of user {UserId} failed", userId);
            result.Outcome = UserOutcome.Failed;
            return result;
        }
    }

    private bool IsMaintenanceActive(Guid userId)
    {
        if (_gate.IsOccupied(userId) || _gate.GetActiveOperationCount(userId) > 0)
        {
            return true;
        }
        return _taskManager.GetAll().Any(t =>
            t.UserId == userId
            && (t.Status == BackgroundTaskStatus.Queued || t.Status == BackgroundTaskStatus.Running)
            && (t.Type == BackgroundTaskType.AccountReconciliation
                || t.Type == BackgroundTaskType.BackupRestore
                || t.Type == BackgroundTaskType.RebuildAggregates
                || t.Type == BackgroundTaskType.CreateDemoData));
    }
}
