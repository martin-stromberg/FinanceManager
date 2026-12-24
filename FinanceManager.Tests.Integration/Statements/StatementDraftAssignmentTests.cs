using Xunit;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Statements;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceManager.Tests.Integration.Statements;

/// <summary>Exercises assignment through the authenticated HTTP pipeline and persisted SQLite data.</summary>
public sealed class StatementDraftAssignmentTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>Creates the HTTP assignment suite.</summary>
    /// <param name="factory">The shared web application factory.</param>
    public StatementDraftAssignmentTests(TestWebApplicationFactory factory) { _factory = factory; }

    /// <summary>Candidate completeness, ownership, stale selections and historical errors share the real service contract.</summary>
    /// <param name="scenario">The seeded scenario variant to exercise.</param>
    [Theory]
    [InlineData("candidates")]
    [InlineData("invalid-self-free")]
    [InlineData("invalid-self-card")]
    [InlineData("invalid-foreign")]
    [InlineData("invalid-giro")]
    [InlineData("invalid-savings")]
    [InlineData("invalid-missing")]
    [InlineData("valid-free")]
    [InlineData("valid-card")]
    [InlineData("stale")]
    [InlineData("historical")]
    [InlineData("booking")]
    public async Task AssignmentEndpoints_ShouldEnforceIndependentContract_WhenScenarioSelected(string scenario)
    {
        using var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwtTokens.Create(_factory.Services,
            "PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64", includeAdminRole: true));
        var seedId = Guid.NewGuid().ToString("N");
        Guid parentId;
        Guid entryId;
        Guid foreignId;
        Guid cardId;
        Guid accountId;
        Guid cardAccountId;
        Guid giroId;
        Guid savingsId;
        Guid freeId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var owner = await db.Users.SingleAsync(u => u.UserName == TestWebApplicationFactory.BootstrapAdminUsername, TestContext.Current.CancellationToken);
            var other = new User($"foreign-{Guid.NewGuid():N}", "hash", true);
            db.Users.Add(other);
            var bank = new Contact(owner.Id, "Assignment bank", ContactType.Bank, null, null);
            var intermediary = new Contact(owner.Id, "Settlement", ContactType.Organization, null, null, true);
            var merchant = new Contact(owner.Id, "Merchant", ContactType.Organization, null, null);
            db.Contacts.AddRange(bank, intermediary, merchant);
            if (!await db.Contacts.AnyAsync(c => c.OwnerUserId == owner.Id && c.Type == ContactType.Self, TestContext.Current.CancellationToken))
            {
                db.Contacts.Add(new Contact(owner.Id, "Self", ContactType.Self, null, null));
            }
            var cardAccount = new Account(owner.Id, AccountType.CreditCard, $"Card-{seedId}", null, bank.Id);
            var giroAccount = new Account(owner.Id, AccountType.Giro, $"Giro-{seedId}", null, bank.Id);
            var savingsAccount = new Account(owner.Id, AccountType.Savings, $"Savings-{seedId}", null, bank.Id);
            db.Accounts.AddRange(cardAccount, giroAccount, savingsAccount);
            var parent = new StatementDraft(owner.Id, "parent", null, null);
            if (scenario != "invalid-self-free")
            {
                parent.SetDetectedAccount(scenario == "invalid-self-card" ? cardAccount.Id : giroAccount.Id);
            }
            cardAccountId = cardAccount.Id;
            var entry = parent.AddEntry(DateTime.Today, 10m, "settlement", null, null, "EUR", null, false);
            entry.MarkAccounted(intermediary.Id);
            var card = new StatementDraft(owner.Id, "card", null, null);
            card.SetDetectedAccount(cardAccount.Id);
            card.AddEntry(DateTime.Today, 10m, "purchase", null, null, "EUR", null, false).MarkAccounted(merchant.Id);
            var giro = new StatementDraft(owner.Id, "giro", null, null);
            giro.SetDetectedAccount(giroAccount.Id);
            var savings = new StatementDraft(owner.Id, "savings", null, null);
            savings.SetDetectedAccount(savingsAccount.Id);
            var foreign = new StatementDraft(other.Id, "foreign", null, null);
            var free = new StatementDraft(owner.Id, "free", null, null);
            db.StatementDrafts.AddRange(parent, card, giro, savings, foreign, free);
            db.StatementDrafts.AddRange(Enumerable.Range(0, 205).Select(i => new StatementDraft(owner.Id, $"extra-{i}", null, null)));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            (parentId, entryId, foreignId, cardId, accountId, giroId, savingsId, freeId) = (parent.Id, entry.Id, foreign.Id, card.Id, giroAccount.Id, giro.Id, savings.Id, free.Id);
        }
        if (scenario == "candidates")
        {
            await CheckCandidatesAsync();
        }
        else if (scenario.StartsWith("invalid", StringComparison.Ordinal))
        {
            await CheckInvalidAssignmentAsync();
        }
        else if (scenario.StartsWith("valid", StringComparison.Ordinal))
        {
            await CheckValidAssignmentAsync();
        }
        else
        {
            await CheckBookingOrStaleSelectionAsync();
        }
        async Task CheckCandidatesAsync()
        {
            if (scenario == "candidates")
            {
                var candidates = await http.GetFromJsonAsync<List<StatementDraftAssignmentCandidateDto>>($"api/statement-drafts/{parentId}/assignment-candidates", TestContext.Current.CancellationToken);
                Assert.NotNull(candidates);
                Assert.True(candidates.Count >= 207);
                Assert.Contains(candidates, c => c.DraftId == cardId);
                Assert.Contains(candidates, c => c.DraftId == freeId);
                Assert.DoesNotContain(candidates, c => new[] { parentId, foreignId, giroId, savingsId }.Contains(c.DraftId));
                using var foreignParent = await http.GetAsync($"api/statement-drafts/{foreignId}/assignment-candidates", TestContext.Current.CancellationToken);
                Assert.Equal(HttpStatusCode.NotFound, foreignParent.StatusCode);
                return;
            }
        }

        async Task CheckInvalidAssignmentAsync()
        {
            if (scenario.StartsWith("invalid", StringComparison.Ordinal))
            {
                var invalid = scenario switch
                {
                    "invalid-foreign" => foreignId,
                    "invalid-giro" => giroId,
                    "invalid-savings" => savingsId,
                    "invalid-missing" => Guid.NewGuid(),
                    _ => parentId
                };
                using var response = await http.PostAsJsonAsync($"api/statement-drafts/{parentId}/entries/{entryId}/split", new { SplitDraftId = invalid }, TestContext.Current.CancellationToken);
                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
                using var scopeAfter = _factory.Services.CreateScope();
                Assert.Null((await scopeAfter.ServiceProvider.GetRequiredService<AppDbContext>().StatementDraftEntries.SingleAsync(e => e.Id == entryId)).SplitDraftId);
                return;
            }
        }

        async Task CheckValidAssignmentAsync()
        {
            if (scenario.StartsWith("valid", StringComparison.Ordinal))
            {
                var selected = scenario == "valid-free" ? freeId : cardId;
                using var response = await http.PostAsJsonAsync($"api/statement-drafts/{parentId}/entries/{entryId}/split", new { SplitDraftId = selected }, TestContext.Current.CancellationToken);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                using var scopeAfter = _factory.Services.CreateScope();
                Assert.Equal(selected, (await scopeAfter.ServiceProvider.GetRequiredService<AppDbContext>().StatementDraftEntries.SingleAsync(e => e.Id == entryId)).SplitDraftId);
                return;
            }
        }

        async Task CheckBookingOrStaleSelectionAsync()
        {
            if (scenario == "stale")
            {
                var candidates = await http.GetFromJsonAsync<List<StatementDraftAssignmentCandidateDto>>($"api/statement-drafts/{parentId}/assignment-candidates", TestContext.Current.CancellationToken);
                Assert.Contains(candidates!, c => c.DraftId == cardId);
            }
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                if (scenario != "booking")
                {
                    (await db.StatementDrafts.SingleAsync(d => d.Id == cardId)).SetDetectedAccount(accountId);
                }
                if (scenario != "stale")
                {
                    (await db.StatementDraftEntries.SingleAsync(e => e.Id == entryId)).AssignSplitDraft(cardId);
                }
                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            }
            if (scenario == "stale")
            {
                using var response = await http.PostAsJsonAsync($"api/statement-drafts/{parentId}/entries/{entryId}/split", new { SplitDraftId = cardId }, TestContext.Current.CancellationToken);
                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
                using var scopeAfter = _factory.Services.CreateScope();
                Assert.Null((await scopeAfter.ServiceProvider.GetRequiredService<AppDbContext>().StatementDraftEntries.SingleAsync(e => e.Id == entryId)).SplitDraftId);
                return;
            }
            var validation = await http.GetFromJsonAsync<DraftValidationResultDto>($"api/statement-drafts/{parentId}/validate", TestContext.Current.CancellationToken);
            if (scenario == "historical")
            {
                Assert.Contains(validation!.Messages, m => m.Code == "SPLIT_DRAFT_HAS_ACCOUNT" && m.Severity == "Error");
                foreach (var force in new[] { false, true })
                {
                    using var response = await http.PostAsync($"api/statement-drafts/{parentId}/book?forceWarnings={force}", null, TestContext.Current.CancellationToken);
                    Assert.False((await response.Content.ReadFromJsonAsync<BookingResult>(TestContext.Current.CancellationToken))!.Success);
                }
                using var scopeAfter = _factory.Services.CreateScope();
                Assert.False(await scopeAfter.ServiceProvider.GetRequiredService<AppDbContext>().Postings.AnyAsync(p => p.AccountId == accountId));
                return;
            }
            Assert.True(validation!.IsValid, System.Text.Json.JsonSerializer.Serialize(validation));
            using var success = await http.PostAsync($"api/statement-drafts/{parentId}/book?forceWarnings=true", null, TestContext.Current.CancellationToken);
            Assert.True((await success.Content.ReadFromJsonAsync<BookingResult>(TestContext.Current.CancellationToken))!.Success);
            using var finalScope = _factory.Services.CreateScope();
            Assert.True(await finalScope.ServiceProvider.GetRequiredService<AppDbContext>().Postings.AnyAsync(p => p.AccountId == accountId));
        }
    }
}
