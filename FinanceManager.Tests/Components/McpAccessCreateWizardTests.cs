using Bunit;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Mcp;
using FinanceManager.Web.Components.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Covers the defense-in-depth branch of <see cref="McpAccessCreateWizard"/> for a disabled MCP
/// integration (#605): the wizard must show the disabled hint instead of its steps and must not
/// query level/options endpoints.
/// </summary>
public sealed class McpAccessCreateWizardTests : Bunit.BunitContext
{
    private sealed class TestLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) { yield break; }
    }

    /// <summary>Registers a pass-through localizer returning resource keys.</summary>
    public McpAccessCreateWizardTests()
    {
        Services.AddSingleton(typeof(IStringLocalizer<>), typeof(TestLocalizer<>));
    }

    private Mock<IApiClient> RegisterApi(bool mcpEnabled)
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.Setup(a => a.Mcp_GetStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new McpStatusDto(mcpEnabled));
        Services.AddSingleton(apiMock.Object);
        return apiMock;
    }

    /// <summary>
    /// With a disabled MCP integration the wizard renders only the disabled hint plus a cancel
    /// button — no wizard steps — and never asks for levels or options.
    /// </summary>
    [Fact]
    public void DisabledMcp_ShowsHintInsteadOfSteps()
    {
        var apiMock = RegisterApi(mcpEnabled: false);

        var cut = Render<McpAccessCreateWizard>();

        Assert.Contains("Mcp_Disabled_Hint", cut.Markup);
        Assert.Empty(cut.FindAll(".mcp-wizard-steps"));
        Assert.Single(cut.FindAll("button.btn"));
        apiMock.Verify(a => a.Mcp_GetStatusAsync(It.IsAny<CancellationToken>()), Times.Once);
        apiMock.Verify(a => a.Mcp_GetLevelsAsync(It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.Mcp_GetOptionsAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// The cancel button in the disabled state invokes the cascading OverlayClose action.
    /// </summary>
    [Fact]
    public void DisabledMcp_CancelInvokesOverlayClose()
    {
        var apiMock = RegisterApi(mcpEnabled: false);
        var closed = false;
        var cut = Render<McpAccessCreateWizard>(p => p
            .AddCascadingValue("OverlayClose", (Action)(() => closed = true)));

        cut.Find("button.btn").Click();

        Assert.True(closed);
    }

    /// <summary>
    /// With an enabled MCP integration the wizard shows its step header as before.
    /// </summary>
    [Fact]
    public void EnabledMcp_ShowsWizardSteps()
    {
        var apiMock = RegisterApi(mcpEnabled: true);
        apiMock.Setup(a => a.Mcp_GetLevelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<McpAccessLevelDto>());
        apiMock.Setup(a => a.Mcp_GetOptionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((McpAccessOptionsDto?)null);

        var cut = Render<McpAccessCreateWizard>();

        Assert.DoesNotContain("Mcp_Disabled_Hint", cut.Markup);
        Assert.NotEmpty(cut.FindAll(".mcp-wizard-steps"));
    }

    /// <summary>
    /// When the status call fails the wizard surfaces the error message instead of silently
    /// rendering a half-empty wizard.
    /// </summary>
    [Fact]
    public void StatusCallFails_ShowsErrorMessage()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.Setup(a => a.Mcp_GetStatusAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("status boom"));
        apiMock.Setup(a => a.Mcp_GetLevelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<McpAccessLevelDto>());
        apiMock.Setup(a => a.Mcp_GetOptionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((McpAccessOptionsDto?)null);
        Services.AddSingleton(apiMock.Object);

        var cut = Render<McpAccessCreateWizard>();

        Assert.Contains("status boom", cut.Markup);
        Assert.DoesNotContain("Mcp_Disabled_Hint", cut.Markup);
    }

    private Mock<IApiClient> RegisterEnabledApiWithLevels()
    {
        var apiMock = RegisterApi(mcpEnabled: true);
        apiMock.Setup(a => a.Mcp_GetLevelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<McpAccessLevelDto>
            {
                new(0, "Analyse", Array.Empty<McpAccessScopeDto>()),
                new(1, "Assistent", Array.Empty<McpAccessScopeDto>())
            });
        apiMock.Setup(a => a.Mcp_GetOptionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((McpAccessOptionsDto?)null);
        return apiMock;
    }

    /// <summary>
    /// Issue #672 migration: the wizard markup must not contain any server-rendered
    /// inline style attributes; layout and state are expressed via CSS classes.
    /// </summary>
    [Fact]
    public void Wizard_ContainsNoInlineStyleAttributes()
    {
        RegisterEnabledApiWithLevels();

        var cut = Render<McpAccessCreateWizard>();

        Assert.DoesNotContain("style=", cut.Markup);
    }

    /// <summary>
    /// Issue #672 migration: the current wizard step is flagged through the discrete
    /// is-active modifier class instead of an inline style.
    /// </summary>
    [Fact]
    public void WizardSteps_UseIsActiveModifierClass()
    {
        RegisterEnabledApiWithLevels();

        var cut = Render<McpAccessCreateWizard>();

        var steps = cut.FindAll(".mcp-wizard-steps .mcp-wizard-step");
        Assert.Equal(3, steps.Count);
        Assert.True(steps[0].ClassList.Contains("is-active"));
        Assert.False(steps[1].ClassList.Contains("is-active"));
        Assert.False(steps[2].ClassList.Contains("is-active"));
        foreach (var step in steps)
        {
            Assert.False(step.HasAttribute("style"));
        }
    }

    /// <summary>
    /// Issue #672 migration: the selected access-level card carries the is-selected
    /// modifier class instead of conditional inline border/background styles.
    /// </summary>
    [Fact]
    public void LevelCards_UseIsSelectedModifierClass()
    {
        RegisterEnabledApiWithLevels();

        var cut = Render<McpAccessCreateWizard>();

        // advance to the level step
        cut.Find(".mcp-form-fields input").Change("test access");
        cut.Find("button.btn-primary").Click();

        var cards = cut.FindAll(".mcp-level-card");
        Assert.Equal(2, cards.Count);
        Assert.True(cards[0].ClassList.Contains("is-selected"));
        Assert.False(cards[1].ClassList.Contains("is-selected"));
        foreach (var card in cards)
        {
            Assert.False(card.HasAttribute("style"));
        }

        cards[1].Click();

        cards = cut.FindAll(".mcp-level-card");
        Assert.False(cards[0].ClassList.Contains("is-selected"));
        Assert.True(cards[1].ClassList.Contains("is-selected"));
    }
}
