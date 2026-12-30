using System.Globalization;
using Bunit;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Web.Components.Accounts;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Web.Components.Accounts;

/// <summary>
/// Tests the account context header of the reconciliation period-value detail view (usability
/// review findings 2 and 4): it must name the owning account, carry the balances and deviation
/// counts, and explain special states in plain text instead of leaving bare technical terms.
/// </summary>
public sealed class AccountReconciliationEntryContextTests : BunitContext
{
    /// <summary>
    /// Verifies that the context panel names the account and shows the balances, difference and
    /// deviation counts of the entry.
    /// </summary>
    [Fact]
    public void Render_ShouldNameAccountAndShowValues()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var entry = CreateEntry("Girokonto", previousBalance: 100m, newBalance: 120m);

            var cut = Render<AccountReconciliationEntryContext>(parameters => parameters
                .Add(p => p.Entry, entry));

            Assert.Contains("Girokonto", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("100", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("120", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies that an unreadable previous balance is rendered with its raw evidence and the
    /// plain-text explanation of unreadable values instead of a bare technical term.
    /// </summary>
    [Fact]
    public void Render_ShouldExplainUnreadableValues_WhenRawEvidenceExists()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var entry = CreateEntry("Girokonto", previousBalance: null, previousBalanceRaw: "1x2x3", newBalance: 100m, unreadableCount: 1);

            var cut = Render<AccountReconciliationEntryContext>(parameters => parameters
                .Add(p => p.Entry, entry));

            Assert.Contains("1x2x3", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("nicht als Zahl gelesen werden", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("keine Daten verloren", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies that an entry without a computable target value carries the plain-text explanation
    /// with consequence and next step.
    /// </summary>
    [Fact]
    public void Render_ShouldExplainNotComputable_WhenNewBalanceIsMissing()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var entry = CreateEntry("Girokonto", previousBalance: 100m, newBalance: null);

            var cut = Render<AccountReconciliationEntryContext>(parameters => parameters
                .Add(p => p.Entry, entry));

            Assert.Contains("konnte nicht berechnet werden", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies that the context panel renders nothing when no entry was loaded — the detail view
    /// then shows its own not-found state instead of an empty header.
    /// </summary>
    [Fact]
    public void Render_ShouldRenderNothing_WhenEntryIsNull()
    {
        RegisterLocalizer();

        var cut = Render<AccountReconciliationEntryContext>(parameters => parameters
            .Add(p => p.Entry, null));

        Assert.Empty(cut.FindAll(".account-reconciliation-entry-context"));
    }

    private void RegisterLocalizer()
        => Services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PagesStringLocalizer());

    private static AccountReconciliationEntryDto CreateEntry(
        string accountName,
        decimal? previousBalance,
        decimal? newBalance,
        string? previousBalanceRaw = null,
        int unreadableCount = 0)
        => new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            accountName,
            previousBalance,
            previousBalanceRaw,
            newBalance,
            previousBalance.HasValue && newBalance.HasValue ? newBalance - previousBalance : null,
            1,
            2,
            3,
            unreadableCount,
            null,
            AccountReconciliationBaselineSource.Existing,
            AccountReconciliationEntryStatus.Completed,
            DateTime.UtcNow.AddMinutes(-2),
            DateTime.UtcNow,
            null);

    private static void WithGermanCulture(Action action)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        var german = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.CurrentCulture = german;
        CultureInfo.CurrentUICulture = german;
        try
        {
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
