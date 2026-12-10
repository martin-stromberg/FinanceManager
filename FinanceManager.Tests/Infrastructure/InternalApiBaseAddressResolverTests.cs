using FinanceManager.Web.Infrastructure;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Xunit;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Unit tests for the issue #680 root-cause fix: server-side internal API calls must target the
/// application's own plain-HTTP listener instead of the public-facing reverse-proxy address.
/// The resolution is server-wide and request-independent (no HttpContext), because inside a running
/// Blazor circuit there is typically no HttpContext at all.
/// </summary>
public sealed class InternalApiBaseAddressResolverTests
{
    private sealed class TestServerAddressesFeature : IServerAddressesFeature
    {
        public ICollection<string> Addresses { get; } = new List<string>();
        public bool PreferHostingUrls { get; set; }
    }

    private static TestServerAddressesFeature Addresses(params string[] addresses)
    {
        var feature = new TestServerAddressesFeature();
        foreach (var address in addresses)
        {
            feature.Addresses.Add(address);
        }

        return feature;
    }

    /// <summary>Verifies that a wildcard plain-HTTP listener yields a localhost base address.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_WildcardHttpListener_ReturnsLocalhost()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses("http://0.0.0.0:5000"), null);

        Assert.Equal("http://localhost:5000/", result);
    }

    /// <summary>Verifies that a configured PathBase is preserved in the loopback base address.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_PathBase_Preserved()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses("http://0.0.0.0:5000"), "/finance");

        Assert.Equal("http://localhost:5000/finance/", result);
    }

    /// <summary>Verifies that an HTTPS-only topology yields no override (certificate safety, unchanged previous behavior).</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_HttpsOnly_ReturnsNull()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses("https://0.0.0.0:443"), null);

        Assert.Null(result);
    }

    /// <summary>Verifies that missing server addresses yield no override.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_NullAddresses_ReturnsNull()
    {
        Assert.Null(InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(null, null));
    }

    /// <summary>Verifies that an empty address collection yields no override.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_EmptyAddresses_ReturnsNull()
    {
        Assert.Null(InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses(), null));
    }

    /// <summary>Verifies that asterisk wildcard listen addresses are recognized.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_AsteriskWildcard_ReturnsLocalhost()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses("http://*:8080"), null);

        Assert.Equal("http://localhost:8080/", result);
    }

    /// <summary>Verifies that plus wildcard listen addresses are recognized.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_PlusWildcard_ReturnsLocalhost()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses("http://+:8080"), null);

        Assert.Equal("http://localhost:8080/", result);
    }

    /// <summary>
    /// Verifies the iteration-2 mixed-topology safeguard (review-code finding 1): when an HTTPS listen
    /// address coexists with the plain-HTTP listener, UseHttpsRedirection can redirect the plain-HTTP
    /// self-call cross-origin (stripping the Authorization header - the exact defect being fixed), so
    /// the resolver must yield null and preserve the pre-fix request-derived behavior instead of
    /// regressing mixed direct-TLS deployments.
    /// </summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_MixedEndpoints_ReturnsNull()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            Addresses("https://0.0.0.0:443", "http://0.0.0.0:5000"), null);

        Assert.Null(result);
    }

    /// <summary>Verifies that the mixed-topology safeguard applies regardless of listener ordering.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_MixedEndpointsReversed_ReturnsNull()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            Addresses("http://0.0.0.0:5000", "https://0.0.0.0:443"), null);

        Assert.Null(result);
    }

    /// <summary>Verifies that an explicitly configured HTTPS port (HTTPS_PORT/ASPNETCORE_HTTPS_PORT) triggers the safeguard even without any HTTPS listener.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_HttpsPortConfigured_ReturnsNull()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            Addresses("http://0.0.0.0:5000"), null, httpsPortConfigured: true);

        Assert.Null(result);
    }

    /// <summary>Verifies that a plain-HTTP-only topology without configured HTTPS port still resolves to the loopback listener (the target production topology behind a TLS-terminating proxy).</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_PlainHttpOnlyWithoutHttpsPort_ResolvesLoopback()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            Addresses("http://0.0.0.0:5000"), null, httpsPortConfigured: false);

        Assert.Equal("http://localhost:5000/", result);
    }

    /// <summary>Verifies that a loopback HTTPS listener coexisting with the HTTP listener triggers the safeguard (Kestrel development-style mixed binding).</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_LoopbackHttpsCoexisting_ReturnsNull()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            Addresses("https://127.0.0.1:7000", "http://127.0.0.1:5000"), null);

        Assert.Null(result);
    }

    /// <summary>Verifies the host classification used for non-sensitive base-address diagnostics.</summary>
    [Fact]
    public void ClassifyBaseAddressHost_ClassifiesLoopbackAndNonLoopback()
    {
        Assert.Equal("loopback", InternalApiBaseAddressResolver.ClassifyBaseAddressHost(new Uri("http://localhost:5000/")));
        Assert.Equal("loopback", InternalApiBaseAddressResolver.ClassifyBaseAddressHost(new Uri("http://127.0.0.1:5000/")));
        Assert.Equal("loopback", InternalApiBaseAddressResolver.ClassifyBaseAddressHost(new Uri("http://[::1]:5000/")));
        Assert.Equal("non-loopback", InternalApiBaseAddressResolver.ClassifyBaseAddressHost(new Uri("http://192.168.10.5:5000/")));
        Assert.Equal("non-loopback", InternalApiBaseAddressResolver.ClassifyBaseAddressHost(new Uri("https://finance.example.com/")));
    }

    /// <summary>Verifies that a loopback-bound listener is used with its loopback host.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_LoopbackBinding_ReturnsLoopbackHost()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses("http://127.0.0.1:5000"), null);

        Assert.Equal("http://127.0.0.1:5000/", result);
    }

    /// <summary>
    /// Verifies the review-code finding 3 fix: a listener bound to a specific non-loopback address must
    /// NOT be addressed via localhost (nothing listens there) - the bound address itself is used instead.
    /// </summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_SpecificNonLoopbackBinding_UsesBoundAddress()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses("http://192.168.10.5:5000"), null);

        Assert.Equal("http://192.168.10.5:5000/", result);
    }

    /// <summary>Verifies that wildcard/loopback listeners win over specific non-loopback bindings.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_WildcardPreferredOverSpecificBinding()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            Addresses("http://192.168.10.5:5000", "http://0.0.0.0:5001"), null);

        Assert.Equal("http://localhost:5001/", result);
    }

    /// <summary>Verifies that a trailing-slash PathBase is not duplicated.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_PathBaseTrailingSlash_NotDuplicated()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(Addresses("http://0.0.0.0:5000"), "/finance/");

        Assert.Equal("http://localhost:5000/finance/", result);
    }

    /// <summary>Verifies that unparseable addresses are skipped without failing the resolution.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_UnparseableAddress_Skipped()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            Addresses("not-a-uri", "http://0.0.0.0:5000"), null);

        Assert.Equal("http://localhost:5000/", result);
    }

    /// <summary>
    /// Verifies the production listener shape: <c>Kestrel:Endpoints</c> supplies an explicit
    /// plain-HTTP listener even when <see cref="IServerAddressesFeature"/> is empty. Kestrel treats
    /// configured endpoints as direct listeners rather than feature fallback input.
    /// </summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_ConfiguredKestrelEndpointWithoutFeatureAddresses_ResolvesLoopback()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            null,
            null,
            httpsPortConfigured: false,
            configuredEndpointUrls: ["http://*:5003"]);

        Assert.Equal("http://localhost:5003/", result);
    }

    /// <summary>
    /// Verifies that configured Kestrel endpoints are authoritative: hosting fallback addresses in
    /// <see cref="IServerAddressesFeature"/> are ignored by Kestrel once direct endpoints exist and
    /// must not influence the topology classification.
    /// </summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_ConfiguredKestrelEndpoint_IgnoresServerFeatureFallbackAddresses()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            Addresses("https://0.0.0.0:4443"),
            null,
            httpsPortConfigured: false,
            configuredEndpointUrls: ["http://*:5003"]);

        Assert.Equal("http://localhost:5003/", result);
    }

    /// <summary>Verifies that HTTPS endpoints supplied through <c>Kestrel:Endpoints</c> trigger the same mixed-topology safeguard as feature addresses.</summary>
    [Fact]
    public void ResolveLoopbackBaseAddress_ConfiguredMixedKestrelEndpoints_ReturnsNull()
    {
        var result = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
            null,
            null,
            httpsPortConfigured: false,
            configuredEndpointUrls: ["http://*:5003", "https://*:5004"]);

        Assert.Null(result);
    }
}
