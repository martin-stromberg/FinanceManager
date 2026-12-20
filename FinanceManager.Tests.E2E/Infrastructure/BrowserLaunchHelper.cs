using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Central, exclusive browser launch path for all Playwright browser starts of the E2E project
/// (issue #705). This is the only file in the project allowed to invoke Playwright's launch
/// methods — enforced by the architecture scan guard
/// <c>FinanceManager.Tests/Architecture/ChromiumLaunchGuardTests.cs</c>. Chromium launches carry
/// the chromium-internal switches <c>--disable-custom-jumplist</c> and <c>--test-type</c> so
/// Windows test runs no longer flood <c>%AppData%\Microsoft\Windows\Recent\CustomDestinations</c>
/// with jumplist artifacts of temporary browser profiles. The switches are chromium-internal and
/// not rendered into page output, but they are not behavior-neutral either — see
/// <see cref="TestTypeArgument"/> for the precisely separated evidence and the consciously
/// accepted test side effects. Firefox and WebKit launches deliberately receive
/// no chromium args;
/// they share the same central path so future cross-engine launch concerns stay in one place.
/// The public entry point is intentionally named <c>LaunchBrowserAsync</c> (not
/// <c>LaunchAsync</c>) so that callers never contain the forbidden scan literal.
/// </summary>
internal static class BrowserLaunchHelper
{
    /// <summary>
    /// The chromium-internal command line switch that suppresses the per-profile Windows
    /// jumplist artifacts of temporary test browser profiles on older chromium paths. Kept as
    /// part of the issue #705 contract, even though current chromium versions no longer honor
    /// it alone (see <see cref="TestTypeArgument"/>).
    /// </summary>
    internal const string DisableCustomJumplistArgument = "--disable-custom-jumplist";

    /// <summary>
    /// The chromium-internal command line switch <c>--test-type</c>, intended for test harnesses.
    /// Evidence, deliberately kept precise:
    /// <list type="bullet">
    /// <item>Chromium (source-proven): in Chromium HEAD, <c>JumpListUpdater::IsEnabled()</c> in
    /// <c>chrome/browser/jumplist_updater_win.cc</c> is suppressed by <c>switches::kTestType</c> —
    /// see https://chromium.googlesource.com/chromium/chromium/+/HEAD/chrome/browser/jumplist_updater_win.cc</item>
    /// <item>msedge (proprietary): Edge cannot be source-verified; the suppression of the
    /// <c>*.customDestinations-ms</c> artifacts is an empirical local observation that must be
    /// re-evidenced with Edge version and date in the final test-results.md of the issue #705
    /// verification — it is not a version-spanning proof.</item>
    /// <item>Accepted side effects: <c>--test-type</c> changes further test-oriented behavior in
    /// Chromium (among others test infobars are suppressed and shutdown behavior is influenced).
    /// This is consciously accepted because this launcher exclusively serves
    /// test/screenshot/diagnostic browser automation — it never launches a production
    /// browser.</item>
    /// </list>
    /// </summary>
    internal const string TestTypeArgument = "--test-type";

    /// <summary>
    /// Creates the launch options for the requested engine: headless mode is always applied;
    /// only for <see cref="PlaywrightBrowserEngine.Chromium"/> are the jumplist-suppression args
    /// and — when configured — the browser channel (e.g. <c>msedge</c>) set. Firefox and WebKit
    /// options deliberately receive no args because the switch is chromium-internal.
    /// </summary>
    /// <param name="engine">The browser engine the options are created for.</param>
    /// <param name="headless">Whether the browser is launched headless.</param>
    /// <param name="channel">The browser channel to use for chromium (e.g. <c>msedge</c>), or <see langword="null"/>/empty for the bundled build.</param>
    /// <returns>The configured launch options.</returns>
    internal static BrowserTypeLaunchOptions CreateOptions(PlaywrightBrowserEngine engine, bool headless, string? channel)
    {
        var options = new BrowserTypeLaunchOptions
        {
            Headless = headless,
        };

        if (engine == PlaywrightBrowserEngine.Chromium)
        {
            options.Args = new[] { DisableCustomJumplistArgument, TestTypeArgument };
            if (!string.IsNullOrWhiteSpace(channel))
            {
                options.Channel = channel;
            }
        }

        return options;
    }

    /// <summary>
    /// Launches a browser of the requested engine through the single central launch path. For
    /// chromium with a configured channel the previous fallback semantics are preserved: when the
    /// channel launch fails (e.g. Edge is not installed) the launch is retried once without a
    /// channel, both attempts using the same options object including the jumplist-suppression
    /// args. For non-chromium engines — and for chromium launches that already run without a
    /// channel — a failure is rethrown unmodified because there is nothing to fall back to.
    /// </summary>
    /// <param name="playwright">The Playwright instance to launch from.</param>
    /// <param name="engine">The browser engine to launch.</param>
    /// <param name="headless">Whether the browser is launched headless.</param>
    /// <param name="channel">The chromium browser channel (e.g. <c>msedge</c>), or <see langword="null"/>/empty for the bundled build.</param>
    /// <returns>A task that resolves to the launched browser instance.</returns>
    internal static async Task<IBrowser> LaunchBrowserAsync(IPlaywright playwright, PlaywrightBrowserEngine engine, bool headless, string? channel)
    {
        var browserType = engine switch
        {
            PlaywrightBrowserEngine.Chromium => playwright.Chromium,
            PlaywrightBrowserEngine.Firefox => playwright.Firefox,
            PlaywrightBrowserEngine.WebKit => playwright.Webkit,
            _ => throw new ArgumentOutOfRangeException(nameof(engine), engine, "Unsupported Playwright browser engine.")
        };

        var options = CreateOptions(engine, headless, channel);

        try
        {
            return await browserType.LaunchAsync(options);
        }
        catch
        {
            if (engine == PlaywrightBrowserEngine.Chromium
                && !string.IsNullOrWhiteSpace(channel)
                && !string.Equals(channel, "chromium", StringComparison.OrdinalIgnoreCase))
            {
                options.Channel = null;
                return await browserType.LaunchAsync(options);
            }

            throw;
        }
    }
}
