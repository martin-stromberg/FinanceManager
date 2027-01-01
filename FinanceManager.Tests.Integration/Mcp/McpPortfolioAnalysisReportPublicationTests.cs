using FinanceManager.Shared.Dtos.Mcp;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Integration.Mcp;

/// <summary>
/// Publication guard of the prepared step-8 contract: <c>fm_portfolio_analysis_report</c> must not
/// become visible or callable through the productive MCP endpoint before the explicit activation step.
/// </summary>
public sealed class McpPortfolioAnalysisReportPublicationTests : IClassFixture<TestWebApplicationFactory>
{
    private const string JwtKey = "PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64";

    private readonly TestWebApplicationFactory _factory;

    /// <summary>Initializes the suite with MCP enabled.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public McpPortfolioAnalysisReportPublicationTests(TestWebApplicationFactory factory)
    {
        factory.ConfigurationOverrides["Mcp:Enabled"] = "true";
        _factory = factory;
    }

    /// <summary>Verifies that the prepared contract is absent from tools/list and rejected as unknown on tools/call.</summary>
    [Fact]
    public async Task PortfolioAnalysisReport_IsNotListedOrCallable_BeforeActivation()
    {
        using var client = _factory.CreateClient();
        var pat = await CreateAccessTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var list = await client.PostAsJsonAsync("/mcp", new { jsonrpc = "2.0", id = 1, method = "tools/list" }, cancellationToken: TestContext.Current.CancellationToken);
        var listDoc = await list.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        var names = listDoc.GetProperty("result").GetProperty("tools").EnumerateArray()
            .Select(t => t.GetProperty("name").GetString())
            .ToList();
        Assert.DoesNotContain("fm_portfolio_analysis_report", names);

        var call = await client.PostAsJsonAsync("/mcp", new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/call",
            @params = new { name = "fm_portfolio_analysis_report", arguments = new { } }
        }, cancellationToken: TestContext.Current.CancellationToken);
        var callDoc = await call.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);

        var raw = callDoc.GetRawText();
        Assert.True(callDoc.TryGetProperty("error", out var error), $"expected error, got {raw}");
        Assert.True(error.TryGetProperty("data", out var data), $"expected error data, got {raw}");
        Assert.Equal("Err_Mcp_UnknownTool", data.GetProperty("code").GetString());
    }

    private async Task<string> CreateAccessTokenAsync(HttpClient client)
    {
        var jwt = TestJwtTokens.Create(_factory.Services, JwtKey, includeAdminRole: true);
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/mcp-accesses")
        {
            Content = JsonContent.Create(new McpAccessCreateRequest(
                Name: $"it-{Guid.NewGuid():N}"[..20],
                Description: null,
                Level: 0,
                ApprovalMode: 0,
                ExpiresUtc: null,
                AllowedIpRanges: null,
                Scopes: null))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<McpAccessCreatedDto>();
        Assert.NotNull(created);
        return created!.PlainTextToken;
    }
}
