using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Securities;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Securities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Real end-to-end protocol acceptance of <c>fm_posting_reverse</c> over true <c>tools/call</c>
/// JSON-RPC round-trips against the live <c>/mcp</c> endpoint: a production-shaped security posting
/// without <c>AccountId</c> (bank/fee/tax postings in the same group) passes the enqueue pre-check,
/// parks as a persistent pending request, is approved over the approval API, executed by the hosted
/// queue dispatcher and reported through <c>fm_task_status</c> — with the final persistent group
/// reversal verified directly on the <see cref="AppDbContext"/>.
/// </summary>
public sealed class McpPostingReverseEndToEndTests : McpIntegrationTestBase
{
    /// <summary>Initializes the suite with MCP enabled and a fast executor poll interval.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public McpPostingReverseEndToEndTests(TestWebApplicationFactory factory) : base(factory)
    {
        factory.ConfigurationOverrides["Mcp:Approval:ExecutorPollSeconds"] = "1";
    }

    /// <summary>
    /// Seeds a production-shaped security booking group for the user: an owner-carrying security,
    /// a bank posting with account plus security/fee/tax postings with <c>accountId: null</c> in one
    /// shared group, with signed amounts as produced by the statement booking pipeline.
    /// </summary>
    /// <param name="username">The registered user owning the data.</param>
    /// <returns>The security buy posting id, the bank posting id, the group id and the account id.</returns>
    private async Task<(Guid securityPostingId, Guid bankPostingId, Guid groupId, Guid accountId)> SeedSecurityReversalGroupAsync(string username)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.UserName == username, TestContext.Current.CancellationToken);

        var bankContact = new Contact(user.Id, "Test Bank", ContactType.Bank, null);
        db.Contacts.Add(bankContact);
        var account = new Account(user.Id, AccountType.Giro, "MCP Reversal Account", null, bankContact.Id);
        db.Accounts.Add(account);
        var security = new Security(user.Id, "Test ETF", "DE000MCP0001", null, null, "EUR", null);
        db.Securities.Add(security);

        var groupId = Guid.NewGuid();
        var bankPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null,
            new DateTime(2025, 5, 1), -1050m, "ETF Kauf", null, null, null);
        bankPosting.SetGroup(groupId);
        var securityPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            new DateTime(2025, 5, 1), -1000m, "ETF Kauf", null, null, SecurityPostingSubType.Buy, 10m);
        securityPosting.SetGroup(groupId);
        var feePosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            new DateTime(2025, 5, 1), -30m, "Ordergebühr", null, null, SecurityPostingSubType.Fee);
        feePosting.SetGroup(groupId);
        var taxPosting = new Posting(Guid.NewGuid(), PostingKind.Security, null, null, null, security.Id,
            new DateTime(2025, 5, 1), -20m, "Kapitalertragsteuer", null, null, SecurityPostingSubType.Tax);
        taxPosting.SetGroup(groupId);
        db.Postings.AddRange(bankPosting, securityPosting, feePosting, taxPosting);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return (securityPosting.Id, bankPosting.Id, groupId, account.Id);
    }

    /// <summary>
    /// Full approval flow over real protocol calls: enqueue pre-check passes, the request is persistently
    /// pending, approval plus queue execution reverse the whole production-shaped group.
    /// </summary>
    [Fact]
    public async Task FmPostingReverse_ToolsCall_SecurityPostingWithoutAccount_CompletesApprovalAndReversesGroup()
    {
        // Arrange – register the user and seed the production-shaped security reversal group
        var username = $"mcp_rev_{Guid.NewGuid():N}";
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var api = CreateApiClient();
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null), TestContext.Current.CancellationToken);
        var (securityPostingId, bankPostingId, groupId, accountId) = await SeedSecurityReversalGroupAsync(username);

        // PAT with PerAction approval mode at the highest standard level (Buchhalter = 3, PerAction = 0)
        var pat = await CreateAccessTokenAsync(client, username, level: 3, approvalMode: 0);
        using var mcpClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        mcpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pat);

        // Act 1 – tools/call fm_posting_reverse: the enqueue pre-check passes and yields a task reference
        var callResult = await CallToolAsync(mcpClient, "fm_posting_reverse",
            new { postingId = securityPostingId.ToString() }, id: 1);
        var structured = callResult.GetProperty("structuredContent");
        Assert.True(structured.GetProperty("queued").GetBoolean());
        var requestId = structured.GetProperty("requestId").GetGuid();

        // Assert – the request is persistently pending in the approval queue
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var request = await db.AiActionRequests.SingleAsync(r => r.Id == requestId, TestContext.Current.CancellationToken);
            Assert.Equal(AiActionRequestStatus.Pending, (AiActionRequestStatus)request.Status);
        }

        // Act 2 – approve the request through the approval API (JWT-authenticated)
        var jwt = TestJwtTokens.Create(_factory.Services, JwtKey, username: username);
        using var approveClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        approveClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        var approveResponse = await approveClient.PostAsJsonAsync($"api/mcp-approvals/{requestId}/approve",
            new { decisionComment = (string?)null }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, approveResponse.StatusCode);

        // Act 3 – the hosted queue dispatcher resumes and executes the request. The status transition is
        // awaited on the database (read-only, no audit-chain writes): concurrent fm_task_status polls write
        // their own ToolCall audit records for the same owner chain and would race the execution-time audit
        // staging on the single-writer sequence. The protocol-level status proof follows after completion.
        var deadline = DateTime.UtcNow.AddSeconds(60);
        AiActionRequestStatus terminalStatus = AiActionRequestStatus.Pending;
        while (DateTime.UtcNow < deadline)
        {
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var status = await db.AiActionRequests.AsNoTracking()
                    .Where(r => r.Id == requestId)
                    .Select(r => r.Status)
                    .SingleAsync(TestContext.Current.CancellationToken);
                terminalStatus = (AiActionRequestStatus)status;
                if (terminalStatus is AiActionRequestStatus.Executed or AiActionRequestStatus.Failed
                    or AiActionRequestStatus.Rejected or AiActionRequestStatus.Expired)
                {
                    break;
                }
            }
            await Task.Delay(500, TestContext.Current.CancellationToken);
        }
        Assert.True(terminalStatus == AiActionRequestStatus.Executed, $"request did not reach Executed in time; last state: {terminalStatus}");

        // Assert – fm_task_status over a real tools/call reports the successful end state incl. applied=true
        var statusResult = await CallToolAsync(mcpClient, "fm_task_status",
            new { requestId = requestId.ToString() }, id: 2);
        var requests = statusResult.GetProperty("structuredContent").GetProperty("requests");
        Assert.True(requests.GetArrayLength() > 0);
        var detail = requests[0];
        Assert.Equal("Executed", detail.GetProperty("status").GetString());
        Assert.Contains("\"applied\":true", detail.GetRawText());

        // Assert – final persistent group reversal verified directly on the database
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var originals = await db.Postings.Where(p => p.GroupId == groupId).ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(4, originals.Count);
            Assert.All(originals, p => Assert.True(p.IsReversed));

            var reversals = await db.Postings
                .Where(p => originals.Select(o => o.Id).Contains(p.ReversalForPostingId!.Value))
                .ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(4, reversals.Count);
            Assert.All(reversals, r => Assert.True(r.Amount > 0m));
            Assert.Single(reversals.Select(r => r.GroupId).Distinct());

            // the reversal statement draft is based on the account of the group's bank posting
            var reversalBank = reversals.Single(r => r.Kind == PostingKind.Bank);
            Assert.Equal(accountId, reversalBank.AccountId);
            var draft = await db.StatementDrafts
                .FirstOrDefaultAsync(d => d.DetectedAccountId == accountId && d.OriginalFileName.StartsWith("REVERSAL_"),
                    TestContext.Current.CancellationToken);
            Assert.NotNull(draft);
        }
    }
}
