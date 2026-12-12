using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.SavingsPlans;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.SavingsPlans;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers <see cref="SavingsPlanCardViewModel"/>'s account-link management (load/add/remove)
/// and the actual-balance report ("Istmeldung") action: the report stays available only for
/// plans without linked accounts and the ribbon action reflects that state.
/// </summary>
public sealed class SavingsPlanCardLinkTests
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private sealed class PassthroughLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) { yield break; }
    }

    private sealed class DummyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private static (SavingsPlanCardViewModel vm, Mock<IApiClient> apiMock) CreateVm(
        Mock<FinanceManager.Web.Services.IConfirmationService>? confirmations = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(PassthroughLocalizer<>));
        if (confirmations != null)
        {
            services.AddSingleton(confirmations.Object);
        }
        var sp = services.BuildServiceProvider();
        return (new SavingsPlanCardViewModel(sp), apiMock);
    }

    private static SavingsPlanDto NewPlan(Guid id)
        => new(id, "Plan A", SavingsPlanType.OneTime, 1000m, DateTime.Today.AddMonths(6),
            null, true, DateTime.UtcNow, null, null);

    private static AccountDto NewAccount(Guid id, string name = "acct")
        => new(id, name, AccountType.Savings, "DE00" + id.ToString("N")[..6], 100m,
            Guid.NewGuid(), null, SavingsPlanExpectation.Optional, true);

    private static void SetupLoad(Mock<IApiClient> apiMock, Guid planId, IReadOnlyList<Guid> linkedIds, IReadOnlyList<AccountDto> accounts)
    {
        apiMock.Setup(a => a.SavingsPlans_GetAsync(planId, It.IsAny<CancellationToken>())).ReturnsAsync(NewPlan(planId));
        apiMock.Setup(a => a.SavingsPlans_AnalyzeAsync(planId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SavingsPlanAnalysisDto(planId, true, 1000m, DateTime.Today.AddMonths(6), 100m, 50m, 6));
        apiMock.Setup(a => a.SavingsPlanCategories_ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<SavingsPlanCategoryDto>());
        apiMock.Setup(a => a.SavingsPlans_GetLinkedAccountsAsync(planId, It.IsAny<CancellationToken>())).ReturnsAsync(linkedIds);
        apiMock.Setup(a => a.GetAccountsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(accounts);
    }

    private static UiRibbonAction? FindActualReportAction(SavingsPlanCardViewModel vm)
        => vm.GetRibbonRegisters(new DummyLocalizer())?
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .SingleOrDefault(a => a.Id == "ActualReport");

    /// <summary>
    /// Loading a plan resolves its linked account ids against the owner's accounts and
    /// offers the remaining accounts as linkable.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ResolvesLinkedAndLinkableAccounts()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        var linked = NewAccount(Guid.NewGuid(), "bsv");
        var other = NewAccount(Guid.NewGuid(), "giro");
        SetupLoad(apiMock, planId, new[] { linked.Id }, new[] { linked, other });

        await vm.LoadAsync(planId);

        Assert.Single(vm.LinkedAccounts, a => a.Id == linked.Id);
        Assert.Single(vm.LinkableAccounts, a => a.Id == other.Id);
        Assert.True(vm.HasLinkedAccounts);
        Assert.False(vm.CanReportActualBalance);
    }

    /// <summary>
    /// Only savings accounts are offered for linking - giro and credit-card accounts are
    /// filtered out of the linkable list while a savings account remains selectable.
    /// </summary>
    [Fact]
    public async Task LoadAsync_NonSavingsAccounts_NotLinkable()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        var savings = NewAccount(Guid.NewGuid(), "spar");
        var giro = NewAccount(Guid.NewGuid(), "giro") with { Type = AccountType.Giro };
        var card = NewAccount(Guid.NewGuid(), "karte") with { Type = AccountType.CreditCard };
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), new[] { savings, giro, card });

        await vm.LoadAsync(planId);

        Assert.Single(vm.LinkableAccounts, a => a.Id == savings.Id);
        Assert.DoesNotContain(vm.LinkableAccounts, a => a.Type == AccountType.Giro);
        Assert.DoesNotContain(vm.LinkableAccounts, a => a.Type == AccountType.CreditCard);
    }

    /// <summary>
    /// Opening a linked account raises the OpenAccountDetails navigation action.
    /// </summary>
    [Fact]
    public async Task OpenLinkedAccount_RaisesOpenAccountDetails()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        var linked = NewAccount(Guid.NewGuid(), "bsv");
        SetupLoad(apiMock, planId, new[] { linked.Id }, new[] { linked });
        await vm.LoadAsync(planId);
        string? action = null;
        string? param = null;
        vm.UiActionRequested += (_, e) => { action = e?.Action; param = e?.Payload; };

        vm.OpenLinkedAccount(linked.Id);

        Assert.Equal("OpenAccountDetails", action);
        Assert.Equal(linked.Id.ToString(), param);
    }

    /// <summary>
    /// Adding the selected account calls the link endpoint and refreshes the link state
    /// and the analysis (account-based accumulated amount).
    /// </summary>
    [Fact]
    public async Task AddAccountLinkAsync_CallsApi_AndRefreshesState()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        var account = NewAccount(Guid.NewGuid());
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), new[] { account });
        await vm.LoadAsync(planId);

        vm.NewLinkedAccountId = account.Id;
        apiMock.Setup(a => a.SavingsPlans_AddAccountLinkAsync(planId, account.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        apiMock.Setup(a => a.SavingsPlans_GetLinkedAccountsAsync(planId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { account.Id });

        var ok = await vm.AddAccountLinkAsync(TestContext.Current.CancellationToken);

        Assert.True(ok);
        apiMock.Verify(a => a.SavingsPlans_AddAccountLinkAsync(planId, account.Id, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Single(vm.LinkedAccounts, a => a.Id == account.Id);
        Assert.Null(vm.NewLinkedAccountId);
    }

    /// <summary>
    /// Removing a link calls the unlink endpoint; once the last link is gone the
    /// actual-balance report becomes available again.
    /// </summary>
    [Fact]
    public async Task RemoveAccountLinkAsync_CallsApi_AndRestoresReportEligibility()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        var account = NewAccount(Guid.NewGuid());
        SetupLoad(apiMock, planId, new[] { account.Id }, new[] { account });
        await vm.LoadAsync(planId);
        Assert.False(vm.CanReportActualBalance);

        apiMock.Setup(a => a.SavingsPlans_RemoveAccountLinkAsync(planId, account.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        apiMock.Setup(a => a.SavingsPlans_GetLinkedAccountsAsync(planId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        await vm.RemoveAccountLinkAsync(account.Id, TestContext.Current.CancellationToken);

        apiMock.Verify(a => a.SavingsPlans_RemoveAccountLinkAsync(planId, account.Id, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(vm.HasLinkedAccounts);
        Assert.True(vm.CanReportActualBalance);
    }

    /// <summary>
    /// Removing a link asks the shared confirmation service first; only a confirmed
    /// request reaches the unlink endpoint.
    /// </summary>
    [Fact]
    public async Task RemoveAccountLinkAsync_ConfirmedViaService_CallsApi()
    {
        var confirmations = new Mock<FinanceManager.Web.Services.IConfirmationService>();
        confirmations.Setup(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var (vm, apiMock) = CreateVm(confirmations);
        var planId = Guid.NewGuid();
        var account = NewAccount(Guid.NewGuid());
        SetupLoad(apiMock, planId, new[] { account.Id }, new[] { account });
        await vm.LoadAsync(planId);

        apiMock.Setup(a => a.SavingsPlans_RemoveAccountLinkAsync(planId, account.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        apiMock.Setup(a => a.SavingsPlans_GetLinkedAccountsAsync(planId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        await vm.RemoveAccountLinkAsync(account.Id, TestContext.Current.CancellationToken);

        confirmations.Verify(c => c.ConfirmAsync(
            It.Is<FinanceManager.Web.Services.ConfirmationRequest>(r =>
                r.TitleResourceKey == "Confirmation_RemoveAccountLink_Title"
                && r.MessageResourceKey == "Confirmation_RemoveAccountLink_Message"),
            It.IsAny<CancellationToken>()), Times.Once);
        apiMock.Verify(a => a.SavingsPlans_RemoveAccountLinkAsync(planId, account.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// A cancelled confirmation aborts the unlink: the endpoint is never called and the
    /// link state stays untouched.
    /// </summary>
    [Fact]
    public async Task RemoveAccountLinkAsync_Cancelled_DoesNotCallApi()
    {
        var confirmations = new Mock<FinanceManager.Web.Services.IConfirmationService>();
        confirmations.Setup(c => c.ConfirmAsync(It.IsAny<FinanceManager.Web.Services.ConfirmationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var (vm, apiMock) = CreateVm(confirmations);
        var planId = Guid.NewGuid();
        var account = NewAccount(Guid.NewGuid());
        SetupLoad(apiMock, planId, new[] { account.Id }, new[] { account });
        await vm.LoadAsync(planId);

        await vm.RemoveAccountLinkAsync(account.Id, TestContext.Current.CancellationToken);

        apiMock.Verify(a => a.SavingsPlans_RemoveAccountLinkAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.True(vm.HasLinkedAccounts);
    }

    /// <summary>
    /// The "Istmeldung" ribbon action is enabled for a plan without links and disabled
    /// (with explanatory tooltip) once accounts are linked.
    /// </summary>
    [Fact]
    public async Task Ribbon_ActualReport_EnabledOnlyWithoutLinks()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        var account = NewAccount(Guid.NewGuid());
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), new[] { account });
        await vm.LoadAsync(planId);

        var enabled = FindActualReportAction(vm);
        Assert.NotNull(enabled);
        Assert.False(enabled!.Disabled);
        Assert.Null(enabled.Tooltip);

        apiMock.Setup(a => a.SavingsPlans_GetLinkedAccountsAsync(planId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { account.Id });
        await vm.LoadLinkedAccountsAsync(TestContext.Current.CancellationToken);

        var disabled = FindActualReportAction(vm);
        Assert.True(disabled!.Disabled);
        Assert.NotNull(disabled.Tooltip);
    }

    /// <summary>
    /// Reporting the actual balance posts the reported value to the endpoint and reloads
    /// the card so the corrected accumulated amount shows up.
    /// </summary>
    [Fact]
    public async Task ReportActualBalanceAsync_PostsReport_AndReloads()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), Array.Empty<AccountDto>());
        await vm.LoadAsync(planId);

        apiMock.Setup(a => a.SavingsPlans_ReportActualBalanceAsync(
                planId, It.Is<SavingsPlanActualReportRequest>(r => r.ReportedBalance == 50m), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SavingsPlanActualReportResponse(Guid.NewGuid(), 75.30m, 50m));

        var ok = await vm.ReportActualBalanceAsync(50m, TestContext.Current.CancellationToken);

        Assert.True(ok);
        apiMock.Verify(a => a.SavingsPlans_ReportActualBalanceAsync(
            planId, It.IsAny<SavingsPlanActualReportRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        apiMock.Verify(a => a.SavingsPlans_GetAsync(planId, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    /// <summary>
    /// A linked plan rejects the report locally without calling the endpoint — the
    /// account balance is the single source of truth.
    /// </summary>
    [Fact]
    public async Task ReportActualBalanceAsync_LinkedPlan_RejectedLocally()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        var account = NewAccount(Guid.NewGuid());
        SetupLoad(apiMock, planId, new[] { account.Id }, new[] { account });
        await vm.LoadAsync(planId);

        var ok = await vm.ReportActualBalanceAsync(50m, TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.False(string.IsNullOrEmpty(vm.LastError));
        apiMock.Verify(a => a.SavingsPlans_ReportActualBalanceAsync(
            It.IsAny<Guid>(), It.IsAny<SavingsPlanActualReportRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// The savings plan card's action register must order its groups per the project grouping
    /// convention: navigation and entity actions first, then the larger record actions
    /// (analysis, bookings), and the linked-entities group as the last tab across all
    /// returned registers.
    /// </summary>
    [Fact]
    public async Task GetRibbonRegisters_GroupOrder_PlacesLinkedLast()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), Array.Empty<AccountDto>());
        await vm.LoadAsync(planId);

        var registers = vm.GetRibbonRegisters(new DummyLocalizer());

        Assert.NotNull(registers);
        var actionsRegister = registers!.Single(r => r.Kind == UiRibbonRegisterKind.Actions);
        Assert.Equal(new[] { "Ribbon_Group_Navigation", "Ribbon_Group_Manage", "Ribbon_Group_Analysis", "Ribbon_Group_Bookings", "Ribbon_Group_Linked" }, actionsRegister.Tabs!.Select(t => t.Title));

        var allTabs = registers!.SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>()).ToList();
        Assert.Equal("Ribbon_Group_Linked", allTabs[^1].Title);
    }

    private static UiRibbonTab FindTab(SavingsPlanCardViewModel vm, string title)
        => vm.GetRibbonRegisters(new DummyLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .Single(t => t.Title == title);

    private static UiRibbonAction FindAction(SavingsPlanCardViewModel vm, string actionId)
        => vm.GetRibbonRegisters(new DummyLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .Single(a => a.Id == actionId);

    /// <summary>
    /// The "Zurücksetzen" action must sit in the manage group directly behind Save as a small
    /// item with the undo icon, no mobile shortcut and a disabled state while no pending
    /// changes exist.
    /// </summary>
    [Fact]
    public async Task Ribbon_ContainsReset_AfterSave_InManageGroup()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), Array.Empty<AccountDto>());
        await vm.LoadAsync(planId);

        var manage = FindTab(vm, "Ribbon_Group_Manage");
        var ids = manage.Items.Select(i => i.Id).ToList();
        var saveIndex = ids.IndexOf("Save");
        TestAssert.GreaterThanOrEqualTo(saveIndex, 0);
        Assert.Equal(saveIndex + 1, ids.IndexOf("Reset"));

        var reset = manage.Items[saveIndex + 1];
        Assert.Equal(UiRibbonItemSize.Small, reset.Size);
        Assert.Contains("#undo", reset.IconSvg, StringComparison.Ordinal);
        Assert.Equal("Ribbon_Reset", reset.Label);
        Assert.False(reset.MobileShortcut);
        Assert.True(reset.Disabled);
    }

    /// <summary>
    /// Reset discards pending edits and rebuilds the card AND the edit model from the last
    /// loaded dto - the model is mutated during input, so only the dto is a reliable baseline.
    /// </summary>
    [Fact]
    public async Task Reset_DiscardsPending_RestoresPersistedState()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), Array.Empty<AccountDto>());
        await vm.LoadAsync(planId);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SavingsPlan_Name");
        vm.ValidateFieldValue(nameField, "Changed name");
        Assert.True(vm.HasPendingChanges);
        Assert.Equal("Changed name", vm.Model.Name);

        var reset = FindAction(vm, "Reset");
        Assert.False(reset.Disabled);
        await reset.Callback!();

        Assert.False(vm.HasPendingChanges);
        Assert.Equal("Plan A", vm.Model.Name);
        Assert.Equal("Plan A", vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SavingsPlan_Name").Text);
        apiMock.Verify(a => a.SavingsPlans_GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// After a failed save the input-mutated model still carries the unsaved value; Reset must
    /// re-derive the model from the last persisted dto instead of keeping the stale value.
    /// </summary>
    [Fact]
    public async Task Reset_AfterFailedSave_RestoresPersistedBaseline()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), Array.Empty<AccountDto>());
        apiMock.Setup(a => a.SavingsPlans_UpdateAsync(planId, It.IsAny<SavingsPlanCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SavingsPlanDto?)null);
        await vm.LoadAsync(planId);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SavingsPlan_Name");
        vm.ValidateFieldValue(nameField, "Changed name");

        var ok = await vm.SaveAsync(TestContext.Current.CancellationToken);
        Assert.False(ok);
        Assert.Equal("Changed name", vm.Model.Name);

        await FindAction(vm, "Reset").Callback!();

        Assert.Equal("Plan A", vm.Model.Name);
        Assert.Equal("Plan A", vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SavingsPlan_Name").Text);
        Assert.False(vm.HasPendingChanges);
    }

    /// <summary>
    /// A failed load (entity not found) must clear the cached dto baseline: a subsequent
    /// Reset has to fall back to the fresh initial state instead of rebuilding the card
    /// from a previously loaded, different savings plan.
    /// </summary>
    [Fact]
    public async Task Reset_AfterFailedLoad_DoesNotReuseStaleBaseline()
    {
        var (vm, apiMock) = CreateVm();
        var planId = Guid.NewGuid();
        SetupLoad(apiMock, planId, Array.Empty<Guid>(), Array.Empty<AccountDto>());
        await vm.LoadAsync(planId);
        Assert.Equal("Plan A", vm.Model.Name);

        // the same VM instance is reused for another id whose entity does not exist
        var missingId = Guid.NewGuid();
        apiMock.Setup(a => a.SavingsPlans_GetAsync(missingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SavingsPlanDto?)null);
        await vm.LoadAsync(missingId);

        // register a pending change so Reset is enabled (the card record is empty after the failed load)
        var field = new CardField("Card_Caption_SavingsPlan_Name", CardFieldKind.Text, text: "draft", editable: true);
        vm.ValidateFieldValue(field, "draft");
        Assert.True(vm.HasPendingChanges);

        await FindAction(vm, "Reset").Callback!();

        // a stale baseline would restore "Plan A"; the cleared baseline yields the fresh initial state
        Assert.Empty(vm.Model.Name);
        Assert.False(vm.HasPendingChanges);
    }

    /// <summary>
    /// In new-create mode Reset restores the initial model - the InitPrefill name and the
    /// default plan type - without any API roundtrip for the entity itself.
    /// </summary>
    [Fact]
    public async Task Reset_NewMode_RestoresInitPrefill()
    {
        var (vm, apiMock) = CreateVm();
        apiMock.Setup(a => a.SavingsPlanCategories_ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SavingsPlanCategoryDto>());
        vm.SetInitValue("PrefillPlan");
        await vm.LoadAsync(Guid.Empty);
        Assert.Equal("PrefillPlan", vm.Model.Name);

        var nameField = vm.CardRecord!.Fields.First(f => f.LabelKey == "Card_Caption_SavingsPlan_Name");
        vm.ValidateFieldValue(nameField, "Other name");
        Assert.Equal("Other name", vm.Model.Name);

        await FindAction(vm, "Reset").Callback!();

        Assert.Equal("PrefillPlan", vm.Model.Name);
        Assert.Equal(SavingsPlanType.OneTime, vm.Model.Type);
        Assert.False(vm.HasPendingChanges);
        apiMock.Verify(a => a.SavingsPlans_GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(a => a.SavingsPlans_CreateAsync(It.IsAny<SavingsPlanCreateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
