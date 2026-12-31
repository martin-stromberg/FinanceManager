using System.Globalization;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Screenshot and geometry conventions of the reconciliation visual evidence. Captures cover the real
/// responsive matrix in the product's only theme: dark mode. The dark-only product truth was explicitly
/// confirmed by the user on 2026-12-29 after the earlier light/dark file pairs were found to be identical
/// pseudo evidence. Assertions use bounding boxes, overflow state and computed font/contrast properties
/// instead of pixel-perfect image comparison.
/// </summary>
internal static class ReconciliationVisualEvidence
{
    private static readonly (string Name, bool Mobile)[] Matrix =
    [
        ("desktop-dark", false),
        ("mobile-dark", true)
    ];

    private static readonly string RunId = $"{DateTimeOffset.UtcNow:yyyyMMddTHHmmssZ}-{Guid.NewGuid():N}";
    private static readonly object ManifestGate = new();
    private static readonly List<string> ManifestCaptures = [];
    private static readonly HashSet<string> ManifestEngines = new(StringComparer.Ordinal);

    /// <summary>
    /// Captures one browser state in responsive desktop/mobile sessions, both with dark system color-scheme
    /// emulation and with an explicit assertion that the application really renders its only dark theme.
    /// The caller supplies state-specific readiness and content assertions; this method adds the common
    /// horizontal-overflow and readability checks and stores full-page acceptance screenshots in a fresh
    /// run-specific directory, so stale artifacts from the former pseudo light/dark matrix cannot be
    /// mistaken for current evidence.
    /// </summary>
    /// <param name="fixture">Gestartete Webanwendungs-Fixture des Tests.</param>
    /// <param name="username">Benutzername für die UI-Anmeldung.</param>
    /// <param name="password">Kennwort des Testbenutzers für die UI-Anmeldung.</param>
    /// <param name="stateName">Dateiname beziehungsweise Bezeichnung des erfassten Zustands.</param>
    /// <param name="relativeUrl">Relative Route des zu erfassenden Anwendungszustands.</param>
    /// <param name="stateAssertions">Zustandsspezifische Browserprüfungen des E2E-Nachweises.</param>
    public static async Task CaptureResponsiveDarkEvidenceAsync(
        PlaywrightWebAppFixture fixture,
        string username,
        string password,
        string stateName,
        string? relativeUrl,
        Func<IPage, Task> stateAssertions)
    {
        foreach (var mode in Matrix)
        {
            await using var session = await fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
            {
                Locale = "en-US",
                ColorScheme = ColorScheme.Dark,
                ViewportSize = mode.Mobile
                    ? new ViewportSize { Width = 390, Height = 844 }
                    : new ViewportSize { Width = 1280, Height = 900 },
                IsMobile = mode.Mobile,
                HasTouch = mode.Mobile
            });
            var page = session.Page;
            await ReconciliationBrowserFlow.LoginThroughUiAsync(session, fixture.BaseUrl, username, password);
            if (!string.IsNullOrWhiteSpace(relativeUrl))
            {
                await page.GotoAsync(relativeUrl);
                await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
            }

            await stateAssertions(page).ConfigureAwait(false);
            await AssertDarkProductThemeAsync(page).ConfigureAwait(false);
            await AssertNoHorizontalPageOverflowAsync(page).ConfigureAwait(false);
            var fileName = $"reconciliation-{stateName}-{mode.Name}.png";
            await CaptureAsync(page, fileName).ConfigureAwait(false);
            // Engine- and theme-aware evidence: the screenshots are only attributable when the producing
            // engine and the confirmed dark-only product decision are recorded next to them. Every capture
            // refreshes the manifest of this run-specific directory.
            WriteEvidenceManifest(session.Engine, fileName);
        }
    }

    private static void WriteEvidenceManifest(PlaywrightBrowserEngine engine, string fileName)
    {
        try
        {
            lock (ManifestGate)
            {
                var directory = GetCaptureDirectory();
                Directory.CreateDirectory(directory);
                ManifestEngines.Add(engine.ToString());
                ManifestCaptures.Add($"{fileName}|{DateTime.UtcNow:O}|{engine}");
                var lines = new List<string>
                {
                    "evidenceVersion=2",
                    $"runId={RunId}",
                    $"browserEngines={string.Join(",", ManifestEngines.Order(StringComparer.Ordinal))}",
                    "productTheme=dark-only",
                    "themeDecision=2026-12-29 user confirmed that the application has only the dark theme and no additional theme is planned",
                    "systemColorSchemeEmulation=dark",
                    "responsiveMatrix=desktop 1280x900; mobile 390x844",
                    $"captureCount={ManifestCaptures.Count}",
                    "captures=file|capturedUtc|browserEngine"
                };
                lines.AddRange(ManifestCaptures);
                File.WriteAllText(Path.Combine(directory, "evidence-manifest.txt"), string.Join(Environment.NewLine, lines) + Environment.NewLine);
            }
        }
        catch
        {
            // Manifest capture is evidence metadata only and must never fail the test itself.
        }
    }

    /// <summary>
    /// Asserts that the browser emulation and the rendered application both really are in dark mode.
    /// This guards the evidence against silently becoming light-themed pseudo evidence in either direction:
    /// the operating-system preference emulation must be dark, the document must carry the product's fixed
    /// dark-mode class, and the effective page colors must be a dark background with light foreground text.
    /// </summary>
    /// <param name="page">Aktive Playwright-Seite des Browsers.</param>
    public static async Task AssertDarkProductThemeAsync(IPage page)
    {
        var probe = await page.EvaluateAsync<DarkThemeProbe>(
            """
            () => {
                const parseColor = value => {
                    const match = /rgba?\(([^)]+)\)/.exec(value || '');
                    if (!match) return null;
                    const parts = match[1].split(',').map(part => Number.parseFloat(part.trim()));
                    return { r: parts[0], g: parts[1], b: parts[2], a: parts.length > 3 ? parts[3] : 1 };
                };
                const rootStyle = window.getComputedStyle(document.documentElement);
                const bodyStyle = window.getComputedStyle(document.body);
                return {
                    bodyClass: document.body ? document.body.className : '',
                    rootColorScheme: rootStyle.colorScheme,
                    prefersDark: window.matchMedia('(prefers-color-scheme: dark)').matches,
                    prefersLight: window.matchMedia('(prefers-color-scheme: light)').matches,
                    background: parseColor(rootStyle.backgroundColor),
                    foreground: parseColor(bodyStyle.color)
                };
            }
            """);
        Assert.Contains("dark-mode", probe.BodyClass.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Assert.True(probe.PrefersDark, "The visual evidence session must emulate prefers-color-scheme: dark.");
        Assert.False(probe.PrefersLight, "The visual evidence session must not simultaneously report prefers-color-scheme: light.");
        Assert.Contains("dark", probe.RootColorScheme, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(probe.Background);
        Assert.NotNull(probe.Foreground);
        var backgroundLuminance = CalculateRelativeLuminance(probe.Background!);
        var foregroundLuminance = CalculateRelativeLuminance(probe.Foreground!);
        Assert.True(backgroundLuminance < 0.2,
            $"The dark-only evidence background must actually be dark, relative luminance was {backgroundLuminance.ToString("0.000", CultureInfo.InvariantCulture)}.");
        Assert.True(foregroundLuminance > 0.5,
            $"The dark-only evidence foreground must actually be light, relative luminance was {foregroundLuminance.ToString("0.000", CultureInfo.InvariantCulture)}.");
    }

    /// <summary>
    /// Asserts that a notification is horizontally contained in its container, its text is readable
    /// and its dismiss glyph contrasts against the notification surface. The close symbol of the
    /// sprite draws with stroke="currentColor", so the computed button color is exactly the glyph
    /// color; the WCAG non-text minimum of 3:1 applies to it (usability review finding N1).
    /// </summary>
    /// <param name="page">Aktive Playwright-Seite des Browsers.</param>
    /// <param name="notificationText">Sichtbarer Text der zu öffnenden Benachrichtigung.</param>
    public static async Task AssertNotificationGeometryAsync(IPage page, string notificationText)
    {
        var item = page.Locator(".notif-item", new() { HasText = notificationText }).First;
        await item.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await AssertHorizontallyInsideAsync(page, ".notif-item", ".notif-container", "notification").ConfigureAwait(false);
        await AssertReadableTextAsync(item.Locator(".notif-text").First, 4.0, "notification text").ConfigureAwait(false);
        await AssertReadableTextAsync(item.Locator(".notif-dismiss").First, 3.0, "notification dismiss glyph").ConfigureAwait(false);
    }

    /// <summary>
    /// Asserts that the desktop table or the mobile card representation stays horizontally inside
    /// the list content panel and that visible amount text is readable.
    /// </summary>
    /// <param name="page">Aktive Playwright-Seite des Browsers.</param>
    public static async Task AssertProtocolGeometryAsync(IPage page)
    {
        var isMobile = page.ViewportSize?.Width <= 900;
        var hasMobileCards = isMobile && await page.Locator(".generic-list-mobile-card").CountAsync() > 0;
        var contentSelector = !isMobile
            ? ".generic-list-table-wrap"
            : hasMobileCards ? ".generic-list-mobile-cards" : ".account-reconciliation-summary";
        await AssertHorizontallyInsideAsync(page, contentSelector, ".card-page-content", "protocol list representation").ConfigureAwait(false);
        var overflowingContent = await page.Locator(contentSelector).EvaluateAsync<bool>("el => el.scrollWidth > el.clientWidth + 2");
        Assert.False(overflowingContent, $"{contentSelector} must not overflow horizontally.");
        await AssertReadableTextAsync(page, $"{contentSelector}", 4.0, "protocol text").ConfigureAwait(false);
    }

    /// <summary>
    /// Asserts horizontal containment of the first match of an inner selector inside the first match
    /// of its container selector with a small anti-rounding tolerance.
    /// </summary>
    /// <param name="page">Aktive Playwright-Seite des Browsers.</param>
    /// <param name="innerSelector">CSS-Selektor des inneren, horizontal zu prüfenden Elements.</param>
    /// <param name="containerSelector">CSS-Selektor des umgebenden Containers.</param>
    /// <param name="label">Lesbare Bezeichnung des geprüften Elements für Assertion-Meldungen.</param>
    public static async Task AssertHorizontallyInsideAsync(IPage page, string innerSelector, string containerSelector, string label)
    {
        var inner = page.Locator(innerSelector).First;
        var container = page.Locator(containerSelector).First;
        var innerBox = await inner.BoundingBoxAsync();
        var containerBox = await container.BoundingBoxAsync();
        Assert.NotNull(innerBox);
        Assert.NotNull(containerBox);
        const float tolerance = 3f;
        Assert.True(innerBox!.X >= containerBox!.X - tolerance,
            $"{label} overflows the container on the left: inner x={innerBox.X}, container x={containerBox.X}.");
        Assert.True(innerBox.X + innerBox.Width <= containerBox.X + containerBox.Width + tolerance,
            $"{label} overflows the container on the right: inner right={innerBox.X + innerBox.Width}, container right={containerBox.X + containerBox.Width}.");
    }

    /// <summary>
    /// Asserts a conservative minimum font size and approximate WCAG contrast for visible text.
    /// Transparent element backgrounds are evaluated against the nearest non-transparent ancestor
    /// color available through computed styles; this is deliberately a guard rather than a pixel test.
    /// </summary>
    /// <param name="page">Aktive Playwright-Seite des Browsers.</param>
    /// <param name="selector">CSS-Selektor des sichtbaren Textelements.</param>
    /// <param name="minimumContrast">Minimal zulässiges Kontrastverhältnis.</param>
    /// <param name="label">Lesbare Bezeichnung des geprüften Elements für Assertion-Meldungen.</param>
    public static Task AssertReadableTextAsync(IPage page, string selector, double minimumContrast, string label)
        => AssertReadableTextAsync(page.Locator(selector).First, minimumContrast, label);

    /// <summary>
    /// Asserts a conservative minimum font size and approximate WCAG contrast for the given locator.
    /// Semi-transparent element backgrounds are alpha-composited over their ancestors in paint order
    /// so warn/danger overlays are evaluated as rendered rather than at full opacity.
    /// </summary>
    /// <param name="element">Zu prüfendes gerendertes Element.</param>
    /// <param name="minimumContrast">Minimal zulässiges Kontrastverhältnis.</param>
    /// <param name="label">Lesbare Bezeichnung des geprüften Elements für Assertion-Meldungen.</param>
    public static async Task AssertReadableTextAsync(ILocator element, double minimumContrast, string label)
    {
        Assert.Equal(1, await element.CountAsync());
        var style = await element.EvaluateAsync<ComputedTextStyle>(
            """
            el => {
                const parseColor = value => {
                    const match = /rgba?\(([^)]+)\)/.exec(value || '');
                    if (!match) return null;
                    const parts = match[1].split(',').map(part => Number.parseFloat(part.trim()));
                    return { r: parts[0], g: parts[1], b: parts[2], a: parts.length > 3 ? parts[3] : 1 };
                };
                // Collect the background chain top-down, then composite source-over from the
                // document canvas (white, the browser default) upwards so translucent overlays
                // are measured with the color they actually render with.
                const chain = [];
                let current = el;
                while (current) {
                    const candidate = parseColor(window.getComputedStyle(current).backgroundColor);
                    if (candidate && candidate.a > 0) chain.push(candidate);
                    current = current.parentElement;
                }
                let background = { r: 255, g: 255, b: 255, a: 1 };
                for (let i = chain.length - 1; i >= 0; i--) {
                    const over = chain[i];
                    background = {
                        r: (over.r * over.a) + (background.r * (1 - over.a)),
                        g: (over.g * over.a) + (background.g * (1 - over.a)),
                        b: (over.b * over.a) + (background.b * (1 - over.a)),
                        a: over.a + (background.a * (1 - over.a))
                    };
                }
                const computed = window.getComputedStyle(el);
                return {
                    fontSize: Number.parseFloat(computed.fontSize),
                    foreground: parseColor(computed.color),
                    background,
                    display: computed.display,
                    visibility: computed.visibility
                };
            }
            """);
        Assert.NotEqual("none", style.Display);
        Assert.NotEqual("hidden", style.Visibility);
        Assert.True(style.FontSize >= 10.5, $"{label} font size must stay readable, actual {style.FontSize.ToString(CultureInfo.InvariantCulture)} px.");
        Assert.NotNull(style.Foreground);
        var contrast = CalculateContrast(style.Foreground!, style.Background);
        Assert.True(contrast >= minimumContrast,
            $"{label} contrast must be at least {minimumContrast.ToString(CultureInfo.InvariantCulture)}, actual {contrast.ToString("0.00", CultureInfo.InvariantCulture)}.");
    }

    private static async Task AssertNoHorizontalPageOverflowAsync(IPage page)
    {
        var overflow = await page.EvaluateAsync<bool>(
            """
            () => {
                const root = document.documentElement;
                const body = document.body;
                const width = Math.max(root ? root.scrollWidth : 0, body ? body.scrollWidth : 0);
                const clientWidth = root ? root.clientWidth : window.innerWidth;
                return width > clientWidth + 2;
            }
            """);
        Assert.False(overflow, "The page itself must not overflow horizontally.");
    }

    private static double CalculateContrast(ColorParts foreground, ColorParts background)
    {
        var l1 = CalculateRelativeLuminance(foreground);
        var l2 = CalculateRelativeLuminance(background);
        if (l1 < l2)
        {
            (l1, l2) = (l2, l1);
        }
        return (l1 + 0.05) / (l2 + 0.05);
    }

    private static double CalculateRelativeLuminance(ColorParts color)
    {
        static double Channel(double value)
        {
            var c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }

    private static string GetCaptureDirectory()
        => Path.Combine(AppContext.BaseDirectory, "acceptance-shots", "reconciliation", "dark-only", RunId);

    private static async Task CaptureAsync(IPage page, string fileName)
    {
        var directory = GetCaptureDirectory();
        Directory.CreateDirectory(directory);
        await page.ScreenshotAsync(new() { Path = Path.Combine(directory, fileName), FullPage = true });
    }

    private sealed class ComputedTextStyle
    {
        public double FontSize { get; set; }
        public ColorParts? Foreground { get; set; }
        public ColorParts Background { get; set; } = new();
        public string Display { get; set; } = string.Empty;
        public string Visibility { get; set; } = string.Empty;
    }

    private sealed class DarkThemeProbe
    {
        public string BodyClass { get; set; } = string.Empty;
        public string RootColorScheme { get; set; } = string.Empty;
        public bool PrefersDark { get; set; }
        public bool PrefersLight { get; set; }
        public ColorParts? Background { get; set; }
        public ColorParts? Foreground { get; set; }
    }

    private sealed class ColorParts
    {
        public double R { get; set; }
        public double G { get; set; }
        public double B { get; set; }
        public double A { get; set; }
    }
}
