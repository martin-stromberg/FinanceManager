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
    /// Middleware pipeline and endpoint mapping. The pipeline order is security-critical
    /// and must not be changed; helper methods only group contiguous pipeline segments.
    /// </summary>
    public static class MiddlewarePipelineExtensions
    {
        // Request-wide security-header state shared between the initial pipeline pass and a possible
        // exception-handler reexecution (see the security headers middleware below).
        private static readonly object CspHelpSurfaceItemKey = new();
        private static readonly object CspHeaderCallbackRegisteredItemKey = new();

        /// <summary>
        /// Configures middleware components and routing for the application including authentication, authorization,
        /// static files, antiforgery and custom middleware such as IP blocking and JWT refresh.
        /// </summary>
        /// <param name="app">The <see cref="WebApplication"/> instance to configure.</param>
        public static void ConfigureMiddleware(this WebApplication app)
        {
            app.UsePathBaseRouting();
            app.UseTrustedForwardedHeaders();
            app.UsePreAuthenticationPipeline();
            app.UseSecurityHeaderPolicy();
            app.UseAuthenticationPipeline();
            app.MapApplicationEndpoints();
        }

        // Optional PathBase support for reverse-proxy sub-path deployments. Must run first so that
        // routing/endpoint matching further down the pipeline already sees the stripped path.
        private static void UsePathBaseRouting(this WebApplication app)
        {
            // Optional PathBase support for deployments that put this application behind a
            // reverse proxy under a URL sub-path (e.g. https://example.com/finance/) instead of
            // its own domain/subdomain root. Configured via the "PathBase" configuration key;
            // defaults to unset, which is a no-op and keeps the existing domain-root deployment
            // unchanged. Registered first so that routing/endpoint matching further down the
            // pipeline already sees the stripped path.
            var pathBase = app.Configuration["PathBase"];
            if (!string.IsNullOrWhiteSpace(pathBase))
            {
                app.UsePathBase(pathBase);
                // WebApplication inserts UseRouting at the start of the pipeline - before
                // UsePathBase has stripped the prefix - so endpoint matching otherwise sees the
                // raw path and the SignalR /_blazor endpoints never match under the prefix
                // (405 on POST /{pathBase}/_blazor/negotiate, killing the interactive circuit).
                // The explicit call fixes the routing position so matching observes the stripped
                // path (see https://github.com/dotnet/aspnetcore/issues/48370).
                app.UseRouting();
            }
        }

        // Forwarded headers are only honored from explicitly trusted proxies/networks
        // (trust boundary against X-Forwarded-For spoofing, see #456).
        private static void UseTrustedForwardedHeaders(this WebApplication app)
        {
            // Forwarded headers are only honored from explicitly trusted proxies and only for the
            // right-most hop (ForwardLimit = 1). Without a trust boundary, a client that can reach
            // the server directly could spoof X-Forwarded-For per request and bypass the per-IP
            // rate-limit partitions (#456) as well as IpBlockMiddleware.
            // Deployments behind a reverse proxy must list its IPs in "ReverseProxy:KnownProxies"
            // and/or its subnets in "ReverseProxy:KnownNetworks" (semicolon-separated values,
            // e.g. "10.0.0.5;10.0.0.6" resp. "10.0.0.0/24;fd00::/8"). With neither configured, no
            // forwarded headers are honored at all - the secure default for a directly reachable host.
            var forwardedHeadersOptions = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
                ForwardLimit = 1
            };
            forwardedHeadersOptions.KnownProxies.Clear();
            forwardedHeadersOptions.KnownIPNetworks.Clear();
            foreach (var proxy in (app.Configuration["ReverseProxy:KnownProxies"] ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (System.Net.IPAddress.TryParse(proxy, out var proxyAddress))
                {
                    forwardedHeadersOptions.KnownProxies.Add(proxyAddress);
                }
                else
                {
                    app.Logger.LogWarning("Ignoring unparsable ReverseProxy:KnownProxies entry '{Entry}'", proxy);
                }
            }
            foreach (var network in (app.Configuration["ReverseProxy:KnownNetworks"] ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var parts = network.Split('/', StringSplitOptions.TrimEntries);
                if (parts.Length == 2
                    && System.Net.IPAddress.TryParse(parts[0], out var networkPrefix)
                    && int.TryParse(parts[1], out var prefixLength))
                {
                    forwardedHeadersOptions.KnownIPNetworks.Add(new System.Net.IPNetwork(networkPrefix, prefixLength));
                }
                else
                {
                    app.Logger.LogWarning("Ignoring unparsable ReverseProxy:KnownNetworks entry '{Entry}'", network);
                }
            }
            if (forwardedHeadersOptions.KnownProxies.Count == 0 && forwardedHeadersOptions.KnownIPNetworks.Count == 0)
            {
                // ForwardedHeadersMiddleware treats empty trust lists as unrestricted; disabling header
                // processing preserves the documented secure default of trusting no forwarded headers.
                forwardedHeadersOptions.ForwardedHeaders = ForwardedHeaders.None;
            }
            app.UseForwardedHeaders(forwardedHeadersOptions);
        }

        // Request logging, IP blocking, rate limiting, the MCP kill switch, HTTPS redirection
        // and the exception-handler/developer page setup — everything before authentication.
        private static void UsePreAuthenticationPipeline(this WebApplication app)
        {
            app.UseMiddleware<RequestLoggingMiddleware>();
            app.UseMiddleware<IpBlockMiddleware>();
            app.UseRateLimiter();

            // MCP kill switch (Mcp:Enabled) — rejects /mcp with 503 before any auth work
            // (pipeline order: RequestLogging → IpBlock → RateLimit → KillSwitch → Auth).
            app.UseWhen(context => context.Request.Path.StartsWithSegments("/mcp"),
                branch => branch.UseMiddleware<FinanceManager.Web.Mcp.McpDisabledMiddleware>());

            // Fail-fast catalog check ("no tool without a scope", F-0106): building the
            // registry validates every descriptor, so an invalid tool aborts startup
            // instead of slipping through the scope stage on the first /mcp call.
            _ = app.Services.GetRequiredService<FinanceManager.Application.Mcp.IMcpToolRegistry>();

            if (!(app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("E2E:DisableHttpsRedirection")))
            {
                app.UseHttpsRedirection();
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error", createScopeForErrors: true);
                app.UseHsts();
            }
            else
            {
                // Surfaces the real exception (stack trace in the response body) instead of a bare,
                // bodyless 500, which otherwise made unhandled exceptions during local development and
                // integration tests (both run with Environment=Development) impossible to diagnose.
                app.UseDeveloperExceptionPage();
            }

            if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("E2E:AccountStatisticsFaultInjectionEnabled"))
            {
                var accountStatisticsFaultFile = app.Configuration["E2E:AccountStatisticsFaultFile"];
                app.Use(async (context, next) =>
                {
                    if (context.Request.Path.Equals("/api/accounts/statistics", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(accountStatisticsFaultFile)
                        && File.Exists(accountStatisticsFaultFile))
                    {
                        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                        await context.Response.WriteAsJsonAsync(new { error = "E2E_AccountStatisticsFault", message = "Injected account statistics failure." });
                        return;
                    }

                    await next();
                });
            }
        }

        // Security headers/CSP (with exception-reexecution-safe OnStarting callback), the
        // reexecution probe, static help asset integrity guard and static file serving.
        private static void UseSecurityHeaderPolicy(this WebApplication app)
        {
            app.Use(async (context, next) =>
            {
                // Blazor Server appends its own "frame-ancestors 'self'" Content-Security-Policy
                // value while rendering interactive prerendered pages. Applying the headers in
                // OnStarting - after the endpoint has written its headers - replaces that value
                // instead of producing a duplicate CSP header, so a single policy wins.
                //
                // The help-surface decision must reflect the FINAL surface of the response, not the
                // path of the first pipeline pass: when an exception on a /help route is reexecuted
                // as /Error by the production exception handler, this middleware runs a second time
                // with the /Error path. Each pass therefore only updates a request-wide Items flag,
                // and a single OnStarting callback - registered once per HttpContext because the
                // exception handler's response reset does not unregister earlier callbacks - reads
                // that final state. Reading Request.Path inside the callback itself would be
                // unreliable because the exception handler restores the original request path before
                // late-starting responses execute their OnStarting callbacks.
                _ = CspNonce.GetOrCreate(context);
                context.Items[CspHelpSurfaceItemKey] = HelpSecurityPolicy.IsHelpPath(context.Request.Path);
                if (context.Items[CspHeaderCallbackRegisteredItemKey] is not true)
                {
                    context.Items[CspHeaderCallbackRegisteredItemKey] = true;
                    context.Response.OnStarting(() =>
                    {
                        var isHelpPath = context.Items[CspHelpSurfaceItemKey] is true;
                        var nonce = CspNonce.GetOrCreate(context);
                        // Help responses end up with the nonce-free HelpSecurityPolicy CSP (replaced
                        // below), so the nonce cache invariant does not apply to them: forcing
                        // no-store there would needlessly block caching of the static help HTML.
                        SecurityHeadersPolicy.Apply(context.Response, nonce, enforceHtmlCacheInvariant: !isHelpPath);
                        if (isHelpPath)
                        {
                            context.Response.Headers.ContentSecurityPolicy = HelpSecurityPolicy.ContentSecurityPolicy;
                        }

                        return Task.CompletedTask;
                    });
                }

                await next();
            });

            // The probe must sit downstream of the security headers middleware so its forced exception
            // reproduces the real production failure path: the initial pass has already created the
            // request nonce and registered the OnStarting header callback, exactly like productive
            // exceptions thrown by endpoints or later middleware.
            if (app.Configuration.GetValue<bool>("Testing:CspReexecutionProbeEnabled"))
            {
                app.UseMiddleware<CspReexecutionProbeMiddleware>();
            }

            app.Use(async (context, next) =>
            {
                if (!HelpSecurityPolicy.IsStaticHelpAssetPath(context.Request.Path))
                {
                    await next();
                    return;
                }

                var relativePath = context.Request.Path.Value?.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var fullPath = relativePath is null
                    ? null
                    : Path.Combine(app.Environment.WebRootPath, relativePath);

                var validator = context.RequestServices.GetRequiredService<IHelpAssetIntegrityValidator>();
                if (fullPath is null || !validator.IsTrustedHelpFile(fullPath))
                {
                    app.Logger.LogWarning("Blocked untrusted static help asset: {Path}", context.Request.Path.Value);
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }

                await next();
            });

            // Serve ALL static files including help HTML pages.
            // /.well-known/ requests must not be handled as static files so that
            // the SecurityTxtController endpoints take precedence.
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    if (ctx.Context.Request.Path.StartsWithSegments("/.well-known"))
                    {
                        ctx.Context.Response.StatusCode = StatusCodes.Status404NotFound;
                        ctx.Context.Response.ContentLength = 0;
                        ctx.Context.Response.Body = Stream.Null;
                    }
                }
            });
        }

        // Authentication, authorization, antiforgery and localization. Localization must run
        // AFTER authentication so that HttpContext.User is populated for the culture provider.
        private static void UseAuthenticationPipeline(this WebApplication app)
        {
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseAntiforgery();
            app.UseMiddleware<CookieCsrfProtectionMiddleware>();

            // Localization must run AFTER authentication so that HttpContext.User is populated
            // when UserPreferenceRequestCultureProvider reads the pref_lang JWT claim.
            app.UseRequestLocalization(app.BuildLocalizationOptions());

            app.UseMiddleware<JwtRefreshMiddleware>();

            // Converts ApiAuthenticationRequiredException thrown by server-side API calls during
            // prerendering into a 302 redirect to the login page (incl. returnUrl). Registered
            // inside the exception-handler scope so it wins over the /Error page.
            app.UseMiddleware<AuthenticationRedirectMiddleware>();
        }

        // Endpoint mapping: static assets, Blazor components, antiforgery token endpoint,
        // API controllers and the MCP endpoint group.
        private static void MapApplicationEndpoints(this WebApplication app)
        {
            // Map static assets for CSS/JS bundling
            app.MapStaticAssets();

            // Blazor routing comes last (catches everything else)
            app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
            // Issues a fresh antiforgery request token bound to the currently authenticated
            // user. The prerendered fm-xsrf-token meta tag is only valid for the principal
            // that was present at prerender time; after an in-circuit login the page is not
            // rerendered and the stale token would fail validation. Clients fetch this
            // endpoint right before unsafe requests instead of trusting the meta tag.
            app.MapGet("/api/antiforgery", (HttpContext context, IAntiforgery antiforgery) =>
            {
                var tokens = antiforgery.GetAndStoreTokens(context);
                return Results.Ok(new { tokens.RequestToken });
            }).RequireAuthorization();

            app.MapControllers();

            // MCP endpoint group (JSON-RPC, PAT-authenticated; sits beside /api).
            app.MapMcpEndpoints();
        }

        /// <summary>
        /// Builds the request localization options with supported cultures and the custom
        /// <see cref="UserPreferenceRequestCultureProvider"/>.
        /// <para>
        /// <b>Important:</b> the returned options must be applied via <c>app.UseRequestLocalization</c>
        /// <em>after</em> <c>app.UseAuthentication()</c> so that <see cref="HttpContext.User"/> is already
        /// populated when <see cref="UserPreferenceRequestCultureProvider"/> reads the JWT claims.
        /// </para>
        /// </summary>
        /// <param name="_">The  .</param>
        /// <returns>Configured <see cref="RequestLocalizationOptions"/>.</returns>
        public static RequestLocalizationOptions BuildLocalizationOptions(this WebApplication _)
        {
            var supportedCultures = HelpLanguages.Supported.Select(c => new CultureInfo(c)).ToList();
            var locOptions = new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture(HelpLanguages.DefaultLanguage),
                SupportedCultures = supportedCultures,
                SupportedUICultures = supportedCultures
            };
            locOptions.RequestCultureProviders.Insert(0, new UserPreferenceRequestCultureProvider());
            return locOptions;
        }

    }
}
