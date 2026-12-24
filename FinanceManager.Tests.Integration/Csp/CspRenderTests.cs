using System.Net;
using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Integration coverage tying the rendered interactive application shell to the exact CSP header bytes of
/// the same response, including nonce rotation, cache prevention, and production exception reexecution.
/// </summary>
public sealed class CspRenderTests : IClassFixture<TestWebApplicationFactory>
{
    private const string ProductionJwtKey = "test-signing-key-with-sufficient-length-1234567890";

    private readonly TestWebApplicationFactory _factory;

    /// <summary>Initializes the render tests with the shared development test host.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public CspRenderTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>Normal interactive HTML carries exactly one CSP header.</summary>
    [Fact]
    public async Task LoginHtml_HasExactlyOneCspHeader()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/login", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
    }

    /// <summary>The sole rendered importmap nonce is character-identical to the sole CSP nonce source.</summary>
    [Fact]
    public async Task LoginHtml_ImportMapNonceMatchesResponseHeaderExactly()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/login", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        var csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        var headerNonce = CspTestHelpers.GetScriptNonce(csp);
        var htmlNonce = Assert.Single(CspTestHelpers.GetImportMapNonces(html));
        Assert.NotEmpty(htmlNonce);
        Assert.Equal(headerNonce, htmlNonce);
    }

    /// <summary>Consecutive HTML responses rotate their nonce while each response remains internally coherent.</summary>
    [Fact]
    public async Task ConsecutiveResponses_HaveDistinctNonces()
    {
        using var client = _factory.CreateClient();

        using var firstResponse = await client.GetAsync("/login", TestContext.Current.CancellationToken);
        using var secondResponse = await client.GetAsync("/login", TestContext.Current.CancellationToken);
        var firstHtml = await firstResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var secondHtml = await secondResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        var firstHeaderNonce = CspTestHelpers.GetScriptNonce(Assert.Single(firstResponse.Headers.GetValues("Content-Security-Policy")));
        var secondHeaderNonce = CspTestHelpers.GetScriptNonce(Assert.Single(secondResponse.Headers.GetValues("Content-Security-Policy")));
        Assert.NotEqual(firstHeaderNonce, secondHeaderNonce);
        Assert.Equal(firstHeaderNonce, Assert.Single(CspTestHelpers.GetImportMapNonces(firstHtml)));
        Assert.Equal(secondHeaderNonce, Assert.Single(CspTestHelpers.GetImportMapNonces(secondHtml)));
    }

    /// <summary>Nonce-bearing HTML responses remain uncacheable in development and production host configurations.</summary>
    [Fact]
    public async Task HtmlResponses_KeepNoStoreNoCacheHeaders()
    {
        using var developmentClient = _factory.CreateClient();
        using (var developmentResponse = await developmentClient.GetAsync("/login", TestContext.Current.CancellationToken))
        {
            AssertHtmlCachePrevention(developmentResponse);
        }

        using var productionFactory = CreateProductionFactory(enableProbe: false);
        using var productionClient = productionFactory.CreateClient();
        productionClient.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        using (var productionResponse = await productionClient.GetAsync("/login", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, productionResponse.StatusCode);
            AssertHtmlCachePrevention(productionResponse);
        }
    }

    /// <summary>
    /// HTML outside the Blazor shell (the anonymous <c>/.well-known/security.html</c> endpoint) carries a
    /// nonce-bearing CSP without any Antiforgery involvement; the security headers middleware itself must
    /// enforce the cache invariant there.
    /// </summary>
    [Fact]
    public async Task SecurityTxtHtml_OutsideBlazorShell_KeepsNoStoreNoCacheHeaders()
    {
        using var client = _factory.CreateClient();
        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<FinanceManager.Application.Security.ISecurityTxtSettingsService>();
            await service.UpdateAsync(new FinanceManager.Shared.Dtos.Admin.SecurityTxtSettingsUpdateRequest(
                "mailto:security@example.com",
                DateTimeOffset.UtcNow.AddDays(30),
                null,
                null,
                null,
                null,
                null,
                "https://example.com/.well-known/security.txt"), TestContext.Current.CancellationToken);
        }

        using var response = await client.GetAsync("/.well-known/security.html", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("text/html", response.Content.Headers.ContentType?.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Matches(@"script-src 'self' 'nonce-[A-Za-z0-9+/]+={0,2}'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
        AssertHtmlCachePrevention(response);
    }

    /// <summary>
    /// The cache invariant is deliberately scoped by content type: non-HTML responses (JSON APIs) keep
    /// their own caching behavior and must not gain a blanket no-store header.
    /// </summary>
    [Fact]
    public async Task NonHtmlResponses_AreNotForcedUncacheable()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/users/exists", TestContext.Current.CancellationToken);

        Assert.StartsWith("application/json", response.Content.Headers.ContentType?.ToString(), StringComparison.OrdinalIgnoreCase);
        if (response.Headers.TryGetValues("Cache-Control", out var values))
        {
            Assert.DoesNotContain("no-store", string.Join(",", values), StringComparison.OrdinalIgnoreCase);
        }

        Assert.False(response.Headers.Contains("Pragma"));
    }

    /// <summary>Production exception reexecution reuses the original request nonce in diagnostic header, CSP, and HTML.</summary>
    [Fact]
    public async Task ErrorReexecution_ReusesOriginalNonceAndEmitsSingleCspHeader()
    {
        using var factory = CreateProductionFactory(enableProbe: true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");

        using var response = await client.GetAsync(CspReexecutionProbeMiddleware.ProbePath, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Error", html, StringComparison.OrdinalIgnoreCase);
        var csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        var headerNonce = CspTestHelpers.GetScriptNonce(csp);
        var originalNonce = Assert.Single(response.Headers.GetValues(CspReexecutionProbeMiddleware.OriginalNonceHeaderName));
        var htmlNonce = Assert.Single(CspTestHelpers.GetImportMapNonces(html));
        Assert.Equal(originalNonce, headerNonce);
        Assert.Equal(originalNonce, htmlNonce);
        AssertHtmlCachePrevention(response);
    }

    /// <summary>
    /// An exception thrown on a help-surface route is reexecuted as <c>/Error</c>; the reexecuted response
    /// must keep the nonce-bearing global CSP coherent with the rendered importmap instead of falling back
    /// to the nonce-free help CSP of the original request path.
    /// </summary>
    [Fact]
    public async Task ErrorReexecution_FromHelpPath_KeepsGlobalNonceCoherentCsp()
    {
        using var factory = CreateProductionFactory(enableProbe: true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");

        using var response = await client.GetAsync(CspReexecutionProbeMiddleware.HelpProbePath, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Error", html, StringComparison.OrdinalIgnoreCase);
        var csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.NotEqual(FinanceManager.Web.Services.Help.HelpSecurityPolicy.ContentSecurityPolicy, csp);
        var headerNonce = CspTestHelpers.GetScriptNonce(csp);
        var originalNonce = Assert.Single(response.Headers.GetValues(CspReexecutionProbeMiddleware.OriginalNonceHeaderName));
        var htmlNonce = Assert.Single(CspTestHelpers.GetImportMapNonces(html));
        Assert.Equal(originalNonce, headerNonce);
        Assert.Equal(originalNonce, htmlNonce);
        AssertHtmlCachePrevention(response);
    }

    private static TestWebApplicationFactory CreateProductionFactory(bool enableProbe)
    {
        var factory = new TestWebApplicationFactory();
        factory.HostEnvironment = "Production";
        factory.ConfigurationOverrides["Jwt:Key"] = ProductionJwtKey;
        factory.ConfigurationOverrides["https_port"] = "443";
        factory.ConfigurationOverrides["ReverseProxy:KnownProxies"] = "127.0.0.1;::1";
        factory.ConfigurationOverrides["ReverseProxy:KnownNetworks"] = "127.0.0.0/8;::1/128";
        if (enableProbe)
        {
            factory.ConfigurationOverrides["Testing:CspReexecutionProbeEnabled"] = "true";
        }

        return factory;
    }

    private static void AssertHtmlCachePrevention(HttpResponseMessage response)
    {
        var cacheControl = string.Join(",", response.Headers.GetValues("Cache-Control"));
        Assert.Contains("no-store", cacheControl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no-cache", cacheControl, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("no-cache", Assert.Single(response.Headers.GetValues("Pragma")));
    }
}
