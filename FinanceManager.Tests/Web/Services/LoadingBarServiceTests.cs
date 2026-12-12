using FinanceManager.Web.Services;
using Microsoft.JSInterop;

namespace FinanceManager.Tests.Web.Services;

/// <summary>
/// Unit tests for <see cref="LoadingBarService"/>: exact JavaScript endpoints, result and exception
/// behavior of both <c>RunAsync</c> overloads, and the deliberately narrow boundary around expected
/// JavaScript-interop availability failures.
/// </summary>
public sealed class LoadingBarServiceTests
{
    /// <summary>
    /// Minimal fake <see cref="IJSRuntime"/> that records every invocation and can throw a
    /// configurable exception from the JavaScript call itself.
    /// </summary>
    private sealed class FakeJsRuntime : IJSRuntime
    {
        public List<string> Calls { get; } = new();

        public Exception? ThrowOnInvoke { get; set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            return InvokeAsync<TValue>(identifier, CancellationToken.None, args);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            Calls.Add(identifier);
            if (ThrowOnInvoke is not null)
            {
                throw ThrowOnInvoke;
            }

            return ValueTask.FromResult(default(TValue)!);
        }
    }

    /// <summary>
    /// Verifies that <see cref="LoadingBarService.StartAsync"/> calls the JavaScript start endpoint.
    /// </summary>
    [Fact]
    public async Task StartAsync_InvokesJavaScriptStartEndpoint()
    {
        var js = new FakeJsRuntime();
        var sut = new LoadingBarService(js);

        await sut.StartAsync();

        Assert.Equal(new[] { "financeManager.loadingBar.start" }, js.Calls);
    }

    /// <summary>
    /// Verifies that <see cref="LoadingBarService.StopAsync"/> calls the JavaScript stop endpoint.
    /// </summary>
    [Fact]
    public async Task StopAsync_InvokesJavaScriptStopEndpoint()
    {
        var js = new FakeJsRuntime();
        var sut = new LoadingBarService(js);

        await sut.StopAsync();

        Assert.Equal(new[] { "financeManager.loadingBar.stop" }, js.Calls);
    }

    /// <summary>
    /// Verifies that the non-generic <c>RunAsync</c> overload executes start, action and stop in
    /// order and propagates the action exception instead of swallowing it.
    /// </summary>
    [Fact]
    public async Task RunAsync_StopsAndPropagatesActionException()
    {
        var js = new FakeJsRuntime();
        var sut = new LoadingBarService(js);
        var actionException = new ApplicationException("action failed");

        var thrown = await Assert.ThrowsAsync<ApplicationException>(
            async () => await sut.RunAsync(() => throw actionException));

        Assert.Same(actionException, thrown);
        Assert.Equal(
            new[] { "financeManager.loadingBar.start", "financeManager.loadingBar.stop" },
            js.Calls);
    }

    /// <summary>
    /// Verifies that the generic <c>RunAsync</c> overload returns the action result after stopping
    /// the loading bar.
    /// </summary>
    [Fact]
    public async Task RunAsyncGeneric_ReturnsResultAndStops()
    {
        var js = new FakeJsRuntime();
        var sut = new LoadingBarService(js);

        var result = await sut.RunAsync(() => Task.FromResult(42));

        Assert.Equal(42, result);
        Assert.Equal(
            new[] { "financeManager.loadingBar.start", "financeManager.loadingBar.stop" },
            js.Calls);
    }

    /// <summary>
    /// Verifies that circuit teardown during the JavaScript call is controlled and ignored because
    /// the loading bar is only a transient visual hint.
    /// </summary>
    [Fact]
    public async Task StartAsync_IgnoresJsDisconnectedException()
    {
        var js = new FakeJsRuntime { ThrowOnInvoke = new JSDisconnectedException("circuit gone") };
        var sut = new LoadingBarService(js);

        await sut.StartAsync();

        Assert.Equal(new[] { "financeManager.loadingBar.start" }, js.Calls);
    }

    /// <summary>
    /// Verifies that the known prerendering interop <see cref="InvalidOperationException"/> is
    /// ignored only because it arises from the JavaScript call.
    /// </summary>
    [Fact]
    public async Task StopAsync_IgnoresKnownPrerenderInteropException()
    {
        var js = new FakeJsRuntime
        {
            ThrowOnInvoke = new InvalidOperationException(
                "JavaScript interop calls cannot be issued at this time. This is because the component is being statically rendered.")
        };
        var sut = new LoadingBarService(js);

        await sut.StopAsync();

        Assert.Equal(new[] { "financeManager.loadingBar.stop" }, js.Calls);
    }

    /// <summary>
    /// Verifies that unrelated <see cref="InvalidOperationException"/> failures are not hidden by
    /// the narrow interop exception boundary.
    /// </summary>
    [Fact]
    public async Task StartAsync_PropagatesUnexpectedInvalidOperationException()
    {
        var js = new FakeJsRuntime { ThrowOnInvoke = new InvalidOperationException("unrelated scripting failure") };
        var sut = new LoadingBarService(js);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await sut.StartAsync());
    }
}
