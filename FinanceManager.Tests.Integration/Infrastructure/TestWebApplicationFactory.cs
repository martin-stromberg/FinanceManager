using FinanceManager.Application; // BackgroundTaskRunner
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Web;
using FinanceManager.Web.Services; // SecurityPriceWorker
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting; // for IHostedService
using msTools.Updater;
using System.Data.Common;
using System.Diagnostics;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Custom <see cref="WebApplicationFactory{Program}"/> that wires <c>AppDbContext</c> to a fresh, isolated
/// SQLite in-memory database per factory instance, seeds a bootstrap admin user, disables background
/// hosted services that would otherwise interfere with deterministic tests, and serves help/static assets
/// from a private copy of the built web root so tests never mutate the real <c>wwwroot</c> folder.
/// </summary>
public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Username of the admin account seeded into every test database, so tests can authenticate as an
    /// admin without needing to register the very first (auto-admin) user themselves.
    /// </summary>
    public const string BootstrapAdminUsername = "bootstrap.admin";

    /// <summary>
    /// Password of the admin account seeded into every test database. Paired with
    /// <see cref="BootstrapAdminUsername"/> to authenticate as an admin in tests.
    /// </summary>
    public const string BootstrapAdminPassword = "Bootstr4pAdmin!";

    /// <summary>
    /// Absolute path to the <c>FinanceManager.Web</c> project directory, used as the content root and to
    /// locate the built <c>wwwroot</c> folder that gets copied into each factory's isolated web root.
    /// </summary>
    /// <returns>The result.</returns>
    public static readonly string WebProjectRoot = Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory,
        "..",
        "..",
        "..",
        "..",
        "FinanceManager.Web"));
    private readonly string _isolatedWebRoot = Path.Combine(Path.GetTempPath(), $"fm-webroot-{Guid.NewGuid():N}");
    private readonly string _isolatedUpdatesWorkspace = Path.Combine(Path.GetTempPath(), $"fm-updates-work-{Guid.NewGuid():N}");

    private DbConnection? _connection;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestWebApplicationFactory"/> class, copying the built
    /// web root (help pages, static assets, integrity manifest) into a private, per-instance temp directory
    /// so tests can freely mutate or delete files without affecting other concurrently running factories.
    /// </summary>
    public TestWebApplicationFactory()
    {
        CopyDirectory(GetBuiltWebRoot(), _isolatedWebRoot);
    }

    // xUnit constructs many TestWebApplicationFactory instances concurrently (one per test class, run in
    // parallel collections by default). CI runs (fewer/slower cores than local dev machines) intermittently
    // hit transient "no such table" / SQLite errors during this startup phase, affecting whichever test
    // class's factory happened to be initializing at that moment - a different test each time, consistent
    // with a race in concurrent SQLite native-library-level database creation rather than a bug specific to
    // any one factory's own connection handling. Serializing schema creation and seeding across all factory
    // instances removes that concurrent-construction window; it only affects one-time test startup cost, not
    // the actual concurrent request handling the tests exercise.
    private static readonly SemaphoreSlim InitializationGate = new(1, 1);

    /// <summary>
    /// When set, the factory will register a <see cref="TimeProvider"/> that returns this fixed UTC time.
    /// Set this property in tests before calling CreateClient() to force server-side "now".
    /// </summary>
    public DateTime? FixedUtcNow { get; set; }

    /// <summary>
    /// Absolute path to this factory's isolated copy of the web root, so tests can locate and mutate
    /// help/static asset files (or the integrity manifest) on disk without touching the shared build output.
    /// </summary>
    public string HelpWebRootPath => _isolatedWebRoot;

    /// <summary>
    /// ASP.NET Core environment name the test host runs under. Set before the first
    /// <see cref="WebApplicationFactory{T}.CreateClient()"/> call to take effect.
    /// </summary>
    public string HostEnvironment { get; set; } = "Development";

    /// <summary>
    /// Additional configuration values merged over the built-in test overrides.
    /// Set entries before the first <see cref="WebApplicationFactory{T}.CreateClient()"/> call.
    /// </summary>
    /// <returns>The mutable dictionary of configuration overrides.</returns>
    public IDictionary<string, string?> ConfigurationOverrides { get; } = new Dictionary<string, string?>();

    /// <summary>
    /// When set, the factory uses this file-backed database instead of the shared-cache in-memory
    /// database. <c>EnsureDeleted</c> never runs in this mode, so the file survives the factory.
    /// The anchor connection used for migration and seeding is closed right after the preparation.
    /// Set before the first <see cref="WebApplicationFactory{T}.CreateClient()"/> call.
    /// </summary>
    public TestDatabaseFile? DatabaseFile { get; set; }

    /// <summary>
    /// Requires <see cref="DatabaseFile"/>. The file must already exist; the factory neither
    /// migrates nor seeds it - migration and bootstrap are left entirely to the real application
    /// startup. Used for restart scenarios against a previously prepared database.
    /// </summary>
    public bool UseExistingDatabase { get; set; }

    /// <summary>
    /// Optional hook receiving the database file path. In the fresh file mode it runs after
    /// migration and seed, otherwise directly on the existing file - always before the host
    /// starts. Only valid together with <see cref="DatabaseFile"/>.
    /// </summary>
    public Func<string, Task>? PrepareDatabase { get; set; }

    /// <summary>
    /// Optional hook for deliberately faulty or test-controlled service registrations, applied
    /// after all other registrations of the factory.
    /// </summary>
    public Action<IServiceCollection>? ServiceOverrides { get; set; }

    /// <summary>
    /// Controls whether and how the real <c>BackgroundTaskRunner</c> is registered.
    /// Defaults to <see cref="BackgroundTaskRunnerMode.Disabled"/> (the historical behavior).
    /// </summary>
    public BackgroundTaskRunnerMode RunnerMode { get; set; } = BackgroundTaskRunnerMode.Disabled;

    /// <summary>
    /// Sets <c>Workers:AccountIntegrityMonitor:Enabled</c> in the host configuration.
    /// Defaults to <see langword="false"/>: the monitor stays inactive unless a test opts in.
    /// Short intervals can be supplied through <see cref="ConfigurationOverrides"/>.
    /// </summary>
    public bool EnableIntegrityMonitor { get; set; }

    /// <summary>
    /// Starts the manually controlled background task runner. Only valid when
    /// <see cref="RunnerMode"/> is <see cref="BackgroundTaskRunnerMode.Manual"/> and the host
    /// has been created.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the runner has been started.</returns>
    public async Task StartBackgroundTaskRunnerAsync(CancellationToken ct = default)
    {
        if (RunnerMode != BackgroundTaskRunnerMode.Manual)
        {
            throw new InvalidOperationException("StartBackgroundTaskRunnerAsync requires RunnerMode 'Manual'.");
        }

        var controller = Services.GetRequiredService<ManualBackgroundTaskRunnerController>();
        await controller.StartRunnerAsync(ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Hosted-service stand-in for the manually controlled runner: auto-starts nothing with the
    /// host, starts the real runner only on explicit request and stops it with the host.
    /// </summary>
    private sealed class ManualBackgroundTaskRunnerController : IHostedService
    {
        private readonly BackgroundTaskRunner _runner;
        private bool _started;

        public ManualBackgroundTaskRunnerController(BackgroundTaskRunner runner)
        {
            _runner = runner;
        }

        /// <inheritdoc/>
        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <inheritdoc/>
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_started)
            {
                await _runner.StopAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Starts the real runner exactly once.
        /// </summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A task that completes when the runner has been started.</returns>
        public async Task StartRunnerAsync(CancellationToken ct)
        {
            if (_started)
            {
                return;
            }

            _started = true;
            await _runner.StartAsync(ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Configures the test web host: points it at an isolated SQLite in-memory database and web root,
    /// disables background hosted services and file logging that would otherwise run unpredictably during
    /// tests, optionally installs a fixed <see cref="TimeProvider"/>, and seeds the bootstrap admin user.
    /// </summary>
    /// <param name="builder">The web host builder to configure for the in-memory test server.</param>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseDefaultServiceProvider(options =>
        {
            options.ValidateOnBuild = true;
            options.ValidateScopes = true;
        });

        if (UseExistingDatabase && DatabaseFile is null)
        {
            throw new InvalidOperationException("UseExistingDatabase requires DatabaseFile to be set.");
        }

        if (UseExistingDatabase && !File.Exists(DatabaseFile!.DatabasePath))
        {
            throw new InvalidOperationException($"UseExistingDatabase requires an existing database file: {DatabaseFile!.DatabasePath}");
        }

        if (PrepareDatabase is not null && DatabaseFile is null)
        {
            throw new InvalidOperationException("PrepareDatabase is only valid in the file database mode (DatabaseFile).");
        }

        builder.UseEnvironment(HostEnvironment);
        builder.UseContentRoot(WebProjectRoot);
        builder.UseWebRoot(_isolatedWebRoot);
        // Disable background hosted services for integration tests via configuration flags
        builder.ConfigureAppConfiguration((ctx, cfg) =>
        {
            var overrides = new Dictionary<string, string?>
            {
                // "BackgroundTasks:Enabled" is already evaluated when the application registers
                // its services, so the runner mode must control the flag here and not through a
                // late service override. Automatic/Manual require the registration to happen.
                ["BackgroundTasks:Enabled"] = RunnerMode == BackgroundTaskRunnerMode.Disabled ? "false" : "true",
                ["Workers:AccountIntegrityMonitor:Enabled"] = EnableIntegrityMonitor ? "true" : "false",
                ["Workers:SecurityPriceWorker:Enabled"] = "false",
                ["Updates:HostedServicesEnabled"] = "false",
                ["Updates:SourceType"] = "LocalFolder",
                ["Updates:LocalFolderPath"] = Path.Combine(Path.GetTempPath(), $"updates-source-{Guid.NewGuid():N}"),
                ["Updates:WorkingDirectory"] = _isolatedUpdatesWorkspace,
                ["FileLogging:Enabled"] = "false",
                // Integration tests register non-first users in almost every suite; keep the
                // production-closed self-registration gate open for the test host.
                ["Auth:AllowSelfRegistration"] = "true",
                // Anonymous-endpoint rate limiting shares an in-memory partition per host;
                // keep the limit far above what serial test runs issue to avoid 429 flakes.
                ["RateLimiting:AuthSensitive:PermitLimit"] = "100000",
                ["RateLimiting:AuthSensitive:WindowSeconds"] = "10",
                ["RateLimiting:AuthLogin:PermitLimit"] = "100000",
                ["RateLimiting:AuthLogin:WindowSeconds"] = "30"
            };
            foreach (var entry in ConfigurationOverrides)
            {
                overrides[entry.Key] = entry.Value;
            }
            cfg.AddInMemoryCollection(overrides);
        });

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IStartupFilter, RemoteIpTestStartupFilter>();

            // Remove specific hosted services so they do not start in tests. The background task
            // runner is only removed in the Disabled mode; in Manual mode its hosted registration
            // is replaced by a controlled stand-in that starts the runner only on explicit request.
            var removeRunner = RunnerMode != BackgroundTaskRunnerMode.Automatic;
            var hostedToRemove = services
                .Where(d => d.ServiceType == typeof(IHostedService) &&
                            ((removeRunner && d.ImplementationType == typeof(BackgroundTaskRunner))
                             || d.ImplementationType == typeof(SecurityPriceWorker)
                             || (d.ImplementationType?.Name == "MonthlyReminderScheduler")))
                .ToList();
            foreach (var d in hostedToRemove)
            {
                services.Remove(d);
            }

            if (RunnerMode == BackgroundTaskRunnerMode.Manual)
            {
                // Exactly one runner, registered as a plain singleton so it does not start with
                // the host; the controller is the hosted service and owns start/stop instead.
                services.AddSingleton<BackgroundTaskRunner>();
                services.AddSingleton<ManualBackgroundTaskRunnerController>();
                services.AddSingleton<IHostedService>(sp => sp.GetRequiredService<ManualBackgroundTaskRunnerController>());
            }

            // Isolate the updater workspace per factory instance: the "updates" working directory
            // resolves under the shared ContentRoot, so hosts starting in parallel raced on
            // pending-update recovery (AutoUpdateWorkspaceRecoveryException on locked .tmp files).
            // Mutating the singleton is required because the DownloadPath is seeded before the
            // configuration overrides above take effect (see UpdateControllerIntegrationTests).
            var autoUpdateDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(AutoUpdateOptions));
            if (autoUpdateDescriptor?.ImplementationInstance is AutoUpdateOptions autoUpdateOptions)
            {
                autoUpdateOptions.DownloadPath = _isolatedUpdatesWorkspace;
            }

            // Remove existing AppDbContext registration
            var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Use a uniquely-named shared-cache in-memory database (not a shared SqliteConnection object):
            // a single SqliteConnection instance is not safe for concurrent use from multiple threads and
            // causes "SQLite Error 5: database is locked" when the background task runner and an HTTP
            // request thread access the database at the same time. Each AppDbContext instead opens its own
            // connection against the same named in-memory database, which SQLite handles safely for
            // concurrent access. The anchor connection below is kept open for the lifetime of the factory
            // so the named in-memory database isn't dropped between uses.
            //
            // The "file:...?mode=memory&cache=shared" URI form is used deliberately instead of the
            // "Data Source=name;Mode=Memory;Cache=Shared" keyword form: per SQLite's own documentation,
            // only the URI filename syntax is guaranteed to give multiple separate connections a genuinely
            // shared, name-addressable in-memory database. The keyword form was observed to work locally but
            // failed intermittently in CI with "no such table" errors, consistent with connections sometimes
            // not actually attaching to the same underlying in-memory database.
            // "Default Timeout" sets SQLite's busy-retry timeout (seconds): when two separate connections
            // briefly contend for the same shared-cache database, the later one waits instead of immediately
            // failing with "database is locked".
            // File mode: the factory uses the caller-owned file and never deletes it. The anchor
            // connection is only needed for the shared-cache in-memory mode; in file mode the
            // migration connection is closed right after the preparation.
            var useFileMode = DatabaseFile is not null;
            string connectionString;
            if (useFileMode)
            {
                connectionString = DatabaseFile!.ConnectionString;
            }
            else
            {
                var dbName = $"testdb_{Guid.NewGuid():N}";
                connectionString = $"Data Source=file:{dbName}?mode=memory&cache=shared;Default Timeout=30";
            }

            // Serialize the whole create-database/migrate/seed critical section across all concurrently
            // constructing TestWebApplicationFactory instances (see InitializationGate for why).
            InitializationGate.Wait();
            try
            {
                SqliteConnection? anchorConnection = null;
                if (!useFileMode)
                {
                    anchorConnection = new SqliteConnection(connectionString);
                    anchorConnection.Open();
                    _connection = anchorConnection;
                }

                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseSqlite(connectionString);
                });

                // If a fixed time was requested by the test, replace the application's TimeProvider
                // registration so server-side code observes the deterministic time.
                if (FixedUtcNow.HasValue)
                {
                    var dtDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(TimeProvider));
                    if (dtDescriptor != null)
                    {
                        services.Remove(dtDescriptor);
                    }

                    services.AddSingleton<TimeProvider>(new FixedTimeProvider(FixedUtcNow.Value));
                }

                if (!UseExistingDatabase)
                {
                    if (useFileMode)
                    {
                        // File mode: migrate the caller-owned file through a short-lived connection
                        // that is closed right after the preparation. EnsureDeleted never runs in
                        // this mode - the file and its data belong to the test, not the factory.
                        var fileMigrationOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;
                        using (var migrationDb = new AppDbContext(fileMigrationOptions))
                        {
                            migrationDb.Database.Migrate();
                        }

                        SqliteConnection.ClearPool(new SqliteConnection(connectionString));
                    }
                    else
                    {
                        // Create and migrate the schema directly against the anchor connection object (not through the
                        // connection-string-based DI registration used above). This removes any timing dependency on
                        // SQLite's shared-cache database-name registration between opening the anchor connection and a
                        // second, separately-opened connection resolved via DI reaching the same named database -
                        // schema creation happens on the exact connection instance kept open for the factory's lifetime.
                        var migrationOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(anchorConnection!).Options;
                        using (var migrationDb = new AppDbContext(migrationOptions))
                        {
                            migrationDb.Database.EnsureDeleted();
                            migrationDb.Database.Migrate();
                        }
                    }

                    // Seed a bootstrap admin user so that test registrations are never treated as the first user.
                    // Without this, the first registered user in each test run would automatically receive Admin rights.
                    // Role, user and assignment are only created when missing, so a second start against
                    // an already seeded file database does not fail on the duplicate user.
                    // Resolved through the normal DI-registered (connection-string-based) AppDbContext: by this point
                    // the schema is guaranteed present on the shared in-memory database via the anchor connection above.
                    using var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
                    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                    const string adminRole = "Admin";
                    if (!roleManager.RoleExistsAsync(adminRole).GetAwaiter().GetResult())
                    {
                        roleManager.CreateAsync(new IdentityRole<Guid> { Name = adminRole, NormalizedName = adminRole.ToUpperInvariant() }).GetAwaiter().GetResult();
                    }

                    var bootstrapAdmin = userManager.FindByNameAsync(BootstrapAdminUsername).GetAwaiter().GetResult();
                    if (bootstrapAdmin is null)
                    {
                        bootstrapAdmin = new User(BootstrapAdminUsername, isAdmin: true)
                        {
                            SecurityStamp = Guid.NewGuid().ToString("N"),
                            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
                            LockoutEnabled = false,
                        };
                        var createBootstrapResult = userManager.CreateAsync(bootstrapAdmin, BootstrapAdminPassword).GetAwaiter().GetResult();
                        if (!createBootstrapResult.Succeeded)
                        {
                            throw new InvalidOperationException($"Failed to seed bootstrap admin user: {string.Join("; ", createBootstrapResult.Errors.Select(e => e.Description))}");
                        }
                    }

                    if (!userManager.IsInRoleAsync(bootstrapAdmin, adminRole).GetAwaiter().GetResult())
                    {
                        var addToRoleResult = userManager.AddToRoleAsync(bootstrapAdmin, adminRole).GetAwaiter().GetResult();
                        if (!addToRoleResult.Succeeded)
                        {
                            throw new InvalidOperationException($"Failed to assign bootstrap admin role: {string.Join("; ", addToRoleResult.Errors.Select(e => e.Description))}");
                        }
                    }

                    // The MCP switches are database-stored (McpSettings singleton row) — the
                    // legacy "Mcp:Enabled"/"Mcp:WriteAccess:Enabled" configuration overrides are
                    // mapped onto the row so tests keep their previous semantics (write access
                    // defaults to enabled when only the kill switch is set, matching the old
                    // appsettings defaults).
                    if (ConfigurationOverrides.TryGetValue("Mcp:Enabled", out var mcpEnabledRaw)
                        || ConfigurationOverrides.TryGetValue("Mcp:WriteAccess:Enabled", out _))
                    {
                        var mcpEnabled = bool.TryParse(mcpEnabledRaw, out var parsedEnabled) && parsedEnabled;
                        var mcpWrite = !ConfigurationOverrides.TryGetValue("Mcp:WriteAccess:Enabled", out var mcpWriteRaw)
                            || (bool.TryParse(mcpWriteRaw, out var parsedWrite) && parsedWrite);
                        var mcpSettings = scope.ServiceProvider
                            .GetRequiredService<FinanceManager.Application.Mcp.IMcpSettingsService>();
                        mcpSettings.UpdateAsync(
                            new FinanceManager.Shared.Dtos.Mcp.McpSettingsUpdateRequest(mcpEnabled, mcpWrite),
                            CancellationToken.None).GetAwaiter().GetResult();
                    }
                }

                // The preparation hook runs in the fresh file mode after migration and seed and in
                // the existing-database mode directly on the existing file - always before the
                // host (and with it the real application startup) has started.
                if (PrepareDatabase is not null && useFileMode)
                {
                    PrepareDatabase(DatabaseFile!.DatabasePath).GetAwaiter().GetResult();
                }
            }
            finally
            {
                InitializationGate.Release();
            }

            // Test-controlled service overrides are applied after all other registrations so a
            // test can deliberately replace or wrap any application service.
            ServiceOverrides?.Invoke(services);
        });
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;
        private readonly long _timestamp;

        public FixedTimeProvider(DateTime utcNow)
        {
            _utcNow = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
            _timestamp = Stopwatch.GetTimestamp();
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public override long GetTimestamp() => _timestamp;
    }

    /// <summary>
    /// Releases the anchor SQLite connection (which otherwise keeps the shared in-memory database alive
    /// for the factory's lifetime) and deletes this instance's isolated web root temp directory, so
    /// per-test resources do not leak across test runs.
    /// </summary>
    /// <param name="disposing"><see langword="true"/> to release managed resources; <see langword="false"/> when called from a finalizer.</param>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection?.Dispose();
            _connection = null;
            if (Directory.Exists(_isolatedWebRoot))
            {
                Directory.Delete(_isolatedWebRoot, recursive: true);
            }
        }
    }

    // Must match the configuration this test assembly itself was built with (Debug locally/in regular CI,
    // Release under release.yml's "Release gate - regular tests" step, which runs
    // `dotnet test --configuration Release`) - FinanceManager.Web is built as this project's own dependency
    // under that same configuration, so a hardcoded "Debug" here previously made every candidate below miss
    // under a Release test run, falling through to the source wwwroot folder - which never has
    // search-index.json/help-assets.sha256 (both gitignored as build-generated) - instead of the real build
    // output.
