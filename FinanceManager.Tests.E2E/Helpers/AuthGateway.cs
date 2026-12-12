using System.Net.Http.Json;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Drives user registration and login for Playwright E2E tests, either through the real browser UI
/// (<see cref="LoginThroughUiAsync"/>) or via a faster direct API call plus cookie injection
/// (<see cref="RegisterAsync"/>, <see cref="LoginAsync"/>) for tests where the login flow itself isn't
/// what's under test.
/// </summary>
public sealed class AuthGateway
{
    private readonly IPage _page;
    private readonly string _baseUrl;
    private readonly string _pathPrefix;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthGateway"/> class.
    /// </summary>
    /// <param name="page">Playwright page the gateway navigates and injects cookies into.</param>
    /// <param name="baseUrl">Base URL of the application under test, used for the direct API auth calls.</param>
    /// <param name="pathPrefix">Optional PathBase prefix (e.g. <c>/finance</c>) the application is hosted under;
    /// all application paths are prefixed with it so the gateway works against reverse-proxy subfolder hosting.</param>
    public AuthGateway(IPage page, string baseUrl, string pathPrefix = "")
    {
        _page = page;
        _baseUrl = baseUrl;
        _pathPrefix = pathPrefix?.TrimEnd('/') ?? string.Empty;
    }

    private string AppPath(string path) => _pathPrefix + path;

    /// <summary>
    /// Registers a new user via the API and lands the browser on the home page authenticated as that user.
    /// </summary>
    /// <param name="username">Username to register.</param>
    /// <param name="password">Password to register with.</param>
    public async Task RegisterAsync(string username, string password)
    {
        await _page.GotoAsync(AppPath("/register"));
        await _page.Locator("#username").FillAsync(username);
        await _page.Locator("#password").FillAsync(password);

        await RegisterOrLoginAsync(AppPath("/api/auth/register"), new RegisterRequest(username, password, null, null));

        await _page.GotoAsync(AppPath("/"));
    }

    /// <summary>
    /// Logs an existing user in via the API (from within the page context, so cookies are set correctly)
    /// and waits for the resulting home-page navigation to settle.
    /// </summary>
    /// <param name="username">Username to log in with.</param>
    /// <param name="password">Password to log in with.</param>
    public async Task LoginAsync(string username, string password)
    {
        await GotoToleratingForcedRedirectAsync(AppPath("/login"));
        await _page.Locator("#login-user").FillAsync(username);
        await _page.Locator("#login-pass").FillAsync(password);

        await BrowserApiHelper.PostJsonAsync<LoginRequest, AuthOkResponse>(_page, AppPath("/api/auth/login"), new LoginRequest(username, password, null, null));

        await GotoToleratingForcedRedirectAsync(AppPath("/"));
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.Locator("body").WaitForAsync();
    }

