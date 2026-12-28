using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers the cancellation contract of multi-file statement-draft uploads.
/// </summary>
public sealed class StatementDraftsListViewModelUploadCancellationTests
{
    private static StatementDraftsListViewModel CreateViewModel(Mock<IApiClient> apiMock)
        => new(ViewModelTestServices.Create(apiMock.Object));

    /// <summary>
    /// An already cancelled batch token throws before the first file instead of returning a partial upload result.
    /// </summary>
    [Fact]
    public async Task UploadFilesAsync_PreCanceledToken_ThrowsWithoutUploading()
    {
        var apiMock = new Mock<IApiClient>();
        var vm = CreateViewModel(apiMock);
        var uploadVm = (IUploadFilesViewModel)vm;
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "cancelled.pdf") }, cts.Token));

        apiMock.Verify(
            x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.False(vm.UploadInProgress);
        Assert.Null(vm.CurrentFileName);
    }

    /// <summary>
    /// Cancellation raised by an in-flight single-file upload is propagated to the batch caller instead of
    /// being converted into a regular failed upload result.
    /// </summary>
    [Fact]
    public async Task UploadFilesAsync_InFlightCancellation_PropagatesOperationCanceledException()
    {
        var apiMock = new Mock<IApiClient>();
        using var cts = new CancellationTokenSource();
        apiMock
            .Setup(x => x.StatementDrafts_UploadAsync(It.IsAny<Stream>(), "inflight.pdf", It.IsAny<CancellationToken>()))
            .Returns((Stream _, string _, CancellationToken ct) =>
            {
                cts.Cancel();
                return Task.FromCanceled<StatementDraftUploadResult?>(ct);
            });
        var vm = CreateViewModel(apiMock);
        var uploadVm = (IUploadFilesViewModel)vm;
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => uploadVm.UploadFilesAsync("statementdraft", new[] { ((Stream)stream, "inflight.pdf") }, cts.Token));

        Assert.False(vm.UploadInProgress);
        Assert.Null(vm.CurrentFileName);
    }
}
