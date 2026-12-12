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
    private IPlaywright? _playwright;
    private readonly Dictionary<PlaywrightBrowserEngine, IBrowser> _browsers = new();
    private Process? _server;
    private string? _baseUrl;
    private string? _directBaseUrl;
    private int _httpPort;
    private string? _dbPath;
    private string? _updatesSourceDir;
    private string? _updatesWorkingDir;
    private string? _accountStatisticsFaultFile;
    private string? _releaseMetadataPath;
    private string? _originalReleaseMetadata;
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
        var port = GetFreePort();
        _httpPort = port + 1;
        _directBaseUrl = GetDirectBaseUrl(port, _httpPort);
        _baseUrl = _directBaseUrl;
        _dbPath = Path.Combine(Path.GetTempPath(), $"financemanager-e2e-{Guid.NewGuid():N}.db");
        _updatesSourceDir = Path.Combine(Path.GetTempPath(), $"financemanager-e2e-update-source-{Guid.NewGuid():N}");
        _updatesWorkingDir = Path.Combine(Path.GetTempPath(), $"financemanager-e2e-update-working-{Guid.NewGuid():N}");
        _accountStatisticsFaultFile = Path.Combine(Path.GetTempPath(), $"financemanager-e2e-account-statistics-fault-{Guid.NewGuid():N}.flag");

        var webDll = ResolveWebDllPath();
        PrepareUpdateSource(_updatesSourceDir);
        PrepareInstalledReleaseMetadata();
        _processExitHandler = (_, _) => RestoreInstalledReleaseMetadata();
        AppDomain.CurrentDomain.ProcessExit += _processExitHandler;
        StartServer(port, webDll, _dbPath);
        await WaitForServerAsync();

        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
    }

    /// <summary>
    /// Shuts down the browser and the test server, deletes the temporary database, and restores any
    /// <c>release-metadata.json</c> content that was overwritten for the test run. Invoked once by xUnit
    /// after all tests in the collection have run.
    /// </summary>
    public virtual async ValueTask DisposeAsync()
    {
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
                if (!_server.HasExited)
                {
                    _server.Kill(entireProcessTree: true);
                    await _server.WaitForExitAsync();
                }
            }
            catch
            {
                // Best-effort cleanup only.
            }

            _server.Dispose();
            _server = null;
        }

        if (!string.IsNullOrWhiteSpace(_dbPath) && File.Exists(_dbPath))
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    File.Delete(_dbPath);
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
        => await CreateSessionAsync(PlaywrightBrowserEngine.Chromium, options);

    /// <summary>
    /// Creates a new isolated browser context and page in the requested browser engine.
    /// </summary>
    /// <param name="engine">The browser engine to launch or reuse.</param>
    /// <param name="options">Optional per-session context overrides.</param>
    /// <returns>A task that resolves to the new <see cref="PlaywrightBrowserSession"/>.</returns>
    public async Task<PlaywrightBrowserSession> CreateSessionAsync(PlaywrightBrowserEngine engine, PlaywrightSessionOptions? options = null)
    {
        if (_playwright == null)
        {
            throw new InvalidOperationException("Playwright is not initialized.");
        }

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
        });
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

        var browser = await LaunchBrowserAsync(_playwright!, engine);
        _browsers[engine] = browser;
        return browser;
    }

    private async Task<IBrowser> LaunchBrowserAsync(IPlaywright playwright, PlaywrightBrowserEngine engine)
    {
        var opts = new BrowserTypeLaunchOptions
        {
            Headless = _options.Headless,
        };

        var browserType = engine switch
        {
            PlaywrightBrowserEngine.Chromium => playwright.Chromium,
            PlaywrightBrowserEngine.Firefox => playwright.Firefox,
            PlaywrightBrowserEngine.WebKit => playwright.Webkit,
            _ => throw new ArgumentOutOfRangeException(nameof(engine), engine, "Unsupported Playwright browser engine.")
        };

        if (engine == PlaywrightBrowserEngine.Chromium && !string.IsNullOrWhiteSpace(_options.BrowserChannel))
        {
            opts.Channel = _options.BrowserChannel;
        }

        try
        {
            return await browserType.LaunchAsync(opts);
        }
        catch
        {
            if (engine == PlaywrightBrowserEngine.Chromium
                && !string.Equals(_options.BrowserChannel, "chromium", StringComparison.OrdinalIgnoreCase))
            {
                opts.Channel = null;
                return await browserType.LaunchAsync(opts);
            }

            throw;
        }
    }

    private void StartServer(int port, string webDll, string dbPath)
    {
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

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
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
        _originalReleaseMetadata = File.Exists(_releaseMetadataPath) ? File.ReadAllText(_releaseMetadataPath) : null;

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        var metadata = new
        {
            version = InstalledUpdateVersion,
            publishedAt = DateTimeOffset.UtcNow.AddDays(-30),
            commitSha = (string?)null,
            repository = "FinanceManager",
            runtimeIdentifier = OperatingSystem.IsWindows() ? "win-x64" : "linux-x64"
        };
        File.WriteAllText(_releaseMetadataPath, JsonSerializer.Serialize(metadata, options));
    }

    private void RestoreInstalledReleaseMetadata()
    {
        if (string.IsNullOrWhiteSpace(_releaseMetadataPath))
        {
            return;
        }

        try
        {
            if (_originalReleaseMetadata is null)
            {
                File.Delete(_releaseMetadataPath);
            }
            else
            {
                File.WriteAllText(_releaseMetadataPath, _originalReleaseMetadata);
            }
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
