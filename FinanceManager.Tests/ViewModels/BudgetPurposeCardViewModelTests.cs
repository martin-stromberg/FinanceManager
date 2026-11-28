using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Budget;
using FinanceManager.Web.ViewModels.Budget;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Unit tests for the <c>Category</c> ribbon action of <see cref="BudgetPurposeCardViewModel"/>.
/// Covers the regression fix where the action raised the wrong UI action (<c>"Back"</c> instead of
/// <c>"OpenCategory"</c>), the disabled-state constellations, and that an unsaved category selection
/// in the card's lookup field wins over the persisted value.
/// </summary>
public sealed class BudgetPurposeCardViewModelTests
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private sealed class PassthroughLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
    }

    private sealed class PassthroughLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private static (BudgetPurposeCardViewModel vm, Mock<IApiClient> apiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(PassthroughLocalizer<>));
        services.AddLogging();
        return (new BudgetPurposeCardViewModel(services.BuildServiceProvider()), apiMock);
    }

    private static async Task<BudgetPurposeCardViewModel> CreateLoadedVmAsync(Guid purposeId, Guid? budgetCategoryId)
    {
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.Budgets_GetPurposeAsync(purposeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BudgetPurposeDto(purposeId, Guid.NewGuid(), "Sparziel", null, BudgetSourceType.ContactGroup, Guid.NewGuid(), budgetCategoryId));
        await vm.LoadAsync(purposeId);
        return vm;
    }

    private static UiRibbonAction FindLinkedAction(BudgetPurposeCardViewModel vm, string id)
    {
        var registers = vm.GetRibbonRegisters(new PassthroughLocalizer());
        return registers!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .Single(a => a.Id == id);
    }

    private static List<BaseViewModel.UiActionEventArgs> CaptureUiActions(BudgetPurposeCardViewModel vm)
    {
        var events = new List<BaseViewModel.UiActionEventArgs>();
        vm.UiActionRequested += (_, e) =>
        {
            if (e != null)
            {
                events.Add(e);
            }
        };
        return events;
    }

    /// <summary>
    /// Regression test: clicking the category action raises <c>"OpenCategory"</c> (not the faulty
    /// <c>"Back"</c> action used before) with the persisted budget category's card route as payload.
    /// </summary>
    [Fact]
    public async Task Category_RaisesOpenCategory_ForBudgetPurpose()
    {
        var purposeId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var vm = await CreateLoadedVmAsync(purposeId, categoryId);
        var events = CaptureUiActions(vm);

        var action = FindLinkedAction(vm, "Category");
        Assert.False(action.Disabled);
        await action.Callback!();

        var evt = Assert.Single(events);
        Assert.Equal("OpenCategory", evt.Action);
        Assert.Equal($"card/budget/categories/{categoryId}", evt.Payload);
    }

    /// <summary>
    /// The category action is disabled for a new, unsaved budget purpose — even when a category has
    /// already been preselected in the form's lookup field.
    /// </summary>
    [Fact]
    public async Task Category_Disabled_WhenNewUnsavedPurpose()
    {
        var (vm, _) = CreateVm();
        await vm.LoadAsync(Guid.Empty);

        var categoryField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_BudgetPurpose_BudgetCategoryId");
        vm.ValidateLookupField(categoryField, new BaseViewModel.LookupItem(Guid.NewGuid(), "Kategorie"));

        var action = FindLinkedAction(vm, "Category");
        Assert.True(action.Disabled);
    }

    /// <summary>
    /// The category action is disabled when the loaded budget purpose has no budget category assigned.
    /// </summary>
    [Fact]
    public async Task Category_Disabled_WhenNoCategoryAssigned()
    {
        var vm = await CreateLoadedVmAsync(Guid.NewGuid(), null);

        var action = FindLinkedAction(vm, "Category");
        Assert.True(action.Disabled);
    }

    /// <summary>
    /// An unsaved category selection in the card's lookup field wins over the persisted value: the
    /// action navigates to the newly selected budget category's card.
    /// </summary>
    [Fact]
    public async Task Category_RaisesOpenCategory_WithUnsavedPendingId()
    {
        var persistedCategoryId = Guid.NewGuid();
        var pendingCategoryId = Guid.NewGuid();
        var vm = await CreateLoadedVmAsync(Guid.NewGuid(), persistedCategoryId);

        var categoryField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_BudgetPurpose_BudgetCategoryId");
        vm.ValidateLookupField(categoryField, new BaseViewModel.LookupItem(pendingCategoryId, "Neue Kategorie"));

        var events = CaptureUiActions(vm);
        var action = FindLinkedAction(vm, "Category");
        Assert.False(action.Disabled);
        await action.Callback!();

        var evt = Assert.Single(events);
        Assert.Equal("OpenCategory", evt.Action);
        Assert.Equal($"card/budget/categories/{pendingCategoryId}", evt.Payload);
    }
}
