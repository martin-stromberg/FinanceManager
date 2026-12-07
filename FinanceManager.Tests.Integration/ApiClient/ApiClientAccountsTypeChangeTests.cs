using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Accounts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// Integration tests for the rule-bound account-type change contract of <c>PUT /api/accounts/{id}</c>:
/// a change to or from a rule-bound type (<see cref="RuleBoundAccountTypes"/>, currently
/// <see cref="AccountType.CreditCard"/>) is rejected with HTTP 400
/// <c>Err_AccountTypeChangeRequiresConfirmation</c> unless the request carries
/// <c>confirmRuleBoundTypeChange: true</c>; changes between unbound types need no flag.
/// </summary>
public sealed class ApiClientAccountsTypeChangeTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientAccountsTypeChangeTests"/> class.
    /// </summary>
    /// <param name="factory">The factory.</param>
    public ApiClientAccountsTypeChangeTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Registers a fresh user and seeds a bank contact plus an account of the given type owned by
    /// that user. Returns the authenticated HTTP client, the account id and the bank contact id
    /// (the update payload must keep the existing bank reference — it is required).
    /// </summary>
    /// <param name="initialType">The account type the seeded account starts with.</param>
    /// <returns>The authenticated HTTP client, the account id and the bank contact id.</returns>
    private async Task<(HttpClient Http, Guid AccountId, Guid BankContactId)> CreateUserWithAccountAsync(AccountType initialType)
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var api = new FinanceManager.Shared.ApiClient(http);
        var username = $"typechg_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null), TestContext.Current.CancellationToken);

        Guid accountId, bankId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var owner = await db.Users.Where(u => u.UserName == username).Select(u => u.Id).SingleAsync(TestContext.Current.CancellationToken);
            var bank = new Contact(owner, "Type Change Bank", ContactType.Bank, null);
            db.Contacts.Add(bank);
            var account = new Account(owner, initialType, "Type Change Acc", "DE00 0000", bank.Id);
            db.Accounts.Add(account);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            (accountId, bankId) = (account.Id, bank.Id);
        }
        return (http, accountId, bankId);
    }

    /// <summary>PUTs an update request for the account and returns the raw response.</summary>
    /// <param name="http">The authenticated HTTP client.</param>
    /// <param name="accountId">The account to update.</param>
    /// <param name="bankContactId">The bank contact kept in the update payload.</param>
    /// <param name="type">The requested account type.</param>
    /// <param name="confirm">Whether the rule-bound type change is confirmed.</param>
    /// <returns>The raw HTTP response.</returns>
    private static Task<HttpResponseMessage> PutTypeAsync(HttpClient http, Guid accountId, Guid bankContactId, AccountType type, bool confirm)
        => http.PutAsJsonAsync($"/api/accounts/{accountId}",
            new AccountUpdateRequest("Type Change Acc", type, "DE00 0000", bankContactId, null, null,
                SavingsPlanExpectation.Optional, SecurityProcessingEnabled: true, ConfirmRuleBoundTypeChange: confirm),
            TestContext.Current.CancellationToken);

    /// <summary>Reads the persisted type of the account directly from the database.</summary>
    /// <param name="accountId">The account to read.</param>
    /// <returns>The persisted account type.</returns>
    private async Task<AccountType> ReadTypeAsync(Guid accountId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Accounts.AsNoTracking().Where(a => a.Id == accountId).Select(a => a.Type).SingleAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Giro→CreditCard (change TO a rule-bound type) without <c>confirmRuleBoundTypeChange</c>
    /// must be rejected with HTTP 400 carrying the stable error code and must leave the persisted
    /// type untouched.
    /// </summary>
    [Fact]
    public async Task Update_ToRuleBoundType_WithoutConfirm_Returns400()
    {
        var (http, accountId, bankId) = await CreateUserWithAccountAsync(AccountType.Giro);

        var response = await PutTypeAsync(http, accountId, bankId, AccountType.CreditCard, confirm: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("Err_AccountTypeChangeRequiresConfirmation", body.GetProperty("error").GetString());
        Assert.Equal(AccountType.Giro, (await ReadTypeAsync(accountId)));
    }

    /// <summary>
    /// CreditCard→Giro (change FROM a rule-bound type) without confirmation must be rejected the
    /// same way — the rule applies in both directions.
    /// </summary>
    [Fact]
    public async Task Update_FromRuleBoundType_WithoutConfirm_Returns400()
    {
        var (http, accountId, bankId) = await CreateUserWithAccountAsync(AccountType.CreditCard);

        var response = await PutTypeAsync(http, accountId, bankId, AccountType.Giro, confirm: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("Err_AccountTypeChangeRequiresConfirmation", body.GetProperty("error").GetString());
        Assert.Equal(AccountType.CreditCard, (await ReadTypeAsync(accountId)));
    }

    /// <summary>
    /// With <c>confirmRuleBoundTypeChange: true</c> the same Giro→CreditCard change is applied and
    /// the updated DTO and the persisted record carry the new type.
    /// </summary>
    [Fact]
    public async Task Update_ToRuleBoundType_WithConfirm_Applies()
    {
        var (http, accountId, bankId) = await CreateUserWithAccountAsync(AccountType.Giro);

        var response = await PutTypeAsync(http, accountId, bankId, AccountType.CreditCard, confirm: true);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<AccountDto>(TestContext.Current.CancellationToken);
        Assert.Equal(AccountType.CreditCard, updated!.Type);
        Assert.Equal(AccountType.CreditCard, (await ReadTypeAsync(accountId)));
    }

    /// <summary>
    /// A change between two unbound types (Giro→Savings) requires no confirmation flag and is
    /// applied directly.
    /// </summary>
    [Fact]
    public async Task Update_UnboundTypeChange_NoConfirmNeeded()
    {
        var (http, accountId, bankId) = await CreateUserWithAccountAsync(AccountType.Giro);

        var response = await PutTypeAsync(http, accountId, bankId, AccountType.Savings, confirm: false);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<AccountDto>(TestContext.Current.CancellationToken);
        Assert.Equal(AccountType.Savings, updated!.Type);
        Assert.Equal(AccountType.Savings, (await ReadTypeAsync(accountId)));
    }

    /// <summary>
    /// A PUT body without a <c>type</c> field must keep the stored type — deserializing a missing
    /// <c>type</c> must not silently reset a <see cref="AccountType.Savings"/> account to the enum
    /// default <see cref="AccountType.Giro"/>.
    /// </summary>
    [Fact]
    public async Task Update_WithoutTypeField_KeepsStoredType()
    {
        var (http, accountId, bankId) = await CreateUserWithAccountAsync(AccountType.Savings);

        var response = await http.PutAsJsonAsync($"/api/accounts/{accountId}",
            new { name = "Type Change Acc", iban = "DE00 0000", bankContactId = bankId, savingsPlanExpectation = (short)SavingsPlanExpectation.Optional },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<AccountDto>(TestContext.Current.CancellationToken);
        Assert.Equal(AccountType.Savings, updated!.Type);
        Assert.Equal(AccountType.Savings, (await ReadTypeAsync(accountId)));
    }
}
