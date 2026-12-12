using Bunit;
using FinanceManager.Web;
using FinanceManager.Web.Components.Shared;
using FinanceManager.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Verifies the local CSP-compatible <see cref="LoadingBar"/> component: host-configured identity,
/// host class and color palette reach the server-rendered element, while all geometry remains in the
/// external stylesheet instead of inline style attributes or generated style elements.
/// </summary>
public sealed class LoadingBarComponentTests : BunitContext
{
    /// <summary>
    /// Verifies that the configured element id, extra CSS class and color palette are rendered through
    /// attributes and classes, and that the server-side markup contains neither a <c>style</c> attribute
    /// nor a generated <c>&lt;style&gt;</c> element.
    /// </summary>
    [Fact]
    public void LoadingBar_UsesHostConfiguredIdentityAndPaletteWithoutInlineStyles()
    {
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddLoadingBar(options =>
        {
            options.ElementId = "host-loading";
            options.CssClass = "host-bar";
            options.Colors = new[] { "#111111", "#222222" };
        });

        var cut = Render<LoadingBar>();
        var bar = cut.Find("#host-loading");

        Assert.Contains("fm-loading-bar", bar.ClassList);
        Assert.Contains("host-bar", bar.ClassList);
        Assert.True(bar.HasAttribute("data-fm-loading-bar"));
        Assert.Equal("#111111,#222222", bar.GetAttribute("data-loading-colors"));
        Assert.Equal("true", bar.GetAttribute("aria-hidden"));
        Assert.False(bar.HasAttribute("style"));
        Assert.Empty(cut.FindAll("style"));
    }

    /// <summary>
    /// The visually hidden role=status element is the screenreader counterpart of the purely visual
    /// bar: it is not aria-hidden, carries the localized loading/finished texts in data attributes for
    /// financeManager.js, and starts empty so nothing is announced before the first load.
    /// </summary>
    [Fact]
    public void LoadingBar_RendersScreenreaderStatusWithLocalizedTexts()
    {
        Services.AddLocalization(options => options.ResourcesPath = "Resources");
        Services.AddLoadingBar();

        var cut = Render<LoadingBar>();
        var status = cut.Find("[data-fm-loading-status]");

        Assert.Equal("status", status.GetAttribute("role"));
        Assert.Contains("visually-hidden", status.ClassList);
        Assert.False(status.HasAttribute("aria-hidden"));
        Assert.False(string.IsNullOrWhiteSpace(status.GetAttribute("data-text-loading")));
        Assert.False(string.IsNullOrWhiteSpace(status.GetAttribute("data-text-finished")));
        Assert.True(string.IsNullOrEmpty(status.TextContent));
    }

    /// <summary>
    /// Verifies that geometry values outside the single static-CSS profile fail fast through options
    /// validation instead of silently reintroducing inline styles or losing the intended layout.
    /// </summary>
    [Fact]
    public void LoadingBarOptions_RejectUnsupportedGeometry()
    {
        Services.AddLoadingBar(options => options.Height = "4px");

        using var provider = Services.BuildServiceProvider();
        var ex = Assert.Throws<OptionsValidationException>(
            () => _ = provider.GetRequiredService<IOptions<LoadingBarOptions>>().Value);

        Assert.Contains("Height='3px'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("MobileTop='54px'", ex.Message, StringComparison.Ordinal);
    }
    /// <summary>
    /// Palette values reach the single whitelisted CSSOM color write. They are therefore restricted
    /// to strict hex colors and currentColor; CSS functions, arbitrary names and empty values fail
    /// fast instead of being interpreted as CSS by the browser.
    /// </summary>
    /// <param name="color">The unsupported palette value to reject.</param>
    [Theory]
    [InlineData("url(javascript:alert(1))")]
    [InlineData("expression(alert(1))")]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("")]
    public void LoadingBarOptions_RejectUnsupportedPaletteValues(string color)
    {
        Services.AddLoadingBar(options => options.Colors = new[] { color });

        using var provider = Services.BuildServiceProvider();
        var ex = Assert.Throws<OptionsValidationException>(
            () => _ = provider.GetRequiredService<IOptions<LoadingBarOptions>>().Value);

        Assert.Contains("#RRGGBB", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The accepted palette shape matches the browser-side validator in financeManager.js exactly:
    /// strict 6/8 digit hex colors plus the deliberate currentColor keyword.
    /// </summary>
    [Fact]
    public void LoadingBarOptions_AcceptStrictHexColorsAndCurrentColor()
    {
        Services.AddLoadingBar(options => options.Colors = new[] { "#112233", "#11223344", "currentColor" });

        using var provider = Services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<LoadingBarOptions>>().Value;

        Assert.Equal(new[] { "#112233", "#11223344", "currentColor" }, options.Colors);
    }

}
