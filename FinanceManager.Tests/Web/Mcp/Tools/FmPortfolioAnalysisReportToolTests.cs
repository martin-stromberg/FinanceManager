using FinanceManager.Application.Mcp;
using FinanceManager.Application.Portfolio;
using FinanceManager.Domain.Mcp;
using FinanceManager.Shared.Dtos.Portfolio;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Tests.Mcp;
using FinanceManager.Web.Mcp.Tools;
using Moq;
using System.Text.Json;

namespace FinanceManager.Tests.Web.Mcp.Tools;

/// <summary>
/// Direct contract tests of the <c>fm_portfolio_analysis_report</c> handler and JSON
/// projection — the same adapter logic the productive dispatch uses since the step-9 activation.
/// </summary>
public sealed class FmPortfolioAnalysisReportToolTests : McpToolTestBase
{
    private static readonly Guid SecurityId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    /// <summary>Verifies the final descriptor metadata: read-only security class and exactly the (Reports, Lesen) scope tuple.</summary>
    [Fact]
    public void Descriptor_DeclaresReadOnlyReportsScope()
    {
        var descriptor = new FmPortfolioAnalysisReportDescriptor();

        Assert.Equal(FmPortfolioAnalysisReportDescriptor.ToolName, descriptor.Name);
        Assert.Equal(McpToolSecurityClass.Lesend, descriptor.SecurityClass);
        var scope = Assert.Single(descriptor.RequiredScopes);
        Assert.Equal(McpDataType.Reports, scope.DataType);
        Assert.Equal(McpRightKind.Read, scope.Right);
        // Since the step-9 activation the descriptor follows the pre-release catalog convention:
        // no override — the active registry version (katalog-v1) applies like for every other tool.
        Assert.Equal("katalog-v1", descriptor.SinceVersion);
    }

    /// <summary>Verifies the parameterless full contract, including FX metadata, untrusted text wrappers and complete FIFO lots, without a risk object.</summary>
    [Fact]
    public async Task Invoke_Parameterless_ReturnsFullProjectedReportWithoutRisk()
    {
        var owner = Guid.NewGuid();
        var report = CreateReport();
        var result = await InvokeAsync(owner, report, "{}", cacheHit: true);

        using var doc = Serialize(result);
        var root = doc.RootElement;
        Assert.False(root.TryGetProperty("risk", out _));
        Assert.Equal(1, root.GetProperty("contractVersion").GetInt32());
        Assert.Equal("EUR", root.GetProperty("reportingCurrency").GetString());
        Assert.Equal("2027-01-15", root.GetProperty("valuationDate").GetString());
        Assert.True(root.GetProperty("cacheHit").GetBoolean());
        Assert.False(root.GetProperty("refreshForced").GetBoolean());
        Assert.Equal(6, root.GetProperty("sections").GetArrayLength());

        var structure = root.GetProperty("structure");
        Assert.Equal(1000m, structure.GetProperty("totalMarketValueEur").GetDecimal());
        var position = structure.GetProperty("allPositions").EnumerateArray().Single();
        Assert.Equal(SecurityId, position.GetProperty("securityId").GetGuid());
        Assert.Equal("Security <script>alert(1)</script>", position.GetProperty("securityName").GetProperty("untrusted_data").GetString());
        Assert.Equal(1000m, position.GetProperty("marketValueEur").GetDecimal());

        var breakdown = structure.GetProperty("investedCapitalBreakdown").EnumerateArray().Single();
        var lots = breakdown.GetProperty("lots").EnumerateArray().ToList();
        Assert.Equal(2, lots.Count);
        Assert.Equal("2020-01-03", lots[0].GetProperty("purchaseDate").GetString());
        Assert.Equal(5m, lots[0].GetProperty("quantity").GetDecimal());
        Assert.Equal(100m, lots[0].GetProperty("costPerUnitEur").GetDecimal());
        Assert.Equal(500m, lots[0].GetProperty("totalCostEur").GetDecimal());

        var fxPosition = root.GetProperty("fxQuality").GetProperty("positions").EnumerateArray().Single();
        Assert.Equal("USD", fxPosition.GetProperty("priceCurrency").GetString());
        Assert.Equal(110m, fxPosition.GetProperty("price").GetDecimal());
        Assert.Equal("2026-12-20", fxPosition.GetProperty("priceAsOf").GetString());
        Assert.Equal(1100m, fxPosition.GetProperty("value").GetDecimal());
        Assert.Equal(1000m, fxPosition.GetProperty("valueEur").GetDecimal());
        Assert.Equal(1.1m, fxPosition.GetProperty("fxRate").GetDecimal());
        Assert.Equal("2020-12-31", fxPosition.GetProperty("fxAsOf").GetString());
        Assert.True(fxPosition.GetProperty("fxStale").GetBoolean());
        Assert.False(fxPosition.GetProperty("isExcluded").GetBoolean());

        Assert.Equal("Buy", root.GetProperty("dataQuality").GetProperty("eliminatedReversalPairs").EnumerateArray().Single().GetProperty("postingType").GetString());
    }

