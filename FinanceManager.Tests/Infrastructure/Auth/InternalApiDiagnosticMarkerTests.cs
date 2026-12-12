using System.Net;
using FinanceManager.Web.Infrastructure;
using FinanceManager.Web.Infrastructure.Auth;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using FinanceManager.Tests.TestHelpers;
using Moq;

namespace FinanceManager.Tests.Infrastructure.Auth;

/// <summary>
/// Guards the non-sensitive diagnostic internal-API marker (issue #680): the
/// <see cref="AuthenticatedHttpClientHandler"/> must tag every outgoing internal request with the constant
/// classification marker and a random per-request correlation id - never copying token, cookie or user data
/// into those headers - and the <see cref="RequestLoggingMiddleware"/> must classify marked requests as
/// internal while leaving browser-direct requests unclassified.
/// </summary>
public sealed class InternalApiDiagnosticMarkerTests
{
    /// <summary>The outgoing internal request carries the constant marker and a well-formed correlation id.</summary>
    [Fact]
    public async Task SendAsync_SetsNonSensitiveDiagnosticMarkerHeaders()
    {
        var provider = new Mock<IAuthTokenProvider>();
        provider.Setup(p => p.GetAccessTokenAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("token-value-that-must-not-leak");
        HttpRequestMessage? captured = null;
        using var handler = new AuthenticatedHttpClientHandler(provider.Object)
        {
            InnerHandler = new CaptureHandler(req => captured = req)
        };
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };

        using var response = await client.GetAsync("api/home-kpis", TestContext.Current.CancellationToken);

        Assert.NotNull(captured);
        Assert.True(captured!.Headers.Contains(AuthenticatedHttpClientHandler.InternalApiMarkerHeader));
        Assert.Equal("1", string.Join(",", captured.Headers.GetValues(AuthenticatedHttpClientHandler.InternalApiMarkerHeader)));

        Assert.True(captured.Headers.Contains(AuthenticatedHttpClientHandler.InternalCorrelationHeader));
        var correlation = string.Join(",", captured.Headers.GetValues(AuthenticatedHttpClientHandler.InternalCorrelationHeader));
        Assert.True(Guid.TryParse(correlation, out _), "Correlation id must be a plain GUID.");

        // The marker headers must never carry token content.
        Assert.DoesNotContain("token-value-that-must-not-leak", correlation, StringComparison.Ordinal);
        Assert.DoesNotContain("token-value-that-must-not-leak",
            string.Join(",", captured.Headers.GetValues(AuthenticatedHttpClientHandler.InternalApiMarkerHeader)), StringComparison.Ordinal);
    }

    /// <summary>Two consecutive requests carry different correlation ids (random per request).</summary>
    [Fact]
    public async Task SendAsync_CorrelationId_IsUniquePerRequest()
    {
        var provider = new Mock<IAuthTokenProvider>();
        provider.Setup(p => p.GetAccessTokenAsync(It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        var correlations = new List<string>();
        using var handler = new AuthenticatedHttpClientHandler(provider.Object)
        {
            InnerHandler = new CaptureHandler(req =>
            {
                if (req.Headers.TryGetValues(AuthenticatedHttpClientHandler.InternalCorrelationHeader, out var values))
                {
                    correlations.AddRange(values);
                }
            })
        };
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };

        await client.GetAsync("api/a", TestContext.Current.CancellationToken);
        await client.GetAsync("api/b", TestContext.Current.CancellationToken);

        Assert.Equal(2, correlations.Count);
        Assert.NotEqual(correlations[0], correlations[1]);
    }

    /// <summary>Marked requests are classified as internal by the server-side request logging middleware.</summary>
    [Fact]
    public async Task RequestLogging_ClassifiesMarkedRequestAsInternal()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            logger);
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/home-kpis";
        context.Request.Headers[AuthenticatedHttpClientHandler.InternalApiMarkerHeader] = "1";
        context.Request.Headers[AuthenticatedHttpClientHandler.InternalCorrelationHeader] = Guid.NewGuid().ToString("N");

        await middleware.InvokeAsync(context);

