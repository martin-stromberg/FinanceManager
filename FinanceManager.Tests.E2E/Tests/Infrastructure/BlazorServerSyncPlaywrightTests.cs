namespace FinanceManager.Tests.E2E;

/// <summary>
/// Controlled regression tests for the navigation-safe, injection-safe central stability wait
/// <see cref="BlazorServerSync.WaitForStableElementAsync"/> and the baseline capture
/// <see cref="BlazorServerSync.CaptureElementBaselineAsync"/>. Each test runs against a DOM fully
/// controlled via <c>SetContentAsync</c> — no app navigation, no seeding — because the syntactic
/// validity of the generated JavaScript and the departure semantics are only falsifiable by execution
/// in a real JavaScript engine, while the controlled DOM keeps the tests minimal and deterministic.
/// </summary>
public sealed class BlazorServerSyncPlaywrightTests : IClassFixture<BlazorServerSyncBrowserFixture>
{
    private readonly BlazorServerSyncBrowserFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="BlazorServerSyncPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared browser-only fixture (no application server).</param>
    public BlazorServerSyncPlaywrightTests(BlazorServerSyncBrowserFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<IPage> NewPageAsync()
    {
        var context = await _fixture.Browser.NewContextAsync();
        return await context.NewPageAsync();
    }

    /// <summary>
    /// A valid CSS selector containing an apostrophe (<c>[data-kind='x']</c>) must be processed without
    /// a script syntax error: baseline capture and the stability wait run successfully against an element
    /// carrying exactly this attribute. Departure is triggered in-place so the wait can complete.
    /// </summary>
    [Fact]
    public async Task WaitForStableElementAsync_ApostropheSelector_CompletesWithoutScriptError()
    {
        var page = await NewPageAsync();
        const string selector = "[data-kind='x']";
        await page.SetContentAsync("<div data-kind='x'><span>v1</span></div>");

        await BlazorServerSync.CaptureElementBaselineAsync(page, selector, "__e2eStableCard");
        await page.EvaluateAsync(
            "sel => { document.querySelector(sel).innerHTML = '<span>v2</span>'; }",
            selector);

        await BlazorServerSync.WaitForStableElementAsync(
            page, selector, "__e2eStableCard", "The apostrophe selector element did not become stable",
            quietMilliseconds: 100, timeoutMilliseconds: 5_000);
    }

    /// <summary>
    /// A state key that is not a valid JavaScript identifier (<c>__e2e-stable-key</c> with dashes) must
    /// be processed without a script syntax error thanks to the <c>window[stateKey]</c> bracket access.
    /// </summary>
    [Fact]
    public async Task WaitForStableElementAsync_NonIdentifierStateKey_CompletesWithoutScriptError()
    {
        var page = await NewPageAsync();
        const string selector = ".card-view";
        const string stateKey = "__e2e-stable-key";
        await page.SetContentAsync("<div class='card-view'><span>v1</span></div>");

        await BlazorServerSync.CaptureElementBaselineAsync(page, selector, stateKey);
        await page.EvaluateAsync(
            "sel => { document.querySelector(sel).innerHTML = '<span>v2</span>'; }",
            selector);

        await BlazorServerSync.WaitForStableElementAsync(
            page, selector, stateKey, "The non-identifier state key element did not become stable",
            quietMilliseconds: 100, timeoutMilliseconds: 5_000);
    }

    /// <summary>
    /// Negative departure proof against false green: while the captured predecessor state is visible
    /// unchanged, the wait must never complete — the expected timeout is the passing criterion.
    /// </summary>
    [Fact]
    public async Task WaitForStableElementAsync_UnchangedBaseline_DoesNotComplete()
    {
        var page = await NewPageAsync();
        const string selector = ".card-view";
        const string stateKey = "__e2eStableCard";
        await page.SetContentAsync("<div class='card-view'><span>static</span></div>");

        await BlazorServerSync.CaptureElementBaselineAsync(page, selector, stateKey);

        await Assert.ThrowsAsync<Xunit.Sdk.XunitException>(() => BlazorServerSync.WaitForStableElementAsync(
            page, selector, stateKey, "unchanged baseline must never become stable",
            quietMilliseconds: 200, timeoutMilliseconds: 2_500));
    }

    /// <summary>
    /// Positive departure proof for the replacement variant: after the baseline capture the wait
    /// completes within the normal timeout when the element is replaced by a new instance
    /// (departure signals a/b).
    /// </summary>
    [Fact]
    public async Task WaitForStableElementAsync_AfterReplacementDeparture_CompletesAfterQuietInterval()
    {
        var page = await NewPageAsync();
        try
        {
            const string selector = ".card-view";
            await page.SetContentAsync("<div class='card-view'><span>v1</span></div>");
            await BlazorServerSync.CaptureElementBaselineAsync(page, selector, "__e2eReplace");
            await page.EvaluateAsync(
                "sel => { document.querySelector(sel).outerHTML = \"<div class='card-view'><span>v2</span></div>\"; }",
                selector);
            await BlazorServerSync.WaitForStableElementAsync(
                page, selector, "__e2eReplace", "The replaced element did not become stable",
                quietMilliseconds: 100, timeoutMilliseconds: 5_000);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    /// <summary>
    /// Positive departure proof for the in-place variant: after the baseline capture the wait
    /// completes within the normal timeout when the same instance is patched in-place via
    /// <c>innerHTML</c> (departure signal c, the Blazor in-place case).
    /// </summary>
    [Fact]
    public async Task WaitForStableElementAsync_AfterInPlaceDeparture_CompletesAfterQuietInterval()
    {
        var page = await NewPageAsync();
        try
        {
            const string selector = ".card-view";
            await page.SetContentAsync("<div class='card-view'><span>v1</span></div>");
            await BlazorServerSync.CaptureElementBaselineAsync(page, selector, "__e2eInPlace");
            await page.EvaluateAsync(
                "sel => { document.querySelector(sel).innerHTML = '<span>v2</span>'; }",
                selector);
            await BlazorServerSync.WaitForStableElementAsync(
                page, selector, "__e2eInPlace", "The in-place patched element did not become stable",
                quietMilliseconds: 100, timeoutMilliseconds: 5_000);
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }

    /// <summary>
    /// Pins the mandatory failure behaviour of the baseline capture: when the selector matches nothing,
    /// a <see cref="Xunit.Sdk.XunitException"/> carrying the selector and the URL is thrown instead of
    /// silently continuing baseline-free.
    /// </summary>
    [Fact]
    public async Task CaptureElementBaselineAsync_NoMatchingElement_FailsTest()
    {
        var page = await NewPageAsync();
        await page.SetContentAsync("<div class='something-else'>content</div>");

        var ex = await Assert.ThrowsAsync<Xunit.Sdk.XunitException>(() =>
            BlazorServerSync.CaptureElementBaselineAsync(page, ".card-view", "__e2eStableCard"));

        Assert.Contains(".card-view", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Url:", ex.Message, StringComparison.Ordinal);
    }
}

/// <summary>
/// Minimal browser-only class fixture for the controlled <see cref="BlazorServerSync"/> regression
/// tests: launches a headless Chromium instance without any application server, because the controlled
/// DOM tests are app-independent.
/// </summary>
public sealed class BlazorServerSyncBrowserFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    /// <summary>The shared headless browser instance.</summary>
    /// <returns>The initialized shared headless browser instance.</returns>
    public IBrowser Browser => _browser ?? throw new InvalidOperationException("The browser is not initialized.");

    /// <inheritdoc/>
    public async ValueTask InitializeAsync()
    {
        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        // The controlled DOM tests are app- and engine-independent, so they follow the configurable
        // default engine (PLAYWRIGHT_BROWSER_ENGINE) instead of pinning Chromium - on hosts with a
        // broken Chromium frame pipeline the sync-helper evidence stays producible through Firefox.
        var options = new PlaywrightTestOptions();
        _browser = await BrowserLaunchHelper.LaunchBrowserAsync(_playwright, options.DefaultEngine, headless: true, channel: null);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_browser != null)
        {
            await _browser.CloseAsync();
        }
        _playwright?.Dispose();
    }
}
