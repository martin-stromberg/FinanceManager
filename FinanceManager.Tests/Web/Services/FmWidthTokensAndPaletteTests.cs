using System.Text.RegularExpressions;
using FinanceManager.Web.ViewModels.Common;

namespace FinanceManager.Tests.Web.Services;

/// <summary>
/// Tests for the width-token mapping, the chart palette cap and the data-fm-* attribute
/// registry of the CSP style migration foundation (Issue #672, package 1).
/// </summary>
public sealed class FmWidthTokensAndPaletteTests
{
    private static readonly Regex ChartColorClass = new(
        "\\.fm-chart-color-(\\d+)",
        RegexOptions.Compiled);

    private static readonly Regex ChartBgClass = new(
        "\\.fm-chart-bg-(\\d+)",
        RegexOptions.Compiled);

    private static readonly Regex DataFmAttribute = new(
        "data-fm-[a-z0-9-]+",
        RegexOptions.Compiled);

    /// <summary>
    /// The finite chart palette is capped at 8 entries (matching --chart-1 .. --chart-8).
    /// </summary>
    private const int MaxChartPaletteEntries = 8;

    // Inventoried real caller values of ListColumn.Width (package-0 inventory).
    private static readonly string[] InventoriedColumnWidths =
    {
        "2.5%", "5%", "7%", "8%", "9%", "10%", "12%", "14%", "15%", "18%", "20%", "22%", "25%",
        "26%", "28%", "30%", "40%",
        "48px", "56px", "80px", "110px", "120px", "160px", "180px",
    };    /// <summary>
          /// Verifies: ColumnWidthTokens CoverAllInventoriedCallerValues.
          /// </summary>


    [Fact]
    public void ColumnWidthTokens_CoverAllInventoriedCallerValues()
    {
        foreach (var width in InventoriedColumnWidths)
        {
            var token = FmWidthTokens.GetColumnWidthClass(width);
            Assert.True(
                token is not null,
                $"The inventoried ListColumn.Width value '{width}' must have a registered token class.");
            Assert.Matches("^fm-w-", token);
        }
    }    /// <summary>
         /// Verifies: ColumnWidthTokens EmptyWidthMeansFillColumnWithoutClass.
         /// </summary>


    [Fact]
    public void ColumnWidthTokens_EmptyWidthMeansFillColumnWithoutClass()
    {
        Assert.Null(FmWidthTokens.GetColumnWidthClass(null));
        Assert.Null(FmWidthTokens.GetColumnWidthClass(""));
        Assert.Null(FmWidthTokens.GetColumnWidthClass("   "));
    }    /// <summary>
         /// Verifies: ColumnWidthTokens UnknownWidthFallsBackToNoClass.
         /// </summary>


    [Fact]
    public void ColumnWidthTokens_UnknownWidthFallsBackToNoClass()
    {
        // Documented fallback: unknown widths never produce inline styles; the column
        // keeps its natural width instead. If a real caller ever needs the width, the
        // value must be tokenized explicitly.
        Assert.Null(FmWidthTokens.GetColumnWidthClass("37%"));
        Assert.Null(FmWidthTokens.GetColumnWidthClass("13px"));
    }    /// <summary>
         /// Verifies: OverlayWidthTokens KnownAndFallbackValues.
         /// </summary>


    [Fact]
    public void OverlayWidthTokens_KnownAndFallbackValues()
    {
        Assert.Equal("fm-overlay-xl", FmWidthTokens.GetOverlayWidthClass("min(60rem, 95vw)"));
        Assert.Equal("fm-overlay-default", FmWidthTokens.GetOverlayWidthClass(null));
        Assert.Equal("fm-overlay-default", FmWidthTokens.GetOverlayWidthClass(""));
        // Unknown overlay widths fall back to the previous default width (documented behavior).
        Assert.Equal("fm-overlay-default", FmWidthTokens.GetOverlayWidthClass("123rem"));
    }    /// <summary>
         /// Verifies: ColumnWidthTokens TokenClassesExistInAppCss.
         /// </summary>


    [Fact]
    public void ColumnWidthTokens_TokenClassesExistInAppCss()
    {
        var css = ReadAppCss();
        foreach (var width in InventoriedColumnWidths)
        {
            var token = FmWidthTokens.GetColumnWidthClass(width)!;
            Assert.Contains($".{token}", css);
        }

        Assert.Contains(".fm-overlay-default", css);
        Assert.Contains(".fm-overlay-xl", css);
    }    /// <summary>
         /// Verifies: ChartPaletteClasses AreCappedAtEightAndContiguous.
         /// </summary>


