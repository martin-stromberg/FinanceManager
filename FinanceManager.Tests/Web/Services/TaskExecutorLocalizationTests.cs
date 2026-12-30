using System.Globalization;
using System.Resources;
using System.Xml.Linq;
using Xunit;

namespace FinanceManager.Tests.Web.Services;

/// <summary>
/// Guards the localization wiring of the background task executors (review finding: the
/// <c>BackupRestoreTaskExecutor</c> resolved its <c>BR_*</c> progress texts through the Pages
/// localizer although the texts live in the executor resource file, so the raw key names reached
/// the status display; the same error class existed for the booking and classification executors).
/// The tests pin the project pattern of the already correct executors: an executor with a
/// dedicated resource file <c>Resources/Services/&lt;Executor&gt;.*.resx</c> must inject the
/// localizer typed on itself, every consumed key must exist in German and English, and the
/// compiled resources must resolve at runtime through the same resource base name the
/// <c>ResourceManagerStringLocalizerFactory</c> uses with <c>ResourcesPath = "Resources"</c>.
/// </summary>
public sealed class TaskExecutorLocalizationTests
{
    private static readonly string[] ExecutorsWithOwnResources =
    [
        "BackupRestoreTaskExecutor",
        "BookingTaskExecutor",
        "ClassificationTaskExecutor",
        "DemoDataTaskExecutor",
        "PostingTypeReevaluationTaskExecutor"
    ];

