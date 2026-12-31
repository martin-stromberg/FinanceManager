using System.Globalization;
using System.Resources;
using FinanceManager.Application.Accounts;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web.ViewModels.StatementDrafts;

/// <summary>
/// Covers assignment of the statement-draft bank account when the user types plain text into the
/// lookup instead of clicking a result: unique exact account-name/IBAN matches are resolved, while
/// unknown or ambiguous text remains an explicit, localized non-selection.
/// </summary>
public sealed class StatementDraftCardViewModelTests_AccountSelection
{
    private const string AssignedAccountKey = "Card_Caption_StatementDrafts_AssignedAccount";
    private const string AccountSelectionRequiredKey = "Error_StatementDraftAccountRequired";

    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(CultureInfo culture) => this;
    }

    private static (StatementDraftCardViewModel Vm, Mock<IApiClient> ApiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        return (new StatementDraftCardViewModel(services.BuildServiceProvider()), apiMock);
    }

    private static StatementDraftDetailDto Draft(Guid draftId, Guid? detectedAccountId = null)
        => new(
            draftId,
            "statement.csv",
            null,
            detectedAccountId,
            StatementDraftStatus.Draft,
            0m,
            false,
            null,
            null,
            null,
            null,
            Array.Empty<StatementDraftEntryDto>(),
            null,
            null);

    private static AccountDto Account(Guid id, string name, string? iban)
        => new(
            id,
            name,
            AccountType.Giro,
            iban,
            0m,
            Guid.NewGuid(),
            null,
            SavingsPlanExpectation.Optional,
            true);

    private static void SetupSuccessfulNewDraftSave(Mock<IApiClient> apiMock, Guid draftId, Guid accountId)
    {
        var created = Draft(draftId);
        var withAccount = created with { DetectedAccountId = accountId };
        apiMock
            .Setup(x => x.StatementDrafts_CreateAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);
        apiMock
            .Setup(x => x.StatementDrafts_SetAccountAsync(draftId, accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(withAccount);
        apiMock
            .Setup(x => x.StatementDrafts_SetDescriptionAsync(draftId, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(withAccount);
    }

    /// <summary>
    /// An exactly typed account name is resolved through the server-side account search and saved
    /// as if the user had clicked the corresponding lookup item.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ShouldAssignAccount_WhenPendingTextExactlyMatchesAccountName()
    {
        var draftId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var exact = Account(accountId, "Zielkonto", "DE021234567890");
        var similar = Account(Guid.NewGuid(), "Zielkonto Sparkasse", "DE029999999999");
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.GetAccountsAsync(0, 200, null, "zielkonto", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { exact, similar });
        SetupSuccessfulNewDraftSave(apiMock, draftId, accountId);
        await vm.LoadAsync(Guid.Empty);
        var accountField = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == AssignedAccountKey);
        vm.ValidateFieldValue(accountField, "zielkonto");

        var saved = await vm.SaveAsync();

        Assert.True(saved);
        apiMock.Verify(x => x.StatementDrafts_SetAccountAsync(draftId, accountId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// An exactly typed IBAN is resolved independent of casing, spaces and hyphens, matching the
    /// server-side normalized IBAN search contract.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ShouldAssignAccount_WhenPendingTextExactlyMatchesNormalizedIban()
    {
        var draftId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        const string typedIban = "de12 3456-7890";
        var exact = Account(accountId, "Rücklage", "DE1234567890");
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.GetAccountsAsync(0, 200, null, typedIban, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { exact });
        SetupSuccessfulNewDraftSave(apiMock, draftId, accountId);
        await vm.LoadAsync(Guid.Empty);
        var accountField = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == AssignedAccountKey);
        vm.ValidateFieldValue(accountField, typedIban);

        var saved = await vm.SaveAsync();

        Assert.True(saved);
        apiMock.Verify(x => x.StatementDrafts_SetAccountAsync(draftId, accountId, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Unknown free text is not silently discarded or saved as a draft without an account; the save
    /// stops before draft creation and reports the localized mandatory-selection error key.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ShouldRejectPendingText_WhenNoExactAccountMatches()
    {
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.GetAccountsAsync(0, 200, null, "unbekannt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountDto>());
        await vm.LoadAsync(Guid.Empty);
        var accountField = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == AssignedAccountKey);
        vm.ValidateFieldValue(accountField, "unbekannt");

        var saved = await vm.SaveAsync();

        Assert.False(saved);
        Assert.Equal(AccountSelectionRequiredKey, vm.LastErrorCode);
        Assert.Equal(AccountSelectionRequiredKey, vm.LastError);
        Assert.NotEqual("No account selected", vm.LastError);
        apiMock.Verify(x => x.StatementDrafts_CreateAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// A free-text value matching multiple accounts exactly is ambiguous and therefore remains a
    /// non-selection instead of picking an arbitrary account.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ShouldRejectPendingText_WhenExactAccountNameIsAmbiguous()
    {
        var first = Account(Guid.NewGuid(), "Zielkonto", "DE021111111111");
        var second = Account(Guid.NewGuid(), "Zielkonto", "DE022222222222");
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.GetAccountsAsync(0, 200, null, "zielkonto", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { first, second });
        await vm.LoadAsync(Guid.Empty);
        var accountField = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == AssignedAccountKey);
        vm.ValidateFieldValue(accountField, "zielkonto");

        var saved = await vm.SaveAsync();

        Assert.False(saved);
        Assert.Equal(AccountSelectionRequiredKey, vm.LastErrorCode);
        apiMock.Verify(x => x.StatementDrafts_CreateAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Overlong free text stays a non-selection locally instead of surfacing the account search
    /// API's technical length-validation error during save.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ShouldRejectPendingText_WhenSearchTextExceedsServerLimit()
    {
        var (vm, apiMock) = CreateVm();
        var overlongText = new string('x', AccountSearchText.MaxLength + 1);
        await vm.LoadAsync(Guid.Empty);
        var accountField = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == AssignedAccountKey);
        vm.ValidateFieldValue(accountField, overlongText);

        var saved = await vm.SaveAsync();

        Assert.False(saved);
        Assert.Equal(AccountSelectionRequiredKey, vm.LastErrorCode);
        apiMock.Verify(x => x.GetAccountsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        apiMock.Verify(x => x.StatementDrafts_CreateAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// The mandatory-selection message exists as a real localized resource in German, English and
    /// the neutral fallback rather than being hardcoded in the view model.
    /// </summary>
    /// <param name="culture">Culture for which the resource is resolved; empty means neutral/invariant.</param>
    /// <param name="expectedFragment">Culture-specific fragment that must be present.</param>
    [Theory]
    [InlineData("de", "Trefferliste")]
    [InlineData("en", "search results")]
    [InlineData("", "search results")]
    public void AccountSelectionRequiredResource_ShouldExist_WhenResolvingSupportedCulture(string culture, string expectedFragment)
    {
        var resourceManager = new ResourceManager(typeof(FinanceManager.Web.Pages));
        var cultureInfo = string.IsNullOrEmpty(culture) ? CultureInfo.InvariantCulture : new CultureInfo(culture);

        var value = resourceManager.GetString(AccountSelectionRequiredKey, cultureInfo);

        Assert.False(string.IsNullOrWhiteSpace(value));
        Assert.NotEqual(AccountSelectionRequiredKey, value);
        Assert.Contains(expectedFragment, value, StringComparison.OrdinalIgnoreCase);
    }
}
