using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// xUnit fixture that, once per test collection, builds and starts a real instance of FinanceManager.Web
/// against a throwaway SQLite database and a seeded local-folder update source, launches a Playwright
/// browser against it, and tears everything down afterwards - so E2E tests exercise the actual application
/// end to end instead of a simulated host.
/// </summary>
public class PlaywrightWebAppFixture : IAsyncLifetime
{
    private readonly IReadOnlyDictionary<string, string> _serverEnvironment;

    /// <summary>Creates the standard shared application fixture.</summary>
    public PlaywrightWebAppFixture() : this(new Dictionary<string, string>()) { }

    internal PlaywrightWebAppFixture(IReadOnlyDictionary<string, string> serverEnvironment)
    {
        _serverEnvironment = serverEnvironment;
    }
    /// <summary>
    /// Optional per-session browser context overrides (viewport, mobile emulation, locale) passed to
    /// <c>CreateSessionAsync</c>, so individual tests can opt into e.g. a mobile viewport without
    /// needing a separate fixture or server.
    /// </summary>
    public sealed class PlaywrightSessionOptions
    {
        /// <summary>The viewport size to use for the session's browser context, or <see langword="null"/> to use Playwright's default.</summary>
        public ViewportSize? ViewportSize { get; init; }

        /// <summary>Whether to emulate a mobile device for the session's browser context, or <see langword="null"/> to use Playwright's default.</summary>
        public bool? IsMobile { get; init; }

        /// <summary>Whether to emulate touch input for the session's browser context, or <see langword="null"/> to use Playwright's default.</summary>
        public bool? HasTouch { get; init; }

        /// <summary>The locale to emulate for the session's browser context, or <see langword="null"/> to use Playwright's default.</summary>
        public string? Locale { get; init; }

        /// <summary>The <c>prefers-color-scheme</c> value to emulate for the session's browser context, or <see langword="null"/> to use Playwright's default.</summary>
        public ColorScheme? ColorScheme { get; init; }
    }

    /// <summary>
    /// Version advertised by the local-folder update source seeded for this fixture, always newer than
    /// <see cref="InstalledUpdateVersion"/> so a manual check reports an available update.
    /// </summary>
    public const string AvailableUpdateVersion = "9.9.9";

    /// <summary>
    /// Installed version seeded via <c>release-metadata.json</c> for this fixture's server.
    /// </summary>
    public const string InstalledUpdateVersion = "1.0.0";

    private static readonly PlaywrightSessionOptions MobileSessionOptions = new()
    {
        ViewportSize = new ViewportSize { Width = 390, Height = 844 },
        IsMobile = true,
        HasTouch = true
    };

    private readonly PlaywrightTestOptions _options = new();
    private readonly List<IReadOnlyDictionary<string, string>> _restartEnvironments = new();
    private IPlaywright? _playwright;
    private readonly Dictionary<PlaywrightBrowserEngine, IBrowser> _browsers = new();
    private Process? _server;
    private bool _serverStopRequested;
    private string? _baseUrl;
    private string? _directBaseUrl;
    private int _port;
    private int _httpPort;
    private string? _webDll;
    private string? _dbPath;
    private string? _updatesSourceDir;
    private string? _updatesWorkingDir;
    private string? _accountStatisticsFaultFile;
    private static readonly object ReleaseMetadataGate = new();
    private static int _activeReleaseMetadataSeeds;
    private static string? _sharedOriginalReleaseMetadata;
    private string? _releaseMetadataPath;
    private bool _releaseMetadataSeedAcquired;
    private EventHandler? _processExitHandler;
    // Single ordered capture for stdout AND stderr (iteration 2 review, log-windowing fix): both
    // streams are appended to the same builder under one lock in arrival order. Separate per-stream
    // buffers made offset-based windowing inconsistent, because the concatenation order (stdout
    // followed by stderr) does not match the summed offset once stderr content exists.
    private readonly StringBuilder _serverLog = new();

    /// <summary>
    /// The base URL of the running test server (e.g. <c>https://127.0.0.1:{port}</c>), for navigating to
    /// pages under test.
    /// </summary>
    /// <returns>The result.</returns>
    public string BaseUrl => _baseUrl ?? throw new InvalidOperationException("The Playwright server is not initialized.");

    /// <summary>The plain-HTTP loopback base address the server also listens on (used by the internal API client).</summary>
    public string InternalHttpBaseAddress => _httpPort == 0
        ? throw new InvalidOperationException("The Playwright server is not initialized.")
        : $"http://127.0.0.1:{_httpPort}/";

    /// <summary>
    /// Filesystem path to the SQLite database backing the running test server, for seeding data directly
    /// (see <see cref="TestUserSeeder"/>) without going through the UI.
    /// </summary>
    /// <returns>The result.</returns>
    public string DatabasePath => _dbPath ?? throw new InvalidOperationException("The Playwright database is not initialized.");

