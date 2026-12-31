using FinanceManager.Shared;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels;
using FinanceManager.Web.ViewModels.Accounts;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.Accounts;

/// <summary>
/// Tests the routing factory contract of the reconciliation protocol list and its period-value detail list.
/// </summary>
public sealed class AccountReconciliationListViewModelFactoryTests
{
    /// <summary>
    /// Verifies that the protocol route without an entry id creates the account-entry protocol list.
    /// </summary>
    [Fact]
    public void Create_ShouldCreateProtocolList_ForReconciliationRouteWithoutId()
    {
        var factory = CreateFactory();

        var result = factory.Create("accounts", "reconciliation", null);

        Assert.NotNull(result);
        Assert.IsType<AccountReconciliationListViewModel>(result.Provider);
    }

    /// <summary>
    /// Verifies that a valid entry id creates the aggregate detail list bound to that id.
    /// </summary>
    [Fact]
    public void Create_ShouldCreateAggregateDetailList_ForReconciliationRouteWithValidGuid()
    {
        var factory = CreateFactory();
        var entryId = Guid.NewGuid();

        var result = factory.Create("accounts", "reconciliation", entryId.ToString());

        Assert.NotNull(result);
        Assert.IsType<AccountReconciliationAggregateListViewModel>(result.Provider);
    }

    /// <summary>
    /// Verifies that malformed detail ids are rejected instead of being interpreted as another list route.
    /// </summary>
    [Fact]
    public void Create_ShouldReturnNull_ForReconciliationRouteWithMalformedId()
    {
        var factory = CreateFactory();

        var result = factory.Create("accounts", "reconciliation", "not-a-guid");

        Assert.Null(result);
    }

    private static ListViewModelFactory CreateFactory()
    {
        var api = new Mock<IApiClient>();
        var services = ViewModelTestServices.Create(api.Object);
        return new ListViewModelFactory(services, new PagesStringLocalizer());
    }
}
