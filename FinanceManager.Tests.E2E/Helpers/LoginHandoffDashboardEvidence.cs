using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.HomeKpi;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Shared.Dtos.Securities;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Seeds realistic, user-visible dashboard content for the issue #680 login-handoff tests and provides
/// assertions plus deterministic acceptance screenshots. The data intentionally uses ordinary domain
/// names instead of opaque technical marker strings so the captured screenshots themselves show whether
/// authenticated backend content rendered after the real UI login.
/// </summary>
internal static class LoginHandoffDashboardEvidence
{
    /// <summary>First seeded contact visible on the contacts list.</summary>
    public const string ContactPersonName = "Anna Schmidt";

    /// <summary>Second seeded contact visible on the contacts list.</summary>
    public const string ContactOrganizationName = "Stadtwerke Beispielstadt";

    /// <summary>Third seeded contact visible on the contacts list.</summary>
    public const string ContactBankName = "Beispielbank Nord";

    /// <summary>Realistic display name assigned to the automatically created self-contact.</summary>
    public const string SelfContactName = "Max Mustermann";

    /// <summary>Names expected on the contacts list after following the dashboard KPI link.</summary>
    public static readonly IReadOnlyList<string> VisibleContactNames =
    [
        ContactPersonName,
        ContactOrganizationName,
        ContactBankName,
        SelfContactName
    ];

    /// <summary>
    /// Seeds three contacts, two active savings plans, two securities and the matching predefined count
    /// KPI tiles through the browser-authenticated JSON API. Expected counts are read back from the API
    /// instead of hard-coded so automatically owned entities such as the self-contact remain represented.
    /// </summary>
    /// <param name="page">Authenticated browser page used for the API calls.</param>
    /// <param name="pathPrefix">Application PathBase prefix, or an empty string for root hosting.</param>
    /// <returns>The backend-reported counts the dashboard must render after the real UI login.</returns>
    public static async Task<DashboardExpectation> SeedRealisticDashboardDataAsync(IPage page, string pathPrefix)
    {
        var existingContacts = await BrowserApiHelper.GetJsonAsync<IReadOnlyList<ContactDto>>(page, ApiPath(pathPrefix, "contacts?all=true"));
        var selfContact = existingContacts.FirstOrDefault(contact => contact.Type == ContactType.Self);
        if (selfContact is not null)
        {
            await BrowserApiHelper.PutJsonAsync<ContactUpdateRequest, ContactDto>(
                page,
                ApiPath(pathPrefix, $"contacts/{selfContact.Id}"),
                new ContactUpdateRequest(SelfContactName, ContactType.Self, selfContact.CategoryId, "Nachweisdatensatz für den Login-Handoff", selfContact.IsPaymentIntermediary));
        }

        foreach (var contact in new[]
        {
            new ContactCreateRequest(ContactPersonName, ContactType.Person, null, "Nachweisdatensatz für den Login-Handoff", false),
            new ContactCreateRequest(ContactOrganizationName, ContactType.Organization, null, "Nachweisdatensatz für den Login-Handoff", false),
            new ContactCreateRequest(ContactBankName, ContactType.Bank, null, "Nachweisdatensatz für den Login-Handoff", false)
        })
        {
            await BrowserApiHelper.PostJsonAsync(page, ApiPath(pathPrefix, "contacts"), contact);
        }

        foreach (var plan in new[]
        {
            new SavingsPlanCreateRequest("Altersvorsorge", SavingsPlanType.Recurring, 25000m, DateTime.UtcNow.Date.AddYears(10), SavingsPlanInterval.Monthly, null, "AV-2026-001"),
            new SavingsPlanCreateRequest("Urlaubsbudget", SavingsPlanType.OneTime, 1800m, DateTime.UtcNow.Date.AddMonths(9), null, null, "UB-2026-001")
        })
        {
            await BrowserApiHelper.PostJsonAsync(page, ApiPath(pathPrefix, "savings-plans"), plan);
        }

        foreach (var security in new[]
        {
            new SecurityRequest { Name = "Welt ETF Beispiel", Identifier = "ETF-WELT", CurrencyCode = "EUR", Description = "Nachweisdatensatz für den Login-Handoff" },
            new SecurityRequest { Name = "Beispiel Aktie AG", Identifier = "BAG-001", CurrencyCode = "EUR", Description = "Nachweisdatensatz für den Login-Handoff" }
        })
        {
            await BrowserApiHelper.PostJsonAsync(page, ApiPath(pathPrefix, "securities"), security);
        }

        var kpis = new[]
        {
            HomeKpiPredefined.ContactsCount,
            HomeKpiPredefined.ActiveSavingsPlansCount,
            HomeKpiPredefined.SecuritiesCount
        };
        for (var index = 0; index < kpis.Length; index++)
        {
            await BrowserApiHelper.PostJsonAsync(
                page,
                ApiPath(pathPrefix, "home-kpis"),
                new HomeKpiCreateRequest(HomeKpiKind.Predefined, null, kpis[index], null, HomeKpiDisplayMode.TotalOnly, index));
        }

        return new DashboardExpectation(
            await GetCountAsync(page, pathPrefix, "contacts/count"),
            await GetCountAsync(page, pathPrefix, "savings-plans/count?onlyActive=true"),
            await GetCountAsync(page, pathPrefix, "securities/count?onlyActive=true"));
    }

