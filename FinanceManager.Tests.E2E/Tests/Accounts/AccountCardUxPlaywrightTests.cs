using FinanceManager.Shared.Dtos.HomeKpi;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end coverage of the reworked bank-account card UX (issue #620): the master-data panel
/// renders attribute rows with icons and info text, the side column hosts the key-figure and
/// symbol info boxes, and the monthly income/expense chart shows legend and year-to-date totals.
/// Type changes to or from the rule-bound <see cref="AccountType.CreditCard"/> type are guarded by
/// a confirmation dialog (confirm applies, cancel aborts without an update call), unbound type
/// changes save directly, the symbol info box opens a context menu with view/upload/standard-symbol
/// actions, a new unsaved account shows no info boxes, and an account without postings renders the
/// defined empty states.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class AccountCardUxPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountCardUxPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public AccountCardUxPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Happy path of acceptance scenario 1: an existing account with seeded postings renders the
    /// reworked card — 7 attribute cells in the fixed row layout with the sprite icon inside the
    /// field box, both info boxes (titleless key-figure box with balance and month delta, centered
    /// symbol box) and the twelve-month single-series chart inside a titled panel with icon and
    /// total tiles (including a negative net month rendering a red bar below the zero line).
    /// </summary>
    [Fact]
    public async Task AccountCard_ShowsEnrichedLayout()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-layout");
        var seeder = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);

        var now = DateTime.UtcNow;
        // The chart window is the twelve months of the reference year (January -> previous year).
        var refYear = now.Month == 1 ? now.Year - 1 : now.Year;
        var current = now;
        var previous = new DateTime(now.Year, now.Month, 1, 12, 0, 0, DateTimeKind.Utc).AddMonths(-1);
        var negativeNetMonth = new DateTime(refYear, now.Month == 1 ? 6 : 1, 15, 12, 0, 0, DateTimeKind.Utc);
        var priorYear = new DateTime(refYear - 1, 6, 15, 12, 0, 0, DateTimeKind.Utc);
        var account = await seeder.CreateAccountWithBalanceAsync(
            $"UX Konto {Guid.NewGuid():N}", "DE00 1000", AccountType.Giro, 1_234.56m, "UX Bank",
            postings:
            [
                new AccountsApiSeedHelper.SeededPosting(current, 100m),
                new AccountsApiSeedHelper.SeededPosting(current, -40m),
                new AccountsApiSeedHelper.SeededPosting(previous, 200m),
                new AccountsApiSeedHelper.SeededPosting(previous, -50m),
                // A month whose net sum is negative produces a red bar in the lower half-row.
                new AccountsApiSeedHelper.SeededPosting(negativeNetMonth, -300m),
                // Prior-year income activates the "vs. previous year" comparison info on the totals.
                new AccountsApiSeedHelper.SeededPosting(priorYear, 400m)
            ]);

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Row layout: 7 fields (no balance field — it lives in the key-figure box), each cell's
        // sprite icon sits inside the .card-field-wrap input box next to the editor.
        var cells = page.Locator("td.card-row-cell");
        await Microsoft.Playwright.Assertions.Expect(cells).ToHaveCountAsync(7, new() { Timeout = 15_000 });
        (await page.Locator(".card-field-wrap svg.card-field-icon").CountAsync()).Should().Be(7);
        (await page.Locator(".card-cell-label svg.card-field-icon").CountAsync()).Should().Be(0,
            "the field icon must sit inside the input box, not beside the label");

        // Geometric assertion: the icon is fully contained in its field box.
        var wrapBox = await page.Locator(".card-field-wrap").First.BoundingBoxAsync();
        var iconBox = await page.Locator(".card-field-wrap svg.card-field-icon").First.BoundingBoxAsync();
        wrapBox.Should().NotBeNull();
        iconBox.Should().NotBeNull();
        iconBox!.X.Should().BeGreaterThanOrEqualTo(wrapBox!.X);
        iconBox.Y.Should().BeGreaterThanOrEqualTo(wrapBox.Y);
        (iconBox.X + iconBox.Width).Should().BeLessThanOrEqualTo(wrapBox.X + wrapBox.Width + 1);
        (iconBox.Y + iconBox.Height).Should().BeLessThanOrEqualTo(wrapBox.Y + wrapBox.Height + 1);

        // Info boxes: titleless key-figure box (balance + delta info) and centered symbol box.
        var boxes = page.Locator("section.card-infobox");
        await Microsoft.Playwright.Assertions.Expect(boxes).ToHaveCountAsync(2, new() { Timeout = 15_000 });
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".card-infobox-main").First).ToBeVisibleAsync();
        await Microsoft.Playwright.Assertions.Expect(page.Locator("button.symbol-btn").First).ToBeVisibleAsync();
        (await page.Locator("section.card-infobox h5.card-infobox-title").CountAsync()).Should().Be(1,
            "only the symbol box keeps a title — the key-figure box is titleless");

        // Single-series year chart inside a panel: header icon + title, twelve month labels,
        // no legend, totals rendered as highlighted tiles with icons and prior-year info.
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".aggregate-chart-wrapper.panel .chart-panel")).ToHaveCountAsync(1, new() { Timeout = 15_000 });
        (await page.Locator(".chart-panel-header .chart-title-icon use").GetAttributeAsync("href")).Should().Be("icons/sprite.svg#chart");
        (await page.Locator(".chart-panel-header .chart-title").TextContentAsync()).Should().NotBeNullOrWhiteSpace();
        (await page.Locator(".chart-legend").CountAsync()).Should().Be(0,
            "the single-series year chart renders no legend");
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".labels-row .lbl")).ToHaveCountAsync(12);
        (await page.Locator(".bar-row.pos .bar").CountAsync()).Should().Be(12);
        (await page.Locator(".bar-row.neg .bar").CountAsync()).Should().Be(12);

        // The seeded negative-net month must produce exactly one bar with real height in the
        // lower half-row (red bar below the zero line).
        var nonZeroNegBars = await page.Locator(".bar-row.neg .bar").EvaluateAllAsync<int>(
            "els => els.filter(e => !(e.getAttribute('style') || '').includes('height:0px')).length");
        nonZeroNegBars.Should().Be(1);

        var totals = page.Locator(".chart-totals .chart-total");
        await Microsoft.Playwright.Assertions.Expect(totals).ToHaveCountAsync(2);
        (await page.Locator(".chart-total .total-icon use").CountAsync()).Should().Be(2);
        (await totals.First.Locator(".total-info").TextContentAsync()).Should().Contain("%",
            "prior-year postings activate the percentage comparison info on the totals");

        // Geometric containment assertions (bounding-box pattern as in the standard-symbol
        // dialog check): the bar track lies fully inside the chart panel, every totals tile
        // inside the chart wrapper and every field box inside its own table cell.
        await AssertAllContainedAsync(page, ".chart-panel", ".bars-track");
        await AssertAllContainedAsync(page, ".aggregate-chart-wrapper", ".chart-total");
        await AssertPairwiseContainedAsync(page, "td.card-row-cell", ".card-field-wrap");

        await CaptureAsync(page, "s620-account-card-enriched-layout");

        // Mobile viewport: the info-box side column must wrap below the panel (flex-wrap layout),
        // and the chart must fit the container without a scrollbar (thin-bars instead of scroll).
        await page.SetViewportSizeAsync(480, 900);
        await page.WaitForTimeoutAsync(500);
        var mainPanelBox = await page.Locator("table.card-table, .card-panel").First.BoundingBoxAsync();
        var infoBoxColumn = await page.Locator("section.card-infobox").First.BoundingBoxAsync();
        mainPanelBox.Should().NotBeNull();
        infoBoxColumn.Should().NotBeNull();
        infoBoxColumn!.Y.Should().BeGreaterThan(mainPanelBox!.Y,
            "on narrow viewports the info boxes must wrap below the master-data panel");
        (await page.Locator(".bars-scroll").CountAsync()).Should().Be(0,
            "the scrollable bar track was removed — narrow widths thin the bars instead");
        var chartOverflow = await page.Locator(".chart").EvaluateAsync<int>("el => el.scrollWidth - el.clientWidth");
        chartOverflow.Should().BeLessThanOrEqualTo(0,
            "the twelve-month chart must fit the narrow container without horizontal overflow");
        var trackOverflow = await page.Locator(".bars-track").EvaluateAsync<int>("el => el.scrollWidth - el.clientWidth");
        trackOverflow.Should().BeLessThanOrEqualTo(0,
            "the bar track itself must not overflow its container on narrow widths");

        // Below 30rem container width the thin-bars container query hides every second bar
        // cell — fewer than the twelve month positions stay visible.
        var visibleBarCells = await page.Locator(".bar-row.pos .bar-cell").EvaluateAllAsync<int>(
            "els => els.filter(e => e.getBoundingClientRect().width > 0).length");
        visibleBarCells.Should().BeLessThan(12,
            "the container query must thin the month cells on a 480px viewport");

        // The same geometric containment assertions hold on the narrow viewport.
        await AssertAllContainedAsync(page, ".chart-panel", ".bars-track");
        await AssertAllContainedAsync(page, ".aggregate-chart-wrapper", ".chart-total");
        await AssertPairwiseContainedAsync(page, "td.card-row-cell", ".card-field-wrap");

        await CaptureAsync(page, "s620-account-card-enriched-layout-mobile");
        await page.SetViewportSizeAsync(1280, 900);
    }

    /// <summary>
    /// Scenario 2: changing Giro→CreditCard and saving opens the rule-bound-type confirmation
    /// dialog; confirming sends the update with the confirmation flag and the card reflects the
    /// new type.
    /// </summary>
    [Fact]
    public async Task AccountCard_TypeChangeToCreditCard_ConfirmsAndPersists()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-type-confirm");
        var seeder = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var account = await seeder.CreateAccountWithBalanceAsync(
            $"Typ Konto {Guid.NewGuid():N}", "DE00 2000", AccountType.Giro, 0m, "UX Bank");

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // The type field lives in the fixed cell order (row 1, right) — enum option labels are
        // localized, so select CreditCard (member index 2) by position.
        var typeSelect = page.Locator("td.card-row-cell").Nth(1).Locator("select.card-input");
        await typeSelect.Locator("option").Nth(2).WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15_000 });
        await typeSelect.SelectOptionAsync(new SelectOptionValue { Index = 2 });

        await page.Locator("button#Save").ClickAsync();

        // The confirmation dialog must appear and carry a warning severity class.
        var dialog = page.Locator(".confirm-dialog");
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        (await dialog.GetAttributeAsync("class")).Should().Contain("confirm-severity-warning");
        (await page.Locator("#confirm-title").TextContentAsync()).Should().NotBeNullOrWhiteSpace();
        (await page.Locator("#confirm-message").TextContentAsync()).Should().NotBeNullOrWhiteSpace();

        await CaptureAsync(page, "s620-account-card-confirm-dialog");

        await dialog.Locator(".confirm-dialog-actions .btn.btn-primary").ClickAsync();

        var saved = await PollAccountTypeAsync(page, account.AccountId, AccountType.CreditCard);
        saved.Should().Be(AccountType.CreditCard,
            $"confirming the dialog must persist the rule-bound type change (page errors: {string.Join("|", await page.Locator(".error-msg").AllTextContentsAsync())})");
        (await typeSelect.EvaluateAsync<int>("el => el.selectedIndex")).Should().Be(2);

        await CaptureAsync(page, "s620-account-card-type-creditcard-confirmed");
    }

    /// <summary>
    /// Scenario 4: cancelling the confirmation dialog skips the update entirely — the persisted
    /// type stays Giro and the pending change survives (Save stays enabled, reset is possible).
    /// </summary>
    [Fact]
    public async Task AccountCard_TypeChangeToCreditCard_Cancel_SkipsSave()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-type-cancel");
        var seeder = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var account = await seeder.CreateAccountWithBalanceAsync(
            $"Typ Konto {Guid.NewGuid():N}", "DE00 3000", AccountType.Giro, 0m, "UX Bank");

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var typeSelect = page.Locator("td.card-row-cell").Nth(1).Locator("select.card-input");
        await typeSelect.Locator("option").Nth(2).WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15_000 });
        await typeSelect.SelectOptionAsync(new SelectOptionValue { Index = 2 });

        await page.Locator("button#Save").ClickAsync();
        var dialog = page.Locator(".confirm-dialog");
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await dialog.Locator(".confirm-dialog-actions .btn.secondary").ClickAsync();
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 10_000 });

        // Give a potential (unwanted) update a moment, then verify the type is unchanged.
        await page.WaitForTimeoutAsync(1_000);
        var dto = await BrowserApiHelper.GetJsonAsync<AccountDto>(page, $"/api/accounts/{account.AccountId}");
        dto!.Type.Should().Be(AccountType.Giro);
        await Microsoft.Playwright.Assertions.Expect(page.Locator("button#Save")).ToBeEnabledAsync();
    }

    /// <summary>
    /// Scenario 3: changing Giro→Savings needs no confirmation — Save persists the type directly
    /// and no dialog ever appears.
    /// </summary>
    [Fact]
    public async Task AccountCard_TypeChangeToSavings_NoConfirmation()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-type-savings");
        var seeder = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var account = await seeder.CreateAccountWithBalanceAsync(
            $"Typ Konto {Guid.NewGuid():N}", "DE00 4000", AccountType.Giro, 0m, "UX Bank");

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var typeSelect = page.Locator("td.card-row-cell").Nth(1).Locator("select.card-input");
        await typeSelect.Locator("option").Nth(1).WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15_000 });
        await typeSelect.SelectOptionAsync(new SelectOptionValue { Index = 1 });

        await page.Locator("button#Save").ClickAsync();

        var saved = await PollAccountTypeAsync(page, account.AccountId, AccountType.Savings);
        saved.Should().Be(AccountType.Savings);
        (await page.Locator(".confirm-dialog").CountAsync()).Should().Be(0);
    }

    /// <summary>
    /// Scenario 5 (standard symbol): the symbol box context menu opens the standard-symbol picker
    /// overlay (content kept inside the dialog); picking a catalog entry assigns the fixed catalog
    /// id as <c>SymbolAttachmentId</c> and the box renders the symbol through
    /// <c>api/attachments/{id}/download</c>.
    /// </summary>
    [Fact]
    public async Task AccountCard_StandardSymbol_AssignsCatalogId()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-standard");
        var seeder = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var account = await seeder.CreateAccountWithBalanceAsync(
            $"Symbol Konto {Guid.NewGuid():N}", "DE00 5000", AccountType.Giro, 0m, "UX Bank");

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.Locator("button.symbol-btn").ClickAsync();
        await page.Locator(".symbol-menu .menu-item:has(use[href='icons/sprite.svg#image'])")
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await CaptureAsync(page, "s620-account-card-symbol-menu");
        await page.Locator(".symbol-menu .menu-item:has(use[href='icons/sprite.svg#image'])").ClickAsync();

        var dialog = page.Locator(".split-dialog:has(.standard-symbol-grid)");
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var items = page.Locator(".standard-symbol-grid .standard-symbol-item");
        (await items.CountAsync()).Should().Be(6);
        await CaptureAsync(page, "s620-account-card-standard-picker");

        // Geometric assertion: the picker grid must be fully contained in the overlay dialog.
        var dialogBox = await dialog.BoundingBoxAsync();
        var gridBox = await page.Locator(".standard-symbol-grid").BoundingBoxAsync();
        dialogBox.Should().NotBeNull();
        gridBox.Should().NotBeNull();
        gridBox!.X.Should().BeGreaterThanOrEqualTo(dialogBox!.X);
        gridBox.Y.Should().BeGreaterThanOrEqualTo(dialogBox.Y);
        (gridBox.X + gridBox.Width).Should().BeLessThanOrEqualTo(dialogBox.X + dialogBox.Width + 1);
        (gridBox.Y + gridBox.Height).Should().BeLessThanOrEqualTo(dialogBox.Y + dialogBox.Height + 1);

        var catalogId = FinanceManager.Shared.StandardSymbolCatalog.Entries[0].Id;
        await items.First.ClickAsync();

        // The picked catalog id is assigned and the box renders the symbol image via the shared path.
        var symbolImg = page.Locator("button.symbol-btn img");
        await symbolImg.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        (await symbolImg.GetAttributeAsync("src")).Should().Contain($"api/attachments/{catalogId}/download");

        var dto = await BrowserApiHelper.GetJsonAsync<AccountDto>(page, $"/api/accounts/{account.AccountId}");
        dto!.SymbolAttachmentId.Should().Be(catalogId);

        await CaptureAsync(page, "s620-account-card-standard-symbol");
    }

    /// <summary>
    /// Scenario 5 (view + upload): with a symbol assigned, "View" opens the preview overlay at
    /// full size; "Upload image" forwards the picked file through the symbol upload flow and the
    /// box shows the freshly uploaded attachment.
    /// </summary>
    [Fact]
    public async Task AccountCard_SymbolMenu_ViewAndUpload()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-view-upload");
        var seeder = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var account = await seeder.CreateAccountWithBalanceAsync(
            $"Symbol Konto {Guid.NewGuid():N}", "DE00 6000", AccountType.Giro, 0m, "UX Bank");

        // Assign a standard symbol first so the "View" menu entry exists.
        var catalogId = FinanceManager.Shared.StandardSymbolCatalog.Entries[0].Id;
        var assign = await BrowserApiHelper.PostWithStatusAsync<object>(
            page, $"/api/accounts/{account.AccountId}/symbol/{catalogId}");
        assign.Status.Should().Be(204);

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator("button.symbol-btn img").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        // View → preview overlay with the large image inside the dialog.
        await page.Locator("button.symbol-btn").ClickAsync();
        await page.Locator(".symbol-menu .menu-item:has(use[href='icons/sprite.svg#search'])").ClickAsync();
        var preview = page.Locator(".split-dialog .symbol-preview img");
        await preview.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        (await preview.GetAttributeAsync("src")).Should().Contain($"api/attachments/{catalogId}/download");
        var previewBox = await preview.BoundingBoxAsync();
        previewBox.Should().NotBeNull();
        previewBox!.Width.Should().BeGreaterThan(64); // larger than the 64px box thumbnail
        await CaptureAsync(page, "s620-account-card-symbol-preview");
        await page.Locator(".split-dialog .icon-btn").First.ClickAsync();

        // Upload → hidden InputFile in the menu forwards the file through the symbol flow.
        var tempFile = await WriteTempPngAsync();
        try
        {
            await page.Locator("button.symbol-btn").ClickAsync();
            var fileInput = page.Locator(".symbol-menu input[type='file']");
            await fileInput.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 10_000 });
            await fileInput.SetInputFilesAsync(tempFile);

            // After upload + assign + reload the box shows the new (non-catalog) attachment id.
            var symbolImg = page.Locator("button.symbol-btn img");
            await symbolImg.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            string? src = null;
            for (var attempt = 0; attempt < 30 && (src is null || src.Contains(catalogId.ToString())); attempt++)
            {
                await page.WaitForTimeoutAsync(500);
                src = await symbolImg.GetAttributeAsync("src");
            }
            src.Should().Contain("api/attachments/");
            src.Should().NotContain(catalogId.ToString());
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }

        await CaptureAsync(page, "s620-account-card-symbol-uploaded");
    }

    /// <summary>
    /// Scenario 6: the new-account card renders the editable panel but no info boxes; saving with
    /// a chosen (unbound) type creates the account and lands on its card.
    /// </summary>
    [Fact]
    public async Task AccountCard_New_NoInfoBoxes_SavesType()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-new");

        await BrowserApiHelper.PostJsonAsync<ContactCreateRequest, ContactDto>(
            page, "/api/contacts", new ContactCreateRequest("UX Neu Bank", ContactType.Bank, null, null, false));

        await page.GotoAsync("/card/accounts/new");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cells = page.Locator("td.card-row-cell");
        await Microsoft.Playwright.Assertions.Expect(cells).ToHaveCountAsync(7, new() { Timeout = 15_000 });
        (await page.Locator("section.card-infobox").CountAsync()).Should().Be(0);

        var accountName = $"UX Neu {Guid.NewGuid():N}";
        await page.Locator("td.card-row-cell")
            .Filter(new() { Has = page.Locator(".card-cell-label").Filter(new() { HasText = "Name" }) })
            .Locator("input.card-input")
            .FillAsync(accountName);
        await page.Locator("td.card-row-cell")
            .Filter(new() { Has = page.Locator(".card-cell-label").Filter(new() { HasText = "IBAN" }) })
            .Locator("input.card-input")
            .FillAsync("DE50700500000007882999");
        var typeSelect = cells.Nth(1).Locator("select.card-input");
        await typeSelect.Locator("option").Nth(1).WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15_000 });
        await typeSelect.SelectOptionAsync(new SelectOptionValue { Index = 1 });

        var contactInput = cells.Nth(3).Locator("input.card-input");
        await contactInput.FillAsync("UX Neu Bank");
        var lookupItem = page.Locator(".lookup-item").Filter(new() { HasText = "UX Neu Bank" }).First;
        await lookupItem.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await lookupItem.ClickAsync();

        await page.Locator("button#Save").ClickAsync();
        await page.WaitForURLAsync(url => url.Contains("/card/accounts/") && !url.Contains("/new"), new() { Timeout = 15_000 });

        var idSegment = page.Url.Split("/card/accounts/")[1].Split('?', '/')[0];
        var dto = await BrowserApiHelper.GetJsonAsync<AccountDto>(page, $"/api/accounts/{idSegment}");
        dto.Should().NotBeNull();
        dto!.Type.Should().Be(AccountType.Savings);

        await CaptureAsync(page, "s620-account-card-new-saved");
    }

    /// <summary>
    /// Scenario 7: an account without postings shows the defined empty states — the key-figure box
    /// still displays the balance with a "no comparison data" info text (no percentage) and the
    /// year chart renders its fixed twelve-month window with all bars at zero height (the window
    /// always renders, so the former <c>nodata</c> placeholder does not apply here).
    /// </summary>
    [Fact]
    public async Task AccountCard_NoPostings_ShowsDefinedEmptyStates()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-empty");
        var seeder = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var account = await seeder.CreateAccountWithBalanceAsync(
            $"Leer Konto {Guid.NewGuid():N}", "DE00 7000", AccountType.Giro, 250m, "UX Bank");

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Key-figure box: balance still shown, info text holds the defined no-comparison state
        // (non-empty, without a percentage).
        var main = page.Locator(".card-infobox-main").First;
        await main.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        (await main.TextContentAsync()).Should().Contain("250");
        var info = page.Locator(".card-infobox-info").First;
        (await info.TextContentAsync()).Should().NotBeNullOrWhiteSpace();
        (await info.TextContentAsync()).Should().NotContain("%");

        // Chart: the twelve-month window still renders (no nodata placeholder), every bar is
        // zero-height and the totals exist without prior-year comparison info.
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".labels-row .lbl")).ToHaveCountAsync(12, new() { Timeout = 15_000 });
        var nonZeroBars = await page.Locator(".bar").EvaluateAllAsync<int>(
            "els => els.filter(e => !(e.getAttribute('style') || '').includes('height:0px')).length");
        nonZeroBars.Should().Be(0);
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".chart-total")).ToHaveCountAsync(2);
        (await page.Locator(".chart-total .total-info").CountAsync()).Should().Be(0,
            "without prior-year data the totals must not show a percentage comparison");

        await CaptureAsync(page, "s620-account-card-empty-state");
    }

    /// <summary>
    /// Regression guard for the card-page redesign (review recommendation): other card types and
    /// the home page must be unaffected — a contact card keeps the legacy flat layout (no
    /// <c>td.card-row-cell</c> cells, no typed info boxes) and the home page still renders its
    /// KPI grid.
    /// </summary>
    [Fact]
    public async Task OtherCards_And_HomePage_UnaffectedByCardRedesign()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var user = await LoginNewUserAsync(page, "acc-ux-regression");
        var seeder = new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id);
        var contactId = await seeder.CreateBankContactAsync($"Reg Bank {Guid.NewGuid():N}");

        await page.GotoAsync($"/card/contacts/{contactId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.Locator("table.card-table").WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15_000 });
        (await page.Locator("td.card-row-cell").CountAsync()).Should().Be(0,
            "contact cards must keep the legacy flat th/td layout — row cells are account-specific");
        (await page.Locator("section.card-infobox").CountAsync()).Should().Be(0,
            "the typed info boxes are account-specific and must not appear on contact cards");

        // A fresh user has no KPI tiles — seed an aggregate chart KPI so the thin-bars
        // regression assertion has a chart to measure.
        await BrowserApiHelper.PostJsonAsync<HomeKpiCreateRequest, HomeKpiDto>(
            page, "/api/home-kpis",
            new HomeKpiCreateRequest(HomeKpiKind.Predefined, null, HomeKpiPredefined.AccountsAggregates, null, HomeKpiDisplayMode.TotalOnly, 0));

        await page.GotoAsync("/");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        // Home.razor wraps HomeKpiGrid in its own .kpi-grid container — two elements match.
        await page.Locator(".kpi-grid").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        // The KPI charts share the thin-bars mode: no scrollable track and no horizontal overflow.
        (await page.Locator(".bars-scroll").CountAsync()).Should().Be(0);
        await page.Locator(".kpi-grid .chart").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var kpiOverflow = await page.Locator(".kpi-grid .chart").EvaluateAllAsync<int>(
            "els => els.filter(e => e.scrollWidth > e.clientWidth).length");
        kpiOverflow.Should().Be(0, "KPI charts must fit their tiles without horizontal overflow");
    }

    /// <summary>
    /// Asserts that every element matching <paramref name="innerSelector"/> lies fully inside the
    /// (single) element matching <paramref name="outerSelector"/> — bounding-box containment in
    /// the pattern used by the standard-symbol dialog check.
    /// </summary>
    /// <param name="page">The Playwright page.</param>
    /// <param name="outerSelector">Selector of the single containing element.</param>
    /// <param name="innerSelector">Selector of the elements that must be contained.</param>
    private static async Task AssertAllContainedAsync(IPage page, string outerSelector, string innerSelector)
    {
        var outerBox = await page.Locator(outerSelector).BoundingBoxAsync();
        var count = await page.Locator(innerSelector).CountAsync();
        count.Should().BeGreaterThan(0, $"expected at least one '{innerSelector}' inside '{outerSelector}'");
        for (var i = 0; i < count; i++)
        {
            var innerBox = await page.Locator(innerSelector).Nth(i).BoundingBoxAsync();
            AssertFullyContained(innerBox, outerBox);
        }
    }

    /// <summary>
    /// Asserts pairwise containment: the element matching <paramref name="innerSelector"/> at
    /// index <c>i</c> lies fully inside the element matching <paramref name="outerSelector"/> at
    /// the same index (one inner element per outer element, same order).
    /// </summary>
    /// <param name="page">The Playwright page.</param>
    /// <param name="outerSelector">Selector of the containing elements.</param>
    /// <param name="innerSelector">Selector of the contained elements.</param>
    private static async Task AssertPairwiseContainedAsync(IPage page, string outerSelector, string innerSelector)
    {
        var outerCount = await page.Locator(outerSelector).CountAsync();
        var innerCount = await page.Locator(innerSelector).CountAsync();
        innerCount.Should().Be(outerCount, $"expected one '{innerSelector}' per '{outerSelector}'");
        for (var i = 0; i < outerCount; i++)
        {
            var outerBox = await page.Locator(outerSelector).Nth(i).BoundingBoxAsync();
            var innerBox = await page.Locator(innerSelector).Nth(i).BoundingBoxAsync();
            AssertFullyContained(innerBox, outerBox);
        }
    }

    private static void AssertFullyContained(LocatorBoundingBoxResult? inner, LocatorBoundingBoxResult? outer)
    {
        outer.Should().NotBeNull();
        inner.Should().NotBeNull();
        inner!.X.Should().BeGreaterThanOrEqualTo(outer!.X);
        inner.Y.Should().BeGreaterThanOrEqualTo(outer.Y);
        (inner.X + inner.Width).Should().BeLessThanOrEqualTo(outer.X + outer.Width + 1);
        (inner.Y + inner.Height).Should().BeLessThanOrEqualTo(outer.Y + outer.Height + 1);
    }

    /// <summary>Polls the account API until the persisted type matches or the attempt budget runs out.</summary>
    /// <param name="page">The Playwright page used for the API request.</param>
    /// <param name="accountId">The account to poll.</param>
    /// <param name="expected">The expected persisted account type.</param>
    /// <returns>The last observed account type, or <see langword="null"/> when the account could not be read.</returns>
    private static async Task<AccountType?> PollAccountTypeAsync(IPage page, Guid accountId, AccountType expected)
    {
        AccountType? current = null;
        for (var attempt = 0; attempt < 20 && current != expected; attempt++)
        {
            await page.WaitForTimeoutAsync(500);
            var dto = await BrowserApiHelper.GetJsonAsync<AccountDto>(page, $"/api/accounts/{accountId}");
            current = dto?.Type;
        }
        return current;
    }

    /// <summary>Writes a minimal valid 1x1 PNG to a temp file and returns its path.</summary>
    /// <returns>The full path of the temporary PNG file.</returns>
    private static async Task<string> WriteTempPngAsync()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-symbol.png");
        await File.WriteAllBytesAsync(tempFile, Png1x1, TestContext.Current.CancellationToken);
        return tempFile;
    }

    private static async Task CaptureAsync(IPage page, string name)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "acceptance-shots");
        Directory.CreateDirectory(dir);
        await page.ScreenshotAsync(new() { Path = Path.Combine(dir, $"{name}.png"), FullPage = true });
    }

    // Minimal valid 1x1 transparent PNG.
    private static readonly byte[] Png1x1 =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
        0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
        0x89, 0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41,
        0x54, 0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00,
        0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00,
        0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
        0x42, 0x60, 0x82
    ];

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
