namespace FinanceManager.Tests.E2E;

/// <summary>
/// Assertions for captured document responses.
/// </summary>
public static class DocumentResponseAssert
{
    /// <summary>
    /// Asserts that the document response forbids caching through <c>no-store</c> and <c>no-cache</c>.
    /// </summary>
    /// <param name="response">Captured document response whose cache headers are inspected.</param>
    /// <param name="context">Short scenario description included in failure messages.</param>
    public static void NoStoreNoCache(CapturedDocumentResponse response, string context)
    {
        Assert.True(
            response.Headers.TryGetValue("cache-control", out var cacheControl),
            $"Missing Cache-Control header in {context}.");
        Assert.Contains("no-store", cacheControl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no-cache", cacheControl, StringComparison.OrdinalIgnoreCase);
    }
}
