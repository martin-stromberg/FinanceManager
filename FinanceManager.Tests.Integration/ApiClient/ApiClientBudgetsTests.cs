using FinanceManager.Shared.Dtos.Budget;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// End-to-end test for the budget-planning API: purposes, their rules and per-period overrides, and how
/// the purposes overview aggregates rule occurrences (yearly, monthly, and time-bounded) into per-range
/// budget sums.
/// </summary>
[Collection("IntegrationTests")]
public sealed class ApiClientBudgetsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientBudgetsTests"/> class.
    /// </summary>
    /// <param name="factory">Shared web application factory providing the in-memory test server.</param>
    public ApiClientBudgetsTests(TestWebApplicationFactory factory)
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

    private static async Task EnsureAuthenticatedAsync(FinanceManager.Shared.ApiClient api)
    {
        var username = $"user_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));
    }

    /// <summary>
    /// Walks a budget purpose through create/get/update, three rules with different intervals and end
    /// dates (yearly, open-ended monthly, monthly ending in February), a per-period override, and delete -
    /// verifying along the way that the purposes overview correctly aggregates each rule's occurrences
    /// into the budget sum for a given month range (January includes all three, February excludes the
    /// yearly one, March only the still-open monthly rule).
    /// </summary>
    [Fact]
    public async Task Budgets_Purposes_Rules_Overrides_Flow()
    {
        // Arrange
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // Act + Assert: purposes empty
        var purposes0 = await api.Budgets_ListPurposesAsync(ct: TestContext.Current.CancellationToken);
        Assert.NotNull(purposes0);
        Assert.Empty(purposes0);

        BudgetPurposeDto createdPurpose;
        try
        {
            // Create purpose
            // Use an actual existing contact category so SourceName can be resolved.
            var groupId = (await api.ContactCategories_CreateAsync(new FinanceManager.Shared.Dtos.Contacts.ContactCategoryCreateRequest("GroceriesGroup"), TestContext.Current.CancellationToken)).Id;

            createdPurpose = await api.Budgets_CreatePurposeAsync(new BudgetPurposeCreateRequest(
                Name: "Groceries",
                SourceType: BudgetSourceType.ContactGroup,
                SourceId: groupId,
                Description: null,
                BudgetCategoryId: null), TestContext.Current.CancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new Xunit.Sdk.XunitException($"Budget purpose create failed. LastError: '{api.LastError}', LastErrorCode: '{api.LastErrorCode}'");
        }

        Assert.NotEqual(Guid.Empty, createdPurpose.Id);
        Assert.Equal("Groceries", createdPurpose.Name);
        Assert.Equal(BudgetValuationType.ExactPostings, createdPurpose.ValuationType);

        // Get purpose
        var gotPurpose = await api.Budgets_GetPurposeAsync(createdPurpose.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(gotPurpose);
        Assert.Equal(createdPurpose.Id, gotPurpose!.Id);
        Assert.Equal(BudgetValuationType.ExactPostings, gotPurpose.ValuationType);

        // Update purpose
        var updatedPurpose = await api.Budgets_UpdatePurposeAsync(createdPurpose.Id, new BudgetPurposeUpdateRequest(
            Name: "Groceries2",
            SourceType: BudgetSourceType.ContactGroup,
            SourceId: createdPurpose.SourceId,
            Description: "desc",
            BudgetCategoryId: null,
            ValuationType: BudgetValuationType.TotalBudget), TestContext.Current.CancellationToken);

        Assert.NotNull(updatedPurpose);
        Assert.Equal("Groceries2", updatedPurpose!.Name);
        Assert.Equal("desc", updatedPurpose.Description);
        Assert.Equal(BudgetValuationType.TotalBudget, updatedPurpose.ValuationType);

        // Create rules (one yearly in January, one monthly)
        var ruleYearlyJan = await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: createdPurpose.Id,
            BudgetCategoryId: null,
            Amount: 90m,
            Interval: BudgetIntervalType.Yearly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(2026, 1, 1),
            EndDate: null), TestContext.Current.CancellationToken);

        var ruleMonthly = await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: createdPurpose.Id,
            BudgetCategoryId: null,
            Amount: 10m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(2026, 1, 1),
            EndDate: null), TestContext.Current.CancellationToken);

        // Create a monthly rule that ends after February 2026
        var ruleMonthlyEndsFeb = await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: createdPurpose.Id,
            BudgetCategoryId: null,
            Amount: 5m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(2026, 1, 1),
            EndDate: new DateOnly(2026, 2, 28)), TestContext.Current.CancellationToken);

        Assert.NotEqual(Guid.Empty, ruleYearlyJan.Id);
        Assert.NotEqual(Guid.Empty, ruleMonthly.Id);
        Assert.NotEqual(Guid.Empty, ruleMonthlyEndsFeb.Id);

        // List rules
        var rules = await api.Budgets_ListRulesByPurposeAsync(createdPurpose.Id, TestContext.Current.CancellationToken);
        Assert.Equal(3, (rules).Count());

        // Purposes overview with range filter: February 2026 should include monthly occurrence (10) + ending rule (5)
        var febPurposes = await api.Budgets_ListPurposesAsync(skip: 0, take: 200, sourceType: null, q: null, from: new DateOnly(2026, 2, 1), to: new DateOnly(2026, 2, 28), ct: TestContext.Current.CancellationToken);

        Assert.Equal(1, (febPurposes).Count());
        Assert.Equal(createdPurpose.Id, febPurposes[0].Id);
        Assert.Equal(3, febPurposes[0].RuleCount);
        Assert.Equal(15m, febPurposes[0].BudgetSum);
        Assert.Equal(0m, febPurposes[0].ActualSum);
        Assert.Equal(-15m, febPurposes[0].Variance);
        Assert.NotNull(febPurposes[0].SourceName);

        // Purposes overview with range filter: January 2026 should include yearly + monthly + ending rule (90 + 10 + 5)
        var janPurposes = await api.Budgets_ListPurposesAsync(skip: 0, take: 200, sourceType: null, q: null, from: new DateOnly(2026, 1, 1), to: new DateOnly(2026, 1, 31), ct: TestContext.Current.CancellationToken);

        Assert.Equal(1, (janPurposes).Count());
        Assert.Equal(createdPurpose.Id, janPurposes[0].Id);
        Assert.Equal(3, janPurposes[0].RuleCount);
        Assert.Equal(105m, janPurposes[0].BudgetSum);
        Assert.Equal(0m, janPurposes[0].ActualSum);
        Assert.Equal(-105m, janPurposes[0].Variance);
        Assert.NotNull(janPurposes[0].SourceName);

        // Purposes overview with range filter: March 2026 should include only the non-ending monthly rule (10)
        var marPurposes = await api.Budgets_ListPurposesAsync(skip: 0, take: 200, sourceType: null, q: null, from: new DateOnly(2026, 3, 1), to: new DateOnly(2026, 3, 31), ct: TestContext.Current.CancellationToken);

        Assert.Equal(1, (marPurposes).Count());
        Assert.Equal(createdPurpose.Id, marPurposes[0].Id);
        Assert.Equal(3, marPurposes[0].RuleCount);
        Assert.Equal(10m, marPurposes[0].BudgetSum);
        Assert.Equal(0m, marPurposes[0].ActualSum);
        Assert.Equal(-10m, marPurposes[0].Variance);
        Assert.NotNull(marPurposes[0].SourceName);

        // Update rule (monthly amount)
        var updatedRule = await api.Budgets_UpdateRuleAsync(ruleMonthly.Id, new BudgetRuleUpdateRequest(
            Amount: 12m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(2026, 1, 1),
            EndDate: null), TestContext.Current.CancellationToken);

        Assert.NotNull(updatedRule);
        Assert.Equal(12m, updatedRule!.Amount);

        // Create override
        var createdOverride = await api.Budgets_CreateOverrideAsync(new BudgetOverrideCreateRequest(
            BudgetPurposeId: createdPurpose.Id,
            Period: new BudgetPeriodKey(2026, 3),
            Amount: 500m), TestContext.Current.CancellationToken);

        Assert.NotEqual(Guid.Empty, createdOverride.Id);

        // List overrides
        var overrides = await api.Budgets_ListOverridesByPurposeAsync(createdPurpose.Id, TestContext.Current.CancellationToken);
        Assert.Equal(1, (overrides).Count());
        Assert.Equal(createdOverride.Id, overrides[0].Id);

        // Update override
        var updatedOverride = await api.Budgets_UpdateOverrideAsync(createdOverride.Id, new BudgetOverrideUpdateRequest(
            Period: new BudgetPeriodKey(2026, 3),
            Amount: 550m), TestContext.Current.CancellationToken);

        Assert.NotNull(updatedOverride);
        Assert.Equal(550m, updatedOverride!.Amount);

        // Delete override
        var delOverrideOk = await api.Budgets_DeleteOverrideAsync(createdOverride.Id, TestContext.Current.CancellationToken);
        Assert.True(delOverrideOk);
        Assert.Null((await api.Budgets_GetOverrideAsync(createdOverride.Id, TestContext.Current.CancellationToken)));

        // Delete rules
        var delRuleOk1 = await api.Budgets_DeleteRuleAsync(ruleYearlyJan.Id, TestContext.Current.CancellationToken);
        Assert.True(delRuleOk1);
        Assert.Null((await api.Budgets_GetRuleAsync(ruleYearlyJan.Id, TestContext.Current.CancellationToken)));

        var delRuleOk2 = await api.Budgets_DeleteRuleAsync(ruleMonthly.Id, TestContext.Current.CancellationToken);
        Assert.True(delRuleOk2);
        Assert.Null((await api.Budgets_GetRuleAsync(ruleMonthly.Id, TestContext.Current.CancellationToken)));

        var delRuleOk3 = await api.Budgets_DeleteRuleAsync(ruleMonthlyEndsFeb.Id, TestContext.Current.CancellationToken);
        Assert.True(delRuleOk3);
        Assert.Null((await api.Budgets_GetRuleAsync(ruleMonthlyEndsFeb.Id, TestContext.Current.CancellationToken)));

        // Delete purpose
        var delPurposeOk = await api.Budgets_DeletePurposeAsync(createdPurpose.Id, TestContext.Current.CancellationToken);
        Assert.True(delPurposeOk);
        Assert.Null((await api.Budgets_GetPurposeAsync(createdPurpose.Id, TestContext.Current.CancellationToken)));
    }

    /// <summary>
    /// Verifies that deleting a budget purpose cascades to its rules, so no orphaned rules remain
    /// referencing a purpose that no longer exists.
    /// </summary>
    [Fact]
    public async Task Budgets_DeletePurpose_ShouldAlsoDeleteRules()
    {
        // Arrange
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // Use an actual existing contact category so SourceName can be resolved.
        var groupId = (await api.ContactCategories_CreateAsync(new FinanceManager.Shared.Dtos.Contacts.ContactCategoryCreateRequest("TestGroup"), TestContext.Current.CancellationToken)).Id;

        BudgetPurposeDto purpose;
        try
        {
            purpose = await api.Budgets_CreatePurposeAsync(new BudgetPurposeCreateRequest(
                Name: "TestPurpose",
                SourceType: BudgetSourceType.ContactGroup,
                SourceId: groupId,
                Description: null,
                BudgetCategoryId: null), TestContext.Current.CancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new Xunit.Sdk.XunitException($"Budget purpose create failed. LastError: '{api.LastError}', LastErrorCode: '{api.LastErrorCode}'");
        }

        var rule1 = await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: purpose.Id,
            BudgetCategoryId: null,
            Amount: 10m,
            Interval: BudgetIntervalType.Monthly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(2026, 1, 1),
            EndDate: null), TestContext.Current.CancellationToken);

        var rule2 = await api.Budgets_CreateRuleAsync(new BudgetRuleCreateRequest(
            BudgetPurposeId: purpose.Id,
            BudgetCategoryId: null,
            Amount: 20m,
            Interval: BudgetIntervalType.Yearly,
            CustomIntervalMonths: null,
            StartDate: new DateOnly(2026, 1, 1),
            EndDate: null), TestContext.Current.CancellationToken);

        Assert.Equal(2, ((await api.Budgets_ListRulesByPurposeAsync(purpose.Id, TestContext.Current.CancellationToken))).Count());

        // Act
        var deleted = await api.Budgets_DeletePurposeAsync(purpose.Id, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(deleted);
        Assert.Null((await api.Budgets_GetPurposeAsync(purpose.Id, TestContext.Current.CancellationToken)));

        Assert.Null((await api.Budgets_GetRuleAsync(rule1.Id, TestContext.Current.CancellationToken)));
        Assert.Null((await api.Budgets_GetRuleAsync(rule2.Id, TestContext.Current.CancellationToken)));
    }
}
