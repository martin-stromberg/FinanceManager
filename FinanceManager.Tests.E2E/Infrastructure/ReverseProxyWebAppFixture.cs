using System.Diagnostics;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Base class for the issue #680 production-topology regression fixtures: the application runs
/// plain-HTTP-only behind the in-process <see cref="ReverseProxyForwarder"/> (TLS termination,
/// <c>X-Forwarded-Proto</c>/<c>X-Forwarded-For</c>, WebSocket tunneling), exactly like the production
/// Caddy deployment. Crucially, <c>Api:BaseAddress</c> is left entirely unset so the repaired default
/// derivation (<c>InternalApiBaseAddressResolver</c>) is the code under test - any explicitly
/// configured address would mask the fix.
/// </summary>
public abstract class ReverseProxyWebAppFixtureBase : PlaywrightWebAppFixture
{
    private readonly string? _pathBasePrefix;
    private ReverseProxyForwarder? _forwarder;

    /// <summary>Creates the fixture for the given PathBase topology.</summary>
    /// <param name="pathBasePrefix">The PathBase prefix (e.g. <c>/finance</c>) or <c>null</c> for root hosting.</param>
    protected ReverseProxyWebAppFixtureBase(string? pathBasePrefix)
        : base(BuildServerEnvironment(pathBasePrefix))
    {
        _pathBasePrefix = pathBasePrefix;
    }

    /// <summary>The PathBase prefix of this topology, or an empty string for root hosting.</summary>
    public string PathBasePrefix => _pathBasePrefix ?? string.Empty;

    /// <summary>
    /// The in-process forwarder browsers talk to - exposed so tests can interrupt and resume the
    /// client-facing connection (<see cref="ReverseProxyForwarder.InterruptAsync"/> /
    /// <see cref="ReverseProxyForwarder.Resume"/>) without touching the backend application.
    /// </summary>
    /// <value>Den initialisierten Reverse-Proxy-Forwarder der Fixture.</value>
    public ReverseProxyForwarder Proxy => _forwarder ?? throw new InvalidOperationException("The reverse proxy forwarder is not initialized.");

    private static IReadOnlyDictionary<string, string> BuildServerEnvironment(string? pathBasePrefix)
    {
        var env = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(pathBasePrefix))
        {
            env["PathBase"] = pathBasePrefix;
        }

        return env;
    }

    /// <inheritdoc />
    protected override void ConfigureServerEnvironment(ProcessStartInfo startInfo, string webDll)
    {
        base.ConfigureServerEnvironment(startInfo, webDll);

        // Production topology: TLS terminates at the reverse proxy, the application itself exposes
        // a plain-HTTP internal listener only - no Kestrel HTTPS endpoint at all. Crucially, the
        // listener exists ONLY as an explicit Kestrel endpoint, exactly like appsettings.Production.json.
        // ASPNETCORE_URLS must not mirror it: explicit Kestrel endpoints override hosting fallback
        // addresses, and mirroring them here would let the resolver accidentally pass through the
        // ignored IServerAddressesFeature input instead of proving the production configuration shape.
        startInfo.Environment.Remove("ASPNETCORE_URLS");
        startInfo.Environment.Remove("Kestrel__Endpoints__Https__Url");

        // The heart of the positive regression: the operator configuration key must be entirely
        // unset so the repaired default derivation is exercised end to end.
        startInfo.Environment.Remove("Api__BaseAddress");
    }

    /// <inheritdoc />
    protected override string GetDirectBaseUrl(int port, int httpPort) => $"http://127.0.0.1:{httpPort}";

    /// <inheritdoc />
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _forwarder = new ReverseProxyForwarder(new Uri(InternalHttpBaseAddress));
        var publicUrl = await _forwarder.StartAsync();
        SetPublicBaseUrl(publicUrl);
    }

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        if (_forwarder is not null)
        {
            await _forwarder.DisposeAsync();
            _forwarder = null;
        }

        await base.DisposeAsync();
    }
}

/// <summary>Reverse-proxy fixture for root hosting (no PathBase).</summary>
public sealed class ReverseProxyRootWebAppFixture : ReverseProxyWebAppFixtureBase
{
    /// <summary>Creates the root-hosting reverse-proxy fixture.</summary>
    public ReverseProxyRootWebAppFixture() : base(null) { }
}

/// <summary>Reverse-proxy fixture for PathBase <c>/finance</c> hosting.</summary>
public sealed class ReverseProxyPathBaseWebAppFixture : ReverseProxyWebAppFixtureBase
{
    /// <summary>The PathBase prefix of this fixture.</summary>
    public const string Prefix = "/finance";

    /// <summary>Creates the PathBase reverse-proxy fixture.</summary>
    public ReverseProxyPathBaseWebAppFixture() : base(Prefix) { }
}

/// <summary>Serializes reverse-proxy root tests on their isolated host.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ReverseProxyRootCollection : ICollectionFixture<ReverseProxyRootWebAppFixture>
{
    /// <summary>Collection name.</summary>
    public const string Name = "ReverseProxyRoot";
}

/// <summary>Serializes reverse-proxy PathBase tests on their isolated host.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ReverseProxyPathBaseCollection : ICollectionFixture<ReverseProxyPathBaseWebAppFixture>
{
    /// <summary>Collection name.</summary>
    public const string Name = "ReverseProxyPathBase";
}
