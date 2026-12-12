using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Integration tests for the deliberate public authorization decision of the <c>api/help</c> endpoints:
/// the markdown, legacy-HTML and search-index endpoints are explicitly anonymous and serve existing,
/// integrity-checked content with 200 - both for anonymous and for authenticated callers.
/// </summary>
public sealed class HelpEndpointAuthorizationIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private const string JwtKey = "PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64";

    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpEndpointAuthorizationIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The shared web application factory.</param>
    public HelpEndpointAuthorizationIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Representative anonymous calls against the markdown and search-index help endpoints return 200
    /// for existing content - the public availability of static help is a deliberate decision.
    /// </summary>
    /// <param name="path">The help API endpoint path under test.</param>
    [Theory]
    [InlineData("/api/help/markdown/de/konten-und-buchungen")]
    [InlineData("/api/help/search-index/de.json")]
    public async Task HelpApi_Anonymous_ReturnsSuccess(string path)
    {
        using var client = CreateAnonymousClient(_factory);

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>
    /// The legacy HTML help endpoint also serves existing, integrity-checked content anonymously:
    /// a seeded <c>f001.html</c> plus its manifest entry is returned with 200 without any authentication.
    /// </summary>
    [Fact]
    public async Task HelpApi_LegacyHtml_Anonymous_ReturnsSuccess()
    {
        using var factory = new TestWebApplicationFactory();
        await SeedLegacyHtmlAssetAsync(factory);

        using var client = CreateAnonymousClient(factory);

        using var response = await client.GetAsync("/api/help/de/f001.html", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>
    /// The same help endpoints stay reachable with a valid bearer token - public endpoints must not
    /// break for authenticated callers.
    /// </summary>
    /// <param name="path">The help API endpoint path under test.</param>
    [Theory]
    [InlineData("/api/help/markdown/de/konten-und-buchungen")]
    [InlineData("/api/help/search-index/de.json")]
    public async Task HelpApi_Authenticated_ReturnsSuccess(string path)
    {
        var token = TestJwtTokens.Create(_factory.Services, JwtKey);
        using var client = CreateAnonymousClient(_factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>
    /// The legacy HTML help endpoint also serves existing, integrity-checked content to authenticated
    /// callers: public help endpoints must not break when a valid bearer token is present.
    /// </summary>
    [Fact]
    public async Task HelpApi_LegacyHtml_Authenticated_ReturnsSuccess()
    {
        using var factory = new TestWebApplicationFactory();
        await SeedLegacyHtmlAssetAsync(factory);
        using var client = CreateAnonymousClient(factory);
        var token = TestJwtTokens.Create(factory.Services, JwtKey);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.GetAsync("/api/help/de/f001.html", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task SeedLegacyHtmlAssetAsync(TestWebApplicationFactory factory)
    {
        var htmlPath = Path.Combine(factory.HelpWebRootPath, "help", "de", "f001.html");
        Directory.CreateDirectory(Path.GetDirectoryName(htmlPath)!);
        await File.WriteAllTextAsync(htmlPath, "<h1>Legacy</h1>", TestContext.Current.CancellationToken);
        var hash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(htmlPath, TestContext.Current.CancellationToken)));
        var manifestPath = Path.Combine(factory.HelpWebRootPath, "help", "help-assets.sha256");
        await File.AppendAllTextAsync(manifestPath, $"{Environment.NewLine}wwwroot/help/de/f001.html|{hash}", TestContext.Current.CancellationToken);
    }

    private static HttpClient CreateAnonymousClient(TestWebApplicationFactory factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });
    }
}
