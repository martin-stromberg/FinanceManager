using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Web.Csp;

/// <summary>
/// Focused regression tests for the miscellaneous statement/security/overlay cluster of the
/// CSP inline-style migration (Issue #672, packages 7d-7f). The central ratchet only enforces
/// non-increasing counts; these tests pin the completed files at zero and protect the extracted
/// visual geometry contract in <c>app.MiscClusters.css</c>.
/// </summary>
public sealed class Package7MiscCspStyleMigrationTests
{
    private static readonly Regex InlineStyleArtifact = new(
        "(?<![\\w-])style\\s*=|<style\\b|AddAttribute\\s*\\(\\s*[^,]+,\\s*[\"']style[\"']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] OwnedRazorFiles =
    {
        "FinanceManager.Web/Components/Statements/BudgetImpactSummaryPanel.razor",
        "FinanceManager.Web/Components/Statements/BudgetImpactValidationPanel.razor",
        "FinanceManager.Web/Components/Shared/ValidationResultPanel.razor",
        "FinanceManager.Web/Components/Shared/SecurityPriceImportPanel.razor",
        "FinanceManager.Web/Components/Shared/SecurityPricesBackfillPanel.razor",
        "FinanceManager.Web/Components/Shared/AssignStatementOverlay.razor",
        "FinanceManager.Web/Components/Shared/SetPasswordOverlay.razor",
        "FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor",
        "FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor",
    };

    /// <summary>
    /// Verifies that every owned package-7d/7e/7f Razor file remains completely free of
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
            "The migrated package-7d/7e/7f files must stay at zero server-rendered inline-style artifacts:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Verifies that the extracted stylesheet carries the discrete budget-impact status colors,
    /// the migrated panel layouts and the exact symbol-preview geometry contract.
    /// </summary>
    [Fact]
    public void MiscClustersCss_ContainsMigratedVisualContracts()
    {
        var css = ReadMiscClustersCss();
        var requiredSelectors = new[]
        {
            ".budget-impact-panel",
            ".budget-impact-entry.is-exceeded",
            ".budget-impact-entry.is-almost-exhausted",
            ".budget-impact-entry.is-strongly-changed",
            ".budget-impact-entry.is-neutral",
            ".validation-result-panel",
            ".validation-result-actions",
            ".security-price-import",
            ".security-price-import-input",
            ".security-price-import-result",
            ".security-prices-backfill",
            ".assign-statement-overlay",
            ".set-password-form",
            ".standard-symbol-grid",
            ".standard-symbol-item",
            ".standard-symbol-item:hover:not(:disabled)",
            ".standard-symbol-image",
            ".symbol-preview",
            ".symbol-preview-image",
        };

        foreach (var selector in requiredSelectors)
        {
            Assert.Contains(selector, css, StringComparison.Ordinal);
        }

        Assert.Contains("color: var(--error-color, #c0392b);", css, StringComparison.Ordinal);
        Assert.Contains("color: var(--warning-color, #f39c12);", css, StringComparison.Ordinal);
        Assert.Contains("color: var(--info-color, #3498db);", css, StringComparison.Ordinal);
        Assert.Contains("min-width: 320px;", css, StringComparison.Ordinal);
        Assert.Contains("width: 40px;", css, StringComparison.Ordinal);
        Assert.Contains("height: 40px;", css, StringComparison.Ordinal);
        Assert.Contains("max-width: min(60vw, 32rem);", css, StringComparison.Ordinal);
        Assert.Contains("max-height: 60vh;", css, StringComparison.Ordinal);
        Assert.Contains("object-fit: contain;", css, StringComparison.Ordinal);
    }

    /// <summary>
    /// The package-7f style migration must not alter the set-password overlay's existing
    /// loading-bar lifecycle: both direct stop calls remain in place for package 8 to migrate
    /// centrally.
    /// </summary>
    [Fact]
    public void SetPasswordOverlay_KeepsExistingLoadingBarStopBehavior()
    {
        var path = Path.Combine(
            GetRepoRoot(),
            "FinanceManager.Web",
            "Components",
            "Shared",
            "SetPasswordOverlay.razor");
        var razor = File.ReadAllText(path);

        Assert.Equal(2, Regex.Matches(razor, Regex.Escape("financeManager.loadingBar.stop")).Count);
    }

    private static string ReadMiscClustersCss()
    {
        return File.ReadAllText(Path.Combine(
            GetRepoRoot(),
            "FinanceManager.Web",
            "wwwroot",
            "css",
            "app.MiscClusters.css"));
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
