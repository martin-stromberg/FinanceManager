namespace FinanceManager.Tests.E2E;

/// <summary>
/// Synchronizes Playwright actions with Blazor Server rendering, hydration and navigation. Network idle
/// alone is not sufficient for this application: prerendered controls are visible before the interactive
/// circuit attaches their event handlers, and a newly opened circuit can still issue a forced navigation
/// while the initial server-rendered document is being evaluated.
/// </summary>
public static class BlazorServerSync
{
    /// <summary>
    /// Starts waiting for a server-rendered selector before committing a navigation, then navigates at
    /// commit time. Starting the wait before the document scripts execute removes the race in which an
    /// interactive circuit can redirect away before a post-navigation locator wait has even registered.
    /// </summary>
    /// <param name="page">The page to navigate.</param>
    /// <param name="url">The target URL.</param>
    /// <param name="selector">A selector expected in the target server-rendered document.</param>
    /// <param name="timeoutMilliseconds">Maximum time to wait for the selector.</param>
    /// <returns>The document response produced by the navigation, when available.</returns>
    public static async Task<IResponse?> GotoAndWaitForServerRenderedAsync(
        IPage page,
        string url,
        string selector,
        int timeoutMilliseconds = 15_000)
    {
        var selectorWait = page.Locator(selector).WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = timeoutMilliseconds
        });
        var response = await page.GotoAsync(url, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.Commit,
            Timeout = timeoutMilliseconds
        });
        await selectorWait;
        return response;
    }

    /// <summary>
    /// Waits until <c>blazor.web.js</c> has replaced the prerendered component markers: pending prerendered
    /// components are represented by <c>&lt;!--bl-root--&gt;</c> (.NET 11+) or legacy typed
    /// <c>&lt;!--Blazor:{...}--&gt;</c> comments. The markers disappear only after the interactive renderer attached,
    /// so visibility of prerendered markup alone does not prove interactivity.
    /// </summary>
    /// <param name="page">The Playwright page whose Blazor interactivity is awaited.</param>
    /// <param name="timeoutMilliseconds">Maximum synchronization time.</param>
    public static async Task WaitForBlazorInteractivityAsync(IPage page, int timeoutMilliseconds = 15_000)
    {
        const string script = """
            () => {
                const isPendingMarker = data => data === 'bl-root'
                    || (data.startsWith('Blazor:{')
                        && (data.includes('"type":"server"') || data.includes('"type":"webassembly"') || data.includes('"type":"auto"')));
                const hasPendingMarkers = node => {
                    for (let child = node.firstChild; child; child = child.nextSibling) {
                        if (child.nodeType === Node.COMMENT_NODE && isPendingMarker(child.nodeValue ?? '')) {
                            return true;
                        }
                        if (hasPendingMarkers(child)) {
                            return true;
                        }
                    }
                    return false;
                };
                return !hasPendingMarkers(document);
            }
            """;

        try
        {
            await page.WaitForFunctionAsync(script, null, new() { Timeout = timeoutMilliseconds });
        }
        catch (TimeoutException ex)
        {
            throw new Xunit.Sdk.XunitException($"The Blazor page did not become interactive within {timeoutMilliseconds / 1000}s. Url: {page.Url}", ex);
        }
    }

    /// <summary>
    /// Captures the current element instance matched by <paramref name="selector"/> together with its
    /// <c>innerHTML</c> fingerprint as the navigation baseline in the page-global state key. Callers must
    /// invoke this immediately before a navigation-triggering action so that
    /// <see cref="WaitForStableElementAsync"/> can require the predecessor state to be left before the
    /// quiet interval counts. A missing match is a hard test failure — in a navigation context a baseline
    /// that cannot be captured must not silently fall back to baseline-free waiting.
    /// </summary>
    /// <param name="page">The Playwright page whose element is captured.</param>
    /// <param name="selector">The selector of the element to capture; the first <c>querySelector</c> match applies.</param>
    /// <param name="stateKey">The page-global JavaScript state key shared with the stability wait.</param>
    /// <exception cref="Xunit.Sdk.XunitException">Thrown when no element matches the selector.</exception>
    public static async Task CaptureElementBaselineAsync(IPage page, string selector, string stateKey)
    {
        const string captureScript = """
            ([sel, key]) => {
                const el = document.querySelector(sel);
                if (!el) { return false; }
                const state = window[key] || (window[key] = {});
                state.baseline = el;
                state.baselineHtml = el.innerHTML;
                state.el = null;
                state.html = null;
                state.since = null;
                return true;
            }
            """;
        var captured = await page.EvaluateAsync<bool>(captureScript, new object?[] { selector, stateKey });
        if (!captured)
        {
            throw new Xunit.Sdk.XunitException(
                $"No element matches selector '{selector}' for the navigation baseline. Url: {page.Url}");
        }
    }

    /// <summary>
    /// Waits until the element matched by <paramref name="selector"/> is continuously stable in the DOM:
    /// the same element instance must stay present unchanged (identity and <c>innerHTML</c> fingerprint)
    /// for <paramref name="quietMilliseconds"/>. When a navigation baseline was captured via
    /// <see cref="CaptureElementBaselineAsync"/>, the quiet interval only starts once the predecessor
    /// state is provably left — departure is signalled by the baseline being detached, the matched
    /// element being a different instance, or the same instance carrying a changed <c>innerHTML</c>
    /// fingerprint (the Blazor in-place patch case). Without a baseline the behaviour matches the
    /// original identity-based wait. Selector and state key are passed as serialized function
    /// arguments and the state is addressed via <c>window[stateKey]</c> bracket access, so valid CSS
    /// selectors containing apostrophes and non-identifier state keys cannot break the script.
    /// </summary>
    /// <param name="page">The Playwright page whose element stability is awaited.</param>
    /// <param name="selector">The selector of the element whose stability is required.</param>
    /// <param name="stateKey">The page-global JavaScript state key used to track element identity across evaluations.</param>
    /// <param name="description">Selector-specific description used in the timeout failure message.</param>
    /// <param name="quietMilliseconds">Required continuous stability interval.</param>
    /// <param name="timeoutMilliseconds">Maximum synchronization time.</param>
    public static async Task WaitForStableElementAsync(
        IPage page,
        string selector,
        string stateKey,
        string description,
        int quietMilliseconds = 400,
        int timeoutMilliseconds = 30_000)
    {
        const string stabilityScript = """
            ([sel, key, quiet]) => {
                const el = document.querySelector(sel);
                const now = performance.now();
                const state = window[key] || (window[key] = {});
                if (!el) {
                    state.el = null;
                    state.html = null;
                    state.since = null;
                    return false;
                }
                if (state.baseline) {
                    const unchangedPredecessor = el === state.baseline
                        && state.baseline.isConnected
                        && el.innerHTML === state.baselineHtml;
                    if (unchangedPredecessor) {
                        state.el = null;
                        state.html = null;
                        state.since = null;
                        return false;
                    }
                }
                if (state.el === el && state.html === el.innerHTML && state.since !== null) {
                    return now - state.since >= quiet;
                }
                state.el = el;
                state.html = el.innerHTML;
                state.since = now;
                return false;
            }
            """;
        try
        {
            await page.WaitForFunctionAsync(stabilityScript,
                new object?[] { selector, stateKey, quietMilliseconds },
                new() { Timeout = timeoutMilliseconds });
        }
        catch (TimeoutException ex)
        {
            throw new Xunit.Sdk.XunitException(
                $"{description} within {timeoutMilliseconds / 1000}s. Url: {page.Url}", ex);
        }
    }
}

