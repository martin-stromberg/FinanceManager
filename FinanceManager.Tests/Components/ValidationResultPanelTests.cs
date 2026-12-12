using Bunit;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Tests for the <see cref="ValidationResultPanel"/> component, which renders draft-validation
/// messages and turns a message's related-record reference into a navigable card link - but only
/// for general (non-entry-specific) messages, since entry-specific hints are shown inline next to
/// the entry itself rather than as a standalone linkable card.
/// </summary>
public sealed class ValidationResultPanelTests : BunitContext
{
    /// <summary>
    /// Ensures that a general validation message with related-record metadata renders a card link.
    /// </summary>
    [Fact]
    public void GeneralMessage_WithRelatedRecord_RendersCardLink()
    {
        // Arrange
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<FinanceManager.Web.Pages>), new PagesStringLocalizer());

        var draftId = Guid.NewGuid();
        var relatedId = Guid.NewGuid();
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"http://localhost/card/statement-drafts/{draftId}");

        var result = new DraftValidationResultDto(
            draftId,
            true,
            new List<DraftValidationMessageDto>
            {
                new("SAVINGSPLAN_DUE", "Information", "Validation_SAVINGSPLAN_DUE|Test Plan|05/01/2025", draftId, null, "savings-plans", relatedId)
            });

        // Act
        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(ValidationResultPanel));
            builder.AddAttribute(1, nameof(ValidationResultPanel.ValidationResult), result);
            builder.CloseComponent();
        };

        var cut = Render(fragment);

        // Assert
        var links = cut.FindAll("a");
        Assert.Single(links);
        var expectedBack = Uri.EscapeDataString($"card/statement-drafts/{draftId}");
        Assert.Equal($"card/savings-plans/{relatedId}?back={expectedBack}", links[0].GetAttribute("href"));
        Assert.Contains("validation-result-related-link", links[0].ClassList);
        Assert.DoesNotContain("style=", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Ensures that entry-specific messages are not treated as general hints in the panel.
    /// </summary>
    [Fact]
    public void EntrySpecificMessage_WithRelatedRecord_DoesNotRenderCardLink()
    {
        // Arrange
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<FinanceManager.Web.Pages>), new PagesStringLocalizer());

        var draftId = Guid.NewGuid();
        var entryId = Guid.NewGuid();
        var relatedId = Guid.NewGuid();
        var result = new DraftValidationResultDto(
            draftId,
            false,
            new List<DraftValidationMessageDto>
            {
                new("ENTRY_HINT", "Information", "Validation_ENTRY_NO_CONTACT", draftId, entryId, "savings-plans", relatedId)
            });

        // Act
        RenderFragment fragment = builder =>
        {
            builder.OpenComponent(0, typeof(ValidationResultPanel));
            builder.AddAttribute(1, nameof(ValidationResultPanel.ValidationResult), result);
            builder.CloseComponent();
        };

        var cut = Render(fragment);

        // Assert
        Assert.Empty(cut.FindAll("a"));
    }
}
