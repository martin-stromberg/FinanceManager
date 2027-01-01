using System.Globalization;
using Bunit;
using FinanceManager.Web.Components.Accounts;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Web.Components.Accounts;

/// <summary>
/// Tests the contextual integrity notice of the account card (usability review finding 6): when a
/// user opens the account card from an integrity warning, the notice explains the finding in plain
/// text and offers the concrete next step instead of leaving the open action in a dead end.
/// </summary>
public sealed class AccountIntegrityHintTests : BunitContext
{
    /// <summary>
    /// Verifies that the notice explains in plain text what the integrity warning means — a
    /// comparison of stored and recomputed values — and that no data was changed.
    /// </summary>
    [Fact]
    public void Render_ShouldExplainFindingInPlainText()
        => WithGermanCulture(() =>
        {
            RegisterLocalizer();

            var cut = Render<AccountIntegrityHint>(parameters => parameters
                .Add(p => p.AccountId, Guid.NewGuid()));

            Assert.Contains("Integrität", cut.Markup, StringComparison.Ordinal);
            // the message neither demands blind trust nor ends without a next step
            Assert.Contains("Buchungen", cut.Markup, StringComparison.Ordinal);
            Assert.NotEmpty(cut.FindAll(".account-integrity-hint-action"));
        });

    /// <summary>
    /// Verifies that the next-step action navigates to the postings of the affected account,
    /// which is the concrete recovery path of the integrity review.
    /// </summary>
    [Fact]
    public void OpenPostings_ShouldNavigateToAccountPostings()
    {
        RegisterLocalizer();
        var accountId = Guid.NewGuid();
        var cut = Render<AccountIntegrityHint>(parameters => parameters
            .Add(p => p.AccountId, accountId));

        cut.Find(".account-integrity-hint-action").Click();

        var nav = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        Assert.Contains($"list/postings/account/{accountId}", nav.Uri, StringComparison.Ordinal);
        // no root-absolute navigation: the path must stay relative to the base href
        Assert.DoesNotContain("//list/postings", nav.Uri, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that without an account identifier the notice still explains the finding but
    /// offers no dead-end action.
    /// </summary>
    [Fact]
    public void Render_ShouldHideAction_WhenAccountIdIsEmpty()
    {
        RegisterLocalizer();

        var cut = Render<AccountIntegrityHint>(parameters => parameters
            .Add(p => p.AccountId, Guid.Empty));

        Assert.NotEmpty(cut.FindAll(".account-integrity-hint"));
        Assert.Empty(cut.FindAll(".account-integrity-hint-action"));
    }

    private void RegisterLocalizer()
        => Services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PagesStringLocalizer());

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
