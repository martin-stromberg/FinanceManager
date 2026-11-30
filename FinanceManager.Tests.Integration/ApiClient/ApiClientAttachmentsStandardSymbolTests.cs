using FinanceManager.Shared;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// Integration tests for the standard-symbol catalog short-circuit of
/// <c>GET /api/attachments/{id}/download</c>: catalog ids resolve to the static, cross-user SVG
/// assets under <c>wwwroot/icons/symbols/</c> before any attachment record, authentication or
/// token logic — so the shared render path works for catalog symbols and anonymous callers alike.
/// </summary>
public sealed class ApiClientAttachmentsStandardSymbolTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientAttachmentsStandardSymbolTests"/> class.
    /// </summary>
    /// <param name="factory">The factory.</param>
    public ApiClientAttachmentsStandardSymbolTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Every catalog entry must resolve anonymously to its static SVG asset: HTTP 200 with an
    /// <c>image/svg+xml</c> content type and a body containing the SVG markup. This is the single
    /// documented global data pool — no attachment record, user context or download token exists.
    /// </summary>
    [Fact]
    public async Task Download_EveryCatalogSymbol_Anonymous_ReturnsSvg()
    {
        using var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        foreach (var entry in StandardSymbolCatalog.Entries)
        {
            var response = await http.GetAsync($"/api/attachments/{entry.Id}/download", TestContext.Current.CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.OK, $"catalog symbol '{entry.Key}' must resolve");
            response.Content.Headers.ContentType!.MediaType.Should().Be("image/svg+xml");
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            body.Should().Contain("<svg");
        }
    }

    /// <summary>
    /// An id that is neither a catalog entry nor an existing attachment answers 404 for anonymous
    /// callers (no token) — the catalog short-circuit must not turn the endpoint into an open
    /// file oracle.
    /// </summary>
    [Fact]
    public async Task Download_UnknownId_Anonymous_Returns404()
    {
        using var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await http.GetAsync($"/api/attachments/{Guid.NewGuid()}/download", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
