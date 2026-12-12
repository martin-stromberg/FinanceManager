namespace FinanceManager.Tests.E2E;

/// <summary>
/// Browser-matrix coverage for the hardened Content Security Policy. Each engine executes the
/// same representative interactive smoke flow while browser console output is checked for CSP
/// violations; the initial document additionally proves that header nonce and importmap nonce match.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class CspHardeningPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>Creates the CSP browser-matrix tests.</summary>
    /// <param name="fixture">Shared Playwright application fixture.</param>
    public CspHardeningPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Login, representative home/list/detail rendering, account creation and report-dashboard
    /// interactions run without CSP violations in every supported browser engine.
    /// </summary>
    /// <param name="engine">Browser engine under test.</param>
    [Theory]
    [InlineData(PlaywrightBrowserEngine.Chromium)]
    [InlineData(PlaywrightBrowserEngine.Firefox)]
    [InlineData(PlaywrightBrowserEngine.WebKit)]
    public async Task InteractiveSmokeFlow_HasNoCspViolations(PlaywrightBrowserEngine engine)
    {
        await using var session = await _fixture.CreateSessionAsync(engine);
        var page = session.Page;
        var documentResponses = new DocumentResponseCapture(page);
        var unique = Guid.NewGuid().ToString("N");
        var username = $"csp-{engine}-{unique}";
        const string password = "CspTest!12345";

        var user = await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password);
        var auth = new AuthGateway(page, _fixture.BaseUrl);

        await page.GotoAsync("/login", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        var loginResponse = documentResponses.SelectSingle("/login", $"login document in {engine}");
        await AssertDocumentSecurityBaselineAsync(loginResponse, page, $"login document in {engine}");

        await auth.LoginThroughUiAsync(username, password);

        documentResponses.Clear();
        await page.GotoAsync("/", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        var initialResponse = documentResponses.SelectSingle("/", $"initial document in {engine}");
        await CspViolationAssert.NonceMatchesImportMapAsync(initialResponse.Response, $"initial document in {engine}");
        DocumentResponseAssert.NoStoreNoCache(initialResponse, $"initial document in {engine}");

        await new CspTestDataSeeder(_fixture.DatabasePath).SeedRepresentativeDataAsync(page, user.Id);

        await page.GotoAsync("/", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator(".kpi-grid").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.GotoAsync("/list/accounts", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator("table").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await page.Locator("body").Filter(new() { HasText = "CSP Giro" }).First.WaitForAsync(new() { Timeout = 15_000 });

        await ExerciseAccountCreateFlowAsync(page, unique);
        await ExerciseReportDashboardFlowAsync(page);

        CspViolationAssert.NoViolations(session.BrowserMessages, $"interactive smoke flow in {engine}");
    }

    /// <summary>
    /// A nonce-less script element injected into the DOM is blocked by the browser and leaves its
    /// execution marker unset. This is the direct attack-side negative control for the hardened policy.
    /// </summary>
    [Fact]
    public async Task InjectedInlineScriptWithoutNonce_IsBlocked()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;

        await page.GotoAsync("/login", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.EvaluateAsync("""
            () => {
                const script = document.createElement('script');
                script.textContent = 'window.__cspInjectedMarker = true;';
                document.body.appendChild(script);
            }
            """);
        await page.WaitForTimeoutAsync(500);

        var markerSet = await page.EvaluateAsync<bool>("() => window.__cspInjectedMarker === true");
        Assert.False(markerSet);

        var remainingMessages = CspViolationAssert.ConsumeExpectedInlineScriptViolation(
            session.BrowserMessages,
            "injected inline script negative probe");
        CspViolationAssert.NoViolations(remainingMessages, "injected inline script negative probe (remaining messages)");
    }

    /// <summary>
    /// A style attribute injected at runtime through <c>setAttribute('style', …)</c> is blocked by the
    /// final productive CSP (<c>style-src 'self'</c> without any inline escape hatch): the browser
    /// reports the violation and never applies the declaration. This is the direct attack-side negative
    /// control for the style directive. The probe is purely test-controlled DOM manipulation and does
    /// not introduce any inline markup into the application itself.
    /// </summary>
    [Fact]
    public async Task InjectedInlineStyleAttribute_IsBlocked()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;

        await page.GotoAsync("/login", new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        // Positive control first: direct CSSOM property assignment is exempt from style-src by design
        // (the migration transports dynamic values exactly this way), so it must apply.
        var controlWidth = await page.EvaluateAsync<string>(
            """
            () => {
                const probe = document.createElement('div');
                probe.style.width = '321px';
                document.body.appendChild(probe);
                const width = window.getComputedStyle(probe).width;
                probe.remove();
                return width;
            }
            """);
        Assert.Equal("321px", controlWidth);

        // Negative probe: the same width injected as a style *attribute* must be blocked.
        var probeWidth = await page.EvaluateAsync<string>(
            """
            () => {
                const probe = document.createElement('div');
                probe.setAttribute('style', 'width: 321px');
                document.body.appendChild(probe);
                const width = window.getComputedStyle(probe).width;
                probe.remove();
                return width;
            }
            """);
        await page.WaitForTimeoutAsync(500);

        Assert.NotEqual("321px", probeWidth);

        var remainingMessages = CspViolationAssert.ConsumeExpectedInlineStyleViolation(
            session.BrowserMessages,
            "injected inline style attribute negative probe");
        CspViolationAssert.NoViolations(remainingMessages, "injected inline style attribute negative probe (remaining messages)");
    }

    /// <summary>
    /// Login, logout, re-login and internal navigation from Home through the accounts list into a
    /// detail card and back through the ribbon run without CSP violations.
    /// </summary>
    [Fact]
    public async Task LogoutLoginAndInternalNavigation_HasNoCspViolations()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var username = $"csp-nav-{Guid.NewGuid():N}";
        const string password = "CspTest!12345";

        await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password);
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        await auth.LoginAsync(username, password);

        var accountName = $"CSP Nav Account {Guid.NewGuid():N}";
        await new AccountsApiSeedHelper(page).CreateAccountAsync(accountName, CspIbanFactory.CreateUnique());

        await auth.LogoutAsync();
        await auth.LoginThroughUiAsync(username, password);

        await page.GotoAsync("/", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator("body").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        var listGateway = new ListPageGateway(page);
        await listGateway.OpenAccountsAsync();
        await listGateway.OpenRowAsync(accountName);
        await page.WaitForURLAsync(url => url.Contains("/card/accounts/"), new() { Timeout = 15_000 });
        await page.Locator(".card-view").First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        await page.Locator("#Back").First.ClickAsync();
        await page.WaitForURLAsync(url => url.Contains("/list/accounts"), new() { Timeout = 15_000 });

        CspViolationAssert.NoViolations(session.BrowserMessages, "logout/login navigation flow");
    }

    /// <summary>
    /// The statement-draft quick-edit grid opens with three persisted rows and accepts focus and
    /// editing in a booking-date cell without CSP violations.
    /// </summary>
    [Fact]
    public async Task QuickEditFlow_HasNoCspViolations()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var username = $"csp-quickedit-{Guid.NewGuid():N}";
        const string password = "CspTest!12345";

        await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password);
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        await auth.LoginAsync(username, password);

        var draft = await new CspStatementDraftSeeder(_fixture.DatabasePath).CreateQuickEditDraftAsync(page, "quickedit");

        await page.GotoAsync($"/card/statement-drafts/{draft.DraftId}?quickEdit=true", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var bookingInputs = page.Locator("input[id^='qe_booking_']");
        await bookingInputs.Nth(2).WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });

        var firstBooking = bookingInputs.Nth(0);
        await firstBooking.FocusAsync();
        await firstBooking.FillAsync("2026-08-30");
        await firstBooking.PressAsync("Tab");
        Assert.Equal("2026-08-30", (await firstBooking.InputValueAsync()));

        CspViolationAssert.NoViolations(session.BrowserMessages, "quick-edit flow");
    }

    /// <summary>
    /// Uploading a text file through the attachments overlay and triggering its download link run
    /// without CSP violations. This exercises the dynamically imported <c>attachments.js</c> module.
    /// </summary>
    [Fact]
    public async Task AttachmentUploadDownload_HasNoCspViolations()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var username = $"csp-attach-{Guid.NewGuid():N}";
        const string password = "CspTest!12345";

        var user = await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(username, password);
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        await auth.LoginAsync(username, password);

        var contactId = await new AccountsApiSeedHelper(page, _fixture.DatabasePath, user.Id)
            .CreateBankContactAsync($"CSP Contact {Guid.NewGuid():N}");

        var tempFile = await CspTestFileFactory.CreateAttachmentFileAsync(TestContext.Current.CancellationToken);
        var fileName = Path.GetFileName(tempFile);
        try
        {
            await page.GotoAsync($"/card/contacts/{contactId}", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
            await page.Locator(".card-view").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });

            await page.Locator("#Attachments").ClickAsync();
            var overlay = page.Locator(".split-dialog:not(.confirm-dialog)");
            await overlay.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });

            await overlay.Locator("input[type=file]").SetInputFilesAsync(tempFile);
            var row = overlay.Locator("tbody tr", new() { HasText = fileName });
            await row.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });

            var downloadLink = row.Locator("a[href*='download']");
            var download = await page.RunAndWaitForDownloadAsync(() => downloadLink.ClickAsync());
            Assert.Equal(fileName, download.SuggestedFilename);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }

        CspViolationAssert.NoViolations(session.BrowserMessages, "attachment upload/download flow");
    }

    /// <summary>
    /// An admin creates a backup through the setup accordion without CSP violations.
    /// </summary>
    [Fact]
    public async Task SetupBackupCreation_HasNoCspViolations()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var username = $"csp-backup-{Guid.NewGuid():N}";
        const string password = "CspTest!12345";

        await SeedUserAndLoginAsync(page, username, password, isAdmin: true, timeZoneId: "UTC");

        await page.GotoAsync("/card/setup", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var toggle = page.Locator("button.setup-section-toggle")
            .Filter(new LocatorFilterOptions { HasTextRegex = new System.Text.RegularExpressions.Regex("Sicherung|Backup") });
        await TestAssert.WithContextAsync("the backup section must exist on the setup card", async () => Assert.Equal(1, (await toggle.CountAsync())));
        await ExpandSectionAsync(page, toggle);

        var createAction = page.Locator("button#CreateBackup");
        await createAction.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        await createAction.ClickAsync();
        await page.Locator(".setup-backup-tab button.icon-btn.danger").First
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 120_000 });

        CspViolationAssert.NoViolations(session.BrowserMessages, "setup backup flow");
    }

    /// <summary>
    /// Uploading an ING statement CSV through the home import widget runs without CSP violations.
    /// </summary>
    [Fact]
    public async Task HomeIngCsvImport_HasNoCspViolations()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var username = $"csp-import-{Guid.NewGuid():N}";
        const string password = "CspTest!12345";

        await SeedUserAndLoginAsync(page, username, password, isAdmin: true, timeZoneId: "UTC");

        var iban = CspIbanFactory.CreateUnique();
        await new AccountsApiSeedHelper(page).CreateAccountAsync($"CSP Import {Guid.NewGuid():N}", iban);

        var tempFile = await CspTestFileFactory.CreateIngCsvFileAsync(iban, TestContext.Current.CancellationToken);
        try
        {
            await page.GotoAsync("/", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.Locator("#Import").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await page.Locator("#Import input[type=file]").SetInputFilesAsync(tempFile);

            var success = page.Locator(".import-success");
            await success.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }

        CspViolationAssert.NoViolations(session.BrowserMessages, "home ING CSV import flow");
    }

    /// <summary>
    /// Exporting a statement draft as CSV through the ribbon produces a browser download without CSP violations.
    /// </summary>
    [Fact]
    public async Task StatementDraftCsvExportDownload_HasNoCspViolations()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var username = $"csp-export-{Guid.NewGuid():N}";
        const string password = "CspTest!12345";

        var userId = await SeedUserAndLoginAsync(page, username, password, timeZoneId: "UTC");
        var draftId = await new CspStatementDraftSeeder(_fixture.DatabasePath).SeedExportDraftAsync(userId);

        await page.GotoAsync($"/card/statement-drafts/{draftId}", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var csvButton = page.Locator("button#ExportCsv");
        await csvButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.True((await csvButton.IsEnabledAsync()));

        var download = await page.RunAndWaitForDownloadAsync(() => csvButton.ClickAsync());
        Assert.EndsWith(".csv", download.SuggestedFilename, StringComparison.Ordinal);
        var downloadPath = await download.PathAsync();
        var content = await File.ReadAllTextAsync(downloadPath, TestContext.Current.CancellationToken);
        Assert.Contains("\"CSP Alpha Export\"", content, StringComparison.Ordinal);

        CspViolationAssert.NoViolations(session.BrowserMessages, "statement draft CSV export flow");
    }

    /// <summary>
    /// The budget report renders its line-chart labels without CSP violations.
    /// </summary>
    [Fact]
    public async Task BudgetReportChartRendering_HasNoCspViolations()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var username = $"csp-budget-{Guid.NewGuid():N}";
        const string password = "CspTest!12345";

        await SeedUserAndLoginAsync(page, username, password, timeZoneId: "UTC");

        await page.GotoAsync("reports/budget", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.Locator(".budget-linechart .labels text").First
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 60_000 });

        CspViolationAssert.NoViolations(session.BrowserMessages, "budget chart rendering flow");
    }

    private async Task<Guid> SeedUserAndLoginAsync(
        IPage page,
        string username,
        string password,
        bool isAdmin = false,
        string? timeZoneId = null)
    {
        var user = await new TestUserSeeder(_fixture.DatabasePath).EnsureUserAsync(
            username,
            password,
            isAdmin: isAdmin,
            timeZoneId: timeZoneId);
        await new AuthGateway(page, _fixture.BaseUrl).LoginAsync(username, password);
        return user.Id;
    }

    /// <summary>
    /// Asserts the login/start document security baseline: nonce coherence between header and
    /// importmap, exactly one importmap element exposing its nonce through the IDL property,
    /// successful dynamic module import and no-store/no-cache cache behavior.
    /// </summary>
    /// <param name="response">Captured document response to inspect.</param>
    /// <param name="page">Playwright page used for DOM assertions.</param>
    /// <param name="context">Human-readable assertion context.</param>
    private static async Task AssertDocumentSecurityBaselineAsync(CapturedDocumentResponse response, IPage page, string context)
    {
        await CspViolationAssert.NonceMatchesImportMapAsync(response.Response, context);
        DocumentResponseAssert.NoStoreNoCache(response, context);

        var importmapCount = await page.Locator("script[type='importmap']").CountAsync();
        Assert.Equal(1, importmapCount);

        var domNonce = await page.EvaluateAsync<string>("() => document.querySelector('script[type=importmap]').nonce");
        Assert.False(string.IsNullOrWhiteSpace(domNonce));

        var importResult = await page.EvaluateAsync<string>(
            "() => import('./js/profile.js').then(() => 'ok', err => 'fail:' + err)");
        Assert.True(importResult == "ok", $"dynamic module import failed in {context}: {importResult}");
    }

    private static async Task ExpandSectionAsync(IPage page, ILocator toggle)
    {
        for (var attempt = 0; attempt < 15; attempt++)
        {
            if (await toggle.GetAttributeAsync("aria-expanded") is not null)
            {
                return;
            }

            await toggle.ClickAsync();
            await page.WaitForTimeoutAsync(700);
        }

        await TestAssert.WithContextAsync("the backup section did not expand", async () =>
        Assert.NotNull((await toggle.GetAttributeAsync("aria-expanded"))));
    }

    private static async Task ExerciseAccountCreateFlowAsync(IPage page, string unique)
    {
        await page.GotoAsync("/card/accounts/new", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cells = page.Locator("td.card-row-cell");
        await cells.First.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        var accountName = $"CSP UI Account {unique}";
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
        await contactInput.FillAsync("CSP Bank");
        var lookupItem = page.Locator(".lookup-item").Filter(new() { HasText = "CSP Bank" }).First;
        await lookupItem.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await lookupItem.ClickAsync();

        await page.Locator("button#Save").ClickAsync();
        await page.WaitForURLAsync(url => url.Contains("/card/accounts/") && !url.Contains("/new"), new() { Timeout = 15_000 });
        var idSegment = page.Url.Split("/card/accounts/")[1].Split('?', '/')[0];
        var createdAccount = await BrowserApiHelper.GetJsonAsync<AccountDto>(page, $"/api/accounts/{idSegment}");
        Assert.Equal(accountName, createdAccount.Name);
    }

    private static async Task ExerciseReportDashboardFlowAsync(IPage page)
    {
        await page.GotoAsync("/reports/dashboard", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.Locator(".result-box").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 20_000 });

        await page.Locator("button#ToggleEdit").ClickAsync();
        await page.Locator(".filters-panel").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });

        await page.Locator("button#FiltersOpen").ClickAsync();
        await page.Locator(".filter-modal").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await page.Locator(".filter-modal .dialog-actions button.btn.secondary").First.ClickAsync();
        await page.Locator(".filter-modal").WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 10_000 });
    }
}
