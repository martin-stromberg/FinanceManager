using FinanceManager.Shared.Dtos.Statements;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FinanceManager.Tests.Integration.ApiClient;

/// <summary>
/// Integration tests for the preliminary statement-draft creation endpoint contract.
/// </summary>
public sealed class ApiClientStatementDraftPreliminaryTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiClientStatementDraftPreliminaryTests"/> class.
    /// </summary>
    /// <param name="factory">Shared web application factory providing the in-memory test server.</param>
    public ApiClientStatementDraftPreliminaryTests(TestWebApplicationFactory factory)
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

    /// <summary>
    /// A missing account keeps the established null return contract while the client exposes the
    /// structured 404 error body for localized UI feedback.
    /// </summary>
    [Fact]
    public async Task CreatePreliminary_MissingAccount_ReturnsNullAndSetsStructuredError()
    {
        var api = CreateClient();
        var username = $"user_{Guid.NewGuid():N}";
        await api.Auth_RegisterAsync(new RegisterRequest(username, "Secret123", PreferredLanguage: null, TimeZoneId: null), TestContext.Current.CancellationToken);

        var result = await api.StatementDrafts_CreatePreliminaryAsync(
            new CreatePreliminaryStatementDraftRequest(Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.Null(result);
        Assert.Equal("Err_NotFound", api.LastErrorCode);
        Assert.Equal("Account not found", api.LastError);
    }
}
