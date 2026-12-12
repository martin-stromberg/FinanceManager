using System.Text.RegularExpressions;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Assertions for browser output relevant to Content Security Policy enforcement.
/// </summary>
public static class CspViolationAssert
{
    // Engine-übergreifende Verletzungsmuster: Chromium meldet "Refused to execute inline script because it
    // violates the following Content Security Policy directive", Firefox "Content Security Policy: The page's
    // settings blocked an inline script", WebKit ähnliche Varianten. Die eigenständigen Muster "Refused to …"
    // und "blocked … inline/script" decken Meldungen ab, die den CSP-Begriff nicht explizit enthalten, greifen
    // aber nicht auf beliebige Konsolenmeldungen, weil beide Formulierungen ausschließlich bei Browser-
    // Sicherheitsblokaden entstehen.
    private static readonly Regex CspViolationPattern = new(
        "Content Security Policy|CSP violation|\\bRefused to\\b|\\bblocked\\b[^\\r\\n]*(\\binline\\b|\\bscript\\b)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Erwartete Verletzung der Negativprobe: ein Inline-Script ohne Nonce wird abgelehnt. Die Meldung muss
    // sowohl ein CSP-Verletzungssignal als auch den Script-Bezug tragen, damit keine andere Verletzung
    // (z. B. Style) versehentlich konsumiert wird.
    private static readonly Regex InlineScriptViolationPattern = new(
        "(\\bRefused to\\b[^\\r\\n]*script|\\bblocked\\b[^\\r\\n]*script|Content Security Policy[^\\r\\n]*script)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Erwartete Verletzung der Style-Negativprobe: ein per setAttribute injizierter Inline-Style
    // wird abgelehnt (Chromium "Refused to apply inline style", Firefox "blocked an inline style").
    private static readonly Regex InlineStyleViolationPattern = new(
        "(\\bRefused to\\b[^\\r\\n]*style|\\bblocked\\b[^\\r\\n]*style|Content Security Policy[^\\r\\n]*style|\\bstyle\\b[^\\r\\n]*Content Security Policy)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex HeaderNoncePattern = new(
        "(?:^|;)\\s*script-src\\s+[^;]*'nonce-([^']+)'",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Asserts that none of the captured browser messages reports a Content Security Policy violation.
    /// </summary>
    /// <param name="messages">Captured browser console messages and page errors.</param>
    /// <param name="context">Short scenario description included in the failure message.</param>
    public static void NoViolations(IEnumerable<string> messages, string context)
    {
        var materialized = messages.ToArray();
        var violations = materialized
            .Where(message => CspViolationPattern.IsMatch(message))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"CSP violations were reported during '{context}':{Environment.NewLine}"
            + string.Join(Environment.NewLine, violations)
            + $"{Environment.NewLine}All browser messages:{Environment.NewLine}"
            + string.Join(Environment.NewLine, materialized));
    }

    /// <summary>
    /// Asserts that the captured browser messages contain exactly the CSP violation expected when a
    /// nonce-less inline script is blocked, removes that violation from the unexpected set and returns
    /// the remaining messages, so a subsequent <see cref="NoViolations"/> pass still detects any other
    /// unexpected violation in the same flow.
    /// </summary>
    /// <param name="messages">Captured browser console messages and page errors.</param>
    /// <param name="context">Short scenario description included in the failure message.</param>
    /// <returns>The messages without the consumed expected inline-script violation.</returns>
    public static IReadOnlyList<string> ConsumeExpectedInlineScriptViolation(IEnumerable<string> messages, string context)
    {
        var materialized = messages.ToArray();
        var consumed = new List<string>(materialized.Length);
        var removed = false;
        foreach (var message in materialized)
        {
            if (!removed
                && CspViolationPattern.IsMatch(message)
                && InlineScriptViolationPattern.IsMatch(message))
            {
                removed = true;
                continue;
            }

            consumed.Add(message);
        }

        Assert.True(
            removed,
            $"Expected inline-script CSP violation was not reported during '{context}'. "
            + $"All browser messages:{Environment.NewLine}"
            + string.Join(Environment.NewLine, materialized));
        return consumed;
    }

    /// <summary>
    /// Asserts that the captured browser messages contain exactly the CSP violation expected when an
    /// inline style attribute is blocked, removes that violation from the unexpected set and returns
    /// the remaining messages, so a subsequent <see cref="NoViolations"/> pass still detects any other
    /// unexpected violation in the same flow.
    /// </summary>
    /// <param name="messages">Captured browser console messages and page errors.</param>
    /// <param name="context">Short scenario description included in the failure message.</param>
    /// <returns>The messages without the consumed expected inline-style violation.</returns>
    public static IReadOnlyList<string> ConsumeExpectedInlineStyleViolation(IEnumerable<string> messages, string context)
    {
        var materialized = messages.ToArray();
        var consumed = new List<string>(materialized.Length);
        var removed = false;
        foreach (var message in materialized)
        {
            if (!removed
                && CspViolationPattern.IsMatch(message)
                && InlineStyleViolationPattern.IsMatch(message))
            {
                removed = true;
                continue;
            }

            consumed.Add(message);
        }

        Assert.True(
            removed,
            $"Expected inline-style CSP violation was not reported during '{context}'. "
            + $"All browser messages:{Environment.NewLine}"
            + string.Join(Environment.NewLine, materialized));
        return consumed;
    }

    /// <summary>
    /// Reads the raw document response body and asserts that its importmap nonce is byte-for-byte
    /// identical to the CSP header nonce. The raw body is required because browsers hide nonce
    /// attributes in DOM serialization.
    /// </summary>
    /// <param name="response">Document response whose CSP header and body are inspected.</param>
    /// <param name="context">Short scenario description included in assertion messages.</param>
    /// <returns>A task resolving to the validated nonce value.</returns>
    public static async Task<string> NonceMatchesImportMapAsync(IResponse? response, string context)
    {
        Assert.NotNull(response);
        var html = Encoding.UTF8.GetString(await response.BodyAsync());
        return NonceMatchesImportMap(response, html, context);
    }

    /// <summary>
    /// Asserts that the response contains a script nonce and that the rendered importmap uses
    /// byte-for-byte the same nonce value.
    /// </summary>
    /// <param name="response">Document response whose CSP header is inspected.</param>
    /// <param name="html">Rendered HTML bytes as returned by the browser.</param>
    /// <param name="context">Short scenario description included in assertion messages.</param>
    /// <returns>The validated nonce value.</returns>
    public static string NonceMatchesImportMap(IResponse? response, string html, string context)
    {
        Assert.NotNull(response);
        Assert.True(
            response.Headers.TryGetValue("content-security-policy", out var csp),
            $"Missing CSP header in {context}.");
        var nonceMatch = HeaderNoncePattern.Match(csp);
        Assert.True(nonceMatch.Success, $"CSP header contains no script nonce in {context}: {csp}");
        var headerNonce = nonceMatch.Groups[1].Value;

        var importMapNonceMatch = Regex.Match(
            html,
            "<script\\b[^>]*type=[\"']importmap[\"'][^>]*nonce=[\"']([^\"']+)[\"']",
            RegexOptions.IgnoreCase);
        if (!importMapNonceMatch.Success)
        {
            importMapNonceMatch = Regex.Match(
                html,
                "<script\\b[^>]*nonce=[\"']([^\"']+)[\"'][^>]*type=[\"']importmap[\"']",
                RegexOptions.IgnoreCase);
        }

        Assert.True(importMapNonceMatch.Success, $"Importmap script nonce missing in rendered HTML in {context}.");
        Assert.Equal(headerNonce, importMapNonceMatch.Groups[1].Value);
        return headerNonce;
    }
}