    /// <summary>
    /// Logs a user in by actually filling and submitting the login form in the browser. Use this over
    /// <see cref="LoginAsync"/> when the login UI/form behavior itself is part of what the test is verifying.
    /// </summary>
    /// <param name="username">Username to log in with.</param>
    /// <param name="password">Password to log in with.</param>
    /// <param name="returnUrl">Optional return URL to append to the login page navigation.</param>
    public async Task LoginThroughUiAsync(string username, string password, string? returnUrl = null)
    {
        var response = await SubmitLoginThroughUiAsync(username, password, returnUrl);
        if (!response.Ok)
        {
            throw new InvalidOperationException($"Login form returned HTTP {response.Status}.");
        }

        await _page.WaitForURLAsync(url => !new Uri(url).AbsolutePath.Equals(AppPath("/login"), StringComparison.OrdinalIgnoreCase));
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Fills the real login form and submits it exactly once after a validation round trip has proven
    /// that the interactive Blazor circuit has attached. The response waiter is registered before the
    /// submit and the raw login response is returned without assuming a success status.
    /// </summary>
    /// <param name="username">Username to log in with.</param>
    /// <param name="password">Password to log in with.</param>
    /// <param name="returnUrl">Optional return URL to append to the login page navigation.</param>
    /// <returns>The response of the single login form submission.</returns>
    public async Task<IResponse> SubmitLoginThroughUiAsync(string username, string password, string? returnUrl = null)
    {
        var loginUrl = string.IsNullOrWhiteSpace(returnUrl)
            ? AppPath("/login")
            : AppPath($"/login?returnUrl={Uri.EscapeDataString(returnUrl)}");

        if (!IsCurrentLoginPageWithoutExplicitReturnUrl(returnUrl))
        {
            await _page.GotoAsync(loginUrl);
        }

        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var usernameInput = _page.Locator("#login-user");
        var passwordInput = _page.Locator("#login-pass");
        await _page.WaitForFunctionAsync("() => typeof window.fmAuthLogin === 'function'");
        await WaitForLoginInteractivityAsync(usernameInput);

        await usernameInput.FillAsync(username);
        await usernameInput.DispatchEventAsync("change");
        await passwordInput.FillAsync(password);
        await passwordInput.DispatchEventAsync("change");

        var loginResponse = _page.WaitForResponseAsync(response =>
            Uri.TryCreate(response.Url, UriKind.Absolute, out var uri)
            && uri.AbsolutePath.Equals(AppPath("/api/auth/login"), StringComparison.OrdinalIgnoreCase)
            && response.Request.Method == "POST");

        // Scoped to the login EditForm: the nav rail's logout control is also a
        // button[type=submit] (issue #628) and would otherwise break strict mode
        // whenever the rail renders next to the login form.
        await _page.Locator("form:has(#login-user) button[type=submit]").ClickAsync();
        return await loginResponse;
    }

    private async Task WaitForLoginInteractivityAsync(ILocator usernameInput)
    {
        var validationMessages = _page.Locator("form:has(#login-user) .validation-message");
        var deadline = DateTime.UtcNow.AddSeconds(10);
        for (var attempt = 0; DateTime.UtcNow < deadline; attempt++)
        {
            var invalidProbe = attempt % 2 == 0 ? "x" : "xy";
            await usernameInput.FillAsync(invalidProbe);
            await usernameInput.DispatchEventAsync("change");
            await Task.Delay(200);
            if (await validationMessages.CountAsync() > 0)
            {
                return;
            }
        }

        var bodyText = await _page.Locator("body").InnerTextAsync();
        throw new InvalidOperationException($"Login form did not become interactive. Url: {_page.Url}. Body: {bodyText}");
    }

    private bool IsCurrentLoginPageWithoutExplicitReturnUrl(string? returnUrl)
        => string.IsNullOrWhiteSpace(returnUrl)
            && Uri.TryCreate(_page.Url, UriKind.Absolute, out var uri)
            && uri.AbsolutePath.Equals(AppPath("/login"), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Clears the browser context's cookies and navigates to the login page - the standard way E2E tests
    /// tear down an authenticated session between scenarios. Clearing the cookies can make a
    /// still-connected Blazor circuit fire its own forced redirect to the login page, so the navigation
    /// goes through <see cref="GotoToleratingForcedRedirectAsync"/>.
    /// </summary>
    public async Task LogoutAsync()
    {
        await _page.Context.ClearCookiesAsync();
        await GotoToleratingForcedRedirectAsync(AppPath("/login"));
        await _page.Locator("form:has(#login-user) button[type=submit]").WaitForAsync();
    }

    /// <summary>
    /// Navigates to <paramref name="path"/> while tolerating a forced client-side navigation issued by a
    /// still-connected Blazor circuit: when the auth cookie appears or disappears, the app's auth-redirect
    /// logic can call <c>NavigateTo(..., forceLoad: true)</c> concurrently, and whichever navigation loses
    /// the race is aborted with <c>net::ERR_ABORTED</c>. An aborted goto is therefore settled by waiting
    /// for network activity to quiesce, and the navigation is repeated once when the competing redirect
    /// carried the page somewhere else.
    /// </summary>
    /// <param name="path">Application-relative path to navigate to.</param>
    private async Task GotoToleratingForcedRedirectAsync(string path)
    {
        try
        {
            await _page.GotoAsync(path, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        }
        catch (PlaywrightException ex) when (ex.Message.Contains("net::ERR_ABORTED", StringComparison.Ordinal))
        {
            // A forced client-side navigation from the previous Blazor circuit won the race.
        }

        try
        {
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }
        catch (TimeoutException)
        {
            // Network idle may never be reached while a competing navigation is still settling.
        }

        var expected = new Uri(new Uri(_baseUrl), path).PathAndQuery;
        if (!new Uri(_page.Url).PathAndQuery.Equals(expected, StringComparison.OrdinalIgnoreCase))
        {
            await _page.GotoAsync(path, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        }
    }

    private async Task<string> RegisterOrLoginAsync<TRequest>(string path, TRequest request)
    {
        using var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
        };
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri(_baseUrl),
        };

        using var response = await client.PostAsJsonAsync(path, request);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await response.Content.ReadAsStringAsync());
        }

        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            throw new InvalidOperationException("Authentication response did not include a session cookie.");
        }

        foreach (var header in values)
        {
            if (header.StartsWith("FinanceManager.Auth=", StringComparison.OrdinalIgnoreCase))
            {
                var semi = header.IndexOf(';');
                return semi > 0
                    ? header["FinanceManager.Auth=".Length..semi]
                    : header["FinanceManager.Auth=".Length..];
            }
        }

        throw new InvalidOperationException("Authentication cookie not found in response.");
    }

}
