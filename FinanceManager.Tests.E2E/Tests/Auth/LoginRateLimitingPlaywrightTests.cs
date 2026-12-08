namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end coverage for the localized login throttling feedback in the browser.
/// </summary>
[Collection(LoginRateLimitingCollection.Name)]
public sealed class LoginRateLimitingPlaywrightTests
{
    private readonly LoginRateLimitingWebAppFixture _fixture;

    /// <summary>Initializes the test with the isolated low-limit login host.</summary>
    /// <param name="fixture">Shared web app fixture running with a one-request login limit.</param>
    public LoginRateLimitingPlaywrightTests(LoginRateLimitingWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>A throttled form submit shows the localized temporary message without navigating away.</summary>
    [Fact]
    public async Task LoginThrottledByFirstRequest_ShowsLocalizedTemporaryMessage()
    {
        var username = $"rate-limited-user-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var seed = new TestUserSeeder(_fixture.DatabasePath);
        await seed.EnsureUserAsync(username, password);

        await using var session = await _fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            Locale = "de-DE"
        });
        var page = session.Page;
        await page.GotoAsync("/login");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var firstStatus = await page.EvaluateAsync<int>(
            """
            async () => {
                const response = await fetch('api/auth/login', {
                    method: 'POST',
                    credentials: 'include',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ username: 'ab', password: '123' })
                });
                return response.status;
            }
            """);
        firstStatus.Should().Be(400);

        var loginResponse = await new AuthGateway(page, _fixture.BaseUrl).SubmitLoginThroughUiAsync(username, password);

        loginResponse.Status.Should().Be(429);

        var error = page.Locator("div.error");
        await error.WaitForAsync();
        (await error.InnerTextAsync()).Should().Be("Zu viele Anmeldeversuche. Bitte versuchen Sie es in einigen Minuten erneut.");
        new Uri(page.Url).AbsolutePath.Should().Be("/login");
        (await page.Locator("form:has(#login-user) button[type=submit]").IsEnabledAsync()).Should().BeTrue();
    }
}
