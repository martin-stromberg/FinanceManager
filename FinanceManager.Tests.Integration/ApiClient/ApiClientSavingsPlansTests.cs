using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// End-to-end test for the savings plans API, covering create/get/update, the reachability analysis
/// endpoint, and the archive-then-delete lifecycle.
/// </summary>
public class ApiClientSavingsPlansTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientSavingsPlansTests"/> class.
    /// </summary>
    /// <param name="factory">Shared web application factory providing the in-memory test server.</param>
    public ApiClientSavingsPlansTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private FinanceManager.Shared.ApiClient CreateClient()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        return new FinanceManager.Shared.ApiClient(http);
    }

    private async Task EnsureAuthenticatedAsync(FinanceManager.Shared.ApiClient api)
    {
        var username = $"user_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));
    }

    /// <summary>
    /// Walks a savings plan through create, get, update (switching type, amount, target date and
    /// interval in one step), the reachability-analysis endpoint, and archive-then-delete - the
    /// baseline regression guard for the savings-plan CRUD contract and its analysis integration.
    /// </summary>
    [Fact]
    public async Task SavingsPlans_Flow_CRUD_Analysis_Symbols()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // initial list and count
        var list = await api.SavingsPlans_ListAsync(ct: TestContext.Current.CancellationToken);
        Assert.NotNull(list);
        var cnt = await api.SavingsPlans_CountAsync(ct: TestContext.Current.CancellationToken);
        TestAssert.GreaterThanOrEqualTo(cnt, 0);

        // create
        var createReq = new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanCreateRequest("Plan A", FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanType.OneTime, 100m, DateTime.UtcNow.Date.AddMonths(6), null, null, null);
        var created = await api.SavingsPlans_CreateAsync(createReq, TestContext.Current.CancellationToken);
        Assert.NotNull(created);
        Assert.Equal("Plan A", created!.Name);

        // get
        var got = await api.SavingsPlans_GetAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(got);
        Assert.Equal(created.Id, got!.Id);

        // update
        var updateReq = new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanCreateRequest("Plan B", FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanType.Recurring, 200m, DateTime.UtcNow.Date.AddMonths(12), FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanInterval.Monthly, null, "CN-123");
        var updated = await api.SavingsPlans_UpdateAsync(created.Id, updateReq, TestContext.Current.CancellationToken);
        Assert.NotNull(updated);
        Assert.Equal("Plan B", updated!.Name);
        Assert.Equal("CN-123", updated!.ContractNumber);

        // analyze
        var analysis = await api.SavingsPlans_AnalyzeAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(analysis);
        Assert.Equal(created.Id, analysis!.PlanId);

        // archive then delete
        var archived = await api.SavingsPlans_ArchiveAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.True(archived);
        var deleted = await api.SavingsPlans_DeleteAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.True(deleted);
        var gone = await api.SavingsPlans_GetAsync(created.Id, TestContext.Current.CancellationToken);
        Assert.Null(gone);
    }
}
