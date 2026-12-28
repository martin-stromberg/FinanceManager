using System.Net;
using System.Net.Http.Json;
using System.Text;
using FinanceManager.Shared;

namespace FinanceManager.Tests.ApiClientTests;

/// <summary>
/// Focused tests for structured error extraction of the savings-plan account-link client endpoint.
/// </summary>
public sealed class ApiClientSavingsPlanLinksTests
{
    /// <summary>
    /// A duplicate-link rejection exposes its machine-readable code and message without leaking raw JSON.
    /// </summary>
    [Fact]
    public async Task SavingsPlans_AddAccountLinkAsync_ShouldExposeStructuredError_WhenDuplicateLinkIsRejected()
    {
        // Arrange
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = JsonContent.Create(ApiErrorDto.Create(
                "API_SavingsPlans",
                "Err_Link_Duplicate",
                "Account already linked to this savings plan"))
        });

        // Act
        var result = await api.SavingsPlans_AddAccountLinkAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result);
        Assert.Equal("Err_Link_Duplicate", api.LastErrorCode);
        Assert.NotNull(api.LastError);
        var lastError = api.LastError;
        Assert.Equal("Account already linked to this savings plan", lastError);
        Assert.DoesNotContain("\"code\"", lastError, StringComparison.Ordinal);
        Assert.DoesNotContain('{', lastError);
    }

    /// <summary>
    /// A missing savings plan on the link endpoint is read through the same structured error channel instead of raw response text.
    /// </summary>
    [Fact]
    public async Task SavingsPlans_AddAccountLinkAsync_ShouldExposeStructuredError_WhenPlanIsMissing()
    {
        // Arrange
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = JsonContent.Create(ApiErrorDto.Create(
                "API_SavingsPlans",
                "Err_Invalid_id",
                "Savings plan not found"))
        });

        // Act
        var result = await api.SavingsPlans_AddAccountLinkAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result);
        Assert.Equal("Err_Invalid_id", api.LastErrorCode);
        Assert.NotNull(api.LastError);
        var lastError = api.LastError;
        Assert.Equal("Savings plan not found", lastError);
        Assert.DoesNotContain("\"code\"", lastError, StringComparison.Ordinal);
        Assert.DoesNotContain('{', lastError);
    }

    /// <summary>
    /// Unexpected server failures are routed through the shared structured error handling: an HTML error
    /// page becomes the unhandled-error code instead of the raw HTTP exception text reaching the card.
    /// </summary>
    [Fact]
    public async Task SavingsPlans_AddAccountLinkAsync_ShouldExposeUnhandledError_WhenServerReturnsHtmlError()
    {
        const string html = "<!DOCTYPE html><html><head><title>Error</title></head><body>Server error</body></html>";
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent(html, Encoding.UTF8, "text/html"),
            ReasonPhrase = "Internal Server Error"
        });

        await Assert.ThrowsAsync<HttpRequestException>(() => api.SavingsPlans_AddAccountLinkAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken));

        Assert.Equal("Error_Unhandled", api.LastErrorCode);
        Assert.Equal("Internal Server Error", api.LastError);
        Assert.DoesNotContain("<html", api.LastError, StringComparison.OrdinalIgnoreCase);
    }
}
