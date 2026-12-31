using System.Collections.Concurrent;
using System.Diagnostics;
using FinanceManager.Application;
using FinanceManager.Shared.Dtos.Admin;
using FinanceManager.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace FinanceManager.Tests.Integration.Accounts;

/// <summary>
/// Integration tests of the reconciliation at application startup against a file-backed
/// database with the real background task runner: the application start and the request
/// pipeline stay responsive while a reconciliation run is halted by a database write lock
/// (AK2), a persistent database disturbance surfaces as an error log, a failed task and a
/// catch-up interruption notification instead of passing silently (F5), and a start with an
/// open bootstrap marker creates the runs of all users completely instead of a subset (F14).
/// </summary>
public sealed class AccountReconciliationStartupTests
{
    private const string MonitorInitialDelayKey = "Workers:AccountIntegrityMonitor:InitialDelaySeconds";
    private const string MonitorIntervalKey = "Workers:AccountIntegrityMonitor:IntervalSeconds";
    private const string MonitorConfirmationKey = "Workers:AccountIntegrityMonitor:ConfirmationDelaySeconds";
    private const string MonitorStallToleranceKey = "Workers:AccountIntegrityMonitor:StallToleranceSeconds";

    private static void UseShortMonitorIntervals(TestWebApplicationFactory factory)
    {
        factory.ConfigurationOverrides[MonitorInitialDelayKey] = "1";
        factory.ConfigurationOverrides[MonitorIntervalKey] = "4";
        factory.ConfigurationOverrides[MonitorConfirmationKey] = "2";
        factory.ConfigurationOverrides[MonitorStallToleranceKey] = "9";
    }

    private static FinanceManager.Shared.ApiClient CreateApiClient(TestWebApplicationFactory factory)
    {
        var http = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        return new FinanceManager.Shared.ApiClient(http);
    }

    private static async Task<string> RegisterUserAsync(TestWebApplicationFactory factory, string prefix, CancellationToken ct)
    {
        var api = CreateApiClient(factory);
        var username = $"{prefix}_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: "Europe/Berlin"), ct);
        return username;
    }

    /// <summary>
    /// AK2: while the reconciliation run of the bootstrap administrator is halted by an
    /// externally held database write lock, the health endpoint keeps answering within two
    /// seconds - neither the application start nor the request pipeline are blocked by the
    /// one-time run. After the release the halted run finishes, proving the halt really was
    /// the lock and not a broken run.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Startup_ShouldServeHealth_WhenReconciliationIsBlocked()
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

        // the startup bootstrap created the pending run of the bootstrap administrator and the
        // startup enqueue placed its continuation task; the manual runner leaves it queued
        var manager = factory.Services.GetRequiredService<IBackgroundTaskManager>();
        Assert.True(await IntegrationTestHelper.WaitUntilAsync(() =>
                manager.GetAll().Any(t => t.Type == BackgroundTaskType.AccountReconciliation && t.Status == BackgroundTaskStatus.Queued),
            TimeSpan.FromSeconds(10)), "The startup did not enqueue the reconciliation task of the bootstrap administrator.");

