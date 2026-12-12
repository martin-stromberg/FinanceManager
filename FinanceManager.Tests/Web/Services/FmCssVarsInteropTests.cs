using FinanceManager.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace FinanceManager.Tests.Web.Services;

/// <summary>
/// Unit tests for the central CSSOM bridge wrapper <see cref="FmCssVarsInterop"/> (Issue #672):
/// correct JS endpoints and arguments, plus controlled handling of circuit-teardown exceptions.
/// </summary>
public sealed class FmCssVarsInteropTests
{
    /// <summary>
    /// Minimal fake <see cref="IJSRuntime"/> recording identifiers and arguments; can be
    /// configured to throw a specific exception so the wrapper's exception handling is testable.
    /// </summary>
    private sealed class FakeJsRuntime : IJSRuntime
    {
        public List<(string Identifier, object?[] Args)> Calls { get; } = new();

        public Exception? ThrowOnInvoke { get; set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            return InvokeAsync<TValue>(identifier, CancellationToken.None, args);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (ThrowOnInvoke is not null)
            {
                throw ThrowOnInvoke;
            }

            Calls.Add((identifier, args ?? Array.Empty<object?>()));
            return ValueTask.FromResult(default(TValue)!);
        }
    }

    /// <summary>
    /// Verifies that the apply operation invokes the bridge endpoint with the root element.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_InvokesBridgeApplyWithRootElement()
    {
        var js = new FakeJsRuntime();
        var sut = new FmCssVarsInterop(js);
        var root = new ElementReference("test-root");

        await sut.ApplyAsync(root, Xunit.TestContext.Current.CancellationToken);

        var call = Assert.Single(js.Calls);
        Assert.Equal("fmCssVars.apply", call.Identifier);
        var arg = Assert.Single(call.Args);
        Assert.IsType<ElementReference>(arg);
    }

    /// <summary>
    /// Verifies that the clear operation invokes the bridge endpoint with the root element.
    /// </summary>
    [Fact]
    public async Task ClearAsync_InvokesBridgeClearWithRootElement()
    {
        var js = new FakeJsRuntime();
        var sut = new FmCssVarsInterop(js);

        await sut.ClearAsync(new ElementReference("test-root"), Xunit.TestContext.Current.CancellationToken);

        var call = Assert.Single(js.Calls);
        Assert.Equal("fmCssVars.clear", call.Identifier);
    }

    /// <summary>
    /// Verifies that circuit teardown during apply is swallowed.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_SwallowsJsDisconnectedException()
    {
        var js = new FakeJsRuntime { ThrowOnInvoke = new JSDisconnectedException("circuit gone") };
        var sut = new FmCssVarsInterop(js);

        await sut.ApplyAsync(new ElementReference("test-root"), Xunit.TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Verifies that unavailable prerendering interop during apply is swallowed.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_SwallowsPrerenderInvalidOperation()
    {
        var js = new FakeJsRuntime
        {
            ThrowOnInvoke = new InvalidOperationException(
                "JavaScript interop calls cannot be issued at this time. This is because the component is being statically rendered.")
        };
        var sut = new FmCssVarsInterop(js);

        await sut.ApplyAsync(new ElementReference("test-root"), Xunit.TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Verifies that circuit teardown during clear is swallowed.
    /// </summary>
    [Fact]
    public async Task ClearAsync_SwallowsJsDisconnectedException()
    {
        var js = new FakeJsRuntime { ThrowOnInvoke = new JSDisconnectedException("circuit gone") };
        var sut = new FmCssVarsInterop(js);

        await sut.ClearAsync(new ElementReference("test-root"), Xunit.TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Verifies that unrelated interop failures are not hidden by the wrapper.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_PropagatesUnexpectedExceptions()
    {
        var js = new FakeJsRuntime { ThrowOnInvoke = new InvalidOperationException("some unrelated scripting failure") };
        var sut = new FmCssVarsInterop(js);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await sut.ApplyAsync(new ElementReference("test-root"), Xunit.TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Verifies that repeated apply calls remain idempotent and reach the same endpoint.
    /// </summary>
    [Fact]
    public async Task ApplyAsync_IsIdempotentAcrossRepeatedCalls()
    {
        var js = new FakeJsRuntime();
        var sut = new FmCssVarsInterop(js);
        var root = new ElementReference("test-root");
        var ct = Xunit.TestContext.Current.CancellationToken;

        await sut.ApplyAsync(root, ct);
        await sut.ApplyAsync(root, ct);
        await sut.ApplyAsync(root, ct);

        Assert.Equal(3, js.Calls.Count);
        Assert.All(js.Calls, call => Assert.Equal("fmCssVars.apply", call.Identifier));
    }

    /// <summary>
    /// Verifies that the runtime dependency is required.
    /// </summary>
    [Fact]
    public void Constructor_RequiresJsRuntime()
    {
        Assert.Throws<ArgumentNullException>(() => new FmCssVarsInterop(null!));
    }
}
