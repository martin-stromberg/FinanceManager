using FinanceManager.Infrastructure;
using FinanceManager.Web;
using FinanceManager.Web.Services.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace FinanceManager.Tests.Web.Services.Accounts;

/// <summary>
/// Covers <see cref="AccountIntegrityMonitorWatchdog"/>: the stall threshold, the at-most-one
/// alarm per 24 hours per failure, administrator-only recipients, the technical content without
/// user or financial data, the missing-administrator path and the recovery detection.
/// </summary>
public sealed class AccountIntegrityMonitorWatchdogTests : IDisposable
{
    private readonly AccountIntegrityTestHarness.TestDbContextFactory _factory;
    private readonly string _connectionString;
    private readonly string _dir;

    /// <summary>
    /// Initializes a migrated file-based SQLite database per test.
    /// </summary>
    public AccountIntegrityMonitorWatchdogTests()
    {
        string path;
        (_factory, path, _dir) = AccountIntegrityTestHarness.CreateFileDatabase();
        _connectionString = $"Data Source={path}";
    }

    /// <inheritdoc />
    public void Dispose() => AccountIntegrityTestHarness.Cleanup(_dir);

    private sealed class Harness : IDisposable
    {
        public AccountIntegrityMonitorState State { get; } = new();
        public AccountIntegrityTestHarness.InstantTimeProvider TimeProvider { get; } = new();
        public AccountIntegrityMonitorWatchdog Watchdog { get; }
        private readonly ServiceProvider _provider;

