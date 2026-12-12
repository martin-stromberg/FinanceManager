using FinanceManager.Domain.Mcp;
using FinanceManager.Shared.Dtos.Mcp;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end verification of the unified pending model of the MCP access card: card fields,
/// scope matrix, filters and approval grants are local drafts of one shared edit state that
/// only the ribbon Save persists. Covers the ribbon enabled states, the per-area dirty badges,
/// the central confirmation orchestration, the filter transport inside scope rows, the visible
/// partial-failure semantics and the new-tuple filter hint.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class McpAccessCardPendingPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="McpAccessCardPendingPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public McpAccessCardPendingPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed record SeededAccess(
        McpAccessCreatedDto Created,
        McpAccessDetailDto Detail,
        Guid PersistedScopeId,
        McpSettingsDto OriginalSettings);

    /// <summary>
    /// Seeds an individually configured access with one persisted Postings/Read scope row for a
    /// fresh admin user and enables MCP; the original settings must be restored in a finally.
    /// </summary>
    /// <param name="page">Authenticated browser page used for the API seeding calls.</param>
    /// <param name="approvalMode">Approval mode of the seeded access.</param>
    /// <returns>The created access, its detail representation, the persisted scope id and the original MCP settings.</returns>
    private async Task<SeededAccess> SeedIndividualAccessAsync(IPage page, McpApprovalMode approvalMode = McpApprovalMode.Granular)
    {
        var originalSettings = await BrowserApiHelper.GetJsonAsync<McpSettingsDto>(page, "/api/mcp-audit/settings");
        await BrowserApiHelper.PutNoContentAsync(
            page,
            "/api/mcp-audit/settings",
            new McpSettingsUpdateRequest(true, true));

        var scope = new McpAccessScopeDto(Guid.Empty, (short)McpDataType.Postings, (short)McpRightKind.Read, null, null, null, null, null);
        var created = await BrowserApiHelper.PostJsonAsync<McpAccessCreateRequest, McpAccessCreatedDto>(
            page,
            "/api/mcp-accesses",
            new McpAccessCreateRequest($"mcp-access-{Guid.NewGuid():N}", null, (short)McpAccessLevel.Individuell, (short)approvalMode, null, null, new[] { scope }));

        var detail = await BrowserApiHelper.GetJsonAsync<McpAccessDetailDto>(page, $"/api/mcp-accesses/{created.Access.Id}");
        var persistedRow = detail.EffectiveScopes.SingleOrDefault(
            s => s.DataType == (short)McpDataType.Postings && s.Right == (short)McpRightKind.Read && s.Id != Guid.Empty);
        TestAssert.WithContext("the seeded individual scope row must be persisted before the test starts", () => Assert.NotNull(persistedRow));
        return new SeededAccess(created, detail, persistedRow!.Id, originalSettings);
    }

    private async Task RestoreSettingsAsync(IPage page, McpSettingsDto original)
    {
        await BrowserApiHelper.PutNoContentAsync(
            page,
            "/api/mcp-audit/settings",
            new McpSettingsUpdateRequest(original.Enabled, original.WriteAccessEnabled));
    }

    private async Task<FinanceManager.Domain.Users.User> LoginNewUserAsync(IPage page, string prefix, bool isAdmin = true)
    {
        var username = $"{prefix}-{Guid.NewGuid():N}";
        const string password = "Secret123";
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seeder = new TestUserSeeder(_fixture.DatabasePath);
        var user = await seeder.EnsureUserAsync(username, password, timeZoneId: "UTC", isAdmin: isAdmin);
        await auth.LoginAsync(username, password);
        return user;
    }

    private static ILocator SaveButton(IPage page) => page.Locator("button#Save");
    private static ILocator ResetButton(IPage page) => page.Locator("button#Reset");
    private static ILocator MatrixCell(IPage page, string dataType, string right)
        => page.Locator($"input[data-mcp-datatype='{dataType}'][data-mcp-right='{right}']");
    private static ILocator GrantCell(IPage page, string dataType, string right)
        => page.Locator($"input[data-mcp-grant-datatype='{dataType}'][data-mcp-grant-right='{right}']");
    private static ILocator FilterCell(IPage page, Guid scopeId, string dimension, string value)
        => page.Locator($"input[data-mcp-scope-id='{scopeId}'][data-mcp-dimension='{dimension}'][data-mcp-value='{value}']");
    private static ILocator Badge(IPage page, string area)
        => page.Locator($".dirty-badge[data-dirty-area='{area}']");
    private static ILocator ConfirmButton(IPage page)
        => page.Locator(".confirm-dialog-actions button:not(.secondary)");
    private static ILocator CancelButton(IPage page)
        => page.Locator(".confirm-dialog-actions button.secondary");

    /// <summary>The description input is the second text input of the card table (after Name).</summary>
    /// <param name="page">Browser page containing the card.</param>
    /// <returns>The description input locator.</returns>
    private static ILocator DescriptionInput(IPage page)
        => page.Locator("table.card-table input.card-input").Nth(1);

    /// <summary>The Level enum select is the first select of the card table.</summary>
    /// <param name="page">Browser page containing the card.</param>
    /// <returns>The level select locator.</returns>
    private static ILocator LevelSelect(IPage page)
        => page.Locator("table.card-table select.card-input").Nth(0);

    /// <summary>The ApprovalMode enum select is the second select of the card table.</summary>
    /// <param name="page">Browser page containing the card.</param>
    /// <returns>The approval-mode select locator.</returns>
    private static ILocator ApprovalModeSelect(IPage page)
        => page.Locator("table.card-table select.card-input").Nth(1);

    /// <summary>
    /// Selects an enum option culture-independently: the productive option markup carries the
    /// raw enum member name in its <c>data-value</c> attribute while the submitted value is the
    /// localized display text, so the test resolves the option through the stable attribute and
    /// then selects by the actual option value.
    /// </summary>
    /// <param name="select">The enum select element.</param>
    /// <param name="rawMemberName">Raw enum member name stored in the stable option attribute.</param>
    private static async Task SelectEnumOptionAsync(ILocator select, string rawMemberName)
    {
        var option = select.Locator($"option[data-value='{rawMemberName}']");
        var value = await option.GetAttributeAsync("value");
        TestAssert.WithContext($"the enum select must offer an option with data-value '{rawMemberName}'", () => Assert.NotNull(value));
        await select.SelectOptionAsync(value!);
    }

    private static async Task AssertBadgeInsideAsync(ILocator badge, ILocator container, string because)
    {
        var badgeBox = await badge.BoundingBoxAsync();
        var containerBox = await container.BoundingBoxAsync();
        TestAssert.WithContext(because, () => Assert.NotNull(badgeBox));
        TestAssert.WithContext(because, () => Assert.NotNull(containerBox));
        TestAssert.GreaterThanOrEqualTo(badgeBox!.X, containerBox!.X - 1, because);
        TestAssert.GreaterThanOrEqualTo(badgeBox.Y, containerBox.Y - 1, because);
        TestAssert.LessThanOrEqualTo((badgeBox.X + badgeBox.Width), containerBox.X + containerBox.Width + 1, because);
        TestAssert.LessThanOrEqualTo((badgeBox.Y + badgeBox.Height), containerBox.Y + containerBox.Height + 1, because);
    }

    /// <summary>
    /// Happy path: Save/Reset start disabled; editing all four areas enables them and shows a
    /// badge per area inside its section; one ribbon save persists everything after the
    /// confirmations; afterwards both actions are disabled again and the server state proves
    /// update, scopes (incl. filter CSVs) and grants.
    /// </summary>
    [Fact]
    public async Task McpAccessCard_PendingSave_PersistsAllAreas_AndTogglesRibbonEnabled()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "mcp-pending");
        SeededAccess? seed = null;
        try
        {
            seed = await SeedIndividualAccessAsync(page);
            var newDescription = $"desc-{Guid.NewGuid():N}";

            await page.GotoAsync($"/card/mcp-accesses/{seed.Created.Access.Id}");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await MatrixCell(page, "Postings", "Read").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            await Microsoft.Playwright.Assertions.Expect(SaveButton(page)).ToBeDisabledAsync();
            await Microsoft.Playwright.Assertions.Expect(ResetButton(page)).ToBeDisabledAsync();

            // 1. card field
            await DescriptionInput(page).FillAsync(newDescription);
            await Microsoft.Playwright.Assertions.Expect(SaveButton(page)).ToBeEnabledAsync();
            await Microsoft.Playwright.Assertions.Expect(ResetButton(page)).ToBeEnabledAsync();
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "card")).ToBeVisibleAsync();

            // 2. matrix cell
            await MatrixCell(page, "Contacts", "Read").ClickAsync();
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "matrix")).ToBeVisibleAsync();

            // 3. filter value of the persisted row
            var filterRow = page.Locator(".mcp-filters-section details summary").First;
            await filterRow.ClickAsync();
            await FilterCell(page, seed.PersistedScopeId, "AccountTypes", "0").ClickAsync();
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "filters").First).ToBeVisibleAsync();

            // 4. grant cell
            await GrantCell(page, "Contacts", "Modify").ClickAsync();
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "grants")).ToBeVisibleAsync();

            // The badges stay inside their section containers.
            await AssertBadgeInsideAsync(Badge(page, "matrix").First, page.Locator(".mcp-matrix-section"), "the matrix badge must not overflow its section");
            await AssertBadgeInsideAsync(Badge(page, "filters").First, page.Locator(".mcp-filters-section"), "the filter badge must not overflow its section");
            await AssertBadgeInsideAsync(Badge(page, "grants").First, page.Locator(".mcp-grants-section"), "the grant badge must not overflow its section");

            // 5. central save: scope-expansion warning, then grant-write warning.
            await SaveButton(page).ClickAsync();
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".confirm-dialog")).ToBeVisibleAsync();
            await ConfirmButton(page).ClickAsync(); // scope expansion
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".confirm-dialog")).ToBeVisibleAsync();
            await ConfirmButton(page).ClickAsync(); // grant write

            await Microsoft.Playwright.Assertions.Expect(Badge(page, "matrix")).ToHaveCountAsync(0, new() { Timeout = 15000 });
            await Microsoft.Playwright.Assertions.Expect(SaveButton(page)).ToBeDisabledAsync();
            await Microsoft.Playwright.Assertions.Expect(ResetButton(page)).ToBeDisabledAsync();

            // Server-side verification of all areas.
            var after = await BrowserApiHelper.GetJsonAsync<McpAccessDetailDto>(page, $"/api/mcp-accesses/{seed.Created.Access.Id}");
            Assert.Equal(newDescription, after.Description);
            Assert.Contains(after.EffectiveScopes, s => s.DataType == (short)McpDataType.Contacts && s.Right == (short)McpRightKind.Read);
            var postingsRow = after.EffectiveScopes.Single(s => s.DataType == (short)McpDataType.Postings && s.Right == (short)McpRightKind.Read);
            Assert.Equal("0", postingsRow.AccountTypesCsv);
            Assert.Contains(after.ApprovalGrants, g => g.DataType == (short)McpDataType.Contacts && g.Right == (short)McpRightKind.Modify);
        }
        finally
        {
            if (seed is not null)
            {
                await RestoreSettingsAsync(page, seed.OriginalSettings);
            }
        }
    }

    /// <summary>
    /// The central reset discards the drafts of every area: all badges disappear, the matrix
    /// shows the persisted state again and the server remains untouched.
    /// </summary>
    [Fact]
    public async Task McpAccessCard_Reset_DiscardsDraftsInAllAreas()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "mcp-pending");
        SeededAccess? seed = null;
        try
        {
            seed = await SeedIndividualAccessAsync(page);

            await page.GotoAsync($"/card/mcp-accesses/{seed.Created.Access.Id}");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await MatrixCell(page, "Postings", "Read").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            await DescriptionInput(page).FillAsync($"desc-{Guid.NewGuid():N}");
            await MatrixCell(page, "Contacts", "Read").ClickAsync();
            await GrantCell(page, "Contacts", "Modify").ClickAsync();
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "matrix")).ToBeVisibleAsync();

            await ResetButton(page).ClickAsync();

            await Microsoft.Playwright.Assertions.Expect(Badge(page, "card")).ToHaveCountAsync(0);
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "matrix")).ToHaveCountAsync(0);
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "grants")).ToHaveCountAsync(0);
            await Microsoft.Playwright.Assertions.Expect(SaveButton(page)).ToBeDisabledAsync();
            await Microsoft.Playwright.Assertions.Expect(ResetButton(page)).ToBeDisabledAsync();
            await Microsoft.Playwright.Assertions.Expect(MatrixCell(page, "Contacts", "Read")).Not.ToBeCheckedAsync();

            var after = await BrowserApiHelper.GetJsonAsync<McpAccessDetailDto>(page, $"/api/mcp-accesses/{seed.Created.Access.Id}");
            TestAssert.WithContext("the reset must not persist the discarded card edit", () => Assert.Null(after.Description));
            TestAssert.WithContext("the reset must not persist the discarded matrix draft", () => Assert.DoesNotContain(after.EffectiveScopes, s => s.DataType == (short)McpDataType.Contacts));
        }
        finally
        {
            if (seed is not null)
            {
                await RestoreSettingsAsync(page, seed.OriginalSettings);
            }
        }
    }

    /// <summary>The rights editor renders no section-level save or reset buttons anymore.</summary>
    [Fact]
    public async Task McpAccessCard_RightsEditor_HasNoSectionSaveOrResetButtons()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "mcp-pending");
        SeededAccess? seed = null;
        try
        {
            seed = await SeedIndividualAccessAsync(page);

            await page.GotoAsync($"/card/mcp-accesses/{seed.Created.Access.Id}");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await MatrixCell(page, "Postings", "Read").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            // Even with open drafts in every editor area no section button appears.
            await MatrixCell(page, "Contacts", "Read").ClickAsync();
            await GrantCell(page, "Contacts", "Modify").ClickAsync();
            var filterRow = page.Locator(".mcp-filters-section details summary").First;
            await filterRow.ClickAsync();
            await FilterCell(page, seed.PersistedScopeId, "AccountTypes", "0").ClickAsync();

            await Microsoft.Playwright.Assertions.Expect(
                page.Locator(".mcp-access-extras .btn-primary")).ToHaveCountAsync(0);
        }
        finally
        {
            if (seed is not null)
            {
                await RestoreSettingsAsync(page, seed.OriginalSettings);
            }
        }
    }

    /// <summary>
    /// The scope-expansion confirmation appears at the central save; cancelling it persists
    /// nothing. The dialog content stays inside the dialog container (bounding-box proof).
    /// </summary>
    [Fact]
    public async Task McpAccessCard_ScopeExpansionConfirmation_CancelPersistsNothing_AndFitsDialog()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "mcp-pending");
        SeededAccess? seed = null;
        try
        {
            seed = await SeedIndividualAccessAsync(page);

            await page.GotoAsync($"/card/mcp-accesses/{seed.Created.Access.Id}");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await MatrixCell(page, "Postings", "Read").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            await MatrixCell(page, "Contacts", "Read").ClickAsync();
            await SaveButton(page).ClickAsync();

            var dialog = page.Locator(".confirm-dialog");
            await Microsoft.Playwright.Assertions.Expect(dialog).ToBeVisibleAsync();

            // The dialog content lies completely inside the dialog container.
            var title = dialog.Locator("#confirm-title");
            var message = dialog.Locator("#confirm-message");
            var dialogBox = await dialog.BoundingBoxAsync();
            var titleBox = await title.BoundingBoxAsync();
            var messageBox = await message.BoundingBoxAsync();
            Assert.NotNull(dialogBox);
            Assert.NotNull(titleBox);
            Assert.NotNull(messageBox);
            TestAssert.GreaterThanOrEqualTo(titleBox!.X, dialogBox!.X - 1);
            TestAssert.GreaterThanOrEqualTo(messageBox!.X, dialogBox.X - 1);
            TestAssert.LessThanOrEqualTo((messageBox.X + messageBox.Width), dialogBox.X + dialogBox.Width + 1);
            TestAssert.LessThanOrEqualTo((messageBox.Y + messageBox.Height), dialogBox.Y + dialogBox.Height + 1);

            await CancelButton(page).ClickAsync();

            await Microsoft.Playwright.Assertions.Expect(dialog).ToHaveCountAsync(0);
            // The matrix draft survives the cancelled confirmation.
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "matrix")).ToBeVisibleAsync();

            var after = await BrowserApiHelper.GetJsonAsync<McpAccessDetailDto>(page, $"/api/mcp-accesses/{seed.Created.Access.Id}");
            TestAssert.WithContext("a cancelled confirmation must not persist anything", () => Assert.DoesNotContain(after.EffectiveScopes, s => s.DataType == (short)McpDataType.Contacts));
        }
        finally
        {
            if (seed is not null)
            {
                await RestoreSettingsAsync(page, seed.OriginalSettings);
            }
        }
    }

    /// <summary>
    /// Filter editing of a persisted row works while the matrix draft is open; the shared save
    /// persists both (filters travel inside the scope rows). A newly checked matrix tuple shows
    /// the hint that its filters can only be set after saving.
    /// </summary>
    [Fact]
    public async Task McpAccessCard_MatrixAndFilterDrafts_SaveTogether_AndShowNewTupleFilterHint()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "mcp-pending");
        SeededAccess? seed = null;
        try
        {
            seed = await SeedIndividualAccessAsync(page);

            await page.GotoAsync($"/card/mcp-accesses/{seed.Created.Access.Id}");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await MatrixCell(page, "Postings", "Read").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            // New matrix tuple -> hint visible, no filter checkboxes for the new tuple.
            await MatrixCell(page, "Contacts", "Read").ClickAsync();
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".mcp-filters-newscopes-hint")).ToBeVisibleAsync();

            // Filter of the persisted row stays editable with the open matrix draft.
            var filterRow = page.Locator(".mcp-filters-section details summary").First;
            await filterRow.ClickAsync();
            var filterCell = FilterCell(page, seed.PersistedScopeId, "AccountTypes", "0");
            await Microsoft.Playwright.Assertions.Expect(filterCell).ToBeEnabledAsync();
            await filterCell.ClickAsync();

            await SaveButton(page).ClickAsync();
            await ConfirmButton(page).ClickAsync(); // scope expansion

            await Microsoft.Playwright.Assertions.Expect(Badge(page, "matrix")).ToHaveCountAsync(0, new() { Timeout = 15000 });

            var after = await BrowserApiHelper.GetJsonAsync<McpAccessDetailDto>(page, $"/api/mcp-accesses/{seed.Created.Access.Id}");
            Assert.Contains(after.EffectiveScopes, s => s.DataType == (short)McpDataType.Contacts && s.Right == (short)McpRightKind.Read);
            var postingsRow = after.EffectiveScopes.Single(s => s.DataType == (short)McpDataType.Postings && s.Right == (short)McpRightKind.Read);
            TestAssert.WithContext("the filter draft must travel inside the scope rows of the matrix save", () => Assert.Equal("0", postingsRow.AccountTypesCsv));
        }
        finally
        {
            if (seed is not null)
            {
                await RestoreSettingsAsync(page, seed.OriginalSettings);
            }
        }
    }

    /// <summary>
    /// Level conflict: unchecking the initial Postings/Read matrix cell plus a pending level
    /// switch Individuell → Analyse is rejected before the first confirmation and before any
    /// persistence. This replaces the former self-induced partial-failure test: after the
    /// corrected conflict semantics that client-created partial failure is no longer a valid
    /// reachable state, and a deterministic independent API failure cannot be produced through
    /// the real UI without network mocks.
    /// </summary>
    [Fact]
    public async Task McpAccessCard_LevelConflict_IsRejectedBeforePersisting_AndResetClearsDraft()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "mcp-pending");
        SeededAccess? seed = null;
        try
        {
            seed = await SeedIndividualAccessAsync(page, McpApprovalMode.PerAction);

            await page.GotoAsync($"/card/mcp-accesses/{seed.Created.Access.Id}");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await MatrixCell(page, "Postings", "Read").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            await MatrixCell(page, "Postings", "Read").ClickAsync(); // empty matrix draft
            await SelectEnumOptionAsync(LevelSelect(page), nameof(McpAccessLevel.Analyse));

            await SaveButton(page).ClickAsync();

            // Rejected before the confirmation phase and before the first write API call.
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".error-msg")).ToBeVisibleAsync(new() { Timeout = 15000 });
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".confirm-dialog")).ToHaveCountAsync(0);
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".mcp-matrix-level-conflict")).ToBeVisibleAsync();
            await Microsoft.Playwright.Assertions.Expect(MatrixCell(page, "Postings", "Read")).ToBeDisabledAsync();
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "matrix")).ToBeVisibleAsync();
            await Microsoft.Playwright.Assertions.Expect(SaveButton(page)).ToBeEnabledAsync();

            var after = await BrowserApiHelper.GetJsonAsync<McpAccessDetailDto>(page, $"/api/mcp-accesses/{seed.Created.Access.Id}");
            TestAssert.WithContext("the conflicting level update must not reach the server", () => Assert.Equal((short)McpAccessLevel.Individuell, after.Level));

            await ResetButton(page).ClickAsync();
            await Microsoft.Playwright.Assertions.Expect(Badge(page, "matrix")).ToHaveCountAsync(0);
            await Microsoft.Playwright.Assertions.Expect(SaveButton(page)).ToBeDisabledAsync();
        }
        finally
        {
            if (seed is not null)
            {
                await RestoreSettingsAsync(page, seed.OriginalSettings);
            }
        }
    }

    /// <summary>
    /// The PreApproved critical confirmation is triggered by the pending matrix draft: checking
    /// StatementDrafts/Book plus switching the approval mode to PreApproved raises the critical
    /// dialog even though the persisted profile contains no Book/Delete.
    /// </summary>
    [Fact]
    public async Task McpAccessCard_PreApprovedConfirmation_IsTriggeredByPendingMatrixDraft()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "mcp-pending");
        SeededAccess? seed = null;
        try
        {
            seed = await SeedIndividualAccessAsync(page, McpApprovalMode.PerAction);

            await page.GotoAsync($"/card/mcp-accesses/{seed.Created.Access.Id}");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await MatrixCell(page, "Postings", "Read").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            await MatrixCell(page, "StatementDrafts", "Book").ClickAsync();
            await SelectEnumOptionAsync(ApprovalModeSelect(page), nameof(McpApprovalMode.PreApproved));

            await SaveButton(page).ClickAsync();
            // First the scope-expansion warning, then the critical pre-approved dialog.
            await Microsoft.Playwright.Assertions.Expect(page.Locator(".confirm-dialog")).ToBeVisibleAsync();
            await ConfirmButton(page).ClickAsync();

            var criticalDialog = page.Locator(".confirm-dialog.confirm-severity-critical");
            await Microsoft.Playwright.Assertions.Expect(criticalDialog).ToBeVisibleAsync(new() { Timeout = 15000 });

            // Cancel: nothing must persist.
            await CancelButton(page).ClickAsync();
            var after = await BrowserApiHelper.GetJsonAsync<McpAccessDetailDto>(page, $"/api/mcp-accesses/{seed.Created.Access.Id}");
            Assert.Equal((short)McpApprovalMode.PerAction, after.ApprovalMode);
        }
        finally
        {
            if (seed is not null)
            {
                await RestoreSettingsAsync(page, seed.OriginalSettings);
            }
        }
    }
}
