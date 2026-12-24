using System.Text;
using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Architecture;

/// <summary>
/// Static regression guard for issue #705: every Chromium browser start in the E2E project must go
/// through the single central helper <c>FinanceManager.Tests.E2E/Infrastructure/BrowserLaunchHelper.cs</c>,
/// which is the only place allowed to invoke Playwright's launch methods and which must pass
/// <c>--disable-custom-jumplist</c> and <c>--test-type</c> so Windows test runs no longer flood
/// <c>%AppData%\Microsoft\Windows\Recent\CustomDestinations</c> with jumplist artifacts of temporary
/// browser profiles. The guard scans file contents after stripping C# comments (a fake
/// implementation inside a block comment must never count as a real one) and applies two rules:
/// rule A (exclusivity) forbids launch invocations — matched full-text and whitespace-tolerant by
/// the regex <c>Launch(?:PersistentContext)?Async\s*\(</c>, so <c>LaunchAsync (options)</c> with a
/// space is caught as well — in every <c>*.cs</c> file under <c>FinanceManager.Tests.E2E</c> except
/// the one whitelisted helper file, and rule B (structure) requires the helper file to declare the
/// constants <c>DisableCustomJumplistArgument</c> with exactly the value
/// <c>--disable-custom-jumplist</c> and <c>TestTypeArgument</c> with exactly the value
/// <c>--test-type</c> <em>and</em> to actually assign both constants to <c>options.Args</c> as the
/// first two elements of one shared array initializer expression
/// (<c>options.Args = new[] { DisableCustomJumplistArgument, TestTypeArgument [, ...] }</c> —
/// additional elements after the second are permitted; separate assignments or a reversed order
/// fail). The order is pinned because the issue contract requires
/// <c>--disable-custom-jumplist</c> as the first central chromium arg entry. The scan is not
/// circular because the public helper method is named <c>LaunchBrowserAsync</c> — the launch
/// regex requires "Launch" to be followed directly by "Async" (or "PersistentContextAsync"), so
/// the helper call never matches.
/// </summary>
/// <remarks>
/// Evidence base for <c>--test-type</c>, kept deliberately precise:
/// <list type="bullet">
/// <item>Chromium (source-proven): in Chromium HEAD, <c>JumpListUpdater::IsEnabled()</c> in
/// <c>chrome/browser/jumplist_updater_win.cc</c> is suppressed by <c>switches::kTestType</c> — see
/// https://chromium.googlesource.com/chromium/chromium/+/HEAD/chrome/browser/jumplist_updater_win.cc</item>
/// <item>msedge (proprietary): no source verification is possible; the suppression is an
/// empirical local observation that must be re-evidenced with Edge version and date in the final
/// test-results.md of the issue #705 verification.</item>
/// <item>Accepted side effects: <c>--test-type</c> changes further test-oriented behavior in
/// Chromium (among others test infobars are suppressed and shutdown behavior is influenced). This
/// is consciously accepted because every affected path is pure test/screenshot/diagnostic
/// automation that never launches a production browser.</item>
/// </list>
/// Accepted residual coverage — deliberately not scanned: browser starts outside
/// <c>FinanceManager.Tests.E2E</c> (e.g. future Playwright usage in <c>tools/</c>) are not covered;
/// a repository-wide search at implementation time showed none exist. If Playwright is introduced
/// in additional projects, the scan scope must be extended. <c>bin/</c> and <c>obj/</c> directories
/// are excluded because generated files are not source. Alias-style indirection inside C# is not a
/// realistic bypass because the scan covers every <c>*.cs</c> file in the project, including new
/// ones. The comment stripper is a simple state machine (line comments, block comments, regular/
/// verbatim strings, char literals); it is not a full parser — interpolated-string holes containing
/// comment-like sequences inside nested string literals are a documented residual imprecision.
/// <para>
/// Why structural instead of behavioral here: the behavior-near tests (<c>BrowserLaunchHelperTests</c>,
/// which execute <c>CreateOptions</c> and assert the resulting <c>Args</c>) deliberately stay in the
/// E2E project, because the helper is <c>internal</c> to <c>FinanceManager.Tests.E2E</c> and a project
/// reference from <c>FinanceManager.Tests</c> to it would close a reference cycle
/// (<c>FinanceManager.Tests.E2E</c> → <c>FinanceManager.Tests.Integration</c> → <c>FinanceManager.Tests</c>).
/// The E2E CI lane is <c>continue-on-error</c>, so this guard — running in the blocking
/// <c>FinanceManager.Tests</c> lane — carries the structural enforcement: it pins both the constant
/// declaration and its actual assignment to <c>options.Args</c> in one shared initializer with a
/// pinned first-two-element order.
/// </para>
/// </remarks>
public sealed class ChromiumLaunchGuardTests
{
    private const string E2eProjectName = "FinanceManager.Tests.E2E";
    private const string HelperRelativePath = "Infrastructure/BrowserLaunchHelper.cs";
    private const string JumplistSwitch = "--disable-custom-jumplist";
    private const string TestTypeSwitch = "--test-type";

