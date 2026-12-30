using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Domain.Accounts;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Common;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Web.Services.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace FinanceManager.Tests.Web.Services.Accounts;

/// <summary>
/// Covers <see cref="AccountIntegrityMonitor"/> pass logic: user deferral on overlapping
/// maintenance including the third-consecutive-deferral failure, the confirming second
/// measurement, checks of users with failed runs, the strictly read-only nature of the
/// monitor and per-user failure isolation.
/// </summary>
public sealed class AccountIntegrityMonitorTests : IDisposable
{
    private readonly AccountIntegrityTestHarness.TestDbContextFactory _factory;
    private readonly string _connectionString;
    private readonly string _dir;

    /// <summary>
    /// Initializes a migrated file-based SQLite database per test.
    /// </summary>
    public AccountIntegrityMonitorTests()
    {
        string path;
        (_factory, path, _dir) = AccountIntegrityTestHarness.CreateFileDatabase();
        _connectionString = $"Data Source={path}";
    }

    /// <inheritdoc />
    public void Dispose() => AccountIntegrityTestHarness.Cleanup(_dir);

    private sealed class FakeCheckService : IAccountIntegrityCheckService
    {
        public List<Guid> CheckedUsers { get; } = new();
        public Func<Guid, int, IReadOnlyList<AccountIntegrityFinding>>? FindingsFactory;
        public HashSet<Guid> FailingUsers { get; } = new();
        private readonly Dictionary<Guid, int> _callsPerUser = new();

        public Task<IReadOnlyList<AccountIntegrityFinding>> CheckUserAsync(Guid userId, CancellationToken ct = default)
        {
            lock (CheckedUsers)
            {
                CheckedUsers.Add(userId);
                _callsPerUser.TryGetValue(userId, out var calls);
                _callsPerUser[userId] = calls + 1;
                if (FailingUsers.Contains(userId))
                {
                    throw new InvalidOperationException("check failed");
                }
                var callsNow = _callsPerUser[userId];
                return Task.FromResult(FindingsFactory?.Invoke(userId, callsNow) ?? (IReadOnlyList<AccountIntegrityFinding>)Array.Empty<AccountIntegrityFinding>());
            }
        }
    }

    private sealed class FakeIntegrityNotifier : IAccountIntegrityNotifier
    {
        public List<(Guid UserId, List<AccountIntegrityFinding> Findings)> Calls { get; } = new();

        public Task<int> NotifyAsync(Guid userId, IReadOnlyList<AccountIntegrityFinding> findings, CancellationToken ct = default)
        {
            Calls.Add((userId, findings.ToList()));
            return Task.FromResult(findings.Count);
        }
    }

    private sealed class FakeReconciliationNotifier : IAccountReconciliationNotifier
    {
        public int PendingCalls { get; private set; }
        public List<Guid> InterruptionUsers { get; } = new();

        public Task<bool> DeliverResultAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(false);

        public Task<int> DeliverPendingAsync(CancellationToken ct = default)
        {
            PendingCalls++;
            return Task.FromResult(0);
        }

        public Task<bool> DeliverInterruptionAsync(Guid userId, CancellationToken ct = default)
        {
            InterruptionUsers.Add(userId);
            return Task.FromResult(false);
        }
    }

    private sealed class Harness : IDisposable
    {
        public FakeCheckService CheckService { get; } = new();
        public FakeIntegrityNotifier IntegrityNotifier { get; } = new();
        public FakeReconciliationNotifier ReconciliationNotifier { get; } = new();
        public UserMaintenanceGate Gate { get; } = new();
        public BackgroundTaskManager TaskManager { get; } = new();
        public AccountIntegrityMonitorState State { get; } = new();
        public AccountIntegrityTestHarness.InstantTimeProvider TimeProvider { get; } = new();
        public AccountIntegrityMonitor Monitor { get; }
        private readonly ServiceProvider _provider;

