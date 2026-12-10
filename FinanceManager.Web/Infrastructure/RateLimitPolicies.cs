namespace FinanceManager.Web.Infrastructure;

/// <summary>
/// Names of the rate-limiting policies applied to sensitive endpoints.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>
    /// Fixed-window per-source-address policy for anonymous authentication-related endpoints
    /// (registration and user-existence probes).
    /// </summary>
    public const string AuthSensitive = "auth-sensitive";

    /// <summary>
    /// Fixed-window policy of the anonymous login endpoint, partitioned per source IP address.
    /// </summary>
    public const string AuthLogin = "auth-login";

    /// <summary>
    /// Fixed-window policy of the <c>/mcp</c> endpoint, partitioned by the access key hint
    /// (authenticated path) resp. by client IP (unauthenticated path).
    /// </summary>
    public const string McpEndpoint = "mcp-endpoint";
}
