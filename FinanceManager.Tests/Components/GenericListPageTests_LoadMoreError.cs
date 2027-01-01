using Bunit;
using FinanceManager.Web.Components.Pages;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Tests.Components;

/// <summary>
/// Subsequent-page load-error behavior of <see cref="GenericListPage{TItem}"/>: a failed later page must remain
/// visible and retryable instead of looking like a successfully completed list.
/// </summary>
public sealed class GenericListPageTests_LoadMoreError : BunitContext
{
    /// <summary>
    /// A subsequent-page error wins over the regular infinite-scroll sentinel and the end-of-list state,
    /// so already loaded partial data is not presented as complete.
    /// </summary>
    [Fact]
    public void Render_WithLoadMoreError_ShowsRetryableErrorInsteadOfSentinelOrEndOfList()
    {
        var provider = new LoadMoreErrorProvider(hasLoadMoreError: true);

        var cut = RenderList(provider);

        var error = Assert.Single(cut.FindAll(".list-load-more-error"));
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Contains("Die Liste konnte nicht geladen werden.", error.TextContent, StringComparison.Ordinal);
        Assert.Single(cut.FindAll(".list-load-more-retry"));
        Assert.Empty(cut.FindAll(".infinite-sentinel"));
        Assert.Empty(cut.FindAll(".end-of-list"));
    }

    /// <summary>
    /// The retry action retries only the failed next page. It does not discard the loaded items through
    /// a first-page reload.
    /// </summary>
    [Fact]
    public void Retry_Click_RetriesLoadMoreWithoutFirstPageReload()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var provider = new LoadMoreErrorProvider(hasLoadMoreError: true);
        var cut = RenderList(provider);

        cut.Find(".list-load-more-retry").Click();

        Assert.Equal(1, provider.LoadMoreCallCount);
        Assert.Equal(0, provider.LoadCallCount);
        cut.WaitForAssertion(() =>
        {
            Assert.Empty(cut.FindAll(".list-load-more-error"));
            Assert.Single(cut.FindAll(".infinite-sentinel"));
        });
    }

    private IRenderedComponent<Bunit.Rendering.ContainerFragment> RenderList(LoadMoreErrorProvider provider)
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
                builder.AddAttribute(3, "EndOfListText", "Listenende");
                builder.CloseComponent();
            };
            return Render(fragment);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    private sealed class LoadMoreErrorProvider : IListProvider, IListLoadErrorProvider
    {
        public LoadMoreErrorProvider(bool hasLoadMoreError)
        {
            HasLoadMoreError = hasLoadMoreError;
        }

        public IReadOnlyList<object> Items { get; } = new object[] { new() };
        public bool CanLoadMore => true;
        public bool Loading => false;
        public string Search => string.Empty;
        public DateTime? RangeFrom => null;
        public DateTime? RangeTo => null;
        public IReadOnlyList<ListColumn> Columns { get; } = Array.Empty<ListColumn>();
        public IReadOnlyList<ListRecord> Records { get; } = Array.Empty<ListRecord>();
        public bool AllowRangeFiltering => false;
        public bool AllowSearchFiltering => false;
        public bool HasLoadError => false;
        public bool HasLoadMoreError { get; private set; }
        public int LoadCallCount { get; private set; }
        public int LoadMoreCallCount { get; private set; }

        public event EventHandler? StateChanged;

        public Task InitializeAsync() => Task.CompletedTask;

        public Task LoadAsync()
        {
            LoadCallCount++;
            return Task.CompletedTask;
        }

        public Task LoadMoreAsync()
        {
            LoadMoreCallCount++;
            HasLoadMoreError = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }

        public void ClearSearch() { }
        public void ClearRange() { }
        public void SetSearch(string value) { }
        public void SetRange(DateTime? from, DateTime? to) { }
        public void ResetAndSearch() { }
        public IReadOnlyList<UiRibbonRegister>? GetRibbonRegisters(IStringLocalizer localizer) => null;
    }
}
