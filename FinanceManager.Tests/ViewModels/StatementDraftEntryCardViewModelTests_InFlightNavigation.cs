using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Statements;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Tests the stale-response handling of entry validation and booking when the user navigates while a request is in flight.
/// </summary>
public sealed class StatementDraftEntryCardViewModelTests_InFlightNavigation
{
    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager(Guid draftId)
        {
            Initialize("http://localhost/", $"http://localhost/card/statement-draft-entries?draftId={draftId}");
        }
    }

    private static StatementDraftEntryDto Entry(Guid id)
        => new(
            id,
            1,
            new DateTime(2026, 7, 20),
            new DateTime(2026, 7, 20),
            12.34m,
            "EUR",
            "Subject",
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

    private static StatementDraftEntryDetailDto Detail(
        Guid draftId,
        StatementDraftEntryDto entry,
        Guid? prevEntryId,
        Guid? nextEntryId,
        Guid? nextOpenEntryId)
        => new(
            draftId,
            "statement.csv",
            entry,
            prevEntryId,
            nextEntryId,
            nextOpenEntryId,
            null,
            null,
            null,
            false);

    private static DraftValidationResultDto EntryValidation(Guid draftId, Guid entryId)
        => new(
            draftId,
            true,
            new[]
            {
                new DraftValidationMessageDto("ENTRY_TEST", "Warning", "Validation_ENTRY_NO_CONTACT", draftId, entryId)
            });

    private static async Task<(StatementDraftEntryCardViewModel ViewModel, Mock<IApiClient> ApiMock, List<BaseViewModel.UiActionEventArgs> Events)> CreateHarnessAsync(
        Guid draftId,
        StatementDraftEntryDto entryA,
        StatementDraftEntryDto entryB,
        Guid? entryBNextEntryId,
        Action<Mock<IApiClient>> configureApi)
    {
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryA.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Detail(draftId, entryA, null, entryB.Id, entryB.Id));
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryB.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Detail(draftId, entryB, entryA.Id, entryBNextEntryId, entryBNextEntryId));
        configureApi(apiMock);

        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        services.AddSingleton<NavigationManager>(new TestNavigationManager(draftId));
        services.AddSingleton(apiMock.Object);
        var vm = new StatementDraftEntryCardViewModel(services.BuildServiceProvider());
        await vm.LoadAsync(entryA.Id);

        var events = new List<BaseViewModel.UiActionEventArgs>();
        vm.UiActionRequested += (_, e) =>
        {
            if (e != null)
            {
                events.Add(e);
            }
        };
        return (vm, apiMock, events);
    }

    private static bool IsValidationPanelEvent(BaseViewModel.UiActionEventArgs e)
        => e.Action == "EmbeddedPanel"
            && e.PayloadObject is BaseViewModel.EmbeddedPanelSpec spec
            && spec.ComponentType == typeof(FinanceManager.Web.Components.Shared.ValidationResultPanel);

    /// <summary>
    /// A validation response for the previous entry must not open its result panel on the entry loaded meanwhile.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ResponseAfterNavigation_DoesNotShowPanelOnNewEntry()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var entryA = Entry(Guid.NewGuid());
        var entryB = Entry(Guid.NewGuid());
        var validation = EntryValidation(draftId, entryA.Id);
        var completion = new TaskCompletionSource<DraftValidationResultDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IApiClient>? apiMock = null;
        var harness = await CreateHarnessAsync(
            draftId,
            entryA,
            entryB,
            null,
            mock =>
            {
                apiMock = mock;
                mock.Setup(x => x.StatementDrafts_ValidateEntryAsync(draftId, entryA.Id, It.IsAny<CancellationToken>()))
                    .Returns(completion.Task);
            });

        // Act
        var validationTask = harness.ViewModel.ValidateAsync();
        await harness.ViewModel.LoadAsync(entryB.Id);
        completion.SetResult(validation);
        var result = await validationTask;

        // Assert
        Assert.Same(validation, result);
        Assert.Equal(entryB.Id, harness.ViewModel.EntryId);
        Assert.DoesNotContain(harness.Events, IsValidationPanelEvent);
        apiMock!.Verify(x => x.StatementDrafts_ValidateEntryAsync(draftId, entryA.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// A warning response for the previous entry must neither show a proceed panel nor book the entry loaded meanwhile.
    /// </summary>
    [Fact]
    public async Task BookEntryAsync_WarningResponseAfterNavigation_DoesNotShowPanelOrBookNewEntry()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var entryA = Entry(Guid.NewGuid());
        var entryB = Entry(Guid.NewGuid());
        var validation = EntryValidation(draftId, entryA.Id);
        var warningBooking = new BookingResult(false, true, validation, null, null, null);
        var completion = new TaskCompletionSource<BookingResult?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var harness = await CreateHarnessAsync(
            draftId,
            entryA,
            entryB,
            null,
            mock => mock
                .Setup(x => x.StatementDrafts_BookEntryAsync(draftId, entryA.Id, false, It.IsAny<CancellationToken>()))
                .Returns(completion.Task));

        // Act
        var bookingTask = harness.ViewModel.BookEntryAsync(forceWarnings: false);
        await harness.ViewModel.LoadAsync(entryB.Id);
        completion.SetResult(warningBooking);
        var result = await bookingTask;
        harness.ViewModel.EmbeddedPanelFinished(new { Confirm = true });

        // Assert
        Assert.Same(warningBooking, result);
        Assert.Equal(entryB.Id, harness.ViewModel.EntryId);
        Assert.DoesNotContain(harness.Events, IsValidationPanelEvent);
        harness.ApiMock.Verify(
            x => x.StatementDrafts_BookEntryAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), true, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// A successful booking response for the previous entry must not navigate away from the entry loaded meanwhile.
    /// </summary>
    [Fact]
    public async Task BookEntryAsync_SuccessResponseAfterNavigation_DoesNotNavigateAwayFromNewEntry()
    {
        // Arrange
        var draftId = Guid.NewGuid();
        var entryA = Entry(Guid.NewGuid());
        var entryB = Entry(Guid.NewGuid());
        var entryC = Entry(Guid.NewGuid());
        var successBooking = new BookingResult(
            true,
            false,
            new DraftValidationResultDto(draftId, true, Array.Empty<DraftValidationMessageDto>()),
            null,
            1,
            null);
        var completion = new TaskCompletionSource<BookingResult?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var harness = await CreateHarnessAsync(
            draftId,
            entryA,
            entryB,
            entryC.Id,
            mock =>
            {
                mock.Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entryC.Id, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(Detail(draftId, entryC, entryB.Id, null, null));
                mock.Setup(x => x.StatementDrafts_BookEntryAsync(draftId, entryA.Id, false, It.IsAny<CancellationToken>()))
                    .Returns(completion.Task);
            });

        // Act
        var bookingTask = harness.ViewModel.BookEntryAsync(forceWarnings: false);
        await harness.ViewModel.LoadAsync(entryB.Id);
        completion.SetResult(successBooking);
        var result = await bookingTask;

        // Assert
        Assert.Same(successBooking, result);
        Assert.Equal(entryB.Id, harness.ViewModel.EntryId);
        harness.ApiMock.Verify(
            x => x.StatementDrafts_GetEntryAsync(draftId, entryC.Id, It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