        await using (var writeLock = await SqliteWriteLock.AcquireAsync(databaseFile.DatabasePath, ct))
        {
            await factory.StartBackgroundTaskRunnerAsync(ct);

            // wait until the runner picked up the task; its first write now hangs on the lock
            Assert.True(await IntegrationTestHelper.WaitUntilAsync(() =>
                    manager.GetAll().Any(t => t.Type == BackgroundTaskType.AccountReconciliation && t.Status == BackgroundTaskStatus.Running),
                TimeSpan.FromSeconds(10)), "The reconciliation task did not start after the manual runner start.");

            // the request pipeline must answer within 2 seconds although the run is halted:
            // three probes spread over the locked window
            for (var probe = 0; probe < 3; probe++)
            {
                var sw = Stopwatch.StartNew();
                var response = await client.GetAsync("/api/health", ct);
                sw.Stop();
                Assert.True(response.IsSuccessStatusCode, $"Health probe {probe + 1} failed while the reconciliation was blocked.");
                Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2),
                    $"Health probe {probe + 1} took {sw.Elapsed} although the limit is 2 s while the reconciliation is blocked.");
                await Task.Delay(400, ct);
            }
        }

        // after the release the halted run recovers and finishes - proving the halt was the lock
        var completed = await IntegrationTestHelper.WaitUntilAsync(async () =>
            await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
                "SELECT COUNT(*) FROM AccountReconciliationRuns WHERE Status = 2", ct) > 0,
            TimeSpan.FromSeconds(60));
        Assert.True(completed, "The reconciliation run did not complete after the write lock was released.");
    }

    /// <summary>
    /// F14: a restart with an open bootstrap marker and deleted runs creates exactly one run
    /// for every existing user - never a subset - and the automatically started runner
    /// completes all of them within 60 seconds of the second start.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Startup_ShouldResumeBootstrap_WhenMarkerIsOpen()
    {
        using var databaseFile = new TestDatabaseFile();
        var ct = TestContext.Current.CancellationToken;

        // first start: the bootstrap completes for the bootstrap administrator; two more users
        // register afterwards (they deliberately have no run yet)
        using (var factory1 = new TestWebApplicationFactory { DatabaseFile = databaseFile })
        {
            using var client1 = factory1.CreateClient();
            await RegisterUserAsync(factory1, "boot_user_a", ct);
            await RegisterUserAsync(factory1, "boot_user_b", ct);
        }

        Assert.True(databaseFile.Exists, "The database file must survive the first host.");

        const long expectedUserCount = 3; // bootstrap administrator + two registered users
        Assert.Equal(expectedUserCount, await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
            "SELECT COUNT(*) FROM AspNetUsers", ct));

        // second start against the existing database: the preparation hook deletes all runs and
        // reopens the bootstrap marker - simulating the interruption between migration and bootstrap
        using var factory2 = new TestWebApplicationFactory
        {
            DatabaseFile = databaseFile,
            UseExistingDatabase = true,
            RunnerMode = BackgroundTaskRunnerMode.Automatic,
            PrepareDatabase = path => IntegrationTestHelper.ExecuteSqlAsync(path,
                "DELETE FROM AccountReconciliationAggregateEntries;" +
                "DELETE FROM AccountReconciliationEntries;" +
                "DELETE FROM AccountReconciliationRuns;" +
                "UPDATE AccountReconciliationBootstraps SET CompletedUtc = NULL, RunCount = 0 WHERE Id = 1;", ct)
        };
        var started = DateTime.UtcNow;
        using var client2 = factory2.CreateClient();

        // within 60 seconds of the second start every user has exactly one completed run
        var allCompleted = await IntegrationTestHelper.WaitUntilAsync(async () =>
            await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
                "SELECT COUNT(*) FROM AccountReconciliationRuns WHERE Status = 2", ct) == expectedUserCount,
            TimeSpan.FromSeconds(60) - (DateTime.UtcNow - started));
        Assert.True(allCompleted, "Not every user had a completed reconciliation run within 60 s of the restart.");

        // no subset and no duplicates: exactly one run per user covering every user
        Assert.Equal(expectedUserCount, await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
            "SELECT COUNT(*) FROM AccountReconciliationRuns", ct));
        Assert.Equal(expectedUserCount, await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
            "SELECT COUNT(DISTINCT OwnerUserId) FROM AccountReconciliationRuns", ct));

        // the marker is closed again and records the complete creation
        Assert.Equal(expectedUserCount, await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
            "SELECT RunCount FROM AccountReconciliationBootstraps WHERE Id = 1 AND CompletedUtc IS NOT NULL", ct));
    }

    /// <summary>
    /// In-memory logger provider capturing error entries of the host, so the test can assert
    /// that a persistent database disturbance does not pass silently.
    /// </summary>
    private sealed class TestLogCapture : ILoggerProvider, ILogger
    {
        private readonly ConcurrentQueue<(string Category, LogLevel Level, string Message)> _entries = new();

        public IReadOnlyCollection<(string Category, LogLevel Level, string Message)> Entries => _entries.ToArray();

        public ILogger CreateLogger(string categoryName) => this;

        public void Dispose() { }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Error)
            {
                // the category is not available inside the shared logger instance; the formatted
                // message of the relevant entries is distinctive enough for the assertion
                _entries.Enqueue((string.Empty, logLevel, formatter(state, exception)));
            }
        }
    }

    /// <summary>
    /// F5: a database write lock held for 60 seconds does not pass silently - the bounded
    /// retry exhausts while the lock is still held, the disturbance produces an error log and
    /// the failed task within 45 seconds, and after the release the monitor delivers the
    /// interruption notification of the still open run within 20 seconds. The busy timeout of
    /// the test database is scaled down to one second; it is a pure time scaling factor of the
    /// same retry mechanism that production runs with the larger default.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public async Task Run_ShouldReportFailure_WhenDatabaseRemainsLocked()
    {
        using var databaseFile = new TestDatabaseFile(defaultTimeoutSeconds: 1);
        var logCapture = new TestLogCapture();
        using var factory = new TestWebApplicationFactory
        {
            DatabaseFile = databaseFile,
            RunnerMode = BackgroundTaskRunnerMode.Manual,
            EnableIntegrityMonitor = true,
            ServiceOverrides = services => services.AddSingleton<ILoggerProvider>(logCapture)
        };
        UseShortMonitorIntervals(factory);
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var manager = factory.Services.GetRequiredService<IBackgroundTaskManager>();
        Assert.True(await IntegrationTestHelper.WaitUntilAsync(() =>
                manager.GetAll().Any(t => t.Type == BackgroundTaskType.AccountReconciliation && t.Status == BackgroundTaskStatus.Queued),
            TimeSpan.FromSeconds(10)), "The startup did not enqueue the reconciliation task of the bootstrap administrator.");

        var lockStarted = DateTime.UtcNow;
        await using var writeLock = await SqliteWriteLock.AcquireAsync(databaseFile.DatabasePath, ct);
        await factory.StartBackgroundTaskRunnerAsync(ct);
        var runnerStarted = DateTime.UtcNow;

        // while the lock is still held the bounded retry exhausts: error log and failed task
        // within 45 seconds of the runner start
        var taskFailed = await IntegrationTestHelper.WaitUntilAsync(() =>
                manager.GetAll().Any(t => t.Type == BackgroundTaskType.AccountReconciliation && t.Status == BackgroundTaskStatus.Failed),
            TimeSpan.FromSeconds(45) - (DateTime.UtcNow - runnerStarted));
        Assert.True(taskFailed, "The reconciliation task did not fail within 45 s although the database stayed locked.");
        Assert.True(DateTime.UtcNow - runnerStarted < TimeSpan.FromSeconds(45),
            "The reconciliation task failed too late - the persistent disturbance passed silently for more than 45 s.");
        Assert.True(DateTime.UtcNow - lockStarted < TimeSpan.FromSeconds(60),
            "The task must fail while the lock is still held, not only after its release.");
        Assert.Contains(logCapture.Entries, e =>
            e.Level >= LogLevel.Error && e.Message.Contains("econciliation", StringComparison.Ordinal));

        // hold the lock for the remaining time of the 60 second disturbance window
        var remainingLock = TimeSpan.FromSeconds(60) - (DateTime.UtcNow - lockStarted);
        if (remainingLock > TimeSpan.Zero)
        {
            await Task.Delay(remainingLock, ct);
        }

        await writeLock.DisposeAsync();
        var released = DateTime.UtcNow;

        // the run could not even persist its failure while locked: it is still open without an
        // active task, so the monitor delivers the interruption notification within 20 s of release
        var interruptionDelivered = await IntegrationTestHelper.WaitUntilAsync(async () =>
            await IntegrationTestHelper.ScalarLongAsync(databaseFile.DatabasePath,
                "SELECT COUNT(*) FROM Notifications WHERE TriggerEventKey LIKE 'account-reconciliation:interrupted:%'", ct) > 0,
            TimeSpan.FromSeconds(20) - (DateTime.UtcNow - released));
        Assert.True(interruptionDelivered, "The monitor did not deliver the interruption notification within 20 s of the lock release.");
    }
}
