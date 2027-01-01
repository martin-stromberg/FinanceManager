using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Infrastructure;
using FinanceManager.Infrastructure.Accounts;
using FinanceManager.Infrastructure.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Tests.TestHelpers;

/// <summary>
/// Shared registration helper for backup/restore tests that construct their own
/// <see cref="ServiceProvider"/> and call <c>BackupService.ApplyAsync</c>: the restore path
/// requires <see cref="IAccountReconciliationBaselineService"/> and the process-wide
/// <see cref="IUserMaintenanceGate"/> to be resolvable from the same scope.
/// </summary>
internal static class ReconciliationTestServices
{
    /// <summary>
    /// Registers the baseline capture service as scoped and the maintenance gate as singleton,
    /// matching the productive lifetimes. The consuming service provider must additionally
    /// register the <c>AppDbContext</c> and a logger factory; the baseline service resolves
    /// through <c>IDbContextFactory</c>, so an <c>AddDbContextFactory</c> registration (or a
    /// direct implementation registration) is required as well.
    /// </summary>
    /// <param name="services">The service collection to extend.</param>
    /// <returns>The same collection for fluent chaining.</returns>
    internal static IServiceCollection AddReconciliationTestServices(this IServiceCollection services)
    {
        // Factory registration matching the productive one: the implementation carries a second
        // public constructor (shared caller-owned context) with the same parameter count, which
        // the container cannot disambiguate.
        services.AddScoped<IAccountReconciliationBaselineService>(sp =>
            new AccountReconciliationBaselineService(
                sp.GetRequiredService<IDbContextFactory<AppDbContext>>(),
                sp.GetRequiredService<ILogger<AccountReconciliationBaselineService>>()));
        services.AddSingleton<IUserMaintenanceGate, UserMaintenanceGate>();
        return services;
    }
}
