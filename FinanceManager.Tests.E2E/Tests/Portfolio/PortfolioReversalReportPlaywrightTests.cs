using System.Globalization;
using FinanceManager.Domain.Reports;
using FinanceManager.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for Issue #740 (reversal semantics in the security analysis chain) on the real
/// portfolio analysis report page and the single-security card: silent elimination of consistent
/// reversal/correction pairs, the warning shown for inconsistent remnants, net-of-tax dividends and
/// realized gains that only count active lots, automatic exclusion of a reversed buy confirmed live
/// through the card ribbon, and the one-time counting of a preliminary buy replaced by a real statement.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class PortfolioReversalReportPlaywrightTests
{
    private const string CsvHeader17 =
        "\"Auftragskonto\";\"Buchungstag\";\"Valutadatum\";\"Buchungstext\";\"Verwendungszweck\";\"Glaeubiger ID\";\"Mandatsreferenz\";\"Kundenreferenz (End-to-End)\";\"Sammlerreferenz\";\"Lastschrift Ursprungsbetrag\";\"Auslagenersatz Ruecklastschrift\";\"Beguenstigter/Zahlungspflichtiger\";\"Kontonummer/IBAN\";\"BIC (SWIFT-Code)\";\"Betrag\";\"Waehrung\";\"Info\";\"Kategorie\"";

    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="PortfolioReversalReportPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public PortfolioReversalReportPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Reversing a production-shaped security buy live through the posting card's <c>Reverse</c>
    /// ribbon action and its confirmation dialog must make the position disappear from the portfolio
    /// report on the very next load - no separate cache-busting action is needed.
    /// </summary>
    [Fact]
    public async Task ReversedBuy_ShouldDisappearFromReport_WhenReversedInUi()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "portfolio-reversal-disappear");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        var (securityPostingId, _, _, _) = await seed.SeedSecurityReversalGroupAsync(user.Id);

        await OpenReportAsync(page);
        await using (var modal = await OpenInvestedCapitalPopoverAsync(page))
        {
            var rowCountBefore = await CountInvestedCapitalRowsAsync(modal.Modal, "E2E Test ETF");
            TestAssert.WithContext("the active buy must show as an invested-capital position before any reversal", () =>
                Assert.True(rowCountBefore > 0));
        }

        await page.GotoAsync($"/card/postings/{securityPostingId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await WaitForPostingCardLoadedAsync(page);
        await page.Locator("#Reverse").ClickAsync(new() { Timeout = 10000 });
        await page.Locator(".confirm-dialog").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10000 });
        await BlazorServerSync.CaptureElementBaselineAsync(page, ".card-view", "__e2eStableCard");
        await page.Locator(".confirm-dialog-actions button:not(.secondary)").ClickAsync(new() { Timeout = 10000 });
        await page.Locator(".confirm-dialog").WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 10000 });
        await page.WaitForURLAsync(
            url => url.Contains("/card/postings/", StringComparison.Ordinal) && !url.Contains($"/card/postings/{securityPostingId}", StringComparison.Ordinal),
            new() { Timeout = 15000 });

        await OpenReportAsync(page);
        await using (var modal = await OpenInvestedCapitalPopoverAsync(page))
        {
            var rowCountAfter = await CountInvestedCapitalRowsAsync(modal.Modal, "E2E Test ETF");
            TestAssert.WithContext("the reversed buy must no longer appear as an invested-capital position", () =>
                Assert.Equal(0, rowCountAfter));
        }

        Assert.Equal(0, await WarningNotice(page).CountAsync());
    }

    /// <summary>
    /// A faulty buy, its linked reversal and a corrected rebooking for the same security must leave
    /// exactly one active lot (the rebooking's) in the report, silently eliminated without a warning.
    /// </summary>
    [Fact]
    public async Task Report_ShouldShowOnlyRebookedPosition_WhenCorrectionChainExists()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "portfolio-reversal-correction");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        var bookingDate = CurrentYearPastDate(2, 10);
        // Faulty buy at a wrong price (800, excluded with its reversal) vs. the rebooking at the real price
        // (1000, active): same quantity on both, so only the total cost can prove which one survived.
        await seed.SeedCorrectionChainAsync(user.Id, bookingDate, quantity: 10m, amount: -1000m, faultyAmount: -800m);

        await OpenReportAsync(page);
        await using var modal = await OpenInvestedCapitalPopoverAsync(page);

        var correctionRowCount = await CountInvestedCapitalRowsAsync(modal.Modal, "E2E Correction ETF");
        TestAssert.WithContext("the security must appear exactly once in the invested-capital breakdown", () =>
            Assert.Equal(1, correctionRowCount));

        var quantities = await ExpandLotsAndReadQuantitiesAsync(modal.Modal, "E2E Correction ETF");
        var totalCosts = await ExpandLotsAndReadTotalCostsAsync(modal.Modal, "E2E Correction ETF");
        TestAssert.WithContext("only the rebooking's lot (10 units at 1000 total cost) may remain - the faulty buy (800) and its reversal must not leave a second lot", () =>
        {
            Assert.Single(quantities);
            Assert.Equal(10m, quantities[0]);
            Assert.Single(totalCosts);
            Assert.Equal(1000m, totalCosts[0]);
        });

        Assert.Equal(0, await WarningNotice(page).CountAsync());
        var infoNotice = InfoNotice(page);
        Assert.Equal(1, await infoNotice.CountAsync());
        var infoNoticeText = await infoNotice.InnerTextAsync();
        TestAssert.WithContext("exactly one buy pair (the faulty buy and its reversal) must be reported as eliminated", () =>
            Assert.Matches(@"(?i)(buy|kauf):\s*1\b", infoNoticeText));
    }

    /// <summary>
    /// A buy and an entirely unlinked negative-quantity counter-posting cannot be matched cleanly, so
    /// no position remains for the security and the inconsistency warning (not the silent info line) is
    /// shown with a working link to the security card; the warning box stays within the page container on
    /// both a desktop and a mobile viewport.
    /// </summary>
    [Fact]
    public async Task Report_ShouldShowWarningWithoutPosition_WhenReversalIsInconsistent()
    {
        await using var desktopSession = await _fixture.CreateSessionAsync();
        var desktopPage = desktopSession.Page;
        var desktopUser = await LoginNewUserAsync(desktopPage, "portfolio-reversal-defective-desktop");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        var desktopSecurityId = await seed.SeedDefectivePairAsync(desktopUser.Id, CurrentYearPastDate(3, 5));

        await OpenReportAsync(desktopPage);
        var desktopWarning = WarningNotice(desktopPage);
        await desktopWarning.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await using (var modal = await OpenInvestedCapitalPopoverAsync(desktopPage))
        {
            var defectiveRowCount = await CountInvestedCapitalRowsAsync(modal.Modal, "E2E Defective ETF");
            TestAssert.WithContext("an inconsistent, unlinked reversal must not leave a position", () =>
                Assert.Equal(0, defectiveRowCount));
        }

        var link = desktopWarning.Locator("table.portfolio-data-quality-table a").First;
        var href = await link.GetAttributeAsync("href");
        Assert.NotNull(href);
        TestAssert.WithContext($"the warning row must link to the affected security's card. href: {href}", () =>
            Assert.Contains("card/securities/", href, StringComparison.Ordinal));

        await link.ClickAsync();
        await desktopPage.WaitForURLAsync(url => url.Contains($"/card/securities/{desktopSecurityId}", StringComparison.OrdinalIgnoreCase), new() { Timeout = 15_000 });
        Assert.Contains($"/card/securities/{desktopSecurityId}", desktopPage.Url, StringComparison.OrdinalIgnoreCase);

        await OpenReportAsync(desktopPage);
        await AssertNoticeWithinContainerAsync(desktopPage, ".portfolio-data-quality-notice.warning:not(.portfolio-fx-quality-notice)", ".portfolio-report-page");

        await using var mobileSession = await _fixture.CreateMobileSessionAsync();
        var mobilePage = mobileSession.Page;
        var mobileUser = await LoginNewUserAsync(mobilePage, "portfolio-reversal-defective-mobile");
        await seed.SeedDefectivePairAsync(mobileUser.Id, CurrentYearPastDate(3, 5));

        await OpenReportAsync(mobilePage);
        await WarningNotice(mobilePage).WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await AssertNoticeWithinContainerAsync(mobilePage, ".portfolio-data-quality-notice.warning:not(.portfolio-fx-quality-notice)", ".portfolio-report-page");
    }

    /// <summary>
    /// The cashflow tile's dividend KPI must show the net amount (gross dividend minus the linked
    /// tax), and its explanation popover must mention the tax deduction.
    /// </summary>
    [Fact]
    public async Task CashflowTile_ShouldShowNetDividends_WhenTaxWasBooked()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "portfolio-reversal-net-dividend");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        await seed.SeedDividendWithTaxAsync(user.Id, CurrentYearPastDate(1, 20), dividendAmount: 100m, taxAmount: 25m);

        await OpenReportAsync(page);
        // Match only the net-dividends label (not any label merely containing "dividend"), so the test fails
        // if the KPI reverts to a gross-dividend label while still happening to report the net amount.
        const string netDividendLabelPattern = "netto-dividenden|net dividends";
        var netDividends = await GetKpiValueAsync(page, netDividendLabelPattern);
        TestAssert.WithContext("the dividend tile must show the net amount (100 gross minus 25 tax = 75), not the gross dividend", () =>
            Assert.Equal(75m, netDividends));

        var row = page.Locator($".portfolio-kpi-row:has(.portfolio-kpi-label:text-matches('{netDividendLabelPattern}', 'i'))");
        await row.Locator(".kpi-info-btn").ClickAsync();
        var modal = page.Locator(".kpi-explanation-modal");
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        var explanationText = await modal.Locator(".kpi-explanation-body").InnerTextAsync();
        TestAssert.WithContext("the dividend tile's explanation must mention the tax deduction", () =>
            Assert.Matches("steuer|tax", explanationText.ToLowerInvariant()));
    }

    /// <summary>
    /// After a correction chain (faulty buy excluded, only the rebooking active), the holding shown
    /// in the portfolio report's invested-capital breakdown must match the shares shown on the
    /// single-security card - both must reflect only the active lot.
    /// </summary>
    [Fact]
    public async Task SecurityPerformance_ShouldMatchReportHolding_WhenCorrectionChainExists()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "portfolio-reversal-cross-page");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        var bookingDate = CurrentYearPastDate(2, 15);
        var securityId = await seed.SeedCorrectionChainAsync(user.Id, bookingDate, quantity: 10m, amount: -1000m);

        await OpenReportAsync(page);
        decimal reportQuantity;
        await using (var modal = await OpenInvestedCapitalPopoverAsync(page))
        {
            var quantities = await ExpandLotsAndReadQuantitiesAsync(modal.Modal, "E2E Correction ETF");
            reportQuantity = Assert.Single(quantities);
        }

        await page.GotoAsync($"/card/securities/{securityId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var sharesRow = page.Locator(".rsw-row:has(.rsw-label:text-matches('anteile|shares', 'i'))");
        await sharesRow.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var sharesText = await sharesRow.Locator(".rsw-value").InnerTextAsync();
        var cardQuantity = ParseFlexibleDecimal(sharesText);

        TestAssert.WithContext($"the report's lot quantity ({reportQuantity}) and the security card's shares ({cardQuantity}) must match", () =>
            Assert.Equal(reportQuantity, cardQuantity));
    }

    /// <summary>
    /// A stored cache entry computed by a previous report-schema version must be ignored entirely
    /// (its content is not even valid report JSON); the report must recompute fresh and render correctly.
    /// </summary>
    [Fact]
    public async Task Report_ShouldIgnoreStoredReport_WhenCalculatedByPreviousVersion()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "portfolio-reversal-stale-cache");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        await seed.SeedSecurityReversalGroupAsync(user.Id);
        await SeedStaleCacheEntryAsync(user.Id);

        await OpenReportAsync(page);
        await using var modal = await OpenInvestedCapitalPopoverAsync(page);
        var rowCount = await CountInvestedCapitalRowsAsync(modal.Modal, "E2E Test ETF");
        TestAssert.WithContext("the report must recompute fresh instead of failing on or trusting the stale v7 cache entry", () =>
            Assert.True(rowCount > 0));
    }

    /// <summary>
    /// When a dividend-with-tax group is fully reversed (both postings individually linked and
    /// counter-booked) while another, active dividend group exists for the same security, the cashflow
    /// tile must reflect only the active group's net amount, and the depot-development card's current-year
    /// row must agree with that same figure (both are computed from the same resolved postings).
    /// </summary>
    [Fact]
    public async Task CashflowTile_ShouldIgnoreReversedDividend_WhenDividendGroupWasReversed()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "portfolio-reversal-reversed-dividend");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        var bookingDate = CurrentYearPastDate(1, 25);
        var securityId = await seed.SeedDividendWithTaxAsync(user.Id, bookingDate, dividendAmount: 200m, taxAmount: 50m, reversed: true);
        await seed.SeedDividendWithTaxAsync(user.Id, bookingDate, securityId: securityId, dividendAmount: 80m, taxAmount: 20m, reversed: false);

        await OpenReportAsync(page);
        var netDividends = await GetKpiValueAsync(page, "dividende|dividend");
        TestAssert.WithContext("only the active dividend group (80 - 20 = 60) may count; the reversed group (200 - 50) must be ignored", () =>
            Assert.Equal(60m, netDividends));

        var depotDevelopmentDividend = await GetDepotDevelopmentCurrentYearDividendAsync(page);
        TestAssert.WithContext("the depot-development card's current-year row must show the same net dividend as the cashflow tile", () =>
            Assert.Equal(netDividends, depotDevelopmentDividend));

        Assert.Equal(0, await WarningNotice(page).CountAsync());
        Assert.True(await InfoNotice(page).CountAsync() > 0);
    }

    /// <summary>
    /// A sell following a correction chain must realize its gain against the active (rebooked)
    /// lot's cost, never against the excluded faulty buy's cost - even though both buys are for the same
    /// security and quantity.
    /// </summary>
    [Fact]
    public async Task CashflowTile_ShouldShowRealizedGainOfActiveLots_WhenSellFollowsReversedBuy()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "portfolio-reversal-realized-gain");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        var buyDate = CurrentYearPastDate(1, 10);
        var sellDate = CurrentYearPastDate(2, 1);

        // Faulty buy at a wrong price (50/unit, excluded) vs. the rebooking at the real price (100/unit, active).
        var securityId = await seed.SeedCorrectionChainAsync(user.Id, buyDate, quantity: 10m, amount: -1000m, faultyAmount: -500m);
        await seed.SeedSellAsync(securityId, sellDate, quantity: 4m, amount: 480m);

        await OpenReportAsync(page);
        var realizedGains = await GetKpiValueAsync(page, "^realisiert|^realized");

        TestAssert.WithContext(
            "the realized gain of selling 4 units at 480 must use the active lot's cost (4 * 100 = 400, gain 80), " +
            "not the excluded faulty buy's cost (4 * 50 = 200, which would show a gain of 280)",
            () => Assert.Equal(80m, realizedGains));

        await using var modal = await OpenInvestedCapitalPopoverAsync(page);
        var remainingQuantities = await ExpandLotsAndReadQuantitiesAsync(modal.Modal, "E2E Correction ETF");
        TestAssert.WithContext("the structure breakdown must show the remaining 6 units (10 bought, 4 sold), not the gross 10 or a double-counted remainder", () =>
        {
            Assert.Single(remainingQuantities);
            Assert.Equal(6m, remainingQuantities[0]);
        });
    }

    /// <summary>
    /// When a real bank statement for a preliminary buy's account is booked through the actual
    /// upload/assignment/booking HTTP path - triggering <c>ReversePreliminaryPostingsAsync</c> and its
    /// warning - the position must appear exactly once afterwards, using the real booking's values, with
    /// no inconsistency reported.
    /// </summary>
    [Fact]
    public async Task Report_ShouldShowBuyOnceWithoutWarning_WhenPreliminaryBuyWasReplaced()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "portfolio-reversal-preliminary");
        var seed = new SecurityReversalSeedHelper(_fixture.DatabasePath);
        var bookingDate = CurrentYearPastDate(4, 1);
        var (accountId, securityId, iban, bankContactId) = await seed.SeedPreliminaryBuyAsync(user.Id, bookingDate, quantity: 5m, amount: -500m);

        await OpenReportAsync(page);
        await using (var modal = await OpenInvestedCapitalPopoverAsync(page))
        {
            var rowCountBefore = await CountInvestedCapitalRowsAsync(modal.Modal, "E2E Preliminary ETF");
            TestAssert.WithContext("the preliminary buy must count for now, before the real statement replaces it", () =>
                Assert.Equal(1, rowCountBefore));
        }

        var csv = CsvHeader17 + "\r\n"
            + $"\"{iban}\";\"{bookingDate:dd.MM.yy}\";\"{bookingDate:dd.MM.yy}\";\"Wertpapierkauf\";\"\";\"DE00ZZZ00000000000\";\"\";\"\";\"\";\"\";\"\";\"E2E Broker\";\"DE38500105175423366608\";\"INGDDEFFXXX\";\"-500,00\";\"EUR\";\"Umsatz gebucht\";\"\"\r\n";
        var upload = await BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(
            page, "api/statement-drafts/upload", "statement.csv", "text/csv", Encoding.UTF8.GetBytes(csv));
        Assert.NotNull(upload.FirstDraft);
        TestAssert.WithContext("the Auftragskonto IBAN must auto-detect the preliminary buy's account", () =>
            Assert.Equal(accountId, upload.FirstDraft!.DetectedAccountId));

        var draftId = upload.FirstDraft!.DraftId;
        var entryId = upload.FirstDraft!.Entries.Single().Id;

        await BrowserApiHelper.PostJsonAsync(page, $"api/statement-drafts/{draftId}/entries/{entryId}/contact", new StatementDraftSetContactRequest(bankContactId));
        await BrowserApiHelper.PostJsonAsync(page, $"api/statement-drafts/{draftId}/entries/{entryId}/security",
            new StatementDraftSetEntrySecurityRequest(securityId, SecurityTransactionType.Buy, 5m, null, null));

        var booked = await BookDraftAsync(page, draftId);
        TestAssert.WithContext(
            "booking must succeed by confirming the PRELIMINARY_POSTINGS_WILL_BE_REVERSED warning via the forced retry, " +
            "the established pattern this codebase already uses for warning confirmation during statement booking",
            () => Assert.True(booked.Success));

        await OpenReportAsync(page);
        await using var modalAfter = await OpenInvestedCapitalPopoverAsync(page);
        var rowCountAfter = await CountInvestedCapitalRowsAsync(modalAfter.Modal, "E2E Preliminary ETF");
        TestAssert.WithContext("the position must appear exactly once after the replacement, not twice", () =>
            Assert.Equal(1, rowCountAfter));

        var quantities = await ExpandLotsAndReadQuantitiesAsync(modalAfter.Modal, "E2E Preliminary ETF");
        TestAssert.WithContext("the single remaining lot must come from the real booking (5 units), not doubled with the preliminary one", () =>
        {
            Assert.Single(quantities);
            Assert.Equal(5m, quantities[0]);
        });

        Assert.Equal(0, await WarningNotice(page).CountAsync());
        Assert.True(await InfoNotice(page).CountAsync() > 0);
    }

    private async Task<FinanceManager.Domain.Users.User> LoginNewUserAsync(IPage page, string prefix)
    {
        var username = $"{prefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        var user = await seeder.EnsureUserAsync(username, password, timeZoneId: "UTC");
        await auth.LoginAsync(username, password);
        return user;
    }

    private static async Task OpenReportAsync(IPage page)
    {
        await page.GotoAsync("/portfolio/analysis-report");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator(".portfolio-tile-grid").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
    }

    private static async Task<DisposablePopover> OpenInvestedCapitalPopoverAsync(IPage page)
    {
        var infoButton = page.Locator(".portfolio-kpi-row:has(.portfolio-kpi-label:text-matches('investiert|invested', 'i')) .kpi-info-btn");
        await infoButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await infoButton.ClickAsync();
        var modal = page.Locator(".kpi-explanation-modal");
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        return new DisposablePopover(page, modal);
    }

    private static Task<int> CountInvestedCapitalRowsAsync(ILocator modal, string securityName)
        => modal.Locator(".kpi-invested-capital-accordion li", new() { HasText = securityName }).CountAsync();

    private static async Task<IReadOnlyList<decimal>> ExpandLotsAndReadQuantitiesAsync(ILocator modal, string securityName)
        => await ExpandLotsAndReadColumnAsync(modal, securityName, columnIndex: 1);

    /// <summary>Reads the "Total cost" column of each remaining lot for a security, which distinguishes a
    /// rebooking from a faulty buy of the same quantity but a different price.</summary>
    /// <param name="modal">The opened invested-capital explanation modal.</param>
    /// <param name="securityName">Name of the security whose accordion entry to expand and read.</param>
    /// <returns>The total cost of each remaining lot, in table row order.</returns>
    private static async Task<IReadOnlyList<decimal>> ExpandLotsAndReadTotalCostsAsync(ILocator modal, string securityName)
        => await ExpandLotsAndReadColumnAsync(modal, securityName, columnIndex: 3);

    private static async Task<IReadOnlyList<decimal>> ExpandLotsAndReadColumnAsync(ILocator modal, string securityName, int columnIndex)
    {
        var item = modal.Locator(".kpi-invested-capital-accordion li", new() { HasText = securityName }).First;
        var details = item.Locator("details");
        // The <details> element toggles open/closed on every click of its <summary>: only click when still
        // closed, so reading several columns of the same lot table in sequence does not collapse it again.
        if (await details.GetAttributeAsync("open") is null)
        {
            await item.Locator("summary").ClickAsync();
        }

        var rows = item.Locator("table.kpi-explanation-table tbody tr");
        var count = await rows.CountAsync();
        var values = new List<decimal>();
        for (var i = 0; i < count; i++)
        {
            var cellText = await rows.Nth(i).Locator("td").Nth(columnIndex).InnerTextAsync();
            values.Add(ParseFlexibleDecimal(cellText));
        }

        return values;
    }

    private static ILocator WarningNotice(IPage page) => page.Locator(".portfolio-data-quality-notice.warning:not(.portfolio-fx-quality-notice)");

    private static ILocator InfoNotice(IPage page) => page.Locator(".portfolio-data-quality-notice.info:not(.portfolio-fx-quality-notice)");

    private static async Task<decimal> GetKpiValueAsync(IPage page, string labelPattern)
    {
        var row = page.Locator($".portfolio-kpi-row:has(.portfolio-kpi-label:text-matches('{labelPattern}', 'i'))");
        await row.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var valueText = await row.Locator(".portfolio-kpi-value").InnerTextAsync();
        return ParseFlexibleDecimal(valueText);
    }

    /// <summary>Reads the net-dividend cell of the depot-development card's current-year ("YTD") row,
    /// in the default year-start-value yield basis under which that column is always rendered.</summary>
    /// <param name="page">The report page, already loaded.</param>
    /// <returns>The current year's net dividend, rounded to whole currency units as displayed.</returns>
    private static async Task<decimal> GetDepotDevelopmentCurrentYearDividendAsync(IPage page)
    {
        var row = page.Locator(".portfolio-dev-table tbody tr", new() { HasText = DateTime.UtcNow.Year.ToString(CultureInfo.InvariantCulture) });
        await row.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var cellText = await row.Locator("td.dev-col-dividend").InnerTextAsync();
        return ParseFlexibleDecimal(cellText);
    }

    private static async Task AssertNoticeWithinContainerAsync(IPage page, string innerSelector, string containerSelector)
    {
        var containerBox = await page.Locator(containerSelector).BoundingBoxAsync();
        Assert.NotNull(containerBox);
        var innerBox = await page.Locator(innerSelector).BoundingBoxAsync();
        Assert.NotNull(innerBox);

        TestAssert.WithContext($"{innerSelector} must start inside {containerSelector}", () =>
        {
            TestAssert.GreaterThanOrEqualTo(innerBox!.X, containerBox!.X - 2f);
            TestAssert.GreaterThanOrEqualTo(innerBox.Y, containerBox.Y - 2f);
        });
        TestAssert.WithContext($"{innerSelector} must end inside {containerSelector}", () =>
        {
            TestAssert.LessThanOrEqualTo(innerBox!.X + innerBox.Width, containerBox!.X + containerBox.Width + 2f);
        });
    }

    private async Task SeedStaleCacheEntryAsync(Guid ownerUserId)
    {
        await using var db = CreateDbContext();
        var cacheKey = $"portfolio-analysis-report-{ownerUserId:N}";
        db.ReportCacheEntries.Add(new ReportCacheEntry(ownerUserId, cacheKey, "STALE-V7-PLACEHOLDER-NOT-VALID-JSON", "7", needsRefresh: false, DateTime.UtcNow.AddDays(30)));
        await db.SaveChangesAsync();
    }

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_fixture.DatabasePath}")
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<BookingResult> BookDraftAsync(IPage page, Guid draftId)
    {
        var result = await BrowserApiHelper.PostWithStatusAsync<BookingResult>(page, $"api/statement-drafts/{draftId}/book?forceWarnings=false");
        if (result.Status == 428)
        {
            result = await BrowserApiHelper.PostWithStatusAsync<BookingResult>(page, $"api/statement-drafts/{draftId}/book?forceWarnings=true");
        }

        Assert.Equal(200, result.Status);
        Assert.NotNull(result.Value);
        return result.Value!;
    }

    private static async Task WaitForPostingCardLoadedAsync(IPage page)
    {
        await BlazorServerSync.WaitForBlazorInteractivityAsync(page);
        await page.Locator(".card-view").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30000 });
        await BlazorServerSync.WaitForStableElementAsync(
            page,
            ".card-view",
            "__e2eStableCard",
            "The interactive posting card did not reach a stable loaded state");
    }

    /// <summary>
    /// A date in the current calendar year that is guaranteed to lie in the past (or today), for figures the
    /// report only aggregates for the current year (dividends, realized gains). Early in the year, the
    /// requested month/day may not have occurred yet; in that case today's date is used instead, so the
    /// booking never falls in the future regardless of when the test runs.
    /// </summary>
    /// <param name="month">Month of the date.</param>
    /// <param name="day">Day of the date.</param>
    /// <returns>The computed date, clamped to today if it would otherwise be in the future.</returns>
    private static DateTime CurrentYearPastDate(int month, int day)
    {
        var today = DateTime.UtcNow.Date;
        var candidate = new DateTime(today.Year, month, day);
        return candidate <= today ? candidate : today;
    }

    /// <summary>
    /// Parses a decimal rendered by the UI regardless of whether the active culture used a comma or a dot
    /// as the decimal separator.
    /// </summary>
    /// <param name="text">The rendered text to parse.</param>
    /// <returns>The parsed value.</returns>
    private static decimal ParseFlexibleDecimal(string text)
    {
        var cleaned = new string(text.Trim().Where(c => char.IsDigit(c) || c is '.' or ',' or '-').ToArray());
        var decimalSeparator = cleaned.LastIndexOf(',') > cleaned.LastIndexOf('.') ? ',' : '.';
        var normalized = new System.Text.StringBuilder();
        foreach (var c in cleaned)
        {
            if (c == decimalSeparator)
            {
                normalized.Append('.');
            }
            else if (c is not ('.' or ','))
            {
                normalized.Append(c);
            }
        }

        return decimal.Parse(normalized.ToString(), CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Wraps an open KPI explanation popover so a <c>using</c> block closes it deterministically via its
    /// close button, leaving the page in a clean state for whatever the test does next.
    /// </summary>
    private sealed class DisposablePopover : IAsyncDisposable
    {
        private readonly IPage _page;

        /// <summary>
        /// Initializes a new instance of the <see cref="DisposablePopover"/> class.
        /// </summary>
        /// <param name="page">The page the popover is open on.</param>
        /// <param name="modal">The open popover's modal locator.</param>
        public DisposablePopover(IPage page, ILocator modal)
        {
            _page = page;
            Modal = modal;
        }

        /// <summary>The open popover's modal locator.</summary>
        public ILocator Modal { get; }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await Modal.Locator(".kpi-explanation-header button").ClickAsync(new() { Timeout = 5000 });
            await Modal.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 5000 });
        }
    }
}
