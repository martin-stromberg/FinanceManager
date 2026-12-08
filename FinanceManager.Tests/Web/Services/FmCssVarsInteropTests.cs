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
    }    /// <summary>
         /// Verifies: ApplyAsync InvokesBridgeApplyWithRootElement.
         /// </summary>


    [Fact]
    public async Task ApplyAsync_InvokesBridgeApplyWithRootElement()
    {
        var js = new FakeJsRuntime();
        var sut = new FmCssVarsInterop(js);
        var root = new ElementReference("test-root");

        await sut.ApplyAsync(root);

        var call = Assert.Single(js.Calls);
        Assert.Equal("fmCssVars.apply", call.Identifier);
        var arg = Assert.Single(call.Args);
        Assert.IsType<ElementReference>(arg);
    }    /// <summary>
         /// Verifies: ClearAsync InvokesBridgeClearWithRootElement.
         /// </summary>


    [Fact]
    public async Task ClearAsync_InvokesBridgeClearWithRootElement()
    {
        var js = new FakeJsRuntime();
        var sut = new FmCssVarsInterop(js);

        await sut.ClearAsync(new ElementReference("test-root"));

        var call = Assert.Single(js.Calls);
        Assert.Equal("fmCssVars.clear", call.Identifier);
    }    /// <summary>
         /// Verifies: ApplyAsync SwallowsJsDisconnectedException.
         /// </summary>


    [Fact]
    public async Task ApplyAsync_SwallowsJsDisconnectedException()
    {
        var js = new FakeJsRuntime { ThrowOnInvoke = new JSDisconnectedException("circuit gone") };
        var sut = new FmCssVarsInterop(js);

        await sut.ApplyAsync(new ElementReference("test-root")); // must not throw
    }    /// <summary>
         /// Verifies: ApplyAsync SwallowsPrerenderInvalidOperation.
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

        await sut.ApplyAsync(new ElementReference("test-root")); // must not throw
    }    /// <summary>
         /// Verifies: ClearAsync SwallowsJsDisconnectedException.
         /// </summary>


    [Fact]
    public async Task ClearAsync_SwallowsJsDisconnectedException()
    {
        var js = new FakeJsRuntime { ThrowOnInvoke = new JSDisconnectedException("circuit gone") };
        var sut = new FmCssVarsInterop(js);

        await sut.ClearAsync(new ElementReference("test-root")); // must not throw
    }    /// <summary>
         /// Verifies: ApplyAsync PropagatesUnexpectedExceptions.
         /// </summary>


    [Fact]
    public async Task ApplyAsync_PropagatesUnexpectedExceptions()
    {
        var js = new FakeJsRuntime { ThrowOnInvoke = new InvalidOperationException("some unrelated scripting failure") };
        var sut = new FmCssVarsInterop(js);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await sut.ApplyAsync(new ElementReference("test-root")));
    }    /// <summary>
         /// Verifies: ApplyAsync IsIdempotentAcrossRepeatedCalls.
         /// </summary>


    [Fact]
    public async Task ApplyAsync_IsIdempotentAcrossRepeatedCalls()
    {
        var js = new FakeJsRuntime();
        var sut = new FmCssVarsInterop(js);
        var root = new ElementReference("test-root");

        await sut.ApplyAsync(root);
        await sut.ApplyAsync(root);
        await sut.ApplyAsync(root);

        Assert.Equal(3, js.Calls.Count);
        Assert.All(js.Calls, call => Assert.Equal("fmCssVars.apply", call.Identifier));
    }    /// <summary>
         /// Verifies: Constructor RequiresJsRuntime.
         /// </summary>


    [Fact]
    public void Constructor_RequiresJsRuntime()
    {
        Assert.Throws<ArgumentNullException>(() => new FmCssVarsInterop(null!));
    }
}
