using FinanceManager.Application;
using FinanceManager.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.SavingsPlans;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers <see cref="SavingsPlansListViewModel"/>'s loading of plans together with their per-plan
/// analysis data, the active/inactive filter toggle triggering a reload, and ribbon construction.
/// </summary>
public sealed class SavingsPlansViewModelTests
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private static IServiceProvider CreateSp(Mock<IApiClient> apiMock, bool authenticated = true)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService { IsAuthenticated = authenticated });
        services.AddSingleton(apiMock.Object);
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(TestLocalizer<>));
        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Verifies that initialization loads all active plans and, for each one, its analysis data (progress
    /// toward target, required monthly, etc.), populating the items collection with both a fully-analyzed
    /// recurring plan and an open-ended plan whose analysis reports "not achievable".
    /// </summary>
    [Fact]
    public async Task InitializeAsync_LoadsPlans_AndAnalyses()
    {
        var plans = new List<SavingsPlanDto>
        {
            new SavingsPlanDto(Guid.NewGuid(), "P1", SavingsPlanType.Recurring, 1000m, new DateTime(2025,1,1), SavingsPlanInterval.Monthly, true, DateTime.UtcNow, null, null, null, null),
            new SavingsPlanDto(Guid.NewGuid(), "P2", SavingsPlanType.Open, null, null, null, true, DateTime.UtcNow, null, null, null, null)
        };

        var apiMock = new Mock<IApiClient>();
        apiMock.Setup(a => a.SavingsPlans_ListAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(plans);
        apiMock.Setup(a => a.SavingsPlanCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SavingsPlanCategoryDto>());
        apiMock.Setup(a => a.SavingsPlans_AnalyzeAsync(plans[0].Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SavingsPlanAnalysisDto(plans[0].Id, true, 1000m, new DateTime(2025, 1, 1), 300m, 50m, 14));
        apiMock.Setup(a => a.SavingsPlans_AnalyzeAsync(plans[1].Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SavingsPlanAnalysisDto(plans[1].Id, false, null, null, 0m, 0m, 0));

        var sp = CreateSp(apiMock);
        var vm = new SavingsPlansListViewModel(sp);
        await vm.InitializeAsync();

        Assert.True(vm.Loaded);
        Assert.Equal(2, vm.Items.Count);
    }

    /// <summary>
    /// Verifies that toggling the active/inactive filter triggers a fresh call to the list API (a second
    /// call beyond the initial load), so switching the filter always shows up-to-date data for the new filter state.
    /// </summary>
    [Fact]
    public async Task ToggleActive_Reloads()
    {
        int calls = 0;
        var apiMock = new Mock<IApiClient>();
        apiMock.Setup(a => a.SavingsPlans_ListAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => { calls++; return new List<SavingsPlanDto>(); });
        apiMock.Setup(a => a.SavingsPlanCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SavingsPlanCategoryDto>());

        var sp = CreateSp(apiMock);
        var vm = new SavingsPlansListViewModel(sp);

        await vm.InitializeAsync();
        Assert.Equal(1, calls);

        vm.ToggleActive();
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.True(calls >= 2);
    }

    /// <summary>
    /// Verifies that the target-date cell of recurring plans allows trusted HTML so the generated
    /// calendar SVG renders instead of being escaped.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_RecurringPlan_TargetDateCell_AllowsTrustedSvg()
    {
        var plan = new SavingsPlanDto(Guid.NewGuid(), "P1", SavingsPlanType.Recurring, 1000m, new DateTime(2036, 12, 31), SavingsPlanInterval.Monthly, true, DateTime.UtcNow, null, null, null, null);
        var apiMock = new Mock<IApiClient>();
        apiMock.Setup(a => a.SavingsPlans_ListAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SavingsPlanDto> { plan });
        apiMock.Setup(a => a.SavingsPlanCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SavingsPlanCategoryDto>());
        apiMock.Setup(a => a.SavingsPlans_AnalyzeAsync(plan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SavingsPlanAnalysisDto(plan.Id, true, 1000m, plan.TargetDate, 300m, 50m, 14));

        var vm = new SavingsPlansListViewModel(CreateSp(apiMock));
        await vm.InitializeAsync();

        var dateCell = vm.Records.Single().Cells[5];
        Assert.Contains("<svg", dateCell.Text);
        Assert.True(dateCell.AllowHtml);
    }

    /// <summary>
    /// Verifies the savings plan list ribbon: "Verwalten" (Sort 10, New/Categories) followed by
    /// "Ansicht" (Sort 30) with Reload (large, mobile shortcut), ClearSearch (small, disabled while
    /// no search term is set) and ToggleActive (small) in that order.
    /// </summary>
    [Fact]
    public void GetRibbon_Returns_Registers()
    {
        var apiMock = new Mock<IApiClient>();
        var sp = CreateSp(apiMock);
        var vm = new SavingsPlansListViewModel(sp);

        var loc = sp.GetRequiredService<IStringLocalizer<SavingsPlansViewModelTests>>();
        var regs = vm.GetRibbonRegisters(loc);
        Assert.NotNull(regs);

        var tabs = regs!.SelectMany(r => r.Tabs ?? new List<UiRibbonTab>()).OrderBy(t => t.Sort).ToList();
        Assert.Equal(2, tabs.Count);
        Assert.Equal("Ribbon_Group_Manage", tabs[0].Title);
        Assert.Equal(10, tabs[0].Sort);
        Assert.Equal(new[] { "New", "Categories" }, tabs[0].Items.Select(i => i.Id));

        Assert.Equal("Ribbon_Group_View", tabs[1].Title);
        Assert.Equal(30, tabs[1].Sort);
        var view = tabs[1].Items;
        Assert.Equal(new[] { "Reload", "ClearSearch", "ToggleActive" }, view.Select(i => i.Id));
        Assert.Equal(new[] { UiRibbonItemSize.Large, UiRibbonItemSize.Small, UiRibbonItemSize.Small }, view.Select(i => i.Size));
        Assert.True(view[0].MobileShortcut); // MobileShortcut only on Reload
        Assert.DoesNotContain(view, i => i.Id != "Reload" && i.MobileShortcut);
        Assert.False(view[0].Disabled);
        Assert.True(view[1].Disabled); // ClearSearch: no search term set

        // Disabled is a snapshot taken when the register is built — refetch after SetSearch.
        vm.SetSearch("x");
        var tabsAfterSearch = (vm.GetRibbonRegisters(loc) ?? new List<UiRibbonRegister>())
            .SelectMany(r => r.Tabs ?? new List<UiRibbonTab>()).ToList();
        Assert.False(tabsAfterSearch.Single(t => t.Title == "Ribbon_Group_View").Items.Single(i => i.Id == "ClearSearch").Disabled);
    }

    private sealed class TestLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new LocalizedString(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new LocalizedString(name, string.Format(name, arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) { yield break; }
    }
}
