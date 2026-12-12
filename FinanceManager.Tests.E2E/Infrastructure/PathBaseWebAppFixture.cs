namespace FinanceManager.Tests.E2E;

/// <summary>
/// Runs the reverse-proxy subfolder (PathBase) smoke scenarios (#612) against an isolated server
/// started with <c>PathBase=/finance</c>, so prefixed navigation is exercised end to end without
/// changing the shared E2E fixture's root hosting.
/// </summary>
public sealed class PathBaseWebAppFixture : IAsyncLifetime
{
    /// <summary>The PathBase prefix the isolated server is configured with.</summary>
    public const string PathBasePrefix = "/finance";

    private readonly PlaywrightWebAppFixture _application;

    /// <summary>Creates an isolated web server hosted under <see cref="PathBasePrefix"/>.</summary>
    public PathBaseWebAppFixture()
    {
        _application = new PlaywrightWebAppFixture(new Dictionary<string, string>
        {
            ["PathBase"] = PathBasePrefix
        });
    }

    /// <summary>Gets the application URL (without the PathBase prefix).</summary>
    public string BaseUrl => _application.BaseUrl;

    /// <summary>Gets the isolated database path used to seed users.</summary>
    public string DatabasePath => _application.DatabasePath;

    /// <inheritdoc />
    public ValueTask InitializeAsync() => _application.InitializeAsync();

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _application.DisposeAsync();

    /// <summary>Creates a clean browser session.</summary>
    /// <returns>A clean session against the isolated application.</returns>
    public Task<PlaywrightBrowserSession> CreateSessionAsync() => _application.CreateSessionAsync();

    /// <summary>Captures the current cumulative server-log length as a marker (issue #680 diagnostics).</summary>
    /// <returns>The cumulative character count of the captured server output.</returns>
    public int GetServerLogOffset() => _application.GetServerLogOffset();

    /// <summary>Returns the server output appended since the given offset (issue #680 diagnostics).</summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <returns>The server output appended after the offset.</returns>
    public string GetServerLogsSince(int offset) => _application.GetServerLogsSince(offset);

    /// <summary>Polls the server output since the given offset until the condition accepts it or the timeout elapses.</summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <param name="condition">Predicate evaluated against each snapshot.</param>
    /// <param name="timeout">Maximum wait time.</param>
    /// <returns>The final log snapshot.</returns>
    public Task<string> WaitForServerLogsSinceAsync(int offset, Func<string, bool> condition, TimeSpan? timeout = null)
        => _application.WaitForServerLogsSinceAsync(offset, condition, timeout);

    /// <summary>
    /// Polls the server output since the given offset until the capture has remained unchanged for a
    /// full quiet period, then returns the stabilized snapshot (iteration 3 review: negative log
    /// assertions must synchronize against late-arriving events of concurrent internal requests).
    /// </summary>
    /// <param name="offset">Offset previously returned by <see cref="GetServerLogOffset"/>.</param>
    /// <param name="quietPeriod">Duration the capture must remain unchanged before returning; defaults to 1 second.</param>
    /// <param name="timeout">Maximum overall wait time; defaults to 15 seconds.</param>
    /// <returns>The stabilized log snapshot after the quiet period, or the last observed snapshot on timeout.</returns>
    public Task<string> WaitForServerLogQuietSinceAsync(int offset, TimeSpan? quietPeriod = null, TimeSpan? timeout = null)
        => _application.WaitForServerLogQuietSinceAsync(offset, quietPeriod, timeout);
}

/// <summary>Serializes PathBase smoke tests on their isolated host.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PathBaseCollection : ICollectionFixture<PathBaseWebAppFixture>
{
    /// <summary>Collection name.</summary>
    public const string Name = "PathBase";
}
