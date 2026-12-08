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
    /// JWT bearer authentication, ASP.NET Core Identity, cookie and antiforgery configuration.
    /// </summary>
    public static class IdentityAuthExtensions
    {
        /// <summary>
        /// Registers JWT validation, Identity, the application cookie and antiforgery services.
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        internal static void AddIdentityAndAuthentication(this WebApplicationBuilder builder)
        {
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
        }
    }
}