    /// <summary>
    /// Starts the test server - against a fresh temporary SQLite database and a seeded local-folder update
    /// source - and launches the Playwright browser used to create sessions against it. Invoked once by
    /// xUnit before any test in the collection runs.
    /// </summary>
    public virtual async ValueTask InitializeAsync()
    {
        // The port pair is reserved with both probe listeners held open until the server process is
        // actually started (see StartServerAndWaitWithBindRetryAsync). The previous probe-close-then-
        // use-later pattern lost ports constantly under parallel fixture startup, because another
        // fixture probing in the window between close and bind was handed the same "free" port by the
        // operating system - the dominant cause of the repeated `address already in use` failures.
        _portReservation = ReservePortPair();
        var port = _portReservation.Port;
        _port = port;
        _httpPort = port + 1;
        _directBaseUrl = GetDirectBaseUrl(port, _httpPort);
        _baseUrl = _directBaseUrl;
        _dbPath = Path.Combine(Path.GetTempPath(), $"financemanager-e2e-{Guid.NewGuid():N}.db");
        _updatesSourceDir = Path.Combine(Path.GetTempPath(), $"financemanager-e2e-update-source-{Guid.NewGuid():N}");
        _updatesWorkingDir = Path.Combine(Path.GetTempPath(), $"financemanager-e2e-update-working-{Guid.NewGuid():N}");
        _accountStatisticsFaultFile = Path.Combine(Path.GetTempPath(), $"financemanager-e2e-account-statistics-fault-{Guid.NewGuid():N}.flag");

        _webDll = ResolveWebDllPath();
        PrepareUpdateSource(_updatesSourceDir);
        PrepareInstalledReleaseMetadata();
        _processExitHandler = (_, _) => RestoreInstalledReleaseMetadata();
        AppDomain.CurrentDomain.ProcessExit += _processExitHandler;
        await PrepareDatabaseAsync(_dbPath, CancellationToken.None);
        await StartServerAndWaitWithBindRetryAsync(port, _webDll, _dbPath, allowPortReprobe: true);

        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
    }