    /// <summary>
    /// Matches the constant declaration <c>DisableCustomJumplistArgument = "--disable-custom-jumplist"</c>
    /// with arbitrary whitespace around the equals sign (single or multi-line formatting).
    /// </summary>
    /// <value>Compiled whitespace-tolerant pattern for the jumplist constant declaration.</value>
    private static readonly Regex ConstantDeclarationPattern = new(
        @"DisableCustomJumplistArgument\s*=\s*""--disable-custom-jumplist""",
        RegexOptions.Compiled);

    /// <summary>
    /// Matches the constant declaration <c>TestTypeArgument = "--test-type"</c>
    /// with arbitrary whitespace around the equals sign (single or multi-line formatting).
    /// </summary>
    /// <value>Compiled whitespace-tolerant pattern for the test-type constant declaration.</value>
    private static readonly Regex TestTypeConstantDeclarationPattern = new(
        @"TestTypeArgument\s*=\s*""--test-type""",
        RegexOptions.Compiled);

    /// <summary>
    /// Matches one shared array assignment <c>options.Args = new[] { ... }</c> whose initializer
    /// has <c>DisableCustomJumplistArgument</c> as its first element and <c>TestTypeArgument</c>
    /// as its second element, in exactly this order. Additional elements after the second are
    /// permitted (the trailing <c>[,}]</c> alternative), but separate assignments per constant or
    /// a reversed order are rejected. The nested-brace-free shape of a plain identifier/literal
    /// initializer makes the simple scan sound.
    /// </summary>
    /// <value>Compiled pattern enforcing one shared, order-pinned args array assignment.</value>
    private static readonly Regex SharedArgsAssignmentPattern = new(
        @"options\.Args\s*=\s*new\s*\[\s*\]\s*\{\s*DisableCustomJumplistArgument\s*,\s*TestTypeArgument\s*[,}]",
        RegexOptions.Compiled);

    /// <summary>
    /// Full-text, whitespace-tolerant launch invocation pattern: matches <c>LaunchAsync(</c>,
    /// <c>LaunchAsync (</c>, <c>LaunchPersistentContextAsync(</c> and
    /// <c>LaunchPersistentContextAsync (</c>, but not <c>LaunchBrowserAsync(</c> — after "Launch"
    /// the regex requires either "Async" or "PersistentContextAsync" directly, and "Browser" fits
    /// neither branch.
    /// </summary>
    /// <value>Compiled whitespace-tolerant pattern for direct launch invocations.</value>
    private static readonly Regex LaunchInvocationPattern = new(
        @"Launch(?:PersistentContext)?Async\s*\(",
        RegexOptions.Compiled);

