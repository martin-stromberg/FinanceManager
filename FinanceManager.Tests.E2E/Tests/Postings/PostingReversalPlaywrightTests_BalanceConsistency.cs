using System.Text.RegularExpressions;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Postings;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Browser end-to-end proof that the account overview and the account detail card display the same
/// persisted zero balance after a production-shaped security posting group has been reversed.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class PostingReversalPlaywrightTests_BalanceConsistency
{
    private static readonly Regex ZeroCurrencyText = new(@"^\s*[$€£¥₹₽₩₪₫₴₦₱฿¤]?\s*0[.,]00\s*[$€£¥₹₽₩₪₫₴₦₱฿¤]?\s*$", RegexOptions.Compiled);
    private const string SeededAccountName = "E2E Reversal Account";

    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostingReversalPlaywrightTests_BalanceConsistency"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public PostingReversalPlaywrightTests_BalanceConsistency(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Reverses the security posting through the browser card action, proves the persisted account balance
    /// equals the raw sum of all bank postings at zero, and then proves the same zero currency value in the
    /// balance cell of the account overview row and in the key-figure info box of the account detail card.
    /// </summary>
    [Fact]
    public async Task ReverseSecurityPosting_ShouldShowSameBalanceInAccountOverviewAndCard_WhenReversalCompletes()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var username = $"reverse-balance-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var user = await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password, timeZoneId: "UTC");
        await new AuthGateway(page, _fixture.BaseUrl).LoginAsync(username, password);

        var (securityPostingId, _, accountId, _) = await new SecurityReversalSeedHelper(_fixture.DatabasePath)
            .SeedSecurityReversalGroupAsync(user.Id);
        await OpenPostingCardAsync(page, securityPostingId);
        await OpenReverseConfirmationAsync(page);
        await ConfirmReverseDialogAsync(page);
        await WaitForReversalNavigationAsync(page, securityPostingId);

        decimal currentBalance;
        decimal rawBankPostingSum;
        await using (var db = CreateDbContext())
        {
            var account = await db.Accounts.SingleAsync(a => a.Id == accountId, TestContext.Current.CancellationToken);
            currentBalance = account.CurrentBalance;
            rawBankPostingSum = await db.Postings
                .Where(p => p.Kind == PostingKind.Bank && p.AccountId == accountId)
                .SumAsync(p => p.Amount, TestContext.Current.CancellationToken);
        }

        TestAssert.WithContext("the persisted account balance must be zero and equal the raw bank-posting sum including the reversal", () =>
        {
            Assert.Equal(0m, currentBalance);
            Assert.Equal(rawBankPostingSum, currentBalance);
        });

        var list = new ListPageGateway(page);
        await list.OpenAccountsAsync();
        var accountRow = page.Locator("tbody tr.list-data-row:visible")
            .Filter(new() { HasText = SeededAccountName })
            .First;
        var overviewBalanceCell = accountRow.Locator("td").Nth(4);
        await Microsoft.Playwright.Assertions.Expect(overviewBalanceCell)
            .ToHaveTextAsync(ZeroCurrencyText, new() { Timeout = 15000 });

        await page.GotoAsync($"/card/accounts/{accountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await WaitForCardLoadedAsync(page, "account");
        var cardBalanceValue = page.Locator("section.card-infobox .card-infobox-main").First;
        await Microsoft.Playwright.Assertions.Expect(cardBalanceValue)
            .ToHaveTextAsync(ZeroCurrencyText, new() { Timeout = 15000 });
    }

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_fixture.DatabasePath}")
            .Options;
        return new AppDbContext(options);
    }

    private static async Task OpenPostingCardAsync(IPage page, Guid postingId)
    {
        await page.GotoAsync($"/card/postings/{postingId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private static async Task OpenReverseConfirmationAsync(IPage page)
    {
        await WaitForCardLoadedAsync(page, "posting");
        await page.Locator("#Reverse").ClickAsync(new() { Timeout = 10000 });
        try
        {
            await page.Locator(".confirm-dialog").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10000 });
        }
        catch (TimeoutException ex)
        {
            throw new Xunit.Sdk.XunitException($"The reverse confirmation dialog did not open within 10s. Url: {page.Url}", ex);
        }
    }

    private static async Task ConfirmReverseDialogAsync(IPage page)
    {
        await page.Locator(".confirm-dialog-actions button:not(.secondary)").ClickAsync(new() { Timeout = 10000 });
        await page.Locator(".confirm-dialog").WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 10000 });
    }

    private static async Task WaitForReversalNavigationAsync(IPage page, Guid originalPostingId)
    {
        try
        {
            await page.WaitForURLAsync(url =>
                    url.Contains("/card/postings/", StringComparison.Ordinal)
                    && !url.Contains(originalPostingId.ToString(), StringComparison.Ordinal),
                new() { Timeout = 15000 });
        }
        catch (TimeoutException ex)
        {
            var errors = await page.Locator(".error-msg").AllTextContentsAsync();
            throw new Xunit.Sdk.XunitException(
                $"The confirmed Reverse dialog did not navigate to the reversal posting within 15s. Url: {page.Url}; page errors: {string.Join("|", errors)}",
                ex);
        }
    }

    private static async Task WaitForCardLoadedAsync(IPage page, string cardKind)
    {
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        await page.Locator(".card-view").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await BlazorServerSync.WaitForStableElementAsync(
            page,
            ".card-view",
            $"__e2eStable{cardKind}Card",
            $"The interactive {cardKind} card did not reach a stable loaded state");
    }
}
