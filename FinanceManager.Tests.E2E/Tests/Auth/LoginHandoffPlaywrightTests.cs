using System.Text.RegularExpressions;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end regression test for issue #680: after a real UI login the application must perform a full
/// document reload, the prerender-to-circuit token handoff must succeed, and the dashboard must render
/// data that can only be loaded when the server-side internal API client carries a bearer token.
/// The test distinguishes the two failure categories explicitly: a missing full document reload
/// (category A) versus a reload with a broken prerender handoff (persist/restore/401 evidence in the
/// server-side non-sensitive diagnostic events).
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class LoginHandoffPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoginHandoffPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public LoginHandoffPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Verifies that a real UI login triggers a full document reload and that afterwards a unique,
    /// backend-stored home KPI becomes visible on the dashboard - proof that the interactive circuit
    /// holds a working bearer token. Additionally asserts on the non-sensitive server-side handoff
    /// diagnostics and the absence of internal 401 responses for the dashboard endpoints.
    /// </summary>
    [Fact]
    public async Task LoginThroughUi_CompletesReload_AndDashboardLoadsBackendData()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"handoff-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var kpiTitle = $"E2E Backend KPI {Guid.NewGuid():N}";
        await seed.EnsureUserAsync(username, password);

        // Seed a unique, backend-stored KPI for this user through the browser-direct API
        // (cookie-authenticated), then clear the session so the real UI login is required.
        await auth.LoginAsync(username, password);
        await BrowserApiHelper.PostJsonAsync(page, "api/home-kpis", new
        {
            Kind = 0, // HomeKpiKind.Predefined
            ReportFavoriteId = (Guid?)null,
            PredefinedType = 11, // HomeKpiPredefined.ContactsCount
            Title = kpiTitle,
            DisplayMode = 0, // HomeKpiDisplayMode.TotalOnly
            SortOrder = 1
        });
        await auth.LogoutAsync();

        // From here on only events of the real UI login count.
        var logOffset = _fixture.GetServerLogOffset();

        // Navigation classification (issue #680, experiment E1): count full document navigations and
        // enhanced-navigation/fetch requests separately, registered BEFORE the form submit.
        var documentNavigations = new List<string>();
        var enhancedNavFetches = new List<string>();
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
        page.Request += (_, request) =>
        {
            if (request.ResourceType == "document")
            {
                return;
            }

            if (request.Headers.TryGetValue("blazor-enhanced-nav", out var enh) && enh == "on")
            {
                lock (enhancedNavFetches)
                {
                    enhancedNavFetches.Add(request.Url);
                }
            }
        };

        // Act: real UI login.
        await auth.LoginThroughUiAsync(username, password);

        // E1: a real, full document reload must have occurred after the login submit
        // (the supported post-login path is full reload + prerender handoff).
        List<string> navigations;
        lock (documentNavigations)
        {
            navigations = documentNavigations.ToList();
        }

        Assert.True(
            navigations.Any(url => !new Uri(url).AbsolutePath.Equals("/login", StringComparison.OrdinalIgnoreCase)),
            "Expected a full document reload away from /login after the UI login (category A failure: no document navigation observed). "
            + $"Navigations observed: {string.Join(" | ", navigations)}");

        // Backend proof: the unique KPI title can only render when GET /api/home-kpis succeeded
        // through the server-side internal API client with a bearer token.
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

        Assert.True(failureDiagnostics is null, $"Seeded backend KPI did not become visible after the UI login.{Environment.NewLine}{failureDiagnostics}");

        // The session must not have been redirected back to the login page.
        Assert.False(
            new Uri(page.Url).AbsolutePath.Equals("/login", StringComparison.OrdinalIgnoreCase),
            $"The session was redirected back to the login page after a successful UI login: {page.Url}");

        // Server-side handoff evidence (non-sensitive): the persisted-state restore must have
        // resolved successfully at least once since the login.
        var logsSinceLogin = await _fixture.WaitForServerLogsSinceAsync(logOffset,
            logs => Regex.IsMatch(logs, @"AuthHandoff\.PersistedStateRestore .*Resolution=resolved"));
        // Stabilize the capture before the absence proof (iteration 3 review): the positive
        // condition above can be satisfied by an early event while concurrent internal dashboard
        // requests are still in flight or still in the stdout/stderr drain. The quiet-window wait
        // returns only after the log has been silent for a full second, so any late 401
        // classification of an in-flight internal request is captured before evaluation. Limitation
        // (documented in the fixture): the criterion covers the whole capture; perpetual background
        // noise would degrade it to the bounded timeout fallback, which is still no worse than a
        // one-shot read.
        logsSinceLogin = await _fixture.WaitForServerLogQuietSinceAsync(logOffset);
        Assert.Matches(@"AuthHandoff\.PersistedStateRestore .*Resolution=resolved", logsSinceLogin);

        // No internal 401 for the monitored dashboard endpoints carrying the internal marker.
        var internal401 = Regex.Matches(logsSinceLogin,
            @"AuthHandoff\.ServerRequestClassification InternalMarker=True[^\n]*StatusCode=401[^\n]*");
        Assert.True(internal401.Count == 0,
            "Internal API requests answered with 401 after the UI login: "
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
            + Environment.NewLine + string.Join(Environment.NewLine, bearer)
            + Environment.NewLine + $"Current URL: (see test artifacts)";
    }
}