    /// <summary>
    /// Verifies that launch invocations matching <c>Launch(?:PersistentContext)?Async\s*\(</c>
    /// appear exclusively in the central helper file <c>Infrastructure/BrowserLaunchHelper.cs</c>
    /// of the E2E project. The scan runs on comment-stripped full text (not line literals), so
    /// invocations with whitespace before the parenthesis are caught while occurrences inside
    /// comments are not reported. Any additional occurrence — including occurrences in new or
    /// future files — fails the test with file and line information.
    /// </summary>
    [Fact]
    public void LaunchLiterals_ShouldAppearOnlyInCentralBrowserLaunchHelper()
    {
        var repoRoot = GetRepoRoot();
        var e2eRoot = Path.Combine(repoRoot, E2eProjectName);
        var violations = new List<string>();

        foreach (var file in EnumerateSourceFiles(e2eRoot, "*.cs"))
        {
            var relativePath = Path.GetRelativePath(e2eRoot, file).Replace(Path.DirectorySeparatorChar, '/');
            if (string.Equals(relativePath, HelperRelativePath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var stripped = StripComments(File.ReadAllText(file));
            foreach (Match match in LaunchInvocationPattern.Matches(stripped))
            {
                var line = 1 + CountNewlines(stripped, match.Index);
                var lineText = GetLineText(stripped, match.Index).Trim();
                violations.Add($"{Path.Combine(E2eProjectName, relativePath)}:{line}: {lineText}");
            }
        }

        Assert.True(
            violations.Count == 0,
            "Direct Playwright launches are forbidden outside the central helper "
            + "Infrastructure/BrowserLaunchHelper.cs (issue #705 — every Chromium start must carry "
            + "--disable-custom-jumplist; call BrowserLaunchHelper.LaunchBrowserAsync instead):"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Verifies that the central helper file exists and structurally wires the jumplist suppression
    /// after comment stripping: the constants <c>DisableCustomJumplistArgument</c> and
    /// <c>TestTypeArgument</c> must be declared with exactly the values
    /// <c>--disable-custom-jumplist</c> and <c>--test-type</c>, and both must actually be assigned
    /// to <c>options.Args</c> as the first two elements — in this order — of one shared array
    /// initializer (additional elements after the second are permitted). A mere textual occurrence,
    /// separate per-constant assignments, a reversed order or a fake implementation inside a block
    /// comment all fail this blocking guard.
    /// </summary>
    [Fact]
    public void CentralBrowserLaunchHelper_ShouldDeclareAndAssignDisableCustomJumplistArgument()
    {
        var repoRoot = GetRepoRoot();
        var helperPath = Path.Combine(repoRoot, E2eProjectName, "Infrastructure", "BrowserLaunchHelper.cs");

        Assert.True(
            File.Exists(helperPath),
            $"The central browser launch helper is missing: {helperPath} "
            + "(issue #705 requires a single launch path carrying --disable-custom-jumplist).");

        var content = StripComments(File.ReadAllText(helperPath));

        Assert.True(
            ConstantDeclarationPattern.IsMatch(content),
            "The central browser launch helper must declare the constant DisableCustomJumplistArgument "
            + $"with exactly the value \"{JumplistSwitch}\".");

        Assert.True(
            TestTypeConstantDeclarationPattern.IsMatch(content),
            "The central browser launch helper must declare the constant TestTypeArgument "
            + $"with exactly the value \"{TestTypeSwitch}\" — in Chromium HEAD the Windows jumplist "
            + "updater is source-proven to be gated on switches::kTestType "
            + "(chrome/browser/jumplist_updater_win.cc), so --disable-custom-jumplist alone no "
            + "longer suppresses the CustomDestinations artifacts there.");

        Assert.True(
            SharedArgsAssignmentPattern.IsMatch(content),
            "The central browser launch helper must assign both constants to the launch options as "
            + "the first two elements of one shared initializer "
            + "options.Args = new[] { DisableCustomJumplistArgument, TestTypeArgument [, ...] } — "
            + "separate assignments, a reversed order, a textual occurrence without the assignment "
            + "or a fake implementation inside a comment are not sufficient.");
    }

    /// <summary>
    /// Self-test for the structural rule B patterns: mutated helper fixtures must be rejected when
    /// the assignment is dropped, split into separate per-constant assignments, reversed in order,
    /// or hidden inside a block comment, while the correctly wired shape — including multi-line
    /// formatting variants and additional trailing elements — must be accepted. Pure regex fixture
    /// checks on comment-stripped text; no file mutation is performed.
    /// </summary>
    [Fact]
    public void StructuralPatterns_ShouldRejectMutatedFixtureWithoutArgsAssignment()
    {
        var mutatedWithoutAssignment = """
            internal const string DisableCustomJumplistArgument = "--disable-custom-jumplist";
            internal const string TestTypeArgument = "--test-type";

            internal static BrowserTypeLaunchOptions CreateOptions(bool headless)
            {
                // regression: assignment dropped, constants still present
                return new BrowserTypeLaunchOptions { Headless = headless };
            }
            """;

        Assert.True(
            ConstantDeclarationPattern.IsMatch(StripComments(mutatedWithoutAssignment)),
            "Fixture sanity check failed: the constant declaration must still match in the mutated fixture.");
        Assert.False(
            SharedArgsAssignmentPattern.IsMatch(StripComments(mutatedWithoutAssignment)),
            "A mutated helper that drops the options.Args assignment must be rejected by the structural guard.");

        // Bypass vector: the complete implementation hidden inside a block comment must not count.
        var mutatedFakeImplementationInComment = """
            internal static BrowserTypeLaunchOptions CreateOptions(bool headless)
            {
                var options = new BrowserTypeLaunchOptions { Headless = headless };
                return options;
            }
            /*
            internal const string DisableCustomJumplistArgument = "--disable-custom-jumplist";
            internal const string TestTypeArgument = "--test-type";
            options.Args = new[] { DisableCustomJumplistArgument, TestTypeArgument };
            */
            """;

        var strippedFake = StripComments(mutatedFakeImplementationInComment);
        Assert.False(
            ConstantDeclarationPattern.IsMatch(strippedFake),
            "A constant declaration inside a block comment must be stripped and rejected.");
        Assert.False(
            SharedArgsAssignmentPattern.IsMatch(strippedFake),
            "A fake options.Args assignment inside a block comment must be stripped and rejected.");

        // Bypass vector: separate per-constant assignments — no single initializer carries both.
        var mutatedSeparateAssignments = """
            internal const string DisableCustomJumplistArgument = "--disable-custom-jumplist";
            internal const string TestTypeArgument = "--test-type";
            options.Args = new[] { TestTypeArgument };
            options.Args = new[] { DisableCustomJumplistArgument };
            """;

        Assert.False(
            SharedArgsAssignmentPattern.IsMatch(StripComments(mutatedSeparateAssignments)),
            "Separate per-constant assignments without one shared initializer must be rejected.");

        // Bypass vector: reversed order — the issue contract pins --disable-custom-jumplist first.
        var mutatedReversedOrder = """
            internal const string DisableCustomJumplistArgument = "--disable-custom-jumplist";
            internal const string TestTypeArgument = "--test-type";
            options.Args = new[] { TestTypeArgument, DisableCustomJumplistArgument };
            """;

        Assert.False(
            SharedArgsAssignmentPattern.IsMatch(StripComments(mutatedReversedOrder)),
            "A reversed initializer order (TestTypeArgument first) must be rejected.");

        // Regression vector of the issue #705 test failure: the args array keeps only the legacy
        // --disable-custom-jumplist switch while --test-type is missing.
        var mutatedWithoutTestType = """
            internal const string DisableCustomJumplistArgument = "--disable-custom-jumplist";
            options.Args = new[] { DisableCustomJumplistArgument };
            """;

        var strippedWithoutTestType = StripComments(mutatedWithoutTestType);
        Assert.False(
            TestTypeConstantDeclarationPattern.IsMatch(strippedWithoutTestType),
            "A helper missing the TestTypeArgument constant declaration must be rejected.");
        Assert.False(
            SharedArgsAssignmentPattern.IsMatch(strippedWithoutTestType),
            "A helper whose args array lacks TestTypeArgument as second element must be rejected.");

        var correctShapes = new[]
        {
            """
            internal const string DisableCustomJumplistArgument = "--disable-custom-jumplist";
            internal const string TestTypeArgument = "--test-type";
            options.Args = new[] { DisableCustomJumplistArgument, TestTypeArgument };
            """,
            // multi-line formatting variant
            """
            internal const string DisableCustomJumplistArgument =
                "--disable-custom-jumplist";
            internal const string TestTypeArgument =
                "--test-type";
            options.Args = new[]
            {
                DisableCustomJumplistArgument,
                TestTypeArgument
            };
            """,
            // additional elements after the pinned first two are permitted
            """
            internal const string DisableCustomJumplistArgument = "--disable-custom-jumplist";
            internal const string TestTypeArgument = "--test-type";
            options.Args = new[] { DisableCustomJumplistArgument, TestTypeArgument, "--some-extra" };
            """
        };

        foreach (var shape in correctShapes)
        {
            var stripped = StripComments(shape);
            Assert.True(
                ConstantDeclarationPattern.IsMatch(stripped),
                $"The constant declaration pattern must match the correctly wired shape:{Environment.NewLine}{shape}");
            Assert.True(
                TestTypeConstantDeclarationPattern.IsMatch(stripped),
                $"The test-type constant declaration pattern must match the correctly wired shape:{Environment.NewLine}{shape}");
            Assert.True(
                SharedArgsAssignmentPattern.IsMatch(stripped),
                $"The shared assignment pattern must match the correctly wired shape:{Environment.NewLine}{shape}");
        }
    }

    /// <summary>
    /// Self-test for the launch invocation regex: it must match real Playwright launch calls —
    /// including the whitespace variant <c>LaunchAsync (options)</c> — while the sanctioned central
    /// helper call <c>BrowserLaunchHelper.LaunchBrowserAsync(</c> must produce no match, and
    /// occurrences inside comments must vanish after stripping.
    /// </summary>
    [Fact]
    public void GuardLiterals_ShouldMatchViolationVectors_AndRejectHelperCalls()
    {
        var violations = new[]
        {
            "return await browserType.LaunchAsync(opts);",
            "_browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });",
            "var context = await browserType.LaunchPersistentContextAsync(dir, options);",
            // whitespace before the parenthesis is valid C# and must still be caught
            "return await browserType.LaunchAsync (options);",
            "var context = await browserType.LaunchPersistentContextAsync (dir, options);"
        };

        foreach (var violation in violations)
        {
            Assert.True(
                LaunchInvocationPattern.IsMatch(StripComments(violation)),
                $"The launch invocation regex did not match the violation vector: {violation}");
        }

        var allowed = new[]
        {
            "var browser = await BrowserLaunchHelper.LaunchBrowserAsync(_playwright!, engine);",
            "await BrowserLaunchHelper.LaunchBrowserAsync(playwright, PlaywrightBrowserEngine.Chromium, headless: true, channel: null);",
            "// var browser = await browserType.LaunchAsync(options); — commented-out code must not be reported",
            "/* var browser = await browserType.LaunchAsync(options); */"
        };

        foreach (var line in allowed)
        {
            Assert.False(
                LaunchInvocationPattern.IsMatch(StripComments(line)),
                $"The launch invocation regex matched a sanctioned or commented construct: {line}");
        }
    }

    /// <summary>
    /// Self-test for the comment stripper: line and block comments are removed, real string
    /// literals (regular, verbatim, with escapes) survive intact, and newline positions are
    /// preserved so line numbers in violation reports stay correct.
    /// </summary>
    [Fact]
    public void StripComments_ShouldPreserveStringsAndRemoveComments()
    {
        const string source = "var url = \"http://example.com//not-a-comment\"; // real comment\n"
            + "var verbatim = @\"c:\\temp\\no escape\n\"; /* block\ncomment */ var after = 1;\n"
            + "var escaped = \"a\\\"b//c\"; var ch = '/';";

        var stripped = StripComments(source);

        Assert.Contains("\"http://example.com//not-a-comment\"", stripped);
        Assert.Contains("@\"c:\\temp\\no escape\n\"", stripped);
        Assert.Contains("\"a\\\"b//c\"", stripped);
        Assert.Contains("'/'", stripped);
        Assert.Contains("var after = 1;", stripped);
        Assert.DoesNotContain("real comment", stripped);
        Assert.DoesNotContain("block", stripped.Replace("var", string.Empty));
    }

    /// <summary>
    /// Removes C# line comments (<c>//</c>) and block comments (<c>/* ... */</c>) from source text
    /// with a small state machine that respects regular string literals (with backslash escapes),
    /// verbatim string literals (<c>@"..."</c> with doubled-quote escapes, including the
    /// interpolated verbatim forms <c>$@"..."</c>/<c>@$"..."</c>) and char literals, so comment
    /// markers inside string literals are not stripped and code inside comments is. Comment
    /// characters are replaced by spaces while newlines are preserved, so line numbers of the
    /// original file remain valid. This is deliberately not a full parser: comment-like sequences
    /// inside nested string literals of interpolated-string holes are a documented residual
    /// imprecision.
    /// </summary>
    /// <param name="source">The complete C# source text whose comments are to be stripped.</param>
    /// <returns>The source text with comment characters replaced by spaces; newlines are preserved.</returns>
    private static string StripComments(string source)
    {
        var builder = new StringBuilder(source.Length);
        var i = 0;
        var length = source.Length;

        while (i < length)
        {
            var current = source[i];

            // Line comment: blank out until (but excluding) the newline.
            if (current == '/' && i + 1 < length && source[i + 1] == '/')
            {
                builder.Append("  ");
                i += 2;
                while (i < length && source[i] != '\n')
                {
                    if (source[i] != '\r')
                    {
                        builder.Append(' ');
                    }

                    i++;
                }

                continue;
            }

            // Block comment: blank out until the closing delimiter, preserving newlines.
            if (current == '/' && i + 1 < length && source[i + 1] == '*')
            {
                builder.Append("  ");
                i += 2;
                while (i < length)
                {
                    if (source[i] == '*' && i + 1 < length && source[i + 1] == '/')
                    {
                        builder.Append("  ");
                        i += 2;
                        break;
                    }

                    builder.Append(source[i] is '\n' or '\r' ? source[i] : ' ');
                    i++;
                }

                continue;
            }

            // Verbatim string (@"..." / $@"..." / @$"..."): only doubled quotes escape.
            if (current == '"' && IsVerbatimStringPrefix(source, i))
            {
                builder.Append(current);
                i++;
                while (i < length)
                {
                    builder.Append(source[i]);
                    if (source[i] == '"')
                    {
                        if (i + 1 < length && source[i + 1] == '"')
                        {
                            builder.Append(source[i + 1]);
                            i += 2;
                            continue;
                        }

                        i++;
                        break;
                    }

                    i++;
                }

                continue;
            }

            // Regular string literal: backslash escapes the next character.
            if (current == '"')
            {
                builder.Append(current);
                i++;
                while (i < length)
                {
                    builder.Append(source[i]);
                    if (source[i] == '\\' && i + 1 < length)
                    {
                        builder.Append(source[i + 1]);
                        i += 2;
                        continue;
                    }

                    if (source[i] == '"')
                    {
                        i++;
                        break;
                    }

                    i++;
                }

                continue;
            }

            // Char literal: backslash escapes the next character.
            if (current == '\'')
            {
                builder.Append(current);
                i++;
                while (i < length)
                {
                    builder.Append(source[i]);
                    if (source[i] == '\\' && i + 1 < length)
                    {
                        builder.Append(source[i + 1]);
                        i += 2;
                        continue;
                    }

                    if (source[i] == '\'')
                    {
                        i++;
                        break;
                    }

                    i++;
                }

                continue;
            }

            builder.Append(current);
            i++;
        }

        return builder.ToString();
    }

    /// <summary>
    /// Determines whether a quote at position <paramref name="quoteIndex"/> opens a verbatim
    /// string by inspecting the immediately preceding characters: an <c>@</c> directly in front of
    /// the quote (optionally with a <c>$</c> in either order) marks the verbatim form.
    /// </summary>
    /// <param name="source">The complete C# source text that contains the quote.</param>
    /// <param name="quoteIndex">The zero-based index of the quote character to inspect.</param>
    /// <returns><see langword="true"/> when the quote opens a verbatim string; otherwise <see langword="false"/>.</returns>
    private static bool IsVerbatimStringPrefix(string source, int quoteIndex)
    {
        var index = quoteIndex - 1;
        var sawAt = false;
        var sawDollar = false;
        while (index >= 0 && (source[index] is '@' or '$'))
        {
            if (source[index] == '@')
            {
                if (sawAt)
                {
                    break;
                }

                sawAt = true;
            }
            else
            {
                if (sawDollar)
                {
                    break;
                }

                sawDollar = true;
            }

            index--;
        }

        return sawAt;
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

    private static string GetLineText(string text, int index)
    {
        var start = text.LastIndexOf('\n', index);
        start = start < 0 ? 0 : start + 1;
        var end = text.IndexOf('\n', index);
        if (end < 0)
        {
            end = text.Length;
        }

        return text.Substring(start, end - start).TrimEnd('\r');
    }

    private static IEnumerable<string> EnumerateSourceFiles(string root, params string[] patterns)
    {
        return patterns.SelectMany(pattern => Directory
                .EnumerateFiles(root, pattern, SearchOption.AllDirectories))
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