#if DEBUG
    private const string BuildConfiguration = "Debug";
#else
    private const string BuildConfiguration = "Release";
#endif

    private static string GetBuiltWebRoot()
    {
        var builtWebRoot = Path.Combine(WebProjectRoot, "bin", BuildConfiguration, "net11.0", "wwwroot");
        var integrationWebRoot = Path.Combine(WebProjectRoot, "bin", "FromFinanceManagerIntegrationTests", BuildConfiguration, "net11.0", "wwwroot");
        if (IsBuiltHelpWebRoot(integrationWebRoot))
        {
            return integrationWebRoot;
        }

        builtWebRoot = Path.Combine(WebProjectRoot, "bin", "FromFinanceManagerTests", BuildConfiguration, "net11.0", "wwwroot");
        if (IsBuiltHelpWebRoot(builtWebRoot))
        {
            return builtWebRoot;
        }

        builtWebRoot = Path.Combine(WebProjectRoot, "bin", BuildConfiguration, "net11.0", "wwwroot");
        if (IsBuiltHelpWebRoot(builtWebRoot))
        {
            return builtWebRoot;
        }

        builtWebRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        return Directory.Exists(builtWebRoot)
            ? builtWebRoot
            : Path.Combine(WebProjectRoot, "wwwroot");
    }

    private static bool IsBuiltHelpWebRoot(string webRoot)
    {
        return File.Exists(Path.Combine(webRoot, "help", "help-assets.sha256"));
    }

    private static void CopyDirectory(string sourceDirectory, string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);
        foreach (var sourceFile in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(sourceDirectory, sourceFile);
            var destinationFile = Path.Combine(destinationDirectory, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationFile)!);
            File.Copy(sourceFile, destinationFile, overwrite: true);
        }
    }
}
