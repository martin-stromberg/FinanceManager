using System.Diagnostics;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.WebUtilities;

namespace FinanceManager.Web.Infrastructure;

/// <summary>
/// Middleware that logs HTTP request execution time and outcome.
/// Logs a Debug level entry for successful responses (status &lt; 400) and a Warning for error responses.
/// Exceptions thrown by downstream middleware are logged as warnings and rethrown.
/// </summary>
public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    private readonly IServer? _server;

    /// <summary>
    /// Initializes a new instance of <see cref="RequestLoggingMiddleware"/>.
    /// </summary>
    /// <param name="next">Next middleware delegate in the pipeline. Must not be <c>null</c>.</param>
    /// <param name="logger">Logger used to record request timings and failures. Must not be <c>null</c>.</param>
    /// <param name="server">Optional server instance used to classify the request host against the
    /// server's own listen addresses for non-sensitive diagnostics.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="next"/> or <paramref name="logger"/> is <c>null</c>.</exception>
    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger, IServer? server = null)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _server = server;
    }

    /// <summary>
    /// Invokes the middleware for the given HTTP context. Measures elapsed time and logs request path,
    /// HTTP method, response status code and elapsed milliseconds. Exceptions thrown by downstream
    /// middleware are logged and rethrown.
    /// </summary>
    /// <param name="context">HTTP context for the current request. Must not be <c>null</c>.</param>
    /// <returns>A task that completes when the middleware and downstream pipeline have finished processing.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <c>null</c>.</exception>
    /// <remarks>
    /// This middleware does not swallow exceptions; any exception from the downstream pipeline will be logged and rethrown.
    /// Logging avoids including sensitive payload content.
    /// </remarks>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var sw = Stopwatch.StartNew();
        try
        {
            await _next(context);
            sw.Stop();

            var status = context.Response?.StatusCode ?? 0;
            var level = status < 400 ? LogLevel.Debug : LogLevel.Warning;
            var method = context.Request.Method;
            var path = GetSafePath(context.Request);
            var elapsedMs = sw.ElapsedMilliseconds;
            var traceId = context.TraceIdentifier;

            _logger.Log(level,
                "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms (TraceId: {TraceId})",
                method, path, status, elapsedMs, traceId);

            // AuthHandoff.ServerRequestClassification (issue #680, non-sensitive): classifies every
            // request so tests can distinguish server-side internal API calls (internal marker) from
            // browser-direct cookie-authenticated requests and can prove the reverse-proxy topology
            // (host class, forwarded-header presence, PathBase class). The path is the redacted path
            // class WITHOUT any query data (plan guardrail): query keys/values may carry user search
            // input and must never enter diagnostics. The marker/correlation headers never contain
            // sensitive data and have no auth meaning.
            var correlation = context.Request.Headers["X-FinanceManager-Internal-Correlation"].ToString();
            _logger.LogDebug(
                "AuthHandoff.ServerRequestClassification InternalMarker={InternalMarker} Correlation={Correlation} Method={Method} Path={Path} StatusCode={StatusCode} Scheme={Scheme} HostClass={HostClass} ForwardedProtoPresent={ForwardedProtoPresent} ForwardedHostPresent={ForwardedHostPresent} PathBaseClass={PathBaseClass} TraceId={TraceId}",
                context.Request.Headers.ContainsKey("X-FinanceManager-Internal-Api"),
                correlation,
                method,
                DiagnosticPathSanitizer.Sanitize(context.Request.Path.Value),
                status,
                context.Request.Scheme,
                ClassifyHost(context),
                context.Request.Headers.ContainsKey("X-Forwarded-Proto"),
                context.Request.Headers.ContainsKey("X-Forwarded-Host"),
                context.Request.PathBase.HasValue ? "prefixed" : "root",
                traceId);
        }
        catch (Exception ex)
        {
            sw.Stop();
            var method = context.Request.Method;
            var path = GetSafePath(context.Request);
            var elapsedMs = sw.ElapsedMilliseconds;
            var traceId = context.TraceIdentifier;

            _logger.LogWarning(ex,
                "HTTP {Method} {Path} threw in {ElapsedMs} ms (TraceId: {TraceId})",
                method, path, elapsedMs, traceId);

            throw;
        }
    }

    /// <summary>
    /// Classifies the request host against the server's own listen addresses (non-sensitive):
    /// <c>own-listener</c> when host and port match one of the server's own listen sockets (direct
    /// backend traffic - including server-internal loopback self-calls), <c>foreign</c> when they do
    /// not (e.g. requests forwarded by a reverse proxy preserving the public host), or
    /// <c>unknown</c> when the server's listen addresses are unavailable.
    /// </summary>
    /// <param name="context">The current HTTP context whose host is classified.</param>
    /// <returns>The non-sensitive host classification.</returns>
    private string ClassifyHost(HttpContext context)
    {
        var addresses = _server?.Features.Get<IServerAddressesFeature>()?.Addresses;
        if (addresses is null || addresses.Count == 0)
        {
            return "unknown";
        }

        var requestHost = context.Request.Host;
        var requestPort = requestHost.Port ?? (context.Request.IsHttps ? 443 : 80);

        foreach (var address in addresses)
        {
            var normalized = address.Replace("*", "localhost").Replace("+", "localhost");
            if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
            {
                continue;
            }

            var listenPort = uri.Port > 0 ? uri.Port : (uri.Scheme == "https" ? 443 : 80);
            if (listenPort != requestPort)
            {
                continue;
            }

            var isWildcard = address.Contains('*') || address.Contains('+')
                || (System.Net.IPAddress.TryParse(uri.Host.Trim('[', ']'), out var ip)
                    && (ip.Equals(System.Net.IPAddress.Any) || ip.Equals(System.Net.IPAddress.IPv6Any)));
            if (isWildcard)
            {
                return "own-listener";
            }

            if (string.Equals(uri.Host, requestHost.Host, StringComparison.OrdinalIgnoreCase)
                || (IsLoopback(uri.Host) && IsLoopback(requestHost.Host)))
            {
                return "own-listener";
            }
        }

        return "foreign";
    }

    private static bool IsLoopback(string host)
    {
        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return System.Net.IPAddress.TryParse(host.Trim('[', ']'), out var ip) && System.Net.IPAddress.IsLoopback(ip);
    }

    private static readonly HashSet<string> SensitiveQueryParameters = new(StringComparer.OrdinalIgnoreCase)
    {
        "token"
    };

    private static string GetSafePath(HttpRequest request)
    {
        // Path segments are redacted (issue #680 diagnostic guardrail): admin and entity routes carry
        // user/entity GUIDs, numeric ids or IBANs that must not leak into diagnostic output - only
        // the path class (static segments plus placeholders) is logged.
        // Query handling of the GENERAL request log line (pre-existing, deliberately tested design):
        // the sensitive "token" parameter (download links) is redacted and GUID-looking values are
        // masked; other values - including numeric ones like page=1, which are deliberately asserted
        // visible in RequestLoggingMiddlewareTests - are preserved. Note the stricter contrast: the
        // AuthHandoff.ServerRequestClassification diagnostic event carries NO query data at all
        // (see InvokeAsync), because query values may contain user search/filter input.
        var path = DiagnosticPathSanitizer.Sanitize(request.Path.Value);
        if (!request.QueryString.HasValue)
        {
            return path;
        }

        var query = QueryHelpers.ParseQuery(request.QueryString.Value);
        var builder = new QueryBuilder();

        foreach (var parameter in query)
        {
            if (SensitiveQueryParameters.Contains(parameter.Key))
            {
                builder.Add(parameter.Key, "[REDACTED]");
                continue;
            }

            foreach (var value in parameter.Value)
            {
                if (value is null)
                {
                    continue;
                }

                if (Guid.TryParse(value, out _))
                {
                    builder.Add(parameter.Key, "{guid}");
                    continue;
                }

                builder.Add(parameter.Key, value);
            }
        }

        return path + builder.ToQueryString().ToString();
    }
}
