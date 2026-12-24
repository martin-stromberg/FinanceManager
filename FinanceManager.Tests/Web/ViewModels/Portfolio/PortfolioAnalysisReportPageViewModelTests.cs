using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Portfolio;
using FinanceManager.Web.ViewModels.Portfolio;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.Portfolio;

/// <summary>
/// Tests for <see cref="PortfolioAnalysisReportPageViewModel"/> covering loading, edit mode,
/// saving configuration and refreshing the report.
/// </summary>
public sealed class PortfolioAnalysisReportPageViewModelTests
{
    private static PortfolioAnalysisReportDto CreateReport(decimal marketValue)
        => new(
            new PortfolioStructureDto(marketValue, 0m, marketValue, [], [], [], [], [], []),
            new PortfolioPerformanceDto(null, null, [], []),
            new PortfolioCashflowDto(0m, 0m, 0m, 0m, 0m, 0m),
            new PortfolioRiskDto(null, null, null, null, null),
            new PortfolioDepotDevelopmentDto([]),
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(5),
            new PortfolioDataQualityDto([], []));

    private static PortfolioKpiConfigurationDto CreateConfig()
        => new(
            [PortfolioTileId.Structure],
            [PortfolioTileId.Structure],
            DateTime.UtcNow);

    private static PortfolioAnalysisReportPageViewModel CreateVm(out Mock<IApiClient> apiMock)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(PassthroughLocalizer<>));
        return new PortfolioAnalysisReportPageViewModel(services.BuildServiceProvider());
    }

    /// <summary>
    /// Verifies that loading the report fetches both the analysis report and the KPI tile configuration from
    /// the API and populates the view model's data.
    /// </summary>
    [Fact]
    public async Task LoadReport_ViewModel_CallsServiceAndSetsData()
    {
        var vm = CreateVm(out var apiMock);
        apiMock.Setup(a => a.Portfolio_GetAnalysisReportAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(1234m));
        apiMock.Setup(a => a.Portfolio_GetKpiConfigurationAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateConfig());

        await vm.LoadReportAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(vm.PortfolioReportData);
        Assert.Equal(1234m, vm.PortfolioReportData!.Structure.TotalMarketValue);
        Assert.NotNull(vm.CurrentConfiguration);
        apiMock.Verify(a => a.Portfolio_GetAnalysisReportAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that saving a KPI configuration while in edit mode persists it via the API and exits edit
    /// mode afterward.
    /// </summary>
    [Fact]
    public async Task EditMode_SaveConfiguration_PersistsAndInvalidatesCache()
    {
        var vm = CreateVm(out var apiMock);
        apiMock.Setup(a => a.Portfolio_GetKpiConfigurationAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateConfig());
        apiMock.Setup(a => a.Portfolio_SaveKpiConfigurationAsync(It.IsAny<PortfolioKpiConfigurationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateConfig());
        apiMock.Setup(a => a.Portfolio_GetAnalysisReportAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(500m));

        await vm.EnterEditModeAsync(TestContext.Current.CancellationToken);
        Assert.True(vm.IsEditMode);

        var request = new PortfolioKpiConfigurationRequest
        {
            ActiveTileIds = [PortfolioTileId.Structure],
            TileOrder = [PortfolioTileId.Structure]
        };
        await vm.SaveConfigurationAsync(request, TestContext.Current.CancellationToken);

        Assert.False(vm.IsEditMode);
        apiMock.Verify(a => a.Portfolio_SaveKpiConfigurationAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that entering edit mode seeds the editable <c>EditOrder</c>/<c>EditActive</c> working state
    /// from the currently loaded KPI configuration, so the edit UI starts from the user's saved tile
    /// selection rather than an empty state.
    /// </summary>
    [Fact]
    public async Task EnterEditMode_ViewModel_PopulatesEditOrderAndActiveFromConfiguration()
    {
        var vm = CreateVm(out var apiMock);
        apiMock.Setup(a => a.Portfolio_GetKpiConfigurationAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateConfig());

        await vm.EnterEditModeAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new[] { PortfolioTileId.Structure }, vm.EditOrder);
        Assert.Contains(PortfolioTileId.Structure, vm.EditActive);
    }

    /// <summary>
    /// Verifies that toggling a tile off in edit mode and saving sends a request with that tile removed from
    /// <c>ActiveTileIds</c> (while it remains in <c>TileOrder</c>), and that the edit working state is cleared
    /// and edit mode exited afterward.
    /// </summary>
    [Fact]
    public async Task SaveEditConfiguration_ViewModel_PersistsEditStateAndExitsEditMode()
    {
        var vm = CreateVm(out var apiMock);
        apiMock.Setup(a => a.Portfolio_GetKpiConfigurationAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateConfig());
        apiMock.Setup(a => a.Portfolio_SaveKpiConfigurationAsync(It.IsAny<PortfolioKpiConfigurationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateConfig());
        apiMock.Setup(a => a.Portfolio_GetAnalysisReportAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(500m));

        await vm.EnterEditModeAsync(TestContext.Current.CancellationToken);
        vm.ToggleTileActive(PortfolioTileId.Structure, false);

        await vm.SaveEditConfigurationAsync(TestContext.Current.CancellationToken);

        Assert.False(vm.IsEditMode);
        Assert.Empty(vm.EditOrder);
        Assert.Empty(vm.EditActive);
        apiMock.Verify(a => a.Portfolio_SaveKpiConfigurationAsync(
            It.Is<PortfolioKpiConfigurationRequest>(r => r.ActiveTileIds.Count == 0 && r.TileOrder.Count == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies that the "SaveEdit" ribbon action is absent in normal view mode and only appears once edit
    /// mode has been entered, so the save button can't be triggered outside of an active edit.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_ViewModel_ExposesSaveActionOnlyInEditMode()
    {
        var vm = CreateVm(out var apiMock);
        apiMock.Setup(a => a.Portfolio_GetKpiConfigurationAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateConfig());

        var actionsBeforeEdit = GetActions(vm);
        Assert.DoesNotContain(actionsBeforeEdit, a => a.Action == "SaveEdit");

        await vm.EnterEditModeAsync(TestContext.Current.CancellationToken);

        var actionsInEdit = GetActions(vm);
        Assert.Contains(actionsInEdit, a => a.Action == "SaveEdit");
    }

    private static IReadOnlyList<FinanceManager.Web.ViewModels.Common.UiRibbonAction> GetActions(PortfolioAnalysisReportPageViewModel vm)
        => vm.GetRibbon(new PassthroughLocalizer<FinanceManager.Web.Pages>())!
            .SelectMany(x => x.Tabs ?? new List<FinanceManager.Web.ViewModels.Common.UiRibbonTab>())
            .SelectMany(x => x.Items ?? new List<FinanceManager.Web.ViewModels.Common.UiRibbonAction>())
            .ToList();

    /// <summary>
    /// Verifies that refreshing the report invalidates the server-side cache first and then reloads the
    /// report, so a refresh always reflects the latest underlying data rather than a stale cached report.
    /// </summary>
    [Fact]
    public async Task Refresh_ViewModel_ClearsAndReloadsReport()
    {
        var vm = CreateVm(out var apiMock);
        apiMock.Setup(a => a.Portfolio_ResetCacheAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        apiMock.Setup(a => a.Portfolio_GetAnalysisReportAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(777m));

        await vm.RefreshReportAsync(TestContext.Current.CancellationToken);

        apiMock.Verify(a => a.Portfolio_ResetCacheAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(777m, vm.PortfolioReportData!.Structure.TotalMarketValue);
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private sealed class PassthroughLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
    }
}
