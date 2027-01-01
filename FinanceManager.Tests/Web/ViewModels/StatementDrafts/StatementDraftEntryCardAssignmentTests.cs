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

namespace FinanceManager.Tests.Web.ViewModels.StatementDrafts;

/// <summary>Verifies assignment candidates passed to the existing overlay.</summary>
public sealed class StatementDraftEntryCardAssignmentTests
{
    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        // fixed values for keys whose real resource text carries format placeholders — echoing the
        // key would swallow the formatted arguments and weaken the detail-line assertions.
        private static readonly IReadOnlyDictionary<string, string> FixedValues = new Dictionary<string, string>
        {
            ["Lookup_ContactCandidate_MatchAlias"] = "alias match: {0}"
        };

        public LocalizedString this[string name] => new(name, FixedValues.TryGetValue(name, out var v) ? v : name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(this[name].Value, arguments));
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
        Action<Mock<IApiClient>>? configureApi = null,
        IReadOnlyList<ContactCandidateDto>? contactCandidates = null)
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
                bankContactId)
            { ContactCandidates = contactCandidates ?? Array.Empty<ContactCandidateDto>() });
        configureApi?.Invoke(apiMock);
        services.AddSingleton(apiMock.Object);

        var vm = new StatementDraftEntryCardViewModel(services.BuildServiceProvider());
        await vm.LoadAsync(entry.Id);
        return vm;
    }

    /// <summary>Account-assigned credit card statements remain available for indirect booking.</summary>
    [Fact]
    public async Task AssignStatement_ShouldOfferCreditCardDraft_WhenAccountIsAssigned()
    {
        var contactId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var creditCardDraftId = Guid.Parse("20000000-0000-0000-0000-000000000001");
        var creditCardAccountId = Guid.Parse("30000000-0000-0000-0000-000000000001");
        var vm = await CreateLoadedEntryCardAsync(Entry(Guid.Parse("40000000-0000-0000-0000-000000000001"), contactId),
            configureApi: api =>
            {
                api.Setup(x => x.Contacts_GetAsync(contactId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new ContactDto(contactId, "Card provider", ContactType.Bank, null, null, true, null));
                api.Setup(x => x.GetAccountAsync(creditCardAccountId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new AccountDto(creditCardAccountId, "Credit card", AccountType.CreditCard, null, 0m, Guid.Empty, null, SavingsPlanExpectation.None, true));
                api.Setup(x => x.StatementDrafts_GetAssignmentCandidatesAsync(Guid.Empty, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new[] { new StatementDraftAssignmentCandidateDto(creditCardDraftId, "credit-card.csv") });
            });
        BaseViewModel.UiOverlaySpec? overlay = null;
        vm.UiActionRequested += (_, args) => overlay = args?.PayloadObject as BaseViewModel.UiOverlaySpec;
        var action = vm.GetRibbonRegisters(new DummyLocalizer())!
            .SelectMany(register => register.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(tab => tab.Items ?? Enumerable.Empty<UiRibbonAction>()).Single(item => item.Id == "AssignStatement");

        await action.Callback!();

        Assert.NotNull(overlay);
        var candidates = Assert.IsAssignableFrom<IEnumerable<BaseViewModel.LookupItem>>(overlay.Parameters!["Candidates"]);
        Assert.Contains(candidates, candidate => candidate.Key == creditCardDraftId);
    }
}


