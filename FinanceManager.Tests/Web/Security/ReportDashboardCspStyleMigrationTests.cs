using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Web.Csp;

/// <summary>
/// Focused regression tests for the ReportDashboard cluster of the CSP inline-style
/// migration (Issue #672, package 4). The central ratchet only enforces non-increasing
/// counts; these tests pin the migrated page at zero and protect the CSS geometry contract
/// as well as the bridge/pie implementation choices.
/// </summary>
public sealed class ReportDashboardCspStyleMigrationTests
{
    private static readonly Regex InlineStyleArtifact = new(
        "(?<![\\w-])style\\s*=|<style\\b|AddAttribute\\s*\\(\\s*[^,]+,\\s*[\"']style[\"']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private const string RazorRelativePath = "FinanceManager.Web/Components/Pages/ReportDashboard.razor";

    /// <summary>
    /// Verifies that the migrated ReportDashboard page stays completely free of
    /// server-rendered inline-style artifacts.
    /// </summary>
    [Fact]
    public void ReportDashboardRazor_ContainsNoServerRenderedInlineStyleArtifacts()
    {
        var text = ReadRepoFile(RazorRelativePath);
        var violations = new List<string>();
        foreach (Match match in InlineStyleArtifact.Matches(text))
        {
            var line = 1 + text.Take(match.Index).Count(c => c == '\n');
            violations.Add($"{RazorRelativePath}:{line}: {match.Value}");
        }

        Assert.True(
            violations.Count == 0,
            "The migrated ReportDashboard page must stay at zero server-rendered inline-style artifacts:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Verifies that the former dynamic conic-gradient pie implementation is gone entirely:
    /// no gradient string builder and no hardcoded hex palette may remain in the page.
    /// </summary>
    [Fact]
    public void ReportDashboardRazor_DoesNotUseDynamicPieGradient()
    {
        var text = ReadRepoFile(RazorRelativePath);
        Assert.DoesNotContain("BuildPieGradient", text, StringComparison.Ordinal);
        Assert.DoesNotContain("conic-gradient", text, StringComparison.Ordinal);
        Assert.DoesNotContain("PieColors", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the pie is rendered as SVG segments with presentation attributes and the
    /// finite theme palette classes, exactly as the migration guide prescribes.
    /// </summary>
    [Fact]
    public void ReportDashboardRazor_PieUsesSvgSegmentsAndFinitePaletteClasses()
    {
        var text = ReadRepoFile(RazorRelativePath);
        Assert.Contains("class=\"pie-svg\"", text, StringComparison.Ordinal);
        Assert.Contains("stroke-dasharray=", text, StringComparison.Ordinal);
        Assert.Contains("stroke-dashoffset=", text, StringComparison.Ordinal);
        Assert.Contains("fm-chart-bg-", text, StringComparison.Ordinal);
        // Slice cap must not exceed the finite palette size of 8 (--chart-1 .. --chart-8).
        Assert.Contains("PieSliceCap = 8", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that continuous chart values are transported exclusively through registered
    /// bridge attributes and that the bridge is applied after rendering.
    /// </summary>
    [Fact]
    public void ReportDashboardRazor_UsesRegisteredBridgeAttributesAndAppliesBridge()
    {
        var text = ReadRepoFile(RazorRelativePath);
        Assert.Contains("data-fm-height-px=", text, StringComparison.Ordinal);
        Assert.Contains("data-fm-width-percent=", text, StringComparison.Ordinal);
        Assert.Contains("FmCssVars.ApplyAsync", text, StringComparison.Ordinal);
        Assert.Contains("@inject IFmCssVarsInterop", text, StringComparison.Ordinal);

        // Every data-fm-* attribute used on this page must be one of the two registered ones.
        var used = Regex.Matches(text, "data-fm-[a-z-]+(?==)")
            .Select(m => m.Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        foreach (var attribute in used)
        {
            Assert.Contains(
                attribute,
                new[] { "data-fm-height-px", "data-fm-width-percent" },
                StringComparer.Ordinal);
        }
    }

    /// <summary>
    /// Verifies that the feature stylesheet still carries the extracted layout and geometry
    /// contracts for the migrated markup.
    /// </summary>
    [Fact]
    public void ReportDashboardCss_ContainsMigratedLayoutAndGeometryContracts()
    {
        var css = ReadRepoFile("FinanceManager.Web/wwwroot/css/app.ReportDashboard.css");
        var requiredSelectors = new[]
        {
            ".report-entity",
            ".report-symbol",
            ".report-symbol-sm",
            ".report-symbol-empty",
            ".pie-svg",
            ".text-filter-entry",
            ".text-filter-add-row",
            ".subtype-list",
            ".dividend-chk",
            ".filter-row-label",
            ".report-table .amt-current",
            ".report-table .amt-projection",
            ".postings-table tfoot td",
        };

        foreach (var selector in requiredSelectors)
        {
            Assert.Contains(selector, css, StringComparison.Ordinal);
        }

        // Bridge consumption: the custom properties must be consumed exactly where the
        // continuous values were inlined before the migration.
        Assert.Contains("--fm-height-px", css, StringComparison.Ordinal);
        Assert.Contains("--fm-width-percent", css, StringComparison.Ordinal);

        // Geometry pins: symbol box sizes, pie size, alignment and font weight contracts.
        Assert.Contains("width: 24px", css, StringComparison.Ordinal);
        Assert.Contains("width: 20px", css, StringComparison.Ordinal);
        Assert.Contains("width: 140px", css, StringComparison.Ordinal);
        Assert.Contains("height: 140px", css, StringComparison.Ordinal);
        Assert.Contains("text-align: right", css, StringComparison.Ordinal);
        Assert.Contains("font-weight: 600", css, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that no leftover rule for the removed gradient pie div exists, because the
    /// pie element is now an SVG without border-radius geometry.
    /// </summary>
    [Fact]
    public void ReportDashboardCss_DoesNotKeepObsoleteGradientPieRule()
    {
        var css = ReadRepoFile("FinanceManager.Web/wwwroot/css/app.ReportDashboard.css");
        // Note: \.pie\s*\{ cannot match .pie-svg/.pie-chart/.pie-legend/.pie-color rules
        // because their hyphenated suffix stands between the class name and the brace.
        Assert.False(
            Regex.IsMatch(css, "\\.pie\\s*\\{"),
            "The obsolete .pie gradient-div rule must be replaced by .pie-svg.");
    }

    private static string ReadRepoFile(string relativePath)
    {
        return File.ReadAllText(Path.Combine(
            GetRepoRoot(),
            relativePath.Replace('/', Path.DirectorySeparatorChar)));
    }

    private static string GetRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 4; i++)
        {
            dir = dir.Parent ?? throw new InvalidOperationException("Unable to resolve repository root.");
        }

        return dir.FullName;
    }
}