    /// <summary>
    /// Hook for specialized fixtures to prepare the database file before the server starts for the
    /// first time - e.g. to place a legacy database at a pre-feature migration state. Runs after the
    /// database path is assigned and before the server process is launched; the default implementation
    /// does nothing, so the server creates and migrates a fresh database itself.
    /// </summary>
    /// <param name="databasePath">The database file path the server will use (<see cref="DatabasePath"/>).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the preparation is done.</returns>
    protected virtual Task PrepareDatabaseAsync(string databasePath, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Whether a server process currently exists under this fixture (running or starting).</summary>
    protected bool IsServerProcessActive => _server is not null;

    /// <summary>
    /// Ends the server process and waits for its exit, deliberately keeping the database file and its
    /// <c>-wal</c>/<c>-shm</c> companions on disk so a later <see cref="RestartServerAsync"/> continues
    /// on exactly the same persistent state. The harness has no graceful in-process shutdown channel:
    /// the process tree is killed, which is exactly the hard process end the process-level
    /// reconciliation scenarios require - SQLite WAL recovery on the next start is part of the
    /// fidelity of those scenarios.
    /// </summary>
    /// <returns>A task that completes when the process has exited.</returns>
    public async Task StopServerAsync()
    {
        if (_server is null)
        {
            return;
        }

        _serverStopRequested = true;
        try
        {
            if (!_server.HasExited)
            {
                _server.Kill(entireProcessTree: true);
                await _server.WaitForExitAsync();
            }
        }
        finally
        {
            _server.Dispose();
            _server = null;
        }
    }

    /// <summary>
    /// Restarts the server process against the same database file and the same loopback ports after a
    /// <see cref="StopServerAsync"/>, so the public base URL (and with it browser cookies and storage
    /// keyed to the origin) survives the restart. Optional environment overrides are applied on top of
    /// the constructor-supplied environment and persist for subsequent restarts, so tests can boot the
    /// same database with a deliberately different configuration (e.g. enable the integrity monitor
    /// with shortened intervals).
    /// </summary>
    /// <param name="environmentOverrides">Additional environment variables for this and subsequent restarts, or <see langword="null"/>.</param>
    /// <returns>A task that completes when the restarted server answers the readiness probe.</returns>
    public async Task RestartServerAsync(IReadOnlyDictionary<string, string>? environmentOverrides = null)
    {
        if (_server is not null)
        {
            throw new InvalidOperationException("The server is still running; call StopServerAsync before restarting it.");
        }

        if (_webDll is null || string.IsNullOrWhiteSpace(_dbPath))
        {
            throw new InvalidOperationException("The Playwright server is not initialized.");
        }

        if (environmentOverrides is not null)
        {
            _restartEnvironments.Add(environmentOverrides);
        }

        await StartServerAndWaitWithBindRetryAsync(_port, _webDll, _dbPath);
    }

    /// <summary>
    /// Starts the server process and waits for readiness, retrying when the process dies immediately because
    /// the loopback port is still occupied. A hard-killed predecessor releases its sockets asynchronously in
    /// the kernel even after <see cref="Process.WaitForExitAsync"/> has returned, and fixtures running in
    /// parallel probe-free ports in the same ephemeral range - both transient conflicts that clear within a
    /// second or two, unlike a genuinely occupied port which surfaces after the retries as before.
    /// </summary>
    /// <param name="port">Gewünschter Loopback-Port des Testservers.</param>
    /// <param name="webDll">Pfad der kompilierten Webanwendungs-DLL.</param>
    /// <param name="dbPath">Pfad der SQLite-Datenbank für den zu startenden Webprozess.</param>
    /// <param name="allowPortReprobe">Erlaubt eine erneute Portwahl, wenn der ursprünglich freie Port zwischenzeitlich belegt wurde.</param>
    private async Task StartServerAndWaitWithBindRetryAsync(int port, string webDll, string dbPath, bool allowPortReprobe = false)
    {
        for (var attempt = 0; ; attempt++)
        {
            // The held-open probe reservation is released only at the last possible moment before the
            // child process starts, shrinking the close-to-bind race window to a few milliseconds.
            // Any competitor still winning that window is absorbed by the re-probe below (initial
            // start) or the timed retry (restart, where the port must stay stable for the origin).
            _portReservation?.Dispose();
            _portReservation = null;

            StartServer(port, webDll, dbPath);
            try
            {
                await WaitForServerAsync();
                return;
            }
            catch (InvalidOperationException ex) when (attempt < 5
                && ex.Message.Contains("address already in use", StringComparison.OrdinalIgnoreCase))
            {
                await StopServerAsync();
                await Task.Delay(1000 + (attempt * 500));

                if (allowPortReprobe)
                {
                    // Initial start only: no browser origin is keyed to the port yet, so instead of
                    // hammering the same contested port the fixture re-reserves a fresh pair. Retrying
                    // the identical port was useless whenever a parallel fixture genuinely occupied it
                    // for the whole server lifetime - the dominant parallel-run failure mode.
                    _portReservation = ReservePortPair();
                    port = _portReservation.Port;
                    _port = port;
                    _httpPort = port + 1;
                    _directBaseUrl = GetDirectBaseUrl(port, _httpPort);
                    _baseUrl = _directBaseUrl;
                }
            }
        }
    }

    /// <summary>
    /// Shuts down the browser and the test server, deletes the temporary database, and restores any
    /// <c>release-metadata.json</c> content that was overwritten for the test run. Invoked once by xUnit
    /// after all tests in the collection have run.
    /// </summary>
    public virtual async ValueTask DisposeAsync()
    {
        _portReservation?.Dispose();
        _portReservation = null;

        foreach (var browser in _browsers.Values)
        {
            try
            {
                await browser.CloseAsync();
            }
            catch
            {
                // Best-effort cleanup only.
            }
        }

        _browsers.Clear();
        _playwright?.Dispose();
        _playwright = null;

        if (_server != null)
        {
            try
            {
                await StopServerAsync();
            }
            catch
            {
                // Best-effort cleanup only.
            }
        }

        // The database file and its WAL companions are deleted only here, at the final cleanup -
        // restarts within the test session must find them untouched.
        var dbArtifacts = string.IsNullOrWhiteSpace(_dbPath)
            ? Array.Empty<string>()
            : new[] { _dbPath, _dbPath + "-wal", _dbPath + "-shm" };
        foreach (var dbArtifact in dbArtifacts)
        {
            if (File.Exists(dbArtifact))
            {
                for (var attempt = 0; attempt < 5; attempt++)
                {
                    try
                    {
                        File.Delete(dbArtifact);
                        break;
                    }
                    catch (IOException) when (attempt < 4)
                    {
                        await Task.Delay(200);
                    }
                    catch
                    {
                        // Best-effort cleanup only.
                        break;
                    }
                }
            }
        }

        if (_processExitHandler is not null)
        {
            AppDomain.CurrentDomain.ProcessExit -= _processExitHandler;
            _processExitHandler = null;
        }

        RestoreInstalledReleaseMetadata();
        DeleteDirectoryBestEffort(_updatesSourceDir);
        DeleteDirectoryBestEffort(_updatesWorkingDir);
        ResetAccountStatisticsFault();
    }

    /// <summary>
    /// Creates a new, isolated browser context and page against the running test server, applying the
    /// configured action/navigation timeouts and, if enabled, trace recording - so each test gets its own
    /// cookies and storage without needing a separate browser instance per test.
    /// </summary>
    /// <param name="options">Optional per-session context overrides such as viewport size or mobile emulation, or <see langword="null"/> to use Playwright's defaults.</param>
    /// <returns>A task that resolves to the new <see cref="PlaywrightBrowserSession"/>.</returns>
    public async Task<PlaywrightBrowserSession> CreateSessionAsync(PlaywrightSessionOptions? options = null)
        => await CreateSessionAsync(_options.DefaultEngine, options);

    /// <summary>
    /// Creates a new isolated browser context and page in the requested browser engine.
    /// </summary>
    /// <param name="engine">The browser engine to launch or reuse.</param>
    /// <param name="options">Optional per-session context overrides.</param>
    /// <returns>A task that resolves to the new <see cref="PlaywrightBrowserSession"/>.</returns>
    public async Task<PlaywrightBrowserSession> CreateSessionAsync(PlaywrightBrowserEngine engine, PlaywrightSessionOptions? options = null)
    {
        // Process-end scenarios can intentionally kill the very first server start before the
        // readiness probe (and therefore before the normal Playwright initialization line) has
        // completed. After the controlled restart a browser is still required, so initialize it
        // lazily here as well; DisposeAsync already treats a null instance as not started.
        _playwright ??= await Microsoft.Playwright.Playwright.CreateAsync();

        ResetAccountStatisticsFault();
        var browser = await GetOrCreateBrowserAsync(engine);

        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = BaseUrl,
            IgnoreHTTPSErrors = true,
            ViewportSize = options?.ViewportSize,
            IsMobile = options?.IsMobile,
            HasTouch = options?.HasTouch,
            Locale = options?.Locale,
            ColorScheme = options?.ColorScheme,
        });
        context.SetDefaultTimeout(_options.ActionTimeoutSeconds * 1000);
        context.SetDefaultNavigationTimeout(_options.NavigationTimeoutSeconds * 1000);

