using System.Net;
using System.Text;
using FinanceManager.Shared;

namespace FinanceManager.Tests.ApiClientTests;

/// <summary>
/// Tests conversion of failed statement-upload HTTP responses into the API client's null-return/error-state contract.
/// </summary>
public sealed class ApiClientStatementDraftUploadErrorTests
{
    /// <summary>A structured 400 response is exposed through LastError while the upload keeps its null-return contract.</summary>
    [Fact]
    public async Task StatementDraftsUpload_BadRequest_ReturnsNullAndSetsStructuredError()
    {
        const string json = "{\"origin\":\"StatementDrafts\",\"code\":\"Err_Invalid_File\",\"message\":\"File required\"}";
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
            ReasonPhrase = "Bad Request"
        });
        await using var stream = new MemoryStream();

        var result = await api.StatementDrafts_UploadAsync(stream, "empty.csv", TestContext.Current.CancellationToken);

        Assert.Null(result);
        Assert.Equal("Err_Invalid_File", api.LastErrorCode);
        Assert.Equal("File required", api.LastError);
    }

    /// <summary>A 413 response is exposed through LastError while the upload keeps its null-return contract.</summary>
    [Fact]
    public async Task StatementDraftsUpload_RequestEntityTooLarge_ReturnsNullAndSetsError()
    {
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.RequestEntityTooLarge)
        {
            Content = new StringContent("Upload limit exceeded", Encoding.UTF8),
            ReasonPhrase = "Request Entity Too Large"
        });
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        var result = await api.StatementDrafts_UploadAsync(stream, "too-large.pdf", TestContext.Current.CancellationToken);

        Assert.Null(result);
        Assert.Equal("Err_RequestEntityTooLarge", api.LastErrorCode);
        Assert.Equal("Upload limit exceeded", api.LastError);
    }

    /// <summary>An HTML 500 response is reduced to the unhandled-error state without throwing or exposing markup.</summary>
    [Fact]
    public async Task StatementDraftsUpload_InternalServerErrorHtml_ReturnsNullAndUsesUnhandledErrorCode()
    {
        const string html = "<!DOCTYPE html><html><head><title>Error</title></head><body>Server error</body></html>";
        var api = StubHttpMessageHandler.CreateClient(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent(html, Encoding.UTF8, "text/html"),
            ReasonPhrase = "Internal Server Error"
        });
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        var result = await api.StatementDrafts_UploadAsync(stream, "statement.pdf", TestContext.Current.CancellationToken);

        Assert.Null(result);
        Assert.Equal("Error_Unhandled", api.LastErrorCode);
        Assert.Equal("Internal Server Error", api.LastError);
        Assert.DoesNotContain("<html", api.LastError, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A transport failure after a structured response error starts a new request without carrying the old error state forward.</summary>
    [Fact]
    public async Task StatementDraftsUpload_TransportFailureAfterStructuredError_ClearsResponseErrorState()
    {
        const string json = "{\"origin\":\"StatementDrafts\",\"code\":\"Err_Invalid_File\",\"message\":\"File required\"}";
        var requests = 0;
        var api = StubHttpMessageHandler.CreateClient(_ =>
        {
            requests++;
            if (requests == 1)
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                    ReasonPhrase = "Bad Request"
                };
            }

            throw new HttpRequestException("simulated transport failure");
        });

        await using (var firstStream = new MemoryStream())
        {
            Assert.Null(await api.StatementDrafts_UploadAsync(firstStream, "empty.csv", TestContext.Current.CancellationToken));
        }
        Assert.Equal("Err_Invalid_File", api.LastErrorCode);

        await using var secondStream = new MemoryStream(new byte[] { 1, 2, 3 });
        await Assert.ThrowsAnyAsync<HttpRequestException>(
            () => api.StatementDrafts_UploadAsync(secondStream, "retry.csv", TestContext.Current.CancellationToken));

        Assert.Null(api.LastErrorCode);
        Assert.Null(api.LastError);
    }
}