    [Fact]
    public void ChartPaletteClasses_AreCappedAtEightAndContiguous()
    {
        var css = ReadAppCss();
        var colorIndexes = ChartColorClass.Matches(css).Select(m => int.Parse(m.Groups[1].Value)).Distinct().OrderBy(x => x).ToList();
        var bgIndexes = ChartBgClass.Matches(css).Select(m => int.Parse(m.Groups[1].Value)).Distinct().OrderBy(x => x).ToList();

        Assert.Equal(Enumerable.Range(1, MaxChartPaletteEntries).ToList(), colorIndexes);
        Assert.Equal(Enumerable.Range(1, MaxChartPaletteEntries).ToList(), bgIndexes);
    }    /// <summary>
         /// Verifies: ChartPaletteCap NoAdditionalEntriesBeyondEight.
         /// </summary>


    [Fact]
    public void ChartPaletteCap_NoAdditionalEntriesBeyondEight()
    {
        var css = ReadAppCss();
        Assert.DoesNotContain(".fm-chart-color-9", css);
        Assert.DoesNotContain(".fm-chart-bg-9", css);
        var all = ChartColorClass.Matches(css).Select(m => int.Parse(m.Groups[1].Value)).ToList();
        Assert.All(all, index => Assert.InRange(index, 1, MaxChartPaletteEntries));
    }

    /// <summary>
    /// Static registry guard (plan section 5.2): every data-fm-* attribute used anywhere in
    /// productive sources must be registered - either as a whitelisted bridge attribute, as the
    /// bridge-internal managed marker or as a documented pre-existing non-bridge attribute.
    /// Extensions require unit tests and a documented rationale.
    /// </summary>    /// <summary>
    /// Verifies: DataFmAttributes AreAllRegistered.
    /// </summary>

    [Fact]
    public void DataFmAttributes_AreAllRegistered()
    {
        var registered = new HashSet<string>(StringComparer.Ordinal)
        {
            // whitelisted CSSOM bridge attributes (plan section 5.2)
            "data-fm-width-percent",
            "data-fm-left-percent",
            "data-fm-height-percent",
            "data-fm-height-px",
            "data-fm-progress-percent",
            "data-fm-color",
            "data-fm-bar-color",
            "data-fm-positive-color",
            "data-fm-negative-color",
            // bridge-internal managed marker (not a value carrier)
            "data-fm-css-vars-managed",
            // pre-existing, unrelated to the bridge: quick-edit keepalive blur tracking
            "data-fm-quickedit-keepalive",
            // loading-bar host marker (not a bridge value carrier; plan section 8.4)
            "data-fm-loading-bar",
            // loading-bar screenreader status marker: carries localized texts for financeManager.js,
            // no bridge geometry/color values
            "data-fm-loading-status",
            // reconnect-modal wiring idempotence marker set by fm-reconnect-modal.js (not a bridge value carrier)
            "data-fm-reconnect-wired",
        };

        var repoRoot = GetRepoRoot();
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in EnumerateFiles(Path.Combine(repoRoot, "FinanceManager.Web"), "*.razor", "*.cs", "*.js"))
        {
            foreach (Match match in DataFmAttribute.Matches(File.ReadAllText(file)))
            {
                used.Add(match.Value);
            }
        }

        var unregistered = used.Where(u => !registered.Contains(u)).OrderBy(u => u).ToList();
        Assert.True(
            unregistered.Count == 0,
            "Unregistered data-fm-* attributes found. Register the attribute in the bridge whitelist "
            + "(with validation and tests) or document why it is a non-bridge attribute:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, unregistered));
    }    /// <summary>
         /// Verifies: SharedUtilities ExistInAppCss.
         /// </summary>


    [Fact]
    public void SharedUtilities_ExistInAppCss()
    {
        var css = ReadAppCss();
        Assert.Contains(".fm-offscreen", css);
        Assert.Contains(".fm-muted", css);
    }

    private static string ReadAppCss()
    {
        var path = Path.Combine(GetRepoRoot(), "FinanceManager.Web", "wwwroot", "css", "app.css");
        return File.ReadAllText(path);
    }

    private static IEnumerable<string> EnumerateFiles(string root, params string[] patterns)
    {
        return patterns.SelectMany(pattern => Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories))
            .Where(file => !file.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(segment => segment is "bin" or "obj"));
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
