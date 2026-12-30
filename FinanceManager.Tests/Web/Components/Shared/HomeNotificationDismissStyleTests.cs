using System.Text.RegularExpressions;

namespace FinanceManager.Tests.Web.Components.Shared;

/// <summary>
/// Static style guard for the dismiss button of the home notifications (usability review
/// finding N1). The close symbol of the icon sprite draws with <c>stroke="currentColor"</c>
/// and <c>fill="none"</c>, so the glyph is only visible when the button carries an explicit,
/// contrasting color; without it the generic dark-theme button rule would paint the glyph in
/// the nearly black accent-contrast tone on the dark notification surfaces. These assertions
/// pin the color contract of the theme stylesheet, the state coverage (hover/focus/disabled)
/// and the minimum click target of the base stylesheet.
/// </summary>
public sealed class HomeNotificationDismissStyleTests
{
    /// <summary>
    /// Verifies that the dark theme declares an explicit color for the dismiss button itself,
    /// so <c>currentColor</c> of the stroke-based close symbol resolves to a readable tone.
    /// </summary>
    [Fact]
    public void DarkTheme_ShouldDeclareExplicitColor_ForDismissButton()
    {
        var css = ReadCss("theme.Dark.HomeNotifications.css");

        Assert.True(
            Regex.IsMatch(css, "(?<!\\w)\\.notif-dismiss\\s*\\{[^}]*color\\s*:\\s*var\\(--text\\)", RegexOptions.Singleline),
            "The base .notif-dismiss rule must set color: var(--text) for the stroke-based close glyph.");
    }

    /// <summary>
    /// Verifies that warn notifications override the dismiss color with the warning tone that
    /// matches the warn surface design language.
    /// </summary>
    [Fact]
    public void DarkTheme_ShouldDeclareWarningColor_ForWarnDismissButton()
    {
        var css = ReadCss("theme.Dark.HomeNotifications.css");

        Assert.True(
            Regex.IsMatch(css, "\\.notif-item\\.warn\\s+\\.notif-dismiss\\s*\\{[^}]*color\\s*:\\s*var\\(--warning\\)", RegexOptions.Singleline),
            "Warn notifications must color the dismiss glyph with var(--warning).");
    }

    /// <summary>
    /// Verifies that no fill-based rule targets the dismiss icon any more: the close symbol of
    /// the sprite uses <c>fill="none"</c>, so a fill rule is dead code that only pretends to
    /// style the glyph while the actual stroke stays invisible.
    /// </summary>
    [Fact]
    public void DarkTheme_ShouldNotRelyOnFill_ForStrokeBasedDismissIcon()
    {
        var css = ReadCss("theme.Dark.HomeNotifications.css");

        Assert.False(
            Regex.IsMatch(css, "\\.notif-dismiss[^{]*\\{[^}]*fill\\s*:", RegexOptions.Singleline),
            "The dismiss icon is stroke-based (fill=\"none\"); a fill rule cannot affect it and must not exist.");
    }

    /// <summary>
    /// Verifies that the close symbol of the icon sprite really is stroke-based, which is the
    /// premise of the color contract asserted by this guard. If the sprite ever changes to a
    /// filled glyph, the color contract of the theme must be re-evaluated.
    /// </summary>
    [Fact]
    public void SpriteCloseSymbol_ShouldRemainStrokeBased()
    {
        var sprite = File.ReadAllText(Path.Combine(
            GetRepoRoot(), "FinanceManager.Web", "wwwroot", "icons", "sprite.svg"));

        var match = Regex.Match(sprite, "<symbol\\s+id=\"close\"[^>]*>(?<body>.*?)</symbol>", RegexOptions.Singleline);
        Assert.True(match.Success, "The sprite must contain the close symbol.");
        Assert.Contains("stroke=\"currentColor\"", match.Groups["body"].Value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the hover state keeps the transparent surface (instead of the generic bright
    /// accent button rectangle) and feeds the state back through a visible glyph color.
    /// </summary>
    [Fact]
    public void DarkTheme_ShouldDefineTransparentHover_WithVisibleGlyphColor()
    {
        var css = ReadCss("theme.Dark.HomeNotifications.css");

        Assert.True(
            Regex.IsMatch(css, "\\.notif-dismiss:hover:not\\(:disabled\\)\\s*\\{[^}]*background\\s*:\\s*transparent", RegexOptions.Singleline),
            "The hover state must keep the transparent background of the bare icon button.");
        Assert.True(
            Regex.IsMatch(css, "\\.notif-dismiss:hover:not\\(:disabled\\)\\s*\\{[^}]*color\\s*:\\s*var\\(--accent\\)", RegexOptions.Singleline),
            "The hover state must shift the glyph color to var(--accent) as visible feedback.");
    }

    /// <summary>
    /// Verifies that keyboard users receive a visible focus indicator on the dismiss button.
    /// </summary>
    [Fact]
    public void DarkTheme_ShouldDefineFocusVisibleOutline_ForDismissButton()
    {
        var css = ReadCss("theme.Dark.HomeNotifications.css");

        Assert.True(
            Regex.IsMatch(css, "\\.notif-dismiss:focus-visible\\s*\\{[^}]*outline\\s*:", RegexOptions.Singleline),
            "The dismiss button must show a focus-visible outline.");
    }

    /// <summary>
    /// Verifies the theme-neutral structure contract of the base stylesheet: a minimum click
    /// target for touch users and a recognizable disabled state.
    /// </summary>
    [Fact]
    public void BaseStylesheet_ShouldDefineClickTarget_AndDisabledState()
    {
        var css = ReadCss("app.HomeNotifications.css");

        Assert.True(
            Regex.IsMatch(css, "(?<!\\w)\\.notif-dismiss\\s*\\{[^}]*min-width\\s*:\\s*1\\.75rem", RegexOptions.Singleline),
            "The dismiss button must keep a minimum click target width.");
        Assert.True(
            Regex.IsMatch(css, "(?<!\\w)\\.notif-dismiss\\s*\\{[^}]*min-height\\s*:\\s*1\\.75rem", RegexOptions.Singleline),
            "The dismiss button must keep a minimum click target height.");
        Assert.True(
            Regex.IsMatch(css, "\\.notif-dismiss:disabled\\s*\\{[^}]*opacity\\s*:", RegexOptions.Singleline),
            "The disabled state must be visually recognizable.");
    }

    private static string ReadCss(string fileName)
    {
        // The productive stylesheets carry legacy single-byte umlaut comments; Latin1 preserves
        // every byte losslessly and the asserted rules are pure ASCII either way.
        using var reader = new StreamReader(
            Path.Combine(GetRepoRoot(), "FinanceManager.Web", "wwwroot", "css", fileName),
            System.Text.Encoding.Latin1);
        return reader.ReadToEnd();
    }

    private static string GetRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 4; i++)
        {
            dir = dir.Parent ?? throw new InvalidOperationException("Unable to resolve repository root.");
        }

        return dir.FullName;
    }
}
