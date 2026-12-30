using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Notifications;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Admin;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinanceManager.Tests.Integration.Accounts;

/// <summary>
/// Integration tests of the account integrity monitor against a file-backed database with the
/// real hosted monitor and watchdog services: a notification write lost between completion and
/// delivery is caught up exactly once (F7), one user's unreadable data stops neither the pass
/// nor the other users (F8), a hanging check is reported to the administrators by the watchdog
/// (F9) and maintenance work defers the measurement instead of raising a false alarm, with a
/// successful later measurement (F10). The monitor intervals are scaled down to a few seconds
/// through the configuration - the scheduling logic itself is unchanged.
/// </summary>
public sealed class AccountIntegrityMonitorTests
{
    private static void UseShortMonitorIntervals(TestWebApplicationFactory factory)
    {
        factory.ConfigurationOverrides["Workers:AccountIntegrityMonitor:InitialDelaySeconds"] = "1";
        factory.ConfigurationOverrides["Workers:AccountIntegrityMonitor:IntervalSeconds"] = "4";
        factory.ConfigurationOverrides["Workers:AccountIntegrityMonitor:ConfirmationDelaySeconds"] = "2";
        factory.ConfigurationOverrides["Workers:AccountIntegrityMonitor:StallToleranceSeconds"] = "9";
    }

    private static FinanceManager.Shared.ApiClient CreateApiClient(TestWebApplicationFactory factory)
    {
        var http = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        return new FinanceManager.Shared.ApiClient(http);
    }

    private static async Task<Guid> RegisterUserAsync(TestWebApplicationFactory factory, string databasePath, string prefix, CancellationToken ct)
    {
        var api = CreateApiClient(factory);
        var username = $"{prefix}_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: "Europe/Berlin"), ct);
        var idText = await IntegrationTestHelper.ScalarAsync(databasePath,
            $"SELECT Id FROM AspNetUsers WHERE UserName = '{username}'", ct);
        Assert.NotNull(idText);
        return Guid.Parse(Convert.ToString(idText, System.Globalization.CultureInfo.InvariantCulture)!);
    }

