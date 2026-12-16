using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Savings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end proof of the posting reversal through the browser: the ribbon action <c>Reverse</c> of the
/// posting card reverses a production-shaped security posting without <c>AccountId</c> (bank posting in the
/// same group) and navigates to the reversal posting; for an ungrouped savings plan actual report without
/// any bank posting the card instead shows an understandable error and no partial reversal is persisted.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class PostingReversalPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostingReversalPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public PostingReversalPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_fixture.DatabasePath}")
            .Options;
        return new AppDbContext(options);
    }

    /// <summary>
    /// Seeds a production-shaped security booking group for the user directly into the SQLite database:
    /// owner-carrying security, bank posting with account plus security/fee/tax postings with
    /// <c>accountId: null</c> in one shared group with signed amounts.
    /// </summary>
    /// <param name="ownerUserId">The user that owns the seeded contacts, accounts, securities and postings.</param>
    /// <returns>The IDs of the security posting, the shared posting group and the account of the bank posting.</returns>
    private async Task<(Guid securityPostingId, Guid groupId, Guid accountId)> SeedSecurityReversalGroupAsync(Guid ownerUserId)
    {
        await using var db = CreateDbContext();

        var bankContact = new Contact(ownerUserId, $"E2E Bank {Guid.NewGuid():N}", ContactType.Bank, null);
        db.Contacts.Add(bankContact);
        var account = new Account(ownerUserId, AccountType.Giro, "E2E Reversal Account", null, bankContact.Id);
        db.Accounts.Add(account);
        var security = new Security(ownerUserId, "E2E Test ETF", $"DE{Guid.NewGuid():N}".Substring(0, 12), null, null, "EUR", null);
        db.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 5, 1), -1050m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);
        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            new DateTime(2025, 5, 1), -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 10m);
        securityPosting.SetGroup(groupId);
        var feePosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            new DateTime(2025, 5, 1), -30m, "Ordergebühr", null, null, SecurityPostingSubType.Fee);
        feePosting.SetGroup(groupId);
        var taxPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            new DateTime(2025, 5, 1), -20m, "Kapitalertragsteuer", null, null, SecurityPostingSubType.Tax);
        taxPosting.SetGroup(groupId);
        db.Postings.AddRange(bankPosting, securityPosting, feePosting, taxPosting);
        await db.SaveChangesAsync();

        return (securityPosting.Id, groupId, account.Id);
    }

    /// <summary>
    /// Happy path: the owner opens the card of an account-less security posting, clicks the ribbon action
    /// <c>Reverse</c> and is navigated to the reversal posting; the persisted group is fully counter-booked.
    /// </summary>
    [Fact]
    public async Task ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "reverse-security");
        var (securityPostingId, groupId, _) = await SeedSecurityReversalGroupAsync(user.Id);

        await page.GotoAsync($"/card/postings/{securityPostingId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Wait until the prerendered Blazor component is interactive, then click the mutating action exactly once.
        // The subsequent navigation wait correlates this single click with its server-side effect.
        await ClickReverseOnceAsync(page);
        try
        {
            await page.WaitForURLAsync(url =>
                    url.Contains("/card/postings/", StringComparison.Ordinal)
                    && !url.Contains(securityPostingId.ToString(), StringComparison.Ordinal),
                new() { Timeout = 15000 });
        }
        catch (TimeoutException ex)
        {
            var errors = await page.Locator(".error-msg").AllTextContentsAsync();
            throw new Xunit.Sdk.XunitException(
                $"The single Reverse click did not navigate to the reversal posting within 15s. Url: {page.Url}; page errors: {string.Join("|", errors)}",
                ex);
        }

        Assert.Contains("/card/postings/", page.Url, StringComparison.Ordinal);
        Assert.DoesNotContain(securityPostingId.ToString(), page.Url, StringComparison.Ordinal);
        var pageErrors = await page.Locator(".error-msg").AllTextContentsAsync();
        TestAssert.WithContext("no error may be shown after the successful reversal", () =>
            Assert.Empty(pageErrors));

        // Persisted effect: all original group members are reversed and counter-postings exist
        await using var db = CreateDbContext();
        var originals = await db.Postings.Where(p => p.GroupId == groupId).ToListAsync();
        Assert.Equal(4, originals.Count);
        Assert.All(originals, p => Assert.True(p.IsReversed));
        var originalIds = originals.Select(p => p.Id).ToArray();
        var reversals = await db.Postings
            .Where(p => p.ReversalForPostingId != null && originalIds.Contains(p.ReversalForPostingId.Value))
            .ToListAsync();
        Assert.Equal(4, reversals.Count);
        Assert.All(reversals, r => Assert.True(r.Amount > 0m));
        Assert.Single(reversals.Select(r => r.GroupId).Distinct());
    }

    /// <summary>
    /// Error case: an ungrouped savings plan actual report without any bank posting is rejected with an
    /// understandable message on the card — the UI stays on the posting and no partial reversal is persisted.
    /// </summary>
    [Fact]
    public async Task ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "reverse-savingsplan");

        Guid postingId;
        await using (var seedDb = CreateDbContext())
        {
            var savingsPlan = new SavingsPlan(user.Id, $"E2E Plan {Guid.NewGuid():N}", SavingsPlanType.Open, null, null, null);
            seedDb.SavingsPlans.Add(savingsPlan);
            var posting = new Posting(Guid.NewGuid(), PostingKind.SavingsPlan, null, null, savingsPlan.Id, null,
                new DateTime(2025, 7, 1), 1000m, "Istmeldung", null, null, null);
            posting.SetSavingsPlanSubType(SavingsPlanPostingSubType.ActualReport);
            // intentionally ungrouped: no bank posting exists anywhere
            seedDb.Postings.Add(posting);
            await seedDb.SaveChangesAsync();
            postingId = posting.Id;
        }

        await page.GotoAsync($"/card/postings/{postingId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Wait for real Blazor interactivity, click the mutating action exactly once, and correlate that
        // click with the validation error rendered by the server-side event handler.
        await ClickReverseOnceAsync(page);
        try
        {
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".error-msg").First)
                .ToBeVisibleAsync(new() { Timeout = 15000 });
        }
        catch (TimeoutException ex)
        {
            var bodyText = await page.Locator("body").InnerTextAsync();
            throw new Xunit.Sdk.XunitException(
                $"The single Reverse click did not render a validation error within 15s. Url: {page.Url}; body excerpt: {bodyText[..Math.Min(bodyText.Length, 500)]}",
                ex);
        }

        TestAssert.WithContext("the UI must stay on the original posting card", () =>
            Assert.Contains($"/card/postings/{postingId}", page.Url, StringComparison.Ordinal));

        // No partial reversal persisted: the original is unchanged and no reversal posting exists
        await using var db = CreateDbContext();
        var original = await db.Postings.SingleAsync(p => p.Id == postingId);
        Assert.False(original.IsReversed);
        Assert.Empty(await db.Postings.Where(p => p.ReversalForPostingId == postingId).ToListAsync());
    }

    /// <summary>
    /// Waits until <c>blazor.web.js</c> has replaced the prerendered component markers and then clicks the
    /// Reverse ribbon action exactly once. Clicking earlier is meaningless because the event has no component
    /// receiver; retrying later would repeat a potentially successful mutation.
    /// </summary>
    /// <param name="page">The Playwright page showing the posting detail card.</param>
    private static async Task ClickReverseOnceAsync(IPage page)
    {
        await WaitForBlazorInteractivityAsync(page);
        await page.Locator("#Reverse").ClickAsync(new() { Timeout = 10000 });
    }

    /// <summary>
    /// Replicates the documented Blazor interactivity detection without taking a dependency: pending prerendered
    /// components are represented by <c>&lt;!--bl-root--&gt;</c> (.NET 11+) or legacy typed
    /// <c>&lt;!--Blazor:{...}--&gt;</c> comments. The markers disappear only after the interactive renderer attached.
    /// </summary>
    /// <param name="page">The Playwright page whose Blazor interactivity is awaited.</param>
    private static async Task WaitForBlazorInteractivityAsync(IPage page)
    {
        const string script = """
            () => {
                const isPendingMarker = data => data === 'bl-root'
                    || (data.startsWith('Blazor:{')
                        && (data.includes('"type":"server"') || data.includes('"type":"webassembly"') || data.includes('"type":"auto"')));
                const hasPendingMarkers = node => {
                    for (let child = node.firstChild; child; child = child.nextSibling) {
                        if (child.nodeType === Node.COMMENT_NODE && isPendingMarker(child.nodeValue ?? '')) {
                            return true;
                        }
                        if (hasPendingMarkers(child)) {
                            return true;
                        }
                    }
                    return false;
                };
                return !hasPendingMarkers(document);
            }
            """;

        try
        {
            await page.WaitForFunctionAsync(script, null, new() { Timeout = 15000 });
        }
        catch (TimeoutException ex)
        {
            throw new Xunit.Sdk.XunitException($"The Blazor page did not become interactive within 15s. Url: {page.Url}", ex);
        }
    }

    private async Task<FinanceManager.Domain.Users.User> LoginNewUserAsync(IPage page, string prefix, bool isAdmin = false)
    {
        var username = $"{prefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        var user = await seeder.EnsureUserAsync(username, password, timeZoneId: "UTC", isAdmin: isAdmin);
        await auth.LoginAsync(username, password);
        return user;
    }
}
