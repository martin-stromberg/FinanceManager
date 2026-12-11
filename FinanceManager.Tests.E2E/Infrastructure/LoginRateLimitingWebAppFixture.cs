namespace FinanceManager.Tests.E2E;

/// <summary>
/// Runs login throttling scenarios against an isolated server with a one-request login limit.
/// </summary>
public sealed class LoginRateLimitingWebAppFixture : IAsyncLifetime
{
    private readonly PlaywrightWebAppFixture _application;

    /// <summary>Creates an isolated web server with a deterministic low login rate limit.</summary>
    public LoginRateLimitingWebAppFixture()
    {
        _application = new PlaywrightWebAppFixture(new Dictionary<string, string>
        {
            ["RateLimiting__AuthLogin__PermitLimit"] = "1",
            ["RateLimiting__AuthLogin__WindowSeconds"] = "3600"
        });
    }

    /// <summary>Gets the application URL.</summary>
    public string BaseUrl => _application.BaseUrl;

    /// <summary>Gets the isolated database path used to seed users.</summary>
    public string DatabasePath => _application.DatabasePath;

    /// <inheritdoc />
    public ValueTask InitializeAsync() => _application.InitializeAsync();

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _application.DisposeAsync();

    /// <summary>Creates a clean browser session.</summary>
    /// <param name="options">Optional browser context overrides.</param>
    /// <returns>A clean session against the isolated application.</returns>
    public Task<PlaywrightBrowserSession> CreateSessionAsync(PlaywrightWebAppFixture.PlaywrightSessionOptions? options = null)
        => _application.CreateSessionAsync(options);

    /// <summary>Returns the captured server output for diagnostics.</summary>
    /// <returns>The captured server logs.</returns>
    internal string GetServerLogs() => _application.GetServerLogs();
}
