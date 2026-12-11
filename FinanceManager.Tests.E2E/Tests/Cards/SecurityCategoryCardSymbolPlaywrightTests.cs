namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end verification of the symbol upload on the security category card (issue #625):
/// picking an image file must mark the card dirty (Save becomes enabled) and saving must upload
/// and assign the file as the category symbol - for an existing category as well as for a
/// newly created one (assignment runs after the create call).
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class SecurityCategoryCardSymbolPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityCategoryCardSymbolPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public SecurityCategoryCardSymbolPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Happy path on an existing category: selecting a symbol file enables Save; after saving, the
    /// card renders the symbol image and the API reports the assigned attachment id.
    /// </summary>
    [Fact]
    public async Task SecurityCategoryCard_SymbolSelection_EnablesSave_AndPersistsOnSave()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "cat-symbol-edit");

        var category = await BrowserApiHelper.PostJsonAsync<SecurityCategoryRequest, SecurityCategoryDto>(
            page,
            "/api/security-categories",
            new SecurityCategoryRequest { Name = $"Kat {Guid.NewGuid():N}" });

        var tempFile = await WriteTempPngAsync();
        try
        {
            await page.GotoAsync($"/card/securities/categories/{category.Id}");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var fileInput = page.Locator("input.card-input-file").First;
            await fileInput.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15000 });

            var saveButton = page.Locator("button#Save");
            await Microsoft.Playwright.Assertions.Expect(saveButton).ToBeDisabledAsync();

            await fileInput.SetInputFilesAsync(tempFile);

            // Selecting the file is a pending change: Save must become enabled.
            await Microsoft.Playwright.Assertions.Expect(saveButton).ToBeEnabledAsync();

            // The preview renders the uploaded attachment right away.
            var symbolImage = page.Locator("table.card-table img[src*='api/attachments/']").First;
            await symbolImage.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            await saveButton.ClickAsync();

            // The save runs server-side over the Blazor circuit — the browser sees no navigation
            // requests, so poll the API until the assignment is persisted (or surface the page error).
            SecurityCategoryDto? saved = null;
            for (var attempt = 0; attempt < 20 && saved?.SymbolAttachmentId == null; attempt++)
            {
                await page.WaitForTimeoutAsync(500);
                saved = await BrowserApiHelper.GetJsonAsync<SecurityCategoryDto>(
                    page, $"/api/security-categories/{category.Id}");
            }

            Assert.NotNull(saved);
            TestAssert.WithContext($"saving the card must assign the uploaded attachment as the category symbol (page errors: {string.Join("|", await page.Locator(".error-msg").AllTextContentsAsync())})", () => Assert.NotNull(saved!.SymbolAttachmentId));

            await Microsoft.Playwright.Assertions.Expect(symbolImage).ToBeVisibleAsync();

            await CaptureAsync(page, "s2-security-category-card-symbol-saved");
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    /// <summary>
    /// New-create mode: name plus symbol selection are persisted together; the symbol assignment
    /// uses the freshly created category id (the previous silent Guid.Empty failure is fixed).
    /// </summary>
    [Fact]
    public async Task SecurityCategoryCardNew_SymbolSelection_PersistsAfterCreate()
    {
        await using var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        await LoginNewUserAsync(page, "cat-symbol-new");

        var name = $"NeuKat {Guid.NewGuid():N}";
        var tempFile = await WriteTempPngAsync();
        try
        {
            await page.GotoAsync("/card/securities/categories/new");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var nameInput = FieldInput(page, "Name");
            await nameInput.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
            await nameInput.FillAsync(name);

            var fileInput = page.Locator("input.card-input-file").First;
            await fileInput.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 15000 });
            await fileInput.SetInputFilesAsync(tempFile);

            // Wait until the async selection handler finished the upload and marked the symbol
            // pending - the preview img proves the pending change is registered before we save.
            var symbolImage = page.Locator("table.card-table img[src*='api/attachments/']").First;
            await symbolImage.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

            var saveButton = page.Locator("button#Save");
            await Microsoft.Playwright.Assertions.Expect(saveButton).ToBeEnabledAsync();
            await saveButton.ClickAsync();

            // After saving the page navigates to the created category's card (server-side save over
            // the Blazor circuit — wait for the URL to switch from 'new' to a guid segment).
            try
            {
                await page.WaitForFunctionAsync(
                    "() => /\\/card\\/securities\\/categories\\/[0-9a-f]{8}-/.test(location.pathname)",
                    arg: null,
                    options: new() { Timeout = 30000 });
            }
            catch (TimeoutException ex)
            {
                var errors = await page.Locator(".error-msg").AllTextContentsAsync();
                throw new Exception($"Save did not navigate to the created category card (url={page.Url}, errors=[{string.Join("|", errors)}])", ex);
            }

            try
            {
                await symbolImage.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
            }
            catch (TimeoutException ex)
            {
                var errors = await page.Locator(".error-msg").AllTextContentsAsync();
                throw new Exception($"Symbol image not visible on the saved category card (url={page.Url}, errors=[{string.Join("|", errors)}])", ex);
            }

            var categories = await BrowserApiHelper.GetJsonAsync<List<SecurityCategoryDto>>(
                page, "/api/security-categories");
            var created = categories.SingleOrDefault(c => c.Name == name);
            TestAssert.WithContext("the category must have been created", () => Assert.NotNull(created));
            TestAssert.WithContext("the symbol selected before the first save must be assigned to the created category", () => Assert.NotNull(created!.SymbolAttachmentId));

            await CaptureAsync(page, "s2-security-category-card-new-symbol-saved");
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    /// <summary>
    /// Locates the editable input inside the card-table row whose header cell carries the
    /// given (locale-independent) caption.
    /// </summary>
    /// <param name="page">The Playwright page that shows the card detail view.</param>
    /// <param name="caption">The exact caption text of the card-table row header cell.</param>
    /// <returns>A locator for the first matching editable input inside the row.</returns>
    private static ILocator FieldInput(IPage page, string caption)
        => page.Locator($"table.card-table tr:has(th:text-is(\"{caption}\")) td .card-input").First;

    /// <summary>
    /// Writes a minimal valid 1x1 PNG to a temp file and returns its path.
    /// </summary>
    /// <returns>Path of the created temporary PNG file.</returns>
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
