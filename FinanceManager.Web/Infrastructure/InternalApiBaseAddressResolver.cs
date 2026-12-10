using Microsoft.AspNetCore.Hosting.Server.Features;

namespace FinanceManager.Web.Infrastructure;

/// <summary>
/// Resolves the base address for server-side internal API calls when <c>Api:BaseAddress</c> is not
/// configured. Root cause fix for issue #680: deriving the address from the incoming request's
/// scheme and host is wrong behind a TLS-terminating reverse proxy, because the internal transport
/// is plain HTTP while the public endpoint is HTTPS. The resulting base URI points at the public
/// host with the wrong scheme, so every internal call hairpins out to the proxy, receives an
/// origin-crossing redirect (HTTP -&gt; HTTPS) and .NET redirect handling strips the Authorization
/// header - the API then answers 401 although the circuit holds a valid token. Server-side self-calls
/// must instead target the application's own listener directly.
/// <para>
/// The resolution is deliberately <b>server-wide and request-independent</b>: inside a running
/// Blazor circuit there is typically no <c>HttpContext</c> at all, so any request-derived fallback
/// cannot repair the circuit path. The listen addresses of the server (<see cref="IServerAddressesFeature"/>)
/// plus the configured <c>PathBase</c> are stable for the process lifetime and therefore the only
/// reliable source.
/// </para>
/// </summary>
internal static class InternalApiBaseAddressResolver
{
    /// <summary>
    /// Returns a base address targeting the server's own plain-HTTP listener, or <c>null</c> when the
    /// server has no plain-HTTP listener (direct-TLS/HTTPS-only topology) or when an HTTPS redirect
    /// could intercept the self-call, so the caller can fall back to the previous behavior. Selection rules:
    /// <list type="bullet">
    /// <item>Only plain-HTTP listen addresses are eligible. Loopback HTTPS would fail certificate
    /// name validation, so HTTPS-only topologies yield <c>null</c> and keep the previous
    /// request-derived behavior (public host with a valid certificate).</item>
    /// <item><b>Mixed-topology safeguard (iteration 2 review):</b> when the server also knows an HTTPS
    /// endpoint - either an HTTPS listen address or an explicitly configured HTTPS port
    /// (<c>HTTPS_PORT</c>/<c>ASPNETCORE_HTTPS_PORT</c>) - <c>UseHttpsRedirection</c> (active in
    /// production) can determine a redirect target and answers the plain-HTTP loopback self-call with
    /// a redirect to HTTPS. That is an origin-crossing redirect, so .NET strips the Authorization
    /// header - exactly the defect this resolver exists to eliminate. In that constellation the
    /// resolver deliberately yields <c>null</c>, preserving the pre-fix request-derived behavior
    /// instead of regressing mixed direct-TLS deployments where the request-derived HTTPS address
    /// works. The target production topology (TLS terminates at the reverse proxy, Kestrel exposes
    /// plain HTTP only, no HTTPS port known) is unaffected: no HTTPS endpoint is visible, the
    /// redirection middleware is inert and the loopback resolution applies. Mixed listeners behind a
    /// reverse proxy are outside the automatically covered topology: operators should remove the HTTPS
    /// listener/port and run plain HTTP only behind the proxy. When mixed listeners are deliberately
    /// retained, only a redirect-free HTTPS <c>Api:BaseAddress</c> with a server-trusted certificate can
    /// work; an explicit plain-HTTP address would be redirected by <c>UseHttpsRedirection</c> and strip
    /// the Authorization header again.</item>
    /// <item>Wildcard bindings (<c>*</c>, <c>+</c>, <c>0.0.0.0</c>, <c>[::]</c>) listen on all interfaces
    /// including loopback, so <c>localhost</c> is unconditionally reachable and preferred.</item>
    /// <item>Loopback bindings (<c>localhost</c>, <c>127.x</c>, <c>::1</c>) are used with their numeric/
    /// literal loopback host.</item>
    /// <item>A listener bound to a specific non-loopback address (common in reverse-proxy setups that
    /// expose the app only proxy-side, e.g. <c>http://192.168.10.5:5000</c>) is reachable only under
    /// that very address - <c>localhost</c> would refuse the connection - so the bound address itself
    /// is used. Such bindings are only chosen when no wildcard/loopback HTTP listener exists.</item>
    /// </list>
    /// </summary>
    /// <param name="serverAddresses">The server's listen addresses, or <c>null</c> when unavailable.</param>
    /// <param name="pathBase">The configured <c>PathBase</c> (e.g. <c>/finance</c>), or <c>null</c>/empty for root hosting.</param>
    /// <param name="httpsPortConfigured">Whether an HTTPS port is explicitly configured
    /// (<c>HTTPS_PORT</c>/<c>ASPNETCORE_HTTPS_PORT</c>), which enables <c>UseHttpsRedirection</c> to
    /// redirect plain-HTTP requests even without an HTTPS listen address.</param>
    /// <param name="configuredEndpointUrls">Endpoint URLs configured under <c>Kestrel:Endpoints</c>.
    /// Kestrel treats such endpoints as explicit listeners and ignores the fallback
    /// <see cref="IServerAddressesFeature"/> collection, so when present they are the authoritative
    /// listener source. This is also the production configuration shape of the application.</param>
    /// <returns>The loopback/self base address including the path base, or <c>null</c>.</returns>
    public static string? ResolveLoopbackBaseAddress(
        IServerAddressesFeature? serverAddresses,
        string? pathBase,
        bool httpsPortConfigured = false,
        IEnumerable<string>? configuredEndpointUrls = null)
    {
        var configuredEndpoints = configuredEndpointUrls?
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];

