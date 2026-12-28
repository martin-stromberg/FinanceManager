using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Accounts;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.Accounts;

/// <summary>
/// Covers user-facing error handling of the account-card action that creates preliminary statement drafts.
/// </summary>
public sealed class BankAccountCardViewModelTests_PreliminaryDraft
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId => Guid.NewGuid();
        public string? PreferredLanguage => "de";
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
    }

    private sealed class DummyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private static (BankAccountCardViewModel Vm, Mock<IApiClient> ApiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PagesStringLocalizer());
        return (new BankAccountCardViewModel(services.BuildServiceProvider()), apiMock);
    }

    private static async Task<(BankAccountCardViewModel Vm, Mock<IApiClient> ApiMock, Guid AccountId)> CreateLoadedVmAsync()
    {
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock.Setup(a => a.GetAccountAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountDto(accountId, "Main", AccountType.Giro, null, 0m, Guid.Empty, null, SavingsPlanExpectation.Optional, true));
        apiMock.Setup(a => a.GetPostingRulesAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountPostingRuleDto>());

        await vm.InitializeAsync(accountId);
        return (vm, apiMock, accountId);
    }

    private static UiRibbonAction FindRibbonAction(BankAccountCardViewModel vm, string actionId)
        => vm.GetRibbonRegisters(new DummyLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items)
            .Single(a => a.Id == actionId);

    /// <summary>
    /// A vanished account is reported through the account-specific localized resource instead of the
    /// generic server text or the former hardcoded English fallback.
    /// </summary>
    [Fact]
    public async Task CreatePreliminaryDraft_NotFound_UsesLocalizedAccountNotFoundError()
    {
        var (vm, apiMock, accountId) = await CreateLoadedVmAsync();
        apiMock.Setup(a => a.StatementDrafts_CreatePreliminaryAsync(
                It.Is<CreatePreliminaryStatementDraftRequest>(r => r.AccountId == accountId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftDto?)null);
        apiMock.SetupGet(a => a.LastErrorCode).Returns("Err_NotFound");
        apiMock.SetupGet(a => a.LastError).Returns("Account not found");
        BaseViewModel.UiActionEventArgs? navigation = null;
        vm.UiActionRequested += (_, e) => navigation = e;

        var action = FindRibbonAction(vm, "CreatePreliminaryDraft");
        await action.Callback!();

        var expected = new PagesStringLocalizer()["Error_AccountNotFound"];
        Assert.False(expected.ResourceNotFound);
        Assert.Equal("Error_AccountNotFound", vm.LastErrorCode);
        Assert.Equal(expected.Value, vm.LastError);
        Assert.DoesNotContain("Create preliminary draft failed", vm.LastError, StringComparison.Ordinal);
        Assert.Null(navigation);
    }

    /// <summary>
    /// Transport and server exceptions are contained in the card action and surfaced through the
    /// localized unhandled-error resource rather than escaping as raw HTTP exception text.
    /// </summary>
    [Fact]
    public async Task CreatePreliminaryDraft_UnhandledApiFailure_UsesLocalizedUnhandledError()
    {
        var (vm, apiMock, accountId) = await CreateLoadedVmAsync();
        apiMock.Setup(a => a.StatementDrafts_CreatePreliminaryAsync(
                It.Is<CreatePreliminaryStatementDraftRequest>(r => r.AccountId == accountId),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 500 (Internal Server Error)."));
        BaseViewModel.UiActionEventArgs? navigation = null;
        vm.UiActionRequested += (_, e) => navigation = e;

        var action = FindRibbonAction(vm, "CreatePreliminaryDraft");
        await action.Callback!();

        var expected = new PagesStringLocalizer()["Error_Unhandled"];
        Assert.False(expected.ResourceNotFound);
        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.Equal(expected.Value, vm.LastError);
        Assert.DoesNotContain("Response status code", vm.LastError, StringComparison.Ordinal);
        Assert.Null(navigation);
    }
}
