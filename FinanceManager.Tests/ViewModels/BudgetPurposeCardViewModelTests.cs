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
/// Unit tests for the <c>Category</c> and <c>Reset</c> ribbon actions of <see cref="BudgetPurposeCardViewModel"/>.
/// Covers the regression fix where the category action raised the wrong UI action (<c>"Back"</c> instead of
/// <c>"OpenCategory"</c>), the disabled-state constellations, that an unsaved category selection in the card's
/// lookup field wins over the persisted value, and that the "Zurücksetzen" action sits directly behind Save
/// in the manage group, is disabled without pending changes and rebuilds the card record from the loaded
/// <see cref="BudgetPurposeDto"/> without re-fetching the entity.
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
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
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
        SetupLoad(apiMock, purposeId, new BudgetPurposeDto(purposeId, Guid.NewGuid(), "Sparziel", null, BudgetSourceType.ContactGroup, Guid.NewGuid(), budgetCategoryId));
        await vm.LoadAsync(purposeId);
        return vm;
    }

    private static BudgetPurposeDto NewPurpose(Guid id)
        => new(id, Guid.NewGuid(), "Purpose A", "desc", BudgetSourceType.ContactGroup, Guid.NewGuid(), null);

    private static void SetupLoad(Mock<IApiClient> apiMock, Guid purposeId, BudgetPurposeDto dto)
    {
        apiMock.Setup(a => a.Budgets_GetPurposeAsync(purposeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);
        apiMock.Setup(a => a.Budgets_ListRulesByPurposeAsync(purposeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BudgetRuleDto>());
        apiMock.Setup(a => a.ContactCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ContactCategoryDto>());
        apiMock.Setup(a => a.Budgets_ListCategoriesAsync(It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BudgetCategoryOverviewDto>());
    }

    private static UiRibbonTab FindTab(BudgetPurposeCardViewModel vm, string title)
        => vm.GetRibbonRegisters(new PassthroughLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .Single(t => t.Title == title);

    private static UiRibbonAction FindAction(BudgetPurposeCardViewModel vm, string actionId)
        => vm.GetRibbonRegisters(new PassthroughLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items)
            .Single(a => a.Id == actionId);

    private static UiRibbonAction FindLinkedAction(BudgetPurposeCardViewModel vm, string id) => FindAction(vm, id);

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

    /// <summary>
    /// The "Zurücksetzen" action must sit in the manage group directly behind Save as a small
    /// item with the undo icon, no mobile shortcut and a disabled state while no pending
    /// changes exist.
    /// </summary>
    [Fact]
    public async Task Ribbon_ContainsReset_AfterSave_InManageGroup()
    {
        var (vm, apiMock) = CreateVm();
        var purposeId = Guid.NewGuid();
        SetupLoad(apiMock, purposeId, NewPurpose(purposeId));
        await vm.LoadAsync(purposeId);

        var manage = FindTab(vm, "Ribbon_Group_Manage");
        var ids = manage.Items.Select(i => i.Id).ToList();
        var saveIndex = ids.IndexOf("Save");
        Assert.True(saveIndex >= 0);
        Assert.Equal(saveIndex + 1, ids.IndexOf("Reset"));

        var reset = manage.Items[saveIndex + 1];
        Assert.Equal(UiRibbonItemSize.Small, reset.Size);
        Assert.Contains("#undo", reset.IconSvg);
        Assert.Equal("Ribbon_Reset", reset.Label);
        Assert.False(reset.MobileShortcut);
        Assert.True(reset.Disabled);
    }

    /// <summary>
    /// Reset discards the pending name edit and rebuilds the card record from the loaded
    /// purpose dto without re-fetching the entity.
    /// </summary>
    [Fact]
    public async Task Reset_DiscardsPendingChanges()
    {
        var (vm, apiMock) = CreateVm();
        var purposeId = Guid.NewGuid();
        SetupLoad(apiMock, purposeId, NewPurpose(purposeId));
        await vm.LoadAsync(purposeId);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_BudgetPurpose_Name");
        vm.ValidateFieldValue(nameField, "Changed");
        Assert.True(vm.HasPendingChanges);

        var reset = FindAction(vm, "Reset");
        Assert.False(reset.Disabled);
        await reset.Callback!();

        Assert.False(vm.HasPendingChanges);
        Assert.Equal("Purpose A", vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_BudgetPurpose_Name").Text);
        apiMock.Verify(a => a.Budgets_GetPurposeAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Changing the source type clears the source-id field and switches its lookup type in the
    /// pending record; Reset must rebuild the card so the persisted source type's lookup
    /// configuration is restored.
    /// </summary>
    [Fact]
    public async Task Reset_RestoresSourceFieldConsistency()
    {
        var (vm, apiMock) = CreateVm();
        var purposeId = Guid.NewGuid();
        SetupLoad(apiMock, purposeId, NewPurpose(purposeId));
        await vm.LoadAsync(purposeId);

        var sourceTypeField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_BudgetPurpose_SourceType");
        vm.ValidateLookupField(sourceTypeField, new BaseViewModel.LookupItem(Guid.NewGuid(), nameof(BudgetSourceType.Contact)));

        var sourceIdField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_BudgetPurpose_SourceId");
        Assert.Equal("Contact", sourceIdField.LookupType);

        await FindAction(vm, "Reset").Callback!();

        var restored = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_BudgetPurpose_SourceId");
        Assert.Equal("ContactCategory", restored.LookupType);
        Assert.False(vm.HasPendingChanges);
    }

    /// <summary>
    /// In new-create mode Reset restores the initial dto including the InitPrefill name without
    /// any create/fetch API calls for the entity itself.
    /// </summary>
    [Fact]
    public async Task Reset_NewMode_RestoresPrefill()
    {
        var (vm, apiMock) = CreateVm();
        apiMock.Setup(a => a.ContactCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ContactCategoryDto>());
        apiMock.Setup(a => a.Budgets_ListCategoriesAsync(It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BudgetCategoryOverviewDto>());
        vm.SetInitValue("PrePurpose");
        await vm.LoadAsync(Guid.Empty);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_BudgetPurpose_Name");
        Assert.Equal("PrePurpose", nameField.Text);
        vm.ValidateFieldValue(nameField, "Other");
        Assert.True(vm.HasPendingChanges);

        await FindAction(vm, "Reset").Callback!();

        Assert.False(vm.HasPendingChanges);
        Assert.Equal("PrePurpose", vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_BudgetPurpose_Name").Text);
        apiMock.Verify(a => a.Budgets_GetPurposeAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.Budgets_CreatePurposeAsync(It.IsAny<BudgetPurposeCreateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Invoking the Reset callback while no purpose is loaded must not throw and must leave
    /// the card state untouched.
    /// </summary>
    [Fact]
    public async Task Reset_NullBaseline_DoesNotThrow()
    {
        var (vm, _) = CreateVm();

        await FindAction(vm, "Reset").Callback!();

        Assert.False(vm.HasPendingChanges);
    }
}
