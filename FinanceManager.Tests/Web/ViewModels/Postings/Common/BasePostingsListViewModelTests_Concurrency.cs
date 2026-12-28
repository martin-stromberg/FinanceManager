using FinanceManager.Shared;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.ViewModels.Postings;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.Postings.Common;

/// <summary>
/// Covers generation handling of overlapping first-page loads in postings lists.
/// </summary>
public sealed class BasePostingsListViewModelTests_Concurrency
{
    private static PostingServiceDto Posting(string subject)
        => new(
            Id: Guid.NewGuid(),
            BookingDate: new DateTime(2026, 7, 20),
            ValutaDate: new DateTime(2026, 7, 20),
            Amount: 12.34m,
            Kind: PostingKind.Bank,
            AccountId: Guid.NewGuid(),
            ContactId: null,
            SavingsPlanId: null,
            SecurityId: null,
            SourceId: Guid.NewGuid(),
            Subject: subject,
            RecipientName: "Recipient",
            Description: null,
            SecuritySubType: null,
            Quantity: null,
            GroupId: Guid.NewGuid(),
            LinkedPostingId: null,
            LinkedPostingKind: null,
            LinkedPostingAccountId: null,
            LinkedPostingAccountSymbolAttachmentId: null,
            LinkedPostingAccountName: null,
            BankPostingAccountId: null,
            BankPostingAccountSymbolAttachmentId: null,
            BankPostingAccountName: null,
            IsReversed: false,
            IsReversal: false,
            ReversedByPostingId: null,
            ReversalForPostingId: null);

    /// <summary>
    /// When two first-page loads overlap, the response of the superseded load must not clear or replace
    /// the result of the newer load, regardless of the order in which the server responses arrive.
    /// </summary>
    [Fact]
    public async Task LoadAsync_OverlappingFirstPageLoads_KeepsNewestResponse()
    {
        var accountId = Guid.NewGuid();
        var oldCompletion = new TaskCompletionSource<IReadOnlyList<PostingServiceDto>?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var newCompletion = new TaskCompletionSource<IReadOnlyList<PostingServiceDto>?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var oldRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var newRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, "old", null, null, It.IsAny<CancellationToken>()))
            .Callback(() => oldRequested.TrySetResult())
            .Returns(oldCompletion.Task);
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, "new", null, null, It.IsAny<CancellationToken>()))
            .Callback(() => newRequested.TrySetResult())
            .Returns(newCompletion.Task);
        var vm = new AccountPostingsListViewModel(ViewModelTestServices.Create(apiMock.Object), accountId);

        vm.SetSearch("old");
        var oldLoad = vm.LoadAsync();
        await oldRequested.Task;
        vm.SetSearch("new");
        var newLoad = vm.LoadAsync();
        await newRequested.Task;

        newCompletion.SetResult(new[] { Posting("new-result") });
        await newLoad;
        oldCompletion.SetResult(new[] { Posting("old-result") });
        await oldLoad;

        var item = Assert.Single(vm.Items);
        Assert.Equal("new-result", item.Subject);
    }
    /// <summary>
    /// A page-two response that was already in flight when a newer first-page search started belongs to the
    /// superseded generation and must not append its items to the newer result list.
    /// </summary>
    [Fact]
    public async Task LoadMoreAsync_ResponseSupersededByFirstPageReload_IsDiscarded()
    {
        var accountId = Guid.NewGuid();
        var moreCompletion = new TaskCompletionSource<IReadOnlyList<PostingServiceDto>?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var moreRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, "", null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, 50).Select(i => Posting($"initial-{i}")).ToList());
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 50, 50, "", null, null, It.IsAny<CancellationToken>()))
            .Callback(() => moreRequested.TrySetResult())
            .Returns(moreCompletion.Task);
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, "new", null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Posting("new-result") });
        var vm = new AccountPostingsListViewModel(ViewModelTestServices.Create(apiMock.Object), accountId);

        await vm.LoadAsync();
        var loadMore = vm.LoadMoreAsync();
        await moreRequested.Task;
        vm.SetSearch("new");
        await vm.LoadAsync();

        moreCompletion.SetResult(new[] { Posting("stale-page-two") });
        await loadMore;

        var item = Assert.Single(vm.Items);
        Assert.Equal("new-result", item.Subject);
    }

    /// <summary>
    /// While a first-page reload is in flight, infinite-scroll triggers must not start another page load
    /// against the mutable paging state of that reload.
    /// </summary>
    [Fact]
    public async Task LoadMoreAsync_DuringFirstPageReload_DoesNotStartPageLoad()
    {
        var accountId = Guid.NewGuid();
        var reloadCompletion = new TaskCompletionSource<IReadOnlyList<PostingServiceDto>?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reloadRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, "", null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, 50).Select(i => Posting($"initial-{i}")).ToList());
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, "new", null, null, It.IsAny<CancellationToken>()))
            .Callback(() => reloadRequested.TrySetResult())
            .Returns(reloadCompletion.Task);
        var vm = new AccountPostingsListViewModel(ViewModelTestServices.Create(apiMock.Object), accountId);

        await vm.LoadAsync();
        vm.SetSearch("new");
        var reload = vm.LoadAsync();
        await reloadRequested.Task;

        await vm.LoadMoreAsync();

        apiMock.Verify(
            x => x.Postings_GetAccountAsync(accountId, It.IsAny<int>(), 50, "new", null, null, It.IsAny<CancellationToken>()),
            Times.Once);
        reloadCompletion.SetResult(new[] { Posting("new-result") });
        await reload;
    }

}
