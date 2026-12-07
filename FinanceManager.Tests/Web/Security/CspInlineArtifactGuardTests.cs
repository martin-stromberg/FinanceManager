using System.Text.Json;
using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Web.Csp;

/// <summary>
/// Static CSP regression guard over the server-rendered markup sources. The hardened policy
/// (<c>script-src 'self' 'nonce-…'</c>, no <c>'unsafe-inline'</c>) forbids inline scripts and
/// inline event handlers; inline styles remain a documented, time-limited exception and are
/// therefore pinned by a ratchet baseline: existing occurrences may shrink but never grow.
/// </summary>
public sealed class CspInlineArtifactGuardTests
{
    private static readonly Regex InlineScriptWithoutSrc = new(
        "<script\\b(?![^>]*\\bsrc\\s*=)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex InlineStyleElement = new(
        "<style\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // HTML attribute names are case-insensitive and may wrap across lines, so the detection scans the
    // complete file text (\s already spans newlines) instead of line by line and accepts case variants
    // like onClick= or ONCLICK=. A fully case-insensitive "on" prefix is not possible here because it
    // is indistinguishable from PascalCase Blazor component parameters (OnChange=, OnValidSubmit=),
    // which are legitimate EventCallback bindings rather than inline HTML handlers; the pattern
    // therefore requires a uniformly lower- or uppercase "on"/"ON" prefix, which covers the realistic
    // HTML inline-attribute spellings.
    private static readonly Regex InlineEventHandler = new(
        "\\s(?:on|ON)[A-Za-z0-9]*\\s*=\\s*[\"']",
        RegexOptions.Compiled);

    private static readonly Regex StyleAttribute = new(
        "(?<![\\w-])style\\s*=",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RenderTreeStyle = new(
        "AddAttribute\\s*\\(\\s*[^,]+,\\s*[\"']style[\"']",
        RegexOptions.Compiled);

    /// <summary>
    /// Verifies that server-rendered Razor markup contains no inline script without an external
    /// source, no style element and no JavaScript event-handler attribute.
    /// </summary>
    [Fact]
    public void RazorMarkup_ShouldNotContainInlineScriptsStylesOrEventHandlers()
    {
        var repoRoot = GetRepoRoot();
        var files = EnumerateFiles(Path.Combine(repoRoot, "FinanceManager.Web"), "*.razor");
        var violations = new List<string>();

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            foreach (var pattern in new[] { InlineScriptWithoutSrc, InlineStyleElement, InlineEventHandler })
            {
                foreach (Match match in pattern.Matches(text))
                {
                    var line = 1 + CountNewlines(text, match.Index);
                    violations.Add($"{Path.GetRelativePath(repoRoot, file)}:{line}: {match.Value.Trim()}");
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            "Inline scripts, <style> elements and JavaScript event-handler attributes are forbidden "
            + "by the hardened Content Security Policy:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Compares inline-style occurrence counts with the checked-in ratchet baseline. Reductions
    /// are allowed; increases and newly affected files fail the test.
    /// </summary>
    [Fact]
    public void InlineStyleRatchet_ShouldNotIncreaseBeyondBaseline()
    {
        var repoRoot = GetRepoRoot();
        var baselinePath = Path.Combine(
            repoRoot,
            "FinanceManager.Tests",
            "Web",
            "Security",
            "csp-inline-style-baseline.json");

        using var document = JsonDocument.Parse(File.ReadAllText(baselinePath));
        var baseline = document.RootElement
            .GetProperty("files")
            .EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetInt32(), StringComparer.Ordinal);

        var actual = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var file in EnumerateFiles(Path.Combine(repoRoot, "FinanceManager.Web"), "*.razor", "*.cs"))
        {
            var text = File.ReadAllText(file);
            var count = StyleAttribute.Matches(text).Count + RenderTreeStyle.Matches(text).Count;
            if (count > 0)
            {
                actual[Path.GetRelativePath(repoRoot, file).Replace('\\', '/')] = count;
            }
        }

        var increases = new List<string>();
        var newFiles = new List<string>();
        foreach (var pair in actual)
        {
            if (!baseline.TryGetValue(pair.Key, out var baselineCount))
            {
                newFiles.Add($"{pair.Key}: {pair.Value}");
            }
            else if (pair.Value > baselineCount)
            {
                increases.Add($"{pair.Key}: {baselineCount} -> {pair.Value}");
            }
        }

        Assert.True(
            increases.Count == 0 && newFiles.Count == 0,
            "Inline styles are a temporary compatibility exception and must not increase. "
            + "Reduce existing occurrences or move new styling to CSS classes."
            + Environment.NewLine
            + "Increased files:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, increases)
            + Environment.NewLine
            + "New files with inline styles:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, newFiles));
    }

    /// <summary>
    /// Self-test for the guard patterns so a broken regular expression cannot silently disable
    /// the regression coverage.
    /// </summary>
    [Fact]
    public void GuardPatterns_ShouldMatchKnownViolationVectors()
    {
        Assert.Matches(InlineScriptWithoutSrc, "<script>console.log(1)</script>");
        Assert.DoesNotMatch(InlineScriptWithoutSrc, "<script src=\"js/site.js\"></script>");
        Assert.Matches(InlineStyleElement, "<style>.x{color:red}</style>");
        Assert.Matches(InlineEventHandler, "<button onclick=\"save()\">Save</button>");
        Assert.DoesNotMatch(InlineEventHandler, "<button @onclick=\"Save\">Save</button>");
        Assert.Matches(InlineEventHandler, "<button ONCLICK=\"save()\">Save</button>");
        Assert.Matches(InlineEventHandler, "<button onClick=\"save()\">Save</button>");
        Assert.Matches(InlineEventHandler, "<button onclick\n=\n\"save()\">Save</button>");
        Assert.Matches(InlineEventHandler, "<button\n  onclick\n  =\n  'save()'>Save</button>");
        Assert.Single(StyleAttribute.Matches("<div style=\"color:red\"></div>"));
        Assert.Single(RenderTreeStyle.Matches("builder.AddAttribute(1, \"style\", \"color:red\");"));
    }

    private static int CountNewlines(string text, int endIndex)
    {
        var count = 0;
        for (var i = 0; i < endIndex; i++)
        {
            if (text[i] == '\n')
            {
                count++;
            }
        }

        return count;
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
