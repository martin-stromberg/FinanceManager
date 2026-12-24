using System.Net;
using System.Net.Http.Json;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Statements;
using Moq;
using Moq.Protected;

namespace FinanceManager.UnitTests.Http;

/// <summary>Verifies routing and deserialization for assignment candidates.</summary>
public sealed class ApiClientStatementDraftAssignmentTests
{
    /// <summary>Preserves the host PathBase and uses the dedicated endpoint.</summary>
    [Fact]
    public async Task AssignmentCandidatesClient_ShouldUseDedicatedRelativeEndpoint_WhenLoading()
    {
        var parent = Guid.NewGuid();
        var candidate = new StatementDraftAssignmentCandidateDto(Guid.NewGuid(), "card.csv");
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected().Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.Is<HttpRequestMessage>(r => r.Method == HttpMethod.Get && r.RequestUri!.AbsoluteUri == $"https://example.test/finance/api/statement-drafts/{parent}/assignment-candidates"),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new[] { candidate }) });
        using var http = new HttpClient(handler.Object) { BaseAddress = new Uri("https://example.test/finance/") };
        var client = new ApiClient(http);

        var result = await client.StatementDrafts_GetAssignmentCandidatesAsync(parent, TestContext.Current.CancellationToken);

        Assert.Equal(candidate, Assert.Single(result));
        handler.Protected().Verify("SendAsync", Times.Once(), ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
    }
}