        public Harness(string connectionString, bool realCheckService = false)
        {
            var services = new ServiceCollection();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString));
            services.AddDbContextFactory<AppDbContext>(o => o.UseSqlite(connectionString));
            if (realCheckService)
            {
                services.AddScoped<IAccountIntegrityCheckService>(sp =>
                    new FinanceManager.Infrastructure.Accounts.AccountIntegrityCheckService(
                        sp.GetRequiredService<IDbContextFactory<AppDbContext>>(),
                        NullLogger<FinanceManager.Infrastructure.Accounts.AccountIntegrityCheckService>.Instance));
            }
            else
            {
                services.AddSingleton<IAccountIntegrityCheckService>(CheckService);
            }
            services.AddSingleton(IntegrityNotifier);
            services.AddSingleton<IAccountIntegrityNotifier>(IntegrityNotifier);
            services.AddSingleton<IAccountReconciliationNotifier>(ReconciliationNotifier);
            services.AddLogging();
            _provider = services.BuildServiceProvider();

            var options = Microsoft.Extensions.Options.Options.Create(new AccountIntegrityMonitorOptions
            {
                Enabled = true,
                InitialDelaySeconds = 0,
                IntervalSeconds = 3600,
                ConfirmationDelaySeconds = 1,
                StallToleranceSeconds = 900
            });
            Monitor = new AccountIntegrityMonitor(
                _provider.GetRequiredService<IServiceScopeFactory>(),
                options,
                State,
                Gate,
                TaskManager,
                TimeProvider,
                NullLogger<AccountIntegrityMonitor>.Instance);
        }

        public void Dispose() => _provider.Dispose();
    }

    private static AccountIntegrityFinding Finding(Guid accountId, string fingerprint)
        => new(accountId, "Konto", 5m, 0, fingerprint);

    /// <summary>
    /// A user with overlapping maintenance is deferred without a usable measurement; the third
    /// consecutive deferral marks the pass as unsuccessful, while the first two stay successful.
    /// </summary>
    [Fact]
    public async Task RunPassAsync_ShouldDeferUser_WhenMaintenanceOverlaps()
    {
        using var harness = new Harness(_connectionString);
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var lease = await harness.Gate.AcquireAsync(user.Id, TestContext.Current.CancellationToken);

        Assert.True(await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken));
        Assert.True(await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken));
        Assert.False(await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken));

        // the user was never measurably checked while the gate was occupied and nothing was notified
        Assert.Empty(harness.IntegrityNotifier.Calls);
        lease.Dispose();
    }

    /// <summary>
    /// A divergence is only notified when both measurements produce the identical fingerprint;
    /// a vanishing or changing measurement confirms nothing.
    /// </summary>
    [Fact]
    public async Task RunPassAsync_ShouldNotifyOnlyIdenticalFindings_WhenSecondMeasurementConfirms()
    {
        using var harness = new Harness(_connectionString);
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        var accountId = Guid.NewGuid();
        harness.CheckService.FindingsFactory = (_, call) => call == 1
            ? new List<AccountIntegrityFinding> { Finding(accountId, "fp-1") }
            : new List<AccountIntegrityFinding>();

        Assert.True(await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken));
        Assert.Empty(harness.IntegrityNotifier.Calls);

        // now the second measurement confirms the identical finding
        harness.CheckService.FindingsFactory = (_, _) => new List<AccountIntegrityFinding> { Finding(accountId, "fp-1") };
        Assert.True(await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken));
        var call = Assert.Single(harness.IntegrityNotifier.Calls);
        Assert.Equal(user.Id, call.UserId);
        Assert.Single(call.Findings);
        Assert.Equal("fp-1", call.Findings[0].Fingerprint);
    }

    /// <summary>
    /// A user whose run failed and who has no active task is still checked: a failed
    /// reconciliation does not blind the monitor.
    /// </summary>
    [Fact]
    public async Task RunPassAsync_ShouldCheckUser_WhenRunFailedWithoutActiveTask()
    {
        using var harness = new Harness(_connectionString);
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        using (var db = _factory.CreateDbContext())
        {
            var run = new AccountReconciliationRun(user.Id);
            run.Start();
            run.Fail(AccountReconciliationErrorCodes.Unexpected);
            db.AccountReconciliationRuns.Add(run);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        Assert.True(await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken));
        Assert.Contains(user.Id, harness.CheckService.CheckedUsers);
    }

    /// <summary>
    /// With a real diverging account the monitor measures and reports, but never modifies
    /// balances, aggregates or reconciliation data and never starts a rebuild.
    /// </summary>
    [Fact]
    public async Task RunPassAsync_ShouldNeverCallWriteServices_WhenDivergenceExists()
    {
        using var harness = new Harness(_connectionString, realCheckService: true);
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");

        Guid accountId;
        decimal divergentBalance = 123.45m;
        using (var db = _factory.CreateDbContext())
        {
            var account = new Account(user.Id, AccountType.Giro, "Giro", null, Guid.NewGuid());
            account.AdjustBalance(divergentBalance); // no postings at all: the raw truth is 0
            db.Accounts.Add(account);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            accountId = account.Id;
        }

        var success = await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken);
        Assert.True(success);

        using (var db = _factory.CreateDbContext())
        {
            var account = await db.Accounts.SingleAsync(a => a.Id == accountId, TestContext.Current.CancellationToken);
            // the monitor never corrects: the divergent balance is untouched
            Assert.Equal(divergentBalance, account.CurrentBalance);
            // no aggregates were created or rebuilt and no reconciliation run was started
            Assert.Equal(0, await db.PostingAggregates.CountAsync(TestContext.Current.CancellationToken));
            Assert.Equal(0, await db.AccountReconciliationRuns.CountAsync(TestContext.Current.CancellationToken));
        }

        // the finding reached the notifier after the confirming second measurement
        Assert.Single(harness.IntegrityNotifier.Calls);
    }

    /// <summary>
    /// A failing check of one user neither stops the other users nor makes their results
    /// invalid, but the pass counts as unsuccessful.
    /// </summary>
    [Fact]
    public async Task RunPassAsync_ShouldCheckOtherUsers_WhenOneUserFails()
    {
        using var harness = new Harness(_connectionString);
        var failing = await AccountIntegrityTestHarness.AddUserAsync(_factory, "failing");
        var healthy = await AccountIntegrityTestHarness.AddUserAsync(_factory, "healthy");
        harness.CheckService.FailingUsers.Add(failing.Id);

        Assert.False(await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken));
        Assert.Contains(healthy.Id, harness.CheckService.CheckedUsers);
    }

    /// <summary>
    /// Open runs of users lead to the interruption delivery attempt of the reconciliation
    /// notifier; pending deliveries are triggered in every pass.
    /// </summary>
    [Fact]
    public async Task RunPassAsync_ShouldTriggerReconciliationDeliveries_WhenRunIsOpen()
    {
        using var harness = new Harness(_connectionString);
        var user = await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");
        using (var db = _factory.CreateDbContext())
        {
            db.AccountReconciliationRuns.Add(new AccountReconciliationRun(user.Id));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken);

        Assert.True(harness.ReconciliationNotifier.PendingCalls >= 1);
        Assert.Contains(user.Id, harness.ReconciliationNotifier.InterruptionUsers);
    }

    /// <summary>
    /// A successful pass is reported through the shared state only by the outer execution
    /// loop: RunPassAsync itself reports success as its return value.
    /// </summary>
    [Fact]
    public async Task RunPassAsync_ShouldReturnTrue_WhenEverythingIsConsistent()
    {
        using var harness = new Harness(_connectionString);
        await AccountIntegrityTestHarness.AddUserAsync(_factory, "owner");

        Assert.True(await harness.Monitor.RunPassAsync(TestContext.Current.CancellationToken));
    }
}
