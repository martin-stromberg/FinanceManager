namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end test for the in-app Help hub: verifies that the feature list on the help overview
/// page only shows the user-facing topics (internal/API/data-model topics are excluded), that
/// clicking a topic card navigates to its detail page with the expected content, and that
/// navigating back to the overview does not leave any loading/error/empty-state messages behind.
/// Additionally covers the layout integration (issue #628): the help pages render inside the
/// application chrome - full icon rail for authenticated users (with direct navigation back into
/// the app) and the widened guest chrome for anonymous visitors.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class HelpPagePlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpPagePlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public HelpPagePlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Verifies that the help overview page lists only user-facing topics (excluding internal
    /// topics like "API" or "Datenmodell"), that clicking a topic card navigates to its detail
    /// page and shows the expected content, and that navigating back to the overview leaves no
    /// stray loading, error or empty-state messages visible.
    /// </summary>
    [Fact]
    public async Task HelpHub_ShouldShowDocumentationContent()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });

        var page = session.Page;

        await page.GotoAsync("/help");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.Locator("#featureList .help-topic-card").First.WaitForAsync(new()
        {
            State = WaitForSelectorState.Visible
        });

        var featureCards = await page.Locator("#featureList .help-topic-card").CountAsync();
        Assert.Equal(13, featureCards);

        var featureListText = await page.Locator("#featureList").TextContentAsync();
        Assert.Contains("Konten und Buchungen", featureListText, StringComparison.Ordinal);
        Assert.DoesNotContain("API", featureListText, StringComparison.Ordinal);
        Assert.DoesNotContain("Datenmodell", featureListText, StringComparison.Ordinal);

        await page.Locator("#featureList .help-topic-card").Filter(new() { HasText = "Konten und Buchungen" }).ClickAsync();
        await page.WaitForURLAsync("**/help/view/konten-und-buchungen");

        await page.GetByRole(AriaRole.Heading, new() { Name = "Konten und Buchungen" }).First.WaitForAsync();
        var detailText = await page.Locator(".help-detail-shell").TextContentAsync();
        Assert.Contains("Vorlaeufige Buchungen", detailText, StringComparison.Ordinal);
        Assert.DoesNotContain("API", detailText, StringComparison.Ordinal);
        Assert.DoesNotContain("Datenmodell", detailText, StringComparison.Ordinal);

        await page.GetByRole(AriaRole.Link, new() { Name = "Hilfeuebersicht" }).ClickAsync();
        await page.WaitForURLAsync("**/help");

        var emptyMessages = await page.GetByText("Es sind keine Hilfethemen verfuegbar").CountAsync();
        Assert.Equal(0, emptyMessages);

        var loadingMessages = await page.GetByText("Hilfeinhalt wird geladen").CountAsync();
        Assert.Equal(0, loadingMessages);

        var errorMessages = await page.GetByText("Hilfeseite nicht verfuegbar").CountAsync();
        Assert.Equal(0, errorMessages);
    }

    /// <summary>
    /// Verifies the layout integration for authenticated users (issue #628): the help hub renders
    /// inside the app shell with the full icon rail, the help rail entry is marked active, the
    /// topbar shows the "Hilfe" section title, and a rail click navigates straight back into the
    /// application - all while the page itself stays a static render without a Blazor circuit.
    /// </summary>
    [Fact]
    public async Task HelpHub_ShowsAppShellWithMenu_WhenAuthenticated()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "help-shell");

        await page.GotoAsync("/help");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator("nav.sidebar .nav-links")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("nav.sidebar .nav-links a[href='help']"))
            .ToHaveClassAsync(new System.Text.RegularExpressions.Regex("active"));
        Assert.Contains("Hilfe", (await page.Locator(".topbar-title").First.TextContentAsync()), StringComparison.Ordinal);

        // The help surface must still be static: no Blazor circuit assets on the page.
        Assert.Equal(0, (await page.Locator("script[src*='blazor.web.js']").CountAsync()));

        await CaptureAsync(page, "s3-help-with-menu");

        // Direct navigation back into the application through the menu rail.
        await page.Locator("nav.sidebar .nav-links a[href='list/accounts']").ClickAsync();
        await page.WaitForURLAsync("**/list/accounts");
    }

    /// <summary>
    /// Verifies that a help detail page renders inside the app shell as well and that the existing
    /// help breadcrumb back to the hub keeps working next to the new rail navigation.
    /// </summary>
    [Fact]
    public async Task HelpView_ShowsAppShellWithMenu_WhenAuthenticated()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "help-view-shell");

        await page.GotoAsync("/help/view/konten-und-buchungen");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator("nav.sidebar .nav-links")).ToBeVisibleAsync();

        await page.Locator(".help-breadcrumb a[href='help']").ClickAsync();
        await page.WaitForURLAsync("**/help");
        await Assertions.Expect(page.Locator("#featureList .help-topic-card").First).ToBeVisibleAsync();
    }

    /// <summary>
    /// Verifies the logout form path end to end (issue #628): the rail logout control is a plain
    /// HTML form posting to <c>api/auth/logout</c>; submitting it lands the browser on the login
    /// page. This path is what makes logout work on the circuit-less help pages.
    /// </summary>
    [Fact]
    public async Task LogoutForm_FromHelp_NavigatesToLogin()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await LoginNewUserAsync(page, "help-logout");

        await page.GotoAsync("/help");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var logoutButton = page.Locator("nav.sidebar form[action='api/auth/logout'] button[type='submit']");
        await Assertions.Expect(logoutButton).ToBeVisibleAsync();
        await logoutButton.ClickAsync();

        await page.WaitForURLAsync("**/login");
        await Assertions.Expect(page.Locator("#login-user")).ToBeVisibleAsync();
    }

    /// <summary>
    /// Verifies the guest chrome for anonymous help visitors (issue #628): the shell carries the
    /// <c>guest</c>/<c>guest-help</c> classes, the topic list is unchanged, the sidebar stays visible
    /// so the login link is reachable, and the content column is widened beyond the 440px guest default.
    /// </summary>
    [Fact]
    public async Task HelpHub_GuestShowsGuestChrome()
    {
        await using var session = await _fixture.CreateSessionAsync(new()
        {
            Locale = "de-DE"
        });
        var page = session.Page;

        await page.GotoAsync("/help");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var shell = page.Locator(".app-shell.guest.guest-help");
        await Assertions.Expect(shell).ToBeVisibleAsync();

        var featureCards = await page.Locator("#featureList .help-topic-card").CountAsync();
        Assert.Equal(13, featureCards);

        // The guest sidebar keeps the login link reachable - anonymous help is not a dead end.
        var loginLink = page.Locator("nav.sidebar .login-status a[href='login']");
        await Assertions.Expect(loginLink).ToBeVisibleAsync();

        var helpShellBox = await page.Locator(".help-shell").BoundingBoxAsync();
        Assert.NotNull(helpShellBox);
        TestAssert.WithContext("the guest-help modifier must widen the 440px guest column for help content", () => TestAssert.GreaterThan(helpShellBox!.Width, 440));

        await CaptureAsync(page, "s3-help-guest-chrome");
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
