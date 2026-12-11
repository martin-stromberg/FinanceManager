namespace FinanceManager.Web.Services;

/// <summary>
/// Test-only middleware that intentionally throws after a CSP nonce already exists, forcing the production
/// exception handler to reexecute the request as <c>/Error</c>. The middleware is registered only when
/// <c>Testing:CspReexecutionProbeEnabled</c> is explicitly enabled by tests.
/// </summary>
public sealed class CspReexecutionProbeMiddleware
{
    /// <summary>Path that intentionally throws for the reexecution probe.</summary>
    public const string ProbePath = "/__testing/csp-reexecution-throw";

    /// <summary>
    /// Help-surface path that intentionally throws for the reexecution probe. The reexecuted
    /// <c>/Error</c> response must still carry the nonce-bearing global CSP rather than the
    /// nonce-free help CSP of the original request path.
    /// </summary>
    public const string HelpProbePath = "/help/__csp-reexecution-throw";

    /// <summary>Test-only diagnostic header exposing the nonce that existed before the forced exception.</summary>
    public const string OriginalNonceHeaderName = "X-CspReexecutionProbe-OriginalNonce";

    private static readonly object OriginalNonceItemKey = new();
    private readonly RequestDelegate _next;

    /// <summary>Initializes the middleware with the downstream pipeline.</summary>
    /// <param name="next">The next middleware.</param>
    public CspReexecutionProbeMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>Executes the probe or passes regular requests through unchanged.</summary>
    /// <param name="context">The current HTTP context.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Items[OriginalNonceItemKey] is string originalNonce
            && context.Request.Path.StartsWithSegments("/Error", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[OriginalNonceHeaderName] = originalNonce;
                return Task.CompletedTask;
            });
        }

        if ((context.Request.Path.Equals(ProbePath, StringComparison.OrdinalIgnoreCase)
                || context.Request.Path.Equals(HelpProbePath, StringComparison.OrdinalIgnoreCase))
            && context.Items[OriginalNonceItemKey] is null)
        {
            // The probe is registered downstream of the security headers middleware, so the initial
            // pass has already created the request nonce exactly like the productive endpoint path.
            // The probe only reads and marks that existing nonce; the GetOrCreate fallback merely
            // keeps the diagnostic coherent if the pipeline order is ever broken accidentally.
            var nonce = CspNonce.TryGet(context) ?? CspNonce.GetOrCreate(context);
            context.Items[OriginalNonceItemKey] = nonce;
            throw new InvalidOperationException("Intentional CSP reexecution probe exception.");
        }

        await _next(context);
    }
}
