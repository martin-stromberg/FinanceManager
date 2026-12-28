using System.Net;
using System.Text;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Statements;

namespace FinanceManager.Tests.ApiClientTests;

/// <summary>
/// Tests the API client's handling of unstructured error responses, in particular HTML error pages
/// that must never be surfaced as end-user message text.
/// </summary>
public sealed class ApiClientErrorResponseTests
{
    /// <summary>An HTML server-error response with an HTML content type is reduced to the unhandled-error code.</summary>
    [Fact]
    public async Task ErrorResponse_HtmlContentType_DoesNotExposeHtmlAndUsesUnhandledErrorCode()
    {
        const string html = "<!DOCTYPE html><html><head><title>Error</title></head><body>Server error</body></html>";
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent(html, Encoding.UTF8, "text/html"),
            ReasonPhrase = "Internal Server Error"
        });

        await Assert.ThrowsAsync<HttpRequestException>(() => api.Users_HasAnyAsync(TestContext.Current.CancellationToken));

        Assert.Equal("Error_Unhandled", api.LastErrorCode);
        Assert.Equal("Internal Server Error", api.LastError);
        Assert.DoesNotContain("<html", api.LastError, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Server error</body>", api.LastError, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>HTML markup is detected even when the response is mislabeled as plain text.</summary>
    [Fact]
    public async Task ErrorResponse_HtmlMarkupWithoutHtmlContentType_DoesNotExposeHtml()
    {
        const string html = "<html><body><h1>Unexpected error</h1></body></html>";
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent(html, Encoding.UTF8),
            ReasonPhrase = "Internal Server Error"
        });

        await Assert.ThrowsAsync<HttpRequestException>(() => api.Users_HasAnyAsync(TestContext.Current.CancellationToken));

        Assert.Equal("Error_Unhandled", api.LastErrorCode);
        Assert.Equal("Internal Server Error", api.LastError);
        Assert.DoesNotContain("<html", api.LastError, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Short plain-text error responses remain available as fallback error text.</summary>
    [Fact]
    public async Task ErrorResponse_PlainText_RemainsUsableAsLastError()
    {
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Temporary outage", Encoding.UTF8),
            ReasonPhrase = "Internal Server Error"
        });

        await Assert.ThrowsAsync<HttpRequestException>(() => api.Users_HasAnyAsync(TestContext.Current.CancellationToken));

        Assert.Equal("Temporary outage", api.LastError);
        Assert.Null(api.LastErrorCode);
    }

    /// <summary>A preliminary-draft 404 keeps the established null return contract while exposing the structured error body.</summary>
    [Fact]
    public async Task CreatePreliminary_NotFoundWithErrorBody_ReturnsNullAndSetsStructuredError()
    {
        const string json = "{\"error\":\"Err_NotFound\",\"message\":\"Account not found\"}";
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
            ReasonPhrase = "Not Found"
        });

        var result = await api.StatementDrafts_CreatePreliminaryAsync(
            new CreatePreliminaryStatementDraftRequest(Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.Null(result);
        Assert.Equal("Err_NotFound", api.LastErrorCode);
        Assert.Equal("Account not found", api.LastError);
    }
}
