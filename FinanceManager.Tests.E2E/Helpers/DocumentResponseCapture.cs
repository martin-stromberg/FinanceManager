namespace FinanceManager.Tests.E2E;

/// <summary>
/// Captures document responses emitted by a Playwright page while synchronizing the asynchronous
/// browser event stream against test-side reads.
/// </summary>
public sealed class DocumentResponseCapture
{
    private readonly object _responsesGate = new();
    private readonly List<CapturedDocumentResponse> _responses = new();

    /// <summary>
    /// Creates a capture and attaches it to the page response event stream.
    /// </summary>
    /// <param name="page">Playwright page whose document responses should be captured.</param>
    public DocumentResponseCapture(IPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        page.Response += CaptureResponse;
    }

    /// <summary>
    /// Removes all currently captured document responses.
    /// </summary>
    public void Clear()
    {
        lock (_responsesGate)
        {
            _responses.Clear();
        }
    }

    /// <summary>
    /// Selects exactly one captured document response for the expected absolute path.
    /// </summary>
    /// <param name="expectedPath">Absolute URL path the document response must have.</param>
    /// <param name="context">Short scenario description included in the failure message.</param>
    /// <returns>The single matching captured document response.</returns>
    public CapturedDocumentResponse SelectSingle(string expectedPath, string context)
    {
        List<CapturedDocumentResponse> matches;
        lock (_responsesGate)
        {
            matches = _responses.Where(response =>
                Uri.TryCreate(response.Url, UriKind.Absolute, out var uri)
                && string.Equals(uri.AbsolutePath, expectedPath, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        Assert.True(
            matches.Count == 1,
            $"Expected exactly one document response for '{expectedPath}' in {context}, but found {matches.Count}.");
        return matches[0];
    }

    private void CaptureResponse(object? sender, IResponse response)
    {
        if (!string.Equals(response.Request.ResourceType, "document", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var headers = response.Headers.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
        var capture = new CapturedDocumentResponse(response.Url, headers, response);
        lock (_responsesGate)
        {
            _responses.Add(capture);
        }
    }
}
