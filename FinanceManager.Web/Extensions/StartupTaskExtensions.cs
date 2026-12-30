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
    /// Startup tasks that run after the host is built but before it starts serving:
    /// EF Core migrations and seeding, and applying persisted auto-update settings.
    /// </summary>
    public static class StartupTaskExtensions
    {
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
                var connectionString = db.Database.GetConnectionString();
                var databasePathAvailable = LegacySqliteDatabaseRecovery.TryResolveDatabasePath(connectionString, null, out var databasePath);

                if (databasePathAvailable)
                {
                    // reconcile a possibly interrupted legacy recovery before anything else touches the database
                    var resume = LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery(databasePath, app.Logger);
                    if (!resume.StartupMayContinue)
                    {
                        app.Logger.LogCritical("Interrupted legacy recovery cannot be resumed automatically: {AbortMessage}", resume.AbortMessage);
                        throw new InvalidOperationException(resume.AbortMessage);
                    }
                }

                if (databasePathAvailable && LegacySqliteDatabaseRecovery.IsLegacyDatabase(databasePath))
                {
                    app.Logger.LogWarning("Database {DatabasePath} has no usable EF migrations history; starting controlled legacy recovery", databasePath);
                    LegacySqliteDatabaseRecovery.Recover(databasePath, () =>
                    {
                        db.Database.Migrate();
                        return true;
                    }, app.Logger);
                }
                else
                {
                    var settingsSnapshot = UserImportSettingsRebuildGuard.CaptureIfRebuildPending(db, app.Logger);
                    if (settingsSnapshot != null && databasePathAvailable)
                    {
                        UserImportSettingsRebuildGuard.CreatePreMigrationBackup(databasePath, app.Logger);
                    }

                    var recoveredLegacyDatabase = false;
                    try
                    {
                        db.Database.Migrate();
                    }
                    catch (Microsoft.Data.Sqlite.SqliteException ex) when (databasePathAvailable
                        && LegacySqliteDatabaseRecovery.ShouldRecoverAfterMigrationFailure(ex, databasePath))
                    {
                        app.Logger.LogWarning(ex, "EF Core migrations failed for legacy database {DatabasePath}; starting controlled recovery", databasePath);
                        LegacySqliteDatabaseRecovery.Recover(databasePath, () =>
                        {
                            db.Database.Migrate();
                            return true;
                        }, app.Logger);
                        recoveredLegacyDatabase = true;
                    }

                    if (!recoveredLegacyDatabase)
                    {
                        UserImportSettingsRebuildGuard.RestoreAfterMigration(settingsSnapshot, db, app.Logger);
                    }
                }

                var schemaLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SchemaPatcher");
                // Run post-migration tasks to trigger background work that cannot run in migrations (e.g. rebuilding aggregates)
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
