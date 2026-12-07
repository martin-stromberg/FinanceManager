namespace FinanceManager.Web.Services;

/// <summary>
/// Provides the global security response headers applied to every request.
/// </summary>
public static class SecurityHeadersPolicy
{
    /// <summary>
    /// Builds the global Content Security Policy for one response. Inline scripts are not permitted;
    /// the application-rendered import map is authorized only through the supplied response-local nonce.
    /// Inline styles remain a deliberately time-limited exception because the external loading-bar package
    /// and the existing component style migration cannot yet run under a strict style directive; see
    /// <c>Docs/maintenance/security-csp-inline-decision.md</c>. The policy deliberately omits
    /// <c>upgrade-insecure-requests</c> so plain-HTTP access in local networks keeps working.
    /// </summary>
    /// <param name="nonce">The response-local cryptographic nonce.</param>
    /// <returns>The Content-Security-Policy header value.</returns>
    public static string BuildContentSecurityPolicy(string nonce)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nonce);
        return $"default-src 'self'; script-src 'self' 'nonce-{nonce}'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self' ws: wss:; object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'";
    }

    /// <summary>
    /// Restrictive Permissions-Policy disabling browser features the application does not use.
    /// </summary>
    /// <returns>The Permissions-Policy header value.</returns>
    public static string GetPermissionsPolicy() =>
        string.Join(", ", DisabledFeatures.Select(name => name + "=()"));

    private static readonly string[] DisabledFeatures =
    {
        "accelerometer", "camera", "geolocation", "gyroscope", "magnetometer", "microphone", "payment", "usb"
    };

    /// <summary>
    /// Applies the global security headers to the response.
    /// </summary>
    /// <param name="response">The response to annotate.</param>
    /// <param name="nonce">The response-local CSP nonce.</param>
    /// <param name="enforceHtmlCacheInvariant">
    /// Whether HTML responses must be forced uncacheable. The invariant exists only to protect the
    /// nonce-bearing CSP built here; callers that replace that CSP downstream with a nonce-free
    /// policy (the static help surface) pass <c>false</c> so cacheable help HTML keeps its own
    /// caching behavior.
    /// </param>
    public static void Apply(HttpResponse response, string nonce, bool enforceHtmlCacheInvariant)
    {
        var headers = response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["X-Frame-Options"] = "SAMEORIGIN";
        headers["Permissions-Policy"] = GetPermissionsPolicy();
        headers["Content-Security-Policy"] = BuildContentSecurityPolicy(nonce);

        // Cache invariant: every HTML response that keeps the nonce-bearing CSP must never be
        // reusable from a browser or proxy cache - a cached copy would make the nonce repeatable
        // and void its protective value. The boundary is deliberately the content type rather than
        // the route: it also covers nonce-policy HTML outside the Blazor shell (for example
        // /.well-known/security.html) instead of relying on the Antiforgery side effect that only
        // pins /login and /Error. Responses whose CSP is replaced downstream by the nonce-free
        // help policy carry no nonce to protect, so the caller opts out via
        // enforceHtmlCacheInvariant and their caching behavior stays untouched. Non-HTML responses
        // keep their own caching behavior either way.
        if (enforceHtmlCacheInvariant
            && response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
        {
            headers["Cache-Control"] = "no-store, no-cache, max-age=0";
            headers["Pragma"] = "no-cache";
        }
    }
}
