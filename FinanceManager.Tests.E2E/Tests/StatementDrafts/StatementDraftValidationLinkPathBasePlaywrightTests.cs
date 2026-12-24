namespace FinanceManager.Tests.E2E;

/// <summary>
/// Acceptance test for issue #702 under reverse-proxy subfolder hosting (<c>PathBase=/finance</c>):
/// the preliminary-reversal warning link in the statement-draft validation panel must render an
/// application-relative href that the browser resolves inside the <c>/finance</c> prefix, the click
/// must open the account posting list there, and the preserved <c>back</c> parameter must return to
/// the draft card without any request escaping the prefix.
/// </summary>
[Collection(PathBaseCollection.Name)]
public sealed class StatementDraftValidationLinkPathBasePlaywrightTests
{
    private readonly PathBaseWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatementDraftValidationLinkPathBasePlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Isolated web app fixture hosting the application under <c>PathBase=/finance</c>.</param>
    public StatementDraftValidationLinkPathBasePlaywrightTests(PathBaseWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Full user flow: seed the preliminary-posting scenario, open the real draft card under the
    /// prefix, run the ribbon validation, assert the link href is relative and resolves inside the
    /// prefix, follow it to the posting list and navigate back to the draft card.
    /// </summary>
    [Fact]
    public async Task ValidateRealStatement_PreliminaryWarningLink_StaysWithinPathBase_AndBackReturnsToDraft()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var prefix = PathBaseWebAppFixture.PathBasePrefix;
        var auth = new AuthGateway(page, _fixture.BaseUrl, prefix);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);

        var username = $"val-link-pb-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await seeder.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);

        var seeded = await new StatementDraftValidationLinkSeedHelper(page, _fixture.DatabasePath, user.Id).SeedAsync();

        await page.GotoAsync($"{prefix}/card/statement-drafts/{seeded.RealDraftId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var validateButton = page.Locator("button#Validate");
        await validateButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await validateButton.ClickAsync();

        var link = page.Locator("a.validation-result-related-link");
        await link.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

        var artifactDir = Path.Combine(GetRepoRoot(), "TestResults", "E2E", "artifacts");
        Directory.CreateDirectory(artifactDir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(artifactDir, "issue702-validation-warning-pathbase.png"), FullPage = true });

        var href = await link.GetAttributeAsync("href");
        Assert.NotNull(href);
        Assert.DoesNotMatch("^/", href!);
        Assert.StartsWith($"list/postings/account/{seeded.AccountId}", href, StringComparison.Ordinal);

        var resolved = await link.EvaluateAsync<string>("a => a.href");
        Assert.StartsWith($"{_fixture.BaseUrl}{prefix}/list/postings/account/{seeded.AccountId}", resolved, StringComparison.Ordinal);

        await link.ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.StartsWith($"{prefix}/list/postings/account/{seeded.AccountId}", StringComparison.Ordinal), new() { Timeout = 15000 });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Assertions.Expect(page.Locator(".list-page-title")).ToBeVisibleAsync(new() { Timeout = 15000 });

        Assert.Equal($"{prefix}/list/postings/account/{seeded.AccountId}", new Uri(page.Url).AbsolutePath);
        Assert.Contains($"back={Uri.EscapeDataString($"card/statement-drafts/{seeded.RealDraftId}")}", page.Url, StringComparison.Ordinal);

        await page.ScreenshotAsync(new() { Path = Path.Combine(artifactDir, "issue702-postings-list-pathbase.png"), FullPage = true });

        var backButton = page.Locator("#Back");
        await backButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await backButton.ClickAsync();

        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath == $"{prefix}/card/statement-drafts/{seeded.RealDraftId}", new() { Timeout = 15000 });
        Assert.Equal($"{prefix}/card/statement-drafts/{seeded.RealDraftId}", new Uri(page.Url).AbsolutePath);
    }

    private static string GetRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "FinanceManager.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? AppContext.BaseDirectory;
    }
}
