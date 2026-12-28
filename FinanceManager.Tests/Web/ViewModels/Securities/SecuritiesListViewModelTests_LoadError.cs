using FinanceManager.Shared;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.ViewModels.Securities;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web.ViewModels.Securities;

/// <summary>
/// Covers propagation of securities-list load failures into the generic list error state.
/// </summary>
public sealed class SecuritiesListViewModelTests_LoadError
{
    /// <summary>
    /// A failed securities query is surfaced as a reachable load-error state instead of a silent empty list.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ApiFailure_SetsLoadErrorState()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .Setup(x => x.Securities_ListAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("load failed"));
        var vm = new SecuritiesListViewModel(ViewModelTestServices.Create(apiMock.Object));

        await vm.InitializeAsync();

        Assert.True(vm.HasLoadError);
        Assert.Equal("Err_TestLoad", vm.LastErrorCode);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }
    private static SecurityDto Security(string name)
        => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Identifier = name,
            IsActive = true,
            CreatedUtc = new DateTime(2026, 1, 1)
        };

    private static void SetupSecurityCategoriesSuccess(Mock<IApiClient> apiMock)
        => apiMock
            .Setup(x => x.SecurityCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SecurityCategoryDto>());

    /// <summary>
    /// An empty but successful securities result is valid and must not be confused with a load failure.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_EmptySuccess_DoesNotSetLoadError()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.Securities_ListAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SecurityDto>());
        SetupSecurityCategoriesSuccess(apiMock);
        var vm = new SecuritiesListViewModel(ViewModelTestServices.Create(apiMock.Object));

        await vm.InitializeAsync();

        Assert.False(vm.HasLoadError);
        Assert.False(vm.HasLoadMoreError);
        Assert.Null(vm.LastError);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }

    /// <summary>
    /// A successful empty reload removes previously loaded securities and clears a previous error state completely.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_EmptyReloadAfterContentAndFailure_ClearsItemsAndErrorState()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .SetupSequence(x => x.Securities_ListAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Security("initial") })
            .ThrowsAsync(new HttpRequestException("load failed"))
            .ReturnsAsync(Array.Empty<SecurityDto>());
        SetupSecurityCategoriesSuccess(apiMock);
        var vm = new SecuritiesListViewModel(ViewModelTestServices.Create(apiMock.Object));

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
