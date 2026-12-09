using System.Text.RegularExpressions;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// PathBase variant of the issue #680 login handoff regression test: the same real-UI-login scenario
/// as <see cref="LoginHandoffPlaywrightTests"/>, but against an isolated server hosted under
/// <c>PathBase=/finance</c> - the production-relevant reverse-proxy subfolder topology.
/// </summary>
[Collection(PathBaseCollection.Name)]
public sealed class LoginHandoffPathBasePlaywrightTests
{
    private readonly PathBaseWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoginHandoffPathBasePlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Isolated web app fixture hosting the application under <c>PathBase=/finance</c>.</param>
    public LoginHandoffPathBasePlaywrightTests(PathBaseWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Verifies the full post-login document reload, the prerender-to-circuit token handoff and the
    /// backend-loaded dashboard KPI under <c>PathBase=/finance</c>.
    /// </summary>
    [Fact]
    public async Task LoginThroughUi_CompletesReload_AndDashboardLoadsBackendData_UnderPathBase()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl, PathBaseWebAppFixture.PathBasePrefix);
        var seed = new TestUserSeeder(_fixture.DatabasePath);
        var prefix = PathBaseWebAppFixture.PathBasePrefix;

        var username = $"handoff-pb-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var kpiTitle = $"E2E Backend KPI {Guid.NewGuid():N}";
        await seed.EnsureUserAsync(username, password);

        // Seed a unique backend KPI through the browser-direct API, then clear the session.
        await auth.LoginAsync(username, password);
        await BrowserApiHelper.PostJsonAsync(page, $"{prefix}/api/home-kpis", new
        {
            Kind = 0, // HomeKpiKind.Predefined
            ReportFavoriteId = (Guid?)null,
            PredefinedType = 11, // HomeKpiPredefined.ContactsCount
            Title = kpiTitle,
            DisplayMode = 0, // HomeKpiDisplayMode.TotalOnly
            SortOrder = 1
        });
        await auth.LogoutAsync();

        var logOffset = _fixture.GetServerLogOffset();

        var documentNavigations = new List<string>();
        page.FrameNavigated += (_, frame) =>
        {
            if (frame == page.MainFrame && !frame.Url.Equals("about:blank", StringComparison.OrdinalIgnoreCase))
            {
                lock (documentNavigations)
                {
                    documentNavigations.Add(frame.Url);
                }
            }
        };

        // Act: real UI login under the prefix.
        await auth.LoginThroughUiAsync(username, password);

        // E1: full document reload away from the login page, inside the prefix.
        List<string> navigations;
        lock (documentNavigations)
        {
            navigations = documentNavigations.ToList();
        }

        Assert.True(
            navigations.Any(url =>
            {
                var path = new Uri(url).AbsolutePath;
                return !path.Equals($"{prefix}/login", StringComparison.OrdinalIgnoreCase)
                    && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
            }),
            "Expected a full document reload inside the PathBase prefix after the UI login (category A failure). "
            + $"Navigations observed: {string.Join(" | ", navigations)}");

        // Backend proof: unique KPI title visible on the dashboard.
        var kpiLocator = page.Locator(".kpi-content h4", new PageLocatorOptions { HasText = kpiTitle });
        string? failureDiagnostics = null;
        try
        {
            await kpiLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 20000 });
        }
        catch (TimeoutException)
        {
            failureDiagnostics = BuildFailureDiagnostics(logOffset);
        }

        Assert.True(failureDiagnostics is null, $"Seeded backend KPI did not become visible after the UI login under PathBase.{Environment.NewLine}{failureDiagnostics}");

        Assert.False(
            new Uri(page.Url).AbsolutePath.Equals($"{prefix}/login", StringComparison.OrdinalIgnoreCase),
            $"The session was redirected back to the login page after a successful UI login: {page.Url}");

        // Server-side handoff evidence and internal-401 monitoring.
        var logsSinceLogin = await _fixture.WaitForServerLogsSinceAsync(logOffset,
            logs => Regex.IsMatch(logs, @"AuthHandoff\.PersistedStateRestore .*Resolution=resolved"));
        // Stabilize the capture before the absence proof (iteration 3 review): concurrent internal
        // dashboard requests may still be in flight when the positive condition first matches, so
        // the negative assertion is evaluated only after the log has been quiet for a full second.
        logsSinceLogin = await _fixture.WaitForServerLogQuietSinceAsync(logOffset);
        Assert.Matches(@"AuthHandoff\.PersistedStateRestore .*Resolution=resolved", logsSinceLogin);

        var internal401 = Regex.Matches(logsSinceLogin,
            @"AuthHandoff\.ServerRequestClassification InternalMarker=True[^\n]*StatusCode=401[^\n]*");
        Assert.True(internal401.Count == 0,
            "Internal API requests answered with 401 after the UI login under PathBase: "
            + string.Join(Environment.NewLine, internal401.Select(m => m.Value).Take(5)));
    }

    private string BuildFailureDiagnostics(int logOffset)
    {
        var logs = _fixture.GetServerLogsSince(logOffset);
        var relevant = Regex.Matches(logs, @"[^\n]*AuthHandoff\.[^\n]*")
            .Select(m => m.Value)
            .Take(80)
            .ToList();
        var bearer = Regex.Matches(logs, @"[^\n]*Bearer was not authenticated[^\n]*")
            .Select(m => m.Value)
            .Take(10);

        return "Diagnostic events since login submit:"
            + Environment.NewLine + string.Join(Environment.NewLine, relevant)
            + Environment.NewLine + "Bearer failures:"
            + Environment.NewLine + string.Join(Environment.NewLine, bearer);
    }
}
