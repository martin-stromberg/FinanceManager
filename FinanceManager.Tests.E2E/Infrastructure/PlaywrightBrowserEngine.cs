namespace FinanceManager.Tests.E2E;

/// <summary>
/// Browser engine used for a Playwright-backed E2E session.
/// </summary>
public enum PlaywrightBrowserEngine
{
    /// <summary>Chromium / Chrome-compatible engine.</summary>
    Chromium,

    /// <summary>Mozilla Firefox engine.</summary>
    Firefox,

    /// <summary>Apple WebKit engine.</summary>
    WebKit
}
