using System.Net;
using System.Net.WebSockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// In-process reverse-proxy forwarder for the issue #680 production-topology regression tests.
/// Terminates TLS like a real edge proxy (browser-facing HTTPS with the ASP.NET Core development
/// certificate, accepted via Playwright's IgnoreHTTPSErrors), forwards plain HTTP to the application
/// under test, sets realistic <c>X-Forwarded-Proto</c>/<c>X-Forwarded-For</c> headers, preserves the
/// original public <c>Host</c> header exactly like the production Caddy deployment (plus
/// <c>X-Forwarded-Host</c> as conventional-proxy evidence), passes paths
/// through unchanged (the application strips its configured PathBase itself) and tunnels WebSocket
/// upgrade requests so the Blazor circuit (<c>/_blazor</c>) works end to end through the proxy.
/// No external dependency - deliberately implemented on the shared ASP.NET Core framework so the
/// test harness needs neither YARP nor a Caddy/nginx installation.
/// </summary>
public sealed class ReverseProxyForwarder : IAsyncDisposable
{
    private static readonly HashSet<string> HopByHopRequestHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Keep-Alive", "Proxy-Authenticate", "Proxy-Authorization", "TE", "Trailer",
        "Transfer-Encoding", "Upgrade", "Host", "Content-Length"
    };

    private static readonly HashSet<string> HopByHopResponseHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Keep-Alive", "Proxy-Authenticate", "Proxy-Authorization", "TE", "Trailer",
        "Transfer-Encoding", "Upgrade"
    };

    private readonly Uri _backendBase;
    private readonly HttpMessageInvoker _client;
    private readonly object _interruptGate = new();
    private WebApplication? _app;
    private CancellationTokenSource _interruptCts = new();
    private TaskCompletionSource _drainCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _activeOperations;
    private bool _interrupted;

    /// <summary>Creates a forwarder targeting the given plain-HTTP backend base address.</summary>
    /// <param name="backendBase">The backend application's loopback base address (e.g. <c>http://127.0.0.1:5000/</c>).</param>
    public ReverseProxyForwarder(Uri backendBase)
    {
        _backendBase = backendBase;
        // Redirects must be passed through to the browser untouched (a real proxy does not follow
        // them), and cookies must flow through the message bodies rather than a shared container.
        _client = new HttpMessageInvoker(new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            AutomaticDecompression = System.Net.DecompressionMethods.None,
        });
    }

    /// <summary>The public HTTPS base address the forwarder listens on (available after <see cref="StartAsync"/>).</summary>
    public string PublicBaseUrl { get; private set; } = string.Empty;

    /// <summary>Whether the forwarder currently drops connections (see <see cref="InterruptAsync"/>).</summary>
    public bool IsInterrupted
    {
        get
        {
            lock (_interruptGate)
            {
                return _interrupted;
            }
        }
    }

    /// <summary>
    /// Emulates a network interruption between client and server: all currently open HTTP and
    /// WebSocket connections are terminated (connection reset, no clean shutdown handshake) and new
    /// requests are refused by resetting their connection without any response. The browser-side
    /// offline emulation cannot replace this, because it does not reliably tear down established
    /// WebSockets. The task completes when the interrupted connections have actually ended.
    /// </summary>
    /// <returns>A task that completes when all connections open at the moment of the interruption have ended.</returns>
    public async Task InterruptAsync()
    {
        TaskCompletionSource drain;
        CancellationTokenSource cts;
        lock (_interruptGate)
        {
            if (_interrupted)
            {
                drain = _drainCompletion;
                cts = _interruptCts;
            }
            else
            {
                _interrupted = true;
                _drainCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                if (_activeOperations == 0)
                {
                    _drainCompletion.TrySetResult();
                }

                drain = _drainCompletion;
                cts = _interruptCts;
            }
        }

        // Cancellation must run outside the gate: cancellation callbacks execute synchronously on
        // the cancelling thread and the terminating operations re-enter the gate in EndOperation.
        cts.Cancel();
        await drain.Task.ConfigureAwait(false);
    }

    /// <summary>
    /// Ends the emulated network interruption: new connections are forwarded again. Connections
    /// killed during the interruption stay dead - clients observe exactly the reconnect behavior a
    /// real network interruption produces.
    /// </summary>
    public void Resume()
    {
        lock (_interruptGate)
        {
            _interrupted = false;
            // The cancelled source is deliberately not disposed: operations torn down by the
            // interruption may still hold registrations against it, and the harness lifetime is bounded.
            _interruptCts = new CancellationTokenSource();
            _drainCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    private bool TryBeginOperation(out CancellationToken interruptToken)
    {
        lock (_interruptGate)
        {
            if (_interrupted)
            {
                interruptToken = CancellationToken.None;
                return false;
            }

            _activeOperations++;
            interruptToken = _interruptCts.Token;
            return true;
        }
    }

    private void EndOperation()
    {
        lock (_interruptGate)
        {
            _activeOperations--;
            if (_interrupted && _activeOperations == 0)
            {
                _drainCompletion.TrySetResult();
            }
        }
    }

    /// <summary>Starts the forwarder on a free loopback HTTPS port.</summary>
    /// <returns>The public base URL browsers should use.</returns>
    public async Task<string> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options =>
        {
            // Dynamic port binding; the effective port is read back from the server addresses.
            // Uses the ASP.NET Core development certificate, exactly like the application's own
            // HTTPS test endpoint - Playwright sessions run with IgnoreHTTPSErrors.
            options.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps());
        });

        _app = builder.Build();
        _app.UseWebSockets();
        _app.Run(ForwardAsync);
        await _app.StartAsync();

        var addresses = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>();
        var address = addresses?.Addresses.FirstOrDefault()
            ?? throw new InvalidOperationException("The reverse proxy forwarder did not bind an address.");
        PublicBaseUrl = address.TrimEnd('/');
        return PublicBaseUrl;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
            _app = null;
        }

        _client.Dispose();
    }

    private async Task ForwardAsync(HttpContext context)
    {
        if (!TryBeginOperation(out var interruptToken))
        {
            // Interrupted network: the connection dies without any response, exactly like a reset
            // between client and edge proxy.
            context.Abort();
            return;
        }

        try
        {
            await ForwardCoreAsync(context, interruptToken);
        }
        finally
        {
            EndOperation();
        }
    }

    private async Task ForwardCoreAsync(HttpContext context, CancellationToken interruptToken)
    {
        var targetUri = new Uri(_backendBase, (context.Request.Path.Value ?? string.Empty).TrimStart('/') + context.Request.QueryString.Value);

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, interruptToken);
        var forwardToken = linkedCts.Token;

        if (context.WebSockets.IsWebSocketRequest)
        {
            await TunnelWebSocketAsync(context, targetUri, forwardToken, interruptToken);
            return;
        }

        using var requestMessage = new HttpRequestMessage(new HttpMethod(context.Request.Method), targetUri);

        foreach (var header in context.Request.Headers)
        {
            if (HopByHopRequestHeaders.Contains(header.Key))
            {
                continue;
            }

            requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
        }

        if (context.Request.ContentLength > 0
            || context.Request.Headers.ContainsKey("Transfer-Encoding")
            || HttpMethods.IsPost(context.Request.Method)
            || HttpMethods.IsPut(context.Request.Method)
            || HttpMethods.IsPatch(context.Request.Method))
        {
            requestMessage.Content = new StreamContent(context.Request.Body);
            foreach (var header in context.Request.Headers)
            {
                if (header.Key.StartsWith("Content-", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(header.Key, "Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    requestMessage.Content.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
                }
            }
        }

        // Realistic forwarded headers of a TLS-terminating edge proxy.
        requestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
        if (context.Connection.RemoteIpAddress is not null)
        {
            requestMessage.Headers.TryAddWithoutValidation("X-Forwarded-For", context.Connection.RemoteIpAddress.ToString());
        }

        // Host handling (documented harness decision, iteration 2 review): the forwarder preserves
        // the original public Host exactly like the production Caddy deployment (Caddy passes the
        // incoming Host header upstream by default) and additionally sets X-Forwarded-Host like a
        // conventional proxy. This is production-faithful - the backend therefore sees the public
        // proxy host instead of its own loopback host, so a hypothetical request-derived fallback
        // would build the same proxy hairpin URL as in production (the counter-probe stays valid) -
        // and it makes proxy-bypassing traffic detectable through the HostClass diagnostic.
        if (!string.IsNullOrWhiteSpace(context.Request.Headers.Host))
        {
            requestMessage.Headers.Host = context.Request.Headers.Host.ToString();
            requestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Host", context.Request.Headers.Host.ToString());
        }

        try
        {
            using var response = await _client.SendAsync(requestMessage, forwardToken);
            context.Response.StatusCode = (int)response.StatusCode;

            foreach (var header in response.Headers)
            {
                if (!HopByHopResponseHeaders.Contains(header.Key))
                {
                    context.Response.Headers[header.Key] = header.Value.ToArray();
                }
            }

            foreach (var header in response.Content.Headers)
            {
                if (!HopByHopResponseHeaders.Contains(header.Key) && !string.Equals(header.Key, "Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.Headers[header.Key] = header.Value.ToArray();
                }
            }

            await using var stream = await response.Content.ReadAsStreamAsync(forwardToken);
            await stream.CopyToAsync(context.Response.Body, forwardToken);
        }
        catch (OperationCanceledException) when (interruptToken.IsCancellationRequested)
        {
            // Interrupted network: reset the client connection instead of completing the response,
            // so the client observes a dropped connection rather than a truncated clean answer.
            context.Abort();
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client disconnected - nothing to forward.
        }
    }

    private async Task TunnelWebSocketAsync(HttpContext context, Uri targetUri, CancellationToken forwardToken, CancellationToken interruptToken)
    {
        using var clientSocket = new ClientWebSocket();
        foreach (var protocol in context.WebSockets.WebSocketRequestedProtocols)
        {
            clientSocket.Options.AddSubProtocol(protocol);
        }

        // Forward headers the circuit handshake may rely on (cookies in particular).
        if (context.Request.Headers.TryGetValue("Cookie", out var cookie))
        {
            clientSocket.Options.SetRequestHeader("Cookie", cookie.ToString());
        }

        clientSocket.Options.SetRequestHeader("X-Forwarded-Proto", "https");
        if (!string.IsNullOrWhiteSpace(context.Request.Headers.Host))
        {
            // The Host header itself cannot be overridden on ClientWebSocket (it is derived from the
            // connect URI); X-Forwarded-Host preserves the public-host evidence for diagnostics.
            clientSocket.Options.SetRequestHeader("X-Forwarded-Host", context.Request.Headers.Host.ToString());
        }

        if (context.Connection.RemoteIpAddress is not null)
        {
            clientSocket.Options.SetRequestHeader("X-Forwarded-For", context.Connection.RemoteIpAddress.ToString());
        }

        var backendUri = new UriBuilder(targetUri) { Scheme = Uri.UriSchemeWs, Port = targetUri.Port }.Uri;
        try
        {
            await clientSocket.ConnectAsync(backendUri, forwardToken);
        }
        catch (OperationCanceledException) when (interruptToken.IsCancellationRequested)
        {
            context.Abort();
            return;
        }

        using var serverSocket = await context.WebSockets.AcceptWebSocketAsync(clientSocket.SubProtocol);

        var clientToServer = PumpAsync(serverSocket, clientSocket, forwardToken);
        var serverToClient = PumpAsync(clientSocket, serverSocket, forwardToken);
        await Task.WhenAny(clientToServer, serverToClient);

        if (interruptToken.IsCancellationRequested)
        {
            // Interrupted network: reset the tunnel endpoints instead of a clean close handshake, so
            // the client circuit observes a dropped WebSocket and switches to its reconnect behavior.
            context.Abort();
            try
            {
                clientSocket.Abort();
            }
            catch
            {
                // Best-effort teardown only.
            }

            return;
        }

        await CloseQuietlyAsync(serverSocket);
        await CloseQuietlyAsync(clientSocket);
    }

    private static async Task PumpAsync(WebSocket source, WebSocket destination, CancellationToken cancellationToken)
    {
        var buffer = new byte[64 * 1024];
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var result = await source.ReceiveAsync(buffer, cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    if (destination.State == WebSocketState.Open)
                    {
                        await destination.CloseAsync(source.CloseStatus ?? WebSocketCloseStatus.NormalClosure, source.CloseStatusDescription, CancellationToken.None);
                    }

                    return;
                }

                if (destination.State != WebSocketState.Open)
                {
                    return;
                }

                await destination.SendAsync(
                    new ArraySegment<byte>(buffer, 0, result.Count),
                    result.MessageType,
                    result.EndOfMessage,
                    cancellationToken);
            }
        }
        catch (WebSocketException)
        {
            // Connection torn down - the tunnel ends with it.
        }
        catch (OperationCanceledException)
        {
            // Aborted by the client.
        }
    }

    private static async Task CloseQuietlyAsync(WebSocket socket)
    {
        try
        {
            if (socket.State == WebSocketState.Open)
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "proxy shutdown", CancellationToken.None);
            }
        }
        catch
        {
            // Best-effort close only.
        }
    }
}
