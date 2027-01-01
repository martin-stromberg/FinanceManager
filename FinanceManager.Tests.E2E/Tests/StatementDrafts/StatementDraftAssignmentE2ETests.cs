using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>Exercises credit card assignment and historical account validation through the real UI.</summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class StatementDraftAssignmentE2ETests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>Creates the browser acceptance suite.</summary>
    /// <param name="fixture">Real host and browser fixture.</param>
    public StatementDraftAssignmentE2ETests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Offers eligible drafts, persists the selected card, and books its entries through the parent.</summary>
    [Fact]
    public async Task AssignCreditCard_ShouldPersistAndBookIndirectly_WhenSelectedThroughRibbon()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var seed = await SeedAsync(page, false);
        await page.GotoAsync($"/card/statement-drafts/entries/{seed.EntryId}?draftId={seed.ParentId}");
        await page.Locator("button#AssignStatement").ClickAsync();
        var overlay = page.Locator(".assign-statement-overlay");
        await Assertions.Expect(overlay).ToBeVisibleAsync();
        var select = overlay.Locator("select");
        Assert.Equal(3, await select.Locator("option").CountAsync());
        await Assertions.Expect(select).ToContainTextAsync("assignment-card.csv");
        await Assertions.Expect(select).ToContainTextAsync("assignment-accountless.csv");
        var names = await select.InnerTextAsync();
        Assert.DoesNotContain("assignment-parent.csv", names);
        Assert.DoesNotContain("assignment-giro.csv", names);
        Assert.DoesNotContain("assignment-savings.csv", names);
        var bounds = await overlay.BoundingBoxAsync();
        Assert.NotNull(bounds);
        foreach (var element in await overlay.Locator("h3, label, select, button").AllAsync())
        {
            var childBounds = await element.BoundingBoxAsync();
            Assert.NotNull(childBounds);
            Assert.True(childBounds.X >= bounds.X && childBounds.Y >= bounds.Y);
            Assert.True(childBounds.X + childBounds.Width <= bounds.X + bounds.Width + 1);
            Assert.True(childBounds.Y + childBounds.Height <= bounds.Y + bounds.Height + 1);
        }
        await CaptureAsync(page, "candidates");
        await select.SelectOptionAsync(seed.CardId.ToString());
        await overlay.Locator("button.btn-primary").ClickAsync();
        await Assertions.Expect(overlay).ToBeHiddenAsync();
        await page.ReloadAsync();
        await Assertions.Expect(page.Locator("button#OpenAssignedStatement")).ToBeVisibleAsync();
        await using (var db = CreateContext())
        {
            Assert.Equal(seed.CardId, (await db.StatementDraftEntries.SingleAsync(e => e.Id == seed.EntryId, TestContext.Current.CancellationToken)).SplitDraftId);
        }
        await CaptureAsync(page, "saved-assignment");
        await page.GotoAsync($"/card/statement-drafts/{seed.ParentId}");
        await page.Locator("button#Validate").ClickAsync();
        await Assertions.Expect(page.Locator(".validation-result-status")).ToContainTextAsync(new System.Text.RegularExpressions.Regex("All entries are bookable|Alle Einträge sind buchbar", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        await page.Locator("button#Book").ClickAsync();
        await page.WaitForURLAsync(url => !url.Contains(seed.ParentId.ToString()), new() { Timeout = 15000 });
        await Assertions.Expect(page.Locator(".list-page-title")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".list-loading-note")).ToHaveCountAsync(0);
        var overview = page.Locator(".generic-list-table-wrap");
        await Assertions.Expect(overview).ToContainTextAsync("assignment-accountless.csv");
        await Assertions.Expect(overview).ToContainTextAsync("assignment-giro.csv");
        await Assertions.Expect(overview).ToContainTextAsync("assignment-savings.csv");
        await Assertions.Expect(overview).Not.ToContainTextAsync("assignment-parent.csv");
        await Assertions.Expect(overview).Not.ToContainTextAsync("assignment-card.csv");
        await CaptureAsync(page, "booking-success");
        await using var verify = CreateContext();
        Assert.Equal(StatementDraftStatus.Committed, (await verify.StatementDrafts.SingleAsync(d => d.Id == seed.ParentId, TestContext.Current.CancellationToken)).Status);
        Assert.Equal(StatementDraftStatus.Committed, (await verify.StatementDrafts.SingleAsync(d => d.Id == seed.CardId, TestContext.Current.CancellationToken)).Status);
        Assert.NotEmpty(await verify.Postings.Where(p => p.AccountId == seed.AccountId).ToListAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>Refuses an already persisted non-card association during validation and booking.</summary>
    [Fact]
    public async Task ValidateAndBook_ShouldRefuseHistoricalNonCardAssignment_WhenContactIsOrdinary()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var seed = await SeedAsync(page, true);
        await page.GotoAsync($"/card/statement-drafts/{seed.ParentId}");
        await page.Locator("button#Validate").ClickAsync();
        await Assertions.Expect(page.Locator("body")).ToContainTextAsync(new System.Text.RegularExpressions.Regex("The assigned statement must have no bank account or a credit card account[.]|Der zugeordnete Kontoauszug darf nur ohne Bankkonto oder mit einem Kreditkartenkonto verwendet werden[.]", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        await CaptureAsync(page, "historical-validation");
        await page.Locator("button#Book").ClickAsync();
        await Assertions.Expect(page.Locator(".validation-result-status")).ToBeVisibleAsync();
        Assert.Contains(seed.ParentId.ToString(), page.Url, StringComparison.Ordinal);
        await using var db = CreateContext();
        Assert.Empty(await db.Postings.Where(p => p.AccountId == seed.AccountId).ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal(StatementDraftStatus.Draft, (await db.StatementDrafts.SingleAsync(d => d.Id == seed.ParentId, TestContext.Current.CancellationToken)).Status);
        await CaptureAsync(page, "historical-book-refused");
    }

    private async Task<(Guid ParentId, Guid EntryId, Guid CardId, Guid AccountId)> SeedAsync(IPage page, bool historical)
    {
        var username = $"assignment-{Guid.NewGuid():N}";
        var user = await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, "Secret123");
        await new AuthGateway(page, _fixture.BaseUrl).LoginAsync(username, "Secret123");
        await using var db = CreateContext();
        var bank = new Contact(user.Id, "Assignment Bank", ContactType.Bank, null, null);
        var merchant = new Contact(user.Id, "Assignment Merchant", ContactType.Organization, null, null);
        var intermediary = new Contact(user.Id, "Assignment Card Issuer", ContactType.Organization, null, null, true);
        db.Contacts.AddRange(bank, merchant, intermediary);
        var giro = new Account(user.Id, AccountType.Giro, "Assignment Giro", null, bank.Id);
        var card = new Account(user.Id, AccountType.CreditCard, "Assignment Card", null, bank.Id);
        var savings = new Account(user.Id, AccountType.Savings, "Assignment Savings", null, bank.Id);
        db.Accounts.AddRange(giro, card, savings);
        var parent = new StatementDraft(user.Id, "assignment-parent.csv", null, null);
        parent.SetDetectedAccount(giro.Id);
        var entry = parent.AddEntry(DateTime.Today, -10m, "Card settlement", null, null, "EUR", null, false);
        entry.MarkAccounted(historical ? merchant.Id : intermediary.Id);
        var child = new StatementDraft(user.Id, "assignment-card.csv", null, null);
        child.SetDetectedAccount(historical ? savings.Id : card.Id);
        child.AddEntry(DateTime.Today, -10m, "Card purchase", null, null, "EUR", null, false).MarkAccounted(merchant.Id);
        var free = new StatementDraft(user.Id, "assignment-accountless.csv", null, null);
        var giroDraft = new StatementDraft(user.Id, "assignment-giro.csv", null, null);
        giroDraft.SetDetectedAccount(giro.Id);
        var savingsDraft = new StatementDraft(user.Id, "assignment-savings.csv", null, null);
        savingsDraft.SetDetectedAccount(savings.Id);
        if (historical)
        {
            entry.AssignSplitDraft(child.Id);
        }
        db.StatementDrafts.AddRange(parent, child, free, giroDraft, savingsDraft);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (parent.Id, entry.Id, child.Id, giro.Id);
    }

    private AppDbContext CreateContext() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={_fixture.DatabasePath}").Options);

    private static async Task CaptureAsync(IPage page, string name)
    {
        var directory = Path.Combine(Directory.GetCurrentDirectory(), "artifacts", "issue-732");
        Directory.CreateDirectory(directory);
        await page.ScreenshotAsync(new() { Path = Path.Combine(directory, name + ".png"), FullPage = true });
    }
}




