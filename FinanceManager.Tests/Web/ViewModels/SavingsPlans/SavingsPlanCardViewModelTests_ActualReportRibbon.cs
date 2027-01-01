using System.Globalization;
using System.Resources;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.SavingsPlans;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web.ViewModels.SavingsPlans;

/// <summary>
/// Covers the ribbon representation of the savings-plan actual-balance report for states in which
/// the action cannot run yet, especially a newly opened plan that has not been saved.
/// </summary>
public sealed class SavingsPlanCardViewModelTests_ActualReportRibbon
{
    private const string NotSavedTooltipKey = "ActualReport_Disabled_NotSaved";

    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(CultureInfo culture) => this;
    }

    private sealed class DummyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(CultureInfo culture) => this;
    }

    private static (SavingsPlanCardViewModel Vm, Mock<IApiClient> ApiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        return (new SavingsPlanCardViewModel(services.BuildServiceProvider()), apiMock);
    }

    private static UiRibbonAction FindActualReportAction(SavingsPlanCardViewModel vm)
        => vm.GetRibbonRegisters(new DummyLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .Single(a => a.Id == "ActualReport");

    /// <summary>
    /// The actual-balance report remains visible on a new savings plan, but its disabled state
    /// explains that the plan must be saved before the action becomes available.
    /// </summary>
    [Fact]
    public async Task RibbonActualReport_ShouldExplainDisabledState_WhenPlanIsNotSavedYet()
    {
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.SavingsPlanCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SavingsPlanCategoryDto>());
        await vm.LoadAsync(Guid.Empty);

        var action = FindActualReportAction(vm);

        Assert.False(action.Hidden);
        Assert.True(action.Disabled);
        Assert.Equal(NotSavedTooltipKey, action.Tooltip);
    }

    /// <summary>
    /// The not-saved explanation exists as a real localized resource in German, English and the
    /// neutral fallback rather than as a hardcoded ribbon tooltip.
    /// </summary>
    /// <param name="culture">Culture for which the resource is resolved; empty means neutral/invariant.</param>
    /// <param name="expectedFragment">Culture-specific fragment that must be present.</param>
    [Theory]
    [InlineData("de", "Speichern")]
    [InlineData("en", "saving")]
    [InlineData("", "saving")]
    public void ActualReportNotSavedResource_ShouldExist_WhenResolvingSupportedCulture(string culture, string expectedFragment)
    {
        var resourceManager = new ResourceManager(typeof(FinanceManager.Web.Pages));
        var cultureInfo = string.IsNullOrEmpty(culture) ? CultureInfo.InvariantCulture : new CultureInfo(culture);

        var value = resourceManager.GetString(NotSavedTooltipKey, cultureInfo);

        Assert.False(string.IsNullOrWhiteSpace(value));
        Assert.NotEqual(NotSavedTooltipKey, value);
        Assert.Contains(expectedFragment, value, StringComparison.OrdinalIgnoreCase);
    }
}
