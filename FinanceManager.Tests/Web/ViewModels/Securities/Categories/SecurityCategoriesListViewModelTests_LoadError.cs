using FinanceManager.Shared;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.ViewModels.Securities.Categories;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web.ViewModels.Securities.Categories;

/// <summary>
/// Covers propagation of security-category-list load failures into the generic list error state.
/// </summary>
public sealed class SecurityCategoriesListViewModelTests_LoadError
{
    /// <summary>
    /// A failed category query is surfaced as a reachable load-error state instead of a silent empty list.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ApiFailure_SetsLoadErrorState()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .Setup(x => x.SecurityCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("load failed"));
        var vm = new SecurityCategoriesListViewModel(ViewModelTestServices.Create(apiMock.Object));

        await vm.InitializeAsync();

        Assert.True(vm.HasLoadError);
        Assert.Equal("Err_TestLoad", vm.LastErrorCode);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }
    /// <summary>
    /// An empty but successful category result is valid and must not be confused with a load failure.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_EmptySuccess_DoesNotSetLoadError()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.SecurityCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SecurityCategoryDto>());
        var vm = new SecurityCategoriesListViewModel(ViewModelTestServices.Create(apiMock.Object));

        await vm.InitializeAsync();

        Assert.False(vm.HasLoadError);
        Assert.False(vm.HasLoadMoreError);
        Assert.Null(vm.LastError);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }

    /// <summary>
    /// A successful empty reload removes previously loaded categories and clears a previous error state completely.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_EmptyReloadAfterContentAndFailure_ClearsItemsAndErrorState()
    {
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .SetupSequence(x => x.SecurityCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SecurityCategoryDto { Id = Guid.NewGuid(), Name = "initial" } })
            .ThrowsAsync(new HttpRequestException("load failed"))
            .ReturnsAsync(Array.Empty<SecurityCategoryDto>());
        var vm = new SecurityCategoriesListViewModel(ViewModelTestServices.Create(apiMock.Object));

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
