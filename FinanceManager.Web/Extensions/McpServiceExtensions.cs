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
    /// MCP server layer: PAT authentication scheme, authorization policy, access context,
    /// session hub, dispatcher, hosted approval/retention services and the compiled tool catalog.
    /// </summary>
    public static class McpServiceExtensions
    {
        /// <summary>
        /// Registers the MCP authentication scheme, authorization policy and the full tool catalog
        /// (descriptors as singletons, handlers as scoped adapters).
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        internal static void AddMcpServices(this WebApplicationBuilder builder)
        {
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
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmPostingsAggregateDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmAccountBalanceHistoryDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmReportingAggregateDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmContactsLookupDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmBudgetOverviewDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmSavingsPlanAnalysisDescriptor>();
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmSecuritiesAnalysisDescriptor>();
            // fm_portfolio_analysis_report (T41): read-only portfolio report contract, activated
            // in step 9 of meta project #745 after the owner approval of 2027-01-01 (issue #742).
            builder.Services.AddSingleton<FinanceManager.Application.Mcp.IMcpToolDescriptor, FinanceManager.Web.Mcp.Tools.FmPortfolioAnalysisReportDescriptor>();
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
            builder.Services.AddScoped<FinanceManager.Web.Mcp.McpPostingRecordScopeGuard>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmCapabilitiesDescribeHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmTaskStatusHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAccountsOverviewHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmPostingsQueryHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmPostingsAggregateHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmAccountBalanceHistoryHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmReportingAggregateHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmContactsLookupHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmBudgetOverviewHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmSavingsPlanAnalysisHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmSecuritiesAnalysisHandler>();
            builder.Services.AddScoped<FinanceManager.Application.Mcp.IMcpToolHandler, FinanceManager.Web.Mcp.Tools.FmPortfolioAnalysisReportToolHandler>();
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
    }
}
