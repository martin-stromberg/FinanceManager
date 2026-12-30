using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace FinanceManager.Tests.E2E.Tests.Accounts;

/// <summary>
/// Visual evidence and responsive geometry coverage of the reconciliation user interface (task 173).
/// Every required state is captured full-page on desktop (1280 px) and mobile (390 × 844) with dark
/// system color-scheme emulation. Dark is the product's only theme, explicitly confirmed by the user on
/// 2026-12-29; the capture helper additionally asserts the fixed dark-mode document class, the emulated
/// media query and actually dark/light effective page colors. Assertions use bounding boxes,
/// horizontal-overflow state and computed font/contrast values rather than fragile pixel-perfect
/// comparisons; the PNG files are the review evidence for the later manual visual acceptance.
/// </summary>
public sealed class AccountReconciliationVisualEvidenceTests :
    IClassFixture<ReconciliationUpgradeLifecycleFixture>,
    IClassFixture<ReconciliationVisualIntegrityFixture>,
    IClassFixture<ReconciliationVisualFailureFixture>
{
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(90);

    private readonly ReconciliationUpgradeLifecycleFixture _lifecycleFixture;
    private readonly ReconciliationVisualIntegrityFixture _integrityFixture;
    private readonly ReconciliationVisualFailureFixture _failureFixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountReconciliationVisualEvidenceTests"/> class.
    /// </summary>
    /// <param name="lifecycleFixture">Fixture des Upgrade-Lebenszyklus für die Browserprüfung.</param>
    /// <param name="integrityFixture">Fixture des Integritätsszenarios für die Browserprüfung.</param>
    /// <param name="failureFixture">Fixture des Fehler-Wiederaufbau-Szenarios für die Browserprüfung.</param>
    public AccountReconciliationVisualEvidenceTests(
        ReconciliationUpgradeLifecycleFixture lifecycleFixture,
        ReconciliationVisualIntegrityFixture integrityFixture,
        ReconciliationVisualFailureFixture failureFixture)
    {
        _lifecycleFixture = lifecycleFixture;
        _integrityFixture = integrityFixture;
        _failureFixture = failureFixture;
    }

    /// <summary>Genuine completion notification of the finished upgrade run.</summary>
    [Fact]
    public async Task CompletionNotification_ShouldCaptureResponsiveMatrix_WithoutOverflowOrUnreadableText()
    {
        await WaitForLifecycleRunAsync();
        await ReconciliationVisualEvidence.CaptureResponsiveDarkEvidenceAsync(
            _lifecycleFixture,
            LegacyDatabaseBuilder.LegacyUsername,
            LegacyDatabaseBuilder.LegacyPassword,
            "completion-notification",
            relativeUrl: null,
            async page =>
            {
                var text = await page.Locator("body").InnerTextAsync();
                Assert.Contains("Account reconciliation completed", text);
                Assert.Contains("Corrected balances", text);
                await ReconciliationVisualEvidence.AssertNotificationGeometryAsync(page, "Account reconciliation completed");
            });
    }

    /// <summary>Genuine divergence notification emitted by the running integrity monitor.</summary>
    [Fact]
    public async Task DivergenceNotification_ShouldCaptureResponsiveMatrix_WithoutOverflowOrUnreadableText()
    {
        await ReconciliationVisualEvidence.CaptureResponsiveDarkEvidenceAsync(
            _integrityFixture.Inner,
            LegacyDatabaseBuilder.LegacyUsername,
            LegacyDatabaseBuilder.LegacyPassword,
            "divergence-notification",
            relativeUrl: null,
            async page =>
            {
                var text = await page.Locator("body").InnerTextAsync();
                Assert.Contains("Account integrity deviation", text);
                Assert.Contains("No data was changed", text);
                await ReconciliationVisualEvidence.AssertNotificationGeometryAsync(page, "Account integrity deviation");
            });
    }

    /// <summary>Genuine failure notification of the documented correction-rejection scenario.</summary>
    [Fact]
    public async Task FailureNotification_ShouldCaptureResponsiveMatrix_WithoutOverflowOrUnreadableText()
    {
        await ReconciliationVisualEvidence.CaptureResponsiveDarkEvidenceAsync(
            _failureFixture.Inner,
            LegacyDatabaseBuilder.LegacyUsername,
            LegacyDatabaseBuilder.LegacyPassword,
            "failure-notification",
            relativeUrl: null,
            async page =>
            {
                var text = await page.Locator("body").InnerTextAsync();
                Assert.Contains("Account reconciliation failed", text);
                Assert.Contains("will continue on the next application start", text);
                await ReconciliationVisualEvidence.AssertNotificationGeometryAsync(page, "Account reconciliation failed");
            });
    }

    /// <summary>Read-only protocol list with correction summaries and real rows.</summary>
    [Fact]
    public async Task ProtocolList_ShouldCaptureResponsiveMatrix_WithoutHorizontalOverflow()
    {
        await WaitForLifecycleRunAsync();
        await ReconciliationVisualEvidence.CaptureResponsiveDarkEvidenceAsync(
            _lifecycleFixture,
            LegacyDatabaseBuilder.LegacyUsername,
            LegacyDatabaseBuilder.LegacyPassword,
            "protocol-list",
            "list/accounts/reconciliation",
            async page =>
            {
                await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(page, $"fmVisualProtocolList{Guid.NewGuid():N}");
                var text = await page.Locator("body").InnerTextAsync();
                Assert.Contains("GiroLegacy", text);
                Assert.Contains(ReconciliationUpgradeLifecycleFixture.MixedAccountName, text);
                Assert.Contains("Corrected period values", text);
                Assert.Equal(0, await page.Locator("#New, #Save, #Delete").CountAsync());
                await ReconciliationVisualEvidence.AssertProtocolGeometryAsync(page);
            });
    }

    /// <summary>Period details of the mixed-deviation account, including wrong/missing/surplus/unreadable evidence.</summary>
    [Fact]
    public async Task PeriodDetails_ShouldCaptureResponsiveMatrix_WithoutHorizontalOverflow()
    {
        var ct = TestContext.Current.CancellationToken;
        await WaitForLifecycleRunAsync();
        var entryId = await GetMixedEntryIdAsync(ct);

        await ReconciliationVisualEvidence.CaptureResponsiveDarkEvidenceAsync(
            _lifecycleFixture,
            LegacyDatabaseBuilder.LegacyUsername,
            LegacyDatabaseBuilder.LegacyPassword,
            "period-details",
            $"list/accounts/reconciliation/{entryId}",
            async page =>
            {
                await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(page, $"fmVisualPeriodDetails{Guid.NewGuid():N}");
                var text = await page.Locator("body").InnerTextAsync();
                Assert.Contains("Missing", text);
                Assert.Contains("Wrong amount", text);
                Assert.Contains("Surplus", text);
                Assert.Contains("Unreadable", text);
                // The mixed-deviation account contributes at least one real row per deviation kind;
                // exact corrected amounts are covered by the protocol tests of task 171.
                Assert.True(text.Contains("150.00", StringComparison.Ordinal) || text.Contains("111.00", StringComparison.Ordinal) || text.Contains("not-a-number", StringComparison.Ordinal),
                    "At least one seeded amount or raw unreadable evidence of the mixed account must remain visible end-to-end.");
                await ReconciliationVisualEvidence.AssertProtocolGeometryAsync(page);
            });
    }

    /// <summary>Understandable empty state of a post-bootstrap user for whom no run exists.</summary>
    [Fact]
    public async Task EmptyState_ShouldCaptureResponsiveMatrix_WithoutHorizontalOverflow()
    {
        var ct = TestContext.Current.CancellationToken;
        await WaitForLifecycleRunAsync();
        var username = $"visual-empty-{Guid.NewGuid():N}";
        const string password = "NoRecon1!";
        var user = await new TestUserSeeder(_lifecycleFixture.DatabasePath).EnsureUserAsync(username, password, timeZoneId: "UTC");
        await using (var db = ReconciliationE2eDatabase.CreateContext(_lifecycleFixture.DatabasePath))
        {
            (await db.Users.SingleAsync(u => u.Id == user.Id, ct)).SetPreferredLanguage("en");
            await db.SaveChangesAsync(ct);
        }

        await ReconciliationVisualEvidence.CaptureResponsiveDarkEvidenceAsync(
            _lifecycleFixture,
            username,
            password,
            "empty-state",
            "list/accounts/reconciliation",
            async page =>
            {
                await ReconciliationBrowserFlow.WaitForStableProtocolTableAsync(page, $"fmVisualEmpty{Guid.NewGuid():N}");
                var text = await page.Locator("body").InnerTextAsync();
                Assert.Contains("No reconciliation was required for this user.", text);
                Assert.DoesNotContain("Accounts checked", text);
                Assert.DoesNotContain("GiroLegacy", text);
                await ReconciliationVisualEvidence.AssertProtocolGeometryAsync(page);
            });
    }

    private async Task WaitForLifecycleRunAsync()
    {
        await ReconciliationE2eDatabase.WaitForRunAsync(
            _lifecycleFixture.DatabasePath,
            _lifecycleFixture.LegacyContent!.UserId,
            r => r.Status == AccountReconciliationStatus.Completed,
            RunTimeout,
            TestContext.Current.CancellationToken);
    }

    private async Task<Guid> GetMixedEntryIdAsync(CancellationToken ct)
    {
        await using var db = ReconciliationE2eDatabase.CreateContext(_lifecycleFixture.DatabasePath);
        var entry = await db.AccountReconciliationEntries.AsNoTracking()
            .Where(e => e.OwnerUserId == _lifecycleFixture.LegacyContent!.UserId && e.AccountName == ReconciliationUpgradeLifecycleFixture.MixedAccountName)
            .OrderBy(e => e.CapturedUtc)
            .FirstOrDefaultAsync(ct);
        Assert.NotNull(entry);
        Assert.True(entry!.MissingAggregateCount > 0);
        Assert.True(entry.WrongAggregateCount > 0);
        Assert.True(entry.SurplusAggregateCount > 0);
        Assert.True(entry.UnreadableAggregateCount > 0);
        return entry.Id;
    }
}