    /// <summary>Verifies that a section selection emits only the requested section while keeping report metadata.</summary>
    [Fact]
    public async Task Invoke_WithSections_EmitsOnlyRequestedSections()
    {
        var owner = Guid.NewGuid();
        var result = await InvokeAsync(owner, CreateReport(), "{\"sections\":[\"performance\",\"fxQuality\"]}");

        using var doc = Serialize(result);
        var root = doc.RootElement;
        Assert.True(root.TryGetProperty("generatedUtc", out _));
        Assert.True(root.TryGetProperty("performance", out _));
        Assert.True(root.TryGetProperty("fxQuality", out _));
        Assert.False(root.TryGetProperty("structure", out _));
        Assert.False(root.TryGetProperty("cashflow", out _));
        Assert.False(root.TryGetProperty("depotDevelopment", out _));
        Assert.False(root.TryGetProperty("dataQuality", out _));
        var emitted = root.GetProperty("sections").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Equal(new[] { "performance", "fxQuality" }, emitted);
    }

    /// <summary>Verifies that explicit null sections mean the full report.</summary>
    [Fact]
    public async Task Invoke_WithNullSections_ReturnsFullReport()
    {
        var owner = Guid.NewGuid();
        var result = await InvokeAsync(owner, CreateReport(), "{\"sections\":null}");

        using var doc = Serialize(result);
        Assert.Equal(6, doc.RootElement.GetProperty("sections").GetArrayLength());
        Assert.True(doc.RootElement.TryGetProperty("structure", out _));
        Assert.True(doc.RootElement.TryGetProperty("dataQuality", out _));
    }

