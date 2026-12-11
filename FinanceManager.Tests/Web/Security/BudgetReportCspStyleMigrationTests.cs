using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Web.Csp;

/// <summary>
/// Focused regression tests for the BudgetReport cluster of the CSP inline-style
/// migration (Issue #672, package 4). The central ratchet only enforces non-increasing
/// counts; these tests pin the completed cluster at zero and protect the CSS geometry contract.
/// </summary>
public sealed class BudgetReportCspStyleMigrationTests
{
    private static readonly Regex InlineStyleArtifact = new(
        "(?<![\\w-])style\\s*=|<style\\b|AddAttribute\\s*\\(\\s*[^,]+,\\s*[\"']style[\"']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] OwnedRazorFiles =
    {
        "FinanceManager.Web/Components/Pages/BudgetReport.razor",
        "FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor",
        "FinanceManager.Web/Components/Pages/BudgetReportSettingsOverlay.razor",
        "FinanceManager.Web/Components/Shared/SavingsPlanActualReportPanel.razor",
    };

    /// <summary>
    /// Verifies that every owned BudgetReport-cluster Razor file remains completely free of
    /// server-rendered inline-style artifacts after its migration.
    /// </summary>
    [Fact]
    public void OwnedFiles_ContainNoServerRenderedInlineStyleArtifacts()
    {
        var violations = new List<string>();
        foreach (var relative in OwnedRazorFiles)
        {
            var path = Path.Combine(GetRepoRoot(), relative.Replace('/', Path.DirectorySeparatorChar));
            var text = File.ReadAllText(path);
            foreach (Match match in InlineStyleArtifact.Matches(text))
            {
                var line = 1 + text.Take(match.Index).Count(c => c == '\n');
                violations.Add($"{relative}:{line}: {match.Value}");
            }
        }

        Assert.True(
            violations.Count == 0,
            "The migrated BudgetReport cluster must stay at zero server-rendered inline-style artifacts:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Verifies that the feature stylesheet still carries the extracted layout and geometry
    /// contracts for the migrated markup.
    /// </summary>
    [Fact]
    public void BudgetReportCss_ContainsMigratedLayoutAndGeometryContracts()
    {
        var css = ReadBudgetReportCss();
        var requiredSelectors = new[]
        {
            ".budget-report-period",
            ".budget-report-table th:first-child",
            ".budget-report-total-row",
            ".budget-report-purpose-row td:first-child",
            ".budget-report-postings-dialog",
            ".budget-report-settings-dialog",
            ".budget-report-dialog-header",
            ".budget-table-wrap.budget-report-postings-scroll",
            ".budget-report-postings-table",
            ".budget-report-origin-symbol",
            ".budget-report-settings-grid",
            ".budget-report-settings-actions",
            ".savings-plan-actual-report",
            ".savings-plan-actual-report-actions",
        };

        foreach (var selector in requiredSelectors)
        {
            Assert.Contains(selector, css, StringComparison.Ordinal);
        }

        Assert.Contains("max-width: 900px", css, StringComparison.Ordinal);
        Assert.Contains("max-width: 600px", css, StringComparison.Ordinal);
        Assert.Contains("padding-left: 1.5rem", css, StringComparison.Ordinal);
        Assert.Contains("grid-template-columns: 1fr 1fr", css, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the formerly inert mobile max-content table override is not reactivated,
    /// because that would alter the pre-migration mobile geometry.
    /// </summary>
    [Fact]
    public void BudgetReportCss_DoesNotReactivatePreviouslyInertMobileTableWidth()
    {
        // Before the migration the inline width:100% beat the old media-query width:max-content.
        // Reintroducing max-content now would be a visible mobile geometry change rather than a
        // pure style extraction.
        var css = ReadBudgetReportCss();
        Assert.False(
            Regex.IsMatch(css, "\\.budget-report-table\\s*\\{[^}]*width\\s*:\\s*max-content", RegexOptions.Singleline),
            "The mobile max-content width override for report tables must remain removed.");
        Assert.True(
            Regex.IsMatch(css, "\\.budget-report-table\\s*\\{[^}]*min-width\\s*:\\s*100%", RegexOptions.Singleline),
            "The previously active mobile min-width must remain part of the geometry contract.");
    }

    private static string ReadBudgetReportCss()
    {
        return File.ReadAllText(Path.Combine(
            GetRepoRoot(),
            "FinanceManager.Web",
            "wwwroot",
            "css",
            "app.BudgetReport.css"));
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
