using FinanceManager.Domain.Reports;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Aggregates;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for per-favorite suppression of expected postings in the projection
/// overlay (Issue #534): within a favorite-scoped report each expected item offers a
/// "Nicht mehr erwarten"/"Stop expecting" action that moves it into the "Ausgeblendete
/// Erwartungen"/"Hidden expectations" list, from where "Wieder einbeziehen"/"Expect again"
/// restores the original projection. These drive a real browser + app instance; they are not
/// run in unit CI.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class ReportSuppressedExpectationPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportSuppressedExpectationPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public ReportSuppressedExpectationPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<(PlaywrightBrowserSession session, IPage page, Guid userId)> LoginAsync(string userPrefix)
    {
        var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);
        var username = $"{userPrefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await seed.EnsureUserAsync(username, password);
        await auth.LoginAsync(username, password);
        return (session, page, user.Id);
    }

    /// <summary>
    /// Seeds an account with a single posting of the same month one year ago and rebuilds the
    /// posting aggregates so the report's projection recognizes an annual expectation for the
    /// current (still unbooked) month.
    /// </summary>
    /// <param name="page">Playwright page used for the API seed helper.</param>
    /// <param name="userId">Id of the seeded test user owning the account.</param>
    /// <returns>Name of the seeded account.</returns>
    private async Task<string> SeedAccountWithPriorYearPostingAsync(IPage page, Guid userId)
    {
        var accountName = $"E2E Konto {Guid.NewGuid():N}";
        var priorYearDate = new DateTime(DateTime.UtcNow.Year - 1, DateTime.UtcNow.Month, 10);
        await new AccountsApiSeedHelper(page, _fixture.DatabasePath, userId).CreateAccountWithBalanceAsync(
            accountName,
            $"DE507005000000{Random.Shared.Next(10000000, 99999999)}",
            AccountType.Giro,
            0m,
            "E2E Bank",
            new[]
            {
                new AccountsApiSeedHelper.SeededPosting(priorYearDate, 120m)
            });
        await using var db = OpenDb();
        await new PostingAggregateService(db).RebuildForUserAsync(userId, (_, _) => { }, CancellationToken.None);
        return accountName;
    }

    private AppDbContext OpenDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_fixture.DatabasePath}")
            .Options;
        return new AppDbContext(options);
    }

    private static string GetRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 4; i++)
        {
            dir = dir.Parent ?? throw new InvalidOperationException("Unable to resolve repository root.");
        }

        return dir.FullName;
    }

    /// <summary>
    /// Within a favorite-scoped report, the expected-items overlay offers a per-item
    /// "Stop expecting" action that moves the item into the hidden-expectations list; the
    /// "Expect again" action restores it and the projection returns to its original value.
    /// </summary>
    [Fact]
    public async Task SuppressExpectedItem_MovesItToHiddenList_AndUnsuppressRestores()
    {
        var (session, page, userId) = await LoginAsync("suppression-ui-user");
        await using var _ = session;
        var accountName = await SeedAccountWithPriorYearPostingAsync(page, userId);

        var favoriteName = $"Suppression Fav {Guid.NewGuid():N}";
        var created = await BrowserApiHelper.PostJsonAsync<ReportFavoriteCreateApiRequest, ReportFavoriteDto>(page, "/api/report-favorites", new ReportFavoriteCreateApiRequest
        {
            Name = favoriteName,
            PostingKind = 0,
            IncludeCategory = false,
            Interval = 0,
            Take = 6,
            ComparePrevious = false,
            CompareYear = false,
            CompareProjection = true,
            ShowChart = false,
            Expandable = false,
            UseValutaDate = false
        });
        Assert.NotNull(created);

        await page.GotoAsync($"/reports/dashboard?favoriteId={created!.Id}&edit=false");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var infoButton = page.Locator(".projection-info-btn").First;
        await infoButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await infoButton.ClickAsync();

        var overlay = page.Locator(".projection-detail-overlay");
        await overlay.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        var expectedRow = overlay.Locator(".projection-detail-table tbody tr", new() { HasText = accountName }).First;
        await expectedRow.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });

        // Suppress the expected item via the per-row action.
        var suppressButton = overlay.Locator(".projection-suppress-btn").First;
        await suppressButton.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await suppressButton.ClickAsync();

        // The item leaves the active list and appears in the hidden-expectations list.
        var unsuppressButton = overlay.Locator(".projection-unsuppress-btn").First;
        await unsuppressButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        var hiddenSection = overlay.Locator(".projection-suppressed-title");
        await TestAssert.WithContextAsync("a separate hidden-expectations list must exist", async () => Assert.Equal(1, (await hiddenSection.CountAsync())));
        var hiddenRow = overlay.Locator(".projection-suppressed-table tbody tr", new() { HasText = accountName });
        await TestAssert.WithContextAsync("the suppressed item must appear in the hidden list", async () => Assert.Equal(1, (await hiddenRow.CountAsync())));
        var activeRow = overlay.Locator(".projection-detail-table:not(.projection-suppressed-table) tbody tr", new() { HasText = accountName });
        await TestAssert.WithContextAsync("the suppressed item must leave the active list", async () => Assert.Equal(0, (await activeRow.CountAsync())));

        var artifactDir = Path.Combine(GetRepoRoot(), "TestResults", "E2E", "artifacts");
        Directory.CreateDirectory(artifactDir);
        await overlay.ScreenshotAsync(new() { Path = Path.Combine(artifactDir, "projection-suppressed-overlay.png") });

        // Restore the expectation; it must reappear while the overlay remains open.
        await unsuppressButton.ClickAsync();
        await hiddenRow.WaitForAsync(new() { State = WaitForSelectorState.Detached, Timeout = 30000 });
        var restoredRow = overlay.Locator(".projection-detail-table:not(.projection-suppressed-table) tbody tr", new() { HasText = accountName });
        await restoredRow.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await TestAssert.WithContextAsync("the restored item must return to the open overlay", async () => Assert.Equal(1, (await restoredRow.CountAsync())));
    }

    /// <summary>
    /// Hidden expectations are scoped to the opened account: a suppression belonging to a
    /// second savings account at the same bank does not appear in the first account's overlay.
    /// </summary>
    [Fact]
    public async Task HiddenExpectations_AreScopedToOpenedAccount()
    {
        var (session, page, userId) = await LoginAsync("suppression-scope-user");
        await using var _ = session;
        var firstAccount = await SeedAccountWithPriorYearPostingAsync(page, userId);
        var secondAccount = await SeedAccountWithPriorYearPostingAsync(page, userId);
        var priorYearDate = new DateTime(DateTime.UtcNow.Year - 1, DateTime.UtcNow.Month, 10);

        var favoriteName = $"Suppression Scope {Guid.NewGuid():N}";
        var created = await BrowserApiHelper.PostJsonAsync<ReportFavoriteCreateApiRequest, ReportFavoriteDto>(page, "/api/report-favorites", new ReportFavoriteCreateApiRequest
        {
            Name = favoriteName,
            PostingKind = 0,
            IncludeCategory = false,
            Interval = 0,
            Take = 6,
            ComparePrevious = false,
            CompareYear = false,
            CompareProjection = true,
            ShowChart = false,
            Expandable = false,
            UseValutaDate = false
        });
        Assert.NotNull(created);

        await using (var db = OpenDb())
        {
            var second = await db.Accounts.SingleAsync(a => a.Name == secondAccount, TestContext.Current.CancellationToken);
            var secondPosting = await db.Postings.SingleAsync(p => p.AccountId == second.Id && p.BookingDate == priorYearDate, TestContext.Current.CancellationToken);
            db.ReportSuppressedExpectations.Add(new ReportSuppressedExpectation(
                userId,
                created!.Id,
                PostingKind.Bank,
                second.Id,
                priorYearDate,
                secondPosting.Id,
                secondPosting.Amount));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await page.GotoAsync($"/reports/dashboard?favoriteId={created!.Id}&edit=false");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var firstRow = page.Locator("tr", new() { HasText = firstAccount }).First;
        await firstRow.Locator(".projection-info-btn").ClickAsync();

        var overlay = page.Locator(".projection-detail-overlay");
        await overlay.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        for (var i = 0; i < 15; i++)
        {
            await TestAssert.WithContextAsync("the other account's hidden expectation must stay out of this account context", async () => Assert.Equal(0, (await overlay.Locator(".projection-suppressed-table").CountAsync())));
            await Task.Delay(200, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// Without an active favorite the overlay offers no suppression actions — ad-hoc reports
    /// are unaffected by the feature.
    /// </summary>
    [Fact]
    public async Task SuppressAction_RequiresFavoriteContext()
    {
        var (session, page, userId) = await LoginAsync("suppression-nofav-user");
        await using var _ = session;
        var accountName = await SeedAccountWithPriorYearPostingAsync(page, userId);

        await page.GotoAsync("/reports/dashboard?edit=true");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var checkbox = page.Locator("label")
            .Filter(new LocatorFilterOptions { HasTextRegex = new System.Text.RegularExpressions.Regex("Hochrechnung|Projection") })
            .Locator("input[type=checkbox]");
        await checkbox.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await checkbox.CheckAsync();
        await page.Locator("#Reload").ClickAsync();

        var infoButton = page.Locator(".projection-info-btn").First;
        await infoButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await infoButton.ClickAsync();

        var overlay = page.Locator(".projection-detail-overlay");
        await overlay.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Assert.Contains(accountName, (await overlay.InnerTextAsync()), StringComparison.Ordinal);
        await TestAssert.WithContextAsync("ad-hoc reports must not offer suppression", async () => Assert.Equal(0, (await overlay.Locator(".projection-suppress-btn").CountAsync())));
        await TestAssert.WithContextAsync("ad-hoc reports must not show a hidden-expectations list", async () => Assert.Equal(0, (await overlay.Locator(".projection-suppressed-title").CountAsync())));
    }
}
