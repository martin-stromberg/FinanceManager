using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// End-to-end coverage for the savings-plan account-link endpoints and the actual-balance report
/// endpoint: link set/list/remove, the immediate switch of <c>accumulatedAmount</c> to the linked
/// account balances, and the "Istmeldung" correction posting which is rejected for linked plans.
/// </summary>
public class ApiClientSavingsPlanLinksTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>Initializes the test with the shared in-memory web application factory.</summary>
    /// <param name="factory">The shared in-memory test host used to spin up API clients.</param>
    public ApiClientSavingsPlanLinksTests(TestWebApplicationFactory factory)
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
    /// Links an account to a plan, verifies listing, the analysis source switch and the removal
    /// fallback - the core REST contract of the multi-link feature.
    /// </summary>
    [Fact]
    public async Task SavingsPlanAccountLinks_Set_List_Remove_AndAnalysisSwitch()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        var plan = await api.SavingsPlans_CreateAsync(
            new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanCreateRequest("Plan", FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanType.Open, null, null, null, null, null),
            TestContext.Current.CancellationToken);
        var account = await api.CreateAccountAsync(
            new AccountCreateRequest("Vertragskonto", AccountType.Savings, null, null, "Bank", null, SavingsPlanExpectation.None),
            TestContext.Current.CancellationToken);

        // an actual-balance report first so accumulated differs from the (empty) account balance
        var report = await api.SavingsPlans_ReportActualBalanceAsync(plan.Id, new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanActualReportRequest(100m), TestContext.Current.CancellationToken);
        Assert.NotNull(report);
        Assert.Equal(100m, report!.AccumulatedAmount);

        var linkedIds = await api.SavingsPlans_GetLinkedAccountsAsync(plan.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(linkedIds);
        Assert.Empty(linkedIds);

        var added = await api.SavingsPlans_AddAccountLinkAsync(plan.Id, account.Id, TestContext.Current.CancellationToken);
        Assert.True(added);

        linkedIds = await api.SavingsPlans_GetLinkedAccountsAsync(plan.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(linkedIds);

        // accumulated now follows the (empty) linked account balance, not the posting sum
        var analysis = await api.SavingsPlans_AnalyzeAsync(plan.Id, TestContext.Current.CancellationToken);
        Assert.Equal(0m, analysis.AccumulatedAmount);

        // actual-balance reports are rejected for linked plans
        var rejected = await api.SavingsPlans_ReportActualBalanceAsync(plan.Id, new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanActualReportRequest(50m), TestContext.Current.CancellationToken);
        Assert.Null(rejected);
        Assert.False(string.IsNullOrEmpty(api.LastError));

        var removed = await api.SavingsPlans_RemoveAccountLinkAsync(plan.Id, account.Id, TestContext.Current.CancellationToken);
        Assert.True(removed);

        // back to the posting-based evaluation after removing the last link
        analysis = await api.SavingsPlans_AnalyzeAsync(plan.Id, TestContext.Current.CancellationToken);
        Assert.Equal(100m, analysis.AccumulatedAmount);
    }

    /// <summary>
    /// Fachliche Regel: entries of a statement draft whose detected account is linked to a
    /// savings plan must not be assigned to a savings plan — both the dedicated savingsplan
    /// endpoint and the save-all endpoint reject it with SAVINGSPLAN_ACCOUNT_LINKED (409),
    /// while an entry on an unlinked account's draft can still be assigned.
    /// </summary>
    [Fact]
    public async Task StatementEntry_SavingsPlanAssignment_RejectedOnLinkedAccount()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);
        var ct = TestContext.Current.CancellationToken;

        var plan = await api.SavingsPlans_CreateAsync(
            new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanCreateRequest("Plan", FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanType.Open, null, null, null, null, null),
            ct);
        var linkedAccount = await api.CreateAccountAsync(
            new AccountCreateRequest("Verknüpft", AccountType.Savings, null, null, "Bank", null, SavingsPlanExpectation.Optional),
            ct);
        var plainAccount = await api.CreateAccountAsync(
            new AccountCreateRequest("Unverknüpft", AccountType.Savings, null, null, "Bank", null, SavingsPlanExpectation.Optional),
            ct);
        Assert.True((await api.SavingsPlans_AddAccountLinkAsync(plan.Id, linkedAccount.Id, ct)));

        var self = (await api.Contacts_ListAsync(all: true, ct: ct)).First(x => x.Type == FinanceManager.Shared.Dtos.Contacts.ContactType.Self);

        async Task<(Guid DraftId, Guid EntryId)> NewEntryOnAsync(Guid accountId, string fileName)
        {
            var draft = await api.StatementDrafts_CreateAsync(fileName, ct);
            Assert.NotNull(draft);
            var withAccount = await api.StatementDrafts_SetAccountAsync(draft!.DraftId, accountId, ct);
            Assert.NotNull(withAccount);
            var withEntry = await api.StatementDrafts_AddEntryAsync(draft.DraftId, new StatementDraftAddEntryRequest(DateTime.UtcNow.Date, -10m, "Einzahlung"), ct);
            Assert.NotNull(withEntry);
            var entry = withEntry!.Entries.Single();
            Assert.NotNull((await api.StatementDrafts_SetEntryContactAsync(draft.DraftId, entry.Id, new StatementDraftSetContactRequest(self.Id), ct)));
            return (draft.DraftId, entry.Id);
        }

        var linked = await NewEntryOnAsync(linkedAccount.Id, "linked.csv");
        var saveAll = await NewEntryOnAsync(linkedAccount.Id, "linked2.csv");
        var plain = await NewEntryOnAsync(plainAccount.Id, "plain.csv");

        // dedicated endpoint: linked account -> 409 with the domain code
        await Assert.ThrowsAsync<HttpRequestException>(
            () => api.StatementDrafts_SetEntrySavingsPlanAsync(linked.DraftId, linked.EntryId, new StatementDraftSetSavingsPlanRequest(plan.Id), ct));
        Assert.Equal("SAVINGSPLAN_ACCOUNT_LINKED", api.LastErrorCode);
        Assert.False(string.IsNullOrEmpty(api.LastError));

        // save-all endpoint: same rejection on the linked account
        await Assert.ThrowsAsync<HttpRequestException>(
            () => api.StatementDrafts_SaveEntryAllAsync(saveAll.DraftId, saveAll.EntryId,
                new StatementDraftSaveEntryAllRequest(self.Id, null, plan.Id, null, null, null, null, null, null), ct));
        Assert.Equal("SAVINGSPLAN_ACCOUNT_LINKED", api.LastErrorCode);

        // unlinked account: assignment works
        var assigned = await api.StatementDrafts_SetEntrySavingsPlanAsync(plain.DraftId, plain.EntryId, new StatementDraftSetSavingsPlanRequest(plan.Id), ct);
        Assert.NotNull(assigned);
        Assert.Equal(plan.Id, assigned!.SavingsPlanId);
    }

    /// <summary>
    /// Error handling of the link endpoints: unknown plans yield null/not-found semantics and a
    /// duplicate link is rejected.
    /// </summary>
    [Fact]
    public async Task SavingsPlanAccountLinks_Duplicate_AndNotFound()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        var plan = await api.SavingsPlans_CreateAsync(
            new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanCreateRequest("Plan", FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanType.Open, null, null, null, null, null),
            TestContext.Current.CancellationToken);
        var account = await api.CreateAccountAsync(
            new AccountCreateRequest("Konto", AccountType.Savings, null, null, "Bank", null, SavingsPlanExpectation.None),
            TestContext.Current.CancellationToken);

        var missing = await api.SavingsPlans_GetLinkedAccountsAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);
        Assert.Null(missing);

        Assert.True((await api.SavingsPlans_AddAccountLinkAsync(plan.Id, account.Id, TestContext.Current.CancellationToken)));
        // duplicate link rejected
        Assert.False((await api.SavingsPlans_AddAccountLinkAsync(plan.Id, account.Id, TestContext.Current.CancellationToken)));
        Assert.Equal("Err_Link_Duplicate", api.LastErrorCode);
        Assert.False(string.IsNullOrEmpty(api.LastError));
        Assert.DoesNotContain("\"code\"", api.LastError, StringComparison.Ordinal);

        // removing a non-existing link yields false
        Assert.False((await api.SavingsPlans_RemoveAccountLinkAsync(plan.Id, Guid.NewGuid(), TestContext.Current.CancellationToken)));
    }
    /// <summary>
    /// A server-rejected actual-balance report exposes the machine-readable domain error code
    /// without leaking the raw ProblemDetails JSON payload as the user-facing error text.
    /// </summary>
    [Fact]
    public async Task SavingsPlans_ReportActualBalanceAsync_ShouldExposeStructuredError_WhenPlanHasLinkedAccount()
    {
        // Arrange
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);
        var ct = TestContext.Current.CancellationToken;
        var plan = await api.SavingsPlans_CreateAsync(
            new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanCreateRequest("Plan", FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanType.Open, null, null, null, null, null),
            ct);
        var account = await api.CreateAccountAsync(
            new AccountCreateRequest("Vertragskonto", AccountType.Savings, null, null, "Bank", null, SavingsPlanExpectation.None),
            ct);
        Assert.True(await api.SavingsPlans_AddAccountLinkAsync(plan.Id, account.Id, ct));

        // Act
        var rejected = await api.SavingsPlans_ReportActualBalanceAsync(
            plan.Id,
            new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanActualReportRequest(50m),
            ct);

        // Assert
        Assert.Null(rejected);
        Assert.Equal("Err_ActualReport_NotAllowed", api.LastErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(api.LastError));
        Assert.DoesNotContain("\"code\"", api.LastError, StringComparison.Ordinal);
        Assert.DoesNotContain("traceId", api.LastError, StringComparison.Ordinal);
    }

    /// <summary>
    /// A missing plan on the actual-balance report endpoint is read through the same structured
    /// error extraction as domain rejections instead of surfacing the response body as raw JSON.
    /// </summary>
    [Fact]
    public async Task SavingsPlans_ReportActualBalanceAsync_ShouldExposeStructuredError_WhenPlanIsMissing()
    {
        // Arrange
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);

        // Act
        var rejected = await api.SavingsPlans_ReportActualBalanceAsync(
            Guid.NewGuid(),
            new FinanceManager.Shared.Dtos.SavingsPlans.SavingsPlanActualReportRequest(50m),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(rejected);
        Assert.Equal("Err_Invalid_id", api.LastErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(api.LastError));
        Assert.DoesNotContain("\"code\"", api.LastError, StringComparison.Ordinal);
        Assert.DoesNotContain("traceId", api.LastError, StringComparison.Ordinal);
    }

}
