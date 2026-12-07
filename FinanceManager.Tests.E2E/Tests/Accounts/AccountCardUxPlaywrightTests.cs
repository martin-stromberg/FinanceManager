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
        Assert.Equal(7, (await page.Locator(".card-field-wrap svg.card-field-icon").CountAsync()));
        await TestAssert.WithContextAsync("the field icon must sit inside the input box, not beside the label", async () => Assert.Equal(0, (await page.Locator(".card-cell-label svg.card-field-icon").CountAsync())));

        // Geometric assertion: the icon is fully contained in its field box.
        var wrapBox = await page.Locator(".card-field-wrap").First.BoundingBoxAsync();
        var iconBox = await page.Locator(".card-field-wrap svg.card-field-icon").First.BoundingBoxAsync();
        Assert.NotNull(wrapBox);
        Assert.NotNull(iconBox);
        TestAssert.GreaterThanOrEqualTo(iconBox!.X, wrapBox!.X);
        TestAssert.GreaterThanOrEqualTo(iconBox.Y, wrapBox.Y);
        TestAssert.LessThanOrEqualTo((iconBox.X + iconBox.Width), wrapBox.X + wrapBox.Width + 1);
        TestAssert.LessThanOrEqualTo((iconBox.Y + iconBox.Height), wrapBox.Y + wrapBox.Height + 1);

        // Info boxes: titleless key-figure box (balance + delta info) and centered symbol box.
        var boxes = page.Locator("section.card-infobox");
        await Microsoft.Playwright.Assertions.Expect(boxes).ToHaveCountAsync(2, new() { Timeout = 15_000 });
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".card-infobox-main").First).ToBeVisibleAsync();
        await Microsoft.Playwright.Assertions.Expect(page.Locator("button.symbol-btn").First).ToBeVisibleAsync();
        await TestAssert.WithContextAsync("only the symbol box keeps a title — the key-figure box is titleless", async () => Assert.Equal(1, (await page.Locator("section.card-infobox h5.card-infobox-title").CountAsync())));

        // Single-series year chart inside a panel: header icon + title, twelve month labels,
        // no legend, totals rendered as highlighted tiles with icons and prior-year info.
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".aggregate-chart-wrapper.panel .chart-panel")).ToHaveCountAsync(1, new() { Timeout = 15_000 });
        Assert.Equal("icons/sprite.svg#chart", (await page.Locator(".chart-panel-header .chart-title-icon use").GetAttributeAsync("href")));
        Assert.False(string.IsNullOrWhiteSpace((await page.Locator(".chart-panel-header .chart-title").TextContentAsync())));
        await TestAssert.WithContextAsync("the single-series year chart renders no legend", async () => Assert.Equal(0, (await page.Locator(".chart-legend").CountAsync())));
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".labels-row .lbl")).ToHaveCountAsync(12);
        Assert.Equal(12, (await page.Locator(".bar-row.pos .bar").CountAsync()));
        Assert.Equal(12, (await page.Locator(".bar-row.neg .bar").CountAsync()));

        // The seeded negative-net month must produce exactly one bar with real height in the
        // lower half-row (red bar below the zero line).
        var nonZeroNegBars = await page.Locator(".bar-row.neg .bar").EvaluateAllAsync<int>(
            "els => els.filter(e => !(e.getAttribute('style') || '').includes('height:0px')).length");
        Assert.Equal(1, nonZeroNegBars);

        var totals = page.Locator(".chart-totals .chart-total");
        await Microsoft.Playwright.Assertions.Expect(totals).ToHaveCountAsync(2);
        Assert.Equal(2, (await page.Locator(".chart-total .total-icon use").CountAsync()));
        await TestAssert.WithContextAsync("prior-year postings activate the percentage comparison info on the totals", async () => Assert.Contains("%", (await totals.First.Locator(".total-info").TextContentAsync()), StringComparison.Ordinal));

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
        Assert.NotNull(mainPanelBox);
        Assert.NotNull(infoBoxColumn);
        TestAssert.WithContext("on narrow viewports the info boxes must wrap below the master-data panel", () => TestAssert.GreaterThan(infoBoxColumn!.Y, mainPanelBox!.Y));
        await TestAssert.WithContextAsync("the scrollable bar track was removed — narrow widths thin the bars instead", async () => Assert.Equal(0, (await page.Locator(".bars-scroll").CountAsync())));
        var chartOverflow = await page.Locator(".chart").EvaluateAsync<int>("el => el.scrollWidth - el.clientWidth");
        TestAssert.WithContext("the twelve-month chart must fit the narrow container without horizontal overflow", () => TestAssert.LessThanOrEqualTo(chartOverflow, 0));
        var trackOverflow = await page.Locator(".bars-track").EvaluateAsync<int>("el => el.scrollWidth - el.clientWidth");
        TestAssert.WithContext("the bar track itself must not overflow its container on narrow widths", () => TestAssert.LessThanOrEqualTo(trackOverflow, 0));

        // Below 30rem container width the thin-bars container query hides every second bar
        // cell — fewer than the twelve month positions stay visible.
        var visibleBarCells = await page.Locator(".bar-row.pos .bar-cell").EvaluateAllAsync<int>(
            "els => els.filter(e => e.getBoundingClientRect().width > 0).length");
        TestAssert.WithContext("the container query must thin the month cells on a 480px viewport", () => TestAssert.LessThan(visibleBarCells, 12));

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
        Assert.Contains("confirm-severity-warning", (await dialog.GetAttributeAsync("class")), StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace((await page.Locator("#confirm-title").TextContentAsync())));
        Assert.False(string.IsNullOrWhiteSpace((await page.Locator("#confirm-message").TextContentAsync())));

        await CaptureAsync(page, "s620-account-card-confirm-dialog");

        await dialog.Locator(".confirm-dialog-actions .btn.btn-primary").ClickAsync();

        var saved = await PollAccountTypeAsync(page, account.AccountId, AccountType.CreditCard);
        TestAssert.WithContext($"confirming the dialog must persist the rule-bound type change (page errors: {string.Join("|", await page.Locator(".error-msg").AllTextContentsAsync())})", () => Assert.Equal(AccountType.CreditCard, saved));
        Assert.Equal(2, (await typeSelect.EvaluateAsync<int>("el => el.selectedIndex")));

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
        Assert.Equal(AccountType.Giro, dto!.Type);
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
        Assert.Equal(AccountType.Savings, saved);
        Assert.Equal(0, (await page.Locator(".confirm-dialog").CountAsync()));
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
        Assert.Equal(6, (await items.CountAsync()));
        await CaptureAsync(page, "s620-account-card-standard-picker");

        // Geometric assertion: the picker grid must be fully contained in the overlay dialog.
        var dialogBox = await dialog.BoundingBoxAsync();
        var gridBox = await page.Locator(".standard-symbol-grid").BoundingBoxAsync();
        Assert.NotNull(dialogBox);
        Assert.NotNull(gridBox);
        TestAssert.GreaterThanOrEqualTo(gridBox!.X, dialogBox!.X);
        TestAssert.GreaterThanOrEqualTo(gridBox.Y, dialogBox.Y);
        TestAssert.LessThanOrEqualTo((gridBox.X + gridBox.Width), dialogBox.X + dialogBox.Width + 1);
        TestAssert.LessThanOrEqualTo((gridBox.Y + gridBox.Height), dialogBox.Y + dialogBox.Height + 1);

        var catalogId = FinanceManager.Shared.StandardSymbolCatalog.Entries[0].Id;
        await items.First.ClickAsync();

        // The picked catalog id is assigned and the box renders the symbol image via the shared path.
        var symbolImg = page.Locator("button.symbol-btn img");
        await symbolImg.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.Contains($"api/attachments/{catalogId}/download", (await symbolImg.GetAttributeAsync("src")), StringComparison.Ordinal);

        var dto = await BrowserApiHelper.GetJsonAsync<AccountDto>(page, $"/api/accounts/{account.AccountId}");
        Assert.Equal(catalogId, dto!.SymbolAttachmentId);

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
        Assert.Equal(204, assign.Status);

        await page.GotoAsync($"/card/accounts/{account.AccountId}");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator("button.symbol-btn img").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        // View → preview overlay with the large image inside the dialog.
        await page.Locator("button.symbol-btn").ClickAsync();
        await page.Locator(".symbol-menu .menu-item:has(use[href='icons/sprite.svg#search'])").ClickAsync();
        var preview = page.Locator(".split-dialog .symbol-preview img");
        await preview.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.Contains($"api/attachments/{catalogId}/download", (await preview.GetAttributeAsync("src")), StringComparison.Ordinal);
        var previewBox = await preview.BoundingBoxAsync();
        Assert.NotNull(previewBox);
        TestAssert.GreaterThan(previewBox!.Width, 64); // larger than the 64px box thumbnail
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
            Assert.Contains("api/attachments/", src, StringComparison.Ordinal);
            Assert.DoesNotContain(catalogId.ToString(), src, StringComparison.Ordinal);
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
        Assert.Equal(0, (await page.Locator("section.card-infobox").CountAsync()));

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
        Assert.NotNull(dto);
        Assert.Equal(AccountType.Savings, dto!.Type);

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
        Assert.Contains("250", (await main.TextContentAsync()), StringComparison.Ordinal);
        var info = page.Locator(".card-infobox-info").First;
        Assert.False(string.IsNullOrWhiteSpace((await info.TextContentAsync())));
        Assert.DoesNotContain("%", (await info.TextContentAsync()), StringComparison.Ordinal);

        // Chart: the twelve-month window still renders (no nodata placeholder), every bar is
        // zero-height and the totals exist without prior-year comparison info.
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".labels-row .lbl")).ToHaveCountAsync(12, new() { Timeout = 15_000 });
        var nonZeroBars = await page.Locator(".bar").EvaluateAllAsync<int>(
            "els => els.filter(e => !(e.getAttribute('style') || '').includes('height:0px')).length");
        Assert.Equal(0, nonZeroBars);
        await Microsoft.Playwright.Assertions.Expect(page.Locator(".chart-total")).ToHaveCountAsync(2);
        await TestAssert.WithContextAsync("without prior-year data the totals must not show a percentage comparison", async () => Assert.Equal(0, (await page.Locator(".chart-total .total-info").CountAsync())));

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
        await TestAssert.WithContextAsync("contact cards must keep the legacy flat th/td layout — row cells are account-specific", async () => Assert.Equal(0, (await page.Locator("td.card-row-cell").CountAsync())));
        await TestAssert.WithContextAsync("the typed info boxes are account-specific and must not appear on contact cards", async () => Assert.Equal(0, (await page.Locator("section.card-infobox").CountAsync())));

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
        Assert.Equal(0, (await page.Locator(".bars-scroll").CountAsync()));
        await page.Locator(".kpi-grid .chart").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var kpiOverflow = await page.Locator(".kpi-grid .chart").EvaluateAllAsync<int>(
            "els => els.filter(e => e.scrollWidth > e.clientWidth).length");
        TestAssert.WithContext("KPI charts must fit their tiles without horizontal overflow", () => Assert.Equal(0, kpiOverflow));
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
        TestAssert.WithContext($"expected at least one '{innerSelector}' inside '{outerSelector}'", () => TestAssert.GreaterThan(count, 0));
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
        TestAssert.WithContext($"expected one '{innerSelector}' per '{outerSelector}'", () => Assert.Equal(outerCount, innerCount));
        for (var i = 0; i < outerCount; i++)
        {
            var outerBox = await page.Locator(outerSelector).Nth(i).BoundingBoxAsync();
            var innerBox = await page.Locator(innerSelector).Nth(i).BoundingBoxAsync();
            AssertFullyContained(innerBox, outerBox);
        }
    }

    private static void AssertFullyContained(LocatorBoundingBoxResult? inner, LocatorBoundingBoxResult? outer)
    {
        Assert.NotNull(outer);
        Assert.NotNull(inner);
        TestAssert.GreaterThanOrEqualTo(inner!.X, outer!.X);
        TestAssert.GreaterThanOrEqualTo(inner.Y, outer.Y);
        TestAssert.LessThanOrEqualTo((inner.X + inner.Width), outer.X + outer.Width + 1);
        TestAssert.LessThanOrEqualTo((inner.Y + inner.Height), outer.Y + outer.Height + 1);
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
