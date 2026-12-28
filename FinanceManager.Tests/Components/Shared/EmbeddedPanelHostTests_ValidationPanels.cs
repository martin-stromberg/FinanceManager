using Bunit;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components.Shared;

/// <summary>
/// Covers replacement semantics of repeatedly shown validation-result panels.
/// </summary>
public sealed class EmbeddedPanelHostTests_ValidationPanels : BunitContext
{
    private sealed class TestProvider : BaseViewModel
    {
        public TestProvider()
            : base(new ServiceCollection().BuildServiceProvider())
        {
        }

        public void ShowValidation(string message)
        {
            var draftId = Guid.NewGuid();
            var validation = new DraftValidationResultDto(
                draftId,
                true,
                new[] { new DraftValidationMessageDto("ENTRY_TEST", "Warning", message, draftId, Guid.NewGuid()) });
            var parameters = new Dictionary<string, object?>
            {
                ["ValidationResult"] = validation,
                ["AllowProceed"] = false,
                ["ShowEntryMessages"] = true
            };
            RaiseUiEmbeddedPanelRequested(new EmbeddedPanelSpec(
                typeof(ValidationResultPanel),
                parameters,
                EmbeddedPanelPosition.AfterRibbon,
                true));
        }
    }

    /// <summary>
    /// A new validation result replaces an existing validation panel of the same type instead of stacking
    /// another panel with a potentially stale result.
    /// </summary>
    [Fact]
    public void ShowValidationPanel_Repeatedly_ReplacesExistingValidationPanel()
    {
        Services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PagesStringLocalizer());
        var provider = new TestProvider();
        var cut = Render<EmbeddedPanelHost<object>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Position, EmbeddedPanelPosition.AfterRibbon));

        cut.InvokeAsync(() => provider.ShowValidation("first-validation-message"));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".validation-result-panel")));
        cut.InvokeAsync(() => provider.ShowValidation("second-validation-message"));

        cut.WaitForAssertion(() =>
        {
            var panel = Assert.Single(cut.FindAll(".validation-result-panel"));
            Assert.Contains("second-validation-message", panel.TextContent, StringComparison.Ordinal);
            Assert.DoesNotContain("first-validation-message", panel.TextContent, StringComparison.Ordinal);
        });
    }
}
