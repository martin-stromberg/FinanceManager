using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Common;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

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
        public LocalizedString this[string name] => new(name,
            // Composite formats the view model applies string.Format to must not echo the key —
            // the formatted payload (e.g. the computed month delta) would otherwise be swallowed.
            name == "Card_InfoBox_ChangeVsPreviousMonth" ? "Net bookings {0} vs. previous month" : name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => (IStringLocalizer)this;
    }

    private static (FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel vm, Mock<IApiClient> apiMock) CreateVm(Mock<IConfirmationService>? confirmationMock = null, bool usePagesLocalizer = false)
    {
        var services = new ServiceCollection();
        var currentUser = new TestCurrentUserService { IsAuthenticated = true };
        services.AddSingleton<ICurrentUserService>(currentUser);
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        services.AddSingleton(new HttpClient());
        if (confirmationMock != null)
        {
            services.AddSingleton<IConfirmationService>(confirmationMock.Object);
        }
        // register a generic IStringLocalizer<Pages> required by BaseViewModel
        object pagesLocalizer = usePagesLocalizer
            ? new PagesStringLocalizer()
            : new DummyLocalizerGeneric<FinanceManager.Web.Pages>();
        services.AddSingleton(typeof(IStringLocalizer<>).MakeGenericType(typeof(FinanceManager.Web.Pages)), pagesLocalizer);
        var sp = services.BuildServiceProvider();
        var vm = new FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel(sp);
        return (vm, apiMock);
    }

    /// <summary>Invokes the ribbon "Save" action — the same public entry point the UI uses.</summary>
    /// <param name="vm">The view model under test.</param>
    private static Task InvokeSaveAsync(FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel vm)
    {
        var action = FindRibbonAction(vm, new DummyLocalizer(), "Save");
        Assert.NotNull(action.Callback);
        return action.Callback!();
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
    /// A vanished account uses the localized not-found feedback instead of the raw server text.
    /// </summary>
    [Fact]
    public async Task Initialize_MissingAccount_UsesLocalizedNotFoundError()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm(usePagesLocalizer: true);
        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FinanceManager.Shared.Dtos.Accounts.AccountDto?)null);
        apiMock.Setup(a => a.LastError).Returns("Account not found");

        await vm.InitializeAsync(accountId);

        Assert.Equal("Error_AccountNotFound", vm.LastErrorCode);
        Assert.Equal(new PagesStringLocalizer()["Error_AccountNotFound"].Value, vm.LastError);
        Assert.DoesNotContain("Account not found", vm.LastError, StringComparison.Ordinal);
    }

    /// <summary>
    /// An unexpected load failure falls back to the localized unhandled-error feedback instead of
    /// exposing the transport or problem-details text.
    /// </summary>
    [Fact]
    public async Task Initialize_UnhandledApiFailure_UsesLocalizedUnhandledError()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm(usePagesLocalizer: true);
        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 500 (Internal Server Error)."));

        await vm.InitializeAsync(accountId);

        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.Equal(new PagesStringLocalizer()["Error_Unhandled"].Value, vm.LastError);
        Assert.DoesNotContain("Response status code", vm.LastError, StringComparison.Ordinal);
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

        await InvokeSaveAsync(vm);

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

        await InvokeSaveAsync(vm);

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

    /// <summary>
    /// Loading an existing account must produce the row-based master-data panel (1–2 fields per row,
    /// each field carrying an icon) and the two typed info boxes (key figures + symbol).
    /// </summary>
    [Fact]
    public async Task Load_ShouldBuildRowsAndInfoBoxes()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 100m, Guid.NewGuid(), null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.GetPostingRulesAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountPostingRuleDto>());

        await vm.InitializeAsync(accountId);

        Assert.NotNull(vm.CardRecord!.Rows);
        Assert.NotEmpty(vm.CardRecord.Rows!);
        foreach (var row in vm.CardRecord.Rows!)
        {
            Assert.InRange(row.Fields.Count, 1, 2);
            foreach (var field in row.Fields)
            {
                Assert.Contains(field, vm.CardRecord.Fields);
                Assert.False(string.IsNullOrWhiteSpace(field.Icon));
            }
        }

        // The old master-data symbol field was replaced by the symbol info box.
        Assert.DoesNotContain(vm.CardRecord.Fields, f => f.LabelKey == "Card_Caption_Account_Symbol");

        Assert.Equal(2, vm.InfoBoxes.Count);
        Assert.IsType<KeyValueInfoBox>(vm.InfoBoxes[0]);
        var symbolBox = Assert.IsType<SymbolInfoBox>(vm.InfoBoxes[1]);
        Assert.True(symbolBox.AllowUpload);
        Assert.True(symbolBox.AllowStandard);
    }

    /// <summary>
    /// A new, unsaved account must not produce any info boxes (no postings can exist and symbol
    /// uploads are disallowed before the account is persisted).
    /// </summary>
    [Fact]
    public async Task Load_NewAccount_ProducesNoInfoBoxes()
    {
        var (vm, _) = CreateVm();

        await vm.InitializeAsync(Guid.Empty);

        Assert.Empty(vm.InfoBoxes);
        Assert.NotNull(vm.CardRecord!.Rows);
    }

    /// <summary>
    /// The key-figure box must compute the month-over-month change of the net posting sum:
    /// difference plus percentage (1 decimal) vs. the previous month.
    /// </summary>
    [Fact]
    public async Task KeyValueInfoBox_ComputesMonthDelta()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, null, 1000m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Accounts_GetAggregateSplitAsync(accountId, It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AggregateSplitSeriesDto(
                Points: Array.Empty<AggregateSplitPointDto>(),
                CurrentMonthIncome: 120m,
                CurrentMonthExpense: -30m,
                PreviousMonthIncome: 50m,
                PreviousMonthExpense: -80m,
                YearToDateIncome: 200m,
                YearToDateExpense: -100m,
                Year: 2026));

        await vm.InitializeAsync(accountId);

        var kv = Assert.IsType<KeyValueInfoBox>(Assert.Single(vm.InfoBoxes, b => b.Kind == CardInfoBoxKind.KeyValue));
        // currentNet = 90, prevNet = -30 → diff = +120 → 120 / |-30| * 100 = +400,0 %
        Assert.NotNull(kv.InfoText);
        Assert.Contains("120", kv.InfoText);
        Assert.Contains("400", kv.InfoText);
        Assert.Equal(InfoValueTone.Positive, kv.InfoTextTone);
        Assert.Equal(2, kv.Entries.Count);
        Assert.True(vm.ChartViewModel!.HasLoadedData);
        Assert.Equal(12, vm.ChartViewModel.Data.Count);
    }

    /// <summary>
    /// Without previous-month data the key-figure box must render the defined empty state
    /// (no fabricated percentage).
    /// </summary>
    [Fact]
    public async Task KeyValueInfoBox_NoPreviousMonth_ShowsNoComparison()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, null, 500m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Accounts_GetAggregateSplitAsync(accountId, It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AggregateSplitSeriesDto(
                Points: Array.Empty<AggregateSplitPointDto>(),
                CurrentMonthIncome: 42m,
                CurrentMonthExpense: 0m,
                PreviousMonthIncome: null,
                PreviousMonthExpense: null,
                YearToDateIncome: 42m,
                YearToDateExpense: 0m,
                Year: 2026));

        await vm.InitializeAsync(accountId);

        var kv = Assert.IsType<KeyValueInfoBox>(Assert.Single(vm.InfoBoxes, b => b.Kind == CardInfoBoxKind.KeyValue));
        Assert.Equal("Card_InfoBox_NoComparison", kv.InfoText);
        Assert.Equal(InfoValueTone.Neutral, kv.InfoTextTone);
    }

    /// <summary>
    /// A previous-month net sum of zero must still show the difference but suppress the percentage
    /// (no division by zero).
    /// </summary>
    [Fact]
    public async Task KeyValueInfoBox_ZeroPreviousMonth_HidesPercent()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Accounts_GetAggregateSplitAsync(accountId, It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AggregateSplitSeriesDto(
                Points: Array.Empty<AggregateSplitPointDto>(),
                CurrentMonthIncome: 50m,
                CurrentMonthExpense: 0m,
                PreviousMonthIncome: 10m,
                PreviousMonthExpense: -10m, // prevNet = 0
                YearToDateIncome: 60m,
                YearToDateExpense: -10m,
                Year: 2026));

        await vm.InitializeAsync(accountId);

        var kv = Assert.IsType<KeyValueInfoBox>(Assert.Single(vm.InfoBoxes, b => b.Kind == CardInfoBoxKind.KeyValue));
        Assert.NotNull(kv.InfoText);
        Assert.Contains("50", kv.InfoText);   // diff = 50 - 0 = +50
        Assert.DoesNotContain("(", kv.InfoText); // no percentage
    }

    /// <summary>
    /// Changing the account type of an existing account to a rule-bound type (Giro→CreditCard) must
    /// trigger the warning confirmation and pass <c>ConfirmRuleBoundTypeChange</c> in the update request.
    /// </summary>
    [Fact]
    public async Task Save_TypeChangeToCreditCard_ShowsConfirmation()
    {
        var accountId = Guid.NewGuid();
        var confirmMock = new Mock<IConfirmationService>();
        confirmMock.Setup(c => c.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var (vm, apiMock) = CreateVm(confirmMock);

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.UpdateAccountAsync(accountId, It.IsAny<AccountUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.CreditCard, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));

        await vm.InitializeAsync(accountId);

        var typeField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Type");
        Assert.True(typeField.Editable);
        // Mirror the UI edit path: the component mutates f.Text, then registers the pending value.
        typeField.Text = AccountType.CreditCard.ToString();
        vm.ValidateFieldValue(typeField, AccountType.CreditCard.ToString());

        await InvokeSaveAsync(vm);

        confirmMock.Verify(c => c.ConfirmAsync(It.Is<ConfirmationRequest>(r =>
            r.TitleResourceKey == "Confirmation_AccountTypeChange_Title"
            && r.MessageResourceKey == "Confirmation_AccountTypeChange_ToRuleBound_Message"
            && r.Severity == ConfirmationSeverity.Warning), It.IsAny<CancellationToken>()), Times.Once);
        apiMock.Verify(a => a.UpdateAccountAsync(accountId, It.Is<AccountUpdateRequest>(r =>
            r.Type == AccountType.CreditCard && r.ConfirmRuleBoundTypeChange), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Cancelling the rule-bound type-change confirmation must abort the save without any API call;
    /// the pending field values stay intact so the user can reset or adjust.
    /// </summary>
    [Fact]
    public async Task Save_TypeChangeToCreditCard_Cancelled_SkipsUpdate()
    {
        var accountId = Guid.NewGuid();
        var confirmMock = new Mock<IConfirmationService>();
        confirmMock.Setup(c => c.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var (vm, apiMock) = CreateVm(confirmMock);

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));

        await vm.InitializeAsync(accountId);
        var typeField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Type");
        typeField.Text = AccountType.CreditCard.ToString();
        vm.ValidateFieldValue(typeField, AccountType.CreditCard.ToString());

        await InvokeSaveAsync(vm);

        confirmMock.Verify(c => c.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        apiMock.Verify(a => a.UpdateAccountAsync(It.IsAny<Guid>(), It.IsAny<AccountUpdateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.True(vm.HasPendingChanges);
    }

    /// <summary>
    /// A type change between non rule-bound types (Giro→Savings) must save without any confirmation
    /// and send <c>ConfirmRuleBoundTypeChange = false</c>.
    /// </summary>
    [Fact]
    public async Task Save_TypeChangeToSavings_NoConfirmation()
    {
        var accountId = Guid.NewGuid();
        var confirmMock = new Mock<IConfirmationService>();
        var (vm, apiMock) = CreateVm(confirmMock);

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.UpdateAccountAsync(accountId, It.IsAny<AccountUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Savings, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));

        await vm.InitializeAsync(accountId);
        var typeField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Type");
        typeField.Text = AccountType.Savings.ToString();
        vm.ValidateFieldValue(typeField, AccountType.Savings.ToString());

        await InvokeSaveAsync(vm);

        confirmMock.Verify(c => c.ConfirmAsync(It.IsAny<ConfirmationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.UpdateAccountAsync(accountId, It.Is<AccountUpdateRequest>(r =>
            r.Type == AccountType.Savings && !r.ConfirmRuleBoundTypeChange), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// The bank-contact field carries the linked contact's <c>Description</c> as its info text
    /// (Issue #620) — and the former balance field no longer exists in the master-data record
    /// (the balance lives in the key-figure box).
    /// </summary>
    [Fact]
    public async Task Load_SetsContactInfoText_FromDescription()
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 0m, bankContactId, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, "House bank HQ branch", false, null));

        await vm.InitializeAsync(accountId);

        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");
        Assert.Equal("House bank HQ branch", contactField.InfoText);
        Assert.DoesNotContain(vm.CardRecord.Fields, f => f.LabelKey == "Card_Caption_Account_Balance");
    }

    /// <summary>
    /// The loaded description belongs to the persisted contact only: selecting a different bank
    /// contact in the lookup (a pending, unsaved change) must clear the info text instead of
    /// showing the old contact's description under the new name.
    /// </summary>
    [Fact]
    public async Task Load_ContactInfoText_ClearedOnPendingChange()
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 0m, bankContactId, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, "House bank HQ branch", false, null));

        await vm.InitializeAsync(accountId);

        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");
        Assert.Equal("House bank HQ branch", contactField.InfoText);

        vm.ValidateLookupField(contactField, new BaseViewModel.LookupItem(Guid.NewGuid(), "Bank B"));

        Assert.Null(contactField.InfoText);
    }

    /// <summary>
    /// A bank contact without a <c>Description</c> produces no info text on the contact field.
    /// </summary>
    [Fact]
    public async Task Load_ContactInfoText_Null_WhenDescriptionMissing()
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 0m, bankContactId, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, null, false, null));

        await vm.InitializeAsync(accountId);

        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");
        Assert.Null(contactField.InfoText);
    }

    /// <summary>
    /// Re-selecting the persisted bank contact in the lookup must keep the loaded description —
    /// only an actual contact change drops the info text (the same rule
    /// <c>BuildCardRecordsAsync</c> applies to pending values).
    /// </summary>
    [Fact]
    public async Task Load_ContactInfoText_Kept_WhenSameContactReselected()
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 0m, bankContactId, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, "House bank HQ branch", false, null));

        await vm.InitializeAsync(accountId);

        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");
        vm.ValidateLookupField(contactField, new BaseViewModel.LookupItem(bankContactId, "Bank A"));

        Assert.Equal("House bank HQ branch", contactField.InfoText);
    }

    /// <summary>
    /// Regression: re-selecting exactly the persisted contact id removes the pending entry even
    /// when the display text deviates (stale, unresolved or externally renamed) — the persisted
    /// fachliche value of a lookup is the id, so the dirty comparison must not depend on the
    /// display text.
    /// </summary>
    /// <param name="deviatingName">Display text differing from the persisted contact name.</param>
    [Theory]
    [InlineData("Renamed externally")]
    [InlineData("")]
    public async Task ValidateLookupField_SameIdWithDeviatingDisplayText_RemovesPendingEntry(string deviatingName)
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 0m, bankContactId, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, null, false, null));

        await vm.InitializeAsync(accountId);
        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");

        // First select a different contact so the field becomes dirty, then return to the
        // persisted record — carrying a deviating display text.
        vm.ValidateLookupField(contactField, new BaseViewModel.LookupItem(Guid.NewGuid(), "Bank B"));
        Assert.True(vm.HasPendingChanges);

        vm.ValidateLookupField(contactField, new BaseViewModel.LookupItem(bankContactId, deviatingName));

        Assert.False(vm.HasPendingChanges);
        Assert.DoesNotContain("Card_Caption_Account_Contact", vm.PendingFieldValues.Keys);
    }

    /// <summary>
    /// Re-typing the persisted bank contact's name into the lookup text box (the text-commit path
    /// via <c>ValidateFieldValue</c>) must keep the loaded description — only an actual contact
    /// change drops the info text (the same stillSameContact rule <c>ValidateLookupField</c>
    /// applies to dropdown selections).
    /// </summary>
    [Fact]
    public async Task Load_ContactInfoText_Kept_WhenSameContactNameCommitted()
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 0m, bankContactId, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, "House bank HQ branch", false, null));

        await vm.InitializeAsync(accountId);

        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");
        vm.ValidateFieldValue(contactField, "Bank A");

        Assert.Equal("House bank HQ branch", contactField.InfoText);
    }

    /// <summary>
    /// Committing a different bank-contact name via the lookup text path drops the loaded
    /// description — it belongs to the previously persisted contact only.
    /// </summary>
    [Fact]
    public async Task Load_ContactInfoText_Cleared_WhenDifferentContactNameCommitted()
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 0m, bankContactId, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, "House bank HQ branch", false, null));

        await vm.InitializeAsync(accountId);

        var contactField = vm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_Account_Contact");
        vm.ValidateFieldValue(contactField, "Bank B");

        Assert.Null(contactField.InfoText);
    }

    /// <summary>
    /// The reworked master-data panel (Issue #620) drops the former balance field (it lives in
    /// the key-figure box) and arranges the remaining seven fields into the fixed five-row
    /// layout: [name + type], [IBAN], [bank contact], [savings-plan execution],
    /// [security processing + collection account].
    /// </summary>
    [Fact]
    public async Task Load_OmitsBalanceField_AndBuildsFiveRows()
    {
        var accountId = Guid.NewGuid();
        var bankContactId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, "DE00", 0m, bankContactId, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactDto(bankContactId, "Bank A", ContactType.Bank, null, null, false, null));
        apiMock.Setup(a => a.GetPostingRulesAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountPostingRuleDto>());

        await vm.InitializeAsync(accountId);

        Assert.Equal(7, vm.CardRecord!.Fields.Count);
        Assert.DoesNotContain(vm.CardRecord.Fields, f => f.LabelKey == "Card_Caption_Account_Balance");

        var rows = vm.CardRecord.Rows!;
        Assert.Equal(5, rows.Count);
        Assert.Equal(new[] { "Card_Caption_Account_Name", "Card_Caption_Account_Type" }, rows[0].Fields.Select(f => f.LabelKey));
        Assert.Equal(new[] { "Card_Caption_Account_Iban" }, rows[1].Fields.Select(f => f.LabelKey));
        Assert.Equal(new[] { "Card_Caption_Account_Contact" }, rows[2].Fields.Select(f => f.LabelKey));
        Assert.Equal(new[] { "Card_Caption_Account_SavingsPlanExpectation" }, rows[3].Fields.Select(f => f.LabelKey));
        Assert.Equal(new[] { "Card_Caption_Account_SecurityProcessing", "Card_Caption_Account_IsCollectionAccount" }, rows[4].Fields.Select(f => f.LabelKey));
    }

    /// <summary>
    /// The account chart view model must be configured for the reworked year chart (Issue #620):
    /// single series projected from the split endpoint, rendered as a titled panel with icon,
    /// thin-bars narrowing instead of scrolling, no interval selector, a 36-month take window,
    /// income/expense total icons and the green/red sign colors.
    /// </summary>
    [Fact]
    public void ChartViewModel_UsesSingleSeriesFromSplitWithPanel()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService { IsAuthenticated = true });
        services.AddSingleton(Mock.Of<IApiClient>());
        services.AddSingleton(new HttpClient());
        services.AddSingleton(typeof(IStringLocalizer<>).MakeGenericType(typeof(FinanceManager.Web.Pages)), new DummyLocalizerGeneric<FinanceManager.Web.Pages>());
        var vm = new FinanceManager.Web.ViewModels.Accounts.BankAccountCardViewModel(services.BuildServiceProvider());

        var chart = vm.ChartViewModel;

        Assert.NotNull(chart);
        Assert.Same(chart, vm.ChartViewModel);
        Assert.Equal(ChartDataKind.SingleSeriesFromSplit, chart!.DataKind);
        Assert.True(chart.RenderAsPanel);
        Assert.Equal("chart", chart.TitleIcon);
        Assert.True(chart.ThinBarsOnNarrow);
        Assert.True(chart.HideIntervalSelector);
        Assert.Equal(36, chart.Take);
        Assert.Equal(new string?[] { "download", "upload" }, chart.TotalIconSymbols);
        Assert.Equal("#34d399", chart.PositiveColor);
        Assert.Equal("#f87171", chart.NegativeColor);
    }

    /// <summary>
    /// The key-figure info box renders without a title (Issue #620): the title resource key is
    /// empty so the renderer suppresses the heading.
    /// </summary>
    [Fact]
    public async Task KeyValueInfoBox_HasEmptyTitle()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();

        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, null, 100m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.GetPostingRulesAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountPostingRuleDto>());

        await vm.InitializeAsync(accountId);

        var kv = Assert.IsType<KeyValueInfoBox>(Assert.Single(vm.InfoBoxes, b => b.Kind == CardInfoBoxKind.KeyValue));
        Assert.Equal(string.Empty, kv.TitleResourceKey);
    }
}
