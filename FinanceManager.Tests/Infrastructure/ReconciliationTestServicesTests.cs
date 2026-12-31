using FinanceManager.Application;
using FinanceManager.Application.Accounts;
using FinanceManager.Infrastructure;
using FinanceManager.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Tests.Infrastructure;

/// <summary>
/// Verifies the shared registration helper <see cref="ReconciliationTestServices"/>: both services
/// resolve from a minimal backup-test service provider and the gate is a singleton.
/// </summary>
public sealed class ReconciliationTestServicesTests
{
    /// <summary>
    /// Builds a provider with the helper and resolves both services.
    /// </summary>
    /// <returns>The result.</returns>
    [Fact]
    public void AddReconciliationTestServices_ShouldRegisterBothServices_WhenResolved()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var connectionString = $"Data Source=file:reconciliation-testservices-{Guid.NewGuid():N}?mode=memory&cache=shared";
        using var anchor = new SqliteConnection(connectionString);
        anchor.Open();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        // Scoped lifetime mirroring the productive registration in AddInfrastructure.
        services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(connectionString), ServiceLifetime.Scoped);
        services.AddReconciliationTestServices();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        var baseline = scope.ServiceProvider.GetService<IAccountReconciliationBaselineService>();
        Assert.NotNull(baseline);

        var gate1 = provider.GetService<IUserMaintenanceGate>();
        var gate2 = provider.GetService<IUserMaintenanceGate>();
        Assert.NotNull(gate1);
        Assert.Same(gate1, gate2);
    }
}
