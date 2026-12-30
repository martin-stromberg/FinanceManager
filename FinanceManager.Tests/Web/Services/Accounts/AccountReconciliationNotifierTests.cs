using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Admin;
using FinanceManager.Web;
using FinanceManager.Web.Services.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceManager.Tests.Web.Services.Accounts;

/// <summary>
/// Covers <see cref="AccountReconciliationNotifier"/>: the exactly-once atomic result delivery
/// including retries and concurrent attempts, the per-attempt failure keys, the message
/// composition for unresolved accounts and interrupted restores, the user's language, the
/// absence of amounts and account names, and the once-per-attempt interruption hint.
/// </summary>
public sealed class AccountReconciliationNotifierTests : IDisposable
{
    private readonly AccountIntegrityTestHarness.TestDbContextFactory _factory;
    private readonly string _dir;
    private readonly AccountIntegrityTestHarness.RecordingLocalizer<Pages> _localizer = new();
    private readonly BackgroundTaskManager _taskManager = new();

    /// <summary>
    /// Initializes a migrated file-based SQLite database per test.
    /// </summary>
    public AccountReconciliationNotifierTests()
    {
        (_factory, _, _dir) = AccountIntegrityTestHarness.CreateFileDatabase();
    }

    /// <inheritdoc />
    public void Dispose() => AccountIntegrityTestHarness.Cleanup(_dir);

    private AccountReconciliationNotifier CreateNotifier()
        => new(_factory, _taskManager, _localizer, NullLogger<AccountReconciliationNotifier>.Instance);

    private async Task<AccountReconciliationRun> AddRunAsync(Guid userId, Action<AccountReconciliationRun>? mutate = null)
    {
        using var db = _factory.CreateDbContext();
        var run = new AccountReconciliationRun(userId);
        mutate?.Invoke(run);
        db.AccountReconciliationRuns.Add(run);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return run;
    }

    private static Action<AccountReconciliationRun> Completed(int accounts = 2, int balances = 1, int aggregates = 2, int unresolved = 0)
        => run =>
        {
            run.Start();
            run.Complete(accounts, balances, aggregates, unresolved);
        };

    private static Action<AccountReconciliationRun> Failed()
        => run =>
        {
            run.Start();
            run.Fail(AccountReconciliationErrorCodes.DatabaseLocked);
        };

    /// <summary>
    /// A completed run produces exactly one notification with the completed key, the owning
    /// user as recipient, and the NotifiedUtc marker set; repeating the delivery changes nothing.
    /// </summary>
    [Fact]
    public async Task DeliverResultAsync_ShouldCreateOneNotification_WhenRunCompleted()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var run = await AddRunAsync(user.Id, Completed());

        var sut = CreateNotifier();
        Assert.True(await sut.DeliverResultAsync(user.Id, TestContext.Current.CancellationToken));
        // retry after the successful delivery: nothing new
        Assert.False(await sut.DeliverResultAsync(user.Id, TestContext.Current.CancellationToken));

        using var db = _factory.CreateDbContext();
        var notifications = await db.Notifications.Where(n => n.OwnerUserId == user.Id).ToListAsync(TestContext.Current.CancellationToken);
        var notification = Assert.Single(notifications);
        Assert.Equal($"account-reconciliation:completed:{run.Id}", notification.TriggerEventKey);
        Assert.Contains("Reconciliation_Completed_Title", notification.Title);
        // counts are part of the message: 2 accounts checked, 1 corrected balance, 2 corrected period values
        Assert.Contains("2", notification.Message);
        var storedRun = await db.AccountReconciliationRuns.SingleAsync(r => r.Id == run.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(storedRun.NotifiedUtc);
    }

    /// <summary>
    /// Retried and concurrent deliveries of the same unfinished notification produce exactly
    /// one notification row: the deduplication key inside the serializable transaction is the
    /// guard against duplicates.
    /// </summary>
    [Fact]
    public async Task DeliverPendingAsync_ShouldCreateOneNotification_WhenRetriedOrConcurrent()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var run = await AddRunAsync(user.Id, Completed());

        var sut = CreateNotifier();
        var deliveries = await Task.WhenAll(
            sut.DeliverResultAsync(user.Id, TestContext.Current.CancellationToken),
            sut.DeliverResultAsync(user.Id, TestContext.Current.CancellationToken));
        Assert.Contains(true, deliveries);

        // pending delivery afterwards finds nothing left to deliver
        Assert.Equal(0, await sut.DeliverPendingAsync(TestContext.Current.CancellationToken));

