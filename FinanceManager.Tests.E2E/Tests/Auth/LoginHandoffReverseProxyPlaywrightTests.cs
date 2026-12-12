using System.Text.RegularExpressions;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Shared positive-regression scenario for the reverse-proxy topologies of issue #680. The scenario
/// is the plan-mandated acceptance test: browser -&gt; TLS-terminating forwarder -&gt; plain-HTTP app,
/// <c>Api:BaseAddress</c> entirely unset, so only the repaired default derivation
/// (<c>InternalApiBaseAddressResolver</c>) can produce a working internal API client. If the resolver
/// regressed (or fell back to request-derived proxy addressing), the internal calls would hairpin and
/// fail with 401 exactly like the original production defect - so a green run is direct end-to-end
/// proof of the fix, not an inductive one.
/// </summary>
internal static class LoginHandoffReverseProxyScenario
{
    /// <summary>
    /// Runs the full positive regression: real UI login through the proxy, full-reload classification
    /// with a document-identity counter-probe, browser- and server-side cookie presence evidence,
    /// backend-KPI visibility, persisted-state restore proof, loopback-resolution proof and absence
    /// of internal 401 responses.
    /// </summary>
    /// <param name="fixture">The reverse-proxy fixture (root or PathBase variant).</param>
    /// <param name="pathPrefix">The public path prefix (<c>/finance</c>) or an empty string for root hosting.</param>
    public static async Task RunAsync(ReverseProxyWebAppFixtureBase fixture, string pathPrefix)
    {
        await using var session = await fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, fixture.BaseUrl, pathPrefix);
        var seed = new TestUserSeeder(fixture.DatabasePath);

        var username = $"proxy-handoff-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var artifactBaseName = pathPrefix.Length == 0
            ? "issue680-login-reverse-proxy-root"
            : "issue680-login-reverse-proxy-pathbase";
        await seed.EnsureUserAsync(username, password);

        // Seed realistic, user-visible master data and standard KPI tiles through the browser-direct API
        // (cookie-authenticated, through the proxy), then clear the session so the real UI login is required.
        await auth.LoginAsync(username, password);
        var expectation = await LoginHandoffDashboardEvidence.SeedRealisticDashboardDataAsync(page, pathPrefix);
        await auth.LogoutAsync();

        // KPI cache control (plan 2.3.6): clear the browser-side local storage so no stale cached KPI
        // can fake or delay visibility - the KPI can only appear through a fresh backend call.
        await page.EvaluateAsync("() => window.localStorage.clear()");

        // From here on only events of the real UI login count.
        var logOffset = fixture.GetServerLogOffset();

        // Navigation classification (E1) plus browser-side cookie-presence evidence on the decisive
        // post-login document request (presence boolean only, never the cookie value).
        var documentNavigations = new List<string>();
        var postLoginDocumentRequests = new List<IRequest>();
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
            if (request.ResourceType != "document")
            {
                return;
            }

