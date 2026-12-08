using FinanceManager.Application;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using FinanceManager.Application.Notifications;
using FinanceManager.Application.Securities;
using FinanceManager.Application.Securities.GoldenCross;
using FinanceManager.Application.Securities.ReturnAnalysis;
using FinanceManager.Application.Securities.TrendReversal;
using FinanceManager.Domain.Users;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Auth;
using FinanceManager.Infrastructure.Backups;
using FinanceManager.Infrastructure.Notifications;
using FinanceManager.Infrastructure.Setup;
using FinanceManager.Infrastructure.Security;
using FinanceManager.Infrastructure.WellKnown;
using FinanceManager.Application.Security;
using FinanceManager.Application.WellKnown;
using FinanceManager.Shared; // register ApiClient
using FinanceManager.Web.Components;
using FinanceManager.Web.Mcp;
using FinanceManager.Web.Infrastructure;
using FinanceManager.Web.Infrastructure.Attachments;
using FinanceManager.Web.Infrastructure.Auth;
using FinanceManager.Web.Infrastructure.Logging;
using FinanceManager.Web.Infrastructure.MassImport;
using FinanceManager.Web.Services;
using FinanceManager.Web.Services.Help;
using FinanceManager.Web.Services.Updates;
using msTools.Web.Blazor;
using msTools.Updater;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace FinanceManager.Web
{
    /// <summary>
    /// Rate limiting policies and ASP.NET Core DataProtection key persistence.
    /// </summary>
    public static class RateLimitingExtensions
    {
        /// <summary>
        /// Registers the rate limiter policies (auth-sensitive and MCP endpoint partitioning)
        /// and configures DataProtection key persistence.
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        internal static void AddRateLimitingAndDataProtection(this WebApplicationBuilder builder)
        {
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy<string, AuthLoginRateLimiterPolicy>(RateLimitPolicies.AuthLogin);
                options.AddPolicy(RateLimitPolicies.AuthSensitive, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = builder.Configuration.GetValue("RateLimiting:AuthSensitive:PermitLimit", 20),
                            Window = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimiting:AuthSensitive:WindowSeconds", 10)),
                            QueueLimit = 0
                        }));
                // MCP endpoint policy: partition per access key hint (token) when a parseable
                // fm_mcp token is present, else per client IP for the unauthenticated path.
                options.AddPolicy(RateLimitPolicies.McpEndpoint, httpContext =>
                {
                    var hint = ExtractMcpHint(httpContext);
                    var partitionKey = hint is not null
                        ? $"mcp:{hint}"
                        : $"mcp-ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
                    var permit = hint is not null
                        ? builder.Configuration.GetValue("Mcp:RateLimiting:Endpoint:PermitLimit", 600)
                        : builder.Configuration.GetValue("Mcp:RateLimiting:Unauthenticated:PermitLimit", 60);
                    var window = builder.Configuration.GetValue(
                        hint is not null ? "Mcp:RateLimiting:Endpoint:WindowSeconds" : "Mcp:RateLimiting:Unauthenticated:WindowSeconds", 60);
                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permit,
                            Window = TimeSpan.FromSeconds(window),
                            QueueLimit = 0
                        });
                });
            });
            builder.Services.Configure<UpdateOptions>(builder.Configuration.GetSection(UpdateOptions.SectionName));
            var dataProtectionBuilder = builder.Services.AddDataProtection();
            var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
            if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
            {
                dataProtectionBuilder.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
            }
        }

        /// <summary>
        /// Extracts the key-id hint of a parseable fm_mcp token from the Authorization header,
        /// used as the rate-limit partition key for authenticated MCP traffic.
        /// </summary>
        /// <param name="httpContext">The current HTTP context.</param>
        /// <returns>The key id hint when the Authorization header contains a parseable MCP token; otherwise <c>null</c>.</returns>
        internal static string? ExtractMcpHint(HttpContext httpContext)
        {
            var header = httpContext.Request.Headers.Authorization.ToString();
            if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var token = header["Bearer ".Length..].Trim();
                if (token.StartsWith("fm_mcp_", StringComparison.Ordinal) && token.Length > 7)
                {
                    var remainder = token["fm_mcp_".Length..];
                    var separator = remainder.IndexOf('_');
                    if (separator > 0)
                    {
                        return remainder[..separator];
                    }
                }
            }
            return null;
        }
    }
}
