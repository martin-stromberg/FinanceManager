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
    /// Background task queue, task executors and hosted schedulers.
    /// </summary>
    public static class BackgroundTaskExtensions
    {
        /// <summary>
        /// Registers the background task manager, all task executors and the optional task runner.
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        internal static void AddBackgroundTasks(this WebApplicationBuilder builder)
        {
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
        }

        /// <summary>
        /// Registers the monthly reminder job and its scheduler hosted service.
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        internal static void AddReminderServices(this WebApplicationBuilder builder)
        {
            // Monthly reminder scheduler
            builder.Services.AddScoped<MonthlyReminderJob>();
            builder.Services.AddHostedService<MonthlyReminderScheduler>();
        }
    }
}