    /// <summary>
    /// Creates a bank account whose carried-forward balance diverges from its (missing) bank
    /// postings - a persistent, real balance divergence the read-only monitor must report.
    /// </summary>
    /// <param name="databasePath">Pfad zur SQLite-Datenbankdatei.</param>
    /// <param name="userId">Eindeutige ID des Besitzers beziehungsweise Benutzers.</param>
    /// <param name="name">Name des anzulegenden Kontos beziehungsweise Benutzers.</param>
    /// <param name="balance">Ausgangssaldo des Testkontos.</param>
    /// <param name="ct">Abbruchtoken des asynchronen Vorgangs.</param>
    /// <returns>Die ID des neu angelegten divergenten Kontos.</returns>
    private static async Task<Guid> SeedDivergentAccountAsync(string databasePath, Guid userId, string name, decimal balance, CancellationToken ct)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={databasePath};Pooling=False").Options;
        await using var db = new AppDbContext(options);
        var contact = new Contact(userId, $"{name} Bank", ContactType.Bank, null);
        var account = new Account(userId, AccountType.Giro, name, null, contact.Id);
        account.AdjustBalance(balance);
        db.Add(contact);
        db.Add(account);
        await db.SaveChangesAsync(ct);
        return account.Id;
    }

    private static string IntegrityKeyLike(Guid accountId) =>
        $"SELECT COUNT(*) FROM Notifications WHERE TriggerEventKey LIKE 'account-integrity:{accountId:D}:%'";

    /// <summary>
    /// Fails exactly the first SaveChanges that inserts a notification with an
    /// account-reconciliation trigger key, simulating the loss of the first notification write
    /// at the storage layer. Later writes pass - the interceptor is deliberately one-shot.
    /// </summary>
    private sealed class FailFirstReconciliationNotificationInterceptor : SaveChangesInterceptor
    {
        private int _fired;

        public bool Fired => Volatile.Read(ref _fired) != 0;

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            ThrowOnce(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            ThrowOnce(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void ThrowOnce(DbContext? context)
        {
            if (context == null || Fired)
            {
                return;
            }

            var inserting = context.ChangeTracker.Entries<Notification>().Any(e =>
                e.State == EntityState.Added
                && e.Entity.TriggerEventKey != null
                && e.Entity.TriggerEventKey.StartsWith("account-reconciliation:", StringComparison.Ordinal));
            if (inserting)
            {
                Interlocked.Exchange(ref _fired, 1);
                throw new InvalidOperationException("Simulated failure of the first reconciliation notification write.");
            }
        }
    }

    /// <summary>
    /// F7: when the first write of the completion notification fails, the run stays completed
    /// but unnotified; the monitor catches the delivery up in a later pass - exactly one
    /// notification row, no duplicate. The interceptor assertion proves the first write really
    /// failed, so the delivered notification is the catch-up and not the original delivery.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Monitor_ShouldDeliverPendingNotification_WhenFirstWriteFailed()
    {
        using var databaseFile = new TestDatabaseFile();
        var interceptor = new FailFirstReconciliationNotificationInterceptor();
        var connectionString = databaseFile.ConnectionString;
        using var factory = new TestWebApplicationFactory
        {
            DatabaseFile = databaseFile,
            RunnerMode = BackgroundTaskRunnerMode.Automatic,
            EnableIntegrityMonitor = true,
            ServiceOverrides = services =>
            {
                foreach (var descriptor in services.Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)).ToList())
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlite(connectionString).AddInterceptors(interceptor));
            }
        };
        UseShortMonitorIntervals(factory);
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        // the automatic runner executes the bootstrap administrator's run; the first notification
        // write fails at the storage layer
        Assert.True(await IntegrationTestHelper.WaitUntilAsync(() => interceptor.Fired, TimeSpan.FromSeconds(30)),
            "The first notification write never failed - the simulated storage failure did not reach the notifier.");

        // the monitor catches the delivery up: exactly one result notification for the run and
        // the run marked as notified
        var delivered = await IntegrationTestHelper.WaitUntilAsync(async () =>
            await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
                "SELECT COUNT(*) FROM Notifications WHERE TriggerEventKey LIKE 'account-reconciliation:completed:%'", ct) > 0
            && await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
                "SELECT COUNT(*) FROM AccountReconciliationRuns WHERE NotifiedUtc IS NOT NULL", ct) > 0,
            TimeSpan.FromSeconds(30));
        Assert.True(delivered, "The monitor did not catch up the lost completion notification.");

        // exactly once: no duplicate row even after further passes
        await Task.Delay(TimeSpan.FromSeconds(6), ct);
        Assert.Equal(1L, await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
            "SELECT COUNT(*) FROM Notifications WHERE TriggerEventKey LIKE 'account-reconciliation:completed:%'", ct));
    }

    /// <summary>
    /// F8: one user's unreadable aggregate amount neither stops the pass nor the application -
    /// the other user is measured and confirmed within the same pass cycles and the health
    /// endpoint keeps answering within 2 seconds. Both users were registered after the
    /// bootstrap and therefore have no reconciliation run. Note: the lenient raw reader turns
    /// the unreadable value into a finding of user A instead of an exception; the resilience
    /// against a throwing check is covered by the monitor unit tests, this integration test
    /// proves the planned injection end-to-end.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Monitor_ShouldCheckOtherUsers_WhenOneCheckFails()
    {
        using var databaseFile = new TestDatabaseFile();
        using var factory = new TestWebApplicationFactory
        {
            DatabaseFile = databaseFile,
            EnableIntegrityMonitor = true
        };
        UseShortMonitorIntervals(factory);
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var userA = await RegisterUserAsync(factory, databaseFile.DatabasePath, "mon_user_a", ct);
        var userB = await RegisterUserAsync(factory, databaseFile.DatabasePath, "mon_user_b", ct);

        // user A: account with an aggregate row whose amount is then corrupted to raw text
        var accountA = await SeedDivergentAccountAsync(databaseFile.DatabasePath, userA, "KontoA", 0m, ct);
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={databaseFile.DatabasePath};Pooling=False").Options;
            await using var db = new AppDbContext(options);
            db.Add(new FinanceManager.Domain.Postings.PostingAggregate(
                FinanceManager.Shared.Dtos.Postings.PostingKind.Bank, accountA, null, null, null,
                new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                FinanceManager.Domain.Postings.AggregatePeriod.Month,
                null, FinanceManager.Domain.Postings.AggregateDateKind.Booking));
            await db.SaveChangesAsync(ct);
        }
        await IntegrationTestHelper.ExecuteSqlAsync(databaseFile.DatabasePath,
            $"UPDATE PostingAggregates SET Amount = 'abc' WHERE AccountId = '{accountA.ToString().ToUpperInvariant()}'", ct);

        // user B: plain balance divergence
        var accountB = await SeedDivergentAccountAsync(databaseFile.DatabasePath, userB, "KontoB", 50m, ct);

        // the application stays responsive while the monitor works
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var response = await client.GetAsync("/api/health", ct);
        sw.Stop();
        Assert.True(response.IsSuccessStatusCode);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2), $"Health answered in {sw.Elapsed} although the limit is 2 s.");

        // user B is checked and confirmed although user A produces unreadable data
        var bNotified = await IntegrationTestHelper.WaitUntilAsync(async () =>
            await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath, IntegrityKeyLike(accountB), ct) > 0,
            TimeSpan.FromSeconds(40));
        Assert.True(bNotified, "User B was not checked and notified although user A's data is unreadable.");

        // user A's unreadable aggregate is reported as a finding as well (same pass cycle)
        var aNotified = await IntegrationTestHelper.WaitUntilAsync(async () =>
            await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath, IntegrityKeyLike(accountA), ct) > 0,
            TimeSpan.FromSeconds(20));
        Assert.True(aNotified, "User A's unreadable aggregate did not produce a finding notification.");
    }

    /// <summary>
    /// Check service test double that ignores cancellation and returns only when the test
    /// releases it, simulating a hanging integrity check.
    /// </summary>
    private sealed class HangingCheckService : IAccountIntegrityCheckService
    {
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _calls;

        public bool WasCalled => Volatile.Read(ref _calls) != 0;

        public async Task<IReadOnlyList<AccountIntegrityFinding>> CheckUserAsync(Guid userId, CancellationToken ct = default)
        {
            Interlocked.Increment(ref _calls);
            // deliberately ignores the cancellation token: the hanging check
            await _release.Task.ConfigureAwait(false);
            return Array.Empty<AccountIntegrityFinding>();
        }

        public void Release() => _release.TrySetResult();
    }

    /// <summary>
    /// F9: a check that never returns does not hang the pass forever and cannot report its own
    /// failure - the independent watchdog detects the missing successful pass and notifies the
    /// active administrator within 30 seconds with the technical stall notification.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Monitor_ShouldNotifyAdmins_WhenCheckNeverReturns()
    {
        using var databaseFile = new TestDatabaseFile();
        var hangingCheck = new HangingCheckService();
        // runner automatic: the startup tasks of the bootstrap administrator must execute and
        // finish, otherwise their queued state would defer the only user and the check service
        // would never be invoked - a deferral is correct behavior, not the disturbance under test
        using var factory = new TestWebApplicationFactory
        {
            DatabaseFile = databaseFile,
            RunnerMode = BackgroundTaskRunnerMode.Automatic,
            EnableIntegrityMonitor = true,
            ServiceOverrides = services =>
            {
                foreach (var descriptor in services.Where(d => d.ServiceType == typeof(IAccountIntegrityCheckService)).ToList())
                {
                    services.Remove(descriptor);
                }

                services.AddScoped<IAccountIntegrityCheckService>(_ => hangingCheck);
            }
        };
        UseShortMonitorIntervals(factory);
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        try
        {
            Assert.True(await IntegrationTestHelper.WaitUntilAsync(() => hangingCheck.WasCalled, TimeSpan.FromSeconds(20)),
                "The monitor never invoked the check service.");

            // 30 seconds from the start of the disturbance (the first hanging check invocation)
            var alarmed = await IntegrationTestHelper.WaitUntilAsync(async () =>
                await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
                    "SELECT COUNT(*) FROM Notifications WHERE TriggerEventKey = 'account-integrity-monitor:stalled'", ct) > 0,
                TimeSpan.FromSeconds(30));
            Assert.True(alarmed, "The watchdog did not notify the administrator within 30 s although the check never returns.");
        }
        finally
        {
            hangingCheck.Release();
        }
    }

    /// <summary>
    /// F10: while a rebuild task of the user is queued, the monitor defers the measurement and
    /// raises no false alarm - proven against a control user without maintenance who is
    /// reported in the same window. After the maintenance ends the divergence is measured and
    /// reported within 20 seconds. The queued task exercises the real deferral path of the
    /// monitor (process-wide task queue) without executing the rebuild itself, because a
    /// completed rebuild would repair the balance divergence and leave nothing to report.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Monitor_ShouldNotAlert_WhenRestoreOrRebuildIsRunning()
    {
        using var databaseFile = new TestDatabaseFile();
        using var factory = new TestWebApplicationFactory
        {
            DatabaseFile = databaseFile,
            RunnerMode = BackgroundTaskRunnerMode.Manual,
            EnableIntegrityMonitor = true
        };
        UseShortMonitorIntervals(factory);
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var targetUser = await RegisterUserAsync(factory, databaseFile.DatabasePath, "mon_target", ct);
        var controlUser = await RegisterUserAsync(factory, databaseFile.DatabasePath, "mon_control", ct);

        // maintenance first: the queued rebuild task must precede the divergence, so no
        // measurement of the target user can ever happen outside the maintenance window
        var manager = factory.Services.GetRequiredService<IBackgroundTaskManager>();
        var rebuildTask = manager.Enqueue(BackgroundTaskType.RebuildAggregates, targetUser, null, allowDuplicate: false);

        var targetAccount = await SeedDivergentAccountAsync(databaseFile.DatabasePath, targetUser, "Zielkonto", 75m, ct);
        var controlAccount = await SeedDivergentAccountAsync(databaseFile.DatabasePath, controlUser, "Kontrollkonto", 75m, ct);

        // the control user is measured and notified: passes run and report divergences
        Assert.True(await IntegrationTestHelper.WaitUntilAsync(async () =>
                await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath, IntegrityKeyLike(controlAccount), ct) > 0,
            TimeSpan.FromSeconds(40)), "The control user was not notified - the monitor passes are not running.");

        // during further passes the deferred target user must stay without notification
        await Task.Delay(TimeSpan.FromSeconds(8), ct);
        Assert.Equal(0L, await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath, IntegrityKeyLike(targetAccount), ct));

        // maintenance ends: the queued rebuild is removed without execution
        Assert.True(manager.TryRemoveQueued(rebuildTask.Id), "The queued rebuild task could not be removed.");

        // the later measurement reports the divergence of the target user within 20 seconds
        var reported = await IntegrationTestHelper.WaitUntilAsync(async () =>
            await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath, IntegrityKeyLike(targetAccount), ct) > 0,
            TimeSpan.FromSeconds(20));
        Assert.True(reported, "The target user's divergence was not reported within 20 s after the maintenance ended.");
    }
}
