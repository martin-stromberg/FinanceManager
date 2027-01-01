using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Statements;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// Contract test for <c>GET /api/statement-drafts/{draftId}/validate</c>: the
/// <c>PRELIMINARY_POSTINGS_WILL_BE_REVERSED</c> message must keep its stable pipe form
/// (translation key in segment one, exactly two segments) while the second segment is the
/// application-relative posting-list route without a leading slash, so the rendered link stays
/// inside a configured PathBase prefix (issue #702). The RelatedRecord metadata must remain
/// unchanged for REST/MCP consumers.
/// </summary>
public sealed class ApiClientStatementDraftValidationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientStatementDraftValidationTests"/> class.
    /// </summary>
    /// <param name="factory">Shared web application factory providing the in-memory test server.</param>
    public ApiClientStatementDraftValidationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Registers a user over the real API, seeds an account with an unreversed preliminary bank
    /// posting plus a non-preliminary statement draft directly in the isolated database, and then
    /// asserts the raw wire contract of the validate response over the real HTTP/DTO endpoint.
    /// </summary>
    [Fact]
    public async Task StatementDraftsValidateAsync_ShouldReturnStablePipeContract_WithApplicationRelativePostingListTarget()
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var api = new FinanceManager.Shared.ApiClient(http);
        var username = $"valcontract_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null), TestContext.Current.CancellationToken);

        Guid ownerId;
        Guid accountId;
        Guid draftId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            ownerId = await db.Users.Where(u => u.UserName == username).Select(u => u.Id).SingleAsync(TestContext.Current.CancellationToken);

            var bank = new Contact(ownerId, "Bank", ContactType.Bank, null);
            db.Contacts.Add(bank);
            var account = new Account(ownerId, AccountType.Giro, "Vertragskonto", "DE00000000000000000001", bank.Id);
            db.Accounts.Add(account);

            var preliminaryPosting = new Posting(Guid.NewGuid(), PostingKind.Bank, account.Id, null, null, null, DateTime.Today, 100m);
            preliminaryPosting.SetIsPreliminary(true);
            db.Postings.Add(preliminaryPosting);

            var draft = new StatementDraft(ownerId, "real-statement.csv", null, null);
            draft.SetDetectedAccount(account.Id);
            draft.AddEntry(DateTime.Today, 50m, "Real", "Shop", DateTime.Today, null, null, false, false);
            db.StatementDrafts.Add(draft);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            accountId = account.Id;
            draftId = draft.Id;
        }

        var validation = await api.StatementDrafts_ValidateAsync(draftId, TestContext.Current.CancellationToken);

        Assert.NotNull(validation);
        var message = Assert.Single(validation!.Messages, m => m.Code == "PRELIMINARY_POSTINGS_WILL_BE_REVERSED");
        var segments = message.Message.Split('|');
        Assert.Equal(2, segments.Length);
        Assert.Equal("Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED", segments[0]);
        Assert.Equal($"list/postings/account/{accountId}", segments[1]);
        Assert.DoesNotMatch("^/", segments[1]);
        Assert.Equal("accounts", message.RelatedRecordKind);
        Assert.Equal(accountId, message.RelatedRecordId);
    }
}
