namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for the client-side help search (issue #627): the search must work no matter
/// how the help hub is reached. The rail help entry disables Blazor enhanced navigation, so the
/// click always performs a full page load that actually executes <c>help-search.js</c> - before the
/// fix, an enhanced navigation patched the script into the DOM without running it, leaving the
/// search completely dead. These tests cover the rail-navigation regression, Enter/button/live
/// triggers, result navigation, the "no matches" notice, restoring the topic list for short
/// queries, the index-loading indicator, a visible error when the index cannot be fetched -
/// including its localized retry button while the topic list stays reachable - deferred
/// searches re-reading the current field value, the browser Back path back onto /help,
/// and the English locale path.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class HelpSearchPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpSearchPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public HelpSearchPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Core regression test for issue #627: an authenticated user reaches <c>/help</c> through the
    /// rail link from inside the interactive application. Without <c>data-enhance-nav="false"</c>
    /// that click is an enhanced navigation whose DOM-patched <c>help-search.js</c> never executes.
    /// The search must return result cards and a card click must open the help topic.
    /// </summary>
    [Fact]
    public async Task HelpSearch_ViaRailNavigation_ReturnsResults()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "help-search-rail");

        await page.Locator("nav.sidebar .nav-links a[href='help']").ClickAsync();
        await page.WaitForURLAsync("**/help");

        var searchInput = page.Locator("#helpSearch");
        await Assertions.Expect(searchInput).ToBeVisibleAsync();
        await searchInput.PressSequentiallyAsync("Konten");

        var firstResult = page.Locator("#searchResults .help-topic-card").First;
        await Assertions.Expect(firstResult).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("#featureList")).ToBeHiddenAsync();

        await CaptureAsync(page, "s3-help-search-rail-results");

        await firstResult.ClickAsync();
        await page.WaitForURLAsync("**/help/view/**");
        await Assertions.Expect(page.Locator(".help-detail-shell")).ToBeVisibleAsync();
    }

    /// <summary>
    /// Regression for the history-navigation path (usability finding U-1): after <c>/help</c> was
    /// reached through the rail link and left again via another rail entry, the browser Back button
    /// returns to <c>/help</c> and the search must keep working. Verified observation: both rail
    /// clicks are real page loads, so the <c>/help</c> history entry belongs to a different
    /// document - Back is a cross-document traversal (entry type <c>back_forward</c>, window state
    /// fully reset) that Blazor enhanced navigation never intercepts, and <c>help-search.js</c>
    /// executes normally. The popstate/enhanced-nav patch would only apply to same-document
    /// entries, which cannot point to <c>/help</c> because every interactive app link to it forces
    /// a full load (<c>data-enhance-nav="false"</c> / <c>forceLoad</c>). This test guards against a
    /// regression that would reintroduce an enhanced-nav path onto the help surface.
    /// </summary>
    [Fact]
    public async Task HelpSearch_BrowserBackFromApp_RestoresWorkingSearch()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "help-search-history");

        await page.Locator("nav.sidebar .nav-links a[href='help']").ClickAsync();
        await page.WaitForURLAsync("**/help");

        // Leaving the help surface via a rail entry is another full page load; on the
        // interactive app page blazor.web.js starts and takes over history handling.
        await page.Locator("nav.sidebar .nav-links a[href='list/accounts']").ClickAsync();
        await page.WaitForURLAsync("**/list/accounts");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Back is a same-document history traversal when enhanced navigation intercepts
        // popstate, so no document response is expected - wait for the URL instead.
        await page.GoBackAsync(new() { WaitUntil = WaitUntilState.Commit });
        await page.WaitForURLAsync("**/help");

        var searchInput = page.Locator("#helpSearch");
        await Assertions.Expect(searchInput).ToBeVisibleAsync();
        await searchInput.PressSequentiallyAsync("Konten");
        await Assertions.Expect(page.Locator("#searchResults .help-topic-card").First).ToBeVisibleAsync();
    }

    /// <summary>
    /// The direct-load path stays covered: entering a term and pressing Enter shows results, and a
    /// second search triggered by the search button does the same.
    /// </summary>
    [Fact]
    public async Task HelpSearch_DirectLoad_EnterAndButton()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await page.GotoAsync("/help");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var searchInput = page.Locator("#helpSearch");
        await Assertions.Expect(searchInput).ToBeVisibleAsync();
        await searchInput.PressSequentiallyAsync("Konten");
        await searchInput.PressAsync("Enter");
        await Assertions.Expect(page.Locator("#searchResults .help-topic-card").First).ToBeVisibleAsync();

        await searchInput.FillAsync("Budget");
        await page.Locator("#searchBtn").ClickAsync();
        var secondResult = page.Locator("#searchResults .help-topic-card").First;
        await Assertions.Expect(secondResult).ToBeVisibleAsync();
        Assert.Contains("Budget", (await secondResult.TextContentAsync()), StringComparison.Ordinal);
    }

    /// <summary>
    /// A query without matches shows a readable notice inside the results container and hides the
    /// full topic list.
    /// </summary>
    [Fact]
    public async Task HelpSearch_NoMatches_ShowsNotice()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await page.GotoAsync("/help");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.Locator("#helpSearch").PressSequentiallyAsync("zxqwkv");

        var notice = page.Locator("#searchResults .alert-warning");
        await Assertions.Expect(notice).ToBeVisibleAsync();
        Assert.Contains("Keine passenden Hilfethemen gefunden", (await notice.TextContentAsync()), StringComparison.Ordinal);
        await Assertions.Expect(page.Locator("#featureList")).ToBeHiddenAsync();
    }

    /// <summary>
    /// Shortening the query below the two-character threshold restores the full topic list and
    /// hides the results container again - without any error notice.
    /// </summary>
    [Fact]
    public async Task HelpSearch_ShortQuery_RestoresTopicList()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await page.GotoAsync("/help");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var searchInput = page.Locator("#helpSearch");
        await searchInput.PressSequentiallyAsync("Konten");
        await Assertions.Expect(page.Locator("#searchResults .help-topic-card").First).ToBeVisibleAsync();

        await searchInput.FillAsync("K");

        await Assertions.Expect(page.Locator("#featureList")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("#searchResults")).ToBeHiddenAsync();
        Assert.Equal(0, (await page.Locator("#searchResults .alert-warning").CountAsync()));
    }

    /// <summary>
    /// While the initial fetch of the search index is still pending, the loading indicator next to
    /// the search button is visible; once the index has loaded, the script hides it again.
    /// </summary>
    [Fact]
    public async Task HelpSearch_IndexLoading_ShowsSpinner()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await page.RouteAsync("**/api/help/search-index/*.json", async route =>
        {
            await Task.Delay(2000, TestContext.Current.CancellationToken);
            await route.ContinueAsync();
        });

        await page.GotoAsync("/help", new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var spinner = page.Locator("#helpSearchIndexLoading");
        await Assertions.Expect(spinner).ToBeVisibleAsync();
        await Assertions.Expect(spinner).ToBeHiddenAsync();
    }

    /// <summary>
    /// When the search index cannot be fetched, the page shows the localized error message instead
    /// of failing silently, and the loading indicator is hidden. The server-rendered topic list
    /// stays visible below the notice - the topics still work when only the index fails - and the
    /// notice carries a localized retry button.
    /// </summary>
    [Fact]
    public async Task HelpSearch_IndexFailure_ShowsError()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await page.RouteAsync("**/api/help/search-index/*.json", route => route.AbortAsync());

        await page.GotoAsync("/help", new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var notice = page.Locator("#searchResults .alert-warning");
        await Assertions.Expect(notice).ToBeVisibleAsync();
        Assert.Contains("nicht verfügbar", (await notice.TextContentAsync()), StringComparison.Ordinal);
        await Assertions.Expect(page.Locator("#helpSearchIndexLoading")).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator("#featureList")).ToBeVisibleAsync();
        var retryButton = page.Locator("#searchResults .help-search-retry");
        await Assertions.Expect(retryButton).ToBeVisibleAsync();
        Assert.Equal("Erneut versuchen", (await retryButton.TextContentAsync()));
    }

    /// <summary>
    /// After a failed index fetch the search must not stay inert: once the endpoint answers
    /// again, the next search input retries the fetch and shows the results - the error notice
    /// is replaced by result cards without reloading the page.
    /// </summary>
    [Fact]
    public async Task HelpSearch_IndexFailure_SearchInputRetriesAndRecovers()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await page.RouteAsync("**/api/help/search-index/*.json", route => route.AbortAsync());

        await page.GotoAsync("/help", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        var notice = page.Locator("#searchResults .alert-warning");
        await Assertions.Expect(notice).ToBeVisibleAsync();

        await page.UnrouteAsync("**/api/help/search-index/*.json");
        await page.Locator("#helpSearch").PressSequentiallyAsync("Konten");

        await Assertions.Expect(page.Locator("#searchResults .help-topic-card").First).ToBeVisibleAsync();
    }

    /// <summary>
    /// The load-error notice offers an explicit, localized retry button. A click while the
    /// endpoint still fails re-renders the notice (with a fresh button); once the endpoint
    /// answers again, the retry runs the search with the current field value - the typed
    /// query survives and the results appear without re-entering the text.
    /// </summary>
    [Fact]
    public async Task HelpSearch_IndexFailure_RetryButtonRecovers()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await page.RouteAsync("**/api/help/search-index/*.json", route => route.AbortAsync());

        await page.GotoAsync("/help", new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var retryButton = page.Locator("#searchResults .help-search-retry");
        await Assertions.Expect(retryButton).ToBeVisibleAsync();

        // A retry while the endpoint still fails re-renders the notice - with a fresh button.
        var failedAttempt = page.WaitForRequestAsync("**/api/help/search-index/*.json");
        await retryButton.ClickAsync();
        await failedAttempt;
        await page.WaitForFunctionAsync(
            "() => window.helpPageManager.indexLoadPromise === null && !!document.querySelector('#searchResults .help-search-retry')");

        // Once the endpoint answers again, the retry runs the search with the current field value.
        await page.UnrouteAsync("**/api/help/search-index/*.json");
        await page.Locator("#helpSearch").FillAsync("Konten");
        await retryButton.ClickAsync();

        await Assertions.Expect(page.Locator("#searchResults .help-topic-card").First).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("#featureList")).ToBeHiddenAsync();
    }

    /// <summary>
    /// Regression for the deferred-search path: while the index fetch is still pending, the user
    /// may shorten a queued query below the two-character threshold. Once the index arrives, the
    /// deferred search must re-read the field and restore the topic list instead of replaying the
    /// stale query and showing outdated results.
    /// </summary>
    [Fact]
    public async Task HelpSearch_DeferredQuery_UsesCurrentFieldValue()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;

        // Hold the index fetch open so a queued search is deferred; release it only after the
        // input was shortened below the two-character threshold.
        var releaseIndex = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/api/help/search-index/*.json", async route =>
        {
            await releaseIndex.Task.WaitAsync(TestContext.Current.CancellationToken);
            await route.ContinueAsync();
        });

        await page.GotoAsync("/help", new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var searchInput = page.Locator("#helpSearch");
        await searchInput.PressSequentiallyAsync("Konten");
        // Let the 200 ms input debounce queue the deferred search while the fetch is pending...
        await page.WaitForTimeoutAsync(400);
        // ...then shorten the field below the threshold before the index arrives.
        await searchInput.FillAsync("K");
        await page.WaitForTimeoutAsync(400);

        releaseIndex.TrySetResult();
        await page.WaitForFunctionAsync("() => window.helpPageManager.indexReady === true");

        // The deferred search re-read the field: below the threshold the normal topic list
        // restore applies instead of a stale "Konten" result list.
        await Assertions.Expect(page.Locator("#featureList")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("#searchResults")).ToBeHiddenAsync();
        Assert.Equal(0, (await page.Locator("#searchResults .help-topic-card").CountAsync()));
    }

    /// <summary>
    /// Help detail pages have no search UI; the shared <c>help-search.js</c> must skip the index
    /// fetch there entirely instead of issuing a functionless request per topic view.
    /// </summary>
    [Fact]
    public async Task HelpSearch_DetailPage_SkipsIndexFetch()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;

        var indexRequests = new List<string>();
        page.Request += (_, request) =>
        {
            if (request.Url.Contains("/api/help/search-index/", StringComparison.Ordinal))
            {
                indexRequests.Add(request.Url);
            }
        };

        await page.GotoAsync("/help/view/konten-und-buchungen");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator(".help-detail-shell")).ToBeVisibleAsync();
        Assert.Empty(indexRequests);
    }

    /// <summary>
    /// In <c>prefers-color-scheme: dark</c> the help panels invert to a light surface; the
    /// loading spinner must keep a contrasting dark arc (<c>var(--bg)</c>) instead of blending
    /// into the panel background.
    /// </summary>
    [Fact]
    public async Task HelpSearch_IndexLoading_SpinnerContrastsInDarkScheme()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE",
            ColorScheme = ColorScheme.Dark
        });
        var page = session.Page;
        await page.RouteAsync("**/api/help/search-index/*.json", async route =>
        {
            await Task.Delay(2000, TestContext.Current.CancellationToken);
            await route.ContinueAsync();
        });

        await page.GotoAsync("/help", new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var spinner = page.Locator("#helpSearchIndexLoading");
        await Assertions.Expect(spinner).ToBeVisibleAsync();

        var borderTopColor = await spinner.EvaluateAsync<string>("el => getComputedStyle(el).borderTopColor");
        var panelBackground = await page.Locator(".help-search-panel").EvaluateAsync<string>("el => getComputedStyle(el).backgroundColor");
        Assert.Equal("rgb(8, 10, 15)", borderTopColor);
        Assert.NotEqual(panelBackground, borderTopColor);
    }

    /// <summary>
    /// An English session loads the English search index and renders the localized result-card
    /// texts supplied via the <c>data-text-*</c> attributes.
    /// </summary>
    [Fact]
    public async Task HelpSearch_EnglishLocale_UsesEnglishIndex()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "en-US"
        });
        var page = session.Page;

        var indexRequest = page.WaitForRequestAsync("**/api/help/search-index/en.json");
        await page.GotoAsync("/help");
        await indexRequest;

        await page.Locator("#helpSearch").PressSequentiallyAsync("Konten");
        var firstResult = page.Locator("#searchResults .help-topic-card").First;
        await Assertions.Expect(firstResult).ToBeVisibleAsync();

        Assert.Equal("Guide", (await firstResult.Locator(".help-topic-card-label").TextContentAsync()));
        Assert.Equal("Open topic", (await firstResult.Locator(".help-topic-card-action").TextContentAsync()));
    }

    private async Task LoginNewUserAsync(IPage page, string prefix)
    {
        var username = $"{prefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        await seeder.EnsureUserAsync(username, password, timeZoneId: "UTC");
        await new AuthGateway(page, _fixture.BaseUrl).LoginAsync(username, password);
    }

    private static async Task CaptureAsync(IPage page, string name)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "acceptance-shots");
        Directory.CreateDirectory(dir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"{name}.png"), FullPage = true });
    }
}
