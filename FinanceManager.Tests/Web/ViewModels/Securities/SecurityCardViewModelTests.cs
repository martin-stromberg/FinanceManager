using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.Securities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.Securities;

/// <summary>
/// Tests for the security detail card's <c>SecurityCardViewModel</c> ribbon wiring, covering the removal of
/// the legacy import-prices action and the navigation action that opens the security's price history.
/// </summary>
public sealed class SecurityCardViewModelTests
{
    /// <summary>
    /// Verifies that the security card no longer exposes the import action in the linked ribbon tab.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_ShouldNotExposeImportPricesAction()
    {
        var vm = CreateVm(out _);
        await vm.LoadAsync(Guid.Empty);

        var actions = GetActions(vm);
        Assert.DoesNotContain(actions, x => x.Action == "ImportPrices");
    }

    /// <summary>
    /// Verifies that prices navigation remains available and enabled for persisted securities.
    /// </summary>
    [Fact]
    public async Task PricesAction_ShouldRaiseOpenPricesNavigation_WhenIdIsValid()
    {
        var vm = CreateVm(out var apiMock);
        var securityId = Guid.NewGuid();
        apiMock.Setup(x => x.Securities_GetAsync(securityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityDto
            {
                Id = securityId,
                Name = "ETF",
                Identifier = "ISIN123",
                CurrencyCode = "EUR",
                IsActive = true
            });
        apiMock.Setup(x => x.SecurityCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SecurityCategoryDto>());

        BaseViewModel.UiActionEventArgs? raisedAction = null;
        vm.UiActionRequested += (_, e) => raisedAction = e;

        await vm.LoadAsync(securityId);
        var action = GetAction(vm, "Prices");
        await action.Callback!();

        Assert.NotNull(raisedAction);
        Assert.Equal("OpenPrices", raisedAction!.Action);
        Assert.Equal($"list/securities/prices/{securityId}", raisedAction.Payload);
    }

    /// <summary>
    /// Verifies that the category action is the first item of the linked-information group and
    /// renders as a small action carrying the category label.
    /// </summary>
    [Fact]
    public async Task Category_ExistsAtFirstPositionInLinkedGroup()
    {
        var vm = CreateVm(out var apiMock);
        var securityId = Guid.NewGuid();
        SetupSecurityWithCategory(apiMock, securityId, Guid.NewGuid());

        await vm.LoadAsync(securityId);

        var linkedItems = GetLinkedActions(vm);
        Assert.Equal("Category", linkedItems[0].Action);
        Assert.Equal(UiRibbonItemSize.Small, linkedItems[0].Size);
        Assert.Equal("Ribbon_Category", linkedItems[0].Label);
    }

    /// <summary>
    /// Verifies that the category action is disabled when the loaded security has no category assigned.
    /// </summary>
    [Fact]
    public async Task Category_Disabled_WhenNoCategoryAssigned()
    {
        var vm = CreateVm(out var apiMock);
        var securityId = Guid.NewGuid();
        SetupSecurityWithCategory(apiMock, securityId, null);

        await vm.LoadAsync(securityId);

        var action = GetAction(vm, "Category");
        Assert.True(action.Disabled);
    }

    /// <summary>
    /// Verifies that the category action stays disabled for a new, unsaved security even when a
    /// category was already preselected in the form.
    /// </summary>
    [Fact]
    public async Task Category_Disabled_WhenNewUnsavedSecurity()
    {
        var vm = CreateVm(out var apiMock);
        apiMock.Setup(x => x.SecurityCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SecurityCategoryDto>());

        await vm.LoadAsync(Guid.Empty);

        var categoryField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Security_Category");
        vm.ValidateLookupField(categoryField, new BaseViewModel.LookupItem(Guid.NewGuid(), "Vorauswahl"));

        var action = GetAction(vm, "Category");
        Assert.True(action.Disabled);
    }

    /// <summary>
    /// Verifies that invoking the category action's callback outside the disabled-state guard
    /// (e.g. a stale ribbon snapshot) does not raise <c>OpenCategory</c> when no category is set.
    /// </summary>
    [Fact]
    public async Task Category_Callback_DoesNotRaiseOpenCategory_WhenNoCategoryAssigned()
    {
        var vm = CreateVm(out var apiMock);
        var securityId = Guid.NewGuid();
        SetupSecurityWithCategory(apiMock, securityId, null);

        BaseViewModel.UiActionEventArgs? raisedAction = null;
        vm.UiActionRequested += (_, e) => raisedAction = e;

        await vm.LoadAsync(securityId);
        var action = GetAction(vm, "Category");
        Assert.True(action.Disabled);
        await action.Callback!();

        Assert.Null(raisedAction);
    }

    /// <summary>
    /// Verifies that the category action raises the generic <c>OpenCategory</c> UI action with the
    /// persisted category's card route as payload.
    /// </summary>
    [Fact]
    public async Task Category_RaisesOpenCategory_WithPersistedId()
    {
        var vm = CreateVm(out var apiMock);
        var securityId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        SetupSecurityWithCategory(apiMock, securityId, categoryId);

        BaseViewModel.UiActionEventArgs? raisedAction = null;
        vm.UiActionRequested += (_, e) => raisedAction = e;

        await vm.LoadAsync(securityId);
        var action = GetAction(vm, "Category");
        Assert.False(action.Disabled);
        await action.Callback!();

        Assert.NotNull(raisedAction);
        Assert.Equal("OpenCategory", raisedAction!.Action);
        Assert.Equal($"card/securities/categories/{categoryId}", raisedAction.Payload);
    }

    /// <summary>
    /// Verifies that an unsaved category selection made in the card's lookup field wins over the
    /// persisted value: the action navigates to the newly selected category's card.
    /// </summary>
    [Fact]
    public async Task Category_RaisesOpenCategory_WithUnsavedPendingId()
    {
        var vm = CreateVm(out var apiMock);
        var securityId = Guid.NewGuid();
        var persistedCategoryId = Guid.NewGuid();
        var pendingCategoryId = Guid.NewGuid();
        SetupSecurityWithCategory(apiMock, securityId, persistedCategoryId);

        BaseViewModel.UiActionEventArgs? raisedAction = null;
        vm.UiActionRequested += (_, e) => raisedAction = e;

        await vm.LoadAsync(securityId);
        var categoryField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Security_Category");
        vm.ValidateLookupField(categoryField, new BaseViewModel.LookupItem(pendingCategoryId, "Neue Kategorie"));

        var action = GetAction(vm, "Category");
        Assert.False(action.Disabled);
        await action.Callback!();

        Assert.NotNull(raisedAction);
        Assert.Equal("OpenCategory", raisedAction!.Action);
        Assert.Equal($"card/securities/categories/{pendingCategoryId}", raisedAction.Payload);
    }

    private static void SetupSecurityWithCategory(Mock<IApiClient> apiMock, Guid securityId, Guid? categoryId)
    {
        apiMock.Setup(x => x.Securities_GetAsync(securityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SecurityDto
            {
                Id = securityId,
                Name = "ETF",
                Identifier = "ISIN123",
                CurrencyCode = "EUR",
                IsActive = true,
                CategoryId = categoryId
            });
        apiMock.Setup(x => x.SecurityCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SecurityCategoryDto>());
    }

    private static SecurityCardViewModel CreateVm(out Mock<IApiClient> apiMock)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PassthroughLocalizer<FinanceManager.Web.Pages>());
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(PassthroughLocalizer<>));
        return new SecurityCardViewModel(services.BuildServiceProvider());
    }

    private static IReadOnlyList<UiRibbonAction> GetActions(SecurityCardViewModel vm)
        => vm.GetRibbon(new PassthroughLocalizer())!
            .SelectMany(x => x.Tabs ?? new List<UiRibbonTab>())
            .SelectMany(x => x.Items ?? new List<UiRibbonAction>())
            .ToList();

    private static UiRibbonAction GetAction(SecurityCardViewModel vm, string actionId)
        => GetActions(vm).Single(x => x.Action == actionId);

    private static IReadOnlyList<UiRibbonAction> GetLinkedActions(SecurityCardViewModel vm)
        => vm.GetRibbon(new PassthroughLocalizer())!
            .SelectMany(x => x.Tabs ?? new List<UiRibbonTab>())
            .Single(t => t.Title == "Ribbon_Group_Linked")
            .Items;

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
}
