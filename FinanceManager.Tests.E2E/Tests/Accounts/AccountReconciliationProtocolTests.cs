using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Browser coverage of the read-only reconciliation protocol shell itself (task 171): ribbon entry,
/// understandable no-run empty state, details with and without corrected period values, and the
/// back chain from detail to protocol list and onward to the originating accounts list.
/// </summary>
public sealed class AccountReconciliationProtocolTests : IClassFixture<ReconciliationUpgradeLifecycleFixture>
{
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(90);

    private readonly ReconciliationUpgradeLifecycleFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountReconciliationProtocolTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared deterministic legacy-upgrade fixture.</param>
    public AccountReconciliationProtocolTests(ReconciliationUpgradeLifecycleFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// A user created only after the completed bootstrap has no reconciliation run. Opening the
    /// protocol through the accounts ribbon must explain this state rather than showing an error,
    /// a zero run or a dead generic list.
    /// </summary>
    [Fact]
    public async Task ProtocolWithoutRun_ShouldExplainEmptyState_WhenOpenedThroughRibbon()
    {
        var ct = TestContext.Current.CancellationToken;
        await WaitForPrimaryRunAsync(ct);

        var username = $"norecon-{Guid.NewGuid():N}";
        const string password = "NoRecon1!";
        var user = await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password, timeZoneId: "UTC");
        await SetPreferredLanguageAsync(user.Id, "en", ct);

        await using var session = await CreateDesktopEnglishSessionAsync();
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, _fixture.BaseUrl, username, password);
        await OpenProtocolThroughAccountsRibbonAsync(session);

        var text = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("No reconciliation was required for this user.", text);
        Assert.Contains("Reconciliation summary", text);
        Assert.DoesNotContain("Accounts checked", text);
        Assert.DoesNotContain("GiroLegacy", text);
    }

    /// <summary>
    /// Starting on the accounts list, the user opens the protocol through the linked ribbon action,
    /// inspects one entry without period corrections and one with period corrections, then follows
    /// the ribbon back chain exactly back to the originating accounts list. The protocol itself stays
    /// read-only: no New/Save/Delete actions are offered.
    /// </summary>
    [Fact]
    public async Task ProtocolDetailsAndBackNavigation_ShouldFollowOriginatingList()
    {
        var ct = TestContext.Current.CancellationToken;
        await WaitForPrimaryRunAsync(ct);

        await using var session = await CreateDesktopEnglishSessionAsync();
        await ReconciliationBrowserFlow.LoginThroughUiAsync(session, _fixture.BaseUrl, LegacyDatabaseBuilder.LegacyUsername, LegacyDatabaseBuilder.LegacyPassword);
        await OpenProtocolThroughAccountsRibbonAsync(session);

        var listText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("GiroLegacy", listText);
        Assert.Contains(ReconciliationUpgradeLifecycleFixture.ConsistentAccountName, listText);
        Assert.Equal(0, await session.Page.Locator("#New, #Save, #Delete").CountAsync());

        // Detail without corrected period values: explicit empty-detail explanation, no fabricated rows.
        await ReconciliationBrowserFlow.OpenProtocolEntryAsync(session, ReconciliationUpgradeLifecycleFixture.ConsistentAccountName);
        var emptyDetailText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("No period values corrected", emptyDetailText);
        Assert.DoesNotContain("Wrong amount", emptyDetailText);

        await ClickRibbonBackAndWaitAsync(session, "/list/accounts/reconciliation");
        await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(session.Page, $"fmReconBackList{Guid.NewGuid():N}");
        var returnedListText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("GiroLegacy", returnedListText);

        // Detail with corrected period values: real rows exist and remain read-only.
        await ReconciliationBrowserFlow.OpenProtocolEntryAsync(session, "GiroLegacy");
        var detailText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("Missing", detailText);
        Assert.Contains("250.75", detailText);
        Assert.Equal(0, await session.Page.Locator("#New, #Save, #Delete").CountAsync());

        await ClickRibbonBackAndWaitAsync(session, "/list/accounts/reconciliation");
        await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(session.Page, $"fmReconBackListSecond{Guid.NewGuid():N}");

        // Back to the originating accounts list: the list re-renders while paging settles, so a
        // single momentary text probe can be invalidated again before the body capture. The
        // navigation baseline captured before the click plus the continuous-stability wait of the
        // table is the same synchronized pattern the protocol list itself uses.
        var page = session.Page;
        var accountsKey = $"fmReconBackAccounts{Guid.NewGuid():N}";
        var back = page.Locator("#Back");
        await back.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await BlazorServerSync.CaptureElementBaselineAsync(page, ".generic-list-table-wrap", accountsKey);
        await back.ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Equals("/list/accounts", StringComparison.OrdinalIgnoreCase), new() { Timeout = 15_000 });
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        await BlazorServerSync.WaitForStableElementAsync(
            page,
            ".generic-list-table-wrap",
            accountsKey,
            "accounts list table after back navigation",
            quietMilliseconds: 400,
            timeoutMilliseconds: 20_000);
        var accountsText = await ReconciliationBrowserFlow.BodyTextAsync(session);
        Assert.Contains("GiroLegacy", accountsText);
    }

    private async Task WaitForPrimaryRunAsync(CancellationToken ct)
    {
        await ReconciliationE2eDatabase.WaitForRunAsync(
            _fixture.DatabasePath,
            _fixture.LegacyContent!.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            ct);
    }

    private async Task<PlaywrightBrowserSession> CreateDesktopEnglishSessionAsync()
        => await _fixture.CreateSessionAsync(new PlaywrightWebAppFixture.PlaywrightSessionOptions
        {
            Locale = "en-US",
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 }
        });

    private async Task OpenProtocolThroughAccountsRibbonAsync(PlaywrightBrowserSession session)
    {
        var page = session.Page;
        await page.GotoAsync("list/accounts");
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        var action = page.Locator("#OpenReconciliationProtocol");
        await action.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await action.ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Contains("/list/accounts/reconciliation", StringComparison.OrdinalIgnoreCase), new() { Timeout = 15_000 });
        await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(page, $"fmReconRibbon{Guid.NewGuid():N}");
    }

    private static async Task ClickRibbonBackAndWaitAsync(PlaywrightBrowserSession session, string expectedPathPart)
    {
        var page = session.Page;
        var back = page.Locator("#Back");
        await back.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await back.ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.Equals(expectedPathPart, StringComparison.OrdinalIgnoreCase), new() { Timeout = 15_000 });
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
    }

    private async Task SetPreferredLanguageAsync(Guid userId, string language, CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(_fixture.DatabasePath);
        var user = await db.Users.SingleAsync(u => u.Id == userId, ct);
        user.SetPreferredLanguage(language);
        await db.SaveChangesAsync(ct);
    }
}
