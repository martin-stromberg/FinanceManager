using System.Net;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Reproduces the production reverse-proxy addressing condition of issue #680 in a controlled way:
/// the internal server-side API client is pointed at a local redirector that answers every request
/// with a permanent redirect (308) to the application's real loopback HTTP endpoint - mirroring the
/// hairpin path through a TLS-terminating reverse proxy (HTTP port 80 -> 308 -> HTTPS) that arises
/// when <c>Api:BaseAddress</c> is unset and <c>X-Forwarded-Proto</c> is not honored, so the derived
/// base URI carries the wrong scheme. The redirect crosses an origin boundary, which is precisely the
/// condition under which .NET's HttpClient redirect handling is relevant for the Authorization header.
/// </summary>
public sealed class HairpinRedirectWebAppFixture : IAsyncLifetime
{
    private readonly PlaywrightWebAppFixture _application;
    private HttpListener? _redirector;
    private readonly int _redirectorPort;
    private CancellationTokenSource? _redirectorCts;

    /// <summary>Creates the fixture with the internal API base address aimed at the redirector.</summary>
    public HairpinRedirectWebAppFixture()
    {
        _redirectorPort = GetFreePort();
        _application = new PlaywrightWebAppFixture(new Dictionary<string, string>
        {
            ["Api__BaseAddress"] = $"http://127.0.0.1:{_redirectorPort}/"
        });
    }

    /// <summary>Gets the application URL.</summary>
    public string BaseUrl => _application.BaseUrl;

    /// <summary>Gets the isolated database path used to seed users.</summary>
    public string DatabasePath => _application.DatabasePath;

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        await _application.InitializeAsync();
        StartRedirector(_application.InternalHttpBaseAddress);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _redirectorCts?.Cancel();
        _redirector?.Close();
        await _application.DisposeAsync();
    }

    /// <summary>Creates a clean browser session.</summary>
    /// <returns>A clean session against the isolated application.</returns>
    public Task<PlaywrightBrowserSession> CreateSessionAsync() => _application.CreateSessionAsync();

    /// <summary>Captures the current cumulative server-log length as a marker.</summary>
    /// <returns>The cumulative character count of the captured server output.</returns>
    public int GetServerLogOffset() => _application.GetServerLogOffset();

    /// <summary>Returns the server output appended since the given offset.</summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <returns>The server output appended after the offset.</returns>
    public string GetServerLogsSince(int offset) => _application.GetServerLogsSince(offset);

    /// <summary>
    /// Polls the server output captured since <paramref name="offset"/> until <paramref name="condition"/>
    /// accepts it or the timeout elapses (condition-driven synchronization against the asynchronous
    /// stdout/stderr capture instead of fixed sleeps).
    /// </summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <param name="condition">Predicate evaluated against each snapshot.</param>
    /// <param name="timeout">Maximum wait time; defaults to 15 seconds.</param>
    /// <returns>The final log snapshot - the satisfying one when the condition was met in time, otherwise the last observed one.</returns>
    public Task<string> WaitForServerLogsSinceAsync(int offset, Func<string, bool> condition, TimeSpan? timeout = null)
        => _application.WaitForServerLogsSinceAsync(offset, condition, timeout);

    /// <summary>
    /// Polls the server output captured since <paramref name="offset"/> until the capture has remained
    /// unchanged for a full quiet period, then returns the stabilized snapshot.
    /// </summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <param name="quietPeriod">Duration the capture must remain unchanged before returning; defaults to 1 second.</param>
    /// <param name="timeout">Maximum overall wait time; defaults to 15 seconds.</param>
    /// <returns>The stabilized log snapshot after the quiet period, or the last observed snapshot on timeout.</returns>
    public Task<string> WaitForServerLogQuietSinceAsync(int offset, TimeSpan? quietPeriod = null, TimeSpan? timeout = null)
        => _application.WaitForServerLogQuietSinceAsync(offset, quietPeriod, timeout);

    private void StartRedirector(string targetBaseAddress)
    {
        _redirectorCts = new CancellationTokenSource();
        _redirector = new HttpListener();
        _redirector.Prefixes.Add($"http://127.0.0.1:{_redirectorPort}/");
        _redirector.Start();
        var targetBase = new Uri(targetBaseAddress);
        var ct = _redirectorCts.Token;
        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                HttpListenerContext context;
                try
                {
                    context = await _redirector.GetContextAsync().WaitAsync(ct);
                }
                catch (Exception) { return; }

                try
                {
                    // Permanent redirect preserving method/path/query - what a TLS-terminating reverse
                    // proxy answers on its plain-HTTP endpoint. Only scheme-equivalent loopback ports
                    // differ here, which already crosses the redirect origin boundary.
                    var target = new Uri(targetBase, context.Request.Url!.PathAndQuery.TrimStart('/'));
                    context.Response.StatusCode = 308;
                    context.Response.RedirectLocation = target.ToString();
                    context.Response.Close();
                }
                catch (Exception) { /* listener tearing down */ }
            }
        }, ct);
    }

    private static int GetFreePort()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}

/// <summary>Serializes hairpin reproduction tests on their isolated host.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class HairpinRedirectCollection : ICollectionFixture<HairpinRedirectWebAppFixture>
{
    /// <summary>Collection name.</summary>
    public const string Name = "HairpinRedirect";
}
