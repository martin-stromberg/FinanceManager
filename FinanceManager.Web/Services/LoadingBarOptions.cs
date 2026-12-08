namespace FinanceManager.Web.Services;

/// <summary>
/// Central configuration for the application-wide loading bar. Identity, host CSS class and the
/// random-color palette remain configurable. Geometry is deliberately restricted to the single
/// productive profile because the CSP-compatible implementation uses one static external CSS file;
/// per-instance geometry overrides are not supported.
/// </summary>
public sealed class LoadingBarOptions
{
    internal const string SupportedHeight = "3px";
    internal const string SupportedTop = "0";
    internal const string SupportedMobileTop = "54px";
    internal const string SupportedMobileBreakpoint = "900px";
    internal const int SupportedZIndex = 1200;

    internal const string UnsupportedGeometryMessage =
        "The CSP-compatible loading bar supports exactly one geometry profile: Height='3px', Top='0', MobileTop='54px', MobileBreakpoint='900px', ZIndex=1200. Configure the geometry in wwwroot/css/app.LoadingBar.css instead of using inline-style fallbacks.";

    /// <summary>
    /// Gets or sets the loading bar element id.
    /// </summary>
    public string ElementId { get; set; } = "fm-loading-bar";

    /// <summary>
    /// Gets or sets an additional host CSS class.
    /// </summary>
    public string? CssClass { get; set; }

    /// <summary>
    /// Gets or sets the palette from which each start chooses one random color.
    /// </summary>
    public IReadOnlyList<string> Colors { get; set; } = new[] { "currentColor" };

    /// <summary>
    /// Gets or sets the bar height. Only <c>3px</c> is supported by the static CSP-compatible stylesheet.
    /// </summary>
    public string Height { get; set; } = SupportedHeight;

    /// <summary>
    /// Gets or sets the desktop top offset. Only <c>0</c> is supported by the static CSP-compatible stylesheet.
    /// </summary>
    public string Top { get; set; } = SupportedTop;

    /// <summary>
    /// Gets or sets the mobile top offset. Only <c>54px</c> is supported by the static CSP-compatible stylesheet.
    /// </summary>
    public string MobileTop { get; set; } = SupportedMobileTop;

    /// <summary>
    /// Gets or sets the mobile breakpoint. Only <c>900px</c> is supported by the static CSP-compatible stylesheet.
    /// </summary>
    public string MobileBreakpoint { get; set; } = SupportedMobileBreakpoint;

    /// <summary>
    /// Gets or sets the z-index. Only <c>1200</c> is supported by the static CSP-compatible stylesheet.
    /// </summary>
    public int ZIndex { get; set; } = SupportedZIndex;

    internal bool HasSupportedGeometry()
        => string.Equals(Height, SupportedHeight, StringComparison.Ordinal)
            && string.Equals(Top, SupportedTop, StringComparison.Ordinal)
            && string.Equals(MobileTop, SupportedMobileTop, StringComparison.Ordinal)
            && string.Equals(MobileBreakpoint, SupportedMobileBreakpoint, StringComparison.Ordinal)
            && ZIndex == SupportedZIndex;
}
