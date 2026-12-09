using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Browser-matrix coverage for the CSP-compatible Blazor reconnect UI (Issue #672, Paket 10, plan section 9.3).
/// The circuit disconnect is enforced by switching the browser context offline, which terminates the
/// SignalR WebSocket. Assertions prove the framework activates the UserSpecifiedDisplay path: state classes
/// toggle on the server-rendered modal, no framework-created <c>&lt;style&gt;</c> elements or inline
/// <c>style</c> attributes appear, and no CSP violation is reported in the browser console.
///
/// Engine strategy: the circuit disconnect is enforced deterministically in every engine through a
/// test-controlled <c>WebSocket</c> wrapper installed as a CSP-exempt init script. Two preceding
/// mechanisms failed empirically (documented in the Paket-10 implementation notes):
/// <c>setOffline</c> does not terminate established WebSockets in Firefox/WebKit, and Playwright
/// WebSocket routing corrupts SignalR MessagePack frames because the .NET frame API loses the
/// text/binary frame type. The show/retrying/hide cycle runs as a theory over Chromium, Firefox and
/// WebKit; the failed path uses identical framework class toggling and is validated once in Chromium
/// because exhausting the framework retry budget takes several minutes per run.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class ReconnectModalPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>Creates the reconnect modal browser tests.</summary>
    /// <param name="fixture">Shared Playwright application fixture.</param>
    public ReconnectModalPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Offline enforcement switches the modal into <c>show</c>/<c>retrying</c>, returning online restores
    /// <c>hide</c>, and neither framework-created style elements nor style attributes nor CSP violations appear.
    /// </summary>
    /// <param name="engine">Browser engine under test.</param>
    [Theory]
    [InlineData(PlaywrightBrowserEngine.Chromium)]
    [InlineData(PlaywrightBrowserEngine.Firefox)]
    [InlineData(PlaywrightBrowserEngine.WebKit)]
    public async Task Disconnect_ShowsModalAndReconnectHidesIt(PlaywrightBrowserEngine engine)
    {
        await using var session = await _fixture.CreateSessionAsync(engine);
        var page = session.Page;
        var username = $"reconnect-{engine}-{Guid.NewGuid():N}";
        const string password = "ReconnectTest!12345";

        await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password);
        await InstallWebSocketControlAsync(page.Context);

        await new AuthGateway(page, _fixture.BaseUrl).LoginThroughUiAsync(username, password);

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        // The interactive circuit must be established before the socket is cut, otherwise the
        // framework never starts its reconnect logic in the first place.
        await page.WaitForFunctionAsync("() => window.Blazor !== undefined", null, new() { Timeout = 15_000 });
        await WaitForCircuitSocketAsync(page, $"circuit establishment in {engine}");
        await WaitForModalStateAsync(page, "hide", $"initial state in {engine}");

        var styleElementCountBefore = await CountStyleElementsAsync(page);

        await CutSocketsAsync(page);
        try
        {
            await page.WaitForFunctionAsync(

                """
                () => {
                    const modal = document.getElementById('components-reconnect-modal');
                    return modal && (modal.classList.contains('components-reconnect-show')
                        || modal.classList.contains('components-reconnect-retrying'));
                }
                """,
                null,
                new() { Timeout = 60_000 });

            await AssertNoInlineStyleArtifactsAsync(page, styleElementCountBefore, $"disconnect in {engine}");
        }
        finally
        {
            await RestoreSocketsAsync(page);
        }

        await WaitForModalStateAsync(page, "hide", $"successful reconnect in {engine}", timeoutMs: 60_000);
        await AssertNoInlineStyleArtifactsAsync(page, styleElementCountBefore, $"reconnect in {engine}");

        // The surface remains interactive after the reconnect.
        await page.ReloadAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await WaitForModalStateAsync(page, "hide", $"after reload in {engine}");

        CspViolationAssert.NoViolations(session.BrowserMessages, $"disconnect/reconnect cycle in {engine}");
    }

    /// <summary>
    /// Keeping the connection offline past the framework retry budget switches the modal into the blocking
    /// <c>failed</c> state with the reload prompt visible - again without style artifacts or CSP violations.
    /// Chromium-only: the state transition itself is engine-independent framework timer logic, while the
    /// engine-dependent WebSocket termination is already covered by the three-engine cycle test.
    /// </summary>
    [Fact]
    public async Task PersistentDisconnect_ReachesFailedStateWithReloadPrompt()
    {
        // GitHub-hosted CI already runs the full E2E suite close to its hard 60-minute job timeout.
        // This intentional framework-budget exhaustion adds roughly six minutes of wall-clock waiting
        // without additional engine coverage, so it remains a local/full-lane proof but is not executed
        // in the PR gate. The fast three-engine disconnect/reconnect theory still runs in CI.
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")))
        {
            return;
        }

        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var username = $"reconnect-failed-{Guid.NewGuid():N}";
        const string password = "ReconnectTest!12345";

        await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password);
        await InstallWebSocketControlAsync(page.Context);

        await new AuthGateway(page, _fixture.BaseUrl).LoginThroughUiAsync(username, password);

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForFunctionAsync("() => window.Blazor !== undefined", null, new() { Timeout = 15_000 });
        await WaitForCircuitSocketAsync(page, "circuit establishment");
        await WaitForModalStateAsync(page, "hide", "initial state");

        var styleElementCountBefore = await CountStyleElementsAsync(page);

        await CutSocketsAsync(page);
        try
        {
            // The framework default retry budget is 30 attempts with backoff
            // (10 x ~0s + 10 x 5s + 10 x 30s per CircuitStartOptions.computeDefaultRetryInterval,
            // plus per-attempt connection time), so exhaustion takes roughly six minutes.
            await WaitForModalStateAsync(page, "failed", "failed state after retry budget exhaustion", timeoutMs: 450_000);

            var activeBlockVisible = await page.EvaluateAsync<bool>(

                """
                () => {
                    const modal = document.getElementById('components-reconnect-modal');
                    const block = modal.querySelector('[data-reconnect-state="failed"]');
                    return block && block.classList.contains('reconnect-state-active');
                }
                """);
            Assert.True(activeBlockVisible, "The failed state block must be activated by fm-reconnect-modal.js.");

            var reloadButton = page.Locator("[data-reconnect-state='failed'] [data-reconnect-action='reload']");
            Assert.True(await reloadButton.IsVisibleAsync(), "The reload prompt must be visible in the failed state.");

            // Blocking-state semantics (usability review B2/B3): the application shell behind the
            // dialog is inert for keyboard/screenreader users, and focus moved into the dialog.
            var shellInert = await page.EvaluateAsync<bool>(
                "() => document.querySelector('.app-shell')?.hasAttribute('inert') === true");
            Assert.True(shellInert, "The application shell must be inert while the blocking failed state is active.");

            var focusInsideModal = await page.EvaluateAsync<bool>(
                """
                () => {
                    const modal = document.getElementById('components-reconnect-modal');
                    return modal && modal.contains(document.activeElement);
                }
                """);
            Assert.True(focusInsideModal, "Focus must move into the dialog in the blocking failed state.");

            await AssertNoInlineStyleArtifactsAsync(page, styleElementCountBefore, "failed state");
        }
        finally
        {
            await RestoreSocketsAsync(page);
        }

        CspViolationAssert.NoViolations(session.BrowserMessages, "persistent disconnect failed path in Chromium");
    }


    /// <summary>
    /// Installs the test-controlled WebSocket wrapper before any page script runs. The wrapper records
    /// every socket the application opens in <c>window.__fmTestSockets</c> and consults the
    /// <c>window.__fmTestBlockSockets</c> flag: while set, every newly opened socket is closed again
    /// immediately after connecting, so reconnect attempts never reach a stable connection. This is
    /// fully engine-independent and - unlike Playwright WebSocket routing, whose .NET frame API loses
    /// the text/binary frame type required by SignalR MessagePack - never touches frame payloads.
    /// CSP-exempt: init scripts are evaluated by the browser automation layer, not parsed as page content.
    /// </summary>
    /// <param name="context">The browser context receiving the initialization script.</param>
    private static async Task InstallWebSocketControlAsync(IBrowserContext context)
    {
        await context.AddInitScriptAsync(
            """
            {
                const NativeWebSocket = window.WebSocket;
                window.__fmTestSockets = [];
                window.__fmTestBlockSockets = false;
                const wrapper = function (url, protocols) {
                    const socket = protocols !== undefined
                        ? new NativeWebSocket(url, protocols)
                        : new NativeWebSocket(url);
                    window.__fmTestSockets.push(socket);
                    if (window.__fmTestBlockSockets) {
                        socket.addEventListener('open', () => {
                            try { socket.close(); } catch (e) { /* close races are expected */ }
                        });
                    }
                    return socket;
                };
                wrapper.prototype = NativeWebSocket.prototype;
                wrapper.CONNECTING = NativeWebSocket.CONNECTING;
                wrapper.OPEN = NativeWebSocket.OPEN;
                wrapper.CLOSING = NativeWebSocket.CLOSING;
                wrapper.CLOSED = NativeWebSocket.CLOSED;
                window.WebSocket = wrapper;
            }
            """);
    }

    /// <summary>Closes every currently open application WebSocket and blocks subsequent ones.</summary>
    /// <param name="page">The page whose tracked sockets are closed.</param>
    private static async Task CutSocketsAsync(IPage page)
    {
        await page.EvaluateAsync(
            """
            () => {
                window.__fmTestBlockSockets = true;
                for (const socket of window.__fmTestSockets) {
                    try { socket.close(); } catch (e) { /* already closing/closed */ }
                }
            }
            """);
    }

    /// <summary>Releases the block so the next reconnect attempt can establish a stable circuit again.</summary>
    /// <param name="page">The page whose socket block is released.</param>
    private static async Task RestoreSocketsAsync(IPage page)
    {
        await page.EvaluateAsync("() => { window.__fmTestBlockSockets = false; }");
    }

    /// <summary>Waits until the application opened at least one WebSocket through the wrapper.</summary>
    /// <param name="page">The page to inspect.</param>
    /// <param name="context">Human-readable context used in the timeout message.</param>
    private static async Task WaitForCircuitSocketAsync(IPage page, string context)
    {
        try
        {
            await page.WaitForFunctionAsync(
                "() => Array.isArray(window.__fmTestSockets) && window.__fmTestSockets.length > 0",
                null,
                new() { Timeout = 15_000 });
        }
        catch (TimeoutException ex)
        {
            throw new TimeoutException($"The Blazor circuit WebSocket was not observed through the test wrapper for {context}.", ex);
        }
    }

    private static async Task WaitForModalStateAsync(IPage page, string state, string context, int timeoutMs = 15_000)
    {
        try
        {
            await page.WaitForFunctionAsync(
                $"() => document.getElementById('components-reconnect-modal')?.classList.contains('components-reconnect-{state}') === true",
                null,
                new() { Timeout = timeoutMs });
        }
        catch (TimeoutException ex)
        {
            var actualClasses = await page.EvaluateAsync<string>(
                "() => document.getElementById('components-reconnect-modal')?.className ?? '<missing>'");
            throw new TimeoutException($"Modal did not reach state '{state}' for {context}; actual classes: {actualClasses}", ex);
        }
    }

    private static async Task<int> CountStyleElementsAsync(IPage page)
    {
        return await page.EvaluateAsync<int>(

            """
            () => {
                let count = document.querySelectorAll('style').length;
                const walker = document.createTreeWalker(document, NodeFilter.SHOW_ELEMENT);
                let node = walker.currentNode;
                while (node) {
                    if (node.shadowRoot) {
                        count += node.shadowRoot.querySelectorAll('style').length;
                    }
                    node = walker.nextNode();
                }
                return count;
            }
            """);
    }

    private static async Task AssertNoInlineStyleArtifactsAsync(IPage page, int styleElementCountBefore, string context)
    {
        var styleElementCountAfter = await CountStyleElementsAsync(page);
        Assert.True(
            styleElementCountAfter == styleElementCountBefore,
            $"Framework-created <style> elements appeared during {context}: before={styleElementCountBefore}, after={styleElementCountAfter}.");

        var shadowRootCount = await page.EvaluateAsync<int>(

            """
            () => {
                let count = 0;
                const walker = document.createTreeWalker(document, NodeFilter.SHOW_ELEMENT);
                let node = walker.currentNode;
                while (node) {
                    if (node.shadowRoot) { count++; }
                    node = walker.nextNode();
                }
                return count;
            }
            """);
        Assert.True(shadowRootCount == 0, $"A framework shadow DOM appeared during {context}, proving the DefaultReconnectDisplay fallback.");

        var styledElements = await page.EvaluateAsync<int>(

            """
            () => {
                const modal = document.getElementById('components-reconnect-modal');
                if (!modal) { return -1; }
                let count = modal.hasAttribute('style') ? 1 : 0;
                count += modal.querySelectorAll('[style]').length;
                return count;
            }
            """);
        Assert.True(styledElements == 0, $"style attributes appeared on the modal or its children during {context}.");
    }
}
