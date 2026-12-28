using FinanceManager.Application;
using FinanceManager.Shared;
using FinanceManager.Web.Services;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.Postings.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Loading behavior of <see cref="PostingsCardViewModel"/> for unexpected API failures.
/// </summary>
public sealed class PostingsCardViewModelLoadTests
{
    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string? PreferredLanguage { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool IsAdmin { get; set; }
    }

    private static (PostingsCardViewModel vm, Mock<IApiClient> apiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PagesStringLocalizer());
        return (new PostingsCardViewModel(services.BuildServiceProvider()), apiMock);
    }

    private static PostingServiceDto BuildPostingDto(Guid id, bool isReversed = false, bool isReversal = false)
        => new(
            Id: id,
            BookingDate: new DateTime(2025, 1, 15),
            ValutaDate: new DateTime(2025, 1, 15),
            Amount: 100m,
            Kind: PostingKind.Bank,
            AccountId: Guid.NewGuid(),
            ContactId: null,
            SavingsPlanId: null,
            SecurityId: null,
            SourceId: Guid.NewGuid(),
            Subject: "Test Posting",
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
            IsReversed: isReversed,
            IsReversal: isReversal,
            ReversedByPostingId: isReversed ? Guid.NewGuid() : null,
            ReversalForPostingId: isReversal ? Guid.NewGuid() : null);

    /// <summary>
    /// An unexpected transport or server failure while loading the posting card uses the structured
    /// unhandled-error resource instead of exposing the raw HTTP exception text.
    /// </summary>
    [Fact]
    public async Task LoadAsync_UnhandledApiFailure_UsesUnhandledErrorCode()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentUserService>(new TestCurrentUserService());
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new PagesStringLocalizer());
        var vm = new PostingsCardViewModel(services.BuildServiceProvider());
        var postingId = Guid.NewGuid();
        apiMock
            .Setup(x => x.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 500 (Internal Server Error)."));

        await vm.LoadAsync(postingId);

        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.Equal(new PagesStringLocalizer()["Error_Unhandled"].Value, vm.LastError);
        Assert.False(vm.LastError?.Contains("Response status code", StringComparison.Ordinal) == true);
    }

    /// <summary>
    /// A vanished posting is shown through the localized not-found error instead of the raw English
    /// fallback text.
    /// </summary>
    [Fact]
    public async Task LoadAsync_MissingPosting_UsesLocalizedNotFoundError()
    {
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock
            .Setup(x => x.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PostingServiceDto?)null);

        await vm.LoadAsync(postingId);

        var expected = new PagesStringLocalizer()["Error_PostingNotFound"];
        Assert.False(expected.ResourceNotFound);
        Assert.Equal("Error_PostingNotFound", vm.LastErrorCode);
        Assert.Equal(expected.Value, vm.LastError);
        Assert.DoesNotContain("Posting not found", vm.LastError, StringComparison.Ordinal);
    }

    /// <summary>
    /// A reversal posting carries a localized reversal-posting flag on its card.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ReversalPosting_AddsReversalFlagField()
    {
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(x => x.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildPostingDto(postingId, isReversal: true));

        await vm.LoadAsync(postingId);

        var field = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == "Card_Caption_Posting_IsReversal");
        Assert.Equal(CardFieldKind.Boolean, field.Kind);
        Assert.True(field.BoolValue);
        Assert.False(new PagesStringLocalizer()["Card_Caption_Posting_IsReversal"].ResourceNotFound);
    }

    /// <summary>
    /// An already reversed posting carries a localized reversed flag on its card.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ReversedPosting_AddsReversedFlagField()
    {
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(x => x.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildPostingDto(postingId, isReversed: true));

        await vm.LoadAsync(postingId);

        var field = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == "Card_Caption_Posting_IsReversed");
        Assert.Equal(CardFieldKind.Boolean, field.Kind);
        Assert.True(field.BoolValue);
        Assert.False(new PagesStringLocalizer()["Card_Caption_Posting_IsReversed"].ResourceNotFound);
    }

    /// <summary>
    /// A normal posting does not receive reversal-state fields that would suggest a cancellation.
    /// </summary>
    [Fact]
    public async Task LoadAsync_NormalPosting_OmitsReversalStateFields()
    {
        var (vm, apiMock) = CreateVm();
        var postingId = Guid.NewGuid();
        apiMock.Setup(x => x.Postings_GetByIdAsync(postingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildPostingDto(postingId));

        await vm.LoadAsync(postingId);

        Assert.DoesNotContain(vm.CardRecord!.Fields, f => f.LabelKey == "Card_Caption_Posting_IsReversal");
        Assert.DoesNotContain(vm.CardRecord!.Fields, f => f.LabelKey == "Card_Caption_Posting_IsReversed");
    }
}
