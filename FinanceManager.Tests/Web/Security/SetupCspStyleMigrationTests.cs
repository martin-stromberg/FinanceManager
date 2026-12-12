using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Web.Csp;

/// <summary>
/// Focused regression tests for the setup-tab cluster of the CSP inline-style migration
/// (Issue #672, packages 7b/7c). The central ratchet only enforces non-increasing counts;
/// these tests pin the completed setup files at zero and protect the extracted CSS contract.
/// </summary>
public sealed class SetupCspStyleMigrationTests
{
    private static readonly Regex InlineStyleArtifact = new(
        "(?<![\\w-])style\\s*=|<style\\b|AddAttribute\\s*\\(\\s*[^,]+,\\s*[\"']style[\"']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] OwnedRazorFiles =
    {
        "FinanceManager.Web/Components/Pages/Setup/SetupNotificationsTab.razor",
        "FinanceManager.Web/Components/Pages/Setup/SetupBackupTab.razor",
        "FinanceManager.Web/Components/Pages/Setup/SetupProfileTab.razor",
        "FinanceManager.Web/Components/Shared/SetupPanel.razor",
        "FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor",
        "FinanceManager.Web/Components/Pages/Setup/SetupAttachmentCategoriesTab.razor",
        "FinanceManager.Web/Components/Pages/Setup/SetupReturnAnalysisTab.razor",
        "FinanceManager.Web/Components/Pages/Setup/SecurityTxtSettingsTab.razor",
        "FinanceManager.Web/Components/Pages/Setup/SetupSecurityTab.razor",
        "FinanceManager.Web/Components/Pages/Setup/WellKnownSettingsTab.razor",
    };

    /// <summary>
    /// Verifies that every owned setup-cluster Razor file remains completely free of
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
            "The migrated setup cluster must stay at zero server-rendered inline-style artifacts:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Verifies that the shared setup stylesheet still carries the extracted layout and
    /// geometry contracts for the migrated markup.
    /// </summary>
    [Fact]
    public void SetupCss_ContainsMigratedLayoutContracts()
    {
        var css = ReadSetupCss();
        var requiredSelectors = new[]
        {
            ".setup-panel",
            ".setup-choice-row",
            ".setup-time-row",
            ".setup-control-label",
            ".setup-notifications-tab .setup-inline-help",
            ".setup-time-input-group",
            ".setup-tab .form-row select.setup-holiday-provider-select",
            ".setup-tab .form-row input.setup-time-input",
            ".setup-tab .form-row input.setup-holiday-country-input",
            ".setup-tab .form-row select.setup-holiday-subdivision-select",
            ".setup-backup-fallback",
            ".setup-backup-table-wrap",
            ".setup-backup-created-column",
            ".setup-backup-size-column",
            ".setup-backup-source-column",
            ".setup-backup-actions-column",
            ".setup-backup-row-actions",
            ".setup-backup-restore-actions",
            ".setup-profile-key-controls",
            ".setup-profile-key-input",
            ".setup-profile-key-status",
            ".setup-update-install-status",
            ".setup-form-grid",
            ".setup-update-status-list",
            ".setup-update-release-section",
            ".setup-update-hash",
            ".setup-update-release-notes",
            ".setup-action-message",
            ".setup-attachment-categories-table-wrap",
            ".setup-attachment-system-column",
            ".setup-attachment-actions-column",
            ".setup-table-empty-cell",
            ".setup-return-analysis-description",
            ".setup-return-analysis-feedback",
            ".setup-securitytxt-fieldset",
            ".setup-security-actions-cell",
        };

        foreach (var selector in requiredSelectors)
        {
            Assert.Contains(selector, css, StringComparison.Ordinal);
        }

        Assert.Contains("display: none", css, StringComparison.Ordinal);
        Assert.Contains("grid-template-columns: repeat(auto-fit, minmax(16rem, 1fr))", css, StringComparison.Ordinal);
        Assert.Contains("grid-template-columns: max-content 1fr", css, StringComparison.Ordinal);
        Assert.Contains("width: 12rem", css, StringComparison.Ordinal);
        Assert.Contains("width: 5rem", css, StringComparison.Ordinal);
        Assert.Contains("width: 6rem", css, StringComparison.Ordinal);
        Assert.Contains("width: 10rem", css, StringComparison.Ordinal);
        Assert.Contains("width: 11rem", css, StringComparison.Ordinal);
        Assert.Contains("width: 1%", css, StringComparison.Ordinal);
        Assert.Contains("min-width: 280px", css, StringComparison.Ordinal);
        Assert.Contains("white-space: pre-wrap", css, StringComparison.Ordinal);
    }

    private static string ReadSetupCss()
    {
        return File.ReadAllText(Path.Combine(
            GetRepoRoot(),
            "FinanceManager.Web",
            "wwwroot",
            "css",
            "app.Setup.css"));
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
