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
}