        // Explicit endpoint configuration wins over IServerAddressesFeature. The feature collection is
        // only Kestrel's fallback input and remains populated with ignored hosting URLs when direct
        // endpoints exist, so merging both sources would misclassify the active listener topology.
        var listenAddresses = configuredEndpoints;
        if (listenAddresses.Count == 0)
        {
            listenAddresses = serverAddresses?.Addresses
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? [];
        }

        if (listenAddresses.Count == 0)
        {
            return null;
        }

        if (httpsPortConfigured || listenAddresses.Any(IsHttpsListenAddress))
        {
            // Mixed/HTTPS-aware topology: UseHttpsRedirection can redirect the plain-HTTP self-call
            // cross-origin, which strips the Authorization header - the exact defect being fixed.
            // Falling back to the request-derived address preserves the pre-fix behavior instead of
            // regressing mixed direct-TLS deployments.
            return null;
        }

        string? wildcardOrLoopbackCandidate = null;
        string? specificBindingCandidate = null;

        foreach (var address in listenAddresses)
        {
            if (!TryParseHttpListenAddress(address, out var host, out var port, out var isWildcard))
            {
                continue;
            }

            string candidate;
            if (isWildcard)
            {
                // Wildcard bindings listen on every interface including loopback; "localhost" is
                // always reachable and independent of the machine's network configuration.
                candidate = BuildBaseAddress("localhost", port, pathBase);
            }
            else if (IsLoopbackHost(host))
            {
                candidate = BuildBaseAddress(host, port, pathBase);
            }
            else
            {
                // Specific non-loopback binding: only reachable under the bound address itself.
                // Less desirable than loopback (depends on the interface being up), so only a fallback.
                specificBindingCandidate ??= BuildBaseAddress(host, port, pathBase);
                continue;
            }

            wildcardOrLoopbackCandidate ??= candidate;
        }

        return wildcardOrLoopbackCandidate ?? specificBindingCandidate;
    }

    private static string BuildBaseAddress(string host, int port, string? pathBase)
    {
        var builder = new UriBuilder(Uri.UriSchemeHttp, host, port)
        {
            Path = string.IsNullOrWhiteSpace(pathBase) ? "/" : $"{pathBase!.TrimEnd('/')}/"
        };
        return builder.Uri.ToString();
    }

    private static bool IsHttpsListenAddress(string address)
    {
        var normalized = address;
        if (address.Contains('*') || address.Contains('+'))
        {
            normalized = address.Replace("*", "localhost").Replace("+", "localhost");
        }

        return Uri.TryCreate(normalized, UriKind.Absolute, out var uri)
            && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Classifies the host of a base address for non-sensitive diagnostic logging:
    /// <c>loopback</c> for loopback hosts (localhost/127.x/::1 - the server's own listener addresses,
    /// which Kestrel logs at startup anyway) or <c>non-loopback</c> for anything else. The concrete
    /// non-loopback host is never returned: for request-derived or operator-configured addresses it
    /// can be the deployment's public host name, which must not leak into diagnostic output.
    /// </summary>
    /// <param name="baseAddress">The base address to classify.</param>
    /// <returns><c>loopback</c> or <c>non-loopback</c>.</returns>
    public static string ClassifyBaseAddressHost(Uri baseAddress)
    {
        ArgumentNullException.ThrowIfNull(baseAddress);
        return IsLoopbackHost(baseAddress.Host) ? "loopback" : "non-loopback";
    }

    private static bool IsLoopbackHost(string host)
    {
        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return System.Net.IPAddress.TryParse(host.Trim('[', ']'), out var ip) && System.Net.IPAddress.IsLoopback(ip);
    }

    private static bool TryParseHttpListenAddress(string address, out string host, out int port, out bool isWildcard)
    {
        host = string.Empty;
        port = 0;
        isWildcard = false;

        // Listen addresses may contain wildcard hosts ("http://*:5000", "http://+:5000"),
        // which Uri cannot parse - normalize them for parsing and remember the substitution.
        var normalized = address;
        if (address.Contains('*') || address.Contains('+'))
        {
            normalized = address.Replace("*", "localhost").Replace("+", "localhost");
            isWildcard = true;
        }

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        host = uri.Host;
        port = uri.Port;
        if (!isWildcard
            && System.Net.IPAddress.TryParse(host.Trim('[', ']'), out var ip)
            && (ip.Equals(System.Net.IPAddress.Any) || ip.Equals(System.Net.IPAddress.IPv6Any)))
        {
            isWildcard = true;
        }

        return port > 0;
    }
}
