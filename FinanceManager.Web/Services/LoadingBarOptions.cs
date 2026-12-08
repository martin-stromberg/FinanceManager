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

    internal const string UnsupportedColorsMessage =
        "The CSP-compatible loading-bar palette supports only strict #RRGGBB/#RRGGBBAA hex colors or currentColor. CSS functions, color names and empty entries are rejected before values can reach the CSSOM bridge.";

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

    internal bool HasSupportedColors()
        => Colors.Count > 0 && Colors.All(static color => IsSupportedColor(color));

    private static bool IsSupportedColor(string? color)
    {
        if (string.IsNullOrWhiteSpace(color))
        {
            return false;
        }

        var value = color.Trim();
        if (string.Equals(value, "currentColor", StringComparison.Ordinal))
        {
            return true;
        }

        if (value.Length is not (7 or 9) || value[0] != '#')
        {
            return false;
        }

        for (var i = 1; i < value.Length; i++)
        {
            var c = value[i];
            var isHex = c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F';
            if (!isHex)
            {
                return false;
            }
        }

        return true;
    }
}
