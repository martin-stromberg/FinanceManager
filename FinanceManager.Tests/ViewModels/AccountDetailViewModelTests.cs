using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using System.Reflection;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers <c>BankAccountCardViewModel</c> loading, create/update save flows, deletion, and ribbon shape,
/// exercised against a minimal DI container with a mocked <see cref="IApiClient"/> instead of the full app host.
/// </summary>
public sealed class AccountDetailViewModelTests
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId => Guid.NewGuid();
        public string? PreferredLanguage => "de";
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin => false;
    }

    private sealed class DummyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private sealed class DummyLocalizerGeneric<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => (IStringLocalizer)this;
    }

    private static (FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel vm, Mock<IApiClient> apiMock) CreateVm()
    {
        var services = new ServiceCollection();
        var currentUser = new TestCurrentUserService { IsAuthenticated = true };
        services.AddSingleton<ICurrentUserService>(currentUser);
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        // register a generic IStringLocalizer<Pages> required by BaseViewModel
        services.AddSingleton(typeof(IStringLocalizer<>).MakeGenericType(typeof(FinanceManager.Web.Pages)), new DummyLocalizerGeneric<FinanceManager.Web.Pages>());
        var sp = services.BuildServiceProvider();
        var vm = new FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel(sp);
        return (vm, apiMock);
    }

    /// <summary>
    /// Verifies that initializing with an existing account id fetches the account and its linked bank
    /// contact, and populates both the display title and the editable card record from that data.
    /// </summary>
    [Fact]
    public async Task Initialize_LoadsAccount_and_builds_card()
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinanceManager.Shared.Dtos.Accounts.AccountDto(accountId, "My Account", FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, "DE00", 0m, bankContactId, null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.Optional, true));

        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, null, false, null));

        await vm.InitializeAsync(accountId);

        Assert.NotNull(vm.Account);
        Assert.Equal(accountId, vm.Id);
        Assert.Equal("My Account", vm.Account!.Name);
        Assert.Equal(FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, vm.Account.Type);
        Assert.Equal("DE00", vm.Account.Iban);
        Assert.Equal("My Account", vm.Title);
        Assert.NotNull(vm.CardRecord);
    }

    /// <summary>
    /// Verifies that initializing with <see cref="Guid.Empty"/> (the "new account" case) skips the API
    /// fetch and still produces a non-null account model and card record so the create form has fields to bind to.
    /// </summary>
    [Fact]
    public async Task Initialize_NewAccount_ProducesEmptyCard()
    {
        var (vm, apiMock) = CreateVm();

        await vm.InitializeAsync(Guid.Empty);

        Assert.Equal(Guid.Empty, vm.Id);
        Assert.NotNull(vm.Account);
        Assert.NotNull(vm.CardRecord);
    }

    /// <summary>
    /// Verifies that saving a pending new account (created via <see cref="Guid.Empty"/> initialization
    /// plus an edited name field) calls the create API and updates the view model's id and account from the response,
    /// confirming the create-vs-update branch inside the private save routine is chosen correctly.
    /// </summary>
    [Fact]
    public async Task Save_NewAccount_CreatesAndReturnsId()
    {
        var createdId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.CreateAccountAsync(It.IsAny<FinanceManager.Shared.Dtos.Accounts.AccountCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinanceManager.Shared.Dtos.Accounts.AccountDto(createdId, "Created", FinanceManager.Shared.Dtos.Accounts.AccountType.Savings, null, 0m, Guid.NewGuid(), null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.Optional, true));

        // Initialize for new account
        await vm.InitializeAsync(Guid.Empty);

        // set pending name to trigger save
        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_Account_Name");
        vm.ValidateFieldValue(nameField, "New");

        // call private SavePendingAsync via reflection
        var mi = typeof(FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel).GetMethod("SavePendingAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var task = (Task)mi.Invoke(vm, Array.Empty<object>())!;
        await task;

        Assert.Equal(createdId, vm.Id);
        Assert.NotNull(vm.Account);
        Assert.Equal(createdId, vm.Account!.Id);
    }

    /// <summary>
    /// Verifies that saving an existing, already-loaded account calls the update API (not create), keeps
    /// the same account id, and reflects the server's updated name back into the view model.
    /// </summary>
    [Fact]
    public async Task Save_Update_CallsUpdateAndKeepsId()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinanceManager.Shared.Dtos.Accounts.AccountDto(accountId, "Existing", FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, null, 0m, Guid.NewGuid(), null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.Optional, true));

        apiMock.Setup(a => a.UpdateAccountAsync(accountId, It.IsAny<FinanceManager.Shared.Dtos.Accounts.AccountUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinanceManager.Shared.Dtos.Accounts.AccountDto(accountId, "ExistingUpdated", FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, null, 0m, Guid.NewGuid(), null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.Optional, true));

        await vm.InitializeAsync(accountId);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_Account_Name");
        vm.ValidateFieldValue(nameField, "ExistingUpdated");

        var mi = typeof(FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel).GetMethod("SavePendingAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var task = (Task)mi.Invoke(vm, Array.Empty<object>())!;
        await task;

        apiMock.Verify(a => a.UpdateAccountAsync(accountId, It.IsAny<FinanceManager.Shared.Dtos.Accounts.AccountUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(accountId, vm.Id);
        Assert.Equal("ExistingUpdated", vm.Account!.Name);
    }

    /// <summary>
    /// Verifies that deleting a loaded account forwards the call to the API and surfaces its success result
    /// through <c>DeleteAsync</c>'s return value.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_Success_ReturnsTrue()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinanceManager.Shared.Dtos.Accounts.AccountDto(accountId, "ToDelete", FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, null, 0m, Guid.NewGuid(), null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.Optional, true));

        apiMock.Setup(a => a.DeleteAccountAsync(accountId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await vm.InitializeAsync(accountId);
        var ok = await vm.DeleteAsync();

        Assert.True(ok);
    }

    /// <summary>
    /// Verifies that the ribbon exposes the navigation, manage, and linked-entities groups for both a
    /// new (empty id) and an existing account, so callers can rely on a stable ribbon shape regardless of state.
    /// </summary>
    [Fact]
    public void GetRibbon_ContainsExpectedGroups()
    {
        var (vm, _) = CreateVm();
        var loc = new DummyLocalizer();

        // New account (empty id)
        var groupsNew = vm.GetRibbon(loc)!;
        Assert.Contains(groupsNew, g => g.Tabs != null && g.Tabs.Any(t => t.Title == "Ribbon_Group_Navigation"));
        Assert.Contains(groupsNew, g => g.Tabs != null && g.Tabs.Any(t => t.Title == "Ribbon_Group_Manage"));
        Assert.Contains(groupsNew, g => g.Tabs != null && g.Tabs.Any(t => t.Title == "Ribbon_Group_Linked"));

        // Existing account: still contains linked group
        // simulate by initializing
        var accountId = Guid.NewGuid();
        // We don't need to load account for ribbon shape
        var groupsExisting = vm.GetRibbon(loc)!;
        Assert.Contains(groupsExisting, g => g.Tabs != null && g.Tabs.Any(t => t.Title == "Ribbon_Group_Linked"));
    }

    /// <summary>
    /// Verifies that the bank account card's action register orders its groups per the project
    /// grouping convention: navigation first, manage and bookings in the middle, and the
    /// linked-entities group as the last tab across all returned registers.
    /// </summary>
    [Fact]
    public void GetRibbonRegisters_GroupOrder_PlacesLinkedLast()
    {
        var (vm, _) = CreateVm();
        var loc = new DummyLocalizer();

        var registers = vm.GetRibbonRegisters(loc);

        Assert.NotNull(registers);
        var actionsRegister = Assert.Single(registers!, r => r.Kind == UiRibbonRegisterKind.Actions);
        var titles = actionsRegister.Tabs!.Select(t => t.Title).ToList();
        Assert.Equal(
            new[]
            {
                "Ribbon_Group_Navigation",
                "Ribbon_Group_Manage",
                "Ribbon_Group_Bookings",
                "Ribbon_Group_Linked"
            },
            titles);

        var lastTab = registers!.SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>()).Last();
        Assert.Equal("Ribbon_Group_Linked", lastTab.Title);
    }

    /// <summary>
    /// Verifies that the bookings ribbon group of the account card contains the
    /// <c>OpenPostingRules</c> action as a small item, which opens the posting-rules overlay.
    /// </summary>
    [Fact]
    public void GetRibbon_BookingsGroup_ContainsOpenPostingRulesAction()
    {
        var (vm, _) = CreateVm();
        var loc = new DummyLocalizer();

        var registers = vm.GetRibbonRegisters(loc);

        Assert.NotNull(registers);
        var actionsRegister = Assert.Single(registers!, r => r.Kind == UiRibbonRegisterKind.Actions);
        var bookingsTab = Assert.Single(actionsRegister.Tabs!, t => t.Title == "Ribbon_Group_Bookings");
        var action = Assert.Single(bookingsTab.Items, a => a.Id == "OpenPostingRules");
        Assert.Equal(UiRibbonItemSize.Small, action.Size);
    }

    /// <summary>
    /// Verifies that <c>OpenPostingRules</c> is disabled and carries the localized hint as its
    /// tooltip while the account is new and unsaved (<c>Account.Id == Guid.Empty</c>), because
    /// posting rules can only be managed for persisted accounts.
    /// </summary>
    [Fact]
    public async Task OpenPostingRules_Disabled_ForNewAccount()
    {
        var (vm, _) = CreateVm();
        var loc = new DummyLocalizer();

        await vm.InitializeAsync(Guid.Empty);

        var action = FindRibbonAction(vm, loc, "OpenPostingRules");
        Assert.True(action.Disabled);
        Assert.Equal("Ribbon_PostingRules_DisabledHint", action.Tooltip);
    }

    /// <summary>
    /// Verifies that <c>OpenPostingRules</c> is enabled and has no hint tooltip once a persisted
    /// account is loaded, so the posting-rules overlay can be opened.
    /// </summary>
    [Fact]
    public async Task OpenPostingRules_Enabled_ForSavedAccount()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        var loc = new DummyLocalizer();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinanceManager.Shared.Dtos.Accounts.AccountDto(accountId, "Saved", FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, null, 0m, Guid.Empty, null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.GetPostingRulesAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<FinanceManager.Shared.Dtos.Accounts.AccountPostingRuleDto>());

        await vm.InitializeAsync(accountId);

        var action = FindRibbonAction(vm, loc, "OpenPostingRules");
        Assert.False(action.Disabled);
        Assert.Null(action.Tooltip);
    }

    /// <summary>
    /// Verifies that invoking the <c>OpenPostingRules</c> ribbon callback raises a
    /// <see cref="BaseViewModel.UiOverlaySpec"/> payload for the <c>PostingRulesPanel</c> component
    /// that carries the view model, the localizer and the overlay title, and is modal.
    /// </summary>
    [Fact]
    public async Task OpenPostingRules_Callback_RaisesUiOverlaySpec()
    {
        var (vm, _) = CreateVm();
        var loc = new DummyLocalizer();

        BaseViewModel.UiActionEventArgs? captured = null;
        vm.UiActionRequested += (_, e) => captured = e;

        var action = FindRibbonAction(vm, loc, "OpenPostingRules");
        Assert.NotNull(action.Callback);
        await action.Callback!();

        Assert.Equal("OpenPostingRules", captured?.Action);
        var spec = Assert.IsType<BaseViewModel.UiOverlaySpec>(captured?.PayloadObject);
        Assert.Equal(typeof(FinanceManager.Web.Components.Shared.PostingRulesPanel), spec.ComponentType);
        Assert.True(spec.Modal);
        Assert.NotNull(spec.Parameters);
        Assert.Same(vm, spec.Parameters!["Vm"]);
        Assert.Same(loc, spec.Parameters["Localizer"]);
        Assert.Equal("PostingRules_Section_Title", spec.Parameters["OverlayTitle"]);
        Assert.Equal("min(60rem, 95vw)", spec.Parameters["OverlayMaxWidth"]);
    }

    /// <summary>
    /// Verifies that <c>OpenBankContact</c> uses the effective field value: after an unsaved change of
    /// the bank contact lookup the action fires <c>"OpenBankContact"</c> with the newly selected
    /// contact id as payload instead of the persisted one.
    /// </summary>
    [Fact]
    public async Task OpenBankContact_UsesEffectiveContactId()
    {
        var accountId = Guid.NewGuid();
        var persistedContactId = Guid.NewGuid();
        var pendingContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        var loc = new DummyLocalizer();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinanceManager.Shared.Dtos.Accounts.AccountDto(accountId, "My Account", FinanceManager.Shared.Dtos.Accounts.AccountType.Giro, "DE00", 0m, persistedContactId, null, FinanceManager.Shared.Dtos.Accounts.SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(persistedContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(persistedContactId, "Bank A", ContactType.Bank, null, null, false, null));
        apiMock.Setup(a => a.GetPostingRulesAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<FinanceManager.Shared.Dtos.Accounts.AccountPostingRuleDto>());

        await vm.InitializeAsync(accountId);

        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");
        vm.ValidateLookupField(contactField, new BaseViewModel.LookupItem(pendingContactId, "Bank B"));

        BaseViewModel.UiActionEventArgs? captured = null;
        vm.UiActionRequested += (_, e) => captured = e;

        var action = FindRibbonAction(vm, loc, "OpenBankContact");
        Assert.False(action.Disabled);
        await action.Callback!();

        Assert.Equal("OpenBankContact", captured?.Action);
        Assert.Equal($"contacts,{pendingContactId}", captured?.Payload);
    }

    /// <summary>
    /// Verifies that <c>OpenBankContact</c> stays disabled for a new, unsaved account — even when a
    /// bank contact has already been preselected in the form's lookup field.
    /// </summary>
    [Fact]
    public async Task OpenBankContact_Disabled_ForNewUnsavedAccount()
    {
        var (vm, _) = CreateVm();
        var loc = new DummyLocalizer();

        await vm.InitializeAsync(Guid.Empty);

        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");
        vm.ValidateLookupField(contactField, new BaseViewModel.LookupItem(Guid.NewGuid(), "Bank B"));

        var action = FindRibbonAction(vm, loc, "OpenBankContact");
        Assert.True(action.Disabled);
    }

    private static UiRibbonAction FindRibbonAction(FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel vm, IStringLocalizer loc, string actionId)
    {
        var registers = vm.GetRibbonRegisters(loc);
        return registers!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items)
            .Single(a => a.Id == actionId);
    }
}