            var path = new Uri(request.Url).AbsolutePath;
            if (path.EndsWith("/login", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            lock (postLoginDocumentRequests)
            {
                postLoginDocumentRequests.Add(request);
            }
        };

        // Prepare the login page, then set a document-identity marker into the live DOM. A full
        // document reload destroys all window state; enhanced navigation would preserve it - so the
        // marker's absence after the login is a positive counter-probe for the reload classification.
        await page.GotoAsync($"{pathPrefix}/login");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.EvaluateAsync("() => { window.__fmDocIdentity = 'pre-login-document'; }");

        // Act: real UI login through the reverse proxy.
        var response = await auth.SubmitLoginThroughUiAsync(username, password);
        Assert.True(response.Ok, $"Login form returned HTTP {response.Status} through the reverse proxy.");
        await page.WaitForURLAsync(url => !new Uri(url).AbsolutePath.EndsWith("/login", StringComparison.OrdinalIgnoreCase));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // E1: a real, full document reload away from the login page must have occurred.
        List<string> navigations;
        lock (documentNavigations)
        {
            navigations = documentNavigations.ToList();
        }

        Assert.True(
            navigations.Any(url => !new Uri(url).AbsolutePath.EndsWith("/login", StringComparison.OrdinalIgnoreCase)),
            "Expected a full document reload away from the login page after the UI login through the proxy. "
            + $"Navigations observed: {string.Join(" | ", navigations)}");

        // Proxy-origin proof (iteration 2 review): cookies are port-independently host-scoped (both
        // endpoints are 127.0.0.1), so a proxy-bypassing absolute redirect or direct websocket/document
        // target would NOT be detectable through cookie absence. Instead every document navigation and
        // the final page URL must carry the proxy authority - a bypass would navigate the browser to
        // the backend authority directly.
        var proxyAuthority = new Uri(fixture.BaseUrl).Authority;
        Assert.True(
            navigations.Count > 0 && navigations.All(url => string.Equals(new Uri(url).Authority, proxyAuthority, StringComparison.OrdinalIgnoreCase)),
            "At least one document navigation bypassed the reverse proxy (wrong authority). "
            + $"Proxy authority: {proxyAuthority}. Navigations observed: {string.Join(" | ", navigations)}");
        Assert.Equal(proxyAuthority, new Uri(page.Url).Authority, ignoreCase: true);

        // Document-identity counter-probe: the pre-login window marker must be gone.
        var marker = await page.EvaluateAsync("() => window.__fmDocIdentity ?? null");
        Assert.True(marker is null, "The pre-login document marker survived the login navigation - no full document reload happened (enhanced-navigation-like behavior).");

        // Browser-side cookie evidence: the decisive post-login document request carried the auth
        // cookie. AllHeadersAsync (unlike the synchronous Headers snapshot) includes network-level
        // headers such as Cookie; only the presence boolean is evaluated, never the value.
        List<IRequest> documentRequests;
        lock (postLoginDocumentRequests)
        {
            documentRequests = postLoginDocumentRequests.ToList();
        }

        var postLoginDocumentWithAuthCookie = false;
        foreach (var documentRequest in documentRequests)
        {
            var headers = await documentRequest.AllHeadersAsync();
            if (headers.TryGetValue("cookie", out var cookieHeader)
                && cookieHeader.Contains("FinanceManager.Auth=", StringComparison.Ordinal))
            {
                postLoginDocumentWithAuthCookie = true;
                break;
            }
        }

        Assert.True(postLoginDocumentWithAuthCookie,
            "No post-login document request carried the FinanceManager.Auth cookie (browser-side presence check).");

        // Cookie Secure-attribute evidence (iteration 2 review, plan 2.5 matrix): evaluated exactly as
        // the browser stored it. In this topology the attribute is expected to be ABSENT: the app
        // sets Secure = Request.IsHttps, the forwarder speaks plain HTTP to the backend and the
        // production default (ReverseProxy:KnownProxies unset) deliberately does not honor
        // X-Forwarded-Proto - so Request.IsHttps is false server-side. This mirrors the production
        // default topology faithfully; with correctly configured KnownProxies the cookie becomes
        // Secure in production. The assertion pins the topology-truthful value so any incidental
        // behavior change is detected; it does not falsify production behavior for the test.
        var browserCookies = await page.Context.CookiesAsync();
        var authCookie = browserCookies.FirstOrDefault(c => string.Equals(c.Name, "FinanceManager.Auth", StringComparison.Ordinal));
        Assert.True(authCookie is not null, "The FinanceManager.Auth cookie is not present in the browser cookie store after the login through the proxy.");
        Assert.False(authCookie!.Secure,
            "The auth cookie is expected to carry no Secure attribute in the untrusted-forwarded-headers default topology "
            + "(Secure = Request.IsHttps, backend connection is plain HTTP). A change here indicates a topology or cookie-policy change that must be reviewed.");

        // Backend proof: the standard count KPIs render the backend-reported values only when
        // GET /api/home-kpis and the count endpoints succeed through the server-side internal API
        // client with a bearer token. NumericKpi renders zero on failure.
        string? failureDiagnostics = null;
        try
        {
            await LoginHandoffDashboardEvidence.WaitForDashboardCountsAsync(page, expectation);
        }
        catch (TimeoutException)
        {
            failureDiagnostics = BuildFailureDiagnostics(fixture, logOffset);
        }

        Assert.True(failureDiagnostics is null, $"Seeded backend dashboard counts did not become visible after the UI login through the proxy.{Environment.NewLine}{failureDiagnostics}");

        Assert.False(
            new Uri(page.Url).AbsolutePath.EndsWith("/login", StringComparison.OrdinalIgnoreCase),
            $"The session was redirected back to the login page after a successful UI login through the proxy: {page.Url}");

        await LoginHandoffDashboardEvidence.CaptureDashboardScreenshotAsync(page, artifactBaseName);
        await LoginHandoffDashboardEvidence.CaptureContactsListEvidenceAsync(page, artifactBaseName);

        // Log assertions poll against the asynchronously captured stdout/stderr instead of reading
        // once (iteration 2 review): the positive diagnostic events must all be present, and the
        // snapshot is only evaluated afterwards - no fixed sleeps, immediate return when satisfied.
        var expectedPathBaseClass = pathPrefix.Length == 0 ? "root" : "prefixed";
        await fixture.WaitForServerLogsSinceAsync(logOffset, logs =>
            Regex.IsMatch(logs, @"AuthHandoff\.PersistedStateRestore .*Resolution=resolved")
            && Regex.IsMatch(logs, @"AuthHandoff\.InternalApiBaseAddress Resolution=loopback")
            && Regex.IsMatch(logs, @"AuthHandoff\.ServerRequestClassification[^\n]*InternalMarker=True[^\n]*")
            && Regex.IsMatch(logs, @"AuthHandoff\.ServerRequestClassification[^\n]*ForwardedProtoPresent=True[^\n]*"),
            TimeSpan.FromSeconds(20));

        // Stabilize the capture before ANY evaluation (iteration 3 review): the positive condition
        // above can be satisfied while concurrent internal dashboard requests are still in flight or
        // still in the stdout/stderr drain - the absence proofs below (no internal 401, no proxy
        // bypass) would otherwise evaluate an incomplete early snapshot and could falsely pass.
        // The quiet-window wait returns only after the log has been silent for a full second;
        // classification events are written after their response completed, so every in-flight
        // internal request extends the window until its outcome is captured. Documented limitation:
        // the criterion covers the entire capture, so perpetual background noise would degrade it
        // to the bounded timeout fallback (still no worse than a one-shot read).
        var logsSinceLogin = await fixture.WaitForServerLogQuietSinceAsync(logOffset);

        // Persist/restore handoff proof.
        Assert.Matches(@"AuthHandoff\.PersistedStateRestore .*Resolution=resolved", logsSinceLogin);

        // Server-side cookie evidence at the post-login prerender.
        Assert.Matches(@"AuthHandoff\.TokenAccess[^\n]*CookiePresent=True", logsSinceLogin);

        // The crucial positive proof of the fixed path: the internal API client resolved its base
        // address through the loopback resolver, not through request derivation or operator config.
        Assert.Matches(@"AuthHandoff\.InternalApiBaseAddress Resolution=loopback", logsSinceLogin);
        Assert.DoesNotMatch(@"AuthHandoff\.InternalApiBaseAddress Resolution=(configured|request-derived|fallback)", logsSinceLogin);

        // Host/forwarding topology evidence (iteration 2 review): the internal self-calls must hit
        // the server's own listener directly (HostClass=own-listener, no forwarded headers - they
        // deliberately bypass the proxy), while browser traffic must arrive through the proxy
        // (forwarded proto/host present, foreign host class because the forwarder preserves the
        // public proxy Host exactly like the production Caddy deployment).
        Assert.Matches(
            @"AuthHandoff\.ServerRequestClassification InternalMarker=True[^\n]*HostClass=own-listener[^\n]*ForwardedProtoPresent=False",
            logsSinceLogin);
        Assert.Matches(
            @"AuthHandoff\.ServerRequestClassification InternalMarker=False[^\n]*HostClass=foreign[^\n]*ForwardedProtoPresent=True[^\n]*ForwardedHostPresent=True",
            logsSinceLogin);

        // PathBase class evidence (plan 2.5 matrix).
        Assert.Matches(
            @"AuthHandoff\.ServerRequestClassification[^\n]*PathBaseClass=" + expectedPathBaseClass + @"[^\n]*",
            logsSinceLogin);

        // Proxy-bypass detection (iteration 2 review): because cookies are port-independently
        // host-scoped, the server-side classification is the decisive origin evidence. Any request
        // reaching the app WITHOUT the forwarder's X-Forwarded-Proto and WITHOUT the internal marker
        // would be traffic that bypassed the reverse proxy - impossible in a correct topology,
        // because server-internal self-calls always carry the marker and all browser traffic is
        // proxy-forwarded.
        var bypassing = Regex.Matches(logsSinceLogin,
            @"AuthHandoff\.ServerRequestClassification InternalMarker=False[^\n]*ForwardedProtoPresent=False[^\n]*");
        Assert.True(bypassing.Count == 0,
            "Requests reached the application bypassing the reverse proxy (no forwarded proto, no internal marker): "
            + string.Join(Environment.NewLine, bypassing.Select(m => m.Value).Take(5)));

        // No internal 401 for requests carrying the internal marker.
        var internal401 = Regex.Matches(logsSinceLogin,
            @"AuthHandoff\.ServerRequestClassification[^\n]*InternalMarker=True[^\n]*StatusCode=401[^\n]*");
        Assert.True(internal401.Count == 0,
            "Internal API requests answered with 401 after the UI login through the proxy: "
            + string.Join(Environment.NewLine, internal401.Select(m => m.Value).Take(5)));
    }

