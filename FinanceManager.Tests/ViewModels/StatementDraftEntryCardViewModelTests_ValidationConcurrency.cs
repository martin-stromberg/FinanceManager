using FinanceManager.Shared;
using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers in-flight protection and the force-warnings continuation of entry validation.
/// </summary>
public sealed class StatementDraftEntryCardViewModelTests_ValidationConcurrency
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

    private static DraftValidationResultDto Validation(Guid draftId, Guid entryId)
        => new(
            draftId,
            true,
            new[]
            {
                new DraftValidationMessageDto("ENTRY_TEST", "Warning", "Validation_ENTRY_NO_CONTACT", draftId, entryId)
            });

    private static BookingResult WarningBooking(Guid draftId, Guid entryId)
        => new(
            false,
            true,
            Validation(draftId, entryId),
            null,
            null,
            null);

    private static BookingResult SuccessfulBooking(Guid draftId)
        => new(
            true,
            false,
            new DraftValidationResultDto(draftId, true, Array.Empty<DraftValidationMessageDto>()),
            null,
            1,
            null);

    private static async Task<(StatementDraftEntryCardViewModel ViewModel, Mock<IApiClient> ApiMock, List<BaseViewModel.UiActionEventArgs> Events)> CreateLoadedAsync(
        Guid draftId,
        StatementDraftEntryDto entry)
    {
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(draftId, entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Detail(draftId, entry));
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        services.AddSingleton<NavigationManager>(new TestNavigationManager(draftId));
        services.AddSingleton(apiMock.Object);
        var vm = new StatementDraftEntryCardViewModel(services.BuildServiceProvider());
        await vm.LoadAsync(entry.Id);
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
    /// A double click must not start a second validation while the first validation for the same entry
    /// is still in flight; consequently only one validation-result panel is emitted.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_DoubleClickWhileInFlight_StartsOnlyOneValidation()
    {
        var draftId = Guid.NewGuid();
        var entry = Entry(Guid.NewGuid());
        var completion = new TaskCompletionSource<DraftValidationResultDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var harness = await CreateLoadedAsync(draftId, entry);
        harness.ApiMock
            .Setup(x => x.StatementDrafts_ValidateEntryAsync(draftId, entry.Id, It.IsAny<CancellationToken>()))
            .Callback(() => Interlocked.Increment(ref calls))
            .Returns(completion.Task);

        var first = harness.ViewModel.ValidateAsync();
        var second = harness.ViewModel.ValidateAsync();

        Assert.Equal(1, Volatile.Read(ref calls));
        completion.SetResult(Validation(draftId, entry.Id));
        Assert.NotNull(await first);
        Assert.Null(await second);
        Assert.Single(harness.Events, IsValidationPanelEvent);
    }

    /// <summary>
    /// Confirming the warning panel produced by a real booking attempt continues that booking with forced warnings.
    /// </summary>
    [Fact]
    public async Task EmbeddedPanelFinished_ConfirmedBookingWarning_BooksWithForcedWarnings()
    {
        var draftId = Guid.NewGuid();
        var entry = Entry(Guid.NewGuid());
        var harness = await CreateLoadedAsync(draftId, entry);
        var forcedBookingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        harness.ApiMock
            .Setup(x => x.StatementDrafts_BookEntryAsync(draftId, entry.Id, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(WarningBooking(draftId, entry.Id));
        harness.ApiMock
            .Setup(x => x.StatementDrafts_BookEntryAsync(draftId, entry.Id, true, It.IsAny<CancellationToken>()))
            .Callback(() => forcedBookingStarted.TrySetResult())
            .ReturnsAsync(SuccessfulBooking(draftId));

        var initialResult = await harness.ViewModel.BookEntryAsync(forceWarnings: false);

        Assert.NotNull(initialResult);
        Assert.False(initialResult!.Success);
        var panelEvent = Assert.Single(harness.Events, IsValidationPanelEvent);
        var spec = Assert.IsType<BaseViewModel.EmbeddedPanelSpec>(panelEvent.PayloadObject);
        Assert.True(Assert.IsType<bool>(spec.Parameters!["AllowProceed"]));

        harness.ViewModel.EmbeddedPanelFinished(new { Confirm = true });

        await forcedBookingStarted.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
        harness.ApiMock.Verify(
            x => x.StatementDrafts_BookEntryAsync(draftId, entry.Id, true, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// A validation request is rejected while a booking operation for the same entry is still in flight,
    /// so it cannot replace the booking panel or reset the shared loading state.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_WhileBookingInFlight_IsRejectedAndDoesNotStartApiValidation()
    {
        var draftId = Guid.NewGuid();
        var entry = Entry(Guid.NewGuid());
        var harness = await CreateLoadedAsync(draftId, entry);
        var validationCompletion = new TaskCompletionSource<DraftValidationResultDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var bookingCompletion = new TaskCompletionSource<BookingResult?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var validationCalls = 0;
        harness.ApiMock
            .Setup(x => x.StatementDrafts_ValidateEntryAsync(draftId, entry.Id, It.IsAny<CancellationToken>()))
            .Callback(() => Interlocked.Increment(ref validationCalls))
            .Returns(validationCompletion.Task);
        harness.ApiMock
            .Setup(x => x.StatementDrafts_BookEntryAsync(draftId, entry.Id, false, It.IsAny<CancellationToken>()))
            .Returns(bookingCompletion.Task);

        var bookingOperation = harness.ViewModel.BookEntryAsync(forceWarnings: false);
        var validationOperation = harness.ViewModel.ValidateAsync();

        try
        {
            Assert.Equal(0, Volatile.Read(ref validationCalls));
            Assert.True(harness.ViewModel.Loading);

            bookingCompletion.SetResult(WarningBooking(draftId, entry.Id));
            Assert.NotNull(await bookingOperation);
            validationCompletion.SetResult(Validation(draftId, entry.Id));
            Assert.Null(await validationOperation);

            Assert.False(harness.ViewModel.Loading);
            var panelEvent = Assert.Single(harness.Events, IsValidationPanelEvent);
            var spec = Assert.IsType<BaseViewModel.EmbeddedPanelSpec>(panelEvent.PayloadObject);
            Assert.True(Assert.IsType<bool>(spec.Parameters!["AllowProceed"]));
        }
        finally
        {
            bookingCompletion.TrySetResult(WarningBooking(draftId, entry.Id));
            validationCompletion.TrySetResult(Validation(draftId, entry.Id));
        }
    }

    /// <summary>
    /// A booking request is rejected while a validation operation for the same entry is still in flight,
    /// so both operations cannot compete for the same panel and loading state.
    /// </summary>
    [Fact]
    public async Task BookEntryAsync_WhileValidationInFlight_IsRejectedAndDoesNotStartApiBooking()
    {
        var draftId = Guid.NewGuid();
        var entry = Entry(Guid.NewGuid());
        var harness = await CreateLoadedAsync(draftId, entry);
        var validationCompletion = new TaskCompletionSource<DraftValidationResultDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var bookingCompletion = new TaskCompletionSource<BookingResult?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var bookingCalls = 0;
        harness.ApiMock
            .Setup(x => x.StatementDrafts_ValidateEntryAsync(draftId, entry.Id, It.IsAny<CancellationToken>()))
            .Returns(validationCompletion.Task);
        harness.ApiMock
            .Setup(x => x.StatementDrafts_BookEntryAsync(draftId, entry.Id, false, It.IsAny<CancellationToken>()))
            .Callback(() => Interlocked.Increment(ref bookingCalls))
            .Returns(bookingCompletion.Task);

        var validationOperation = harness.ViewModel.ValidateAsync();
        var bookingOperation = harness.ViewModel.BookEntryAsync(forceWarnings: false);

        try
        {
            Assert.Equal(0, Volatile.Read(ref bookingCalls));
            Assert.True(harness.ViewModel.Loading);

            validationCompletion.SetResult(Validation(draftId, entry.Id));
            Assert.NotNull(await validationOperation);
            bookingCompletion.SetResult(SuccessfulBooking(draftId));
            Assert.Null(await bookingOperation);

            Assert.False(harness.ViewModel.Loading);
            var panelEvent = Assert.Single(harness.Events, IsValidationPanelEvent);
            var spec = Assert.IsType<BaseViewModel.EmbeddedPanelSpec>(panelEvent.PayloadObject);
            Assert.False(Assert.IsType<bool>(spec.Parameters!["AllowProceed"]));
        }
        finally
        {
            validationCompletion.TrySetResult(Validation(draftId, entry.Id));
            bookingCompletion.TrySetResult(SuccessfulBooking(draftId));
        }
    }
}
