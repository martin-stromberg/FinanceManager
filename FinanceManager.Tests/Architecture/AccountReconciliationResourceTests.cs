using System.Xml.Linq;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Admin;

namespace FinanceManager.Tests.Architecture;

/// <summary>
/// Guards the localization contract of the reconciliation UI: every user-facing key required by the
/// plan exists in German and English, both language files stay parallel, and enum/task type coverage
/// cannot silently fall back to technical member names.
/// </summary>
public sealed class AccountReconciliationResourceTests
{
    private static readonly string[] RequiredKeys =
    [
        "Open",
        "General_Title_AccountReconciliation",
        "General_Title_AccountReconciliationDetails",
        "Ribbon_AccountReconciliationProtocol",
        "Bgt_Type_AccountReconciliation",
        "List_Th_Reconciliation_Account",
        "List_Th_Reconciliation_Source",
        "List_Th_Reconciliation_PreviousBalance",
        "List_Th_Reconciliation_NewBalance",
        "List_Th_Reconciliation_Difference",
        "List_Th_Reconciliation_WrongAggregates",
        "List_Th_Reconciliation_MissingAggregates",
        "List_Th_Reconciliation_SurplusAggregates",
        "List_Th_Reconciliation_UnreadableAggregates",
        "List_Th_Reconciliation_Status",
        "List_Th_Reconciliation_CapturedUtc",
        "List_Th_Reconciliation_DateKind",
        "List_Th_Reconciliation_Period",
        "List_Th_Reconciliation_PeriodStart",
        "List_Th_Reconciliation_Kind",
        "List_Th_Reconciliation_PreviousAmount",
        "List_Th_Reconciliation_NewAmount",
        "Reconciliation_Value_Unreadable",
        "Reconciliation_Value_UnreadableWithRaw",
        "Reconciliation_Value_NotComputable",
        "Reconciliation_Explanation_Unreadable",
        "Reconciliation_Explanation_NotComputable",
        "Reconciliation_EntryContext_Title",
        "Reconciliation_EntryContext_Intro",
        "AccountIntegrity_Hint_Title",
        "AccountIntegrity_Hint_Message",
        "AccountIntegrity_Hint_OpenPostings",
        "Reconciliation_UnnamedAccount",
        "Reconciliation_Aggregates_Empty",
        "Reconciliation_Entry_NotFound",
        "Reconciliation_Summary_Title",
        "Reconciliation_Summary_NoRun",
        "Reconciliation_Summary_Status",
        "Reconciliation_Summary_AccountCount",
        "Reconciliation_Summary_BalanceDeviationCount",
        "Reconciliation_Summary_AggregateDeviationCount",
        "Reconciliation_Summary_UnresolvedAccountCount",
        "Reconciliation_Summary_StartedUtc",
        "Reconciliation_Summary_FinishedUtc",
        "Reconciliation_Summary_CaptureTimeHint",
        "Reconciliation_Summary_NoAccounts",
        "Reconciliation_Summary_LastError",
        "Reconciliation_Summary_UnresolvedAccounts",
        "Reconciliation_Summary_UnresolvedMore",
        "Reconciliation_Summary_UnresolvedNotLoaded",
        "Reconciliation_Summary_InterruptedRestore",
        "Reconciliation_Start",
        "Reconciliation_Progress",
        "Reconciliation_Failed",
        "Reconciliation_Done",
        "Reconciliation_Canceled",
        "Reconciliation_Completed_Title",
        "Reconciliation_Completed_NoDeviations",
        "Reconciliation_Completed_Message",
        "Reconciliation_UnresolvedPart",
        "Reconciliation_InterruptedRestorePart",
        "Reconciliation_Failed_Title",
        "Reconciliation_Failed_Message",
        "Reconciliation_Failed_UnresolvedPart",
        "Reconciliation_Failed_BackupHint",
        "Reconciliation_Interrupted_Title",
        "Reconciliation_Interrupted_Message",
        "AccountIntegrity_Finding_Title",
        "AccountIntegrity_Finding_Message",
        "AccountIntegrity_Finding_UnreadableMessage",
        "AccountIntegrityMonitor_Stalled_Title",
        "AccountIntegrityMonitor_Stalled_Message"
    ];

