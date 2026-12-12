using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using FinanceManager.Shared.Dtos.Postings;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// End-to-end coverage for the account posting-rule endpoints (Issue #541): rule CRUD via REST,
/// validation of the pattern and posting type, owner isolation between users and enqueueing the
/// posting-type re-evaluation background task.
/// </summary>
public class ApiClientAccountPostingRulesTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>Initializes the test with the shared in-memory web application factory.</summary>
    /// <param name="factory">The shared in-memory test host used to spin up API clients.</param>
    public ApiClientAccountPostingRulesTests(TestWebApplicationFactory factory)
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

    private static Task<AccountDto> CreateGiroAccountAsync(FinanceManager.Shared.ApiClient api, string name)
    {
        return api.CreateAccountAsync(
            new AccountCreateRequest(name, AccountType.Giro, null, null, $"Bank {name}", null, SavingsPlanExpectation.None),
            TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Full rule life cycle: the list starts empty, a created rule is returned ordered, an upsert
    /// with an existing id updates the rule in place, and a delete removes it again.
    /// </summary>
    [Fact]
    public async Task PostingRules_Create_Update_List_Remove()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);
        var account = await CreateGiroAccountAsync(api, $"Konto_{Guid.NewGuid():N}");

        var rules = await api.GetPostingRulesAsync(account.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(rules);
        Assert.Empty(rules);

        await api.UpsertPostingRuleAsync(account.Id,
            new AccountPostingRuleUpsertRequest(null, PostingRuleField.Subject, "Zins", BankPostingType.Interest, 0),
            TestContext.Current.CancellationToken);
        await api.UpsertPostingRuleAsync(account.Id,
            new AccountPostingRuleUpsertRequest(null, PostingRuleField.BookingDescription, "Kapitalertragssteuer", BankPostingType.Tax, 1),
            TestContext.Current.CancellationToken);

        rules = await api.GetPostingRulesAsync(account.Id, TestContext.Current.CancellationToken);
        Assert.Equal(2, (rules).Count());
        Assert.Equal(PostingRuleField.Subject, rules[0].Field);
        Assert.Equal("Zins", rules[0].Pattern);
        Assert.Equal(BankPostingType.Interest, rules[0].PostingType);
        Assert.Equal(0, rules[0].OrderIndex);
        Assert.Equal(PostingRuleField.BookingDescription, rules[1].Field);
        Assert.Equal(BankPostingType.Tax, rules[1].PostingType);

        // Upsert with an existing id updates the rule in place.
        var ruleId = rules[0].Id;
        await api.UpsertPostingRuleAsync(account.Id,
            new AccountPostingRuleUpsertRequest(ruleId, PostingRuleField.BookingDescription, "Zinsertrag", BankPostingType.Inflow, 5),
            TestContext.Current.CancellationToken);

        rules = await api.GetPostingRulesAsync(account.Id, TestContext.Current.CancellationToken);
        Assert.Equal(2, (rules).Count());
        var updated = Assert.Single(rules, r => r.Id == ruleId);
        Assert.Equal(PostingRuleField.BookingDescription, updated.Field);
        Assert.Equal("Zinsertrag", updated.Pattern);
        Assert.Equal(BankPostingType.Inflow, updated.PostingType);
        Assert.Equal(5, updated.OrderIndex);

        await api.RemovePostingRuleAsync(account.Id, ruleId, TestContext.Current.CancellationToken);
        rules = await api.GetPostingRulesAsync(account.Id, TestContext.Current.CancellationToken);
        Assert.Equal("Kapitalertragssteuer", Assert.Single(rules).Pattern);
    }

    /// <summary>
    /// Invalid payloads are rejected: an empty pattern fails validation and
    /// <see cref="BankPostingType.Unspecified"/> is rejected by the service.
    /// </summary>
    [Fact]
    public async Task PostingRules_Upsert_RejectsInvalidPayloads()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);
        var account = await CreateGiroAccountAsync(api, $"Konto_{Guid.NewGuid():N}");

        var whitespace = () => api.UpsertPostingRuleAsync(account.Id,
            new AccountPostingRuleUpsertRequest(null, PostingRuleField.Subject, "   ", BankPostingType.Interest, 0),
            TestContext.Current.CancellationToken);
        await Assert.ThrowsAnyAsync<HttpRequestException>(whitespace);
        Assert.False(string.IsNullOrEmpty(api.LastError));

        var unspecified = () => api.UpsertPostingRuleAsync(account.Id,
            new AccountPostingRuleUpsertRequest(null, PostingRuleField.Subject, "Zins", BankPostingType.Unspecified, 0),
            TestContext.Current.CancellationToken);
        await Assert.ThrowsAnyAsync<HttpRequestException>(unspecified);
        Assert.False(string.IsNullOrEmpty(api.LastError));

        var rules = await api.GetPostingRulesAsync(account.Id, TestContext.Current.CancellationToken);
        Assert.Empty(rules);
    }

    /// <summary>
    /// Rules of another user's account are not accessible: upserting and removing both fail,
    /// so no rule data leaks across owners.
    /// </summary>
    [Fact]
    public async Task PostingRules_ForeignAccount_IsRejected()
    {
        var apiOwner = CreateClient();
        await EnsureAuthenticatedAsync(apiOwner);
        var account = await CreateGiroAccountAsync(apiOwner, $"Konto_{Guid.NewGuid():N}");
        await apiOwner.UpsertPostingRuleAsync(account.Id,
            new AccountPostingRuleUpsertRequest(null, PostingRuleField.Subject, "Zins", BankPostingType.Interest, 0),
            TestContext.Current.CancellationToken);
        var ownerRule = (await apiOwner.GetPostingRulesAsync(account.Id, TestContext.Current.CancellationToken)).Single();

        var apiOther = CreateClient();
        await EnsureAuthenticatedAsync(apiOther);

        var upsert = () => apiOther.UpsertPostingRuleAsync(account.Id,
            new AccountPostingRuleUpsertRequest(null, PostingRuleField.Subject, "Fremd", BankPostingType.Tax, 0),
            TestContext.Current.CancellationToken);
        await Assert.ThrowsAnyAsync<HttpRequestException>(upsert);
        Assert.False(string.IsNullOrEmpty(apiOther.LastError));

        var remove = () => apiOther.RemovePostingRuleAsync(account.Id, ownerRule.Id, TestContext.Current.CancellationToken);
        await Assert.ThrowsAnyAsync<HttpRequestException>(remove);
        Assert.False(string.IsNullOrEmpty(apiOther.LastError));

        // The owner's rule must be untouched.
        var rules = await apiOwner.GetPostingRulesAsync(account.Id, TestContext.Current.CancellationToken);
        Assert.Equal("Zins", Assert.Single(rules).Pattern);
    }

    /// <summary>
    /// The reclassify endpoint enqueues a <see cref="BackgroundTaskType.ReevaluatePostingTypes"/>
    /// task for the account; foreign accounts are rejected.
    /// </summary>
    [Fact]
    public async Task PostingTypes_Reclassify_EnqueuesBackgroundTask()
    {
        var api = CreateClient();
        await EnsureAuthenticatedAsync(api);
        var account = await CreateGiroAccountAsync(api, $"Konto_{Guid.NewGuid():N}");

        var info = await api.EnqueuePostingTypeReevaluationAsync(account.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(info);
        Assert.Equal(BackgroundTaskType.ReevaluatePostingTypes, info.Type);
        Assert.NotEqual(Guid.Empty, info.Id);

        var apiOther = CreateClient();
        await EnsureAuthenticatedAsync(apiOther);
        var foreign = () => apiOther.EnqueuePostingTypeReevaluationAsync(account.Id, TestContext.Current.CancellationToken);
        await Assert.ThrowsAnyAsync<HttpRequestException>(foreign);
        Assert.False(string.IsNullOrEmpty(apiOther.LastError));
    }
}