        var artifactPrefix = (_options.ArtifactCaptureEnabled || _options.TraceEnabled)
            ? Path.Combine(GetArtifactDirectory(), $"session-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}")
            : null;
        if (_options.TraceEnabled)
        {
            await context.Tracing.StartAsync(new()
            {
                Screenshots = true,
                Snapshots = true,
                Sources = true
            });
        }

        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(_options.ActionTimeoutSeconds * 1000);
        page.SetDefaultNavigationTimeout(_options.NavigationTimeoutSeconds * 1000);
        return new PlaywrightBrowserSession(context, page, artifactPrefix, _options.ArtifactCaptureEnabled, _options.TraceEnabled, () =>
        {
            ResetAccountStatisticsFault();
            return ValueTask.CompletedTask;
        }, engine);
    }

    /// <summary>
    /// Enables a test-only fault for <c>GET /api/accounts/statistics</c> in the running E2E server.
    /// </summary>
    public void EnableAccountStatisticsFault()
    {
        if (string.IsNullOrWhiteSpace(_accountStatisticsFaultFile))
        {
            throw new InvalidOperationException("The Playwright server is not initialized.");
        }

        File.WriteAllText(_accountStatisticsFaultFile, "fail");
    }

    /// <summary>
    /// Disables the test-only account statistics fault.
    /// </summary>
    public void ResetAccountStatisticsFault()
    {
        if (string.IsNullOrWhiteSpace(_accountStatisticsFaultFile) || !File.Exists(_accountStatisticsFaultFile))
        {
            return;
        }

        File.Delete(_accountStatisticsFaultFile);
    }

    /// <summary>
    /// Creates a new session pre-configured to emulate a typical mobile phone viewport with touch support,
    /// for tests that need to verify mobile-specific layout or behavior.
    /// </summary>
    /// <returns>A task that resolves to the new <see cref="PlaywrightBrowserSession"/>.</returns>
    public Task<PlaywrightBrowserSession> CreateMobileSessionAsync()
        => CreateSessionAsync(MobileSessionOptions);

    private async Task<IBrowser> GetOrCreateBrowserAsync(PlaywrightBrowserEngine engine)
    {
        if (_browsers.TryGetValue(engine, out var existing))
        {
            return existing;
        }

        var browser = await BrowserLaunchHelper.LaunchBrowserAsync(_playwright!, engine, _options.Headless, _options.BrowserChannel);
        _browsers[engine] = browser;
        return browser;
    }

    private void StartServer(int port, string webDll, string dbPath)
    {
        _serverStopRequested = false;
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"\"{webDll}\"",
            WorkingDirectory = Path.Combine(GetRepoRoot(), "FinanceManager.Web"),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";
        startInfo.Environment["ASPNETCORE_URLS"] = $"https://127.0.0.1:{port};http://127.0.0.1:{port + 1}";
        startInfo.Environment["Kestrel__Endpoints__Http__Url"] = $"http://127.0.0.1:{port + 1}";
        startInfo.Environment["Kestrel__Endpoints__Https__Url"] = $"https://127.0.0.1:{port}";
        startInfo.Environment["Api__BaseAddress"] = $"http://127.0.0.1:{port + 1}/";
        startInfo.Environment["E2E__DisableHttpsRedirection"] = "true";
        startInfo.Environment["Auth__AllowSelfRegistration"] = "true";
        startInfo.Environment["RateLimiting__AuthSensitive__PermitLimit"] = "100000";
        startInfo.Environment["RateLimiting__AuthLogin__PermitLimit"] = "100000";
        startInfo.Environment["RateLimiting__AuthLogin__WindowSeconds"] = "30";
        startInfo.Environment["Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command"] = "Information";
        startInfo.Environment["Logging__LogLevel__Microsoft.Extensions.Http"] = "Information";
        startInfo.Environment["Logging__LogLevel__FinanceManager.Web.Services.KpiLocalStorageCache"] = "Debug";
        // Non-sensitive auth handoff diagnostics (issue #680): the provider logs scope/cookie/cache
        // booleans at Debug level; the handler type lives in the global namespace, hence the short category.
        startInfo.Environment["Logging__LogLevel__FinanceManager.Web.Infrastructure.Auth"] = "Debug";
        startInfo.Environment["Logging__LogLevel__AuthenticatedHttpClientHandler"] = "Debug";
        startInfo.Environment["Logging__LogLevel__FinanceManager.Web.Infrastructure.RequestLoggingMiddleware"] = "Debug";
        startInfo.Environment["Logging__LogLevel__InternalApiBaseAddress"] = "Debug";
        startInfo.Environment["E2E__AccountStatisticsFaultInjectionEnabled"] = "true";
        startInfo.Environment["E2E__AccountStatisticsFaultFile"] = _accountStatisticsFaultFile;
        startInfo.Environment["ConnectionStrings__Default"] = $"Data Source={dbPath}";
        startInfo.Environment["BackgroundTasks__Enabled"] = "true";
        startInfo.Environment["Workers__SecurityPriceWorker__Enabled"] = "false";
        // The integrity monitor is disabled by default in the E2E harness: monitor and watchdog read
        // Enabled only when they start, so this environment value is effective. Tests that exercise
        // the monitor enable it explicitly through constructor-supplied or restart environments -
        // both are applied after this default - otherwise deliberately inconsistent seeded data of
        // unrelated scenarios would produce unexpected integrity notifications.
        startInfo.Environment["Workers__AccountIntegrityMonitor__Enabled"] = "false";
        startInfo.Environment["FileLogging__Enabled"] = "false";
        startInfo.Environment["DetailedErrors"] = "true";
        startInfo.Environment["Updates__Enabled"] = "true";
        startInfo.Environment["Updates__SourceType"] = "LocalFolder";
        startInfo.Environment["Updates__LocalFolderPath"] = _updatesSourceDir;
        startInfo.Environment["Updates__EnableAutomaticInstallation"] = "false";
        startInfo.Environment["Updates__HostedServicesEnabled"] = "false";
        startInfo.Environment["Updates__WorkingDirectory"] = _updatesWorkingDir;
        foreach (var setting in _serverEnvironment)
        {
            startInfo.Environment[setting.Key] = setting.Value;
        }

        // Restart-scoped overrides (see RestartServerAsync) apply on top of the constructor-supplied
        // environment, in the order they were added.
        foreach (var restartEnvironment in _restartEnvironments)
        {
            foreach (var setting in restartEnvironment)
            {
                startInfo.Environment[setting.Key] = setting.Value;
            }
        }

        ConfigureServerEnvironment(startInfo, webDll);

        _server = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start the Playwright test server.");
        _server.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                lock (_serverLog)
                {
                    _serverLog.AppendLine(e.Data);
                }
            }
        };
        _server.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                lock (_serverLog)
                {
                    _serverLog.AppendLine(e.Data);
                }
            }
        };
        _server.BeginOutputReadLine();
        _server.BeginErrorReadLine();
    }

    /// <summary>
    /// Allows specialized fixtures to adjust the server process environment after the standard and
    /// constructor-supplied values have been applied.
    /// </summary>
    /// <param name="startInfo">The server process start information to adjust.</param>
    /// <param name="webDll">The resolved application assembly path.</param>
    protected virtual void ConfigureServerEnvironment(ProcessStartInfo startInfo, string webDll)
    {
    }

    /// <summary>
    /// The address of the application server itself, used for the readiness probe and as the forward
    /// target of test proxies - independent of the public URL browsers navigate to. Specialized
    /// fixtures that change the listener layout (e.g. plain-HTTP-only behind a test reverse proxy)
    /// override this together with <see cref="ConfigureServerEnvironment"/>.
    /// </summary>
    /// <param name="port">The primary (HTTPS in the default layout) port.</param>
    /// <param name="httpPort">The plain-HTTP port (<paramref name="port"/> + 1).</param>
    /// <returns>The direct application base URL.</returns>
    protected virtual string GetDirectBaseUrl(int port, int httpPort) => $"https://127.0.0.1:{port}";

    /// <summary>
    /// Redirects the public base URL used for browser contexts and navigation away from the direct
    /// application address - used by the reverse-proxy fixtures once their forwarder is listening,
    /// so browsers and API helpers talk to the proxy exactly like a production client.
    /// </summary>
    /// <param name="publicBaseUrl">The public base URL to advertise through <see cref="BaseUrl"/>.</param>
    protected void SetPublicBaseUrl(string publicBaseUrl)
    {
        _baseUrl = publicBaseUrl.TrimEnd('/');
    }

    private async Task WaitForServerAsync()
    {
        using var client = new HttpClient(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        })
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        var deadline = DateTimeOffset.UtcNow.AddSeconds(90);
        Exception? lastError = null;

        while (DateTimeOffset.UtcNow < deadline)
        {
            if (_server is { HasExited: true })
            {
                throw new InvalidOperationException($"The Playwright test server exited early: {GetServerLogs()}");
            }
            if (_server is null && _serverStopRequested)
            {
                throw new InvalidOperationException($"The Playwright test server was stopped while the readiness probe was waiting: {GetServerLogs()}");
            }

            try
            {
                using var response = await client.GetAsync($"{_directBaseUrl}/login");
                if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Redirect || response.StatusCode == HttpStatusCode.RedirectKeepVerb)
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                lastError = ex;
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException($"The Playwright test server did not become ready at {_directBaseUrl}. Logs: {GetServerLogs()}", lastError);
    }

    internal string GetServerLogs()
    {
        lock (_serverLog)
        {
            return _serverLog.ToString();
        }
    }

    /// <summary>
    /// Captures the current cumulative server-log length as a marker, so a test can later retrieve only
    /// the output appended after this point via <see cref="GetServerLogsSince"/> (issue #680 diagnostics).
    /// The capture is a single ordered stream, so the offset is an exact cut position.
    /// </summary>
    /// <returns>The cumulative character count of the captured server output.</returns>
    internal int GetServerLogOffset()
    {
        lock (_serverLog)
        {
            return _serverLog.Length;
        }
    }

    /// <summary>
    /// Returns the server output appended since the offset captured with <see cref="GetServerLogOffset"/>.
    /// Note that stdout/stderr of the child process are drained asynchronously - tests asserting the
    /// presence of log events should use <see cref="WaitForServerLogsSinceAsync"/> instead of a
    /// one-shot read, because the expected events may not have been captured yet at the moment the
    /// browser-side state is reached.
    /// </summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <returns>The server output appended after the offset.</returns>
    internal string GetServerLogsSince(int offset)
    {
        lock (_serverLog)
        {
            return _serverLog.Length <= offset ? string.Empty : _serverLog.ToString(offset, _serverLog.Length - offset);
        }
    }

    /// <summary>
    /// Polls the server output captured since <paramref name="offset"/> until
    /// <paramref name="condition"/> accepts it or the timeout elapses, then returns the final snapshot
    /// (iteration 2 review: log assertions must synchronize against the asynchronous stdout/stderr
    /// capture instead of reading once and flaking). This is condition-driven polling, not a fixed
    /// sleep: a satisfied condition returns immediately.
    /// </summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <param name="condition">Predicate evaluated against each snapshot; typically a set of regex matches.</param>
    /// <param name="timeout">Maximum wait time; defaults to 15 seconds.</param>
    /// <returns>The final log snapshot - the satisfying one when the condition was met in time, otherwise the last observed one.</returns>
    internal async Task<string> WaitForServerLogsSinceAsync(int offset, Func<string, bool> condition, TimeSpan? timeout = null)
    {
        var deadline = DateTimeOffset.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        var snapshot = GetServerLogsSince(offset);
        while (!condition(snapshot) && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(200);
            snapshot = GetServerLogsSince(offset);
        }

        return snapshot;
    }

    /// <summary>
    /// Polls the server output captured since <paramref name="offset"/> until the capture has remained
    /// unchanged for a full quiet period, then returns the stabilized snapshot (iteration 3 review:
    /// negative log assertions such as "no internal 401" must not be evaluated on an early positive
    /// snapshot, because concurrent internal requests may still be in flight or still sitting in the
    /// asynchronous stdout/stderr drain). This is condition-driven polling, not a fixed sleep: the
    /// method returns as soon as the log has been silent for <paramref name="quietPeriod"/>.
    /// <para>
    /// Intended use: first synchronize the positive expectations with
    /// <see cref="WaitForServerLogsSinceAsync"/>, THEN call this method and evaluate both positive and
    /// negative assertions on its returned snapshot. The quiet window closes only when no further
    /// request-correlated output arrives; classification events are written after their response
    /// completed, so any in-flight internal request extends the window until its outcome (including
    /// a late 401) is captured.
    /// </para>
    /// <para>
    /// Known limitation: the quiet criterion applies to the entire ordered capture. Background
    /// services of this application only log on failure (verified for the seeded E2E configuration;
    /// the security-price worker is disabled), and Blazor circuit retention produces no periodic
    /// output, so once browser traffic ends the capture genuinely goes quiet. Should a future
    /// keepalive-style periodic log line ever appear, the bounded <paramref name="timeout"/> prevents
    /// an endless wait - the method then returns the last observed snapshot, which is strictly no
    /// worse than the previous one-shot read, and the degradation must be re-evaluated.
    /// </para>
    /// </summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <param name="quietPeriod">Duration the capture must remain unchanged before returning; defaults to 1 second.</param>
    /// <param name="timeout">Maximum overall wait time; defaults to 15 seconds.</param>
    /// <returns>The stabilized log snapshot after the quiet period, or the last observed snapshot on timeout.</returns>
    internal async Task<string> WaitForServerLogQuietSinceAsync(int offset, TimeSpan? quietPeriod = null, TimeSpan? timeout = null)
    {
        var quiet = quietPeriod ?? TimeSpan.FromSeconds(1);
        var deadline = DateTimeOffset.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        var snapshot = GetServerLogsSince(offset);
        var lastChange = DateTimeOffset.UtcNow;
        while (DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(150);
            var current = GetServerLogsSince(offset);
            if (!string.Equals(current, snapshot, StringComparison.Ordinal))
            {
                snapshot = current;
                lastChange = DateTimeOffset.UtcNow;
                continue;
            }

            if (DateTimeOffset.UtcNow - lastChange >= quiet)
            {
                return current;
            }
        }

        return snapshot;
    }

    private static string GetArtifactDirectory()
    {
        var path = Path.Combine(GetRepoRoot(), "TestResults", "E2E", "artifacts");
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// Holds both probe listeners of a reserved port pair open, so no parallel fixture can be handed
    /// the same ports by the operating system while this fixture prepares its database and update
    /// source. The reservation is released at the last possible moment before the server process
    /// starts (or earlier on fixture disposal).
    /// </summary>
    private sealed class PortPairReservation : IDisposable
    {
        /// <summary>The probe listener holding the primary (HTTPS) port.</summary>
        public required TcpListener Primary { get; init; }

        /// <summary>The probe listener holding the successor (plain-HTTP) port.</summary>
        public required TcpListener Successor { get; init; }

        /// <summary>The reserved primary port; the plain-HTTP successor is <c>Port + 1</c>.</summary>
        public int Port { get; init; }

        /// <inheritdoc />
        public void Dispose()
        {
            try
            {
                Primary.Stop();
            }
            catch
            {
                // Best-effort cleanup only.
            }

            try
            {
                Successor.Stop();
            }
            catch
            {
                // Best-effort cleanup only.
            }
        }
    }

    private PortPairReservation? _portReservation;

    private static PortPairReservation ReservePortPair()
    {
        // The fixture uses the returned port plus its direct successor (port + 1) as the plain-HTTP listener.
        // Probing only the first port collides constantly when many fixtures start in parallel, because one
        // fixture's successor port overlaps another fixture's freshly probed main port. Both listeners are
        // kept open in the returned reservation, so the probe result stays true until the server starts.
        for (var attempt = 0; attempt < 25; attempt++)
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;

            try
            {
                var successor = new TcpListener(IPAddress.Loopback, port + 1);
                successor.Start();
                return new PortPairReservation { Primary = listener, Successor = successor, Port = port };
            }
            catch (SocketException)
            {
                listener.Stop();
                // Successor port is taken - probe a fresh candidate.
            }
        }

        throw new InvalidOperationException("Unable to reserve a free port pair for the Playwright test server.");
    }

    /// <summary>
    /// Resolves the repository root from the test assembly base directory.
    /// </summary>
    /// <returns>The repository root path.</returns>
    protected static string GetRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 4; i++)
        {
            dir = dir.Parent ?? throw new InvalidOperationException("Unable to resolve repository root.");
        }

        return dir.FullName;
    }

    /// <summary>
    /// Resolves the application assembly used to start the test server.
    /// </summary>
    /// <returns>The application assembly path.</returns>
    protected virtual string ResolveWebDllPath()
    {
        var root = GetRepoRoot();
        var candidates = new[]
        {
            Path.Combine(root, "FinanceManager.Web", "bin", "Debug", "net11.0", "FinanceManager.Web.dll"),
            Path.Combine(root, "FinanceManager.Web", "bin", "Release", "net11.0", "FinanceManager.Web.dll"),
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("Could not locate the built FinanceManager.Web.dll.");
    }

    private static void PrepareUpdateSource(string sourceDirectory)
    {
        Directory.CreateDirectory(sourceDirectory);
        var packageBytes = "financemanager-e2e-update-package"u8.ToArray();
        var packagePath = Path.Combine(sourceDirectory, "app.zip");
        using (var stream = File.Create(packagePath))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("app.txt");
            using var entryStream = entry.Open();
            entryStream.Write(packageBytes);
        }

        var sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(packagePath))).ToLowerInvariant();
        var (platform, runtimeIdentifier) = OperatingSystem.IsWindows() ? ("windows", "win-x64") : ("linux", "linux-x64");
        var manifest = new
        {
            version = AvailableUpdateVersion,
            releaseNotes = "End-to-end test release.",
            publishedAt = DateTimeOffset.UtcNow,
            packages = new[]
            {
                new
                {
                    version = AvailableUpdateVersion,
                    platform,
                    runtimeIdentifier,
                    fileName = "app.zip",
                    uri = new Uri(packagePath).ToString(),
                    sha256,
                    sizeBytes = new FileInfo(packagePath).Length
                }
            }
        };
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        File.WriteAllText(Path.Combine(sourceDirectory, "update.json"), JsonSerializer.Serialize(manifest, options));
    }

    /// <summary>
    /// Writes a file with retries on <see cref="IOException"/>, because multiple fixture instances running in
    /// parallel seed the same shared <c>release-metadata.json</c> (with identical content) and a concurrent
    /// writer momentarily holds the file without sharing. The content converges, so a brief wait is sufficient.
    /// </summary>
    /// <param name="path">Pfad der betroffenen Datei.</param>
    /// <param name="contents">Vollständiger zu schreibender Dateiinhalt.</param>
    private static void WriteAllTextWithRetry(string path, string contents)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                File.WriteAllText(path, contents);
                return;
            }
            catch (IOException) when (attempt < 20)
            {
                Thread.Sleep(50 + (attempt * 25));
            }
        }
    }

    private static string ReadAllTextWithRetry(string path)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException) when (attempt < 20)
            {
                Thread.Sleep(50 + (attempt * 25));
            }
        }
    }

    /// <summary>
    /// Seeds <c>release-metadata.json</c> next to the server's content root so <c>ReleaseMetadataInstalledVersionProvider</c>
    /// picks it up. This cannot be redirected to a temporary directory: the server process is started with
    /// <see cref="StartServer"/>'s <c>WorkingDirectory</c> set to the source <c>FinanceManager.Web</c> folder (its
    /// <c>ContentRootPath</c>), which the help feature also depends on (<c>HelpDocumentPathResolver</c> reads
    /// <c>ContentRootPath/../Docs/help</c>) - redirecting the content root away from the source tree would break
    /// that feature for these tests. The original content is captured and restored in
    /// <see cref="RestoreInstalledReleaseMetadata"/>, including via an <see cref="AppDomain.ProcessExit"/> handler
    /// so an aborted test run does not leave the seeded content behind; the file is also excluded via
    /// <c>.gitignore</c> as defense in depth.
    /// </summary>
    private void PrepareInstalledReleaseMetadata()
    {
        _releaseMetadataPath = Path.Combine(GetRepoRoot(), "FinanceManager.Web", "release-metadata.json");

        // All fixtures of this test process seed the same shared file with identical content. Reference-count
        // the seeding in-process: only the first fixture captures the pre-test original and writes the seeded
        // content. Without this, parallel fixtures capture each other's seeded content as their "original" and
        // the last restore leaves the seeded file behind in the working tree.
        var writeSeededContent = false;
        lock (ReleaseMetadataGate)
        {
            if (_activeReleaseMetadataSeeds == 0)
            {
                _sharedOriginalReleaseMetadata = File.Exists(_releaseMetadataPath) ? ReadAllTextWithRetry(_releaseMetadataPath) : null;
                writeSeededContent = true;
            }

            _activeReleaseMetadataSeeds++;
            _releaseMetadataSeedAcquired = true;
        }

        if (!writeSeededContent)
        {
            return;
        }

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        var metadata = new
        {
            version = InstalledUpdateVersion,
            publishedAt = DateTimeOffset.UtcNow.AddDays(-30),
            commitSha = (string?)null,
            repository = "FinanceManager",
            runtimeIdentifier = OperatingSystem.IsWindows() ? "win-x64" : "linux-x64"
        };
        WriteAllTextWithRetry(_releaseMetadataPath, JsonSerializer.Serialize(metadata, options));
    }

    private void RestoreInstalledReleaseMetadata()
    {
        if (string.IsNullOrWhiteSpace(_releaseMetadataPath))
        {
            return;
        }

        var restoreNow = false;
        lock (ReleaseMetadataGate)
        {
            if (_releaseMetadataSeedAcquired)
            {
                _releaseMetadataSeedAcquired = false;
                _activeReleaseMetadataSeeds--;
                restoreNow = _activeReleaseMetadataSeeds == 0;
            }
        }

        if (!restoreNow)
        {
            return;
        }

        try
        {
            if (_sharedOriginalReleaseMetadata is null)
            {
                File.Delete(_releaseMetadataPath);
            }
            else
            {
                WriteAllTextWithRetry(_releaseMetadataPath, _sharedOriginalReleaseMetadata);
            }

            _sharedOriginalReleaseMetadata = null;
        }
        catch
        {
            // Best-effort cleanup only.
        }
    }

    private static void DeleteDirectoryBestEffort(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return;
        }

        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch
        {
            // Best-effort cleanup only.
        }
    }
}
