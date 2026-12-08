using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Web.Csp;

/// <summary>
/// Static CSP regression guard over the server-rendered markup sources and the productive
/// JavaScript files. The hardened policy (<c>script-src 'self' 'nonce-…'</c>, no
/// <c>'unsafe-inline'</c>) forbids inline scripts and inline event handlers; inline styles
/// remain a documented, time-limited exception and are therefore pinned by a ratchet
/// baseline: existing occurrences may shrink but never grow.
///
/// Issue #672 precision rules implemented here:
/// <list type="bullet">
/// <item><c>.razor</c> and <c>.cs</c> files stay fully in the scan - there is deliberately
/// no heuristic <c>.cs</c> exemption, because real productive markup templates exist in
/// <c>.cs</c> files (positive control: <c>SavingsPlansListViewModel.cs</c>).</item>
/// <item>The exactly four inventoried OpenXML lines in
/// <c>FinanceManager.Web/Services/BudgetReportExportService.cs</c> are exempted via the
/// SHA-256 hash of the complete physical UTF-8 line (line ending removed, indentation
/// included). Any change, shift or additional hit in that file fails the guard.</item>
/// <item>Productive JavaScript under <c>wwwroot/js/**/*.js</c> is scanned for direct
/// style writes, <c>setProperty</c>, <c>cssText</c>, <c>setAttribute('style')</c>,
/// dynamic <c>&lt;style&gt;</c> creation and <c>insertRule</c>/<c>addRule</c>. The only
/// registered exceptions are the hashed loading-bar color setter line and the hashed
/// bridge-internal line of <c>fm-css-vars.js</c>; pre-existing violations scheduled for
/// later migration packages are pinned line-by-line in
/// <c>csp-inline-js-baseline.json</c> and may only shrink.</item>
/// </list>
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

    // Additional server-side artifact vectors (plan section 7.1.2): inline-style materialization
    // and CSS injection inside C#/Razor sources. None of these may ever appear in productive
    // server-side code, so they are hard failures without a baseline.
    private static readonly Regex SetAttributeStyle = new(
        "setAttribute\\s*\\(\\s*[\"']style[\"']",
        RegexOptions.Compiled);

    private static readonly Regex CssText = new(
        "cssText\\s*=",
        RegexOptions.Compiled);

    private static readonly Regex CreateElementStyle = new(
        "createElement\\s*\\(\\s*[\"']style[\"']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex InsertRule = new(
        "\\.(insertRule|addRule)\\s*\\(",
        RegexOptions.Compiled);

    // JavaScript guard patterns (plan section 7.3.1).
    private static readonly Regex JsStylePropertyAssignment = new(
        "\\.style\\s*\\.\\s*[A-Za-z-]+\\s*=(?!=)",
        RegexOptions.Compiled);

    private static readonly Regex JsStyleIndexAssignment = new(
        "\\.style\\s*\\[\\s*[\"'][A-Za-z-]+[\"']\\s*\\]\\s*=",
        RegexOptions.Compiled);

    private static readonly Regex JsStyleSetProperty = new(
        "\\.style\\s*\\.\\s*setProperty\\s*\\(",
        RegexOptions.Compiled);

    private static readonly Regex JsCssText = new(
        "(cssText\\s*=|\\.cssText\\b)",
        RegexOptions.Compiled);

    private const string BudgetReportExportServicePath = "FinanceManager.Web/Services/BudgetReportExportService.cs";
    private const string SavingsPlansListViewModelPath = "FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs";
    private const string FinanceManagerJsPath = "FinanceManager.Web/wwwroot/js/financeManager.js";
    private const string FmCssVarsJsPath = "FinanceManager.Web/wwwroot/js/fm-css-vars.js";

    /// <summary>
    /// SHA-256 hashes of the exactly four inventoried OpenXML lines in
    /// <c>BudgetReportExportService.cs</c> (inventory lines 184, 517, 688, 774; line numbers are
    /// diagnostic only). The hash covers the complete physical UTF-8 line after removing only the
    /// line ending, including indentation. These are OpenXML spreadsheet artifacts, not browser
    /// markup; every other hit in the same file and every change to these lines fails the guard.
    /// </summary>
    /// <returns>The registered OpenXML exception line hashes.</returns>
    private static readonly IReadOnlySet<string> OpenXmlExceptionLineHashes = new HashSet<string>(StringComparer.Ordinal)
    {
        // line 184: var style = i == 2 ? HeaderRightStyleIndex : HeaderStyleIndex;
        "ee355278fccb69552c7b00a4d4161da86a69a5ca6f60440533514f117445d129",
        // line 517: var style = header == headers[0] ? HeaderStyleIndex : HeaderRightStyleIndex;
        "73f79ef85fd92157368a4adfd455a305ec4e1b3e0287cd8ab376bc2d754edeb5",
        // line 688: var style = header == headers[0] || header == headers[1] ? ...;
        "1aaf0633365fce3a71bd40abce5fa07644d4245485378bcd46d208ec31ef1537",
        // line 774: new DocumentFormat.OpenXml.Spreadsheet.BottomBorder(...) { Style = BorderStyleValues.Thin },
        "8ee2b2483c17783cbd84abff7c2231a7dc70408351108749211aa6a62595e088",
    };

    /// <summary>
    /// The only two JavaScript lines plan-wide allowed to write CSS custom properties directly
    /// (plan section 7.3.2), registered by the SHA-256 hash of the complete physical line:
    /// the loading-bar color setter in <c>financeManager.js</c> and the bridge-internal
    /// whitelisted <c>setProperty</c> line in <c>fm-css-vars.js</c>. Hashes are file-scoped;
    /// any other <c>element.style.*</c> write - including new lines in the same files - fails.
    /// </summary>
    /// <returns>The file-scoped JavaScript exception line hashes.</returns>
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> JsExceptionLineHashes =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            [FinanceManagerJsPath] = new HashSet<string>(StringComparer.Ordinal)
            {
                // el.style.setProperty("--mst-loading-bar-color", randomColor(el));
                // NOTE: when the loading bar migration (package 8) renames the property to
                // --fm-loading-bar-color, this hash must be updated in the same commit.
                "0e3bae31aa51aa33b8315075de0d99aff4881a2648b64ce5a3d6ca0d1a829f9c",
            },
            [FmCssVarsJsPath] = new HashSet<string>(StringComparer.Ordinal)
            {
                // el.style.setProperty(entry.prop, validated);  (central whitelisted bridge)
                "b80bd6639f65a171b191debad03f46f57e2bc2e6b9ef2d75f6ae877b6f03bc65",
            },
        };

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
    /// Verifies that productive server-side sources never materialize inline styles or inject
    /// CSS at runtime: no <c>setAttribute('style')</c>, no <c>cssText</c> assignment, no dynamic
    /// <c>&lt;style&gt;</c> element creation and no <c>insertRule</c>/<c>addRule</c>. These
    /// artifact classes are forbidden without exception in <c>.razor</c>/<c>.cs</c> sources.
    /// </summary>
    [Fact]
    public void ServerSources_ShouldNotContainStyleInjectionVectors()
    {
        var repoRoot = GetRepoRoot();
        var violations = new List<string>();
        var patterns = new[]
        {
            (Pattern: SetAttributeStyle, Name: "setAttribute('style')"),
            (Pattern: CssText, Name: "cssText assignment"),
            (Pattern: CreateElementStyle, Name: "createElement('style')"),
            (Pattern: InsertRule, Name: "insertRule/addRule"),
        };

        foreach (var file in EnumerateFiles(Path.Combine(repoRoot, "FinanceManager.Web"), "*.razor", "*.cs"))
        {
            var text = File.ReadAllText(file);
            foreach (var (pattern, name) in patterns)
            {
                foreach (Match match in pattern.Matches(text))
                {
                    var line = 1 + CountNewlines(text, match.Index);
                    violations.Add($"{Path.GetRelativePath(repoRoot, file)}:{line}: {name}: {match.Value.Trim()}");
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            "Server-side style injection vectors are forbidden (plan section 7.1.2):"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Compares inline-style occurrence counts with the checked-in ratchet baseline. Reductions
    /// are allowed; increases and newly affected files fail the test. Matches located on one of
    /// the exactly four hash-registered OpenXML lines of <c>BudgetReportExportService.cs</c> are
    /// not counted - they are spreadsheet artifacts, not browser markup.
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

        var actual = CountInlineStyleArtifacts(repoRoot);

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
    /// Positive control (transitional, plan section 7.2.1): before the package-2 migration the
    /// real productive SVG template hit in <c>SavingsPlansListViewModel.cs</c> must still be
    /// detected. This proves <c>.cs</c> files are not silently exempted by the OpenXML precision
    /// rules. Remove or convert this test to the permanent fixture control once the SVG is migrated.
    /// </summary>
    [Fact]
    public void PositiveControl_SavingsPlansListViewModel_HitIsStillDetected()
    {
        var repoRoot = GetRepoRoot();
        var actual = CountInlineStyleArtifacts(repoRoot);

        Assert.True(
            actual.TryGetValue(SavingsPlansListViewModelPath, out var count) && count >= 1,
            $"The productive SVG inline-style template in {SavingsPlansListViewModelPath} must be detected. "
            + "If the SVG was migrated to style-free presentation attributes, remove this transitional "
            + "control and rely on the permanent fixture control instead.");
    }

    /// <summary>
    /// Permanent positive control (plan section 7.2.2): a fixture string reproducing the
    /// SVG context of <c>SavingsPlansListViewModel.cs</c> must be recognized as a violation
    /// by the matcher even after the productive template has been migrated.
    /// </summary>
    [Fact]
    public void PositiveControlFixture_SavingsPlansSvgTemplate_MatchesStylePattern()
    {
        const string fixture = "<svg xmlns='http://www.w3.org/2000/svg' style='vertical-align:middle;' width='32' height='32' viewBox='0 0 32 32'>";
        Assert.Single(StyleAttribute.Matches(fixture));
    }

    /// <summary>
    /// Negative control (plan section 7.2.3): the exact inventoried OpenXML lines are the only
    /// tolerated non-browser contexts. Every registered exception hash must still be present in
    /// the file exactly once (stale or unused exceptions fail review), and the effective
    /// artifact count of the file must be zero after the hash-based subtraction.
    /// </summary>
    [Fact]
    public void NegativeControl_OpenXmlExceptionLines_AreExactAndComplete()
    {
        var repoRoot = GetRepoRoot();
        var filePath = Path.Combine(repoRoot, BudgetReportExportServicePath.Replace('/', Path.DirectorySeparatorChar));
        var lines = File.ReadAllLines(filePath);
        var hashes = lines.Select(HashLine).ToList();

        foreach (var exceptionHash in OpenXmlExceptionLineHashes)
        {
            var occurrences = hashes.Count(h => h == exceptionHash);
            Assert.True(
                occurrences == 1,
                $"The registered OpenXML exception line hash {exceptionHash} must occur exactly once in "
                + $"{BudgetReportExportServicePath} but occurs {occurrences} times. A changed, shifted or "
                + "removed exception line requires review and an explicit guard update.");
        }

        var actual = CountInlineStyleArtifacts(repoRoot);
        Assert.True(
            !actual.TryGetValue(BudgetReportExportServicePath, out var count) || count == 0,
            $"{BudgetReportExportServicePath} must have an effective inline-style count of zero after "
            + "subtracting the hash-registered OpenXML exception lines.");
    }

    /// <summary>
    /// Negative control counterpart: a slightly modified OpenXML-style line or any other
    /// <c>style=</c> line in the same context must NOT be covered by the exception list.
    /// </summary>
    [Fact]
    public void NegativeControl_ModifiedOpenXmlLine_IsNotExempted()
    {
        const string original = "                var style = header == headers[0] ? HeaderStyleIndex : HeaderRightStyleIndex;";
        const string modified = "                var style = header == headers[0] ? HeaderRightStyleIndex : HeaderStyleIndex;";
        const string otherContext = "    var style = ComputeSomething();";

        Assert.Contains(HashLine(original), OpenXmlExceptionLineHashes);
        Assert.DoesNotContain(HashLine(modified), OpenXmlExceptionLineHashes);
        Assert.DoesNotContain(HashLine(otherContext), OpenXmlExceptionLineHashes);
    }

    /// <summary>
    /// Scans every productive JavaScript file under <c>wwwroot/js/**/*.js</c> for forbidden
    /// inline-style artifacts (plan section 7.3). Recognized violations fail unless their line
    /// hash is one of the two registered exceptions (loading-bar color setter, central bridge)
    /// or is pinned in <c>csp-inline-js-baseline.json</c> as a pre-existing violation whose
    /// migration is scheduled in a later package. Any new or modified violation line fails.
    /// </summary>
    [Fact]
    public void ProductiveJavaScript_ShouldNotContainInlineStyleArtifacts()
    {
        var repoRoot = GetRepoRoot();
        var baseline = LoadJsBaseline(repoRoot);
        var violations = new List<string>();

        foreach (var file in EnumerateFiles(Path.Combine(repoRoot, "FinanceManager.Web", "wwwroot", "js"), "*.js"))
        {
            var relative = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var matched = MatchJsViolation(line);
                if (matched is null)
                {
                    continue;
                }

                var hash = HashLine(line);
                if (JsExceptionLineHashes.TryGetValue(relative, out var exceptions) && exceptions.Contains(hash))
                {
                    continue;
                }

                if (baseline.TryGetValue(relative, out var pinned) && pinned.Contains(hash))
                {
                    continue;
                }

                violations.Add($"{relative}:{i + 1}: {matched}: {line.Trim()}");
            }
        }

        Assert.True(
            violations.Count == 0,
            "Productive JavaScript must not write inline styles outside the two hash-registered "
            + "exception lines. Migrate to classes/hidden attributes or pin pre-existing violations "
            + "in csp-inline-js-baseline.json only while their migration package is pending:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Scan coverage self-test (plan section 11.1): the JavaScript guard must enumerate every
    /// productive script under <c>wwwroot/js</c>, including newly added files.
    /// </summary>
    [Fact]
    public void JavaScriptGuard_CoversAllProductiveScriptFiles()
    {
        var repoRoot = GetRepoRoot();
        var files = EnumerateFiles(Path.Combine(repoRoot, "FinanceManager.Web", "wwwroot", "js"), "*.js")
            .Select(f => Path.GetRelativePath(repoRoot, f).Replace('\\', '/'))
            .ToList();

        Assert.Contains(FinanceManagerJsPath, files);
        Assert.Contains("FinanceManager.Web/wwwroot/js/attachments.js", files);
        Assert.Contains("FinanceManager.Web/wwwroot/js/profile.js", files);
        Assert.Contains(FmCssVarsJsPath, files);
    }

    /// <summary>
    /// Positive and negative controls for the JavaScript guard patterns (plan section 7.3.1).
    /// Each matcher must recognize its violation fixture and must not fire on the allowed code.
    /// </summary>
    [Fact]
    public void JavaScriptGuardPatterns_MatchPositiveAndNegativeControls()
    {
        // direct standard style assignment
        Assert.Equal("style property assignment", MatchJsViolation("el.style.display = \"none\";"));
        Assert.Equal("style property assignment", MatchJsViolation("el.style[\"display\"] = \"none\";"));
        Assert.Null(MatchJsViolation("var x = el.style.getPropertyValue(\"display\");"));
        Assert.Null(MatchJsViolation("var x = el.style.display;"));

        // style.setProperty
        Assert.Equal("style.setProperty", MatchJsViolation("el.style.setProperty(\"--fm-x\", \"1\");"));
        Assert.Null(MatchJsViolation("el.style.removeProperty(\"--fm-x\");"));

        // cssText
        Assert.Equal("cssText", MatchJsViolation("el.style.cssText = \"color:red\";"));

        // setAttribute('style')
        Assert.Equal("setAttribute('style')", MatchJsViolation("el.setAttribute(\"style\", \"color:red\")"));
        Assert.Null(MatchJsViolation("el.setAttribute(\"data-fm-x\", \"1\")"));

        // document.createElement('style')
        Assert.Equal("createElement('style')", MatchJsViolation("document.createElement(\"style\")"));
        Assert.Null(MatchJsViolation("document.createElement(\"div\")"));

        // insertRule / addRule; harmless API names like insertRow must not match
        Assert.Equal("insertRule/addRule", MatchJsViolation("sheet.insertRule(\".x{}\");"));
        Assert.Equal("insertRule/addRule", MatchJsViolation("sheet.addRule(\".x\", \"color:red\");"));
        Assert.Null(MatchJsViolation("table.insertRow(0);"));

        // harmless code must not fire at all
        Assert.Null(MatchJsViolation("el.classList.add(\"is-drag-over\");"));
        Assert.Null(MatchJsViolation("a.setAttribute(\"hidden\", \"\");"));
    }

    /// <summary>
    /// Hash registration self-test: the two plan-mandated JavaScript exception lines must exist
    /// exactly once in their files, so a renamed loading-bar property or a changed bridge line
    /// forces an explicit, reviewable guard update in the same commit.
    /// </summary>
    [Fact]
    public void JavaScriptExceptionLines_ArePresentExactlyOnce()
    {
        var repoRoot = GetRepoRoot();
        foreach (var pair in JsExceptionLineHashes)
        {
            var filePath = Path.Combine(repoRoot, pair.Key.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(filePath), $"Expected JavaScript file missing: {pair.Key}");
            var hashes = File.ReadAllLines(filePath).Select(HashLine).ToList();
            foreach (var exceptionHash in pair.Value)
            {
                var occurrences = hashes.Count(h => h == exceptionHash);
                Assert.True(
                    occurrences == 1,
                    $"The registered exception line {exceptionHash} must occur exactly once in {pair.Key} "
                    + $"but occurs {occurrences} times. Update the hash in the same commit that changes the line.");
            }
        }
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

        Assert.Matches(SetAttributeStyle, "el.setAttribute('style', 'color:red')");
        Assert.Matches(CssText, "el.style.cssText = \"color:red\"");
        Assert.Matches(CreateElementStyle, "document.createElement('style')");
        Assert.Matches(CreateElementStyle, "document.createElement(\"style\")");
        Assert.Matches(InsertRule, "sheet.insertRule('.x{}')");
        Assert.DoesNotMatch(InsertRule, "table.insertRow(0)");
    }

    private static Dictionary<string, int> CountInlineStyleArtifacts(string repoRoot)
    {
        var actual = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var file in EnumerateFiles(Path.Combine(repoRoot, "FinanceManager.Web"), "*.razor", "*.cs"))
        {
            var relative = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
            var text = File.ReadAllText(file);
            var count = StyleAttribute.Matches(text).Count + RenderTreeStyle.Matches(text).Count;

            if (string.Equals(relative, BudgetReportExportServicePath, StringComparison.Ordinal))
            {
                count -= CountExemptedOpenXmlMatches(text);
            }

            if (count > 0)
            {
                actual[relative] = count;
            }
        }

        return actual;
    }

    /// <summary>
    /// Counts the <c>style=</c> regex matches of a file text that sit on a hash-registered
    /// OpenXML exception line. Matches are attributed to lines by the line number of their
    /// start index; the exception lines are single-line statements, so this attribution is exact.
    /// </summary>
    /// <param name="text">The complete source text to inspect.</param>
    /// <returns>The number of matches attributed to registered OpenXML exception lines.</returns>
    private static int CountExemptedOpenXmlMatches(string text)
    {
        var exempted = 0;
        var index = 0;
        foreach (var rawLine in SplitLinesWithEndings(text))
        {
            var line = rawLine.TrimEnd('\r', '\n');
            var isExceptionLine = OpenXmlExceptionLineHashes.Contains(HashLine(line));
            if (isExceptionLine)
            {
                var lineStart = index;
                var lineEnd = index + rawLine.Length;
                foreach (Match match in StyleAttribute.Matches(text))
                {
                    if (match.Index >= lineStart && match.Index < lineEnd)
                    {
                        exempted++;
                    }
                }
            }

            index += rawLine.Length;
        }

        return exempted;
    }

    private static IEnumerable<string> SplitLinesWithEndings(string text)
    {
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                yield return text[start..(i + 1)];
                start = i + 1;
            }
        }

        if (start < text.Length)
        {
            yield return text[start..];
        }
    }

    private static string HashLine(string line)
    {
        var bytes = Encoding.UTF8.GetBytes(line);
        return Convert.ToHexStringLower(SHA256.HashData(bytes));
    }

    private static Dictionary<string, HashSet<string>> LoadJsBaseline(string repoRoot)
    {
        var baselinePath = Path.Combine(
            repoRoot,
            "FinanceManager.Tests",
            "Web",
            "Security",
            "csp-inline-js-baseline.json");

        using var document = JsonDocument.Parse(File.ReadAllText(baselinePath));
        var result = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.GetProperty("files").EnumerateObject())
        {
            result[property.Name] = property.Value
                .EnumerateArray()
                .Select(element => element.GetString()!)
                .ToHashSet(StringComparer.Ordinal);
        }

        return result;
    }

    private static string? MatchJsViolation(string line)
    {
        // cssText is classified first: a cssText assignment also matches the generic
        // property-assignment shape, but the more specific classification must win.
        if (JsCssText.IsMatch(line))
        {
            return "cssText";
        }

        if (JsStyleSetProperty.IsMatch(line))
        {
            return "style.setProperty";
        }

        if (JsStylePropertyAssignment.IsMatch(line) || JsStyleIndexAssignment.IsMatch(line))
        {
            return "style property assignment";
        }

        if (SetAttributeStyle.IsMatch(line))
        {
            return "setAttribute('style')";
        }

        if (CreateElementStyle.IsMatch(line))
        {
            return "createElement('style')";
        }

        if (InsertRule.IsMatch(line))
        {
            return "insertRule/addRule";
        }

        return null;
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
