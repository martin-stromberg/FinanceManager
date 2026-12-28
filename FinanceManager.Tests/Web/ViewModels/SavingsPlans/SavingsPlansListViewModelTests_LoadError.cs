using FinanceManager.Shared;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.ViewModels.SavingsPlans;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web.ViewModels.SavingsPlans;

/// <summary>
/// Covers propagation of savings-plan-list load failures into the generic list error state.
/// </summary>
public sealed class SavingsPlansListViewModelTests_LoadError
{
    /// <summary>
    /// A failed savings-plan query is surfaced as a reachable load-error state instead of a silent empty list.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ApiFailure_SetsLoadErrorState()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .Setup(x => x.SavingsPlans_ListAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("load failed"));
        var vm = new SavingsPlansListViewModel(ViewModelTestServices.Create(apiMock.Object));

        await vm.InitializeAsync();

        Assert.True(vm.HasLoadError);
        Assert.Equal("Err_TestLoad", vm.LastErrorCode);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }
    private static SavingsPlanDto Plan(string name)
        => new(
            Guid.NewGuid(),
            name,
            SavingsPlanType.OneTime,
            100m,
            new DateTime(2026, 12, 31),
            null,
            true,
            new DateTime(2026, 1, 1),
            null,
            null);

    private static void SetupAuxiliarySuccesses(Mock<IApiClient> apiMock)
    {
        apiMock
            .Setup(x => x.SavingsPlanCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SavingsPlanCategoryDto>());
        apiMock
            .Setup(x => x.SavingsPlans_AnalyzeAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("analysis unavailable"));
    }

    /// <summary>
    /// An empty but successful savings-plan result is valid and must not be confused with a load failure.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_EmptySuccess_DoesNotSetLoadError()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.SavingsPlans_ListAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SavingsPlanDto>());
        SetupAuxiliarySuccesses(apiMock);
        var vm = new SavingsPlansListViewModel(ViewModelTestServices.Create(apiMock.Object));

        await vm.InitializeAsync();

        Assert.False(vm.HasLoadError);
        Assert.False(vm.HasLoadMoreError);
        Assert.Null(vm.LastError);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }

    /// <summary>
    /// A successful empty reload removes previously loaded plans and clears a previous error state completely.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_EmptyReloadAfterContentAndFailure_ClearsItemsAndErrorState()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .SetupSequence(x => x.SavingsPlans_ListAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Plan("initial") })
            .ThrowsAsync(new HttpRequestException("load failed"))
            .ReturnsAsync(Array.Empty<SavingsPlanDto>());
        SetupAuxiliarySuccesses(apiMock);
        var vm = new SavingsPlansListViewModel(ViewModelTestServices.Create(apiMock.Object));

        await vm.InitializeAsync();
        Assert.Single(vm.Items);
        await vm.InitializeAsync();
        Assert.True(vm.HasLoadError);

        await vm.InitializeAsync();

        Assert.False(vm.HasLoadError);
        Assert.False(vm.HasLoadMoreError);
        Assert.Null(vm.LastError);
        Assert.Empty(vm.Items);
    }

}
