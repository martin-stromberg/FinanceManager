namespace FinanceManager.Web.ViewModels.Common;

/// <summary>
/// Central width-token mapping for the CSP inline-style migration (Issue #672).
/// Maps every inventoried <see cref="ListColumn.Width"/> caller value and every
/// <c>OverlayMaxWidth</c> parameter value to a finite CSS token class defined in
/// <c>wwwroot/css/app.css</c>. Unknown values deliberately produce no class;
/// the rendered element then keeps its natural width. This fallback is the
/// documented behavior for non-tokenizable widths and must be revisited if a
/// real caller ever depends on it.
/// </summary>
public static class FmWidthTokens
{
    private static readonly IReadOnlyDictionary<string, string> ColumnWidthTokens =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["2.5%"] = "fm-w-pct-2-5",
            ["5%"] = "fm-w-pct-5",
            ["7%"] = "fm-w-pct-7",
            ["8%"] = "fm-w-pct-8",
            ["9%"] = "fm-w-pct-9",
            ["10%"] = "fm-w-pct-10",
            ["12%"] = "fm-w-pct-12",
            ["14%"] = "fm-w-pct-14",
            ["15%"] = "fm-w-pct-15",
            ["18%"] = "fm-w-pct-18",
            ["20%"] = "fm-w-pct-20",
            ["22%"] = "fm-w-pct-22",
            ["25%"] = "fm-w-pct-25",
            ["26%"] = "fm-w-pct-26",
            ["28%"] = "fm-w-pct-28",
            ["30%"] = "fm-w-pct-30",
            ["40%"] = "fm-w-pct-40",
            ["48px"] = "fm-w-px-48",
            ["56px"] = "fm-w-px-56",
            ["80px"] = "fm-w-px-80",
            ["110px"] = "fm-w-px-110",
            ["120px"] = "fm-w-px-120",
            ["160px"] = "fm-w-px-160",
            ["180px"] = "fm-w-px-180",
        };

    private static readonly IReadOnlyDictionary<string, string> OverlayWidthTokens =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["min(60rem, 95vw)"] = "fm-overlay-xl",
        };

    /// <summary>
    /// The token class reproducing the previous <c>90vH</c> overlay fallback width.
    /// </summary>
    public const string DefaultOverlayToken = "fm-overlay-default";

    /// <summary>
    /// Resolves a <see cref="ListColumn.Width"/> value to its CSS token class.
    /// </summary>
    /// <param name="width">The raw width string of the column, may be null or empty.</param>
    /// <returns>
    /// The token class name, or <c>null</c> when the width is empty (fill column) or unknown.
    /// An unknown width never produces inline styles; the column falls back to its natural width.
    /// </returns>
    public static string? GetColumnWidthClass(string? width)
    {
        if (string.IsNullOrWhiteSpace(width))
        {
            return null;
        }

        return ColumnWidthTokens.TryGetValue(width.Trim(), out var token) ? token : null;
    }

    /// <summary>
    /// Resolves an <c>OverlayMaxWidth</c> parameter value to its CSS token class.
    /// </summary>
    /// <param name="maxWidth">The raw overlay max-width string, may be null or empty.</param>
    /// <returns>
    /// The token class for the value, the default token when no value was supplied,
    /// or the default token for unknown values (documented fallback: overlay keeps the
    /// same width as the previous <c>90vH</c> fallback instead of an arbitrary inline width).
    /// </returns>
    public static string GetOverlayWidthClass(string? maxWidth)
    {
        if (string.IsNullOrWhiteSpace(maxWidth))
        {
            return DefaultOverlayToken;
        }

        return OverlayWidthTokens.TryGetValue(maxWidth.Trim(), out var token) ? token : DefaultOverlayToken;
    }

    /// <summary>
    /// All registered column width values, for inventory and test verification.
    /// </summary>
    public static IEnumerable<string> RegisteredColumnWidths => ColumnWidthTokens.Keys;
}