    private static string RepoRoot
    {
        get
        {
            // the test assembly sits in FinanceManager.Tests/bin/...; walk up to the repository root
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "FinanceManager.sln")))
            {
                dir = dir.Parent;
            }
            Assert.True(dir != null, "repository root not found");
            return dir!.FullName;
        }
    }

    private static Dictionary<string, string> ReadResources(string path)
    {
        var doc = XDocument.Load(path);
        return doc.Root!.Elements("data")
            .Where(e => e.Attribute("name") != null)
            .ToDictionary(e => e.Attribute("name")!.Value, e => e.Element("value")?.Value ?? string.Empty);
    }

    /// <summary>
    /// Every executor with a dedicated resource file must inject <c>IStringLocalizer</c> typed on
    /// itself — not the Pages localizer — because only the own-type localizer resolves the
    /// executor resource base name.
    /// </summary>
    [Fact]
    public void ExecutorsWithOwnResources_ShouldInjectOwnTypeLocalizer()
    {
        foreach (var executor in ExecutorsWithOwnResources)
        {
            var sourcePath = Path.Combine(RepoRoot, "FinanceManager.Web", "Services", executor + ".cs");
            Assert.True(File.Exists(sourcePath), $"executor source missing: {sourcePath}");
            var source = File.ReadAllText(sourcePath);
            Assert.Contains($"IStringLocalizer<{executor}>", source);
        }
    }

    /// <summary>
    /// Every progress key consumed by an executor must exist with a non-empty text in both the
    /// German and the English executor resource file. The extraction deliberately matches the key
    /// at the opening of the indexer — independent of any format arguments following the key —
    /// because the majority of the progress texts is parameterized (for example
    /// <c>_localizer["BK_ErrorEntry", entry.Id]</c>); a pattern requiring the closing bracket
    /// immediately after the key would silently drop exactly those keys from the guard.
    /// </summary>
    [Fact]
    public void ExecutorKeys_ShouldExistInGermanAndEnglishResources()
    {
        foreach (var executor in ExecutorsWithOwnResources)
        {
            var sourcePath = Path.Combine(RepoRoot, "FinanceManager.Web", "Services", executor + ".cs");
            var source = File.ReadAllText(sourcePath);
            var keys = System.Text.RegularExpressions.Regex.Matches(source, "_localizer\\[\\s*\"([A-Za-z0-9_]+)\"")
                .Select(m => m.Groups[1].Value)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            Assert.NotEmpty(keys);

            // guard against a silently narrowing extraction: every literal indexer call on the
            // executor localizer must have been captured above, whether parameterized or not
            var allIndexerCalls = System.Text.RegularExpressions.Regex.Matches(source, "_localizer\\[").Count;
            Assert.Equal(allIndexerCalls, System.Text.RegularExpressions.Regex.Matches(source, "_localizer\\[\\s*\"[A-Za-z0-9_]+\"\\s*[,\\]]").Count);

            var german = ReadResources(Path.Combine(RepoRoot, "FinanceManager.Web", "Resources", "Services", executor + ".de.resx"));
            var english = ReadResources(Path.Combine(RepoRoot, "FinanceManager.Web", "Resources", "Services", executor + ".en.resx"));
            foreach (var key in keys)
            {
                Assert.True(german.TryGetValue(key, out var de) && !string.IsNullOrWhiteSpace(de), $"{executor}: key {key} missing in de resource");
                Assert.True(english.TryGetValue(key, out var en) && !string.IsNullOrWhiteSpace(en), $"{executor}: key {key} missing in en resource");
            }
        }
    }

    /// <summary>
    /// The compiled executor resources must resolve at runtime through the same resource base name
    /// (<c>FinanceManager.Web.Resources.Services.&lt;Executor&gt;</c>) that the productive
    /// <c>ResourceManagerStringLocalizerFactory</c> computes for the own-type localizer with
    /// <c>ResourcesPath = "Resources"</c>. A missing or mismatched satellite resource would make
    /// the localizer fall back to the raw key names — exactly the reviewed defect.
    /// </summary>
    [Fact]
    public void ExecutorResources_ShouldResolveAtRuntimeForGermanAndEnglish()
    {
        var webAssembly = typeof(FinanceManager.Web.Pages).Assembly;
        foreach (var executor in ExecutorsWithOwnResources)
        {
            var baseName = $"FinanceManager.Web.Resources.Services.{executor}";
            var resourceManager = new ResourceManager(baseName, webAssembly);
            foreach (var culture in new[] { new CultureInfo("de"), new CultureInfo("en") })
            {
                using var set = resourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: true);
                Assert.True(set != null, $"{executor}: no compiled resource set for culture {culture.Name} (base name {baseName})");
            }
        }
    }

    /// <summary>
    /// Parameterized progress keys must resolve at runtime to a real text whose placeholders can
    /// actually be formatted with the argument count the executor passes (review finding: the
    /// parameterized keys make up most of the booking and classification progress texts, so a
    /// guard limited to unparameterized keys would miss a regression exactly there). The sample
    /// arguments are pinned to the call sites of the executors.
    /// </summary>
    [Fact]
    public void ParameterizedExecutorKeys_ShouldResolveAndFormatAtRuntime()
    {
        var webAssembly = typeof(FinanceManager.Web.Pages).Assembly;
        var cases = new[]
        {
            // executor, key, sample argument count at the call site
            ("BookingTaskExecutor", "BK_Progress", 2),
            ("BookingTaskExecutor", "BK_ErrorEntry", 1),
            ("BookingTaskExecutor", "BK_WarnDraft", 1),
            ("ClassificationTaskExecutor", "CL_Progress", 2),
            ("ClassificationTaskExecutor", "CL_Error", 1),
            ("PostingTypeReevaluationTaskExecutor", "PTR_Progress", 2),
            ("PostingTypeReevaluationTaskExecutor", "PTR_Completed", 1),
        };
        foreach (var (executor, key, argCount) in cases)
        {
            var resourceManager = new ResourceManager($"FinanceManager.Web.Resources.Services.{executor}", webAssembly);
            foreach (var culture in new[] { new CultureInfo("de"), new CultureInfo("en") })
            {
                var value = resourceManager.GetString(key, culture);
                Assert.True(!string.IsNullOrWhiteSpace(value), $"{executor}: key {key} did not resolve for culture {culture.Name}");
                Assert.NotEqual(key, value);
                var args = Enumerable.Range(1, argCount).Select(i => (object)i).ToArray();
                var formatted = string.Format(CultureInfo.InvariantCulture, value!, args);
                Assert.DoesNotContain("{0}", formatted, StringComparison.Ordinal);
            }
        }
    }

    /// <summary>
    /// The restore executor progress keys must not resolve to the raw key name: for both supported
    /// cultures the compiled resource delivers a real text for every <c>BR_*</c> key the executor
    /// reports to the status panel.
    /// </summary>
    [Fact]
    public void BackupRestoreProgressKeys_ShouldResolveToRealTexts()
    {
        var webAssembly = typeof(FinanceManager.Web.Pages).Assembly;
        var resourceManager = new ResourceManager("FinanceManager.Web.Resources.Services.BackupRestoreTaskExecutor", webAssembly);
        var keys = new[] { "BR_NoBackupId", "BR_InvalidPayload", "BR_Start", "BR_ApplyFailed", "BR_Completed", "BR_Canceled" };
        foreach (var culture in new[] { new CultureInfo("de"), new CultureInfo("en") })
        {
            foreach (var key in keys)
            {
                var value = resourceManager.GetString(key, culture);
                Assert.True(!string.IsNullOrWhiteSpace(value), $"key {key} did not resolve for culture {culture.Name}");
                Assert.NotEqual(key, value);
            }
        }
    }
}
