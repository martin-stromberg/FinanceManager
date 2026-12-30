using FinanceManager.Domain.Notifications;
using FinanceManager.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Watches the account integrity monitor from the outside — a hanging monitor cannot report
/// its own failure. When the last successful pass (or, before the first pass, the service
/// start) is older than interval plus stall tolerance, the watchdog writes a critical log
/// entry and a technical notification to every active administrator, at most once every
/// 24 hours per failure. The notification contains only the time of the last successful check
/// — never user names, accounts, amounts or finding counts. The next successful pass ends the
/// failure and is logged.
/// </summary>
public sealed class AccountIntegrityMonitorWatchdog : BackgroundService
{
    /// <summary>
    /// Trigger key of the stall notification. Constant per failure class; the key has no
    /// navigation target and therefore no open button.
    /// </summary>
    internal const string StallTriggerKey = "account-integrity-monitor:stalled";

    private static readonly TimeSpan RepeatInterval = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<AccountIntegrityMonitorOptions> _options;
    private readonly AccountIntegrityMonitorState _state;
    private readonly TimeProvider _timeProvider;
    private readonly IStringLocalizer<Pages> _localizer;
    private readonly ILogger<AccountIntegrityMonitorWatchdog> _logger;

    private bool _failureActive;

    /// <summary>
    /// Creates the watchdog.
    /// </summary>
    /// <param name="scopeFactory">Factory for a scope per check.</param>
    /// <param name="options">Validated monitor configuration.</param>
    /// <param name="state">Runtime state of the monitor.</param>
    /// <param name="timeProvider">Time source of check interval and repetition rule.</param>
    /// <param name="localizer">Pages localizer for the notification texts.</param>
    /// <param name="logger">Logger.</param>
    /// <returns>The result.</returns>
    public AccountIntegrityMonitorWatchdog(
        IServiceScopeFactory scopeFactory,
        IOptions<AccountIntegrityMonitorOptions> options,
        AccountIntegrityMonitorState state,
        TimeProvider timeProvider,
        IStringLocalizer<Pages> localizer,
        ILogger<AccountIntegrityMonitorWatchdog> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Enabled is read at service start so test hosts can override the configuration value
        if (!_options.Value.Enabled)
        {
            _logger.LogWarning("Account integrity monitor watchdog is disabled together with the monitor (Workers:AccountIntegrityMonitor:Enabled=false).");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_options.Value.WatchdogInterval, _timeProvider, stoppingToken).ConfigureAwait(false);
                await CheckOnceAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Account integrity monitor watchdog check failed");
            }
        }
    }

    /// <summary>
    /// Executes one stall check: compares the age of the last monitor activity against the
    /// stall threshold, raises the administrator alarm at most once every 24 hours per failure
    /// and logs the end of a failure when the monitor recovers.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the check has finished.</returns>
    internal async Task CheckOnceAsync(CancellationToken ct = default)
    {
        var options = _options.Value;
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var lastActivity = _state.LastActivityUtc;

        if (lastActivity == null)
        {
            // the monitor never started in this process; nothing to compare yet
            return;
        }

        var age = now - lastActivity.Value;
        if (age <= options.StallThreshold)
        {
            if (_failureActive)
            {
                _failureActive = false;
                _logger.LogInformation("Account integrity monitor recovered: a pass completed successfully again");
            }
            return;
        }

        _failureActive = true;

        // deduplicate against the persisted notifications as well: a process restart must not
        // re-alarm within the 24-hour repetition interval of the same continuing failure
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var lastAlarmUtc = await db.Notifications.AsNoTracking()
            .Where(n => n.TriggerEventKey == StallTriggerKey)
            .MaxAsync(n => (DateTime?)n.CreatedUtc, ct).ConfigureAwait(false);

        if (lastAlarmUtc.HasValue && now - lastAlarmUtc.Value < RepeatInterval)
        {
            // at most one alarm every 24 hours: covers both the continuing failure and a
            // process restart, where an already alarmed failure must not be alarmed again
            return;
        }

        _logger.LogCritical(
            "Account integrity monitor stalled: no successful pass for {AgeMinutes} minutes (threshold {ThresholdMinutes} minutes)",
            (int)age.TotalMinutes, (int)options.StallThreshold.TotalMinutes);

        var admins = await db.Users.AsNoTracking()
            .Where(u => u.IsAdmin && u.Active)
            .Select(u => new { u.Id, u.PreferredLanguage })
            .ToListAsync(ct).ConfigureAwait(false);
        if (admins.Count == 0)
        {
            // there is no other permissible recipient for the operational alarm
            _logger.LogCritical("Account integrity monitor stalled, but no active administrator exists to notify");
            return;
        }

        // technical content only: the time of the last successful check and the technical
        // disturbance — never user names, accounts, amounts or finding counts
        foreach (var admin in admins)
        {
            var title = BackgroundTextFormatter.Format(_localizer, admin.PreferredLanguage, "AccountIntegrityMonitor_Stalled_Title");
            var message = BackgroundTextFormatter.Format(_localizer, admin.PreferredLanguage, "AccountIntegrityMonitor_Stalled_Message",
                lastActivity.Value.ToString("u"));

            var existing = await db.Notifications
                .FirstOrDefaultAsync(n => n.OwnerUserId == admin.Id && n.TriggerEventKey == StallTriggerKey, ct).ConfigureAwait(false);
            if (existing != null)
            {
                existing.Title = title;
                existing.Message = message;
                existing.ScheduledDateUtc = now;
                existing.IsEnabled = true;
                existing.IsDismissed = false;
                existing.CreatedUtc = now;
                existing.ModifiedUtc = now;
            }
            else
            {
                db.Notifications.Add(new Notification
                {
                    OwnerUserId = admin.Id,
                    Title = title,
                    Message = message,
                    Type = NotificationType.SystemAlert,
                    Target = NotificationTarget.HomePage,
                    ScheduledDateUtc = now,
                    IsEnabled = true,
                    IsDismissed = false,
                    CreatedUtc = now,
                    TriggerEventKey = StallTriggerKey
                });
            }
        }
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