    private static string BuildFailureDiagnostics(ReverseProxyWebAppFixtureBase fixture, int logOffset)
    {
        var logs = fixture.GetServerLogsSince(logOffset);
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

/// <summary>
/// Positive reverse-proxy regression for root hosting (issue #680): browser -&gt; TLS-terminating
/// forwarder -&gt; plain-HTTP app with <c>Api:BaseAddress</c> unset.
/// </summary>
[Collection(ReverseProxyRootCollection.Name)]
public sealed class LoginHandoffReverseProxyRootPlaywrightTests
{
    private readonly ReverseProxyRootWebAppFixture _fixture;

    /// <summary>Initializes a new instance of the <see cref="LoginHandoffReverseProxyRootPlaywrightTests"/> class.</summary>
    /// <param name="fixture">Isolated reverse-proxy fixture for root hosting.</param>
    public LoginHandoffReverseProxyRootPlaywrightTests(ReverseProxyRootWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Runs the positive proxy regression under root hosting.</summary>
    [Fact]
    public async Task LoginThroughUi_ThroughReverseProxy_UsesResolvedLoopback_AndDashboardLoadsBackendData()
    {
        await LoginHandoffReverseProxyScenario.RunAsync(_fixture, string.Empty);
    }
}

/// <summary>
/// Positive reverse-proxy regression for PathBase <c>/finance</c> hosting (issue #680) - the exact
/// production topology of the reporter's Caddy deployment.
/// </summary>
[Collection(ReverseProxyPathBaseCollection.Name)]
public sealed class LoginHandoffReverseProxyPathBasePlaywrightTests
{
    private readonly ReverseProxyPathBaseWebAppFixture _fixture;

    /// <summary>Initializes a new instance of the <see cref="LoginHandoffReverseProxyPathBasePlaywrightTests"/> class.</summary>
    /// <param name="fixture">Isolated reverse-proxy fixture for PathBase hosting.</param>
    public LoginHandoffReverseProxyPathBasePlaywrightTests(ReverseProxyPathBaseWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Runs the positive proxy regression under <c>/finance</c>.</summary>
    [Fact]
    public async Task LoginThroughUi_ThroughReverseProxyUnderPathBase_UsesResolvedLoopback_AndDashboardLoadsBackendData()
    {
        await LoginHandoffReverseProxyScenario.RunAsync(_fixture, ReverseProxyPathBaseWebAppFixture.Prefix);
    }
}
