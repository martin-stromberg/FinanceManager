using Microsoft.JSInterop;

namespace FinanceManager.Web.Services;

/// <summary>
/// Controls the application-wide indeterminate loading bar through the JavaScript endpoints exposed
/// by <c>financeManager.js</c>. JavaScript-interop failures caused by prerendering or circuit
/// teardown are ignored because the bar is a transient visual progress hint; exceptions thrown by
/// the wrapped application action itself always propagate.
/// </summary>
public sealed class LoadingBarService
{
    private readonly IJSRuntime _js;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadingBarService"/> class.
    /// </summary>
    /// <param name="js">The JavaScript runtime used to reach the loading-bar endpoints.</param>
    public LoadingBarService(IJSRuntime js)
    {
        _js = js ?? throw new ArgumentNullException(nameof(js));
    }

    /// <summary>
    /// Starts or restarts the loading bar and chooses a new random palette color.
    /// </summary>
    /// <returns>A task that completes when the JavaScript call has been processed.</returns>
    public async Task StartAsync()
    {
        await InvokeInteropSafeAsync("financeManager.loadingBar.start");
    }

    /// <summary>
    /// Stops and hides the loading bar.
    /// </summary>
    /// <returns>A task that completes when the JavaScript call has been processed.</returns>
    public async Task StopAsync()
    {
        await InvokeInteropSafeAsync("financeManager.loadingBar.stop");
    }

    /// <summary>
    /// Runs an asynchronous action while the loading bar is visible. The bar is stopped in a
    /// <c>finally</c> block, including when the action throws; action exceptions are never swallowed.
    /// </summary>
    /// <param name="action">The application action to execute.</param>
    /// <returns>A task that completes after the action and the stop call have finished.</returns>
    public async Task RunAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        await StartAsync();
        try
        {
            await action();
        }
        finally
        {
            await StopAsync();
        }
    }

    /// <summary>
    /// Runs an asynchronous result-producing action while the loading bar is visible. The bar is
    /// stopped in a <c>finally</c> block, including when the action throws; action exceptions are
    /// never swallowed.
    /// </summary>
    /// <typeparam name="T">The result type of the action.</typeparam>
    /// <param name="action">The application action to execute.</param>
    /// <returns>The result produced by <paramref name="action"/>.</returns>
    public async Task<T> RunAsync<T>(Func<Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        await StartAsync();
        T result;
        try
        {
            result = await action();
        }
        finally
        {
            await StopAsync();
        }

        return result;
    }

    private async Task InvokeInteropSafeAsync(string identifier)
    {
        try
        {
            await _js.InvokeVoidAsync(identifier);
        }
        catch (JSDisconnectedException)
        {
            // The circuit is already gone. A transient progress hint cannot be shown anymore and
            // must not turn circuit teardown into an application error.
        }
        catch (InvalidOperationException ex) when (IsInteropUnavailable(ex))
        {
            // JavaScript interop is unavailable during prerendering or after disconnect. The next
            // interactive action can start the bar again, so this visual hint is skipped deliberately.
        }
    }

    private static bool IsInteropUnavailable(InvalidOperationException ex)
    {
        var message = ex.Message ?? string.Empty;
        return message.Contains("JavaScript interop calls cannot be issued", StringComparison.Ordinal)
            || message.Contains("prerendering", StringComparison.OrdinalIgnoreCase);
    }
}