    /// <summary>
    /// Verifies that every required reconciliation key exists with a non-empty translation in the
    /// neutral fallback as well as in <c>Pages.de.resx</c> and <c>Pages.en.resx</c>.
    /// </summary>
    [Fact]
    public void PagesResources_ShouldContainParallelReconciliationKeysInNeutralGermanAndEnglish()
    {
        var neutral = ReadResources("FinanceManager.Web/Resources/Pages.resx");
        var german = ReadResources("FinanceManager.Web/Resources/Pages.de.resx");
        var english = ReadResources("FinanceManager.Web/Resources/Pages.en.resx");
        var required = RequiredKeys.Concat(GetEnumResourceKeys()).Distinct(StringComparer.Ordinal).ToArray();

        foreach (var key in required)
        {
            Assert.True(neutral.TryGetValue(key, out var neutralValue) && !string.IsNullOrWhiteSpace(neutralValue), $"Missing neutral fallback resource value for {key}.");
            Assert.True(german.TryGetValue(key, out var germanValue) && !string.IsNullOrWhiteSpace(germanValue), $"Missing German resource value for {key}.");
            Assert.True(english.TryGetValue(key, out var englishValue) && !string.IsNullOrWhiteSpace(englishValue), $"Missing English resource value for {key}.");
        }
    }

    /// <summary>
    /// Verifies that format placeholders of all parameterized reconciliation messages are identical
    /// in the neutral fallback, German and English; otherwise one language would throw or silently
    /// drop information when formatted.
    /// </summary>
    [Fact]
    public void PagesResources_ShouldUseParallelFormatPlaceholders()
    {
        var neutral = ReadResources("FinanceManager.Web/Resources/Pages.resx");
        var german = ReadResources("FinanceManager.Web/Resources/Pages.de.resx");
        var english = ReadResources("FinanceManager.Web/Resources/Pages.en.resx");

        foreach (var key in RequiredKeys.Concat(GetEnumResourceKeys()).Distinct(StringComparer.Ordinal))
        {
            var neutralPlaceholders = ExtractPlaceholders(neutral[key]);
            var germanPlaceholders = ExtractPlaceholders(german[key]);
            var englishPlaceholders = ExtractPlaceholders(english[key]);
            Assert.Equal(neutralPlaceholders, germanPlaceholders);
            Assert.Equal(neutralPlaceholders, englishPlaceholders);
        }
    }

    /// <summary>
    /// Verifies that the background-task status panel, which uses its own component localizer rather
    /// than the Pages localizer, also carries the reconciliation task type in both languages.
    /// </summary>
    [Fact]
    public void BackgroundTaskStatusPanelResources_ShouldContainReconciliationTaskType()
    {
        var german = ReadResources("FinanceManager.Web/Resources/Components/BackgroundTaskStatusPanel.de.resx");
        var english = ReadResources("FinanceManager.Web/Resources/Components/BackgroundTaskStatusPanel.en.resx");

        Assert.False(string.IsNullOrWhiteSpace(german["Bgt_Type_AccountReconciliation"]));
        Assert.False(string.IsNullOrWhiteSpace(english["Bgt_Type_AccountReconciliation"]));

        // usability review finding 8: the mandatory system run needs its explanation in both languages
        Assert.False(string.IsNullOrWhiteSpace(german["Bgt_MandatorySystemTask"]));
        Assert.False(string.IsNullOrWhiteSpace(english["Bgt_MandatorySystemTask"]));
    }

    private static IEnumerable<string> GetEnumResourceKeys()
    {
        foreach (var value in Enum.GetNames<AccountReconciliationStatus>())
        {
            yield return $"EnumType_AccountReconciliationStatus_{value}";
        }

        foreach (var value in Enum.GetNames<AccountReconciliationEntryStatus>())
        {
            yield return $"EnumType_AccountReconciliationEntryStatus_{value}";
        }

        foreach (var value in Enum.GetNames<AccountReconciliationBaselineSource>())
        {
            yield return $"EnumType_AccountReconciliationBaselineSource_{value}";
        }

        foreach (var value in Enum.GetNames<AggregateDeviationKind>())
        {
            yield return $"EnumType_AggregateDeviationKind_{value}";
        }

        foreach (var value in new[] { "Booking", "Valuta" })
        {
            yield return $"EnumType_AggregateDateKind_{value}";
        }

        foreach (var value in new[] { "Month", "Quarter", "HalfYear", "Year" })
        {
            yield return $"EnumType_AggregatePeriod_{value}";
        }

        yield return "Bgt_Type_" + nameof(BackgroundTaskType.AccountReconciliation);
    }

    private static IReadOnlyDictionary<string, string> ReadResources(string relativePath)
    {
        var path = Path.Combine(GetRepoRoot(), relativePath.Replace('/', Path.DirectorySeparatorChar));
        var document = XDocument.Load(path);
        return document.Root!
            .Elements("data")
            .ToDictionary(
                element => element.Attribute("name")!.Value,
                element => element.Element("value")?.Value ?? string.Empty,
                StringComparer.Ordinal);
    }

    private static string ExtractPlaceholders(string value)
    {
        var placeholders = System.Text.RegularExpressions.Regex.Matches(value, "\\{\\d+\\}")
            .Select(match => match.Value)
            .OrderBy(x => x, StringComparer.Ordinal);
        return string.Join(",", placeholders);
    }

    private static string GetRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "FinanceManager.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root with FinanceManager.sln was not found.");
    }
}