    /// <summary>
    /// Waits until the first three dashboard KPI tiles render exactly the backend-reported counts in
    /// their seeded sort order. A failed internal API call makes <c>NumericKpi</c> render zero, so these
    /// positive non-zero values cannot appear when the post-login circuit lacks its bearer token.
    /// </summary>
    /// <param name="page">Page on the post-login dashboard.</param>
    /// <param name="expectation">Backend-reported counts captured during seeding.</param>
    public static async Task WaitForDashboardCountsAsync(IPage page, DashboardExpectation expectation)
    {
        var expected = new[]
        {
            expectation.ContactsCount,
            expectation.ActiveSavingsPlansCount,
            expectation.SecuritiesCount
        };

        await page.WaitForFunctionAsync(
            """
            expected => {
                const tiles = Array.from(document.querySelectorAll('.kpi-tile'));
                if (tiles.length < 3) {
                    return false;
                }

                const values = tiles.slice(0, 3).map(tile =>
                    tile.querySelector('.kpi-number .value')?.textContent?.trim() ?? '');
                return expected.every((value, index) => values[index] === String(value));
            }
            """,
            expected,
            new() { Timeout = 20000 });

        var titles = await page.Locator(".kpi-tile h4").AllInnerTextsAsync();
        Assert.True(titles.Count >= 3, $"Expected at least three KPI tiles, found {titles.Count}.");
        Assert.All(titles.Take(3), title => Assert.False(string.IsNullOrWhiteSpace(title), "A KPI tile rendered without its user-facing title."));
    }

    /// <summary>
    /// Captures the loaded dashboard into the deterministic E2E artifact directory. The screenshot is
    /// taken only after <see cref="WaitForDashboardCountsAsync"/> has proven the backend-loaded values.
    /// </summary>
    /// <param name="page">Page on the loaded post-login dashboard.</param>
    /// <param name="artifactBaseName">Topology-specific artifact base name without extension.</param>
    public static async Task CaptureDashboardScreenshotAsync(IPage page, string artifactBaseName)
    {
        await page.ScreenshotAsync(new()
        {
            Path = ArtifactPath(artifactBaseName, "dashboard"),
            FullPage = true
        });
    }

    /// <summary>
    /// Follows the contacts KPI into the contacts list, proves that the concrete seeded master-data rows
    /// are rendered through the authenticated post-login circuit, and captures that list as a second
    /// visual artifact.
    /// </summary>
    /// <param name="page">Page on the loaded post-login dashboard.</param>
    /// <param name="artifactBaseName">Topology-specific artifact base name without extension.</param>
    public static async Task CaptureContactsListEvidenceAsync(IPage page, string artifactBaseName)
    {
        await page.Locator(".kpi-tile").First.Locator("a.kpi-number-link").ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.EndsWith("/list/contacts", StringComparison.OrdinalIgnoreCase));

        foreach (var name in VisibleContactNames)
        {
            var escapedName = name.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
            await page.Locator($"td[title=\"{escapedName}\"]").WaitForAsync(new() { Timeout = 10000 });
        }

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.ScreenshotAsync(new()
        {
            Path = ArtifactPath(artifactBaseName, "contacts"),
            FullPage = true
        });
    }

    private static async Task<int> GetCountAsync(IPage page, string pathPrefix, string endpoint)
    {
        var response = await BrowserApiHelper.GetJsonAsync<CountResponse>(page, ApiPath(pathPrefix, endpoint));
        return response.Count;
    }

    private static string ApiPath(string pathPrefix, string endpoint)
        => string.IsNullOrWhiteSpace(pathPrefix)
            ? $"api/{endpoint}"
            : $"{pathPrefix}/api/{endpoint}";

    private static string ArtifactPath(string artifactBaseName, string kind)
    {
        var artifactDir = Path.Combine(GetRepoRoot(), "TestResults", "E2E", "artifacts");
        Directory.CreateDirectory(artifactDir);
        return Path.Combine(artifactDir, $"{artifactBaseName}-{kind}.png");
    }

    private static string GetRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "FinanceManager.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? AppContext.BaseDirectory;
    }

    private sealed record CountResponse(int Count);

    internal sealed record DashboardExpectation(int ContactsCount, int ActiveSavingsPlansCount, int SecuritiesCount);
}
