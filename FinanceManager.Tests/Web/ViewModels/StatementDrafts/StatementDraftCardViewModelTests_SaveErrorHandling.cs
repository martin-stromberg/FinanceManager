using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.StatementDrafts;

/// <summary>
/// Covers localized user-facing error handling when saving the account assignment or description
/// of a statement draft.
/// </summary>
public sealed class StatementDraftCardViewModelTests_SaveErrorHandling
{
    private const string AssignedAccountKey = "Card_Caption_StatementDrafts_AssignedAccount";

    private static (StatementDraftCardViewModel Vm, Mock<IApiClient> ApiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PagesStringLocalizer());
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

    private static async Task<(StatementDraftCardViewModel Vm, Mock<IApiClient> ApiMock, Guid DraftId, Guid AccountId)> CreatePendingNewDraftAsync()
    {
        var draftId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        await vm.LoadAsync(Guid.Empty);
        var accountField = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == AssignedAccountKey);
        vm.ValidateLookupField(accountField, new BaseViewModel.LookupItem(accountId, "Main account"));
        return (vm, apiMock, draftId, accountId);
    }

    private static void AssertLocalizedError(StatementDraftCardViewModel vm, string expectedKey)
    {
        var expected = new PagesStringLocalizer()[expectedKey];
        Assert.False(expected.ResourceNotFound);
        Assert.Equal(expectedKey, vm.LastErrorCode);
        Assert.Equal(expected.Value, vm.LastError);
        Assert.NotEqual(expectedKey, vm.LastError);
    }

    /// <summary>
    /// A failed empty-draft creation uses the localized create-operation resource instead of the
    /// former hardcoded English fallback.
    /// </summary>
    [Fact]
    public async Task SaveAsync_CreateReturnsNull_UsesLocalizedCreateError()
    {
        var (vm, apiMock, _, _) = await CreatePendingNewDraftAsync();
        apiMock.Setup(x => x.StatementDrafts_CreateAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftDetailDto?)null);

        var saved = await vm.SaveAsync();

        Assert.False(saved);
        AssertLocalizedError(vm, "Error_StatementDraftCreateFailed");
        Assert.DoesNotContain("Failed to create draft", vm.LastError, StringComparison.Ordinal);
    }

    /// <summary>
    /// A vanished or rejected account assignment uses the localized assignment resource instead of
    /// the former hardcoded English fallback.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SetAccountReturnsNull_UsesLocalizedAssignmentError()
    {
        var (vm, apiMock, draftId, accountId) = await CreatePendingNewDraftAsync();
        apiMock.Setup(x => x.StatementDrafts_CreateAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId));
        apiMock.Setup(x => x.StatementDrafts_SetAccountAsync(draftId, accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftDetailDto?)null);

        var saved = await vm.SaveAsync();

        Assert.False(saved);
        AssertLocalizedError(vm, "Error_StatementDraftAssignAccountFailed");
        Assert.DoesNotContain("Failed to set account", vm.LastError, StringComparison.Ordinal);
    }

    /// <summary>
    /// A vanished draft while saving the generated description uses the localized description-save
    /// resource instead of the former hardcoded English fallback.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SetDescriptionReturnsNull_UsesLocalizedDescriptionError()
    {
        var (vm, apiMock, draftId, accountId) = await CreatePendingNewDraftAsync();
        var created = Draft(draftId);
        var withAccount = created with { DetectedAccountId = accountId };
        apiMock.Setup(x => x.StatementDrafts_CreateAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);
        apiMock.Setup(x => x.StatementDrafts_SetAccountAsync(draftId, accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(withAccount);
        apiMock.Setup(x => x.StatementDrafts_SetDescriptionAsync(draftId, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftDetailDto?)null);

        var saved = await vm.SaveAsync();

        Assert.False(saved);
        AssertLocalizedError(vm, "Error_StatementDraftSaveDescriptionFailed");
        Assert.DoesNotContain("Failed to set description", vm.LastError, StringComparison.Ordinal);
    }

    /// <summary>
    /// An unstructured transport or server exception while assigning the account is converted to the
    /// localized unhandled-error resource and never exposes the raw HTTP exception text.
    /// </summary>
    [Fact]
    public async Task SaveAsync_SetAccountThrowsWithoutStructuredError_UsesLocalizedUnhandledError()
    {
        var (vm, apiMock, draftId, accountId) = await CreatePendingNewDraftAsync();
        apiMock.Setup(x => x.StatementDrafts_CreateAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId));
        apiMock.Setup(x => x.StatementDrafts_SetAccountAsync(draftId, accountId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 500 (Internal Server Error)."));

        var saved = await vm.SaveAsync();

        Assert.False(saved);
        AssertLocalizedError(vm, "Error_Unhandled");
        Assert.DoesNotContain("Response status code", vm.LastError, StringComparison.Ordinal);
    }
}
