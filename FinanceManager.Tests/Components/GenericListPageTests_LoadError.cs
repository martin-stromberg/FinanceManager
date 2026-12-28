using Bunit;
using FinanceManager.Web.Components.Pages;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Load-error behavior of <see cref="GenericListPage{TItem}"/>: a failed first-page load must be
/// distinguishable from a successfully loaded empty list and offer a direct retry.
/// </summary>
public sealed class GenericListPageTests_LoadError : BunitContext
{
    /// <summary>
    /// A provider in load-error state renders the localized error feedback instead of the empty-list text.
    /// </summary>
    [Fact]
    public void Render_WithLoadError_ShowsLocalizedErrorInsteadOfEmptyText()
    {
        var provider = new LoadErrorProvider(hasLoadError: true);

        var cut = RenderList(provider);

        var error = Assert.Single(cut.FindAll(".list-load-error"));
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Contains("Die Liste konnte nicht geladen werden.", error.TextContent, StringComparison.Ordinal);
        var retry = Assert.Single(cut.FindAll(".list-load-retry"));
        Assert.Contains("Erneut laden", retry.TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".list-empty-note"));
    }

    /// <summary>
    /// The retry action reloads the provider; when that reload succeeds, the error state is removed.
    /// </summary>
    [Fact]
    public void Retry_Click_ReloadsProviderAndClearsErrorState()
    {
        var provider = new LoadErrorProvider(hasLoadError: true);
        var cut = RenderList(provider);

        cut.Find(".list-load-retry").Click();

        Assert.Equal(1, provider.LoadCallCount);
        cut.WaitForAssertion(() =>
        {
            Assert.Empty(cut.FindAll(".list-load-error"));
            Assert.Single(cut.FindAll(".list-empty-note"));
        });
    }

    /// <summary>
    /// A successful empty load keeps the existing empty-list feedback and does not show an error.
    /// </summary>
    [Fact]
    public void Render_WithoutLoadError_KeepsEmptyText()
    {
        var provider = new LoadErrorProvider(hasLoadError: false);

        var cut = RenderList(provider);

        Assert.Single(cut.FindAll(".list-empty-note"));
        Assert.Empty(cut.FindAll(".list-load-error"));
    }

    /// <summary>
    /// Retrying a failed reload re-invokes the infinite-scroll observer setup for the newly rendered sentinel.
    /// bUnit cannot exercise the browser-side IntersectionObserver itself; the assertion therefore covers the
    /// observable re-attachment contract through the repeated <c>fmInfinite.observe</c> invocation.
    /// </summary>
    [Fact]
    public void Retry_Click_AfterLoadError_ReattachesInfiniteObserverForNewSentinel()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var provider = new LoadErrorProvider(hasLoadError: false, canLoadMore: true);
        var cut = RenderList(provider);
        cut.WaitForAssertion(() => Assert.Single(JSInterop.Invocations["fmInfinite.observe"]));
        provider.SetLoadError();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".list-load-error")));

        cut.Find(".list-load-retry").Click();

        cut.WaitForAssertion(() => Assert.Equal(2, JSInterop.Invocations["fmInfinite.observe"].Count));
    }

    private IRenderedComponent<Bunit.Rendering.ContainerFragment> RenderList(LoadErrorProvider provider)
    {
        var previousCulture = System.Globalization.CultureInfo.CurrentUICulture;
        System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("de-DE");
        try
        {
            RenderFragment fragment = builder =>
            {
                builder.OpenComponent(0, typeof(GenericListPage<object>));
                builder.AddAttribute(1, "Provider", provider);
                builder.AddAttribute(2, "Localizer", new PagesStringLocalizer());
                builder.AddAttribute(3, "EmptyText", "Keine Einträge");
                builder.CloseComponent();
            };
            return Render(fragment);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    private sealed class LoadErrorProvider : IListProvider, IListLoadErrorProvider
    {
        public LoadErrorProvider(bool hasLoadError, bool canLoadMore = false)
        {
            HasLoadError = hasLoadError;
            CanLoadMore = canLoadMore;
        }

        public IReadOnlyList<object> Items { get; } = Array.Empty<object>();
        public bool CanLoadMore { get; private set; }
        public bool Loading => false;
        public string Search => string.Empty;
        public DateTime? RangeFrom => null;
        public DateTime? RangeTo => null;
        public IReadOnlyList<ListColumn> Columns { get; } = Array.Empty<ListColumn>();
        public IReadOnlyList<ListRecord> Records { get; } = Array.Empty<ListRecord>();
        public bool AllowRangeFiltering => false;
        public bool AllowSearchFiltering => false;
        public bool HasLoadError { get; private set; }
        public bool HasLoadMoreError => false;
        public int LoadCallCount { get; private set; }

        public event EventHandler? StateChanged;

        public Task InitializeAsync() => Task.CompletedTask;

        public void SetLoadError()
        {
            HasLoadError = true;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public Task LoadAsync()
        {
            LoadCallCount++;
            HasLoadError = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }

        public Task LoadMoreAsync() => Task.CompletedTask;
        public void ClearSearch() { }
        public void ClearRange() { }
        public void SetSearch(string value) { }
        public void SetRange(DateTime? from, DateTime? to) { }
        public void ResetAndSearch() { }
        public IReadOnlyList<UiRibbonRegister>? GetRibbonRegisters(IStringLocalizer localizer) => null;
    }
}
