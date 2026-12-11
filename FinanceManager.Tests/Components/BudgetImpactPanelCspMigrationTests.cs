using Bunit;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web;
using FinanceManager.Web.Components.Statements;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Regression tests for the Issue #672 package-7d migration of the budget-impact panels.
/// They verify that the formerly inline-coded severity colors are represented by discrete
/// modifier classes and that the rendered component markup remains free of inline styles.
/// </summary>
public sealed class BudgetImpactPanelCspMigrationTests : BunitContext
{
    /// <summary>
    /// Registers the production pages localizer required by both panel components.
    /// </summary>
    /// <summary>
    /// Registers localization services required by the panels under test.
    /// </summary>
    public BudgetImpactPanelCspMigrationTests()
    {
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddSingleton(typeof(IStringLocalizer<Pages>), new PagesStringLocalizer());
    }

    /// <summary>
    /// The booking summary panel must render one severity modifier per budget-impact hint type.
    /// </summary>
    [Fact]
    public void SummaryPanel_UsesDiscreteSeverityClasses_AndNoInlineStyles()
    {
        var summary = CreateSummary();

        var cut = Render<BudgetImpactSummaryPanel>(parameters => parameters
            .Add(panel => panel.BudgetImpact, summary));

        AssertSeverityClasses(cut.FindAll(".budget-impact-entry"), cut.FindAll(".budget-impact-icon"));
        Assert.DoesNotContain("style=", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The validation-embedded budget-impact panel must use the same discrete severity contract.
    /// </summary>
    [Fact]
    public void ValidationPanel_UsesDiscreteSeverityClasses_AndNoInlineStyles()
    {
        var validation = new DraftValidationResultDto(
            Guid.NewGuid(),
            true,
            Array.Empty<DraftValidationMessageDto>())
        {
            BudgetImpact = CreateSummary(),
        };

        var cut = Render<BudgetImpactValidationPanel>(parameters => parameters
            .Add(panel => panel.ValidationResult, validation));

        AssertSeverityClasses(cut.FindAll(".budget-impact-entry"), cut.FindAll(".budget-impact-icon"));
        Assert.DoesNotContain("style=", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertSeverityClasses(
        IReadOnlyList<AngleSharp.Dom.IElement> entries,
        IReadOnlyList<AngleSharp.Dom.IElement> icons)
    {
        Assert.Equal(4, entries.Count);
        Assert.Single(entries, entry => entry.ClassList.Contains("is-exceeded"));
        Assert.Single(entries, entry => entry.ClassList.Contains("is-almost-exhausted"));
        Assert.Single(entries, entry => entry.ClassList.Contains("is-strongly-changed"));
        Assert.Single(entries, entry => entry.ClassList.Contains("is-neutral"));
        Assert.Equal(4, icons.Count);
    }

    private static BookingImpactSummaryDto CreateSummary()
    {
        var items = new[]
        {
            CreateItem(BudgetImpactHintType.Exceeded),
            CreateItem(BudgetImpactHintType.AlmostExhausted),
            CreateItem(BudgetImpactHintType.StronglyChanged),
            CreateItem(BudgetImpactHintType.Neutral),
        };

        return new BookingImpactSummaryDto(
            Guid.NewGuid(),
            null,
            DateTime.UtcNow,
            "fingerprint",
            BudgetImpactHintType.Exceeded,
            items);
    }

    private static BookingImpactSummaryItemDto CreateItem(BudgetImpactHintType hintType)
    {
        return new BookingImpactSummaryItemDto(
            Guid.NewGuid(),
            $"Purpose {hintType}",
            "2026-05",
            hintType,
            100m,
            80m,
            120m,
            .8m,
            1.2m,
            .4m,
            "Reason");
    }
}
