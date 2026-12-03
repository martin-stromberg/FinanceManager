using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Contacts;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Unit tests for the linked-information ribbon actions (<c>OpenContact</c>, <c>OpenSavingsPlan</c>,
/// <c>OpenSecurity</c>) of <see cref="StatementDraftEntryCardViewModel"/>. Verifies that an unsaved
/// lookup selection in the respective card field wins over the persisted entry value, and that the
/// actions are disabled when no effective link exists.
/// </summary>
public sealed class StatementDraftEntryCardViewModelTests
{
    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private sealed class DummyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private static StatementDraftEntryDto Entry(
        Guid id,
        Guid? contactId = null,
        Guid? savingsPlanId = null,
        Guid? securityId = null)
        => new(
            id,
            1,
            new DateTime(2026, 7, 20),
            new DateTime(2026, 7, 20),
            12.34m,
            "EUR",
            "Subject",
            "Recipient",
            "Description",
            false,
            false,
            StatementDraftEntryStatus.Open,
            contactId,
            savingsPlanId,
            false,
            null,
            securityId,
            null,
            null,
            null,
            null);

    private static async Task<StatementDraftEntryCardViewModel> CreateLoadedEntryCardAsync(
        StatementDraftEntryDto entry,
        Guid? bankContactId = null,
        Action<Mock<IApiClient>>? configureApi = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(Guid.Empty, entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatementDraftEntryDetailDto(
                Guid.Empty,
                "statement.csv",
                entry,
                null,
                null,
                null,
                null,
                null,
                bankContactId));
        configureApi?.Invoke(apiMock);
        services.AddSingleton(apiMock.Object);

        var vm = new StatementDraftEntryCardViewModel(services.BuildServiceProvider());
        await vm.LoadAsync(entry.Id);
        return vm;
    }

    private static UiRibbonAction FindLinkedAction(StatementDraftEntryCardViewModel vm, string id)
    {
        var registers = vm.GetRibbonRegisters(new DummyLocalizer());
        return registers!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .Single(a => a.Id == id);
    }

    private static List<BaseViewModel.UiActionEventArgs> CaptureUiActions(StatementDraftEntryCardViewModel vm)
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

    private static CardField CardFieldOf(StatementDraftEntryCardViewModel vm, string labelKey)
        => vm.CardRecord!.Fields.Single(f => f.LabelKey == labelKey);

    /// <summary>
    /// An unsaved contact selection wins over the persisted entry contact: the action raises the
    /// generic <c>"OpenPostings"</c> URL handler with the newly selected contact's card route. The
    /// pending value is applied to the actual <see cref="CardField"/> of the loaded card record, which
    /// is editable for non-locked entries.
    /// </summary>
    [Fact]
    public async Task OpenContact_UsesEffectiveId_FromPendingLookup()
    {
        var persistedContactId = Guid.NewGuid();
        var pendingContactId = Guid.NewGuid();
        var vm = await CreateLoadedEntryCardAsync(Entry(Guid.NewGuid(), contactId: persistedContactId));

        var field = CardFieldOf(vm, "Card_Caption_StatementDrafts_Contact");
        Assert.True(field.Editable);
        vm.ValidateLookupField(field, new BaseViewModel.LookupItem(pendingContactId, "Kontakt B"));

        var events = CaptureUiActions(vm);
        var action = FindLinkedAction(vm, "OpenContact");
        Assert.False(action.Disabled);
        await action.Callback!();

        var evt = Assert.Single(events);
        Assert.Equal("OpenPostings", evt.Action);
        Assert.StartsWith($"card/contacts/{pendingContactId}", evt.Payload);
    }

    /// <summary>
    /// An unsaved savings-plan selection wins over the persisted entry savings plan. The savings-plan
    /// field is only rendered (editable) when the entry's contact is a Self contact and the detected
    /// account allows savings plans, so the seed mocks a Self contact plus a draft header with a
    /// detected account whose <see cref="SavingsPlanExpectation"/> is not <c>None</c>.
    /// </summary>
    [Fact]
    public async Task OpenSavingsPlan_UsesEffectiveId_FromPendingLookup()
    {
        var selfContactId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var persistedPlanId = Guid.NewGuid();
        var pendingPlanId = Guid.NewGuid();
        var vm = await CreateLoadedEntryCardAsync(
            Entry(Guid.NewGuid(), contactId: selfContactId, savingsPlanId: persistedPlanId),
            configureApi: apiMock =>
            {
                apiMock
                    .Setup(x => x.Contacts_GetAsync(selfContactId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new ContactDto(selfContactId, "Eigener Kontakt", ContactType.Self, null, null, false, null));
                apiMock
                    .Setup(x => x.StatementDrafts_GetAsync(Guid.Empty, true, null, null, null, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new StatementDraftDetailDto(
                        Guid.Empty,
                        "statement.csv",
                        null,
                        accountId,
                        StatementDraftStatus.Draft,
                        0m,
                        false,
                        null,
                        null,
                        null,
                        null,
                        Array.Empty<StatementDraftEntryDto>(),
                        null,
                        null));
                apiMock
                    .Setup(x => x.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new AccountDto(accountId, "Girokonto", AccountType.Giro, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));
                apiMock
                    .Setup(x => x.GetSavingsPlanLinksAsync(accountId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(Array.Empty<Guid>());
            });

        var field = CardFieldOf(vm, "Card_Caption_StatementDrafts_SavingsPlan");
        Assert.True(field.Editable);
        vm.ValidateLookupField(field, new BaseViewModel.LookupItem(pendingPlanId, "Plan B"));

        var events = CaptureUiActions(vm);
        var action = FindLinkedAction(vm, "OpenSavingsPlan");
        Assert.False(action.Disabled);
        await action.Callback!();

        var evt = Assert.Single(events);
        Assert.Equal("OpenPostings", evt.Action);
        Assert.StartsWith($"card/savings-plans/{pendingPlanId}", evt.Payload);
    }

    /// <summary>
    /// An unsaved security selection wins over the persisted entry security. The security field is
    /// only editable when the entry's contact is the bank contact of the detected account, so the
    /// seed sets the entry's contact to the draft's bank contact and mocks a detected account with
    /// security processing enabled.
    /// </summary>
    [Fact]
    public async Task OpenSecurity_UsesEffectiveId_FromPendingLookup()
    {
        var bankContactId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var persistedSecurityId = Guid.NewGuid();
        var pendingSecurityId = Guid.NewGuid();
        var vm = await CreateLoadedEntryCardAsync(
            Entry(Guid.NewGuid(), contactId: bankContactId, securityId: persistedSecurityId),
            bankContactId: bankContactId,
            configureApi: apiMock =>
            {
                apiMock
                    .Setup(x => x.Contacts_GetAsync(bankContactId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new ContactDto(bankContactId, "Bank", ContactType.Bank, null, null, false, null));
                apiMock
                    .Setup(x => x.StatementDrafts_GetAsync(Guid.Empty, true, null, null, null, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new StatementDraftDetailDto(
                        Guid.Empty,
                        "statement.csv",
                        null,
                        accountId,
                        StatementDraftStatus.Draft,
                        0m,
                        false,
                        null,
                        null,
                        null,
                        null,
                        Array.Empty<StatementDraftEntryDto>(),
                        null,
                        null));
                apiMock
                    .Setup(x => x.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new AccountDto(accountId, "Girokonto", AccountType.Giro, null, 0m, bankContactId, null, SavingsPlanExpectation.None, true));
                apiMock
                    .Setup(x => x.GetSavingsPlanLinksAsync(accountId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(Array.Empty<Guid>());
            });

        var field = CardFieldOf(vm, "Card_Caption_StatementDrafts_Security");
        Assert.True(field.Editable);
        vm.ValidateLookupField(field, new BaseViewModel.LookupItem(pendingSecurityId, "Wertpapier B"));

        var events = CaptureUiActions(vm);
        var action = FindLinkedAction(vm, "OpenSecurity");
        Assert.False(action.Disabled);
        await action.Callback!();

        var evt = Assert.Single(events);
        Assert.Equal("OpenPostings", evt.Action);
        Assert.StartsWith($"card/securities/{pendingSecurityId}", evt.Payload);
    }

    /// <summary>
    /// Without any effective link (entry has no contact, savings plan or security) all three
    /// linked actions render disabled.
    /// </summary>
    [Fact]
    public async Task LinkedActions_Disabled_WhenNoEffectiveValue()
    {
        var vm = await CreateLoadedEntryCardAsync(Entry(Guid.NewGuid()));

        Assert.True(FindLinkedAction(vm, "OpenContact").Disabled);
        Assert.True(FindLinkedAction(vm, "OpenSavingsPlan").Disabled);
        Assert.True(FindLinkedAction(vm, "OpenSecurity").Disabled);
    }

    /// <summary>
    /// With persisted links the three linked actions are enabled and navigate to the persisted ids.
    /// </summary>
    [Fact]
    public async Task LinkedActions_Enabled_WithPersistedLinks()
    {
        var contactId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        var securityId = Guid.NewGuid();
        var vm = await CreateLoadedEntryCardAsync(Entry(Guid.NewGuid(), contactId, planId, securityId));

        Assert.False(FindLinkedAction(vm, "OpenContact").Disabled);
        Assert.False(FindLinkedAction(vm, "OpenSavingsPlan").Disabled);
        Assert.False(FindLinkedAction(vm, "OpenSecurity").Disabled);
    }
}
