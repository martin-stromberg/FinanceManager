using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace FinanceManager.Tests.Integration;

/// <summary>
/// Test-only startup filter that sets a controlled remote IP before the production middleware pipeline.
/// </summary>
public sealed class RemoteIpTestStartupFilter : IStartupFilter
{
    /// <summary>The request header carrying the test-controlled remote IP address.</summary>
    public const string RemoteIpHeader = "X-FinanceManager-Test-RemoteIp";

    /// <inheritdoc />
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        return application =>
        {
            application.Use(async (context, continuation) =>
            {
                var headerValue = context.Request.Headers[RemoteIpHeader].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(headerValue) && IPAddress.TryParse(headerValue, out var remoteIp))
                {
                    context.Connection.RemoteIpAddress = remoteIp;
                }

                await continuation();
            });
            next(application);
        };
    }
}