    /// <summary>Verifies that forceRefresh is passed into the shared cache path and surfaced as provenance metadata.</summary>
    [Fact]
    public async Task Invoke_WithForceRefresh_UsesSharedDetailedCachePath()
    {
        var owner = Guid.NewGuid();
        var cache = new Mock<IPortfolioAnalysisReportCacheService>();
        cache.Setup(c => c.GetPortfolioReportDetailedAsync(owner, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PortfolioAnalysisReportCacheResult(CreateReport(), CacheHit: false, RefreshForced: true));
        var handler = CreateHandler(cache);

        var result = await handler.InvokeAsync(Args("{\"forceRefresh\":true}"), NewCallContext(NewAccessContext(owner).Object), TestContext.Current.CancellationToken);

        cache.Verify(c => c.GetPortfolioReportDetailedAsync(owner, true, It.IsAny<CancellationToken>()), Times.Once);
        using var doc = Serialize(result);
        Assert.False(doc.RootElement.GetProperty("cacheHit").GetBoolean());
        Assert.True(doc.RootElement.GetProperty("refreshForced").GetBoolean());
    }

    /// <summary>Verifies the documented rejection of invalid argument shapes and section values.</summary>
    /// <param name="json">Invalid argument JSON.</param>
    [Theory]
    [InlineData("{\"sections\":[]}")]
    [InlineData("{\"sections\":[\"positions\"]}")]
    [InlineData("{\"sections\":[\"structure\",\"structure\"]}")]
    [InlineData("{\"sections\":\"structure\"}")]
    [InlineData("{\"forceRefresh\":\"true\"}")]
    [InlineData("{\"unknown\":true}")]
    public async Task Invoke_WithInvalidArguments_ThrowsClassifiedError(string json)
    {
        var owner = Guid.NewGuid();
        var handler = CreateHandler(new Mock<IPortfolioAnalysisReportCacheService>());

        var ex = await Assert.ThrowsAsync<McpToolException>(() =>
            handler.InvokeAsync(Args(json), NewCallContext(NewAccessContext(owner).Object), TestContext.Current.CancellationToken));

        Assert.Equal("Err_Mcp_InvalidArguments", ex.Code);
    }

    /// <summary>Verifies that a reports-only individual access is not blocked by absent source scopes.</summary>
    [Fact]
    public async Task Invoke_WithUnfilteredReportsScopeOnly_IsAllowed()
    {
        var owner = Guid.NewGuid();
        var access = NewAccess(owner);
        var scopes = new[] { Scope(access, owner, McpDataType.Reports) };
        var result = await InvokeAsync(owner, CreateReport(), "{}", scopes: scopes);

        using var doc = Serialize(result);
        Assert.True(doc.RootElement.TryGetProperty("structure", out _));
    }

    /// <summary>Verifies fail-closed behavior when no unfiltered Reports read scope exists.</summary>
    [Fact]
    public async Task Invoke_WithoutUnfilteredReportsScope_FailsClosed()
    {
        var owner = Guid.NewGuid();
        var access = NewAccess(owner);
        var scopes = new[] { Scope(access, owner, McpDataType.Contacts) };

        var ex = await AssertVisibilityRestrictedAsync(owner, scopes);
        Assert.Equal("Err_Mcp_ReportVisibilityRestricted", ex.Code);
    }

    /// <summary>Verifies fail-closed behavior when the Reports scope itself carries a record filter.</summary>
    [Fact]
    public async Task Invoke_WithFilteredReportsScope_FailsClosed()
    {
        var owner = Guid.NewGuid();
        var access = NewAccess(owner);
        var scopes = new[]
        {
            Scope(access, owner, McpDataType.Reports, securityCategoryIdsCsv: Guid.NewGuid().ToString())
        };

        var ex = await AssertVisibilityRestrictedAsync(owner, scopes);
        Assert.Equal("Err_Mcp_ReportVisibilityRestricted", ex.Code);
    }

    /// <summary>Verifies fail-closed behavior when a source data type has only filtered read rows.</summary>
    [Fact]
    public async Task Invoke_WithOnlyFilteredSourceScope_FailsClosed()
    {
        var owner = Guid.NewGuid();
        var access = NewAccess(owner);
        var scopes = new[]
        {
            Scope(access, owner, McpDataType.Reports),
            Scope(access, owner, McpDataType.Securities, securityCategoryIdsCsv: Guid.NewGuid().ToString())
        };

        var ex = await AssertVisibilityRestrictedAsync(owner, scopes);
        Assert.Equal("Err_Mcp_ReportVisibilityRestricted", ex.Code);
    }

    /// <summary>Verifies that the OR semantics of scopes allow a source data type with an additional unfiltered row.</summary>
    [Fact]
    public async Task Invoke_WithFilteredAndUnfilteredSourceScope_IsAllowed()
    {
        var owner = Guid.NewGuid();
        var access = NewAccess(owner);
        var scopes = new[]
        {
            Scope(access, owner, McpDataType.Reports),
            Scope(access, owner, McpDataType.Securities, securityCategoryIdsCsv: Guid.NewGuid().ToString()),
            Scope(access, owner, McpDataType.Securities)
        };

        var result = await InvokeAsync(owner, CreateReport(), "{}", scopes: scopes);

        using var doc = Serialize(result);
        Assert.True(doc.RootElement.TryGetProperty("structure", out _));
    }

    /// <summary>Verifies the empty-depot/null semantics of the shared calculation path.</summary>
    [Fact]
    public async Task Invoke_WithEmptyDepot_KeepsDocumentedEmptyAndNullSemantics()
    {
        var owner = Guid.NewGuid();
        var empty = new PortfolioAnalysisReportDto(
            new PortfolioStructureDto(0m, 0m, 0m, [], [], [], [], [], []),
            new PortfolioPerformanceDto(null, null, [], []),
            new PortfolioCashflowDto(0m, 0m, 0m, null, 0m, 0m),
            new PortfolioRiskDto(null, null, null, null, null),
            new PortfolioDepotDevelopmentDto([]),
            new DateTime(2027, 1, 15, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 31, 23, 59, 59, DateTimeKind.Utc),
            new PortfolioDataQualityDto([], []),
            new PortfolioFxQualityDto(true, 0, [], []));

        var result = await InvokeAsync(owner, empty, "{}");

        using var doc = Serialize(result);
        var root = doc.RootElement;
        Assert.Equal(0m, root.GetProperty("structure").GetProperty("totalMarketValueEur").GetDecimal());
        Assert.Empty(root.GetProperty("structure").GetProperty("allPositions").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("performance").GetProperty("timeWeightedReturn").ValueKind);
        Assert.Equal(JsonValueKind.Null, root.GetProperty("cashflow").GetProperty("liquidityRatio").ValueKind);
        Assert.Empty(root.GetProperty("depotDevelopment").GetProperty("years").EnumerateArray());
        Assert.Empty(root.GetProperty("fxQuality").GetProperty("positions").EnumerateArray());
    }

    /// <summary>Verifies that the explicit valuation date remains correct even when calculation finished after midnight.</summary>
    [Fact]
    public async Task Invoke_WithExplicitValuationDate_UsesValuationDateInsteadOfCompletionDate()
    {
        var owner = Guid.NewGuid();
        var report = CreateReport() with
        {
            GeneratedUtc = new DateTime(2027, 1, 16, 0, 0, 4, DateTimeKind.Utc),
            ValuationDate = new DateTime(2027, 1, 15)
        };

        var result = await InvokeAsync(owner, report, "{}");

        using var doc = Serialize(result);
        Assert.Equal("2027-01-15", doc.RootElement.GetProperty("valuationDate").GetString());
    }

    /// <summary>Verifies that old cache payloads without FX quality do not gain invented FX data.</summary>
    [Fact]
    public async Task Invoke_WithMissingFxQuality_EmitsEmptyFxQualityWithoutInventingRates()
    {
        var owner = Guid.NewGuid();
        var report = CreateReport() with { FxQuality = null };

        var result = await InvokeAsync(owner, report, "{}");

        using var doc = Serialize(result);
        var fx = doc.RootElement.GetProperty("fxQuality");
        Assert.False(fx.GetProperty("isComplete").GetBoolean());
        Assert.Empty(fx.GetProperty("positions").EnumerateArray());
        Assert.Empty(fx.GetProperty("rateUsages").EnumerateArray());
    }

    private async Task<object> InvokeAsync(
        Guid owner,
        PortfolioAnalysisReportDto report,
        string argumentsJson,
        bool cacheHit = false,
        McpAccessScope[]? scopes = null)
    {
        var cache = new Mock<IPortfolioAnalysisReportCacheService>();
        cache.Setup(c => c.GetPortfolioReportDetailedAsync(owner, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid ownerUserId, bool forceRefresh, CancellationToken cancellationToken) =>
                new PortfolioAnalysisReportCacheResult(report, cacheHit && !forceRefresh, forceRefresh));
        var handler = CreateHandler(cache, scopes);
        return await handler.InvokeAsync(Args(argumentsJson), NewCallContext(NewAccessContext(owner).Object), TestContext.Current.CancellationToken);
    }

    private async Task<McpToolException> AssertVisibilityRestrictedAsync(Guid owner, McpAccessScope[] scopes)
    {
        var cache = new Mock<IPortfolioAnalysisReportCacheService>();
        var handler = CreateHandler(cache, scopes);
        return await Assert.ThrowsAsync<McpToolException>(() =>
            handler.InvokeAsync(Args("{}"), NewCallContext(NewAccessContext(owner).Object), TestContext.Current.CancellationToken));
    }

    private FmPortfolioAnalysisReportToolHandler CreateHandler(
        Mock<IPortfolioAnalysisReportCacheService> cache,
        McpAccessScope[]? scopes = null)
        => new(cache.Object, scopes is null ? NewFilter() : NewFilter(scopes));

    private static McpAccessScope Scope(
        McpAccess access,
        Guid owner,
        McpDataType dataType,
        string? accountTypesCsv = null,
        string? securityCategoryIdsCsv = null)
        => new(access.Id, owner, dataType, McpRightKind.Read,
            accountTypesCsv: accountTypesCsv,
            securityCategoryIdsCsv: securityCategoryIdsCsv);

    private static PortfolioAnalysisReportDto CreateReport()
    {
        var securityName = "Security <script>alert(1)</script>";
        var position = new PortfolioTopPosition(SecurityId, securityName, 1000m, 1m, 200m);
        var lots = new[]
        {
            new PortfolioInvestedCapitalLot(new DateTime(2020, 1, 3), 5m, 100m, 500m),
            new PortfolioInvestedCapitalLot(new DateTime(2020, 1, 2), 5m, 60m, 300m)
        };
        var structure = new PortfolioStructureDto(
            1000m,
            800m,
            200m,
            [new PortfolioAllocationSlice("Aktien", 1000m, 1m)],
            [new PortfolioAllocationSlice("Nordamerika", 1000m, 1m)],
            [new PortfolioAllocationSlice("Technologie", 1000m, 1m)],
            [position],
            [position],
            [new PortfolioInvestedCapitalPosition(SecurityId, securityName, 800m, lots)]);
        var performance = new PortfolioPerformanceDto(
            0.12m,
            0.03m,
            [new PortfolioAnnualReturnPoint(2027, 0.03m, true)],
            [new PortfolioMonthlyReturnPoint(2027, 1, 0.03m)]);
        var cashflow = new PortfolioCashflowDto(500m, 20m, 10m, 0.1m, 110m, 1000m);
        var depotDevelopment = new PortfolioDepotDevelopmentDto(
            [new PortfolioDepotDevelopmentYear(2027, true, 900m, 1000m, 20m, 800m, 500m)]);
        var dataQuality = new PortfolioDataQualityDto(
            [new PortfolioEliminatedReversalCountDto(SecurityPostingSubType.Buy, 1)],
            [new PortfolioDataInconsistencyDto(
                SecurityId,
                securityName,
                SecurityDataInconsistencyKind.CounterpartMismatch,
                1,
                new DateTime(2020, 1, 3),
                new DateTime(2020, 1, 4),
                true)]);
        var fxQuality = new PortfolioFxQualityDto(
            true,
            0,
            [new PortfolioFxPositionQualityDto(
                SecurityId,
                securityName,
                "USD",
                110m,
                new DateTime(2026, 12, 20),
                1100m,
                1.1m,
                new DateTime(2020, 12, 31),
                "manual-or-provider",
                false,
                true,
                1000m,
                false,
                false)],
            [new PortfolioFxRateUsageDto(
                "USD",
                new DateTime(2027, 1, 15),
                new DateTime(2020, 12, 31),
                1.1m,
                "manual-or-provider",
                false,
                true,
                2207,
                false)]);

        return new PortfolioAnalysisReportDto(
            structure,
            performance,
            cashflow,
            new PortfolioRiskDto(null, null, null, null, null),
            depotDevelopment,
            new DateTime(2027, 1, 15, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 31, 23, 59, 59, DateTimeKind.Utc),
            dataQuality,
            fxQuality,
            new DateTime(2027, 1, 15));
    }
}
