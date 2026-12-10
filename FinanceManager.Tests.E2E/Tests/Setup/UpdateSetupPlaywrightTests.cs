namespace FinanceManager.Tests.E2E;

/// <summary>
/// End-to-end tests for the admin-only setup "Update" tab: viewing the current update status,
/// triggering a manual update check against the configured update source, and persisting update
/// settings (enabled flag, check schedule) across a page reload.
/// </summary>
[Collection(PlaywrightCollection.CollectionName)]
public sealed class UpdateSetupPlaywrightTests
{
    private readonly PlaywrightWebAppFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateSetupPlaywrightTests"/> class.
    /// </summary>
    /// <param name="fixture">Shared Playwright web app fixture providing the browser and test server.</param>
    public UpdateSetupPlaywrightTests(PlaywrightWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Admin öffnet Setup → Update-Tab und sieht Status und Einstellungen aus der neuen Bibliothek.
    /// </summary>
    [Fact]
    public async Task Admin_OpensUpdateTab_ShowsStatus()
    {
        var (session, gateway) = await LoginAsAdminAndOpenUpdateTabAsync();
        await using var _ = session;

        var status = await gateway.GetStatusValueAsync();
        Assert.False(string.IsNullOrWhiteSpace(status));
    }

    /// <summary>
    /// Admin löst die Prüfung manuell aus und erhält ein Ergebnis (lokale Ordnerquelle mit bereitgestellter neuer Version).
    /// </summary>
    [Fact]
    public async Task Admin_TriggersCheck_ShowsAvailableUpdate()
    {
        var (session, gateway) = await LoginAsAdminAndOpenUpdateTabAsync();
        await using var _ = session;

        await gateway.SetEnabledAsync(true);
        await gateway.AllowChecksAnyTimeAsync();
        await gateway.SaveSettingsAsync();
        await gateway.CheckNowAsync();

        await gateway.WaitForAvailableVersionAsync(PlaywrightWebAppFixture.AvailableUpdateVersion);
    }

    /// <summary>
    /// Admin speichert geänderte Update-Einstellungen und sieht sie nach dem Neuladen.
    /// </summary>
    [Fact]
    public async Task Admin_SavesSettings_PersistsAcrossReload()
    {
        var (session, gateway) = await LoginAsAdminAndOpenUpdateTabAsync();
        await using var _ = session;
        var page = session.Page;

        await gateway.SetEnabledAsync(false);
        await gateway.SaveSettingsAsync();

        await page.ReloadAsync();
        await gateway.OpenAsync();

        Assert.False((await gateway.IsEnabledCheckedAsync()));

        // Update settings are a single app-wide row, not scoped to the admin user created for this test, so
        // leaving Enabled=false here would leak into whichever other test in this class (sharing the same
        // PlaywrightWebAppFixture server/database) runs next - e.g. Admin_TriggersCheck_ShowsAvailableUpdate
        // relies on updates being enabled to get a result from a manual check. Restore it so this test's
        // side effect does not depend on / affect test execution order.
        await gateway.SetEnabledAsync(true);
        await gateway.SaveSettingsAsync();
    }

    /// <summary>
    /// Creates a browser session, seeds and logs in as a fresh admin user, and opens the setup update tab.
    /// Shared by all tests in this class to avoid repeating the session/seeder/login boilerplate.
    /// </summary>
    /// <returns>The browser session (caller-owned, must be disposed) and a gateway for the already-opened update tab.</returns>
    private async Task<(PlaywrightBrowserSession Session, SetupUpdateGateway Gateway)> LoginAsAdminAndOpenUpdateTabAsync()
    {
        var session = await _fixture.CreateSessionAsync();
        var page = session.Page;
        var auth = new AuthGateway(page, _fixture.BaseUrl);
        var seed = new TestUserSeeder(_fixture.DatabasePath);
        var username = $"update-admin-{Guid.NewGuid():N}";
        const string password = "Secret123";
        await seed.EnsureUserAsync(username, password, isAdmin: true);
        await auth.LoginAsync(username, password);

        var gateway = new SetupUpdateGateway(page);
        await gateway.OpenAsync();

        return (session, gateway);
    }
}
