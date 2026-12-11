using FinanceManager.Web.Services;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Production-like browser coverage for exception-handler reexecution. The forced probe exception
/// must not rotate the request nonce: the original nonce, the reexecuted error document and the CSP
/// header must all carry the same value, otherwise the browser would block the importmap.
/// </summary>
[Collection(CspProductionCollection.CollectionName)]
public sealed class CspProductionReexecutionPlaywrightTests
{
    private readonly CspProductionWebAppFixture _fixture;

    /// <summary>Creates the production CSP reexecution tests.</summary>
    /// <param name="fixture">Production-like application fixture.</param>
    public CspProductionReexecutionPlaywrightTests(CspProductionWebAppFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// The production exception-handler reexecution preserves the original nonce and renders the
    /// error document without a CSP violation.
    /// </summary>
    [Fact]
    public async Task ProductionErrorReexecution_PreservesNonce_AndDoesNotBlockImportMap()
    {
        await using var session = await _fixture.CreateSessionAsync(PlaywrightBrowserEngine.Chromium);
        var page = session.Page;
        var documentResponses = new DocumentResponseCapture(page);

        await page.GotoAsync(
            CspReexecutionProbeMiddleware.ProbePath,
            new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var documentResponse = documentResponses.SelectSingle(
            CspReexecutionProbeMiddleware.ProbePath,
            "production error reexecution");
        var response = documentResponse.Response;
        Assert.Equal(500, response.Status);
        DocumentResponseAssert.NoStoreNoCache(documentResponse, "production error reexecution");

        var errorHeading = page.Locator("h1.text-danger").First;
        await errorHeading.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        Assert.Contains("Error", await errorHeading.InnerTextAsync(), StringComparison.OrdinalIgnoreCase);

        var nonce = await CspViolationAssert.NonceMatchesImportMapAsync(response, "production error reexecution");

        Assert.True(
            response.Headers.TryGetValue(CspReexecutionProbeMiddleware.OriginalNonceHeaderName.ToLowerInvariant(), out var originalNonce)
            || response.Headers.TryGetValue(CspReexecutionProbeMiddleware.OriginalNonceHeaderName, out originalNonce),
            "The reexecution probe did not expose its original nonce diagnostic header.");
        Assert.Equal(originalNonce, nonce);
        CspViolationAssert.NoViolations(session.BrowserMessages, "production error reexecution");
    }
}
