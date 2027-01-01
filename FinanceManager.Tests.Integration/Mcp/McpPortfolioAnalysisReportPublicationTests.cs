using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Mcp;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Integration.Mcp;

/// <summary>
/// Activation acceptance of the step-9 published read-only contract <c>fm_portfolio_analysis_report</c>
/// (issue #742, owner approval 2027-01-01) over the true productive <c>/mcp</c> surface: discoverable in
/// <c>tools/list</c>, callable through real <c>tools/call</c> JSON-RPC round-trips with the documented
/// full/sectioned report, <c>forceRefresh</c> cache provenance, numerically identical to the REST result
/// of the same data state, and fail-closed for accesses without the unfiltered full visibility
/// (<c>Err_Mcp_ScopeDenied</c> / <c>Err_Mcp_ReportVisibilityRestricted</c>) or invalid arguments
/// (<c>Err_Mcp_InvalidArguments</c>).
/// </summary>
public sealed class McpPortfolioAnalysisReportPublicationTests : McpIntegrationTestBase
{
    /// <summary>Initializes the suite with MCP enabled.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public McpPortfolioAnalysisReportPublicationTests(TestWebApplicationFactory factory) : base(factory)
    {
    }

    private async Task<string> RegisterAndSeedDepotAsync(FinanceManager.Shared.ApiClient api, string prefix)
    {
        var username = $"{prefix}_{Guid.NewGuid():N}"[..30];
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null), TestContext.Current.CancellationToken);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.UserName == username, TestContext.Current.CancellationToken);
        var bankContact = new Contact(user.Id, "Test Bank", ContactType.Bank, null);
        db.Contacts.Add(bankContact);
        var account = new Account(user.Id, AccountType.Giro, "Depot Cash", null, bankContact.Id);
        db.Accounts.Add(account);

        // Fixed past dates (calendar-invariant): one EUR buy of 10 shares for 1000 and a later
        // stored close of 120 — the position is unambiguously worth 1200 at any later valuation day.
        var security = new Security(user.Id, "Test ETF", "ISIN-T41ACTIVATION", null, "ETF", "EUR", null);
        db.Securities.Add(security);
        db.Postings.Add(new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            new DateTime(2025, 6, 16), -1000m, null, null, null, SecurityPostingSubType.Buy, 10m));
        db.SecurityPrices.Add(new SecurityPrice(security.Id, new DateTime(2025, 12, 20), 120m));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return username;
    }

    private async Task<string> CreateScopedAccessTokenAsync(HttpClient client, string username, params McpAccessScopeDto[] scopes)
    {
        var jwt = TestJwtTokens.Create(_factory.Services, JwtKey, username: username);
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/mcp-accesses")
        {
            Content = JsonContent.Create(new McpAccessCreateRequest(
                Name: $"it-{Guid.NewGuid():N}"[..20],
                Description: null,
                Level: 4, // Individuell — the scope tuples are persisted as configured
                ApprovalMode: 0,
                ExpiresUtc: null,
                AllowedIpRanges: null,
                Scopes: scopes))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<McpAccessCreatedDto>(TestContext.Current.CancellationToken);
        Assert.NotNull(created);
        return created!.PlainTextToken;
    }

    private static McpAccessScopeDto Scope(short dataType, short right, string? accountTypesCsv = null, string? securityCategoryIdsCsv = null)
        => new(Guid.Empty, dataType, right, accountTypesCsv, null, securityCategoryIdsCsv, null, null);

    private static async Task<JsonDocument> CallRawAsync(HttpClient client, object arguments, int id)
    {
        var response = await client.PostAsJsonAsync("/mcp", new
        {
            jsonrpc = "2.0",
            id,
            method = "tools/call",
            @params = new { name = "fm_portfolio_analysis_report", arguments }
        }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(doc);
        return doc;
    }

    /// <summary>
    /// After the step-9 activation the contract is discoverable in <c>tools/list</c> with its input
    /// schema, and the parameterless <c>tools/call</c> of a level-Analyse access answers the full
    /// report contract: metadata, all six sections in canonical order, no risk object, EUR-suffixed
    /// monetary fields and user-controlled names wrapped in <c>untrusted_data</c>.
    /// </summary>
    [Fact]
    public async Task PortfolioAnalysisReport_IsListedAndCallable_AfterActivation()
    {
        var api = CreateApiClient();
        var username = await RegisterAndSeedDepotAsync(api, "mcp_t41_list");

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 0 /* Analyse */, approvalMode: 0);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        var list = await client.PostAsJsonAsync("/mcp", new { jsonrpc = "2.0", id = 1, method = "tools/list" }, cancellationToken: TestContext.Current.CancellationToken);
        using var listDoc = await list.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(listDoc);
        var tool = listDoc.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray()
            .Single(t => t.GetProperty("name").GetString() == "fm_portfolio_analysis_report");
        var schemaProps = tool.GetProperty("inputSchema").GetProperty("properties");
        Assert.True(schemaProps.TryGetProperty("sections", out _));
        Assert.True(schemaProps.TryGetProperty("forceRefresh", out _));
        Assert.DoesNotContain("not registered", tool.GetProperty("description").GetString(), StringComparison.OrdinalIgnoreCase);

        var result = await CallToolAsync(client, "fm_portfolio_analysis_report", new { }, id: 2);
        var report = result.GetProperty("structuredContent");

        Assert.Equal(1, report.GetProperty("contractVersion").GetInt32());
        Assert.Equal("EUR", report.GetProperty("reportingCurrency").GetString());
        Assert.True(report.TryGetProperty("valuationDate", out _));
        Assert.True(report.TryGetProperty("generatedUtc", out _));
        Assert.True(report.TryGetProperty("cacheValidUntilUtc", out _));
        Assert.True(report.TryGetProperty("cacheHit", out _));
        Assert.False(report.GetProperty("refreshForced").GetBoolean());
        Assert.False(report.TryGetProperty("risk", out _));

        var sections = report.GetProperty("sections").EnumerateArray().Select(s => s.GetString()!).ToList();
        Assert.Equal(
            new[] { "structure", "performance", "cashflow", "depotDevelopment", "fxQuality", "dataQuality" },
            sections);
        foreach (var section in sections)
        {
            Assert.True(report.TryGetProperty(section, out _), $"section '{section}' missing: {report.GetRawText()[..Math.Min(2000, report.GetRawText().Length)]}");
        }

        // EUR position of the seeded depot: 10 shares x close 120 = 1200 market value.
        var structure = report.GetProperty("structure");
        Assert.Equal(1200m, structure.GetProperty("totalMarketValueEur").GetDecimal());
        var position = structure.GetProperty("allPositions").EnumerateArray().Single();
        Assert.Equal(1200m, position.GetProperty("marketValueEur").GetDecimal());
        Assert.Equal("Test ETF", position.GetProperty("securityName").GetProperty("untrusted_data").GetString());
        Assert.False(position.TryGetProperty("securityName", out var nameProbe) && nameProbe.ValueKind == JsonValueKind.String);
    }

    /// <summary>
    /// A <c>sections</c>-restricted call emits only the requested section content in the canonical
    /// ordering plus the always-on metadata; a follow-up <c>forceRefresh: true</c> call recomputes
    /// through the shared cache path and reports the provenance (<c>cacheHit: false</c>,
    /// <c>refreshForced: true</c>) without changing business values.
    /// </summary>
    [Fact]
    public async Task PortfolioAnalysisReport_SectionsAndForceRefresh_FollowTheContract()
    {
        var api = CreateApiClient();
        var username = await RegisterAndSeedDepotAsync(api, "mcp_t41_sect");

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 0 /* Analyse */, approvalMode: 0);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        var sectioned = await CallToolAsync(client, "fm_portfolio_analysis_report", new { sections = new[] { "fxQuality" } }, id: 1);
        var sectionReport = sectioned.GetProperty("structuredContent");
        Assert.Equal("fxQuality", Assert.Single(sectionReport.GetProperty("sections").EnumerateArray()).GetString());
        Assert.True(sectionReport.TryGetProperty("fxQuality", out _));
        Assert.False(sectionReport.TryGetProperty("structure", out _));
        Assert.False(sectionReport.TryGetProperty("performance", out _));
        Assert.True(sectionReport.TryGetProperty("contractVersion", out _), "metadata must always be present");

        var refreshed = await CallToolAsync(client, "fm_portfolio_analysis_report", new { forceRefresh = true }, id: 2);
        var refreshedReport = refreshed.GetProperty("structuredContent");
        Assert.False(refreshedReport.GetProperty("cacheHit").GetBoolean());
        Assert.True(refreshedReport.GetProperty("refreshForced").GetBoolean());
        Assert.Equal(1200m, refreshedReport.GetProperty("structure").GetProperty("totalMarketValueEur").GetDecimal());
    }

    /// <summary>
    /// The wire result of the MCP contract is numerically identical to the REST result of
    /// <c>GET /api/portfolio/analysis-report</c> at the same data state — the activation must not
    /// introduce a divergent calculation or serialization of the shared path.
    /// </summary>
    [Fact]
    public async Task PortfolioAnalysisReport_MatchesRestResult_Numerically()
    {
        var api = CreateApiClient();
        var username = await RegisterAndSeedDepotAsync(api, "mcp_t41_num");

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 0 /* Analyse */, approvalMode: 0);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        var mcpResult = await CallToolAsync(client, "fm_portfolio_analysis_report", new { }, id: 1);
        var mcp = mcpResult.GetProperty("structuredContent");

        // REST reading of the same user over the JWT-authorized API (same shared cache path).
        using var restClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var jwt = TestJwtTokens.Create(_factory.Services, JwtKey, username: username);
        restClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        using var rest = await restClient.GetFromJsonAsync<JsonDocument>("api/portfolio/analysis-report", TestContext.Current.CancellationToken);
        Assert.NotNull(rest);

        var restStructure = rest!.RootElement.GetProperty("structure");
        var mcpStructure = mcp.GetProperty("structure");
        Assert.Equal(restStructure.GetProperty("totalMarketValue").GetDecimal(), mcpStructure.GetProperty("totalMarketValueEur").GetDecimal());
        Assert.Equal(restStructure.GetProperty("investedCapital").GetDecimal(), mcpStructure.GetProperty("investedCapitalEur").GetDecimal());
        Assert.Equal(restStructure.GetProperty("unrealizedGainLoss").GetDecimal(), mcpStructure.GetProperty("unrealizedGainLossEur").GetDecimal());

        var restPosition = restStructure.GetProperty("allPositions").EnumerateArray().Single();
        var mcpPosition = mcpStructure.GetProperty("allPositions").EnumerateArray().Single();
        Assert.Equal(restPosition.GetProperty("securityId").GetGuid(), mcpPosition.GetProperty("securityId").GetGuid());
        Assert.Equal(restPosition.GetProperty("marketValue").GetDecimal(), mcpPosition.GetProperty("marketValueEur").GetDecimal());
        Assert.Equal(restPosition.GetProperty("unrealizedGainLoss").GetDecimal(), mcpPosition.GetProperty("unrealizedGainLossEur").GetDecimal());

        var restPerf = rest.RootElement.GetProperty("performance");
        var mcpPerf = mcp.GetProperty("performance");
        Assert.Equal(restPerf.GetProperty("timeWeightedReturn").GetRawText(), mcpPerf.GetProperty("timeWeightedReturn").GetRawText());
        Assert.Equal(restPerf.GetProperty("ytdReturn").GetRawText(), mcpPerf.GetProperty("ytdReturn").GetRawText());

        var restCashflow = rest.RootElement.GetProperty("cashflow");
        var mcpCashflow = mcp.GetProperty("cashflow");
        Assert.Equal(restCashflow.GetProperty("netDepositsCurrentYear").GetDecimal(), mcpCashflow.GetProperty("netDepositsCurrentYearEur").GetDecimal());
        Assert.Equal(restCashflow.GetProperty("netDividendsCurrentYear").GetDecimal(), mcpCashflow.GetProperty("netDividendsCurrentYearEur").GetDecimal());

        // FIFO lots of the shared path: identical quantity/cost values in both wire formats.
        var restLot = restStructure.GetProperty("investedCapitalBreakdown").EnumerateArray().Single()
            .GetProperty("lots").EnumerateArray().Single();
        var mcpLot = mcpStructure.GetProperty("investedCapitalBreakdown").EnumerateArray().Single()
            .GetProperty("lots").EnumerateArray().Single();
        Assert.Equal(restLot.GetProperty("quantity").GetDecimal(), mcpLot.GetProperty("quantity").GetDecimal());
        Assert.Equal(restLot.GetProperty("costPerUnit").GetDecimal(), mcpLot.GetProperty("costPerUnitEur").GetDecimal());
        Assert.Equal(restLot.GetProperty("totalCost").GetDecimal(), mcpLot.GetProperty("totalCostEur").GetDecimal());
    }

    /// <summary>
    /// An individual access without the (Reports, Lesen) tuple is denied by the dispatcher with the
    /// classified <c>Err_Mcp_ScopeDenied</c> JSON-RPC error — no report content leaks.
    /// </summary>
    [Fact]
    public async Task PortfolioAnalysisReport_WithoutReportsScope_FailsWithScopeDenied()
    {
        var api = CreateApiClient();
        var username = await RegisterAndSeedDepotAsync(api, "mcp_t41_deny");

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        // Only (Accounts, Lesen) — the required (Reports, Lesen) is missing entirely.
        var pat = await CreateScopedAccessTokenAsync(client, username, Scope((short)Domain.Mcp.McpDataType.Accounts, (short)Domain.Mcp.McpRightKind.Read));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        using var doc = await CallRawAsync(client, new { }, id: 1);
        var raw = doc.RootElement.GetRawText();
        Assert.True(doc.RootElement.TryGetProperty("error", out var error), $"expected JSON-RPC error, got {raw}");
        Assert.Equal("Err_Mcp_ScopeDenied", error.GetProperty("data").GetProperty("code").GetString());
    }

    /// <summary>
    /// An access whose only Securities read scope rows are record-filtered fails closed with the
    /// classified tool error of the full-visibility matrix (<c>isError: true</c>, no partial report) —
    /// the OR-semantics escape (an additional unfiltered row) is not granted here.
    /// </summary>
    [Fact]
    public async Task PortfolioAnalysisReport_WithOnlyFilteredSourceScope_FailsVisibilityRestricted()
    {
        var api = CreateApiClient();
        var username = await RegisterAndSeedDepotAsync(api, "mcp_t41_vis");

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateScopedAccessTokenAsync(client, username,
            Scope((short)Domain.Mcp.McpDataType.Reports, (short)Domain.Mcp.McpRightKind.Read),
            Scope((short)Domain.Mcp.McpDataType.Securities, (short)Domain.Mcp.McpRightKind.Read, securityCategoryIdsCsv: Guid.NewGuid().ToString()));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        using var doc = await CallRawAsync(client, new { }, id: 1);
        var raw = doc.RootElement.GetRawText();
        Assert.False(doc.RootElement.TryGetProperty("error", out _), $"unexpected JSON-RPC error: {raw}");
        var result = doc.RootElement.GetProperty("result");
        Assert.True(result.GetProperty("isError").GetBoolean(), $"expected isError tool result, got {raw}");
        Assert.Contains("full visibility", result.GetProperty("content")[0].GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.False(result.TryGetProperty("structuredContent", out _), "no partial report may leak");
    }

    /// <summary>
    /// Invalid arguments fail with the classified tool error over the real wire: an empty sections
    /// array and an unknown top-level argument are rejected as <c>isError</c> results.
    /// </summary>
    [Fact]
    public async Task PortfolioAnalysisReport_WithInvalidArguments_FailsClassified()
    {
        var api = CreateApiClient();
        var username = await RegisterAndSeedDepotAsync(api, "mcp_t41_args");

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pat = await CreateAccessTokenAsync(client, username, level: 0 /* Analyse */, approvalMode: 0);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        foreach (var args in new object[]
        {
            new { sections = Array.Empty<string>() },
            new { unknownArgument = true }
        })
        {
            using var doc = await CallRawAsync(client, args, id: 1);
            var raw = doc.RootElement.GetRawText();
            Assert.False(doc.RootElement.TryGetProperty("error", out _), $"unexpected JSON-RPC error: {raw}");
            Assert.True(doc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean(), $"expected isError for {args}: {raw}");
        }
    }
}
