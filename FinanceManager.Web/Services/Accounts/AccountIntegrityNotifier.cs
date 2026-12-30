using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Notifications;
using FinanceManager.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Web.Services.Accounts;

/// <summary>
/// Default implementation of <see cref="IAccountIntegrityNotifier"/>. The repetition rule keys
/// on the notification row itself: a notification whose key (account plus fingerprint) is
/// younger than 24 hours suppresses the repeat; an older row is reactivated in place, so the
/// same divergence never produces duplicate rows. The finding fingerprint is part of the key,
/// therefore a changed divergence gets a new key and is reported immediately.
/// </summary>
public sealed class AccountIntegrityNotifier : IAccountIntegrityNotifier
{
    /// <summary>
    /// Fixed repetition interval of an unchanged finding: 24 hours, deliberately a constant
    /// and not configurable.
    /// </summary>
    /// <value>Festes Wiederholungsintervall unveränderter Integritätsbefunde.</value>
    internal static readonly TimeSpan RepeatInterval = TimeSpan.FromHours(24);

    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly IStringLocalizer<Pages> _localizer;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AccountIntegrityNotifier> _logger;

    /// <summary>
    /// Creates the notifier.
    /// </summary>
    /// <param name="dbContextFactory">Factory for short-lived contexts.</param>
    /// <param name="localizer">Pages localizer for the notification texts.</param>
    /// <param name="timeProvider">Time source of the repetition rule.</param>
    /// <param name="logger">Logger.</param>
    /// <returns>The result.</returns>
    public AccountIntegrityNotifier(
        IDbContextFactory<AppDbContext> dbContextFactory,
        IStringLocalizer<Pages> localizer,
        TimeProvider timeProvider,
        ILogger<AccountIntegrityNotifier> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<int> NotifyAsync(Guid userId, IReadOnlyList<AccountIntegrityFinding> findings, CancellationToken ct = default)
    {
        if (findings.Count == 0)
        {
            return 0;
        }

        await using var db = await _dbContextFactory.CreateDbContextAsync(ct).ConfigureAwait(false);
        var preferredLanguage = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.PreferredLanguage)
            .FirstOrDefaultAsync(ct).ConfigureAwait(false);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var notifiedCount = 0;
        foreach (var finding in findings)
        {
            ct.ThrowIfCancellationRequested();
            var key = $"account-integrity:{finding.AccountId}:{finding.Fingerprint}";
            var existing = await db.Notifications
                .FirstOrDefaultAsync(n => n.OwnerUserId == userId && n.TriggerEventKey == key, ct).ConfigureAwait(false);

            if (existing != null && now - existing.CreatedUtc < RepeatInterval)
            {
                // unchanged finding already reported within the last 24 hours
                continue;
            }

            var title = BackgroundTextFormatter.Format(_localizer, preferredLanguage, "AccountIntegrity_Finding_Title", finding.AccountName);
            string message;
            if (finding.BalanceDifference.HasValue)
            {
                message = BackgroundTextFormatter.Format(_localizer, preferredLanguage, "AccountIntegrity_Finding_Message",
                    finding.AccountName, finding.BalanceDifference.Value, finding.DivergingPeriodCount);
            }
            else
            {
                // a value could not be read: report it as unreadable, never as zero
                message = BackgroundTextFormatter.Format(_localizer, preferredLanguage, "AccountIntegrity_Finding_UnreadableMessage",
                    finding.AccountName, finding.DivergingPeriodCount);
            }

            if (existing == null)
            {
                db.Notifications.Add(new Notification
                {
                    OwnerUserId = userId,
                    Title = title,
                    Message = message,
                    Type = NotificationType.SystemAlert,
                    Target = NotificationTarget.HomePage,
                    ScheduledDateUtc = now,
                    IsEnabled = true,
                    IsDismissed = false,
                    CreatedUtc = now,
                    TriggerEventKey = key
                });
            }
            else
            {
                // reuse the existing row after the repeat interval: reactivate it in place
                // instead of creating a duplicate
                existing.Title = title;
                existing.Message = message;
                existing.ScheduledDateUtc = now;
                existing.IsEnabled = true;
                existing.IsDismissed = false;
                existing.CreatedUtc = now;
                existing.ModifiedUtc = now;
            }
            notifiedCount++;
        }

        if (notifiedCount > 0)
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Integrity findings notified for user {UserId}: {Count} notification(s)", userId, notifiedCount);
        }
        return notifiedCount;
    }
}
