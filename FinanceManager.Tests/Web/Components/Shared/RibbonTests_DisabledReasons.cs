using Bunit;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Web.Components.Shared;

/// <summary>
/// Tests the visible explanation shown by <see cref="Ribbon{TTabId}"/> for disabled actions that already
/// carry a localized tooltip, including the cases in which no explanation may appear.
/// </summary>
public sealed class RibbonTests_DisabledReasons : BunitContext
{
    private enum TabId { One }

    /// <summary>
    /// Registers the loading-bar service and stubs its JavaScript endpoints for component rendering.
    /// </summary>
    public RibbonTests_DisabledReasons()
    {
        Services.AddScoped<LoadingBarService>();
        JSInterop.SetupVoid("financeManager.loadingBar.start").SetVoidResult();
        JSInterop.SetupVoid("financeManager.loadingBar.stop").SetVoidResult();
    }

    /// <summary>A disabled action with a tooltip shows the tooltip as visible reason text in the desktop and mobile action.</summary>
    [Fact]
    public void Render_ShouldShowDisabledReasonInDesktopAndMobile_WhenDisabledItemHasTooltip()
    {
        var registers = CreateRegisters(
            new UiRibbonAction("book", "Buchen", "<svg></svg>", UiRibbonItemSize.Small, true, "Die Buchung wurde bereits verarbeitet.", null));
        var cut = RenderRibbon(registers);

        var desktopButton = cut.Find("#book");
        var mobileButton = cut.Find("#book-mobile");
        var desktopReason = desktopButton.QuerySelector(".fm-ribbon-disabled-reason");
        var mobileReason = mobileButton.QuerySelector(".fm-ribbon-disabled-reason");

        Assert.NotNull(desktopReason);
        Assert.NotNull(mobileReason);
        Assert.Equal("Die Buchung wurde bereits verarbeitet.", desktopReason.TextContent.Trim());
        Assert.Equal("Die Buchung wurde bereits verarbeitet.", mobileReason.TextContent.Trim());
        Assert.Equal(desktopReason.GetAttribute("id"), desktopButton.GetAttribute("aria-describedby"));
        Assert.Equal(mobileReason.GetAttribute("id"), mobileButton.GetAttribute("aria-describedby"));
    }

    /// <summary>An enabled action does not show a reason line even when it has a regular tooltip.</summary>
    [Fact]
    public void Render_ShouldNotShowDisabledReason_WhenItemIsEnabled()
    {
        var registers = CreateRegisters(
            new UiRibbonAction("book", "Buchen", "<svg></svg>", UiRibbonItemSize.Small, false, "Jetzt buchen", null));
        var cut = RenderRibbon(registers);

        Assert.Empty(cut.FindAll(".fm-ribbon-disabled-reason"));
        Assert.Null(cut.Find("#book").GetAttribute("aria-describedby"));
        Assert.Null(cut.Find("#book-mobile").GetAttribute("aria-describedby"));
    }

    /// <summary>A disabled action without a tooltip keeps the existing button rendering and shows no reason line.</summary>
    [Fact]
    public void Render_ShouldNotShowDisabledReason_WhenDisabledItemHasNoTooltip()
    {
        var registers = CreateRegisters(
            new UiRibbonAction("book", "Buchen", "<svg></svg>", UiRibbonItemSize.Small, true, null, null));
        var cut = RenderRibbon(registers);

        Assert.Empty(cut.FindAll(".fm-ribbon-disabled-reason"));
        Assert.Equal("Buchen", cut.Find("#book").GetAttribute("title"));
        Assert.True(cut.Find("#book").HasAttribute("disabled"));
        Assert.Null(cut.Find("#book").GetAttribute("aria-describedby"));
    }

    /// <summary>A whitespace-only tooltip is treated like no tooltip and does not produce an empty visible reason line.</summary>
    [Fact]
    public void Render_ShouldNotShowDisabledReason_WhenDisabledItemHasWhitespaceTooltip()
    {
        var registers = CreateRegisters(
            new UiRibbonAction("book", "Buchen", "<svg></svg>", UiRibbonItemSize.Small, true, "   ", null));
        var cut = RenderRibbon(registers);

        Assert.Empty(cut.FindAll(".fm-ribbon-disabled-reason"));
        Assert.Equal("Buchen", cut.Find("#book").GetAttribute("title"));
        Assert.Null(cut.Find("#book").GetAttribute("aria-describedby"));
    }

    /// <summary>A disabled large action also shows its tooltip as visible reason text below the desktop label.</summary>
    [Fact]
    public void Render_ShouldShowDisabledReason_WhenDisabledLargeItemHasTooltip()
    {
        var registers = CreateRegisters(
            new UiRibbonAction("actual-report", "Istmeldung", "<svg></svg>", UiRibbonItemSize.Large, true, "Die Istmeldung ist erst nach dem Speichern verfügbar.", null));
        var cut = RenderRibbon(registers);

        var desktopButton = cut.Find("#actual-report");
        var reason = desktopButton.QuerySelector(".fm-ribbon-disabled-reason");

        Assert.NotNull(desktopButton.QuerySelector(".text"));
        Assert.NotNull(reason);
        Assert.Equal("Die Istmeldung ist erst nach dem Speichern verfügbar.", reason.TextContent.Trim());
    }

    private IRenderedComponent<Ribbon<TabId>> RenderRibbon(List<UiRibbonRegister> registers)
    {
        var providerMock = new Mock<IRibbonProvider>();
        providerMock.Setup(p => p.GetRibbonRegisters(It.IsAny<IStringLocalizer>())).Returns(registers);
        var localizerMock = new Mock<IStringLocalizer>();

        return Render<Ribbon<TabId>>(parameters => parameters
            .Add(p => p.Provider, providerMock.Object)
            .Add(p => p.Localizer, localizerMock.Object));
    }

    private static List<UiRibbonRegister> CreateRegisters(params UiRibbonAction[] actions) =>
        new()
        {
            new UiRibbonRegister(UiRibbonRegisterKind.Actions, new List<UiRibbonTab>
            {
                new UiRibbonTab("Aktionen", actions.ToList())
            })
        };
}
