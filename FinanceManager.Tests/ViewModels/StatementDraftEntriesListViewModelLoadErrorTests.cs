using FinanceManager.Shared;
using FinanceManager.Web;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers load-error reporting of the statement-draft entries list when the owning draft cannot be loaded.
/// </summary>
public sealed class StatementDraftEntriesListViewModelLoadErrorTests
{
    /// <summary>
    /// A failing draft load is surfaced as a list-load error with the unhandled-error fallback code and
    /// does not produce misleading empty entries as if the draft itself were empty.
    /// </summary>
    [Fact]
    public async Task LoadAsync_DraftLoadFails_ReportsLoadError()
    {
        var draftId = Guid.NewGuid();
        var services = new ServiceCollection();
        services.AddSingleton<IStringLocalizer<Pages>>(new PagesStringLocalizer());
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("draft load failed"));
        services.AddSingleton(apiMock.Object);
        var vm = new StatementDraftEntriesListViewModel(services.BuildServiceProvider(), draftId);

        await vm.LoadAsync();

        Assert.True(vm.HasLoadError);
        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(vm.LastError));
        Assert.Empty(vm.Items);
    }
}
