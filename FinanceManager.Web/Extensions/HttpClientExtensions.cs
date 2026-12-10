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
    /// HTTP clients, the self-update subsystem and external price/FX providers.
    /// </summary>
    public static class HttpClientExtensions
    {
        /// <summary>
        /// Registers the API HttpClient pipeline, the auto-update subsystem, AlphaVantage and FX rate providers.
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        internal static void AddHttpClientsAndExternalProviders(this WebApplicationBuilder builder)
        {
            // HttpClient
            builder.Services.AddTransient<AuthenticatedHttpClientHandler>();
            builder.Services.AddScoped<JwtCookieAuthTokenProvider>();
            builder.Services.AddScoped<IAuthTokenProvider>(sp => sp.GetRequiredService<JwtCookieAuthTokenProvider>());
            builder.Services.AddScoped<ISecurityTxtSettingsService, SecurityTxtSettingsService>();
            builder.Services.AddScoped<IWellKnownSettingsService, WellKnownSettingsService>();
            builder.Services.AddHttpClient("Api", (sp, client) =>
            {
                var accessor = sp.GetRequiredService<IHttpContextAccessor>();
                var ctx = accessor.HttpContext;
                var configuredBaseUri = builder.Configuration["Api:BaseAddress"];
                string baseUri;
                string resolution;
                if (!string.IsNullOrWhiteSpace(configuredBaseUri))
                {
                    baseUri = configuredBaseUri;
                    resolution = "configured";
                }
                else
                {
                    // Issue #680: prefer the server's own plain-HTTP listener over the public-facing
                    // request address. Behind a TLS-terminating reverse proxy the public derivation
                    // produces a wrong-scheme hairpin URL whose origin-crossing redirect makes .NET
                    // strip the Authorization header, so every internal API call fails with 401.
                    // The resolution is deliberately server-wide and request-independent: inside a
                    // running Blazor circuit there is typically no HttpContext at all, so a
                    // request-dependent fallback could never repair the circuit path.
                    var serverAddresses = sp.GetService<Microsoft.AspNetCore.Hosting.Server.IServer>()
                        ?.Features.Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>();
                    // An explicitly configured HTTPS port lets UseHttpsRedirection redirect even
                    // without an HTTPS listen address - the resolver must treat that as redirect
                    // interference, exactly like the middleware itself does.
                    var httpsPortConfigured =
                        !string.IsNullOrWhiteSpace(builder.Configuration["HTTPS_PORT"])
                        || !string.IsNullOrWhiteSpace(builder.Configuration["ASPNETCORE_HTTPS_PORT"]);
                    // Production configures its listener through Kestrel:Endpoints. Such explicit
                    // endpoints do not belong to IServerAddressesFeature's fallback input and must be
                    // supplied separately; otherwise the productive plain-HTTP listener would be
                    // invisible to the resolver exactly where issue #680 occurs.
                    var configuredEndpointUrls = builder.Configuration.GetSection("Kestrel:Endpoints")
                        .GetChildren()
                        .Select(endpoint => endpoint["Url"])
                        .OfType<string>();
                    var loopback = InternalApiBaseAddressResolver.ResolveLoopbackBaseAddress(
                        serverAddresses,
                        builder.Configuration["PathBase"],
                        httpsPortConfigured,
                        configuredEndpointUrls);
                    if (loopback is not null)
                    {
                        baseUri = loopback;
                        resolution = "loopback";
                    }
                    else if (ctx != null)
                    {
                        baseUri = $"{ctx.Request.Scheme}://{ctx.Request.Host.ToUriComponent()}{ctx.Request.PathBase.Value}/";
                        resolution = "request-derived";
                    }
                    else
                    {
                        baseUri = "https://localhost:5001/";
                        resolution = "fallback";
                    }
                }

                // Non-sensitive diagnostic (issue #680): records which resolution path produced the
                // internal base address, so tests/operations can prove the loopback fix is active.
                // Never contains tokens, cookies or user data. The concrete base address is logged
                // only for loopback targets (the server's own listener addresses, which Kestrel logs
                // at startup anyway); for configured/request-derived non-loopback targets only the
                // host CLASS is logged, because the concrete host can be the deployment's public
                // host name, which must not leak into diagnostic output.
                var baseAddressUri = new Uri(baseUri);
                var baseAddressHostClass = InternalApiBaseAddressResolver.ClassifyBaseAddressHost(baseAddressUri);
                sp.GetRequiredService<ILoggerFactory>().CreateLogger("InternalApiBaseAddress")
                    .LogDebug("AuthHandoff.InternalApiBaseAddress Resolution={Resolution} HostClass={HostClass} BaseAddress={BaseAddress}",
                        resolution,
                        baseAddressHostClass,
                        baseAddressHostClass == "loopback" ? baseUri : "(redacted)");
                client.BaseAddress = baseAddressUri;
            })
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
                {
                    // API calls authenticate exclusively via the bearer token supplied by
                    // AuthenticatedHttpClientHandler. Cookies must be disabled: the default
                    // shared CookieContainer would persist any FinanceManager.Auth cookie that a
                    // response (for example JwtRefreshMiddleware) sets and then leak it into
                    // subsequent requests of other users/circuits, where it could shadow the
                    // intended bearer token.
                    UseCookies = false
                });
            builder.Services.AddScoped(sp =>
            {
                using var configured = sp.GetRequiredService<IHttpClientFactory>().CreateClient("Api");
                var handler = sp.GetRequiredService<AuthenticatedHttpClientHandler>();
                handler.InnerHandler = sp.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler("Api");
                return new HttpClient(handler) { BaseAddress = configured.BaseAddress };
            });
            builder.Services.AddScoped<IApiClient>(sp => new ApiClient(sp.GetRequiredService<HttpClient>()));
            builder.Services.AddScoped<IConfirmationService, ConfirmationService>();
            builder.Services.AddScoped<IKpiLocalStorageCache, KpiLocalStorageCache>();

            // Self-update services: the auto-update subsystem is provided by the external msTools.Updater release
            // and activated through the single UseAutoUpdate() entry point. The Web project only keeps the adapter
            // that maps the library onto the existing IUpdateOrchestrator contract and DTOs, plus the
            // FinanceManager-specific settings persistence and installed-version display.
            builder.Services.AddSingleton(TimeProvider.System);
            var updateOptions = builder.Configuration.GetSection(UpdateOptions.SectionName).Get<UpdateOptions>() ?? new UpdateOptions();
            builder.UseAutoUpdate(cfg =>
            {
                cfg.SetInitialConfiguration(updateOptions);
            });
            builder.Services.AddScoped<IUpdateOrchestrator, UpdateOrchestratorAdapter>();
            builder.Services.AddSingleton<IUpdateSettingsStore, UpdateSettingsStore>();
            builder.Services.AddSingleton<IInstalledReleaseMetadataProvider, InstalledReleaseMetadataProvider>();
            builder.Services.AddSingleton<UpdateStatusMapper>();
            builder.Services.AddSingleton<IUpdateServiceCatalog, DefaultUpdateServiceCatalog>();

            // AlphaVantage
            builder.Services.AddHttpClient("AlphaVantage", client =>
            {
                client.BaseAddress = new Uri("https://www.alphavantage.co/");
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("FinanceManager/1.0 (+https://github.com/Muesli84/FinanceManager)");
            });
            builder.Services.AddScoped<IAlphaVantageSecretProtector, DataProtectionAlphaVantageSecretProtector>();
            builder.Services.AddScoped<IAlphaVantageKeyResolver, AlphaVantageKeyResolver>();
            builder.Services.AddScoped<IPriceProvider, AlphaVantagePriceProvider>();
            // Conditionally enable SecurityPriceWorker via config flag
            var enableSecurityPriceWorker = builder.Configuration.GetValue<bool?>("Workers:SecurityPriceWorker:Enabled") ?? true;
            if (enableSecurityPriceWorker)
            {
                builder.Services.AddHostedService<SecurityPriceWorker>();
            }
            builder.Services.Configure<AlphaVantageQuotaOptions>(builder.Configuration.GetSection("AlphaVantage:Quota"));

            // FX rates: Frankfurter API (free ECB reference rates, no API key)
            var fxOptions = builder.Configuration.GetSection(FxOptions.SectionName).Get<FxOptions>() ?? new FxOptions();
            builder.Services.Configure<FxOptions>(builder.Configuration.GetSection(FxOptions.SectionName));
            builder.Services.AddHttpClient(FrankfurterFxRateProvider.HttpClientName, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(Math.Max(1, fxOptions.TimeoutSeconds));
                client.DefaultRequestHeaders.UserAgent.ParseAdd("FinanceManager/1.0 (+https://github.com/Muesli84/FinanceManager)");
            });
            builder.Services.AddScoped<IFxRateProvider, FrankfurterFxRateProvider>();
        }

        private static void SetInitialConfiguration(this AutoUpdateBuilder cfg, UpdateOptions updateOptions)
        {
            cfg.BindConfiguration(UpdateOptions.SectionName);
            cfg.WithUpdateUnitName("FinanceManagerUpdate");
            if (!string.IsNullOrWhiteSpace(updateOptions.WorkingDirectory))
            {
                cfg.WithDownloadPath(updateOptions.WorkingDirectory);
            }

            cfg.WithSourceCheck(
                AutoUpdateOptionsMapper.DailySourceCheckIntervalMinutes,
                AutoUpdateOptionsMapper.BuildSourceCheckTimeRanges(updateOptions.SourceCheckStartTime, updateOptions.SourceCheckEndTime));

            if (string.Equals(updateOptions.SourceType, "LocalFolder", StringComparison.OrdinalIgnoreCase))
            {
                cfg.UseLocalFolderSource(
                    string.IsNullOrWhiteSpace(updateOptions.LocalFolderPath)
                        ? Path.Combine(updateOptions.WorkingDirectory, "source")
                        : updateOptions.LocalFolderPath,
                    updateOptions.ManifestAssetName);
            }
            else
            {
                cfg.UseGithubSource(updateOptions.RepositoryOwner, updateOptions.RepositoryName, updateOptions.ManifestAssetName);
            }
        }
    }
}
