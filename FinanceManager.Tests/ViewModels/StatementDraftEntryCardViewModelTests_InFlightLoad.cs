using FinanceManager.Shared;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers generation handling of overlapping entry loads during fast previous/next navigation.
/// </summary>
public sealed class StatementDraftEntryCardViewModelTests_InFlightLoad
{
    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private static StatementDraftEntryDto Entry(Guid id, string subject)
        => new(
            id,
            1,
            new DateTime(2026, 7, 20),
            new DateTime(2026, 7, 20),
            12.34m,
            "EUR",
            subject,
            "Recipient",
            "Description",
            false,
            false,
            StatementDraftEntryStatus.Open,
            null,
            null,
            false,
            null,
            null,
            null,
            null,
            null,
            null);

    private static StatementDraftEntryDetailDto Detail(Guid draftId, StatementDraftEntryDto entry)
        => new(
            draftId,
            "statement.csv",
            entry,
            null,
            null,
            null,
            null,
            null,
            null,
            false);

    /// <summary>
    /// The slower response of a superseded entry navigation must not overwrite the entry that was
    /// requested later and has already been displayed.
    /// </summary>
    [Fact]
    public async Task LoadAsync_OverlappingEntryLoads_KeepsNewestEntry()
    {
        var draftId = Guid.Empty;
        var entryA = Entry(Guid.NewGuid(), "initial");
        var entryB = Entry(Guid.NewGuid(), "older-navigation");
        var entryC = Entry(Guid.NewGuid(), "newer-navigation");
        var completionB = new TaskCompletionSource<StatementDraftEntryDetailDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var completionC = new TaskCompletionSource<StatementDraftEntryDetailDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requestedB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requestedC = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryA.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Detail(draftId, entryA));
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryB.Id, It.IsAny<CancellationToken>()))
            .Callback(() => requestedB.TrySetResult())
            .Returns(completionB.Task);
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryC.Id, It.IsAny<CancellationToken>()))
            .Callback(() => requestedC.TrySetResult())
            .Returns(completionC.Task);
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        services.AddSingleton(apiMock.Object);
        var vm = new StatementDraftEntryCardViewModel(services.BuildServiceProvider());
        await vm.LoadAsync(entryA.Id);

        var loadB = vm.LoadAsync(entryB.Id);
        await requestedB.Task;
        var loadC = vm.LoadAsync(entryC.Id);
        await requestedC.Task;

        completionC.SetResult(Detail(draftId, entryC));
        await loadC;
        completionB.SetResult(Detail(draftId, entryB));
        await loadB;

        Assert.Equal(entryC.Id, vm.EntryId);
        Assert.Equal(entryC.Id, vm.Entry?.Id);
        Assert.Equal("newer-navigation", vm.Entry?.Subject);
    }
    /// <summary>
    /// An error/null response belonging to a superseded navigation must not clear the newer entry or
    /// replace the newer navigation state with the stale error.
    /// </summary>
    [Fact]
    public async Task LoadAsync_StaleErrorAfterNewerNavigation_IsIgnored()
    {
        var draftId = Guid.Empty;
        var entryA = Entry(Guid.NewGuid(), "initial");
        var entryB = Entry(Guid.NewGuid(), "failing-navigation");
        var entryC = Entry(Guid.NewGuid(), "newer-navigation");
        var completionB = new TaskCompletionSource<StatementDraftEntryDetailDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requestedB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var apiMock = new Mock<IApiClient>();
        apiMock.SetupGet(x => x.LastErrorCode).Returns("Err_StaleLoad");
        apiMock.SetupGet(x => x.LastError).Returns("stale failure");
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryA.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Detail(draftId, entryA));
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryB.Id, It.IsAny<CancellationToken>()))
            .Callback(() => requestedB.TrySetResult())
            .Returns(completionB.Task);
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryC.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Detail(draftId, entryC));
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        services.AddSingleton(apiMock.Object);
        var vm = new StatementDraftEntryCardViewModel(services.BuildServiceProvider());
        await vm.LoadAsync(entryA.Id);

        var loadB = vm.LoadAsync(entryB.Id);
        await requestedB.Task;
        await vm.LoadAsync(entryC.Id);
        completionB.SetResult(null);
        await loadB;

        Assert.Equal(entryC.Id, vm.EntryId);
        Assert.Equal(entryC.Id, vm.Entry?.Id);
        Assert.Null(vm.LastError);
        Assert.Null(vm.LastErrorCode);
    }

}
