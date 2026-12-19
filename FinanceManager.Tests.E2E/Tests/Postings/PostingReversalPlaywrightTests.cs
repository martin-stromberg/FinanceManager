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
    /// <c>Reverse</c>, confirms the central confirmation dialog and is navigated to the reversal posting;
    /// the persisted group is fully counter-booked. No mutation happens before the confirmation.
    /// </summary>
    [Fact]
    public async Task ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var (securityPostingId, groupId) = await LoginSeedAndOpenSecurityPostingCardAsync(page, "reverse-security");

        // Wait until the prerendered Blazor component is interactive, then click the mutating action exactly once:
        // the central confirmation dialog must open before any server-side mutation starts.
        await OpenReverseConfirmationAsync(page);
        await AssertConfirmationDialogGeometryAsync(page);
        await AssertConfirmationDialogIsModalAsync(page);

        // The dialog text must explain the created open statement draft in plain language, point the
        // way via the "Kontoauszug"/"Statement draft" button and must not use bookkeeping jargon.
        var messageText = await page.Locator("#confirm-message").InnerTextAsync();
        TestAssert.WithContext("the dialog text explains the created open statement draft in plain language", () =>
        {
            Assert.Matches("Kontoauszug|statement draft", messageText);
            Assert.Matches("verwerfen|discard", messageText);
            Assert.Matches("neu zuordnen|reassign", messageText);
            Assert.Matches("Schaltfläche|button", messageText);
            Assert.DoesNotContain("kontiert", messageText, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Gegenbuchungen", messageText, StringComparison.Ordinal);
            Assert.DoesNotContain("Buchungsgruppe", messageText, StringComparison.Ordinal);
            Assert.DoesNotContain("posting group", messageText, StringComparison.OrdinalIgnoreCase);
        });
        await CaptureAsync(page, "posting-reversal-confirmation-dialog");

        // While the dialog waits, nothing may have been reversed yet
        await using (var pendingDb = CreateDbContext())
        {
            var pendingOriginals = await pendingDb.Postings.Where(p => p.GroupId == groupId).ToListAsync(TestContext.Current.CancellationToken);
            TestAssert.WithContext("no reversal may start before the dialog is confirmed", () =>
                Assert.All(pendingOriginals, p => Assert.False(p.IsReversed)));
        }

        await ConfirmReverseDialogAsync(page);
        await WaitForReversalNavigationAsync(page, securityPostingId);

        Assert.Contains("/card/postings/", page.Url, StringComparison.Ordinal);
        Assert.DoesNotContain(securityPostingId.ToString(), page.Url, StringComparison.Ordinal);
        TestAssert.WithContext("the navigation URL carries the statement draft query parameter", () =>
            Assert.Contains("statementDraft=", page.Url, StringComparison.Ordinal));
        var pageErrors = await page.Locator(".error-msg").AllTextContentsAsync();
        TestAssert.WithContext("no error may be shown after the successful reversal", () =>
            Assert.Empty(pageErrors));

        // The linked statement-draft action is enabled on the freshly built reversal card
        await WaitForPostingCardLoadedAsync(page);
        var linkButton = page.Locator("button#OpenStatementDraft");
        await linkButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10000 });
        var linkDisabled = await linkButton.IsDisabledAsync();
        TestAssert.WithContext("the statement-draft link is offered after the reversal navigation", () =>
            Assert.False(linkDisabled));
        await CaptureAsync(page, "posting-reversal-confirmed-card");

        await AssertGroupFullyReversedAsync(groupId);
    }

    /// <summary>
    /// Link navigation: clicking <c>OpenStatementDraft</c> on the reversal posting navigates
    /// app-relatively to the statement-draft card of the server-created reversal draft; the draft
    /// shown is the one persisted by the reversal process (<c>OriginalFileName</c> REVERSAL_…).
    /// </summary>
    [Fact]
    public async Task ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var (securityPostingId, _) = await LoginSeedAndOpenSecurityPostingCardAsync(page, "reverse-draftlink");

        await OpenReverseConfirmationAsync(page);
        await ConfirmReverseDialogAsync(page);
        await WaitForReversalNavigationAsync(page, securityPostingId);
        await WaitForPostingCardLoadedAsync(page);

        // The draft id travels in the navigation URL — the link must target the same draft.
        var draftId = ExtractStatementDraftId(page.Url);
        TestAssert.WithContext($"the reversal URL carries a statement draft id. Url: {page.Url}", () =>
            Assert.NotEqual(Guid.Empty, draftId));

        // This second in-document navigation needs its own baseline captured immediately before the click.
        await BlazorServerSync.CaptureElementBaselineAsync(page, ".card-view", "__e2eStableCard");
        await page.Locator("button#OpenStatementDraft").ClickAsync(new() { Timeout = 10000 });
        await page.WaitForURLAsync(url => url.Contains("/card/statement-drafts/", StringComparison.Ordinal), new() { Timeout = 15000 });

        TestAssert.WithContext("the link navigates to the statement draft card of the same origin", () =>
        {
            Assert.Contains($"/card/statement-drafts/{draftId}", page.Url, StringComparison.Ordinal);
            Assert.StartsWith(_fixture.BaseUrl, page.Url, StringComparison.OrdinalIgnoreCase);
        });

        // The statement-draft card reaches its stable loaded state and shows the draft — navigation-safe:
        // the predecessor card must provably be left before the quiet interval counts.
        await BlazorServerSync.WaitForStableElementAsync(
            page,
            ".card-view",
            "__e2eStableCard",
            "The interactive statement-draft card did not reach a stable loaded state");

        // Target-specific content proof: the rendered draft card shows the unique booking text of the
        // seeded bank posting — the draft entry of the original posting — which pins the proof "shows
        // the draft" against the target page independently of the wait itself.
        try
        {
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".card-view").First)
                .ToContainTextAsync("ETF Kauf", new() { Timeout = 15000 });
        }
        catch (TimeoutException ex)
        {
            throw new Xunit.Sdk.XunitException(
                $"The statement-draft card does not show the draft entry text 'ETF Kauf' of the original bank posting. Url: {page.Url}",
                ex);
        }
        await CaptureAsync(page, "posting-reversal-statement-draft");

        // Database cross-check: the displayed draft is the one the server-side reversal created
        await using var db = CreateDbContext();
        var draft = await db.StatementDrafts.SingleOrDefaultAsync(d => d.Id == draftId, TestContext.Current.CancellationToken);
        TestAssert.WithContext("the linked draft exists and is the reversal-created one", () =>
        {
            Assert.NotNull(draft);
            Assert.StartsWith("REVERSAL_", draft!.OriginalFileName, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// Direct access without the query parameter: opening the reversal posting through its plain URL
    /// (list, search or bookmark) hides the <c>OpenStatementDraft</c> action completely — no error, no
    /// dead element and no unexplained visible blockage.
    /// </summary>
    [Fact]
    public async Task ReverseSecurityPosting_DirectAccessWithoutQueryParam_LinkIsHidden()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var (securityPostingId, _) = await LoginSeedAndOpenSecurityPostingCardAsync(page, "reverse-direct");

        await OpenReverseConfirmationAsync(page);
        await ConfirmReverseDialogAsync(page);
        await WaitForReversalNavigationAsync(page, securityPostingId);

        // Extract the reversal posting id from the navigation URL and reopen the card without the query parameter
        var reversalUrl = new Uri(page.Url);
        var reversalId = reversalUrl.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Last();
        await OpenPostingCardAsync(page, Guid.Parse(reversalId));
        await WaitForPostingCardLoadedAsync(page);

        var linkCount = await page.Locator("button#OpenStatementDraft").CountAsync();
        TestAssert.WithContext("without the query parameter the statement-draft link is not rendered at all", () =>
            Assert.Equal(0, linkCount));
        var pageErrors = await page.Locator(".error-msg").AllTextContentsAsync();
        TestAssert.WithContext("direct access without the parameter must not surface an error", () =>
            Assert.Empty(pageErrors));
    }

    /// <summary>
    /// Extracts the <c>statementDraft</c> query parameter of a reversal card URL; returns
    /// <see cref="Guid.Empty"/> when the parameter is missing or malformed.
    /// </summary>
    /// <param name="url">The absolute URL of the reversal posting card.</param>
    /// <returns>The parsed statement-draft id, or <see cref="Guid.Empty"/> when the parameter is missing or malformed.</returns>
    private static Guid ExtractStatementDraftId(string url)
    {
        var query = new Uri(url).Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2
                && string.Equals(parts[0], "statementDraft", StringComparison.Ordinal)
                && Guid.TryParse(Uri.UnescapeDataString(parts[1]), out var id))
            {
                return id;
            }
        }
        return Guid.Empty;
    }

    /// <summary>
    /// Non-reversible click: an ungrouped savings plan actual report without any bank posting keeps the
    /// <c>Reverse</c> action active; the click runs the click-time validation, so no confirmation dialog
    /// opens and no reverse call happens — the card immediately shows the understandable localized
    /// feedback instead. The UI stays on the posting and no partial reversal is persisted.
    /// </summary>
    [Fact]
    public async Task ReverseNonReversiblePosting_ShowsImmediateLocalizedFeedbackWithoutDialog()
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
            await seedDb.SaveChangesAsync(TestContext.Current.CancellationToken);
            postingId = posting.Id;
        }

        await OpenPostingCardAsync(page, postingId);

        // The action is active and clickable even though the posting is not reversible — no
        // tooltip-only permanent blockage. No navigation follows the click, so no baseline is needed.
        await WaitForPostingCardLoadedAsync(page);
        var reverseButton = page.Locator("#Reverse");
        var reverseDisabled = await reverseButton.IsDisabledAsync();
        TestAssert.WithContext("the Reverse action must stay active for a non-reversible posting", () =>
            Assert.False(reverseDisabled));
        await reverseButton.ClickAsync(new() { Timeout = 10000 });

        // The click-time validation rejects before any confirmation: immediate localized feedback on the card.
        var feedbackText = await WaitForReverseValidationFeedbackAsync(page, "the non-reversible posting");
        TestAssert.WithContext("the feedback is the understandable localized no-bank-draft message", () =>
        {
            Assert.Matches("kein Bankkonto|not linked to a bank account", feedbackText);
            Assert.DoesNotContain("Err_", feedbackText, StringComparison.Ordinal);
            Assert.DoesNotContain("Buchungsgruppe", feedbackText, StringComparison.Ordinal);
            Assert.DoesNotContain("posting group", feedbackText, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Abrechnungsgrundlage", feedbackText, StringComparison.Ordinal);
            Assert.DoesNotContain("settlement basis", feedbackText, StringComparison.OrdinalIgnoreCase);
        });
        var dialogCount = await page.Locator(".confirm-dialog").CountAsync();
        TestAssert.WithContext("no confirmation dialog may open for a non-reversible posting", () =>
            Assert.Equal(0, dialogCount));
        await CaptureAsync(page, "posting-reversal-not-reversible-feedback");

        TestAssert.WithContext("the UI must stay on the original posting card", () =>
            Assert.Contains($"/card/postings/{postingId}", page.Url, StringComparison.Ordinal));

        // No partial reversal persisted: the original is unchanged and no reversal posting exists
        await using var db = CreateDbContext();
        var original = await db.Postings.SingleAsync(p => p.Id == postingId, TestContext.Current.CancellationToken);
        Assert.False(original.IsReversed);
        Assert.Empty(await db.Postings.Where(p => p.ReversalForPostingId == postingId).ToListAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Already reversed: after a successful reversal the original posting is reopened — its
    /// <c>Reverse</c> action stays active (no tooltip-only permanent blockage); the click delivers the
    /// understandable localized already-reversed feedback immediately, without a confirmation dialog
    /// and without any further database mutation.
    /// </summary>
    [Fact]
    public async Task ReverseAlreadyReversedPosting_ShowsLocalizedFeedbackWithoutDialog()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var (securityPostingId, groupId) = await LoginSeedAndOpenSecurityPostingCardAsync(page, "reverse-already");

        // Reverse the posting successfully first
        await OpenReverseConfirmationAsync(page);
        await ConfirmReverseDialogAsync(page);
        await WaitForReversalNavigationAsync(page, securityPostingId);
        await AssertGroupFullyReversedAsync(groupId);

        // Reopen the now-reversed original posting
        await OpenPostingCardAsync(page, securityPostingId);
        await WaitForPostingCardLoadedAsync(page);
        var reverseButton = page.Locator("#Reverse");
        var reverseDisabled = await reverseButton.IsDisabledAsync();
        TestAssert.WithContext("the Reverse action must stay active for an already reversed posting", () =>
            Assert.False(reverseDisabled));
        await reverseButton.ClickAsync(new() { Timeout = 10000 });

        // Immediate localized feedback without dialog
        var feedbackText = await WaitForReverseValidationFeedbackAsync(page, "the already reversed posting");
        TestAssert.WithContext("the feedback is the understandable localized already-reversed message", () =>
        {
            Assert.Matches("bereits storniert|already been reversed", feedbackText);
            Assert.DoesNotContain("Err_", feedbackText, StringComparison.Ordinal);
        });
        var dialogCount = await page.Locator(".confirm-dialog").CountAsync();
        TestAssert.WithContext("no confirmation dialog may open for an already reversed posting", () =>
            Assert.Equal(0, dialogCount));
        TestAssert.WithContext("the UI must stay on the original posting card", () =>
            Assert.Contains($"/card/postings/{securityPostingId}", page.Url, StringComparison.Ordinal));
        await CaptureAsync(page, "posting-reversal-already-reversed-feedback");

        // No further mutation: the group stays exactly as the first reversal left it
        await AssertGroupFullyReversedAsync(groupId);
    }

    /// <summary>
    /// Cancel path: the user opens the reverse confirmation dialog and cancels it; the dialog disappears,
    /// URL and card stay unchanged and neither reversal markers nor counter-postings are persisted.
    /// </summary>
    [Fact]
    public async Task ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var (securityPostingId, groupId) = await LoginSeedAndOpenSecurityPostingCardAsync(page, "reverse-cancel");

        await OpenReverseConfirmationAsync(page);
        await CancelReverseDialogAsync(page);
        await CaptureAsync(page, "posting-reversal-cancelled-card");

        TestAssert.WithContext("the UI must stay on the original posting card after cancelling", () =>
            Assert.Contains($"/card/postings/{securityPostingId}", page.Url, StringComparison.Ordinal));
        var pageErrors = await page.Locator(".error-msg").AllTextContentsAsync();
        TestAssert.WithContext("cancelling must not surface an error", () => Assert.Empty(pageErrors));

        await AssertGroupUnchangedAsync(groupId);
    }

    /// <summary>
    /// Disabled confirmations: a user whose <c>ShowConfirmations</c> option is turned off clicks
    /// <c>Reverse</c>; no dialog appears and the reversal executes directly with the known navigation.
    /// </summary>
    [Fact]
    public async Task ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "reverse-noconfirm");
        await SetShowConfirmationsAsync(user.Id, false);
        var (securityPostingId, groupId) = await SeedAndOpenSecurityPostingCardAsync(page, user.Id);

        await WaitForPostingCardLoadedAsync(page);
        // No dialog wraps this click, so the navigation baseline is captured explicitly right before it.
        await BlazorServerSync.CaptureElementBaselineAsync(page, ".card-view", "__e2eStableCard");
        await page.Locator("#Reverse").ClickAsync(new() { Timeout = 10000 });

        await WaitForReversalNavigationAsync(page, securityPostingId);

        // Positive navigation synchronization has completed; a regression that still shows a dialog is visible now.
        Assert.Equal(0, await page.Locator(".confirm-dialog").CountAsync());

        // The statement-draft link is available even when the confirmation dialog was skipped
        TestAssert.WithContext("the navigation URL carries the statement draft query parameter", () =>
            Assert.Contains("statementDraft=", page.Url, StringComparison.Ordinal));
        await WaitForPostingCardLoadedAsync(page);
        var linkButton = page.Locator("button#OpenStatementDraft");
        await linkButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10000 });
        var linkDisabled = await linkButton.IsDisabledAsync();
        TestAssert.WithContext("the statement-draft link is offered without the dialog as well", () =>
            Assert.False(linkDisabled));

        await AssertGroupFullyReversedAsync(groupId);
    }

    /// <summary>
    /// Creates a fresh user, logs in through the UI, seeds the production-shaped security reversal group
    /// and opens the card of the account-less security posting.
    /// </summary>
    /// <param name="page">The Playwright page to drive.</param>
    /// <param name="userPrefix">Username prefix for the freshly seeded user.</param>
    /// <returns>The IDs of the security posting and the shared posting group.</returns>
    private async Task<(Guid securityPostingId, Guid groupId)> LoginSeedAndOpenSecurityPostingCardAsync(IPage page, string userPrefix)
    {
        var user = await LoginNewUserAsync(page, userPrefix);
        return await SeedAndOpenSecurityPostingCardAsync(page, user.Id);
    }

    /// <summary>
    /// Seeds the production-shaped security reversal group for an already logged-in user and opens the
    /// card of the account-less security posting.
    /// </summary>
    /// <param name="page">The Playwright page to drive.</param>
    /// <param name="ownerUserId">The user owning the seeded group.</param>
    /// <returns>The IDs of the security posting and the shared posting group.</returns>
    private async Task<(Guid securityPostingId, Guid groupId)> SeedAndOpenSecurityPostingCardAsync(IPage page, Guid ownerUserId)
    {
        var (securityPostingId, groupId, _) = await SeedSecurityReversalGroupAsync(ownerUserId);
        await OpenPostingCardAsync(page, securityPostingId);
        return (securityPostingId, groupId);
    }

    /// <summary>
    /// Navigates to a posting detail card and waits until the initial network traffic has settled.
    /// </summary>
    /// <param name="page">The Playwright page to drive.</param>
    /// <param name="postingId">The posting whose card is opened.</param>
    private static async Task OpenPostingCardAsync(IPage page, Guid postingId)
    {
        await page.GotoAsync($"/card/postings/{postingId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Waits until the browser leaves the original posting card towards the reversal posting. On timeout
    /// the failure message carries the current URL and the rendered validation errors for diagnosis.
    /// </summary>
    /// <param name="page">The Playwright page showing the posting detail card.</param>
    /// <param name="originalPostingId">The posting the reversal was triggered on; the URL must move away from it.</param>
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

    /// <summary>
    /// Waits until the click-time validation feedback becomes visible on the card and returns its text.
    /// On timeout the failure message carries the current URL and a body excerpt for diagnosis.
    /// </summary>
    /// <param name="page">The Playwright page showing the posting detail card.</param>
    /// <param name="caseDescription">Short description of the tested case, woven into the timeout diagnosis.</param>
    /// <returns>The rendered feedback text.</returns>
    private static async Task<string> WaitForReverseValidationFeedbackAsync(IPage page, string caseDescription)
    {
        try
        {
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".error-msg").First)
                .ToBeVisibleAsync(new() { Timeout = 15000 });
        }
        catch (TimeoutException ex)
        {
            var bodyText = await page.Locator("body").InnerTextAsync();
            throw new Xunit.Sdk.XunitException(
                $"The Reverse click on {caseDescription} did not render the localized feedback within 15s. Url: {page.Url}; body excerpt: {bodyText[..Math.Min(bodyText.Length, 500)]}",
                ex);
        }

        return await page.Locator(".error-msg").First.InnerTextAsync();
    }

    /// <summary>
    /// Asserts in the database that all members of the posting group are marked reversed and that a full
    /// set of positive counter-postings exists in one shared reversal group.
    /// </summary>
    /// <param name="groupId">The posting group of the original postings.</param>
    private async Task AssertGroupFullyReversedAsync(Guid groupId)
    {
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
    /// Asserts in the database that no member of the posting group is reversed and no counter-posting
    /// exists — the expected persisted state after a cancelled or rejected reversal.
    /// </summary>
    /// <param name="groupId">The posting group of the original postings.</param>
    private async Task AssertGroupUnchangedAsync(Guid groupId)
    {
        await using var db = CreateDbContext();
        var originals = await db.Postings.Where(p => p.GroupId == groupId).ToListAsync();
        Assert.Equal(4, originals.Count);
        Assert.All(originals, p => Assert.False(p.IsReversed));
        var originalIds = originals.Select(p => p.Id).ToArray();
        Assert.Empty(await db.Postings
            .Where(p => p.ReversalForPostingId != null && originalIds.Contains(p.ReversalForPostingId.Value))
            .ToListAsync());
    }

    /// <summary>
    /// Asserts that the open confirmation dialog is truly modal: its backdrop layer covers the complete
    /// viewport and probe points at the viewport edges — where sidebar and header controls live — hit the
    /// backdrop instead of the navigation surface. Regresses when the host is rendered inside a
    /// <c>backdrop-filter</c> container, because that confines the fixed layer to the panel bounds.
    /// </summary>
    /// <param name="page">The Playwright page showing the open confirmation dialog.</param>
    private static async Task AssertConfirmationDialogIsModalAsync(IPage page)
    {
        var result = await page.EvaluateAsync<string>(
            @"() => {
                const layer = document.querySelector('.confirm-dialog-layer');
                if (!layer) { return JSON.stringify({ modal: false, diagnostics: 'no .confirm-dialog-layer element found' }); }
                const rect = layer.getBoundingClientRect();
                const w = window.innerWidth, h = window.innerHeight;
                const coversViewport = rect.left <= 1 && rect.top <= 1 && rect.right >= w - 1 && rect.bottom >= h - 1;
                const probes = [[4, 4], [w - 4, 4], [4, h - 4], [w - 4, h - 4], [Math.round(w / 2), 4], [4, Math.round(h / 2)]];
                const hits = probes.map(([x, y]) => {
                    const el = document.elementFromPoint(x, y);
                    const blocked = el !== null && (el === layer || layer.contains(el));
                    return { x, y, blocked, tag: el ? el.tagName.toLowerCase() : 'none' };
                });
                const allBlocked = hits.every(p => p.blocked);
                const diagnostics = `layerRect={x:${Math.round(rect.x)},y:${Math.round(rect.y)},w:${Math.round(rect.width)},h:${Math.round(rect.height)}}; viewport=${w}x${h}; coversViewport=${coversViewport}; probes=${JSON.stringify(hits)}`;
                return JSON.stringify({ modal: coversViewport && allBlocked, diagnostics });
            }");
        var payload = System.Text.Json.JsonDocument.Parse(result).RootElement;
        var modal = payload.GetProperty("modal").GetBoolean();
        var diagnostics = payload.GetProperty("diagnostics").GetString();
        TestAssert.WithContext(diagnostics, () => Assert.True(modal));
    }

    /// <summary>
    /// Waits until the posting card reached its final interactive loaded state, clicks the Reverse
    /// ribbon action exactly once and waits for the central confirmation dialog. Clicking earlier is
    /// meaningless because the event has no component receiver; retrying later would repeat a mutation.
    /// </summary>
    /// <param name="page">The Playwright page showing the posting detail card.</param>
    private static async Task OpenReverseConfirmationAsync(IPage page)
    {
        await WaitForPostingCardLoadedAsync(page);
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

    /// <summary>
    /// Confirms the open confirmation dialog via its primary action button and waits until it disappears.
    /// Captures the navigation baseline of the current <c>.card-view</c> instance as the first step, so
    /// every dialog-confirmed reversal navigation necessarily carries a baseline for the subsequent
    /// navigation-safe stability wait — the coupling cannot be bypassed through this wrapper.
    /// </summary>
    /// <param name="page">The Playwright page showing the open confirmation dialog.</param>
    private static async Task ConfirmReverseDialogAsync(IPage page)
    {
        await BlazorServerSync.CaptureElementBaselineAsync(page, ".card-view", "__e2eStableCard");
        await page.Locator(".confirm-dialog-actions button:not(.secondary)").ClickAsync(new() { Timeout = 10000 });
        await page.Locator(".confirm-dialog").WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 10000 });
    }

    /// <summary>
    /// Cancels the open confirmation dialog via its secondary (cancel) button and waits until it disappears.
    /// </summary>
    /// <param name="page">The Playwright page showing the open confirmation dialog.</param>
    private static async Task CancelReverseDialogAsync(IPage page)
    {
        await page.Locator(".confirm-dialog-actions button.secondary").ClickAsync(new() { Timeout = 10000 });
        await page.Locator(".confirm-dialog").WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 10000 });
    }

    /// <summary>
    /// Asserts per bounding box that the confirmation dialog lies fully inside the viewport and that title,
    /// message, the action area and both buttons stay within the dialog bounds (tolerance 2 px).
    /// </summary>
    /// <param name="page">The Playwright page showing the open confirmation dialog.</param>
    private static async Task AssertConfirmationDialogGeometryAsync(IPage page)
    {
        var dialog = page.Locator(".confirm-dialog");
        var dialogBox = await dialog.BoundingBoxAsync();
        Assert.NotNull(dialogBox);
        var viewport = page.ViewportSize;
        Assert.NotNull(viewport);
        TestAssert.GreaterThanOrEqualTo(dialogBox!.X, -2f);
        TestAssert.GreaterThanOrEqualTo(dialogBox.Y, -2f);
        TestAssert.LessThanOrEqualTo(dialogBox.X + dialogBox.Width, viewport!.Width + 2f);
        TestAssert.LessThanOrEqualTo(dialogBox.Y + dialogBox.Height, viewport.Height + 2f);

        var innerSelectors = new[]
        {
            "#confirm-title",
            "#confirm-message",
            ".confirm-dialog-actions",
            ".confirm-dialog-actions button.secondary",
            ".confirm-dialog-actions button:not(.secondary)"
        };
        foreach (var selector in innerSelectors)
        {
            var box = await dialog.Locator(selector).BoundingBoxAsync();
            Assert.NotNull(box);
            TestAssert.WithContext($"{selector} must start inside the dialog", () =>
            {
                TestAssert.GreaterThanOrEqualTo(box!.X, dialogBox.X - 2f);
                TestAssert.GreaterThanOrEqualTo(box.Y, dialogBox.Y - 2f);
            });
            TestAssert.WithContext($"{selector} must end inside the dialog", () =>
            {
                TestAssert.LessThanOrEqualTo(box!.X + box.Width, dialogBox.X + dialogBox.Width + 2f);
                TestAssert.LessThanOrEqualTo(box.Y + box.Height, dialogBox.Y + dialogBox.Height + 2f);
            });
        }
    }

    /// <summary>
    /// Captures a full-page screenshot into the acceptance-shots output folder for the real acceptance review.
    /// </summary>
    /// <param name="page">The Playwright page to capture.</param>
    /// <param name="name">File name without extension.</param>
    private static async Task CaptureAsync(IPage page, string name)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "acceptance-shots");
        Directory.CreateDirectory(dir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"{name}.png"), FullPage = true });
    }

    /// <summary>
    /// Persists the <c>ShowConfirmations</c> user option directly in the SQLite test database. Must run
    /// before the first confirmation-relevant call of the user because the service caches the option per scope.
    /// </summary>
    /// <param name="userId">The user whose option is updated.</param>
    /// <param name="enabled">Whether confirmation dialogs should be shown.</param>
    private async Task SetShowConfirmationsAsync(Guid userId, bool enabled)
    {
        await using var db = CreateDbContext();
        var user = await db.Users.SingleAsync(u => u.Id == userId);
        user.SetShowConfirmations(enabled);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Waits until the interactive renderer attached — see <see cref="BlazorServerSync.WaitForBlazorInteractivityAsync"/>.
    /// </summary>
    /// <param name="page">The Playwright page whose Blazor interactivity is awaited.</param>
    private static Task WaitForBlazorInteractivityAsync(IPage page)
        => BlazorServerSync.WaitForBlazorInteractivityAsync(page);

    /// <summary>
    /// Waits until the posting card shows its final interactive loaded state: after the interactive
    /// renderer attached, the data-driven <c>.card-view</c> table — which <c>GenericCardPage</c> renders
    /// only when the card record is loaded and not in the loading branch — must be visible and the same
    /// element instance must stay continuously in the DOM for a short quiet interval. Interactivity or
    /// network idle alone do not prove this state: the first interactive render can still carry a
    /// <c>null</c> posting while the ribbon with <c>#Reverse</c> is already visible, so a click in that
    /// window is swallowed by the server-side guard without opening the dialog. The stability proof is
    /// state-based (element instance identity over a quiet interval), not a fixed delay.
    /// </summary>
    /// <param name="page">The Playwright page showing the posting detail card.</param>
    private static async Task WaitForPostingCardLoadedAsync(IPage page)
    {
        await WaitForBlazorInteractivityAsync(page);
        await page.Locator(".card-view").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await BlazorServerSync.WaitForStableElementAsync(
            page,
            ".card-view",
            "__e2eStableCard",
            "The interactive posting card did not reach a stable loaded state");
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
