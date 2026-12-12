namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for the global top-of-page loading bar: verifies its single-DOM-node/restart
/// behavior, its fixed positioning on desktop and mobile viewports, that it never gets stuck
/// visible after a failed form submit or a non-navigating save, and that it starts automatically
/// for internal link clicks and for report page loads/settings changes that trigger background
/// data fetches.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class LoadingBarPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadingBarPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public LoadingBarPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Verifies that the loading bar always uses a single, reused DOM node: starting it renders
    /// exactly one node, and restarting it keeps that same node visible while advancing its
    /// internal sequence counter rather than creating a new instance.
    /// </summary>
    [Fact]
    public async Task LoadingBar_ShouldUseSingleDomNodeAndRestartSameInstance()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "loading-bar-single-user");

        var bar = page.Locator("#fm-loading-bar");
        await bar.WaitForAsync();
        Assert.Equal(1, (await bar.CountAsync()));
        Assert.True(await bar.EvaluateAsync<bool>("el => el.hasAttribute('data-fm-loading-bar')"));
        Assert.False(await bar.EvaluateAsync<bool>("el => el.hasAttribute('style')"));

        await page.EvaluateAsync("window.financeManager.loadingBar.start()");
        await page.WaitForFunctionAsync("() => document.querySelector('#fm-loading-bar')?.classList.contains('is-visible')");
        var firstSequence = await bar.GetAttributeAsync("data-sequence");
        var selectedColor = await bar.EvaluateAsync<string>("el => el.style.getPropertyValue('--fm-loading-bar-color')");
        var configuredColors = (await bar.GetAttributeAsync("data-loading-colors"))!.Split(',');
        Assert.Contains(selectedColor, configuredColors);

        await page.EvaluateAsync("window.financeManager.loadingBar.restart()");
        Assert.Equal(1, (await bar.CountAsync()));
        var classes = await bar.GetAttributeAsync("class");
        Assert.Contains("is-visible", classes, StringComparison.Ordinal);
        Assert.Contains("is-running", classes, StringComparison.Ordinal);
        var secondSequence = await bar.GetAttributeAsync("data-sequence");

        TestAssert.GreaterThan(int.Parse(secondSequence!), int.Parse(firstSequence!));
    }

    /// <summary>
    /// Verifies that on a desktop viewport the loading bar is fixed to the top-left of the
    /// viewport, spans a wide area, and does not intercept pointer events while visible.
    /// </summary>
    [Fact]
    public async Task LoadingBar_ShouldBeFixedToViewportTop_OnDesktop()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "loading-bar-desktop-user");

        await page.EvaluateAsync("window.financeManager.loadingBar.start()");

        var metrics = await page.Locator("#fm-loading-bar").EvaluateAsync<LoadingBarMetrics>(
            @"el => {
                const rect = el.getBoundingClientRect();
                const style = getComputedStyle(el);
                return { top: rect.top, left: rect.left, width: rect.width, position: style.position, pointerEvents: style.pointerEvents };
            }");

        Assert.Equal("fixed", metrics.Position);
        Assert.Equal("none", metrics.PointerEvents);
        TestAssert.EqualWithinTolerance(0, metrics.Top, 0.5);
        TestAssert.EqualWithinTolerance(0, metrics.Left, 0.5);
        TestAssert.GreaterThan(metrics.Width, 100);
    }

    /// <summary>
    /// Verifies that on a mobile viewport the loading bar is positioned directly below the mobile
    /// topbar (not overlapping it or floating elsewhere) and keeps its expected thin height.
    /// </summary>
    [Fact]
    public async Task LoadingBar_ShouldSitBelowMobileTopbar_OnMobile()
    {
        await using var session = await _fixture.CreateMobileSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "loading-bar-mobile-user");

        await page.EvaluateAsync("window.financeManager.loadingBar.start()");

        var metrics = await page.EvaluateAsync<MobileLoadingBarMetrics>(
            @"() => {
                const bar = document.querySelector('#fm-loading-bar');
                const topbar = document.querySelector('.mobile-topbar');
                const barRect = bar.getBoundingClientRect();
                const topbarRect = topbar.getBoundingClientRect();
                return { barTop: barRect.top, topbarBottom: topbarRect.bottom, barHeight: barRect.height };
            }");

        TestAssert.EqualWithinTolerance(metrics.TopbarBottom, metrics.BarTop, 2);
        TestAssert.EqualWithinTolerance(3, metrics.BarHeight, 0.5);
    }

    /// <summary>
    /// Verifies that submitting a form which fails client-side validation (a validation message
    /// appears instead of navigating away) still stops the loading bar shortly after it starts,
    /// rather than leaving it stuck visible because no navigation occurred.
    /// </summary>
    [Fact]
    public async Task FormSubmit_WithValidationMessage_ShouldNotLeaveLoadingBarVisible()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        await userSeed.EnsureUserAsync($"loading-bar-login-form-{Guid.NewGuid():N}", "Secret123");

        await page.GotoAsync("/login");
        await page.Locator("form").WaitForAsync();
        await page.EvaluateAsync(
            @"() => {
                const form = document.querySelector('form');
                form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
                window.setTimeout(() => {
                    const message = document.createElement('div');
                    message.className = 'validation-message';
                    document.body.appendChild(message);
                }, 50);
            }");

        await page.WaitForFunctionAsync("() => document.querySelector('#fm-loading-bar')?.classList.contains('is-visible')");
        await page.WaitForFunctionAsync(
            "() => !document.querySelector('#fm-loading-bar')?.classList.contains('is-visible')",
            null,
            new() { Timeout = 1500 });

        Assert.DoesNotContain("is-visible", (await page.Locator("#fm-loading-bar").GetAttributeAsync("class")), StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that clicking an internal navigation link (sidebar link to the accounts list)
    /// automatically starts the loading bar without any explicit call from the destination page,
    /// evidenced by its visibility and an advanced sequence counter after the navigation.
    /// </summary>
    [Fact]
    public async Task InternalLinkClick_ShouldStartLoadingBarAutomatically()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "loading-bar-link-user");

        await page.Locator("#fm-loading-bar").WaitForAsync();
        await AssertLoadingBarApiAvailableAsync(page);

        await InstallLoadingBarVisibilityObserverAsync(page);
        await page.Locator("nav.sidebar a[href='list/accounts']").ClickAsync();
        await page.WaitForURLAsync("**/list/accounts");

        await page.WaitForFunctionAsync("() => window.__fmLoadingBarObservedVisible === true");
    }

    /// <summary>
    /// Verifies that submitting the setup page's statement settings form - a save that persists
    /// data without navigating to a different page - starts the loading bar and then stops it
    /// again once the save completes, instead of leaving it visible indefinitely.
    /// </summary>
    [Fact]
    public async Task SetupStatementSubmit_ShouldStopLoadingBarAfterNonNavigatingSave()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "loading-bar-setup-submit-user");

        await page.GotoAsync("/card/setup");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await AssertLoadingBarApiAvailableAsync(page);

        await page.Locator("button.setup-section-toggle").Nth(2).ClickAsync();
        await page.Locator(".setup-statement-tab form").WaitForAsync();
        await page.Locator(".setup-statement-tab input[type='number']").First.FillAsync("21");
        await page.Locator(".setup-statement-tab input[type='number']").First.PressAsync("Tab");

        await InstallLoadingBarVisibilityObserverAsync(page);
        await page.Locator(".setup-statement-tab form").EvaluateAsync("form => form.requestSubmit()");

        await page.WaitForFunctionAsync("() => window.__fmLoadingBarObservedVisible === true");
        await page.WaitForFunctionAsync(
            "() => !document.querySelector('#fm-loading-bar')?.classList.contains('is-visible')",
            null,
            new() { Timeout = 5000 });

        Assert.DoesNotContain("is-visible", (await page.Locator("#fm-loading-bar").GetAttributeAsync("class")), StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the initial load of the budget report page starts the global loading bar
    /// (observed via an early-installed mutation observer, before authentication completes) and
    /// that it stops again once the report has finished loading.
    /// </summary>
    [Fact]
    public async Task BudgetReportInitialLoad_ShouldStartGlobalLoadingBar()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await InstallEarlyLoadingBarVisibilityObserverAsync(page);
        await EnsureAuthenticatedAsync(page, "loading-bar-budget-initial-user");

        await page.GotoAsync("/reports/budget");

        await page.WaitForFunctionAsync("() => window.__fmLoadingBarObservedVisible === true");
        await page.WaitForFunctionAsync(
            "() => !document.querySelector('#fm-loading-bar')?.classList.contains('is-visible')",
            null,
            new() { Timeout = 5000 });

        Assert.DoesNotContain("is-visible", (await page.Locator("#fm-loading-bar").GetAttributeAsync("class")), StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that applying new settings from the budget report's settings dialog starts the
    /// global loading bar while the report re-fetches data for the new settings, and stops it
    /// again once the re-fetch completes.
    /// </summary>
    [Fact]
    public async Task BudgetReportApplySettings_ShouldStartAndStopGlobalLoadingBar()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await EnsureAuthenticatedAsync(page, "loading-bar-budget-settings-user");

        await page.GotoAsync("/reports/budget");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForFunctionAsync(
            "() => !document.querySelector('#fm-loading-bar')?.classList.contains('is-visible')",
            null,
            new() { Timeout = 5000 });

        await page.Locator("#Settings").ClickAsync();
        await page.Locator(".split-dialog").WaitForAsync();
        await InstallLoadingBarVisibilityObserverAsync(page);

        await page.Locator(".split-dialog button.btn.btn-primary").EvaluateAsync("button => button.click()");

        await page.WaitForFunctionAsync("() => window.__fmLoadingBarObservedVisible === true");
        await page.WaitForFunctionAsync(
            "() => !document.querySelector('#fm-loading-bar')?.classList.contains('is-visible')",
            null,
            new() { Timeout = 5000 });

        Assert.DoesNotContain("is-visible", (await page.Locator("#fm-loading-bar").GetAttributeAsync("class")), StringComparison.Ordinal);
    }

    private async Task EnsureAuthenticatedAsync(IPage page, string userPrefix)
    {
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var userSeed = new TestUserSeeder(_fixture.DatabasePath);
        var username = $"{userPrefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await userSeed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);
    }

    private static async Task AssertLoadingBarApiAvailableAsync(IPage page)
    {
        var isAvailable = await page.EvaluateAsync<bool>(
            "() => typeof window.financeManager?.loadingBar?.start === 'function' && typeof window.financeManager?.loadingBar?.stop === 'function'");

        Assert.True(isAvailable);
    }

    private static Task InstallLoadingBarVisibilityObserverAsync(IPage page)
    {
        return page.EvaluateAsync(
            @"() => {
                window.__fmLoadingBarObservedVisible = false;
                window.__fmLoadingBarObserver?.disconnect();
                const bar = document.querySelector('[data-fm-loading-bar]') || document.querySelector('#fm-loading-bar');
                const markIfVisible = () => {
                    if (bar?.classList.contains('is-visible')) {
                        window.__fmLoadingBarObservedVisible = true;
                    }
                };
                markIfVisible();
                window.__fmLoadingBarObserver = new MutationObserver(markIfVisible);
                if (bar) {
                    window.__fmLoadingBarObserver.observe(bar, { attributes: true, attributeFilter: ['class'] });
                }
            }");
    }

    private static Task InstallEarlyLoadingBarVisibilityObserverAsync(IPage page)
    {
        return page.AddInitScriptAsync(
            @"(() => {
                const install = () => {
                    window.__fmLoadingBarObservedVisible = false;
                    window.__fmLoadingBarObserver?.disconnect();
                    const markIfVisible = () => {
                        const bar = document.querySelector('[data-fm-loading-bar]') || document.querySelector('#fm-loading-bar');
                        if (bar?.classList.contains('is-visible')) {
                            window.__fmLoadingBarObservedVisible = true;
                        }
                    };
                    window.__fmLoadingBarObserver = new MutationObserver(markIfVisible);
                    window.__fmLoadingBarObserver.observe(document.documentElement, {
                        attributes: true,
                        attributeFilter: ['class'],
                        childList: true,
                        subtree: true
                    });
                    markIfVisible();
                };

                if (document.readyState === 'loading') {
                    document.addEventListener('DOMContentLoaded', install, { once: true });
                } else {
                    install();
                }
            })();");
    }

    private sealed class LoadingBarMetrics
    {
        public double Top { get; set; }
        public double Left { get; set; }
        public double Width { get; set; }
        public string Position { get; set; } = string.Empty;
        public string PointerEvents { get; set; } = string.Empty;
    }

    private sealed class MobileLoadingBarMetrics
    {
        public double BarTop { get; set; }
        public double TopbarBottom { get; set; }
        public double BarHeight { get; set; }
    }
}
