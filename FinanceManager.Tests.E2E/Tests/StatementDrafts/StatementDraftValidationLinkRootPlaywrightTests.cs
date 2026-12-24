namespace FinanceManager.Tests.E2E;

/// <summary>
/// Root-hosting counterpart of the issue #702 acceptance test: without a configured PathBase the
/// same application-relative warning link must resolve against the domain root and open the
/// account posting list successfully, proving the fix does not regress root hosting.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class StatementDraftValidationLinkRootPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatementDraftValidationLinkRootPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public StatementDraftValidationLinkRootPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Same fachliche flow as the PathBase scenario: the href stays identical and relative, but the
    /// browser-side resolution lands under <c>/list/postings/account/{accountId}</c> without any
    /// prefix.
    /// </summary>
    [Fact]
    public async Task ValidateRealStatement_PreliminaryWarningLink_ResolvesAtRoot_WhenNoPathBaseConfigured()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"val-link-root-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await seeder.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var seeded = await new StatementDraftValidationLinkSeedHelper(page, _fixture.DatabasePath, user.Id).SeedAsync();

        await page.GotoAsync($"/card/statement-drafts/{seeded.RealDraftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var validateButton = page.Locator("button#Validate");
        await validateButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await validateButton.ClickAsync();

        var link = page.Locator("a.validation-result-related-link");
        await link.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

        var href = await link.GetAttributeAsync("href");
        Assert.NotNull(href);
        Assert.DoesNotMatch("^/", href!);
        Assert.StartsWith($"list/postings/account/{seeded.AccountId}", href, StringComparison.Ordinal);

        var resolved = await link.EvaluateAsync<string>("a => a.href");
        Assert.StartsWith($"{_fixture.BaseUrl}/list/postings/account/{seeded.AccountId}", resolved, StringComparison.Ordinal);
        Assert.DoesNotContain("/finance/", resolved, StringComparison.Ordinal);

        await link.ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.StartsWith($"/list/postings/account/{seeded.AccountId}", StringComparison.Ordinal), new() { Timeout = 15000 });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Assertions.Expect(page.Locator(".list-page-title")).ToBeVisibleAsync(new() { Timeout = 15000 });
    }
}