/// <summary>
/// Observes the Blazor Server SignalR WebSocket of one page and provides deterministic circuit
/// quiescence synchronization. The observer must be created before the navigation whose circuit it
/// should observe so no WebSocket-connect frame sequence is missed.
/// </summary>
public sealed class BlazorCircuitObserver
{
    private readonly object _gate = new();
    private IWebSocket? _currentSocket;
    private long _activityClock;
    private bool _frameReceived;

    /// <summary>
    /// Initializes the observer and subscribes to future WebSockets of <paramref name="page"/>.
    /// </summary>
    /// <param name="page">The page whose Blazor circuit traffic is observed.</param>
    public BlazorCircuitObserver(IPage page)
    {
        page.WebSocket += (_, socket) =>
        {
            if (!socket.Url.Contains("/_blazor", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            lock (_gate)
            {
                _currentSocket = socket;
                _frameReceived = false;
            }
            MarkActivity();
            socket.FrameSent += (_, _) => MarkActivity();
            socket.FrameReceived += (_, _) =>
            {
                lock (_gate)
                {
                    _frameReceived = true;
                }
                MarkActivity();
            };
        };
    }

    /// <summary>
    /// Waits until a Blazor circuit socket has received its first frame and all circuit traffic has
    /// been quiet for <paramref name="quietMilliseconds"/>. At that point the initial circuit batch -
    /// including event-handler attachment - has been processed; visibility alone does not prove this.
    /// </summary>
    /// <param name="quietMilliseconds">Required continuous quiet interval.</param>
    /// <param name="timeoutMilliseconds">Maximum synchronization time.</param>
    public async Task WaitForReadyAsync(int quietMilliseconds = 150, int timeoutMilliseconds = 10_000)
    {
        var deadline = DateTimeOffset.UtcNow.AddMilliseconds(timeoutMilliseconds);
        while (DateTimeOffset.UtcNow < deadline)
        {
            bool readyToQuiet;
            lock (_gate)
            {
                readyToQuiet = _currentSocket is { IsClosed: false } && _frameReceived;
            }

            if (readyToQuiet)
            {
                await WaitForQuiescenceAsync(quietMilliseconds, timeoutMilliseconds);
                return;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"The Blazor circuit did not connect within {timeoutMilliseconds} ms.");
    }

    /// <summary>
    /// Waits until no frame has been sent or received on the current Blazor circuit for a continuous
    /// interval. Use this after browser input whose server-side effect must be complete before a
    /// subsequent click or assertion.
    /// </summary>
    /// <param name="quietMilliseconds">Required continuous quiet interval.</param>
    /// <param name="timeoutMilliseconds">Maximum synchronization time.</param>
    public async Task WaitForQuiescenceAsync(int quietMilliseconds = 150, int timeoutMilliseconds = 10_000)
    {
        var deadline = DateTimeOffset.UtcNow.AddMilliseconds(timeoutMilliseconds);
        var quietSince = DateTimeOffset.UtcNow;
        while (DateTimeOffset.UtcNow < deadline)
        {
            var lastActivity = DateTimeOffset.FromUnixTimeMilliseconds(Interlocked.Read(ref _activityClock));
            if (lastActivity > quietSince)
            {
                quietSince = lastActivity;
            }
            else if (DateTimeOffset.UtcNow - quietSince >= TimeSpan.FromMilliseconds(quietMilliseconds))
            {
                return;
            }

            await Task.Delay(25);
        }

        throw new TimeoutException($"The Blazor circuit did not become quiet within {timeoutMilliseconds} ms.");
    }

    private void MarkActivity()
        => Interlocked.Exchange(ref _activityClock, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
}
