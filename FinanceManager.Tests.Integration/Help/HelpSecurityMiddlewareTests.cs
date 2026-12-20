using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// End-to-end test for the security hardening around the static, pre-rendered help system: the
/// restrictive Content-Security-Policy applied to every help route, that the help UI never relies on
/// inline scripts under that policy, and that the file-integrity manifest (<c>help-assets.sha256</c>)
/// blocks serving a help asset whenever it is missing or has been tampered with on disk.
/// </summary>
public sealed partial class HelpSecurityMiddlewareTests : IClassFixture<TestWebApplicationFactory>
{
    private static readonly SemaphoreSlim HelpAssetMutationLock = new(1, 1);
    private const string JwtKey = "PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64";
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpSecurityMiddlewareTests"/> class.
    /// </summary>
    /// <param name="factory">Shared web application factory providing the in-memory test server.</param>
    public HelpSecurityMiddlewareTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Verifies that every kind of help route - page, static asset, and API endpoint alike - responds with
    /// a restrictive Content-Security-Policy header that forbids inline scripts, so a single route added
    /// without the middleware applied cannot silently reopen an XSS surface.
    /// </summary>
    /// <param name="path">The help route path under test.</param>
    [Theory]
    [InlineData("/help")]
    [InlineData("/help/view/konten-und-buchungen")]
    [InlineData("/help/js/help-search.js")]
    [InlineData("/api/help/search-index/de.json")]
    [InlineData("/api/help/markdown/de/konten-und-buchungen")]
    [InlineData("/api/help/de/f001.html")]
    public async Task HelpRoutes_IncludeRestrictiveContentSecurityPolicy(string path)
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.True(response.Headers.TryGetValues("Content-Security-Policy", out var values));
        var csp = string.Join("; ", values);
        Assert.Contains("default-src 'self'", csp, StringComparison.Ordinal);
        Assert.Contains("script-src 'self'", csp, StringComparison.Ordinal);
        Assert.Contains("object-src 'none'", csp, StringComparison.Ordinal);
        Assert.DoesNotContain("'unsafe-inline'", csp, StringComparison.Ordinal);
        Assert.DoesNotContain("'nonce-", csp, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies the cache-invariant boundary for the help surface: static help HTML carries the
    /// nonce-free <c>HelpSecurityPolicy</c> CSP, so the security headers middleware must not force it
    /// uncacheable - the no-store/no-cache invariant exists only to protect nonce-bearing CSPs, and
    /// there is no nonce to protect here. Needlessly pinning static help HTML uncacheable would block
    /// browser/proxy caching of the content-addressable help pages from <c>wwwroot/help</c>.
    /// Nonce-carrying HTML outside the help surface (including <c>/.well-known/security.html</c>)
    /// keeps the enforcement; see <c>CspRenderTests</c>. The test plants a manifest-registered probe
    /// file because the pre-rendered help HTML pages are only generated for release builds.
    /// </summary>
    [Fact]
    public async Task StaticHelpHtml_IsNotForcedUncacheable()
    {
        using var factory = new TestWebApplicationFactory();
        var probePath = GetWebHelpPath(factory, "cache-probe.html");
        var manifestPath = GetWebHelpPath(factory, "help-assets.sha256");

        await HelpAssetMutationLock.WaitAsync(TestContext.Current.CancellationToken);
        string? originalManifest = null;
        try
        {
            originalManifest = await File.ReadAllTextAsync(manifestPath, TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(
                probePath,
                "<!doctype html><html><body>cache probe</body></html>",
                TestContext.Current.CancellationToken);
            // The integrity manifest is parsed lazily on the first validated request of this factory,
            // so appending the probe entry before any request makes the static file trusted.
            await File.AppendAllTextAsync(
                manifestPath,
                $"{Environment.NewLine}wwwroot/help/cache-probe.html|{ComputeSha256(probePath)}",
                TestContext.Current.CancellationToken);

            using var client = factory.CreateClient();

            using var response = await client.GetAsync("/help/cache-probe.html", TestContext.Current.CancellationToken);

            response.EnsureSuccessStatusCode();
            Assert.StartsWith("text/html", response.Content.Headers.ContentType?.ToString(), StringComparison.OrdinalIgnoreCase);
            // Precondition of the exemption: the response really carries the nonce-free help CSP.
            var csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
            Assert.DoesNotContain("'nonce-", csp, StringComparison.Ordinal);
            if (response.Headers.TryGetValues("Cache-Control", out var cacheControlValues))
            {
                var cacheControl = string.Join(",", cacheControlValues);
                Assert.DoesNotContain("no-store", cacheControl, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("no-cache", cacheControl, StringComparison.OrdinalIgnoreCase);
            }

            Assert.False(response.Headers.Contains("Pragma"));
        }
        finally
        {
            if (originalManifest is not null)
            {
                await File.WriteAllTextAsync(manifestPath, originalManifest, TestContext.Current.CancellationToken);
            }

            if (File.Exists(probePath))
            {
                File.Delete(probePath);
            }

            HelpAssetMutationLock.Release();
        }
    }


    /// <summary>
    /// Verifies that the rendered help UI markup itself never relies on inline scripts or the Blazor Web
    /// import map/script - both of which the restrictive CSP would block - so the help pages keep working
    /// under that policy instead of silently failing to execute their scripts in a real browser.
    /// </summary>
    /// <param name="path">The help route path under test.</param>
    [Theory]
    [InlineData("/help")]
    [InlineData("/help/view/budgetplanung")]
    [InlineData("/help/view/budgetplanung/beschreibung")]
    public async Task HelpUi_RendersWithoutInlineScriptsUnderRestrictiveCsp(string path)
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.TryGetValues("Content-Security-Policy", out var values));

        var csp = string.Join("; ", values);
        Assert.Contains("script-src 'self'", csp, StringComparison.Ordinal);
        Assert.DoesNotContain("'unsafe-inline'", csp, StringComparison.Ordinal);
        Assert.DoesNotContain("<script type=\"importmap\"", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("_framework/blazor.web.js", html, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(InlineScriptRegex().Matches(html).Where(match => !match.Value.Contains(" src=", StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Verifies that the help pages are integrated into the application layout (issue #628): an anonymous
    /// request to <c>/help</c> renders the shared app shell markup (sidebar, nav-toggle, guest-help
    /// modifier for the widened guest content area) while still shipping no Blazor circuit assets - the
    /// layout integration must not reintroduce <c>blazor.web.js</c> onto the static help surface.
    /// </summary>
    [Fact]
    public async Task HelpUi_RendersAppShell()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/help", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Contains("app-shell", html, StringComparison.Ordinal);
        Assert.Contains("guest-help", html, StringComparison.Ordinal);
        Assert.Contains("sidebar", html, StringComparison.Ordinal);
        Assert.Contains("id=\"nav-toggle\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("_framework/blazor.web.js", html, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies that the help hub markup wires up the client-side search (issue #627): the external
    /// search script is referenced (it only runs on a full page load, which is why the rail entry
    /// disables enhanced navigation), the search input and the results container exist, the
    /// localized script texts are passed via <c>data-text-*</c> attributes, and the index-loading
    /// indicator ships hidden next to the search button - it is revealed by the script only while
    /// the index fetch is in flight, so a page on which the script never runs does not announce a
    /// permanent "loading" state.
    /// </summary>
    [Fact]
    public async Task HelpUi_IncludesSearchAssetsAndFeedbackMarkup()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/help", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Contains("<script src=\"help/js/help-search.js\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"helpSearch\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"searchBtn\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"searchResults\"", html, StringComparison.Ordinal);
        Assert.Contains("data-text-unavailable", html, StringComparison.Ordinal);
        Assert.Contains("data-text-no-results", html, StringComparison.Ordinal);
        Assert.Contains("data-text-guide", html, StringComparison.Ordinal);
        Assert.Contains("data-text-open-topic", html, StringComparison.Ordinal);
        // The localized retry-button label for the load-error notice travels the same
        // data-text-* channel; help-search.js renders it into the alert on demand.
        Assert.Contains("data-text-retry", html, StringComparison.Ordinal);
        Assert.Contains("id=\"helpSearchIndexLoading\" class=\"help-search-spinner d-none\"", html, StringComparison.Ordinal);
        // role="status" alone on an empty element is not reliably announced; the indicator
        // carries a visually hidden localized text so screen readers report the loading state.
        Assert.Contains("role=\"status\"><span class=\"visually-hidden\">", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a query string does not defeat the help-surface detection in <c>App.razor</c>
    /// (issue #627): <c>/help?utm=...</c> and help detail pages with a query still get the static
    /// help asset variant - <c>help-search.js</c> instead of <c>blazor.web.js</c> - while a non-help
    /// route whose query merely mentions "help" keeps the interactive asset variant.
    /// </summary>
    /// <param name="path">The request path including the query string under test.</param>
    /// <param name="expectHelpAssets">Whether the static help asset variant is expected.</param>
    [Theory]
    [InlineData("/help?utm_source=share", true)]
    [InlineData("/help?view=all&x=1", true)]
    [InlineData("/help/view/konten-und-buchungen?back=help", true)]
    [InlineData("/login?returnUrl=%2Fhelp", false)]
    public async Task HelpSurfaceDetection_IgnoresQueryString(string path, bool expectHelpAssets)
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        if (expectHelpAssets)
        {
            Assert.Contains("<script src=\"help/js/help-search.js\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("_framework/blazor.web.js", html, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            Assert.DoesNotContain("<script src=\"help/js/help-search.js\"", html, StringComparison.Ordinal);
            Assert.Contains("_framework/blazor.web.js", html, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Verifies that an authenticated user gets the full app chrome on the static help surface - including
    /// the logout control rendered as a plain HTML form posting to the relative <c>api/auth/logout</c>
    /// endpoint, so logout keeps working without a Blazor circuit. The Bearer-authentication in
    /// <c>App.razor</c> must run on help routes for this markup to appear at all.
    /// </summary>
    [Fact]
    public async Task HelpUi_LogoutForm_PostsToRelativeAuthEndpoint()
    {
        var token = TestJwtTokens.Create(_factory.Services, JwtKey, includeAdminRole: true);
        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        client.DefaultRequestHeaders.Add("Cookie", $"FinanceManager.Auth={token}");

        using var response = await client.GetAsync("/help", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Contains("action=\"api/auth/logout\"", html, StringComparison.Ordinal);
        Assert.Contains("method=\"post\"", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies the two response shapes of <c>POST api/auth/logout</c>: a plain HTML form post
    /// (<c>application/x-www-form-urlencoded</c>) is answered with a 302 redirect to the login page so the
    /// statically rendered logout button lands somewhere useful, while non-form callers (fetch /
    /// <c>fmAuthLogout</c>, JSON clients) keep the previous 200 contract.
    /// </summary>
    [Fact]
    public async Task AuthLogout_FormPost_RedirectsToLogin()
    {
        var token = TestJwtTokens.Create(_factory.Services, JwtKey, includeAdminRole: true);
        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        client.DefaultRequestHeaders.Add("Cookie", $"FinanceManager.Auth={token}");

        using var formResponse = await client.PostAsync(
            "/api/auth/logout",
            new FormUrlEncodedContent([]),
            TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.Redirect, formResponse.StatusCode);
        Assert.Equal("/login", formResponse.Headers.Location?.OriginalString);

        using var fetchResponse = await client.PostAsync("/api/auth/logout", null, TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, fetchResponse.StatusCode);
    }

    /// <summary>
    /// Verifies that catalog document links in a rendered help page point at internal <c>/help/view/...</c>
    /// routes rather than raw <c>.md</c> filenames or the internal-only <c>/api</c> namespace, so readers
    /// clicking a related-document link land on a working page instead of a 404 or an unrouted API path.
    /// </summary>
    [Fact]
    public async Task HelpView_RendersCatalogDocumentLinksAsInternalRoutes()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/help/view/konten-und-buchungen", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Contains("href=\"help/view/konten-und-buchungen\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"help/view/konten-und-buchungen/vorlaeufige-buchungen\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"beschreibung.md\"", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("href=\"help/view/konten-und-buchungen/api\"", html, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies that a file with an extension not on the help static-file allowlist (e.g. an uploaded
    /// <c>.svg</c>) is rejected before ASP.NET Core's static file middleware would otherwise serve it, so
    /// an attacker cannot smuggle an unexpected file type onto a help route and have it served verbatim.
    /// </summary>
    [Fact]
    public async Task UnknownHelpFileExtension_IsBlockedBeforeStaticFiles()
    {
        using var factory = new TestWebApplicationFactory();
        var payloadPath = GetWebHelpPath(factory, "payload.svg");

        Directory.CreateDirectory(Path.GetDirectoryName(payloadPath)!);
        await File.WriteAllTextAsync(payloadPath, "<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>", TestContext.Current.CancellationToken);

        try
        {
            using var client = factory.CreateClient();

            using var response = await client.GetAsync("/help/payload.svg", TestContext.Current.CancellationToken);

            Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
            Assert.True(response.Headers.TryGetValues("Content-Security-Policy", out var values));
            Assert.Contains(values, value => value.Contains("default-src 'self'", StringComparison.Ordinal));
        }
        finally
        {
            File.Delete(payloadPath);
        }
    }

    /// <summary>
    /// Verifies that if the file-integrity manifest (<c>help-assets.sha256</c>) itself is missing from
    /// disk, requests for help static assets fail closed with a 404 rather than falling back to serving
    /// the asset unverified - the manifest's absence must never be treated as "nothing to check".
    /// </summary>
    [Fact]
    public async Task StaticHelpAssetRequest_IsBlockedWhenManifestIsMissing()
    {
        using var factory = new TestWebApplicationFactory();
        var manifestPath = GetWebHelpPath(factory, "help-assets.sha256");
        var backupPath = $"{manifestPath}.{Guid.NewGuid():N}.bak";

        await HelpAssetMutationLock.WaitAsync(TestContext.Current.CancellationToken);
        try
        {
            File.Move(manifestPath, backupPath);

            using var client = factory.CreateClient();

            using var response = await client.GetAsync("/help/css/help-page.css", TestContext.Current.CancellationToken);

            Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
            Assert.True(response.Headers.TryGetValues("Content-Security-Policy", out var values));
            Assert.Contains(values, value => value.Contains("default-src 'self'", StringComparison.Ordinal));
        }
        finally
        {
            if (File.Exists(backupPath))
            {
                File.Move(backupPath, manifestPath, overwrite: true);
            }

            HelpAssetMutationLock.Release();
        }
    }

    /// <summary>
    /// Verifies that when an on-disk help asset's content no longer matches the hash recorded for it in
    /// the integrity manifest - simulating tampering after deployment - the request is blocked with a 404
    /// across CSS, JS, and both localized search-index asset kinds, rather than serving the manipulated
    /// content to the client.
    /// </summary>
    /// <param name="relativeAssetPath">Path of the asset relative to the help web root, used to locate and mutate it on disk.</param>
    /// <param name="requestPath">The HTTP request path that should be blocked once the asset is manipulated.</param>
    /// <param name="manipulatedContent">The tampered content written to the asset file to make its hash mismatch the manifest.</param>
    [Theory]
    [InlineData("css/help-page.css", "/help/css/help-page.css", "body{outline:999px solid red}")]
    [InlineData("js/help-search.js", "/help/js/help-search.js", "console.log('manipulated');")]
    [InlineData("de/search-index.json", "/api/help/search-index/de.json", """{ "documents": [{ "id": "budgetplanung", "title": "Manipuliert", "excerpt": "Text", "keywords": [] }] }""")]
    [InlineData("en/search-index.json", "/api/help/search-index/en.json", """{ "documents": [{ "id": "budgetplanung", "title": "Manipulated", "excerpt": "Text", "keywords": [] }] }""")]
    public async Task HelpAssetHttpRequest_IsBlockedWhenManifestedFileIsManipulated(string relativeAssetPath, string requestPath, string manipulatedContent)
    {
        using var factory = new TestWebApplicationFactory();
        var assetPath = GetWebHelpPath(factory, relativeAssetPath);
        var manifestPath = GetWebHelpPath(factory, "help-assets.sha256");
        string? originalContent = null;
        string? originalManifest = null;
        var assetExisted = false;

        await HelpAssetMutationLock.WaitAsync(TestContext.Current.CancellationToken);
        try
        {
            assetExisted = File.Exists(assetPath);
            originalContent = assetExisted
                ? await File.ReadAllTextAsync(assetPath, TestContext.Current.CancellationToken)
                : null;
            originalManifest = await File.ReadAllTextAsync(manifestPath, TestContext.Current.CancellationToken);

            if (originalContent is null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(assetPath)!);
                originalContent = """{ "documents": [{ "id": "budgetplanung", "title": "Budgetplanung", "excerpt": "Text", "keywords": ["budget"] }] }""";
                await File.WriteAllTextAsync(assetPath, originalContent, TestContext.Current.CancellationToken);
                await File.AppendAllTextAsync(
                    manifestPath,
                    $"{Environment.NewLine}wwwroot/help/{relativeAssetPath.Replace('\\', '/')}|{ComputeSha256(assetPath)}",
                    TestContext.Current.CancellationToken);
            }

            await File.WriteAllTextAsync(assetPath, manipulatedContent, TestContext.Current.CancellationToken);

            using var client = factory.CreateClient();

            using var response = await client.GetAsync(requestPath, TestContext.Current.CancellationToken);

            Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
            Assert.True(response.Headers.TryGetValues("Content-Security-Policy", out var values));
            Assert.Contains(values, value => value.Contains("default-src 'self'", StringComparison.Ordinal));
        }
        finally
        {
            if (originalManifest is not null)
            {
                await File.WriteAllTextAsync(manifestPath, originalManifest, TestContext.Current.CancellationToken);
            }

            if (assetExisted && originalContent is not null)
            {
                await File.WriteAllTextAsync(assetPath, originalContent, TestContext.Current.CancellationToken);
            }
            else if (File.Exists(assetPath))
            {
                File.Delete(assetPath);
            }

            HelpAssetMutationLock.Release();
        }
    }

    /// <summary>
    /// Verifies that requesting the search index for a language whose pre-built <c>search-index.json</c>
    /// file is missing from disk returns a 404 (for both supported languages), rather than throwing an
    /// unhandled exception or serving stale/empty content.
    /// </summary>
    /// <param name="language">The help UI language code whose search index file is removed for the test.</param>
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    public async Task HelpSearchIndexHttpRequest_IsNotFoundWhenStaticIndexIsMissing(string language)
    {
        using var factory = new TestWebApplicationFactory();
        var assetPath = GetWebHelpPath(factory, language, "search-index.json");
        var backupPath = $"{assetPath}.{Guid.NewGuid():N}.bak";

        await HelpAssetMutationLock.WaitAsync(TestContext.Current.CancellationToken);
        try
        {
            File.Move(assetPath, backupPath);

            using var client = factory.CreateClient();

            using var response = await client.GetAsync($"/api/help/search-index/{language}.json", TestContext.Current.CancellationToken);

            Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
            Assert.True(response.Headers.TryGetValues("Content-Security-Policy", out var values));
            Assert.Contains(values, value => value.Contains("default-src 'self'", StringComparison.Ordinal));
        }
        finally
        {
            if (File.Exists(backupPath))
            {
                File.Move(backupPath, assetPath, overwrite: true);
            }

            HelpAssetMutationLock.Release();
        }
    }

    [GeneratedRegex("<script\\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex InlineScriptRegex();

    private static string GetWebHelpPath(TestWebApplicationFactory factory, params string[] segments)
    {
        return Path.GetFullPath(Path.Combine(
            new[]
            {
                factory.HelpWebRootPath,
                "help"
            }.Concat(segments).ToArray()));
    }

    private static string ComputeSha256(string path)
    {
        return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    }
}
