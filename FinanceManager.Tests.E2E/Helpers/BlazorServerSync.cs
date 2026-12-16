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
