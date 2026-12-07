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
    /// Extension methods used to configure the web application builder and the resulting WebApplication.
    /// Encapsulates logging, DI registrations, localization and middleware setup used by the web project.
    /// </summary>
    public static class ProgramExtensions
    {
        // Request-wide security-header state shared between the initial pipeline pass and a possible
        // exception-handler reexecution (see the security headers middleware below).
        private static readonly object CspHelpSurfaceItemKey = new();
        private static readonly object CspHeaderCallbackRegisteredItemKey = new();

        /// <summary>
        /// Configures logging providers for the application. Adds console logging and optionally a file logger
        /// according to configuration section "FileLogging".
        /// </summary>
        /// <param name="builder">The <see cref="WebApplicationBuilder"/> to configure.</param>
        /// <remarks>
        /// Reads configuration keys under "FileLogging" to determine whether file logging should be enabled
        /// and to bind <see cref="FileLoggerOptions"/> when enabled.
        /// </remarks>
        public static void ConfigureLogging(this WebApplicationBuilder builder)
        {
            builder.Logging.ClearProviders();
            builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
            builder.Logging.AddConsole();

            // File logging optional via config flag
            var fileLoggingEnabled = builder.Configuration.GetValue<bool?>("FileLogging:Enabled") ?? true;
            if (fileLoggingEnabled)
            {
                builder.Services.Configure<FileLoggerOptions>(builder.Configuration.GetSection("FileLogging"));
                builder.Logging.AddFile();
            }
        }

        /// <summary>
        /// Registers application services, middleware dependencies and framework services required by the Blazor web project.
        /// This method wires up localization, Razor Components, HTTP clients, background workers, authentication and various app services.
        /// </summary>
        /// <param name="builder">The <see cref="WebApplicationBuilder"/> used to register services.</param>
        public static void RegisterAppServices(this WebApplicationBuilder builder)
        {
            // Localization
            builder.Services.AddLocalization(o => o.ResourcesPath = "Resources");
            builder.Services.AddSingleton<IStringLocalizer<Pages>, PagesStringLocalizer>();
            builder.Services.AddScoped<IReturnAnalysisLocalizer, ReturnAnalysisLocalizer>();
            builder.Services.AddScoped<IGoldenCrossLocalizer, GoldenCrossLocalizer>();
            builder.Services.Configure<GoldenCrossOptions>(builder.Configuration.GetSection(GoldenCrossOptions.SectionName));
            builder.Services.AddScoped<ITrendReversalLocalizer, TrendReversalLocalizer>();
            builder.Services.Configure<TrendReversalOptions>(builder.Configuration.GetSection(TrendReversalOptions.SectionName));

            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents()
                .RegisterPersistentService<JwtCookieAuthTokenProvider>(Microsoft.AspNetCore.Components.Web.RenderMode.InteractiveServer);

            builder.Services.AddControllers();
            builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Default"));
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            var attachmentMaxSizeBytes = AttachmentUploadOptions.NormalizeMaxSizeBytes(
                builder.Configuration.GetValue<long?>("Attachments:MaxSizeBytes")
                    ?? AttachmentUploadOptions.DefaultMaxSizeBytes);
            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = attachmentMaxSizeBytes;
            });

            // Attachment upload validation options
            builder.Services.Configure<AttachmentUploadOptions>(builder.Configuration.GetSection("Attachments"));
            builder.Services.AddSingleton<IAttachmentContentPolicy, AttachmentContentPolicy>();
            builder.Services.Configure<BackupSecurityOptions>(builder.Configuration.GetSection(BackupSecurityOptions.SectionName));
            builder.Services.Configure<MassImportOptions>(builder.Configuration.GetSection(MassImportOptions.SectionName));
            builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));
            builder.Services.AddSingleton<CircuitAuthTokenStore>();
            builder.Services.Configure<FinanceManager.Application.Mcp.McpOptions>(
                builder.Configuration.GetSection(FinanceManager.Application.Mcp.McpOptions.SectionName));
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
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

            // Background task queue
            builder.Services.AddSingleton<IBackgroundTaskManager, BackgroundTaskManager>();
            builder.Services.AddSingleton<IBackgroundTaskExecutor, ClassificationTaskExecutor>();
            builder.Services.AddSingleton<IBackgroundTaskExecutor, BookingTaskExecutor>();
            builder.Services.AddSingleton<IBackgroundTaskExecutor, BackupRestoreTaskExecutor>();
            builder.Services.AddSingleton<IBackgroundTaskExecutor, SecurityPricesBackfillExecutor>();
            builder.Services.AddSingleton<IBackgroundTaskExecutor, RebuildAggregatesTaskExecutor>();
            builder.Services.AddSingleton<IBackgroundTaskExecutor, ReportCacheRefreshTaskExecutor>();
            builder.Services.AddSingleton<IBackgroundTaskExecutor, DemoDataTaskExecutor>();
            builder.Services.AddSingleton<IBackgroundTaskExecutor, PostingTypeReevaluationTaskExecutor>();
            // Conditionally enable BackgroundTaskRunner via config flag
            var enableTaskRunner = builder.Configuration.GetValue<bool?>("BackgroundTasks:Enabled") ?? true;
            if (enableTaskRunner)
            {
                builder.Services.AddHostedService<BackgroundTaskRunner>();
            }

            // Holidays
            builder.Services.AddMemoryCache();
            builder.Services.AddSingleton<InMemoryHolidayProvider>();
            builder.Services.AddSingleton<NagerDateHolidayProvider>();
            builder.Services.AddSingleton<IHolidaySubdivisionService, NagerDateSubdivisionService>();
            builder.Services.AddSingleton<IHolidayProviderResolver, HolidayProviderResolver>();

            // Notifications
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<INotificationWriter, NotificationWriter>();

            builder.Services.AddScoped<IPostingsQueryService, PostingsQueryService>();
            builder.Services.AddScoped<Application.Postings.IPostingsQueryService>(sp => sp.GetRequiredService<IPostingsQueryService>());
            builder.Services.AddScoped<Application.Budget.IBudgetReportExportService, BudgetReportExportService>();
            builder.Services.AddLoadingBar(options =>
            {
                options.Colors = new[]
                {
                    "#4dabf7",
                    "#51cf66",
                    "#ffd43b",
                    "#ff6b6b",
                    "#b197fc",
                    "#20c997",
                    "#ff922b"
                };
                options.Height = "3px";
                options.Top = "0";
                options.MobileTop = "54px";
                options.MobileBreakpoint = "900px";
                options.ZIndex = 1200;
            });
            builder.Services.AddSingleton<IHelpContentRenderer, HelpContentRenderer>();
            builder.Services.AddSingleton<IHelpAssetIntegrityValidator, HelpAssetIntegrityValidator>();

            // Monthly reminder scheduler
            builder.Services.AddScoped<MonthlyReminderJob>();
            builder.Services.AddHostedService<MonthlyReminderScheduler>();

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
                var baseUri = !string.IsNullOrWhiteSpace(configuredBaseUri)
                    ? configuredBaseUri
                    : ctx != null
                    ? $"{ctx.Request.Scheme}://{ctx.Request.Host.ToUriComponent()}{ctx.Request.PathBase.Value}/"
                    : "https://localhost:5001/";
                client.BaseAddress = new Uri(baseUri);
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

            // JWT + Identity
            builder.Services
                .AddOptions<JwtOptions>()
                .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
                .ValidateOnStart();
            builder.Services.AddSingleton<IValidateOptions<JwtOptions>>(new JwtOptionsValidator(builder.Environment));
            builder.Services.AddSingleton<JwtTokenValidationParametersFactory>();
            builder.Services.AddScoped<IJwtRefreshService, JwtRefreshService>();

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
                    options.SaveToken = false;
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = ctx =>
                        {
                            // Only fall back to the auth cookie when the request does not already carry a
                            // Bearer Authorization header. ctx.Token is always empty at this point because
                            // JwtBearerHandler extracts the header only after this event has run, so the
                            // header itself must be checked - otherwise a stale cookie would silently
                            // override a valid bearer token.
                            var authorization = ctx.Request.Headers.Authorization.ToString();
                            if (string.IsNullOrEmpty(authorization) || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                            {
                                var cookie = ctx.Request.Cookies["FinanceManager.Auth"];
                                if (!string.IsNullOrEmpty(cookie))
                                {
                                    ctx.Token = cookie;
                                }
                            }
                            return Task.CompletedTask;
                        },
                        OnTokenValidated = async ctx =>
                        {
                            var userIdValue = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                                ?? ctx.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                            var tokenStamp = ctx.Principal?.FindFirstValue(JwtRefreshService.SecurityStampClaimType);
                            if (!Guid.TryParse(userIdValue, out var userId) || string.IsNullOrWhiteSpace(tokenStamp))
                            {
                                ctx.Fail("Invalid token user state");
                                return;
                            }

                            var userManager = ctx.HttpContext.RequestServices.GetRequiredService<UserManager<User>>();
                            var user = await userManager.FindByIdAsync(userId.ToString());
                            if (user is null || !user.Active)
                            {
                                ctx.Fail("Invalid token user state");
                                return;
                            }

                            var currentStamp = await userManager.GetSecurityStampAsync(user);
                            if (!string.Equals(tokenStamp, currentStamp, StringComparison.Ordinal))
                            {
                                ctx.Fail("Invalid token user state");
                                return;
                            }

                            var tokenHasAdminRole = ctx.Principal?.IsInRole("Admin") == true;
                            var currentHasAdminRole = await userManager.IsInRoleAsync(user, "Admin");
                            if (tokenHasAdminRole != currentHasAdminRole)
                            {
                                ctx.Fail("Invalid token user state");
                            }
                        }
                    };
                });
            builder.Services
                .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<JwtTokenValidationParametersFactory>((options, factory) =>
                {
                    options.TokenValidationParameters = factory.Create();
                });

            var identitySection = builder.Configuration.GetSection("Identity");
            var lockoutSection = identitySection.GetSection("Lockout");
            var passwordSection = identitySection.GetSection("Password");

            builder.Services.AddIdentity<User, IdentityRole<Guid>>(options =>
            {
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(lockoutSection.GetValue<int>("DefaultLockoutMinutes", 5));
                options.Lockout.MaxFailedAccessAttempts = lockoutSection.GetValue<int>("MaxFailedAccessAttempts", 3);
                options.Lockout.AllowedForNewUsers = lockoutSection.GetValue<bool>("AllowedForNewUsers", true);

                options.Password.RequireDigit = passwordSection.GetValue<bool>("RequireDigit", true);
                options.Password.RequiredLength = passwordSection.GetValue<int>("RequiredLength", 8);
                options.Password.RequireNonAlphanumeric = passwordSection.GetValue<bool>("RequireNonAlphanumeric", false);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            // Use custom PBKDF2 password hasher implementation from Infrastructure so UserManager hashes passwords consistently
            builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordHasher<User>, FinanceManager.Infrastructure.Auth.Pbkdf2IdentityPasswordHasher>();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                // Unique cookie name for this app (prevents collision with other apps on same domain)
                options.Cookie.Name = "FinanceManager.Identity";
                options.Cookie.Path = "/"; // keep app-wide; could be app-specific path if you host under same domain/path
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

                options.LoginPath = "/Login";
                options.AccessDeniedPath = "/AccessDenied";
                options.SlidingExpiration = true;

            });
            builder.Services
                .AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
                .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
                {
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(jwtOptions.Value.LifetimeMinutes);
                });

            builder.Services.AddAntiforgery(options =>
            {
                options.Cookie.Name = "FinanceManager.Antiforgery";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });

            // MCP: PAT authentication scheme (separate path from JWT/cookie) and the
            // authorization policy that binds the /mcp endpoints to it exclusively.
            builder.Services.AddAuthentication()
                .AddScheme<FinanceManager.Web.Mcp.McpAuthOptions, FinanceManager.Web.Mcp.McpAuthHandler>(
                    FinanceManager.Web.Mcp.McpAuthenticationDefaults.Scheme, _ => { });
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(FinanceManager.Web.Mcp.McpAuthenticationDefaults.Policy, policy =>
                {
                    policy.AddAuthenticationSchemes(FinanceManager.Web.Mcp.McpAuthenticationDefaults.Scheme);
                    policy.RequireAuthenticatedUser();
                });
            });

            // MCP server layer: access context, session hub, registry, dispatcher and the
            // compiled tool catalog (katalog-v1, T32/T33 live; data tools follow in step 2).
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpAccessContext, FinanceManager.Web.Mcp.McpAccessContext>();
            builder.Services.AddSingleton<FinanceManager.Web.Mcp.McpSessionHub>();
            builder.Services.AddSingleton<FinanceManager.Web.Mcp.McpToolRateLimiter>();
            builder.Services.AddSingleton<FinanceManager.Web.Mcp.McpAnomalyTracker>();
            builder.Services.AddScoped<FinanceManager.Web.Mcp.McpToolDispatcher>();
            // Stateless backup-download tickets (fm_admin_backups 'download' → GET
            // /mcp/download/{token}): DataProtection-signed payload, no ticket table.
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpDownloadTicketService, FinanceManager.Web.Mcp.McpDownloadTicketService>();
            // Approval queue runners (EP-09): the persistent AiActionRequest table is the
            // queue — the executor polls approved requests, the expiry sweep marks overdue
            // ones. Both are inert while Mcp:Enabled is off.
            builder.Services.AddHostedService<FinanceManager.Web.Services.AiActionExecutorService>();
            builder.Services.AddHostedService<FinanceManager.Web.Services.AiActionExpiryService>();
            // Agent workflows (EP-11): the SSE status publisher fans request transitions
            // out to the GET /mcp subscriptions of the owning access (F-1101); the
            // retention runner sweeps expired audit entries and terminal requests (F-1104).
            // Both are inert while Mcp:Enabled is off.
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpRequestStatusPublisher, FinanceManager.Web.Mcp.McpRequestStatusPublisher>();
            builder.Services.AddHostedService<FinanceManager.Web.Services.McpAuditRetentionService>();
            // Read-only tool catalog (EP-02): descriptors are singletons (compiled catalog),
            // handlers are scoped adapters on the I*Service contracts.
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmCapabilitiesDescribeDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmTaskStatusDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAccountsOverviewDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmPostingsQueryDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmReportingAggregateDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmContactsLookupDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmBudgetOverviewDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmSavingsPlanAnalysisDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmSecuritiesAnalysisDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementImportsReviewDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAttachmentsReadDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmConfigurationReadDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftsReadDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftValidateDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmPostingReversalCheckDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmContactsSuggestDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmBudgetRulesSuggestDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftAnalyzeDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftPrepareBookingDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftImportDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftCompleteDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftEditDescriptor>();
            // Master-data write tools (EP-08, T22–T29): schreibvorbereitend; the
            // final/destructive sub-operations answer Err_Mcp_ApprovalRequired until EP-09.
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmContactsManageDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAccountsManageDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmSavingsPlansManageDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmSecuritiesManageDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmBudgetsManageDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmCategoriesManageDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAttachmentsManageDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmReportsConfigurationManageDescriptor>();
            // EP-10: approval-bound final actions — booking/discard of statement drafts and
            // posting reversal always run via the persistent AiActionRequest queue.
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftBookDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmStatementDraftDiscardDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmPostingReverseDescriptor>();
            // Administrative tools (T34–T38): owner admin gate + (Administration, …) scopes;
            // the final/effective sub-operations run through the AiActionRequest queue.
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAdminStatusDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAdminUpdatesDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAdminBackupsDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAdminNotificationsDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAdminSettingsDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolRegistry, FinanceManager.Web.Mcp.McpToolRegistry>();
            builder.Services.AddScoped<FinanceManager.Web.Mcp.McpRecordScopeFilter>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmCapabilitiesDescribeHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmTaskStatusHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAccountsOverviewHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmPostingsQueryHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmReportingAggregateHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmContactsLookupHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmBudgetOverviewHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmSavingsPlanAnalysisHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmSecuritiesAnalysisHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementImportsReviewHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAttachmentsReadHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmConfigurationReadHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftsReadHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftValidateHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmPostingReversalCheckHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmContactsSuggestHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmBudgetRulesSuggestHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftAnalyzeHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftPrepareBookingHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftImportHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftCompleteHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftEditHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmContactsManageHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAccountsManageHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmSavingsPlansManageHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmSecuritiesManageHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmBudgetsManageHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmCategoriesManageHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAttachmentsManageHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmReportsConfigurationManageHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftBookHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmStatementDraftDiscardHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmPostingReverseHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAdminStatusHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAdminUpdatesHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAdminBackupsHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAdminNotificationsHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAdminSettingsHandler>();
        }

        private static string? ExtractMcpHint(HttpContext httpContext)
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

        /// <summary>
        /// Configures middleware components and routing for the application including authentication, authorization,
        /// static files, antiforgery and custom middleware such as IP blocking and JWT refresh.
        /// </summary>
        /// <param name="app">The <see cref="WebApplication"/> instance to configure.</param>
        public static void ConfigureMiddleware(this WebApplication app)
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
            app.UseForwardedHeaders(forwardedHeadersOptions);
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
        /// Applies pending EF Core migrations, runs any post-migration patches and ensures the Admin role and domain admin mappings exist.
        /// </summary>
        /// <param name="app">The <see cref="WebApplication"/> instance used to create scopes and obtain services.</param>
        /// <remarks>
        /// This method will migrate the database and may throw exceptions on failure. It also attempts to run
        /// a runtime SchemaPatcher and to ensure that domain users with IsAdmin are members of the Admin identity role.
        /// </remarks>
        /// <exception cref="Microsoft.Data.Sqlite.SqliteException">May be thrown when running migrations against a SQLite database with an unexpected schema.</exception>
        /// <exception cref="Exception">Any exception raised during migration will be rethrown after logging.</exception>
        public static void ApplyMigrationsAndSeed(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            try
            {
                db.Database.Migrate();
                var schemaLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SchemaPatcher");
                // Run runtime patcher to trigger background work that cannot run in migrations (e.g. rebuilding aggregates)
                try
                {
                    SchemaPatcher.RunPostMigrationPatches(scope.ServiceProvider, db, schemaLogger);
                }
                catch (Exception ex)
                {
                    schemaLogger.LogError(ex, "Post-migration patches failed");
                }
                EnsureAdminRole(app, scope, db);
            }
            catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.SqliteErrorCode == 1)
            {
                app.Logger.LogError(ex, "EF Core migrations failed ? likely existing database created via EnsureCreated()");
                throw;
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "Database migration failed");
                throw;
            }

            // Run auto-initializer if present
            using var scope2 = app.Services.CreateScope();
            var initializer = scope2.ServiceProvider.GetService<IAutoInitializationService>();
            initializer?.Run();
        }

        /// <summary>
        /// Applies the persisted update settings (from <see cref="IUpdateSettingsStore"/>) onto the auto-update
        /// library's runtime <c>AutoUpdateOptions</c> singleton before the host starts.
        /// </summary>
        /// <param name="app">The <see cref="WebApplication"/> instance used to resolve services and for logging.</param>
        /// <remarks>
        /// <see cref="AutoUpdateHostBuilderExtensions.UseAutoUpdate"/> only seeds <c>AutoUpdateOptions</c> from
        /// <c>appsettings*.json</c>; without this step, settings previously saved through the setup UI would only
        /// take effect once the admin saves them again after each restart (they were applied in-memory by
        /// <see cref="IUpdateSettingsStore.ApplyToOptions"/> only from <c>UpdateOrchestratorAdapter.SaveSettingsAsync</c>/
        /// <c>ScheduleAsync</c>), while the auto-update hosted services would keep running against the
        /// configuration-only defaults after every restart. Must run before <c>app.Run()</c>/<c>app.RunAsync()</c>
        /// starts <c>AutoUpdateCheckerService</c>/<c>AutoUpdateSchedulerService</c>, which read <c>AutoUpdateOptions</c>
        /// as soon as they start. Failures are logged and swallowed so that a corrupt settings file cannot prevent
        /// the application from starting; the appsettings-configured defaults remain in effect in that case.
        /// </remarks>
        public static void ApplyPersistedUpdateSettings(this WebApplication app)
        {
            try
            {
                var settingsStore = app.Services.GetRequiredService<IUpdateSettingsStore>();
                var settings = settingsStore.GetAsync().GetAwaiter().GetResult();
                settingsStore.ApplyToOptions(settings);
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "Failed to apply persisted update settings at startup; using appsettings-configured defaults instead.");
            }
        }

        /// <summary>
        /// Ensures that the Admin identity role exists and synchronizes role membership with domain users marked as IsAdmin.
        /// This is an internal helper used by <see cref="ApplyMigrationsAndSeed(WebApplication)"/>.
        /// </summary>
        /// <param name="app">The application instance used for logging.</param>
        /// <param name="scope">A service scope used to resolve scoped services such as RoleManager and UserManager.</param>
        /// <param name="db">The application database context.</param>
        private static void EnsureAdminRole(WebApplication app, IServiceScope scope, AppDbContext db)
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var roleExists = roleManager.RoleExistsAsync("Admin").GetAwaiter().GetResult();
            if (!roleExists)
            {
                var r = new IdentityRole<Guid> { Name = "Admin", NormalizedName = "ADMIN" };
                roleManager.CreateAsync(r).GetAwaiter().GetResult();
            }

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

            // Ensure users that are marked IsAdmin in domain are members of the Admin role
            var domainAdmins = db.Users.AsNoTracking().Where(u => u.IsAdmin).ToList();
            foreach (var du in domainAdmins)
            {
                try
                {
                    var identityUser = userManager.FindByIdAsync(du.Id.ToString()).GetAwaiter().GetResult();
                    if (identityUser != null && !userManager.IsInRoleAsync(identityUser, "Admin").GetAwaiter().GetResult())
                    {
                        var addRes = userManager.AddToRoleAsync(identityUser, "Admin").GetAwaiter().GetResult();
                        if (!addRes.Succeeded)
                        {
                            app.Logger.LogWarning("Failed to add user {UserId} to Admin role: {Errors}", du.Id, string.Join(", ", addRes.Errors.Select(e => e.Description)));
                        }
                    }
                }
                catch (Exception ex)
                {
                    app.Logger.LogWarning(ex, "Failed to ensure user {UserId} is in Admin role", du.Id);
                }
            }

            // Ensure users in Admin role are marked as IsAdmin in domain
            var usersInRole = userManager.GetUsersInRoleAsync("Admin").GetAwaiter().GetResult();
            var domainChanged = false;
            foreach (var iu in usersInRole)
            {
                try
                {
                    var domainUser = db.Users.FirstOrDefault(u => u.Id == iu.Id);
                    if (domainUser != null && !domainUser.IsAdmin)
                    {
                        domainUser.SetAdmin(true);
                        domainChanged = true;
                    }
                }
                catch (Exception ex)
                {
                    app.Logger.LogWarning(ex, "Failed to sync role->domain IsAdmin for user {UserId}", iu.Id);
                }
            }

            if (domainChanged)
            {
                try
                {
                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Failed to persist IsAdmin changes to domain users");
                }
            }
        }
    }
}