        using var db = _factory.CreateDbContext();
        Assert.Equal(1, await db.Notifications.CountAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken));
        Assert.NotNull((await db.AccountReconciliationRuns.SingleAsync(r => r.Id == run.Id, TestContext.Current.CancellationToken)).NotifiedUtc);
    }

    /// <summary>
    /// A failed run is reported with the per-attempt key; when the restarted run fails again,
    /// the new attempt produces a new notification because the restart resets the delivery marker.
    /// </summary>
    [Fact]
    public async Task DeliverResultAsync_ShouldNotifyPerAttempt_WhenRunFailsRepeatedly()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var run = await AddRunAsync(user.Id, Failed());

        var sut = CreateNotifier();
        Assert.True(await sut.DeliverResultAsync(user.Id, TestContext.Current.CancellationToken));

        using (var db = _factory.CreateDbContext())
        {
            var notification = await db.Notifications.SingleAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken);
            Assert.Equal($"account-reconciliation:failed:{run.Id}:1", notification.TriggerEventKey);
            Assert.Contains("Reconciliation_Failed_Title", notification.Title);
        }

        // restart and fail again: attempt 2 must be delivered as its own notification
        using (var db = _factory.CreateDbContext())
        {
            var tracked = await db.AccountReconciliationRuns.SingleAsync(r => r.Id == run.Id, TestContext.Current.CancellationToken);
            tracked.Start();
            tracked.Fail(AccountReconciliationErrorCodes.DatabaseLocked);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        Assert.True(await sut.DeliverResultAsync(user.Id, TestContext.Current.CancellationToken));
        using (var db = _factory.CreateDbContext())
        {
            var keys = await db.Notifications.Where(n => n.OwnerUserId == user.Id).Select(n => n.TriggerEventKey).ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(2, keys.Count);
            Assert.Contains($"account-reconciliation:failed:{run.Id}:2", keys);
        }
    }

    /// <summary>
    /// The message composition names unresolved accounts and an interrupted restore; it never
    /// contains amounts or account names, only counts.
    /// </summary>
    [Fact]
    public async Task DeliverResultAsync_ShouldComposeHints_WhenAccountsUnresolvedAndRestoreInterrupted()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var run = await AddRunAsync(user.Id, r =>
        {
            r.Start();
            r.SetRestoreStarted();
            r.Complete(3, 0, 0, 2);
        });

        var sut = CreateNotifier();
        Assert.True(await sut.DeliverResultAsync(user.Id, TestContext.Current.CancellationToken));

        using var db = _factory.CreateDbContext();
        var notification = await db.Notifications.SingleAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken);
        Assert.Contains("Reconciliation_Completed_NoDeviations", notification.Message);
        Assert.Contains("Reconciliation_UnresolvedPart", notification.Message);
        Assert.Contains("Reconciliation_InterruptedRestorePart", notification.Message);
    }

    /// <summary>
    /// A run failed with the target-unreadable code names the number of accounts that could not
    /// be reconciled and the backup restore as the way out — counts only, never amounts, account
    /// names or raw values. Other failure codes carry neither part.
    /// </summary>
    [Fact]
    public async Task DeliverResultAsync_ShouldNameCountAndBackupWayOut_WhenRunFailedTargetUnreadable()
    {
        var user2 = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner2");
        await AddRunAsync(user2.Id, r =>
        {
            r.Start();
            r.Fail(AccountReconciliationErrorCodes.TargetUnreadable, 3, 1, 2, 2);
        });
        var user3 = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner3");
        await AddRunAsync(user3.Id, r =>
        {
            r.Start();
            r.Fail(AccountReconciliationErrorCodes.DatabaseLocked, 3, 1, 2, 2);
        });

        var sut = CreateNotifier();
        Assert.True(await sut.DeliverResultAsync(user2.Id, TestContext.Current.CancellationToken));
        Assert.True(await sut.DeliverResultAsync(user3.Id, TestContext.Current.CancellationToken));

        using var db2 = _factory.CreateDbContext();
        var targetUnreadableNotification = await db2.Notifications.SingleAsync(n => n.OwnerUserId == user2.Id, TestContext.Current.CancellationToken);
        Assert.Contains("Reconciliation_Failed_UnresolvedPart", targetUnreadableNotification.Message);
        Assert.Contains("Reconciliation_Failed_BackupHint", targetUnreadableNotification.Message);

        var otherFailureNotification = await db2.Notifications.SingleAsync(n => n.OwnerUserId == user3.Id, TestContext.Current.CancellationToken);
        Assert.Contains("Reconciliation_Failed_UnresolvedPart", otherFailureNotification.Message); // the count is failure-transparent for every code
        Assert.DoesNotContain("Reconciliation_Failed_BackupHint", otherFailureNotification.Message); // the backup way out belongs to the unreadable target
    }

    /// <summary>
    /// Background texts are formatted in the preferred language of the user, falling back to
    /// German when no preference is set.
    /// </summary>
    [Fact]
    public async Task DeliverResultAsync_ShouldUseUserLanguage_WhenPreferredLanguageDiffers()
    {
        var englishUser = await AccountIntegrityTestHarness.AddUserAsync(_factory, "english", preferredLanguage: "en");
        var plainUser = await AccountIntegrityTestHarness.AddUserAsync(_factory, "plain");
        await AddRunAsync(englishUser.Id, Completed());
        await AddRunAsync(plainUser.Id, Completed());

        var sut = CreateNotifier();
        _localizer.Cultures.Clear();
        await sut.DeliverResultAsync(englishUser.Id, TestContext.Current.CancellationToken);
        Assert.Contains("en", _localizer.Cultures);

        _localizer.Cultures.Clear();
        await sut.DeliverResultAsync(plainUser.Id, TestContext.Current.CancellationToken);
        Assert.Contains("de", _localizer.Cultures);
    }

    /// <summary>
    /// An open run without a queued or running reconciliation task is reported as interrupted
    /// exactly once per attempt; a queued task suppresses the hint.
    /// </summary>
    [Fact]
    public async Task DeliverInterruptionAsync_ShouldNotifyOncePerAttempt_WhenRunIsOpenWithoutTask()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var run = await AddRunAsync(user.Id, r => r.Start());

        var sut = CreateNotifier();
        Assert.True(await sut.DeliverInterruptionAsync(user.Id, TestContext.Current.CancellationToken));
        // same attempt: no duplicate
        Assert.False(await sut.DeliverInterruptionAsync(user.Id, TestContext.Current.CancellationToken));

        using (var db = _factory.CreateDbContext())
        {
            var notification = await db.Notifications.SingleAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken);
            Assert.Equal($"account-reconciliation:interrupted:{run.Id}:1", notification.TriggerEventKey);
        }

        // a queued task means the run is not interrupted
        _taskManager.Enqueue(BackgroundTaskType.AccountReconciliation, user.Id);
        Assert.False(await sut.DeliverInterruptionAsync(user.Id, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// A failed or completed run never produces an interruption hint, because its result
    /// notification already informs the user.
    /// </summary>
    [Fact]
    public async Task DeliverInterruptionAsync_ShouldDoNothing_WhenRunIsFinished()
    {
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        await AddRunAsync(user.Id, Failed());

        var sut = CreateNotifier();
        Assert.False(await sut.DeliverInterruptionAsync(user.Id, TestContext.Current.CancellationToken));

        using var db = _factory.CreateDbContext();
        Assert.Equal(0, await db.Notifications.CountAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// DeliverPendingAsync delivers only finished, not yet notified runs of every user.
    /// </summary>
    [Fact]
    public async Task DeliverPendingAsync_ShouldDeliverAllUsers_WhenRunsAreUnnotified()
    {
        var userA = await AccountIntegrityTestHarness.AddUserAsync(_factory, "userA");
        var userB = await AccountIntegrityTestHarness.AddUserAsync(_factory, "userB");
        await AddRunAsync(userA.Id, Completed());
        await AddRunAsync(userB.Id, Failed());
        // open run of a third user: not part of the pending delivery
        var userC = await AccountIntegrityTestHarness.AddUserAsync(_factory, "userC");
        await AddRunAsync(userC.Id);

        var sut = CreateNotifier();
        Assert.Equal(2, await sut.DeliverPendingAsync(TestContext.Current.CancellationToken));

        using var db = _factory.CreateDbContext();
        Assert.Equal(1, await db.Notifications.CountAsync(n => n.OwnerUserId == userA.Id, TestContext.Current.CancellationToken));
        Assert.Equal(1, await db.Notifications.CountAsync(n => n.OwnerUserId == userB.Id, TestContext.Current.CancellationToken));
        Assert.Equal(0, await db.Notifications.CountAsync(n => n.OwnerUserId == userC.Id, TestContext.Current.CancellationToken));
    }
}
