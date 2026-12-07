namespace FinanceManager.Tests.E2E;

/// <summary>
/// Captured state of one document response, including a case-insensitive copy of its headers and
/// the original Playwright response for body/status assertions.
/// </summary>
/// <param name="Url">Absolute URL of the captured document response.</param>
/// <param name="Headers">Case-insensitive response header snapshot.</param>
/// <param name="Response">Original Playwright response object.</param>
/// <returns>Captured state of the document response.</returns>
public sealed record CapturedDocumentResponse(
    string Url,
    IReadOnlyDictionary<string, string> Headers,
    IResponse Response);
