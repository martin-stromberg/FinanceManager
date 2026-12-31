using Bunit;
using FinanceManager.Web.Components.Pages;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Infinite-scroll observer lifecycle of <see cref="GenericListPage{TItem}"/> across provider changes,
/// sentinel removal and component disposal.
/// </summary>
public sealed class GenericListPageTests_InfiniteScrollLifecycle : BunitContext
{
    /// <summary>
    /// Replacing the list provider invalidates the previous observer association and attaches the observer
    /// again for the new provider instead of trusting a component-local boolean flag.
    /// </summary>
    [Fact]
    public void ProviderChange_ReattachesObserverForNewProvider()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var firstProvider = new LifecycleProvider(canLoadMore: true);
        var secondProvider = new LifecycleProvider(canLoadMore: true);
        var cut = RenderList(firstProvider);
        cut.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["fmInfinite.observe"]));

        cut.Render(parameters => parameters.Add(p => p.Provider, secondProvider));

        cut.WaitForAssertion(() => Assert.Equal(2, JSInterop.Invocations["fmInfinite.observe"].Count));
    }

    /// <summary>
    /// A provider change while the first attach interop is still incomplete must not let the stale
    /// completion disconnect the observer that belongs to the newer provider attachment.
    /// </summary>
    [Fact]
    public async Task ProviderChange_WhileFirstAttachIsInFlight_DoesNotDisconnectReplacementObserver()
    {
        var js = new ControlledJSRuntime();
        Services.AddSingleton<IJSRuntime>(js);
        var firstProvider = new LifecycleProvider(canLoadMore: true);
        var secondProvider = new LifecycleProvider(canLoadMore: true);
        var cut = Render<GenericListPage<object>>(parameters => parameters
            .Add(p => p.Provider, firstProvider)
            .Add(p => p.Localizer, new PagesStringLocalizer())
            .Add(p => p.EndOfListText, "End of list"));
        try
        {
            await WaitUntilAsync(() => js.ObserveCount == 1);

            cut.Render(parameters => parameters.Add(p => p.Provider, secondProvider));
            js.CompleteObserve(0);

            await WaitUntilAsync(() => js.ObserveCount == 2);
            js.CompleteObserve(1);
            await WaitUntilAsync(() =>
            {
                var field = typeof(GenericListPage<object>).GetField("_observedProvider", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                return field != null && ReferenceEquals(field.GetValue(cut.Instance), secondProvider);
            });

            var events = js.Events;
            var secondObserveIndex = events
                .Select((eventName, index) => (eventName, index))
                .Where(x => x.eventName == "observe")
                .Skip(1)
                .First().index;
            Assert.DoesNotContain(events.Skip(secondObserveIndex + 1), eventName => eventName == "disconnect");
        }
        finally
        {
            js.CompleteAllObserves();
        }
    }

    /// <summary>
    /// When paging ends and the sentinel leaves the DOM, the browser observer is disconnected instead of
    /// keeping a stale element and callback alive.
    /// </summary>
    [Fact]
    public void SentinelRemoval_DisconnectsObserver()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var provider = new LifecycleProvider(canLoadMore: true);
        var cut = RenderList(provider);
        cut.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["fmInfinite.observe"]));

        provider.CompleteList();

        cut.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["fmInfinite.disconnect"]));
    }


    /// <summary>
    /// A reload removes the sentinel while the first page is being rebuilt and must therefore disconnect the
    /// old observer; when paging becomes available again, the new sentinel is observed explicitly.
    /// </summary>
    [Fact]
    public void ReloadCycle_DisconnectsAndReattachesObserver()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var provider = new LifecycleProvider(canLoadMore: true);
        var cut = RenderList(provider);
        cut.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["fmInfinite.observe"]));

        provider.SuspendPaging();
        cut.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["fmInfinite.disconnect"]));
        provider.ResumePaging();

        cut.WaitForAssertion(() => Assert.Equal(2, JSInterop.Invocations["fmInfinite.observe"].Count));
    }

    /// <summary>
    /// Disposal disconnects the browser observer and releases the owned .NET object reference.
    /// </summary>
    [Fact]
    public async Task DisposeAsync_DisconnectsObserverAndReleasesDotNetReference()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var provider = new LifecycleProvider(canLoadMore: true);
        var cut = RenderList(provider);
        cut.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["fmInfinite.observe"]));

        await cut.Instance.DisposeAsync();

        Assert.Single(JSInterop.Invocations["fmInfinite.disconnect"]);
        var selfReferenceField = typeof(GenericListPage<object>).GetField("_selfRef", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(selfReferenceField);
        Assert.Null(selfReferenceField!.GetValue(cut.Instance));
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }
        Assert.True(condition(), "The expected asynchronous condition was not reached within two seconds.");
    }

    private IRenderedComponent<GenericListPage<object>> RenderList(LifecycleProvider provider)
        => Render<GenericListPage<object>>(parameters => parameters
            .Add(p => p.Provider, provider)
            .Add(p => p.Localizer, new PagesStringLocalizer())
            .Add(p => p.EndOfListText, "End of list"));

    private sealed class ControlledJSRuntime : IJSRuntime
    {
        private readonly object _sync = new();
        private readonly List<string> _events = new();
        private readonly List<Action> _observeCompletions = new();

        public int ObserveCount
        {
            get
            {
                lock (_sync)
                {
                    return _observeCompletions.Count;
                }
            }
        }

        public IReadOnlyList<string> Events
        {
            get
            {
                lock (_sync)
                {
                    return _events.ToArray();
                }
            }
        }

        public void CompleteObserve(int index)
        {
            Action completion;
            lock (_sync)
            {
                completion = _observeCompletions[index];
            }
            completion();
        }

        public void CompleteAllObserves()
        {
            Action[] completions;
            lock (_sync)
            {
                completions = _observeCompletions.ToArray();
            }
            foreach (var completion in completions)
            {
                completion();
            }
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (identifier == "fmInfinite.observe")
            {
                var completion = new TaskCompletionSource<TValue>(TaskCreationOptions.RunContinuationsAsynchronously);
                lock (_sync)
                {
                    _events.Add("observe");
                    _observeCompletions.Add(() => completion.TrySetResult(default!));
                }
                return new ValueTask<TValue>(completion.Task);
            }

            if (identifier == "fmInfinite.disconnect")
            {
                lock (_sync)
                {
                    _events.Add("disconnect");
                }
            }

            return ValueTask.FromResult(default(TValue)!);
        }
    }

    private sealed class LifecycleProvider : IListProvider, IListLoadErrorProvider
    {
        public LifecycleProvider(bool canLoadMore)
        {
            CanLoadMore = canLoadMore;
        }

        public IReadOnlyList<object> Items { get; } = new object[] { new() };
        public bool CanLoadMore { get; private set; }
        public bool Loading => false;
        public string Search => string.Empty;
        public DateTime? RangeFrom => null;
        public DateTime? RangeTo => null;
        public IReadOnlyList<ListColumn> Columns { get; } = Array.Empty<ListColumn>();
        public IReadOnlyList<ListRecord> Records { get; } = Array.Empty<ListRecord>();
        public bool AllowRangeFiltering => false;
        public bool AllowSearchFiltering => false;
        public bool HasLoadError => false;
        public bool HasLoadMoreError => false;

        public event EventHandler? StateChanged;

        public void CompleteList()
        {
            CanLoadMore = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SuspendPaging()
        {
            CanLoadMore = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ResumePaging()
        {
            CanLoadMore = true;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public Task InitializeAsync() => Task.CompletedTask;
        public Task LoadAsync() => Task.CompletedTask;
        public Task LoadMoreAsync() => Task.CompletedTask;
        public void ClearSearch() { }
        public void ClearRange() { }
        public void SetSearch(string value) { }
        public void SetRange(DateTime? from, DateTime? to) { }
        public void ResetAndSearch() { }
        public IReadOnlyList<UiRibbonRegister>? GetRibbonRegisters(IStringLocalizer localizer) => null;
    }
}
