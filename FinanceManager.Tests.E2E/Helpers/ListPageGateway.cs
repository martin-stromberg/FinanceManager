namespace FinanceManager.Tests.E2E;

/// <summary>
/// Drives the generic list page (currently only exercised for <c>/list/accounts</c>), which renders either
/// as a table (desktop) or as a stack of cards (mobile) depending on viewport. Tests use this gateway so
/// they can interact with "the account row" without caring which of the two markup shapes is currently
/// rendered - every method here matches both <c>.generic-list-mobile-card</c> and <c>tbody tr</c>.
/// </summary>
public sealed class ListPageGateway
{
    private readonly IPage _page;

    /// <summary>Creates the gateway for the given page.</summary>
    /// <param name="page">The Playwright page to drive.</param>
    public ListPageGateway(IPage page)
    {
        _page = page;
    }

    /// <summary>
    /// Navigates to the accounts list page and waits (up to 30s) for at least one row/card to be visible,
    /// so callers can rely on the list being populated before interacting with it. The wait completes only
    /// after the interactive circuit has attached and the list DOM has settled, because the prerendered
    /// rows are replaced when the circuit re-renders its initial loading state.
    /// </summary>
    public async Task OpenAccountsAsync()
    {
        await _page.GotoAsync("/list/accounts");
        await WaitForStableInteractiveListAsync();
        await _page.Locator(".generic-list-mobile-card:visible, tbody tr:visible").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
    }

    /// <summary>
    /// Navigates to the accounts list page without requiring a row, useful for empty-list scenarios.
    /// The wait completes only after the interactive circuit has attached and the final list rendering
    /// has stabilized: the prerendered statistics tile alone is not proof, because the interactive
    /// circuit first replaces the prerendered rows with its transient empty loading state. Negative
    /// row counts measured in that window would be false-green.
    /// </summary>
    public async Task OpenAccountsExpectingEmptyAsync()
    {
        await _page.GotoAsync("/list/accounts");
        await WaitForStableInteractiveListAsync();
        await StatisticsTile.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
    }

    /// <summary>
    /// Waits until the account statistics tile reaches the requested state.
    /// </summary>
    /// <param name="state">Expected statistics state name.</param>
    public async Task WaitForStatisticsStateAsync(string state)
    {
        await StatisticsTile.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await _page.Locator($".accounts-statistics[data-statistics-state='{state}']")
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
    }

    /// <summary>
    /// Sets the list search text and waits for the first matching account to become visible.
    /// </summary>
    /// <param name="search">Search text to type into the list filter.</param>
    /// <param name="visibleAccountText">Account text expected after filtering.</param>
    public async Task SearchAccountsAsync(string search, string visibleAccountText)
    {
        await _page.Locator("input.list-filter-search").FillAsync(search);
        await WaitForAccountVisibleAsync(visibleAccountText);
        await WaitForStatisticsStateAsync("Loaded");
    }

    /// <summary>
    /// Clears the account list search through the ribbon action.
    /// </summary>
    public async Task ClearSearchAsync()
    {
        await _page.Locator("button#ClearSearch").ClickAsync();
        await WaitForStatisticsStateAsync("Loaded");
    }

    /// <summary>
    /// Clicks the statistics retry button.
    /// </summary>
    public async Task RetryStatisticsAsync()
    {
        await StatisticsTile.Locator("button").ClickAsync();
    }

    /// <summary>
    /// Scrolls to the infinite-scroll sentinel and waits until the expected account is loaded.
    /// </summary>
    /// <param name="text">The text.</param>
    public async Task LoadMoreUntilAccountVisibleAsync(string text)
    {
        await _page.Locator(".infinite-sentinel").Last.ScrollIntoViewIfNeededAsync();
        await WaitForAccountVisibleAsync(text);
    }

    /// <summary>
    /// Waits (up to 30s) for a row/card whose text contains <paramref name="text"/> to become visible,
    /// without clicking it. Useful for asserting that a newly created or renamed account has appeared in
    /// the list after a Blazor Server round-trip.
    /// </summary>
    /// <param name="text">Substring to match against the row's/card's text content, typically an account name.</param>
    public async Task WaitForAccountVisibleAsync(string text)
    {
        await GetAccountRowLocator(text).WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
    }

    /// <summary>
    /// Counts currently visible account rows/cards containing the given text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The result.</returns>
    public Task<int> CountVisibleRowsAsync(string text)
        => _page.Locator(".generic-list-mobile-card:visible, tbody tr:visible").Filter(new() { HasText = text }).CountAsync();

    /// <summary>
    /// Waits (up to 30s) for the row/card matching <paramref name="text"/> to become visible and clicks it,
    /// which is expected to navigate to that account's detail page.
    /// </summary>
    /// <param name="text">Substring to match against the row's/card's text content, typically an account name.</param>
    public async Task OpenRowAsync(string text)
    {
        var row = GetAccountRowLocator(text);
        await row.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await row.ClickAsync();
    }

    /// <summary>The account statistics tile locator.</summary>
    /// <returns>The result.</returns>
    public ILocator StatisticsTile => _page.Locator(".accounts-statistics");

    /// <summary>
    /// Returns a statistics KPI locator by its stable key.
    /// </summary>
    /// <param name="key">KPI key, e.g. <c>Total</c>, <c>Year</c> or <c>Month</c>.</param>
    /// <returns>The result.</returns>
    public ILocator StatisticsKpi(string key) => _page.Locator($"[data-statistics-kpi='{key}']");

