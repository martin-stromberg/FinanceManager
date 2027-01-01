using FinanceManager.Shared;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.ViewModels.Postings;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web.ViewModels.Postings.Common;

/// <summary>
/// Covers propagation of postings-list load failures into the generic list error state.
/// </summary>
public sealed class BasePostingsListViewModelTests_LoadError
{
    /// <summary>
    /// A failed postings query is surfaced as a reachable load-error state instead of a silent empty list.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ApiFailure_SetsLoadErrorState()
    {
        var accountId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(
                accountId,
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<string?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("load failed"));
        var vm = new AccountPostingsListViewModel(ViewModelTestServices.Create(apiMock.Object), accountId);

        await vm.InitializeAsync();

        Assert.True(vm.HasLoadError);
        Assert.Equal("Err_TestLoad", vm.LastErrorCode);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }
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
    /// An empty but successful first page is a valid result and must not be confused with a load failure.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_EmptySuccess_DoesNotSetLoadError()
    {
        var accountId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, It.IsAny<string?>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PostingServiceDto>());
        var vm = new AccountPostingsListViewModel(ViewModelTestServices.Create(apiMock.Object), accountId);

        await vm.InitializeAsync();

        Assert.False(vm.HasLoadError);
        Assert.False(vm.HasLoadMoreError);
        Assert.Null(vm.LastError);
        Assert.Empty(vm.Items);
        Assert.False(vm.CanLoadMore);
    }

    /// <summary>
    /// A successful empty reload removes previously loaded items and clears a previous error state completely.
    /// </summary>
    [Fact]
    public async Task LoadAsync_EmptyReloadAfterContentAndFailure_ClearsItemsAndErrorState()
    {
        var accountId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .SetupSequence(x => x.Postings_GetAccountAsync(accountId, 0, 50, It.IsAny<string?>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Posting("initial") })
            .ThrowsAsync(new HttpRequestException("load failed"))
            .ReturnsAsync(Array.Empty<PostingServiceDto>());
        var vm = new AccountPostingsListViewModel(ViewModelTestServices.Create(apiMock.Object), accountId);

        await vm.LoadAsync();
        Assert.Single(vm.Items);
        await vm.LoadAsync();
        Assert.True(vm.HasLoadError);

        await vm.LoadAsync();

        Assert.False(vm.HasLoadError);
        Assert.False(vm.HasLoadMoreError);
        Assert.Null(vm.LastError);
        Assert.Empty(vm.Items);
    }

    /// <summary>
    /// A page-two failure keeps the already loaded first page visible, exposes a subsequent-page error
    /// instead of end-of-list, and can be retried against the same page cursor.
    /// </summary>
    [Fact]
    public async Task LoadMoreAsync_PageTwoFailureWithPartialData_IsVisibleAndRetryable()
    {
        var accountId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, It.IsAny<string?>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, 50).Select(i => Posting($"initial-{i}")).ToList());
        apiMock
            .SetupSequence(x => x.Postings_GetAccountAsync(accountId, 50, 50, It.IsAny<string?>(), null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("load failed"))
            .ReturnsAsync(new[] { Posting("page-two") });
        var vm = new AccountPostingsListViewModel(ViewModelTestServices.Create(apiMock.Object), accountId);
        await vm.InitializeAsync();

        await vm.LoadMoreAsync();

        Assert.Equal(50, vm.Items.Count);
        Assert.False(vm.HasLoadError);
        Assert.True(vm.HasLoadMoreError);
        Assert.True(vm.CanLoadMore);

        await vm.LoadMoreAsync();

        Assert.False(vm.HasLoadMoreError);
        Assert.Equal(51, vm.Items.Count);
        Assert.Equal("page-two", vm.Items[50].Subject);
    }

}
