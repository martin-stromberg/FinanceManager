using FinanceManager.Application.Mcp;
using FinanceManager.Application.Portfolio;
using FinanceManager.Domain.Mcp;
using System.Text.Json;

namespace FinanceManager.Web.Mcp.Tools;

/// <summary>
/// Descriptor of the prepared read-only report contract <c>fm_portfolio_analysis_report</c>.
/// The descriptor is intentionally not registered in dependency injection during step 8, so the
/// tool is neither listed nor callable through the productive MCP endpoint. Activation is reserved
/// for the separately approved publication step.
/// </summary>
public sealed class FmPortfolioAnalysisReportDescriptor : McpToolDescriptorBase
{
    /// <summary>Final tool name of the prepared contract.</summary>
    public const string ToolName = "fm_portfolio_analysis_report";

    private const string JsonSchema = "{\"type\":\"object\",\"properties\":{\"sections\":{\"type\":[\"array\",\"null\"],\"items\":{\"type\":\"string\",\"enum\":[\"structure\",\"performance\",\"cashflow\",\"depotDevelopment\",\"fxQuality\",\"dataQuality\"]},\"minItems\":1,\"uniqueItems\":true,\"description\":\"Optional logical report sections to include. Omitted or null means the full report. Empty arrays, unknown values and duplicates are invalid.\"},\"forceRefresh\":{\"type\":[\"boolean\",\"null\"],\"default\":false,\"description\":\"When true, recomputes the report through the shared calculation/cache path before answering. This updates internal cache state only and never changes business data.\"}},\"additionalProperties\":false}";

    /// <summary>Creates the descriptor.</summary>
    public FmPortfolioAnalysisReportDescriptor()
        : base(JsonSchema)
    { }

    /// <inheritdoc />
    public override string Name => ToolName;

    /// <inheritdoc />
    public override string Description
        => "Reads the full portfolio analysis report of the access owner through the same shared calculation/cache path as the REST API. The parameterless call returns all sections; sections may contain structure, performance, cashflow, depotDevelopment, fxQuality and dataQuality. The unimplemented risk section is never emitted. Monetary report values are EUR; fxQuality carries per-position native values, priceCurrency, priceAsOf, fxRate (foreign currency units per 1 EUR), fxAsOf and honest fxStale/fallback metadata. forceRefresh defaults to false; true recalculates through the shared cache path without changing business data. Scope: (Reports, Lesen). Prepared contract: not registered or publicly callable until the separate activation step.";

    /// <inheritdoc />
    public override McpToolSecurityClass SecurityClass => McpToolSecurityClass.Lesend;

    /// <inheritdoc />
    public override IReadOnlyList<McpToolScope> RequiredScopes => new[]
    {
        new McpToolScope(McpDataType.Reports, McpRightKind.Read)
    };

    /// <inheritdoc />
    public override string? SinceVersion => null;
}

/// <summary>
/// Handler of the prepared <c>fm_portfolio_analysis_report</c> contract. It is deliberately not
/// registered for production dispatch in step 8; direct tests exercise the same adapter logic that
/// the later activation step can expose without a contract change.
/// </summary>
public sealed class FmPortfolioAnalysisReportToolHandler : IMcpToolHandler
{
    private static readonly McpDataType[] FullVisibilitySourceTypes =
    [
        McpDataType.Securities,
        McpDataType.SecurityCategories,
        McpDataType.Postings,
        McpDataType.Accounts
    ];

    private static readonly HashSet<string> ValidSections = new(McpPortfolioAnalysisReportProjection.CanonicalSections, StringComparer.Ordinal);

    private readonly IPortfolioAnalysisReportCacheService _reports;
    private readonly McpRecordScopeFilter _recordFilter;

    /// <summary>Creates the handler.</summary>
    /// <param name="reports">Shared portfolio report cache service.</param>
    /// <param name="recordFilter">Request-scoped record filter used for the full-visibility matrix.</param>
    public FmPortfolioAnalysisReportToolHandler(
        IPortfolioAnalysisReportCacheService reports,
        McpRecordScopeFilter recordFilter)
    {
        _reports = reports;
        _recordFilter = recordFilter;
    }

    /// <inheritdoc />
    public string ToolName => FmPortfolioAnalysisReportDescriptor.ToolName;

    /// <inheritdoc />
    public async Task<object> InvokeAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)
    {
        var (sections, forceRefresh) = ParseArguments(arguments);
        await EnsureFullVisibilityAsync(context, ct);

        var report = await _reports.GetPortfolioReportDetailedAsync(context.Access.OwnerUserId, forceRefresh, ct);
        return McpPortfolioAnalysisReportProjection.Project(
            report.Report,
            sections,
            report.CacheHit,
            report.RefreshForced);
    }

    private static (IReadOnlyCollection<string> Sections, bool ForceRefresh) ParseArguments(JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object)
        {
            throw InvalidArguments("The arguments value must be an object.");
        }

        var sections = (IReadOnlyCollection<string>)McpPortfolioAnalysisReportProjection.CanonicalSections;
        var forceRefresh = false;
        foreach (var property in arguments.EnumerateObject())
        {
            switch (property.Name)
            {
                case "sections":
                    sections = ParseSections(property.Value);
                    break;
                case "forceRefresh":
                    forceRefresh = ParseForceRefresh(property.Value);
                    break;
                default:
                    throw InvalidArguments($"Unknown argument '{property.Name}'.");
            }
        }
        return (sections, forceRefresh);
    }

    private static IReadOnlyCollection<string> ParseSections(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            return McpPortfolioAnalysisReportProjection.CanonicalSections;
        }
        if (value.ValueKind != JsonValueKind.Array)
        {
            throw InvalidArguments("Argument 'sections' must be an array or null.");
        }
        if (value.GetArrayLength() == 0)
        {
            throw InvalidArguments("Argument 'sections' must not be empty; omit it or pass null for the full report.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || item.GetString() is not { } section || !ValidSections.Contains(section))
            {
                throw InvalidArguments("Argument 'sections' contains an unknown section value.");
            }
            if (!seen.Add(section))
            {
                throw InvalidArguments("Argument 'sections' must not contain duplicates.");
            }
        }
        return seen;
    }

    private static bool ParseForceRefresh(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            return false;
        }
        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw InvalidArguments("Argument 'forceRefresh' must be a boolean or null.")
        };
    }

    private async Task EnsureFullVisibilityAsync(McpToolCallContext context, CancellationToken ct)
    {
        var reportScopes = await _recordFilter.GetReadScopesAsync(context.Access, McpDataType.Reports, ct);
        if (!reportScopes.Any(s => !McpRecordScopeFilter.HasFilter(s)))
        {
            throw VisibilityRestricted();
        }

        foreach (var dataType in FullVisibilitySourceTypes)
        {
            var scopes = await _recordFilter.GetReadScopesAsync(context.Access, dataType, ct);
            if (scopes.Count > 0 && scopes.All(McpRecordScopeFilter.HasFilter))
            {
                throw VisibilityRestricted();
            }
        }
    }

    private static McpToolException VisibilityRestricted()
        => new("Err_Mcp_ReportVisibilityRestricted",
            "The access profile does not grant the unfiltered full visibility required for the complete portfolio report.");

    private static McpToolException InvalidArguments(string message)
        => new("Err_Mcp_InvalidArguments", message);
}
