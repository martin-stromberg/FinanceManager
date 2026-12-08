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
    /// Registrations for localization, Razor/Blazor infrastructure and core application services
    /// (attachments, notifications, postings, help system).
    /// </summary>
    public static class CoreServicesExtensions
    {
        /// <summary>
        /// Registers localization, Razor Components, controllers, the infrastructure layer and
        /// core configuration options (attachments, backup security, mass import, auth, MCP).
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        internal static void AddCoreServices(this WebApplicationBuilder builder)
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
        }

        /// <summary>
        /// Registers holidays, notifications, postings query services, the loading bar and the help system.
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        internal static void AddDomainSupportServices(this WebApplicationBuilder builder)
        {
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
            // Central whitelisted CSSOM bridge wrapper (Issue #672); components use it to apply
            // validated data-fm-* driven custom properties after rendering.
            builder.Services.AddScoped<IFmCssVarsInterop, FmCssVarsInterop>();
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
        }
    }
}
