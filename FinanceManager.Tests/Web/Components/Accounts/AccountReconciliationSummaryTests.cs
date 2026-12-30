using System.Globalization;
using Bunit;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Web.Components.Accounts;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Accounts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Web.Components.Accounts;

/// <summary>
/// Tests the explanatory reconciliation-run summary embedded below the protocol list, especially
/// unresolved-account names and the warning about an interrupted restore.
/// </summary>
public sealed class AccountReconciliationSummaryTests : BunitContext
{
    /// <summary>
    /// Verifies the empty state for users whose data never required a reconciliation run.
    /// </summary>
    [Fact]
    public void Render_ShouldExplainMissingRun_WhenRunIsNull()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();

            var cut = Render<AccountReconciliationSummary>(parameters => parameters
                .Add(p => p.Run, null)
                .Add(p => p.Entries, Array.Empty<AccountReconciliationListItem>()));

            Assert.Contains("Für diesen Benutzer war kein Abgleich erforderlich.", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies that a later supplied run replaces the initial empty state. This guards the immutable
    /// snapshot parameter contract needed because the owning list view model itself is mutable.
    /// </summary>
    [Fact]
    public void Render_ShouldUpdate_WhenRunAndEntrySnapshotArriveAfterInitialRender()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var run = CreateRun(unresolvedAccountCount: 1);
            var entries = new[] { CreateItem("Girokonto", newBalance: null, AccountReconciliationEntryStatus.Captured) };
            var cut = Render<AccountReconciliationSummary>(parameters => parameters
                .Add(p => p.Run, null)
                .Add(p => p.Entries, Array.Empty<AccountReconciliationListItem>()));
            Assert.Contains("Für diesen Benutzer war kein Abgleich erforderlich.", cut.Markup, StringComparison.Ordinal);

            cut.Render(parameters => parameters
                .Add(p => p.Run, run)
                .Add(p => p.Entries, entries));

            Assert.DoesNotContain("Für diesen Benutzer war kein Abgleich erforderlich.", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Girokonto", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies that loaded unresolved accounts are named, not-yet-loaded unresolved accounts are
    /// counted honestly, and an interrupted restore is explained in the summary.
    /// </summary>
    [Fact]
    public void Render_ShouldNameUnresolvedAccountsAndExplainInterruptedRestore()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var run = CreateRun(unresolvedAccountCount: 2, restoreStartedUtc: DateTime.UtcNow.AddMinutes(-5));
            var entries = new[]
            {
                CreateItem("Girokonto", newBalance: null, AccountReconciliationEntryStatus.Captured),
                CreateItem("Sparkonto", newBalance: 10m, AccountReconciliationEntryStatus.Completed)
            };

            var cut = Render<AccountReconciliationSummary>(parameters => parameters
                .Add(p => p.Run, run)
                .Add(p => p.Entries, entries));

            Assert.Contains("Nicht abgleichbare Konten", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Girokonto", cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("<li>Sparkonto</li>", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Weitere nicht abgleichbare Konten sind noch nicht in der Liste geladen: 1.", cut.Markup, StringComparison.Ordinal);
            // the interrupted restore is a warning with a recovery path, not a neutral note
            Assert.Contains("unterbrochen", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("unvollständig", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("wiederholen Sie die Wiederherstellung", cut.Markup, StringComparison.Ordinal);
            // the unresolved accounts carry a plain-text explanation with cause, consequence and next step
            Assert.Contains("konnte nicht berechnet werden", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("nicht verändert", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Support", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Zeitpunkt der Erfassung", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies the plain-text explanation of unreadable values (usability review finding 4): as soon
    /// as a loaded entry carries raw evidence or unreadable period values, the summary explains the
    /// meaning of the state, the consequence and the next step instead of showing only the bare term.
    /// </summary>
    [Fact]
    public void Render_ShouldExplainUnreadableValues_WhenEntriesCarryRawEvidence()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var run = CreateRun(unresolvedAccountCount: 0);
            // unreadable evidence: raw balance text instead of a number plus one unreadable period value
            var entries = new[]
            {
                AccountReconciliationListItem.FromDto(
                    new AccountReconciliationEntryDto(
                        Guid.NewGuid(), Guid.NewGuid(), "Girokonto", null, "1x2x3", null, null,
                        0, 0, 0, 1, null, AccountReconciliationBaselineSource.Existing,
                        AccountReconciliationEntryStatus.Captured, DateTime.UtcNow.AddMinutes(-2), null, null),
                    "http://localhost/list/accounts/reconciliation")
            };

            var cut = Render<AccountReconciliationSummary>(parameters => parameters
                .Add(p => p.Run, run)
                .Add(p => p.Entries, entries));

            Assert.Contains("nicht als Zahl gelesen werden", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("keine Daten verloren", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Support", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies that the summary stays free of the unreadable explanation when no loaded entry
    /// carries unreadable evidence.
    /// </summary>
    [Fact]
    public void Render_ShouldNotExplainUnreadableValues_WhenNoUnreadableEvidenceExists()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var run = CreateRun(unresolvedAccountCount: 0);
            var entries = new[] { CreateItem("Girokonto", newBalance: 120m, AccountReconciliationEntryStatus.Completed) };

            var cut = Render<AccountReconciliationSummary>(parameters => parameters
                .Add(p => p.Run, run)
                .Add(p => p.Entries, entries));

            Assert.DoesNotContain("nicht als Zahl gelesen werden", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies that a technical failure is explained in plain text with consequence and next step,
    /// and that the error code appears only as a support reference rather than the sole explanation
    /// (usability review finding 4).
    /// </summary>
    [Fact]
    public void Render_ShouldExplainLastError_WithCodeAsSupportReference()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var run = CreateRun(unresolvedAccountCount: 0, lastErrorCode: "ErrTargetUnreadable");

            var cut = Render<AccountReconciliationSummary>(parameters => parameters
                .Add(p => p.Run, run)
                .Add(p => p.Entries, Array.Empty<AccountReconciliationListItem>()));

            Assert.Contains("technischen Fehlers", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("nächsten Anwendungsstart fortgesetzt", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("ErrTargetUnreadable", cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("Letzter technischer Fehlercode", cut.Markup, StringComparison.Ordinal);
        });

    /// <summary>
    /// Verifies that an account without a target value but without a loaded entry row is not named
    /// falsely; the summary explicitly explains that the names require the list data.
    /// </summary>
    [Fact]
    public void Render_ShouldExplainMissingNames_WhenUnresolvedEntriesAreNotLoaded()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();
            var run = CreateRun(unresolvedAccountCount: 3);

            var cut = Render<AccountReconciliationSummary>(parameters => parameters
                .Add(p => p.Run, run)
                .Add(p => p.Entries, Array.Empty<AccountReconciliationListItem>()));

            Assert.Contains("Anzahl nicht abgleichbarer Konten: 3. Laden Sie die Liste vollständig, um ihre Namen zu sehen.", cut.Markup, StringComparison.Ordinal);
        });

    private void RegisterLocalizer()
        => Services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PagesStringLocalizer());

    private static AccountReconciliationRunDto CreateRun(int unresolvedAccountCount, DateTime? restoreStartedUtc = null, string? lastErrorCode = null)
        => new(
            Guid.NewGuid(),
            AccountReconciliationStatus.Completed,
            1,
            restoreStartedUtc,
            DateTime.UtcNow.AddMinutes(-3),
            DateTime.UtcNow,
            2,
            1,
            2,
            unresolvedAccountCount,
            lastErrorCode);

    private static AccountReconciliationListItem CreateItem(string accountName, decimal? newBalance, AccountReconciliationEntryStatus status)
        => AccountReconciliationListItem.FromDto(
            new AccountReconciliationEntryDto(
                Guid.NewGuid(),
                Guid.NewGuid(),
                accountName,
                100m,
                null,
                newBalance,
                newBalance.HasValue ? newBalance - 100m : null,
                0,
                0,
                0,
                0,
                null,
                AccountReconciliationBaselineSource.Existing,
                status,
                DateTime.UtcNow.AddMinutes(-2),
                status == AccountReconciliationEntryStatus.Completed ? DateTime.UtcNow : null,
                null),
            "http://localhost/list/accounts/reconciliation");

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
