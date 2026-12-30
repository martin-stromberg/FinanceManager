using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Behavior tests for the interruptible <see cref="ReverseProxyForwarder"/> (task 156, T5): an
/// interruption terminates in-flight requests and resets new connections without a response, and
/// <see cref="ReverseProxyForwarder.Resume"/> restores forwarding - while connections killed during
/// the interruption stay dead. The tests run fully in-process against a minimal loopback backend,
/// because the mechanics under test belong to the forwarder itself; the browser-level evidence of a
/// dropped Blazor circuit is the dedicated F15 scenario built on this infrastructure.
/// </summary>
public sealed class ReverseProxyForwarderInterruptionTests
{
    private static async Task<(WebApplication App, Uri BaseAddress)> StartBackendAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        // The test output directory carries the application's appsettings.Production.json with a
        // fixed Kestrel endpoint (http://*:5003), and the default environment of a bare builder is
        // Production - without clearing the configuration sources every backend would additionally
        // bind that shared port and collide with the forwarder (which does the same, a pre-existing
        // harness smell outside this test's scope).
        builder.Configuration.Sources.Clear();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        var app = builder.Build();
        app.MapGet("/echo", () => "ok");
        app.MapGet("/slow", async (HttpContext context) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), context.RequestAborted);
            return "late";
        });
        await app.StartAsync();
        var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>();
        var address = addresses?.Addresses.FirstOrDefault()
            ?? throw new InvalidOperationException("The test backend did not bind an address.");
        return (app, new Uri(address.TrimEnd('/') + "/"));
    }

    private static HttpClient CreateClient()
        => new(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        })
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

    /// <summary>
    /// Forwarding works before the interruption, new connections are refused while interrupted
    /// (no response at all) and forwarding works again after <see cref="ReverseProxyForwarder.Resume"/>.
    /// </summary>
    [Fact]
    public async Task Forward_ShouldFail_WhenInterrupted_AndWorkAgainAfterResume()
    {
        var (backend, backendBase) = await StartBackendAsync();
        await using var _ = backend;
        var forwarder = new ReverseProxyForwarder(backendBase);
        await using var forwarderDisposal = forwarder;
        var publicBase = await forwarder.StartAsync();
        using var client = CreateClient();

        var before = await client.GetStringAsync($"{publicBase}/echo", TestContext.Current.CancellationToken);
        Assert.Equal("ok", before);
        Assert.False(forwarder.IsInterrupted);

        await forwarder.InterruptAsync();
        Assert.True(forwarder.IsInterrupted);
        await Assert.ThrowsAnyAsync<HttpRequestException>(() => client.GetStringAsync($"{publicBase}/echo", TestContext.Current.CancellationToken));

        forwarder.Resume();
        Assert.False(forwarder.IsInterrupted);
        var after = await client.GetStringAsync($"{publicBase}/echo", TestContext.Current.CancellationToken);
        Assert.Equal("ok", after);
    }

    /// <summary>
    /// A request in flight when the interruption begins is terminated rather than completed:
    /// the client observes a failure promptly, and <see cref="ReverseProxyForwarder.InterruptAsync"/>
    /// completes only when the interrupted connection has actually ended.
    /// </summary>
    [Fact]
    public async Task Interrupt_ShouldTerminate_InFlightRequests()
    {
        var (backend, backendBase) = await StartBackendAsync();
        await using var _ = backend;
        var forwarder = new ReverseProxyForwarder(backendBase);
        await using var forwarderDisposal = forwarder;
        var publicBase = await forwarder.StartAsync();
        using var client = CreateClient();

        var inFlight = client.GetStringAsync($"{publicBase}/slow", TestContext.Current.CancellationToken);

        // Give the request a moment to actually reach the backend through the forwarder; the
        // assertion below is timing-robust either way, because a not-yet-started forward would be
        // refused by the same interruption.
        await Task.Delay(500, TestContext.Current.CancellationToken);

        await forwarder.InterruptAsync();

        // The in-flight request must fail fast after the interruption - not after the backend's
        // 30-second delay and never with a successful response.
        var completed = await Task.WhenAny(inFlight, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        Assert.Same(inFlight, completed);
        await Assert.ThrowsAnyAsync<Exception>(() => inFlight);
    }
}
