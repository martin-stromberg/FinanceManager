using System.Security.Cryptography;

namespace FinanceManager.Web.Services;

/// <summary>
/// Provides the cryptographic Content-Security-Policy nonce for the current HTTP request. The value is
/// bound to <see cref="HttpContext.Items"/> and must never be reused across responses; nonce-bearing HTML
/// responses must remain uncacheable.
/// </summary>
public static class CspNonce
{
    private const int NonceByteCount = 16;
    private static readonly object ItemKey = new();

    /// <summary>
    /// Returns the nonce stored on the current request or creates and stores a new 128-bit random value
    /// encoded as Base64. Reexecution of the request pipeline (for example by the production exception
    /// handler) intentionally reuses the already stored value.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <returns>The request-local CSP nonce.</returns>
    public static string GetOrCreate(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Items[ItemKey] is string existing && !string.IsNullOrWhiteSpace(existing))
        {
            return existing;
        }

        string nonce;
        do
        {
            var bytes = RandomNumberGenerator.GetBytes(NonceByteCount);
            nonce = Convert.ToBase64String(bytes);
        }
        while (nonce.Contains('+') || nonce.Contains('/'));

        // Razor's HTML attribute encoder emits plus and slash as character references. Rejection-sampling
        // those two Base64 alphabet characters keeps the raw response bytes identical to the header value;
        // the small entropy reduction is not security-relevant at a 128-bit source length, and the value
        // remains a Base64 encoding of 16 random bytes.
        context.Items[ItemKey] = nonce;
        return nonce;
    }

    /// <summary>
    /// Returns the nonce already stored on the current request without creating one, or
    /// <see langword="null"/> when no nonce exists yet. Intended for diagnostics that must observe
    /// the productive nonce lifecycle instead of influencing it.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <returns>The existing request-local CSP nonce, or <see langword="null"/>.</returns>
    public static string? TryGet(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Items[ItemKey] is string existing && !string.IsNullOrWhiteSpace(existing)
            ? existing
            : null;
    }
}
