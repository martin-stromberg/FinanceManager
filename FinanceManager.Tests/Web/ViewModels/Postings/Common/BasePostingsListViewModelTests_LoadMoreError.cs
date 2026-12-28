using FinanceManager.Shared;
using FinanceManager.Tests.TestHelpers;
using FinanceManager.Web.ViewModels.Postings;
using Moq;

namespace FinanceManager.Tests.Web.ViewModels.Postings.Common;

/// <summary>
/// Covers visibility and retryability of failures while loading a later postings page.
/// </summary>
public sealed class BasePostingsListViewModelTests_LoadMoreError
{
    private static IReadOnlyList<PostingServiceDto> Postings(int count)
        => Enumerable.Range(0, count)
            .Select(i => new PostingServiceDto(
                Id: Guid.NewGuid(),
                BookingDate: new DateTime(2026, 7, 20),
                ValutaDate: new DateTime(2026, 7, 20),
                Amount: 100 + i,
                Kind: PostingKind.Bank,
                AccountId: Guid.NewGuid(),
                ContactId: null,
                SavingsPlanId: null,
                SecurityId: null,
                SourceId: Guid.NewGuid(),
                Subject: $"S{i}",
                RecipientName: $"R{i}",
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
                ReversalForPostingId: null))
            .ToList();

    /// <summary>
    /// A failure on page two must neither discard the already loaded first page nor make that page look
    /// complete: the failed page remains retryable instead of turning into the end-of-list state.
    /// </summary>
    [Fact]
    public async Task LoadMoreAsync_PageTwoFailure_KeepsPartialItemsAndPageRetryable()
    {
        var accountId = Guid.NewGuid();
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_TestLoad");
        apiMock.SetupGet(x => x.LastError).Returns("load failed");
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 0, 50, It.IsAny<string?>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Postings(50));
        apiMock
            .Setup(x => x.Postings_GetAccountAsync(accountId, 50, 50, It.IsAny<string?>(), null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("page two failed"));
        var vm = new AccountPostingsListViewModel(ViewModelTestServices.Create(apiMock.Object), accountId);

        await vm.LoadAsync();
        await vm.LoadMoreAsync();

        Assert.Equal(50, vm.Items.Count);
        Assert.True(vm.CanLoadMore);
        Assert.Equal("Err_TestLoad", vm.LastErrorCode);
    }
}
