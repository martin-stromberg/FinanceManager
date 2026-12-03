using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// End-to-end coverage of the rule-bound account-type change over the real <c>/mcp</c> surface:
/// <c>fm_accounts_manage</c> (<c>update</c>) rejects a change to or from a rule-bound type
/// (<see cref="AccountType.CreditCard"/>) without <c>confirmAccountTypeChange: true</c> with a
/// tool-level <c>isError</c> result, and applies it when the flag is set — mirroring the
/// confirmation dialog of the card UI and the HTTP 400 of the REST endpoint.
/// </summary>
public sealed class McpAccountsManageTypeChangeTests : McpIntegrationTestBase
{
    /// <summary>Initializes the suite with a dedicated factory where MCP is enabled.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public McpAccountsManageTypeChangeTests(TestWebApplicationFactory factory) : base(factory)
    {
    }

    /// <summary>
    /// Registers a fresh user and seeds a bank contact plus an account of the given type.
    /// Returns the username and the account id.
    /// </summary>
    /// <param name="initialType">The account type the seeded account starts with.</param>
    /// <returns>The username of the registered user and the account id.</returns>
    private async Task<(string Username, Guid AccountId)> CreateUserWithAccountAsync(AccountType initialType)
    {
        var api = CreateApiClient();
        var username = $"mcptype_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null));

        Guid accountId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var owner = await db.Users.Where(u => u.UserName == username).Select(u => u.Id).SingleAsync(TestContext.Current.CancellationToken);
            var bank = new Contact(owner, "Mcp Type Bank", ContactType.Bank, null);
            db.Contacts.Add(bank);
            var account = new Account(owner, initialType, "Mcp Type Acc", "DE00 0000", bank.Id);
            db.Accounts.Add(account);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            accountId = account.Id;
        }
        return (username, accountId);
    }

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
    /// Raw <c>tools/call</c> without the error unwrapping of <see cref="McpIntegrationTestBase.CallToolAsync"/> —
    /// needed to inspect a tool-level <c>isError</c> result.
    /// </summary>
    /// <param name="client">The authenticated MCP HTTP client.</param>
    /// <param name="toolName">The MCP tool name.</param>
    /// <param name="arguments">The tool arguments object.</param>
    /// <param name="id">The JSON-RPC request id.</param>
    /// <returns>The <c>result</c> element of the JSON-RPC response.</returns>
    private async Task<JsonElement> CallToolRawAsync(HttpClient client, string toolName, object arguments, int id)
    {
        var response = await client.PostAsJsonAsync("/mcp", new
        {
            jsonrpc = "2.0",
            id,
            method = "tools/call",
            @params = new { name = toolName, arguments }
        }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var doc = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.False(doc.TryGetProperty("error", out _), $"unexpected JSON-RPC error: {doc.GetRawText()}");
        return doc.GetProperty("result");
    }

    /// <summary>
    /// Giro→CreditCard over MCP without <c>confirmAccountTypeChange</c> must surface the
    /// service-side guard as a tool-level <c>isError</c> result whose text carries
    /// <c>Err_AccountTypeChangeRequiresConfirmation</c>; the persisted type stays Giro.
    /// Retried with the flag set, the same call answers <c>applied: true</c> and the new type.
    /// </summary>
    [Fact]
    public async Task Manage_UpdateType_RequiresConfirmAccountTypeChange()
    {
        var (username, accountId) = await CreateUserWithAccountAsync(AccountType.Giro);

        using var client = _factory.CreateClient();
        // Buchhalter + durable pre-approval → write ops run directly.
        var pat = await CreateAccessTokenAsync(client, username, level: 3 /* Buchhalter */, approvalMode: 1 /* PreApproved */);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        var rejected = await CallToolRawAsync(client, "fm_accounts_manage",
            new { operation = "update", accountId = accountId.ToString(), accountType = "CreditCard" }, id: 1);
        rejected.GetProperty("isError").GetBoolean().Should().BeTrue();
        rejected.GetProperty("content")[0].GetProperty("text").GetString()
            .Should().Contain("Err_AccountTypeChangeRequiresConfirmation");
        (await ReadTypeAsync(accountId)).Should().Be(AccountType.Giro);

        var applied = await CallToolAsync(client, "fm_accounts_manage",
            new { operation = "update", accountId = accountId.ToString(), accountType = "CreditCard", confirmAccountTypeChange = true }, id: 2);
        var content = applied.GetProperty("structuredContent");
        content.GetProperty("applied").GetBoolean().Should().BeTrue();
        content.GetProperty("changedFields").EnumerateArray().Select(e => e.GetString())
            .Should().Contain("AccountType");
        content.GetProperty("account").GetProperty("accountType").GetString().Should().Be("CreditCard");
        (await ReadTypeAsync(accountId)).Should().Be(AccountType.CreditCard);
    }

    /// <summary>
    /// The reverse direction (CreditCard→Giro) is guarded identically: without the confirmation
    /// flag the tool answers <c>isError</c> and leaves the type untouched.
    /// </summary>
    [Fact]
    public async Task Manage_UpdateType_FromRuleBound_RequiresConfirm()
    {
        var (username, accountId) = await CreateUserWithAccountAsync(AccountType.CreditCard);

        using var client = _factory.CreateClient();
        var pat = await CreateAccessTokenAsync(client, username, level: 3 /* Buchhalter */, approvalMode: 1 /* PreApproved */);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        var rejected = await CallToolRawAsync(client, "fm_accounts_manage",
            new { operation = "update", accountId = accountId.ToString(), accountType = "Giro" }, id: 1);
        rejected.GetProperty("isError").GetBoolean().Should().BeTrue();
        rejected.GetProperty("content")[0].GetProperty("text").GetString()
            .Should().Contain("Err_AccountTypeChangeRequiresConfirmation");
        (await ReadTypeAsync(accountId)).Should().Be(AccountType.CreditCard);
    }

    /// <summary>
    /// A change between two unbound types (Giro→Savings) applies without any confirmation flag —
    /// the guard only covers rule-bound types.
    /// </summary>
    [Fact]
    public async Task Manage_UpdateType_Unbound_NoConfirmNeeded()
    {
        var (username, accountId) = await CreateUserWithAccountAsync(AccountType.Giro);

        using var client = _factory.CreateClient();
        var pat = await CreateAccessTokenAsync(client, username, level: 3 /* Buchhalter */, approvalMode: 1 /* PreApproved */);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        var applied = await CallToolAsync(client, "fm_accounts_manage",
            new { operation = "update", accountId = accountId.ToString(), accountType = "Savings" }, id: 1);
        var content = applied.GetProperty("structuredContent");
        content.GetProperty("applied").GetBoolean().Should().BeTrue();
        content.GetProperty("changedFields").EnumerateArray().Select(e => e.GetString())
            .Should().Contain("AccountType");
        content.GetProperty("account").GetProperty("accountType").GetString().Should().Be("Savings");
        (await ReadTypeAsync(accountId)).Should().Be(AccountType.Savings);
    }
}