    /// <summary>
    /// Returns a statistics group locator by its stable key.
    /// </summary>
    /// <param name="key">Group key rendered by the donut legend.</param>
    /// <returns>The result.</returns>
    public ILocator StatisticsGroup(string key) => _page.Locator($"[data-statistics-group-key='{key}']");

    /// <summary>
    /// Asserts that the current viewport has no horizontal document overflow.
    /// </summary>
    public async Task AssertNoHorizontalOverflowAsync()
    {
        var hasOverflow = await _page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth + 1");
        var diagnostics = await _page.EvaluateAsync<string>(
            @"() => {
                const width = document.documentElement.clientWidth;
                const offenders = [...document.querySelectorAll('body *')]
                    .map(el => {
                        const rect = el.getBoundingClientRect();
                        return {
                            tag: el.tagName.toLowerCase(),
                            className: String(el.className || ''),
                            id: el.id || '',
                            left: Math.round(rect.left),
                            right: Math.round(rect.right),
                            width: Math.round(rect.width),
                            text: (el.textContent || '').trim().replace(/\s+/g, ' ').slice(0, 80)
                        };
                    })
                    .filter(x => x.width > 0 && x.right > width + 1)
                    .slice(0, 8);
                return `client=${width}; scroll=${document.documentElement.scrollWidth}; offenders=${JSON.stringify(offenders)}`;
            }");
        TestAssert.WithContext(diagnostics, () => Assert.False(hasOverflow));
    }

    /// <summary>
    /// Asserts that a generic list table fits horizontally inside its scroll container: the
    /// <c>.generic-list-table-wrap</c> wrapper must not gain a horizontal scrollbar
    /// (<c>scrollWidth</c> within <c>clientWidth</c>) and the table's bounding box must stay
    /// inside the wrapper's bounding box. On failure the assertion message carries the measured
    /// widths and the first overflowing cells as an offender diagnosis, mirroring
    /// <see cref="AssertNoHorizontalOverflowAsync"/>.
    /// </summary>
    public async Task AssertNoTableHorizontalOverflowAsync()
    {
        await WaitForStableInteractiveListAsync();
        var wrap = _page.Locator(".generic-list-table-wrap").First;
        await wrap.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });

        // Verdict and diagnostics are captured in a single evaluation so a layout shift between
        // two separate measurements cannot produce a contradiction (verdict without offender).
        var result = await _page.EvaluateAsync<string>(
            @"() => {
                const wrap = document.querySelector('.generic-list-table-wrap');
                if (!wrap) { return JSON.stringify({ overflow: true, diagnostics: 'no .generic-list-table-wrap element found' }); }
                const table = wrap.querySelector('table');
                const wrapRect = wrap.getBoundingClientRect();
                const tableRect = table ? table.getBoundingClientRect() : null;
                const offenders = table ? [...table.querySelectorAll('th, td')]
                    .map(el => {
                        const rect = el.getBoundingClientRect();
                        return {
                            tag: el.tagName.toLowerCase(),
                            className: String(el.className || ''),
                            right: Math.round(rect.right * 100) / 100,
                            width: Math.round(rect.width * 100) / 100,
                            text: (el.textContent || '').trim().replace(/\s+/g, ' ').slice(0, 80)
                        };
                    })
                    .filter(x => x.width > 0 && x.right > wrapRect.right + 1)
                    .slice(0, 8) : [];
                let overflow = wrap.scrollWidth > wrap.clientWidth + 1;
                if (tableRect) {
                    overflow = overflow || tableRect.right > wrapRect.right + 1 || tableRect.left < wrapRect.left - 1;
                }
                const diagnostics = `wrapClient=${wrap.clientWidth}; wrapScroll=${wrap.scrollWidth}; wrapRight=${Math.round(wrapRect.right * 100) / 100}; tableRight=${tableRect ? Math.round(tableRect.right * 100) / 100 : 'n/a'}; offenders=${JSON.stringify(offenders)}`;
                return JSON.stringify({ overflow, diagnostics });
            }");
        var payload = System.Text.Json.JsonDocument.Parse(result).RootElement;
        var hasOverflow = payload.GetProperty("overflow").GetBoolean();
        var diagnostics = payload.GetProperty("diagnostics").GetString();
        TestAssert.WithContext(diagnostics, () => Assert.False(hasOverflow));
    }

    /// <summary>
    /// Waits until the generic list is the final interactive rendering rather than the prerendered
    /// snapshot. The prerendered document already contains rows, but the interactive circuit re-creates
    /// the component with empty items, so the diff removes <c>.generic-list-table-wrap</c> for the loading
    /// state and re-inserts it once the data arrives. Measuring in that window finds no wrap at all —
    /// or, for negative row counting, a transient empty list that hides entries which are still loading.
    /// Because the wrap renders in the non-loading branch even for an empty final list, the same wait
    /// covers populated and empty entry points. The wait therefore first requires the interactive
    /// renderer to be attached (no pending prerender markers) and then the same wrap element instance
    /// to be continuously present in the DOM for a short quiet interval — a state-based stability
    /// proof, not a fixed delay.
    /// </summary>
    private async Task WaitForStableInteractiveListAsync()
    {
        await BlazorServerSync.WaitForBlazorInteractivityAsync(_page);
        await BlazorServerSync.WaitForStableElementAsync(
            _page,
            ".generic-list-table-wrap",
            "__e2eStableWrap",
            "The interactive list table did not stabilize");
    }

    private ILocator GetAccountRowLocator(string text)
        => _page.Locator(".generic-list-mobile-card:visible, tbody tr:visible").Filter(new() { HasText = text }).First;
}