        Assert.Contains(logger.Entries, e => e.FormattedMessage.Contains("AuthHandoff.ServerRequestClassification", StringComparison.Ordinal));
    }

    /// <summary>Browser-direct requests without the marker are classified with InternalMarker=False (iteration 2: every request is classified so proxy topology evidence covers browser traffic too).</summary>
    [Fact]
    public async Task RequestLogging_ClassifiesBrowserDirectRequestAsNonInternal()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            logger);
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/home-kpis";

        await middleware.InvokeAsync(context);

        var entry = Assert.Single(logger.Entries, e => e.FormattedMessage.Contains("AuthHandoff.ServerRequestClassification", StringComparison.Ordinal));
        Assert.Contains("InternalMarker=False", entry.FormattedMessage, StringComparison.Ordinal);
    }

    /// <summary>
    /// Iteration-2 review guardrail: the classification event must never contain query data - query
    /// values may carry user search input. A concrete secret query value must not appear in the
    /// classification entry, and the classification path must not carry a query at all.
    /// </summary>
    [Fact]
    public async Task RequestLogging_Classification_ContainsNoQueryData()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            logger);
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/contacts";
        context.Request.QueryString = new QueryString("?q=user-secret-search-input&page=1");
        context.Request.Headers[AuthenticatedHttpClientHandler.InternalApiMarkerHeader] = "1";

        await middleware.InvokeAsync(context);

        var entry = Assert.Single(logger.Entries, e => e.FormattedMessage.Contains("AuthHandoff.ServerRequestClassification", StringComparison.Ordinal));
        Assert.DoesNotContain("user-secret-search-input", entry.FormattedMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("user-secret-search-input", entry.StateText, StringComparison.Ordinal);
        Assert.DoesNotContain("page=1", entry.FormattedMessage, StringComparison.Ordinal);
        Assert.Contains("Path=/api/contacts ", entry.FormattedMessage, StringComparison.Ordinal);
    }

    /// <summary>
    /// Iteration-2 proxy evidence: the classification carries the non-sensitive host class,
    /// forwarded-header presence booleans and the PathBase class.
    /// </summary>
    [Fact]
    public async Task RequestLogging_Classification_ContainsTopologyEvidence()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var server = new Mock<IServer>();
        var addresses = new ServerAddressesFeature();
        addresses.Addresses.Add("http://127.0.0.1:5000");
        server.Setup(s => s.Features).Returns(CreateFeatureCollection(addresses));
        var middleware = new RequestLoggingMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            logger,
            server.Object);
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/";
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("127.0.0.1", 9999); // public proxy host:port - not a listen socket
        context.Request.Headers["X-Forwarded-Proto"] = "https";
        context.Request.Headers["X-Forwarded-Host"] = "127.0.0.1:9999";

        await middleware.InvokeAsync(context);

        var entry = Assert.Single(logger.Entries, e => e.FormattedMessage.Contains("AuthHandoff.ServerRequestClassification", StringComparison.Ordinal));
        Assert.Contains("HostClass=foreign", entry.FormattedMessage, StringComparison.Ordinal);
        Assert.Contains("ForwardedProtoPresent=True", entry.FormattedMessage, StringComparison.Ordinal);
        Assert.Contains("ForwardedHostPresent=True", entry.FormattedMessage, StringComparison.Ordinal);
        Assert.Contains("PathBaseClass=root", entry.FormattedMessage, StringComparison.Ordinal);
    }

    /// <summary>Iteration-2 proxy evidence: requests targeting the server's own listen socket classify as own-listener.</summary>
    [Fact]
    public async Task RequestLogging_Classification_OwnListenerHostClassified()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var server = new Mock<IServer>();
        var addresses = new ServerAddressesFeature();
        addresses.Addresses.Add("http://127.0.0.1:5000");
        server.Setup(s => s.Features).Returns(CreateFeatureCollection(addresses));
        var middleware = new RequestLoggingMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            logger,
            server.Object);
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/home-kpis";
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("127.0.0.1", 5000);
        context.Request.PathBase = "/finance";

        await middleware.InvokeAsync(context);

        var entry = Assert.Single(logger.Entries, e => e.FormattedMessage.Contains("AuthHandoff.ServerRequestClassification", StringComparison.Ordinal));
        Assert.Contains("HostClass=own-listener", entry.FormattedMessage, StringComparison.Ordinal);
        Assert.Contains("ForwardedProtoPresent=False", entry.FormattedMessage, StringComparison.Ordinal);
        Assert.Contains("PathBaseClass=prefixed", entry.FormattedMessage, StringComparison.Ordinal);
    }

    private static IFeatureCollection CreateFeatureCollection(IServerAddressesFeature addresses)
    {
        var features = new FeatureCollection();
        features.Set<IServerAddressesFeature>(addresses);
        return features;
    }

    private sealed class CaptureHandler(Action<HttpRequestMessage> onSend) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            onSend(request);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