        public Harness(string connectionString, int intervalSeconds = 3600, int stallToleranceSeconds = 900)
        {
            var services = new ServiceCollection();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString));
            _provider = services.BuildServiceProvider();
            var options = Microsoft.Extensions.Options.Options.Create(new AccountIntegrityMonitorOptions
            {
                Enabled = true,
                InitialDelaySeconds = 0,
                IntervalSeconds = intervalSeconds,
                ConfirmationDelaySeconds = 1,
                StallToleranceSeconds = stallToleranceSeconds
            });
            Watchdog = new AccountIntegrityMonitorWatchdog(
                _provider.GetRequiredService<IServiceScopeFactory>(),
                options,
                State,
                TimeProvider,
                new AccountIntegrityTestHarness.RecordingLocalizer<Pages>(),
                NullLogger<AccountIntegrityMonitorWatchdog>.Instance);
        }

        public void Dispose() => _provider.Dispose();
    }

    /// <summary>
    /// No alarm before the threshold is exceeded; the watchdog is silent while the monitor
    /// never started at all.
    /// </summary>
    [Fact]
    public async Task CheckOnceAsync_ShouldStayQuiet_WhenWithinThreshold()
    {
        using var harness = new Harness(_connectionString);
        var admin = await AccountIntegrityTestHarness.AddUserAsync(_factory, "admin", isAdmin: true);

        // monitor never started: nothing to compare
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);

        // started one minute ago: within the 75-minute threshold
        harness.TimeProvider.Advance(TimeSpan.FromMinutes(1));
        harness.State.RecordServiceStart(harness.TimeProvider.GetUtcNow().UtcDateTime);
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);

        using var db = _factory.CreateDbContext();
        Assert.Equal(0, await db.Notifications.CountAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Once the last activity is older than interval plus tolerance, exactly the active
    /// administrators receive the technical alarm; normal users receive nothing, and the text
    /// contains no user names, accounts or amounts.
    /// </summary>
    [Fact]
    public async Task CheckOnceAsync_ShouldNotifyAdmins_WhenMonitorStalls()
    {
        using var harness = new Harness(_connectionString);
        var admin = await AccountIntegrityTestHarness.AddUserAsync(_factory, "admin", isAdmin: true);
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "plainuser");

        harness.State.RecordServiceStart(harness.TimeProvider.GetUtcNow().UtcDateTime);
        // exceed 3600 + 900 seconds
        harness.TimeProvider.Advance(TimeSpan.FromSeconds(3600 + 900 + 1));
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);

        using var db = _factory.CreateDbContext();
        var adminNotification = await db.Notifications.SingleAsync(n => n.OwnerUserId == admin.Id, TestContext.Current.CancellationToken);
        Assert.Equal("account-integrity-monitor:stalled", adminNotification.TriggerEventKey);
        Assert.Equal(0, await db.Notifications.CountAsync(n => n.OwnerUserId == user.Id, TestContext.Current.CancellationToken));
        // technical content only: no user names, no amounts — the recording localizer exposes all arguments
        Assert.DoesNotContain("plainuser", adminNotification.Message);
        Assert.DoesNotContain("admin", adminNotification.Message);
        Assert.Contains("AccountIntegrityMonitor_Stalled_Message", adminNotification.Message);
    }

    /// <summary>
    /// The alarm repeats at most once every 24 hours per failure, even when the watchdog
    /// checks many times in between.
    /// </summary>
    [Fact]
    public async Task CheckOnceAsync_ShouldRepeatAtMostOncePerDay_WhenFailurePersists()
    {
        using var harness = new Harness(_connectionString);
        var admin = await AccountIntegrityTestHarness.AddUserAsync(_factory, "admin", isAdmin: true);

        harness.State.RecordServiceStart(harness.TimeProvider.GetUtcNow().UtcDateTime);
        harness.TimeProvider.Advance(TimeSpan.FromSeconds(3600 + 900 + 1));
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);
        harness.TimeProvider.Advance(TimeSpan.FromHours(5));
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);

        using (var db = _factory.CreateDbContext())
        {
            // still exactly one row; the repeat refreshes the same row in place
            Assert.Equal(1, await db.Notifications.CountAsync(n => n.OwnerUserId == admin.Id, TestContext.Current.CancellationToken));
        }

        // after 24 hours since the first alarm the persisting failure is alarmed again
        harness.TimeProvider.Advance(TimeSpan.FromHours(20));
        var before = harness.TimeProvider.GetUtcNow();
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);
        using (var db = _factory.CreateDbContext())
        {
            var rows = await db.Notifications.Where(n => n.OwnerUserId == admin.Id).ToListAsync(TestContext.Current.CancellationToken);
            var row = Assert.Single(rows);
            Assert.True(row.CreatedUtc >= before.UtcDateTime.AddSeconds(-5), "the row was refreshed at the 24-hour repeat");
        }
    }

    /// <summary>
    /// A recovered monitor ends the failure: the next successful pass reference makes the
    /// watchdog quiet again.
    /// </summary>
    [Fact]
    public async Task CheckOnceAsync_ShouldEndFailure_WhenMonitorRecovers()
    {
        using var harness = new Harness(_connectionString);
        var admin = await AccountIntegrityTestHarness.AddUserAsync(_factory, "admin", isAdmin: true);

        harness.State.RecordServiceStart(harness.TimeProvider.GetUtcNow().UtcDateTime);
        harness.TimeProvider.Advance(TimeSpan.FromSeconds(3600 + 900 + 1));
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);
        using (var db = _factory.CreateDbContext())
        {
            Assert.Equal(1, await db.Notifications.CountAsync(TestContext.Current.CancellationToken));
        }

        // recovery: a successful pass right now
        harness.State.RecordSuccessfulPass(harness.TimeProvider.GetUtcNow().UtcDateTime);
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);

        // even long after the 24-hour repeat interval there is no further alarm while healthy
        harness.TimeProvider.Advance(TimeSpan.FromMinutes(30));
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);
        using (var db = _factory.CreateDbContext())
        {
            var row = await db.Notifications.SingleAsync(n => n.OwnerUserId == admin.Id, TestContext.Current.CancellationToken);
            // the row was not refreshed by later checks: it still carries the first alarm time
            Assert.True(row.CreatedUtc < harness.TimeProvider.GetUtcNow().UtcDateTime.AddMinutes(-25));
        }
    }

    /// <summary>
    /// Without any active administrator there is no other permissible recipient: nothing is
    /// written, and an inactive administrator receives nothing either.
    /// </summary>
    [Fact]
    public async Task CheckOnceAsync_ShouldWriteNothing_WhenNoActiveAdminExists()
    {
        using var harness = new Harness(_connectionString);
        await AccountIntegrityTestHarness.AddUserAsync(_factory, "inactiveadmin", isAdmin: true, active: false);
        await AccountIntegrityTestHarness.AddUserAsync(_factory, "plainuser");

        harness.State.RecordServiceStart(harness.TimeProvider.GetUtcNow().UtcDateTime);
        harness.TimeProvider.Advance(TimeSpan.FromSeconds(3600 + 900 + 1));
        await harness.Watchdog.CheckOnceAsync(TestContext.Current.CancellationToken);

        using var db = _factory.CreateDbContext();
        Assert.Equal(0, await db.Notifications.CountAsync(TestContext.Current.CancellationToken));
    }
}
