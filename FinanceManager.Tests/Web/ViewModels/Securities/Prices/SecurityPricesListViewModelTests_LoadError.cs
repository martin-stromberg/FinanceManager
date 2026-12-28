using FinanceManager.Shared;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.ViewModels.Securities.Prices;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web.ViewModels.Securities.Prices;

/// <summary>
/// Covers propagation of security-price-list load failures into the generic list error state.
/// </summary>
public sealed class SecurityPricesListViewModelTests_LoadError
{
    /// <summary>
    /// A failed price query is surfaced as a reachable load-error state instead of a silent empty list.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ApiFailure_SetsLoadErrorState()
    {
        var securityId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .Setup(x => x.Securities_GetPricesAsync(securityId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("load failed"));
        var vm = new SecurityPricesListViewModel(ViewModelTestServices.Create(apiMock.Object), securityId);

        await vm.InitializeAsync();

        Assert.True(vm.HasLoadError);
        Assert.Equal("Err_TestLoad", vm.LastErrorCode);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }
    private static SecurityPriceDto Price(decimal close)
        => new(new DateTime(2026, 7, 20), close);

    /// <summary>
    /// An empty but successful first page is a valid result and must not be confused with a load failure.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_EmptySuccess_DoesNotSetLoadError()
    {
        var securityId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.Securities_GetPricesAsync(securityId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SecurityPriceDto>());
        var vm = new SecurityPricesListViewModel(ViewModelTestServices.Create(apiMock.Object), securityId);

        await vm.InitializeAsync();

        Assert.False(vm.HasLoadError);
        Assert.False(vm.HasLoadMoreError);
        Assert.Null(vm.LastError);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }

    /// <summary>
    /// A successful empty reload removes previously loaded prices and clears a previous error state completely.
    /// </summary>
    [Fact]
    public async Task LoadAsync_EmptyReloadAfterContentAndFailure_ClearsItemsAndErrorState()
    {
        var securityId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .SetupSequence(x => x.Securities_GetPricesAsync(securityId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Price(12.34m) })
            .ThrowsAsync(new HttpRequestException("load failed"))
            .ReturnsAsync(Array.Empty<SecurityPriceDto>());
        var vm = new SecurityPricesListViewModel(ViewModelTestServices.Create(apiMock.Object), securityId);

        await vm.LoadAsync();
        Assert.Single(vm.Items);
        await vm.LoadAsync();
        Assert.True(vm.HasLoadError);

        await vm.LoadAsync();

        Assert.False(vm.HasLoadError);
        Assert.False(vm.HasLoadMoreError);
        Assert.Null(vm.LastError);
        Assert.Empty(vm.Items);
    }

    /// <summary>
    /// A page-two failure keeps the already loaded first page visible, exposes a subsequent-page error
    /// instead of end-of-list, and can be retried against the same raw page cursor.
    /// </summary>
    [Fact]
    public async Task LoadMoreAsync_PageTwoFailureWithPartialData_IsVisibleAndRetryable()
    {
        var securityId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .Setup(x => x.Securities_GetPricesAsync(securityId, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, 100).Select(i => Price(i)).ToList());
        apiMock
            .SetupSequence(x => x.Securities_GetPricesAsync(securityId, 100, 100, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("load failed"))
            .ReturnsAsync(new[] { Price(200m) });
        var vm = new SecurityPricesListViewModel(ViewModelTestServices.Create(apiMock.Object), securityId);
        await vm.InitializeAsync();

        await vm.LoadMoreAsync();

        Assert.Equal(100, vm.Items.Count);
        Assert.False(vm.HasLoadError);
        Assert.True(vm.HasLoadMoreError);
        Assert.True(vm.CanLoadMore);

        await vm.LoadMoreAsync();

        Assert.False(vm.HasLoadMoreError);
        Assert.Equal(101, vm.Items.Count);
        Assert.Equal(200m, vm.Items[100].Close);
    }

}
