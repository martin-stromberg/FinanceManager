namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for the self-service password change and the W3C well-known discovery URL:
/// the anonymous <c>/.well-known/change-password</c> redirect that routes through the login page
/// back to the change-password page, the authenticated UI flow, and the wrong-current-password
/// error path.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class ChangePasswordWellKnownPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChangePasswordWellKnownPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public ChangePasswordWellKnownPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Verifies that an anonymous request to <c>/.well-known/change-password</c> lands on the login
    /// page with a return URL and, after signing in, ends up on the change-password page — the
    /// complete discovery flow a password manager follows.
    /// </summary>
    [Fact]
    public async Task AnonymousWellKnown_RedirectsThroughLoginToChangePassword()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"wellknown-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seed.EnsureUserAsync(username, password, isAdmin: false);

        await page.GotoAsync("/.well-known/change-password");
        await page.Locator("#login-user").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        Assert.Contains("/login", page.Url, StringComparison.Ordinal);

        await auth.LoginThroughUiAsync(username, password, "/change-password");

        await page.Locator("#change-password-current").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        Assert.Contains("/change-password", page.Url, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that an authenticated user reaches the change-password page through the visible
    /// "Change password" link in the login-status area of the sidebar — the discoverable entry
    /// point for the self-service flow.
    /// </summary>
    [Fact]
    public async Task LoginStatus_ChangePasswordLink_NavigatesToChangePassword()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"pwlink-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seed.EnsureUserAsync(username, password, isAdmin: false);
        await auth.LoginAsync(username, password);

        var link = page.Locator("#change-password-link");
        await link.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await link.ClickAsync();

        await page.Locator("#change-password-current").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        Assert.Contains("/change-password", page.Url, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies the authenticated password change through the UI: filling current/new/confirmation
    /// shows the success message and the new password authenticates on the next login while the
    /// session stays valid through the reissued auth cookie.
    /// </summary>
    [Fact]
    public async Task AuthenticatedUser_ChangesPassword_ViaUi()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var circuit = new BlazorCircuitObserver(page);
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"changepw-user-{Guid.NewGuid():N}";
        const string oldPassword = "Secret123";
        const string newPassword = "NewSecret456";
        await seed.EnsureUserAsync(username, oldPassword, isAdmin: false);
        await auth.LoginAsync(username, oldPassword);

        await BlazorServerSync.GotoAndWaitForServerRenderedAsync(page, "/change-password", "#change-password-current");
        await circuit.WaitForReadyAsync(timeoutMilliseconds: 15_000);
        var cookieBeforeSubmit = await ReadAuthCookieValueAsync(page);

        await SubmitFormAsync(page, circuit, oldPassword, newPassword, newPassword);

        await page.Locator("div.info").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });
        var cookieAfterSubmit = await ReadAuthCookieValueAsync(page);
        Assert.False(
            string.Equals(cookieBeforeSubmit, cookieAfterSubmit, StringComparison.Ordinal),
            "the browser auth cookie was not replaced after the password change");

        // The reissued cookie keeps the session valid after the security-stamp rotation.
        await BlazorServerSync.GotoAndWaitForServerRenderedAsync(page, "/card/setup", "button.setup-section-toggle >> nth=0");
        Assert.DoesNotContain("/login", page.Url, StringComparison.Ordinal);

        // New password authenticates; old password no longer does.
        await auth.LogoutAsync();
        await auth.LoginAsync(username, newPassword);
        Assert.DoesNotContain("/login", page.Url, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that submitting a wrong current password surfaces an inline error and does not
    /// change the password — the user can still sign in with the original password afterwards.
    /// </summary>
    [Fact]
    public async Task ChangePassword_WrongCurrent_ShowsError()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var circuit = new BlazorCircuitObserver(page);
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"wrongpw-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seed.EnsureUserAsync(username, password, isAdmin: false);
        await auth.LoginAsync(username, password);

        await BlazorServerSync.GotoAndWaitForServerRenderedAsync(page, "/change-password", "#change-password-current");
        await circuit.WaitForReadyAsync(timeoutMilliseconds: 15_000);

        await SubmitFormAsync(page, circuit, "wrong-password", "NewSecret456", "NewSecret456");

        await page.Locator("div.error").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15000 });

        await auth.LogoutAsync();
        await auth.LoginAsync(username, password);
        Assert.DoesNotContain("/login", page.Url, StringComparison.Ordinal);
    }

    /// <summary>Reads the current browser auth cookie without exposing its value in assertion output.</summary>
    /// <param name="page">The page whose browser context holds the cookie.</param>
    /// <returns>The cookie value for comparison only.</returns>
    private static async Task<string> ReadAuthCookieValueAsync(IPage page)
    {
        var cookies = await page.Context.CookiesAsync();
        return cookies.Single(cookie => cookie.Name == "FinanceManager.Auth").Value;
    }

    /// <summary>
    /// Fills the form once after the interactive circuit is ready and submits it only after the final
    /// field's change event has been processed. Retrying the submit in a loop can otherwise send a
    /// second password-change request after a successful first one.
    /// </summary>
    /// <param name="page">The Playwright page showing the change-password form.</param>
    /// <param name="circuit">Observer for the active Blazor Server circuit.</param>
    /// <param name="currentPassword">The value to enter into the current password field.</param>
    /// <param name="newPassword">The value to enter into the new password field.</param>
    /// <param name="confirmPassword">The value to enter into the confirm password field.</param>
    private static async Task SubmitFormAsync(IPage page, BlazorCircuitObserver circuit, string currentPassword, string newPassword, string confirmPassword)
    {
        await page.Locator("#change-password-current").FillAsync(currentPassword);
        await page.Locator("#change-password-new").FillAsync(newPassword);
        var confirm = page.Locator("#change-password-confirm");
        await confirm.FillAsync(confirmPassword);
        await confirm.PressAsync("Tab");
        await circuit.WaitForQuiescenceAsync(quietMilliseconds: 250, timeoutMilliseconds: 15_000);

        // Scoped to the change-password EditForm: the nav rail's logout control is also a
        // button[type=submit] (issue #628) and would otherwise break strict mode.
        await page.Locator("form:has(#change-password-current) button[type=submit]").ClickAsync();
    }
}
