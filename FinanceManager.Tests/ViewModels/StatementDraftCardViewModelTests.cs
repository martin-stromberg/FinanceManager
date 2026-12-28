using FinanceManager.Web.ViewModels.Common;
using FinanceManager.Web.ViewModels.StatementDrafts;
using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Statements;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;
using System.Linq;

namespace FinanceManager.Tests.ViewModels;

/// <summary>
/// Covers the statement draft card/entries editing workflow across three cooperating view models
/// (<see cref="StatementDraftCardViewModel"/>, <see cref="StatementDraftEntriesListViewModel"/>, and
/// <see cref="StatementDraftEntryCardViewModel"/>): new-draft account selection enabling Save, the
/// "quick edit" grid's placeholder-row lifecycle (begin/end, local-only pending deletes and creates until
/// saved), row editability rules for announced and already-booked entries, the ribbon's "SaveQuickEdit"
/// action being enabled/disabled based on whether pending changes are actually valid, booking/valuta date
/// entry parsing (including a year-0002 rejection guard and auto-copy-to-valuta behavior), and the field
/// validation rules a quick-edit row must satisfy before it can be saved.
/// </summary>
public sealed class StatementDraftCardViewModelTests
{
    private sealed class DummyGenericLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private sealed class DummyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        public IStringLocalizer WithCulture(System.Globalization.CultureInfo culture) => this;
    }

    private static (StatementDraftCardViewModel vm, Mock<IApiClient> apiMock) CreateVm()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        var sp = services.BuildServiceProvider();
        var vm = new StatementDraftCardViewModel(sp);
        return (vm, apiMock);
    }

    private static StatementDraftEntryDto Entry(
        Guid id,
        int entryNumber = 1,
        bool isAnnounced = false,
        StatementDraftEntryStatus status = StatementDraftEntryStatus.Open,
        DateTime? valutaDate = null)
    {
        var bookingDate = new DateTime(2026, 7, 20);
        return new StatementDraftEntryDto(
            id,
            entryNumber,
            bookingDate,
            valutaDate ?? bookingDate,
            12.34m,
            "EUR",
            $"Subject {entryNumber}",
            $"Recipient {entryNumber}",
            $"Description {entryNumber}",
            isAnnounced,
            false,
            status,
            null,
            null,
            false,
            null,
            null,
            null,
            null,
            null,
            null);
    }

    private static StatementDraftDetailDto Draft(Guid draftId, IReadOnlyList<StatementDraftEntryDto> entries, Guid? detectedAccountId = null, bool isSplitDraft = false)
        => new(
            draftId,
            "statement.csv",
            null,
            detectedAccountId,
            StatementDraftStatus.Draft,
            entries.Sum(e => e.Amount),
            isSplitDraft,
            null,
            null,
            null,
            null,
            entries,
            null,
            null);

    private static StatementDraftEntriesListViewModel CreateEntriesVm(IReadOnlyList<StatementDraftEntryDto> entries, out Mock<IApiClient> apiMock)
    {
        var draftId = Guid.NewGuid();
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, entries));
        services.AddSingleton(apiMock.Object);
        return new StatementDraftEntriesListViewModel(services.BuildServiceProvider(), draftId);
    }

    private static UiRibbonAction SaveQuickEditAction(StatementDraftCardViewModel vm)
    {
        var localizer = new DummyLocalizer();
        return ((FinanceManager.Web.ViewModels.Common.BaseViewModel)vm).GetRibbonRegisters(localizer)!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .Single(a => a.Action == "SaveQuickEdit");
    }

    private static StatementDraftEntriesListViewModel EmbeddedEntries(StatementDraftCardViewModel vm)
        => Assert.IsType<StatementDraftEntriesListViewModel>(vm.EmbeddedList);

    private static async Task<StatementDraftCardViewModel> CreateLoadedCardAsync(IReadOnlyList<StatementDraftEntryDto> entries, Guid? detectedAccountId = null)
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, entries, detectedAccountId));

        await vm.LoadAsync(draftId);
        return vm;
    }

    private static async Task<StatementDraftEntryCardViewModel> CreateLoadedEntryCardAsync(StatementDraftEntryDto entry)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IStringLocalizer<>), typeof(DummyGenericLocalizer<>));
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_GetEntryAsync(Guid.Empty, entry.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatementDraftEntryDetailDto(
                Guid.Empty,
                "statement.csv",
                entry,
                null,
                null,
                null,
                null,
                null,
                null));
        services.AddSingleton(apiMock.Object);

        var vm = new StatementDraftEntryCardViewModel(services.BuildServiceProvider());
        await vm.LoadAsync(entry.Id);
        return vm;
    }

    /// <summary>
    /// Verifies that the draft status on the card is resolved through the shared localization resource
    /// rather than rendering the raw enum name. The dummy localizer returns the resource key, so a
    /// resource lookup is distinguishable from the untranslated enum text.
    /// </summary>
    [Fact]
    public async Task LoadedCard_StatusFieldUsesLocalizedResource()
    {
        var vm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());

        var statusField = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == "Card_Caption_StatementDrafts_Status");
        Assert.Equal("StatementDraftStatus_Draft", statusField.Text);
    }

    /// <summary>
    /// An unexpected transport or server failure while loading the draft card uses the structured
    /// unhandled-error resource instead of exposing the raw HTTP exception text.
    /// </summary>
    [Fact]
    public async Task LoadAsync_UnhandledApiFailure_UsesUnhandledErrorCode()
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 500 (Internal Server Error)."));

        await vm.LoadAsync(draftId);

        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.Equal("Error_Unhandled", vm.LastError);
        Assert.False(vm.LastError?.Contains("Response status code", StringComparison.Ordinal) == true);
    }

    /// <summary>
    /// A vanished draft is shown through the localized not-found error instead of a raw English fallback,
    /// and the card still offers Back so the user is not trapped on the empty detail view.
    /// </summary>
    [Fact]
    public async Task LoadAsync_MissingDraft_UsesLocalizedNotFoundErrorAndKeepsBackEnabled()
    {
        var draftId = Guid.NewGuid();
        var services = new ServiceCollection();
        services.AddSingleton<IStringLocalizer<FinanceManager.Web.Pages>>(new FinanceManager.Web.Services.PagesStringLocalizer());
        var apiMock = new Mock<IApiClient>();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatementDraftDetailDto?)null);
        services.AddSingleton(apiMock.Object);
        var vm = new StatementDraftCardViewModel(services.BuildServiceProvider());

        await vm.LoadAsync(draftId);

        var expected = new FinanceManager.Web.Services.PagesStringLocalizer()["Error_StatementDraftNotFound"];
        Assert.False(expected.ResourceNotFound);
        Assert.Equal("Error_StatementDraftNotFound", vm.LastErrorCode);
        Assert.Equal(expected.Value, vm.LastError);
        Assert.DoesNotContain("Draft not found", vm.LastError, StringComparison.Ordinal);
        var backAction = vm.GetRibbonRegisters(new DummyLocalizer())!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>())
            .Single(a => a.Id == "Back");
        Assert.False(backAction.Disabled);
    }

    /// <summary>
    /// Verifies that in "new draft" mode, selecting a bank account via the lookup field marks the card
    /// dirty (<c>HasPendingChanges</c>) and flips the ribbon's "Save" action from disabled to enabled -
    /// the account assignment is the minimum required input before a new draft can be saved.
    /// </summary>
    [Fact]
    public async Task NewDraft_SelectingBankAccount_enablesSaveInRibbon()
    {
        // Arrange
        var (vm, apiMock) = CreateVm();
        // Act: initialize in create/new mode
        await vm.LoadAsync(System.Guid.Empty);

        // It's possible the CardRecord isn't populated in this unit test environment.
        // Construct a minimal CardField for the assigned account and simulate selection.
        var acctField = new CardField(
            "Card_Caption_StatementDrafts_AssignedAccount",
            CardFieldKind.Text,
            text: string.Empty,
            symbolId: null,
            amount: null,
            boolValue: null,
            editable: true,
            lookupType: "bankaccount",
            lookupField: "Name",
            valueId: null,
            lookupFilter: null,
            hint: null,
            allowAdd: true);

        // simulate user selecting a bank account lookup item
        var lookup = new BaseViewModel.LookupItem(System.Guid.NewGuid(), "Test Account");
        vm.ValidateLookupField(acctField, lookup);

        // Selecting a lookup should create a pending change
        Assert.True(vm.HasPendingChanges, "ViewModel must report pending changes after selecting a lookup item.");

        // Request ribbon registers (use GetRibbonRegisters to ensure aggregated registers are returned)
        var localizer = new DummyLocalizer();
        var regs = ((FinanceManager.Web.ViewModels.Common.BaseViewModel)vm).GetRibbonRegisters(localizer);

        // In this test environment we expect ribbon registers to be present and include the Save action.
        Assert.NotNull(regs);
        var saveAction = regs.SelectMany(r => r.Tabs ?? Enumerable.Empty<FinanceManager.Web.ViewModels.Common.UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<FinanceManager.Web.ViewModels.Common.UiRibbonAction>())
            .FirstOrDefault(a => a.Action == "Save");

        Assert.NotNull(saveAction);
        Assert.False(saveAction.Disabled, "Save action must be enabled after selecting an account in create mode");
    }

    /// <summary>
    /// Verifies that entering quick-edit mode appends exactly one placeholder row (for creating a new
    /// entry inline) to the existing entries, so the visible grid shows both the real entry and the empty
    /// placeholder to fill in.
    /// </summary>
    [Fact]
    public async Task BeginQuickEdit_AddsPlaceholderRow()
    {
        var vm = CreateEntriesVm(new[] { Entry(Guid.NewGuid()) }, out _);
        await vm.InitializeAsync();

        await vm.BeginQuickEditAsync();

        Assert.Single(vm.Items.Where(i => i.IsPlaceholder));
        Assert.Equal(2, vm.VisibleQuickEditItems.Count);
    }

    /// <summary>
    /// Verifies that marking a row for deletion during quick edit is purely a local, pending change: it
    /// shows up in the collected save request's <c>Deletes</c> list, but the batch update API is never
    /// called until the user explicitly saves - deletion in the grid must not trigger an immediate API
    /// call per row.
    /// </summary>
    [Fact]
    public async Task MarkRowForDeletion_OnlyMarksLocalDeleteUntilSave()
    {
        var entryId = Guid.NewGuid();
        var vm = CreateEntriesVm(new[] { Entry(entryId) }, out var apiMock);
        await vm.InitializeAsync();
        await vm.BeginQuickEditAsync();

        vm.MarkRowForDeletion(entryId);

        var request = vm.CollectQuickEditSaveRequest();
        Assert.Contains(entryId, request.Deletes);
        Assert.Empty(request.Updates);
        Assert.Empty(request.Creates);
        apiMock.Verify(x => x.StatementDrafts_BatchUpdateDetailedAsync(
            It.IsAny<Guid>(),
            It.IsAny<BatchUpdateRequestDto>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifies that when the server rejects a pending delete via a batch validation error (e.g. "cannot
    /// delete an already-processed entry"), the row reappears in the visible items with the server's
    /// message shown as a hint, the pending-delete id is still tracked, focus can be moved to the first
    /// invalid row, and the row's original field values (e.g. booking date) remain intact for correction -
    /// so a rejected delete does not silently discard the row or its data.
    /// </summary>
    [Fact]
    public async Task ApplyBatchValidationErrors_ShowsPendingDeletedRowWithHint()
    {
        var entryId = Guid.NewGuid();
        var vm = CreateEntriesVm(new[] { Entry(entryId) }, out _);
        await vm.InitializeAsync();
        await vm.BeginQuickEditAsync();

        vm.MarkRowForDeletion(entryId);
        Assert.DoesNotContain(vm.VisibleQuickEditItems, i => i.Id == entryId);

        vm.ApplyBatchValidationErrors(new BatchUpdateErrorResponseDto
        {
            Errors =
            {
                new EntryErrorDto
                {
                    EntryId = entryId,
                    FieldErrors = { new FieldErrorDto { Field = string.Empty, Message = "Entry cannot be deleted in quick edit" } }
                }
            }
        });
        vm.RequestFocusFirstInvalid();

        var item = Assert.Single(vm.VisibleQuickEditItems.Where(i => i.Id == entryId));
        var record = Assert.Single(vm.Records.Where(r => ((StatementDraftEntryItem)r.Item!).Id == entryId));
        Assert.Contains("Entry cannot be deleted in quick edit", record.Hint);
        Assert.Equal(entryId, vm.CollectPendingDeleteIds().Single());
        Assert.Equal(entryId, vm.ConsumeFocusFirstInvalid());
        Assert.Equal(new DateTime(2026, 7, 20), vm.GetEditValue(item.Id, "BookingDate"));
    }

    /// <summary>
    /// Verifies that canceling quick edit (without saving) fully reverts all local-only changes: a row
    /// marked for deletion reappears, a locally created placeholder row disappears entirely, and
    /// <c>HasPendingQuickEditChanges</c> reports false afterward - so leaving quick-edit mode without
    /// saving is a true "discard my edits" operation.
    /// </summary>
    [Fact]
    public async Task EndQuickEdit_RestoresDeletedRowsAndRemovesNewLocalRows()
    {
        var entryId = Guid.NewGuid();
        var vm = CreateEntriesVm(new[] { Entry(entryId) }, out _);
        await vm.InitializeAsync();
        await vm.BeginQuickEditAsync();

        vm.MarkRowForDeletion(entryId);
        var placeholder = vm.Items.Single(i => i.IsPlaceholder);
        vm.SetEditValue(placeholder.Id, "BookingDate", new DateTime(2026, 7, 21));
        vm.SetEditValue(placeholder.Id, "Amount", 9.99m);
        vm.SetEditValue(placeholder.Id, "Subject", "New row");
        Assert.DoesNotContain(vm.VisibleQuickEditItems, i => i.Id == entryId);
        Assert.Contains(vm.Items, i => i.IsNew);

        await vm.EndQuickEditAsync();

        Assert.Single(vm.Items);
        Assert.Equal(entryId, vm.Items[0].Id);
        Assert.DoesNotContain(vm.Items, i => i.IsNew || i.IsPlaceholder);
        Assert.False(vm.HasPendingQuickEditChanges());
    }

    /// <summary>
    /// Verifies that the ribbon's "SaveQuickEdit" action is enabled when the only pending change is a
    /// deletion (no edits or creates needed to be valid) - a pure delete does not require passing the
    /// full row-validation rules that apply to edited/created rows.
    /// </summary>
    [Fact]
    public async Task RibbonSaveQuickEdit_IsEnabledForPureDelete()
    {
        var entryId = Guid.NewGuid();
        var cardVm = await CreateLoadedCardAsync(new[] { Entry(entryId) });
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();

        entriesVm.MarkRowForDeletion(entryId);

        var saveAction = SaveQuickEditAction(cardVm);
        Assert.False(saveAction.Disabled);
    }

    /// <summary>
    /// Verifies that the ribbon's "SaveQuickEdit" action is enabled once a new placeholder row has all
    /// its required fields (booking date, amount, subject) filled in - a complete new-entry creation is
    /// eligible to save.
    /// </summary>
    [Fact]
    public async Task RibbonSaveQuickEdit_IsEnabledForValidPureCreate()
    {
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();
        var placeholder = entriesVm.Items.Single(i => i.IsPlaceholder);

        entriesVm.SetEditValue(placeholder.Id, "BookingDate", new DateTime(2026, 7, 21));
        entriesVm.SetEditValue(placeholder.Id, "Amount", 9.99m);
        entriesVm.SetEditValue(placeholder.Id, "Subject", "New row");

        var saveAction = SaveQuickEditAction(cardVm);
        Assert.False(saveAction.Disabled);
    }

    /// <summary>
    /// Verifies that the ribbon's "SaveQuickEdit" action stays disabled while a newly created row is
    /// still incomplete (only the subject filled in, missing date/amount) even though the row does count as a
    /// pending change - guarding against saving a partially filled-in new entry.
    /// </summary>
    [Fact]
    public async Task RibbonSaveQuickEdit_IsDisabledForInvalidNewRow()
    {
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();
        var placeholder = entriesVm.Items.Single(i => i.IsPlaceholder);

        entriesVm.SetEditValue(placeholder.Id, "Subject", "Incomplete row");

        var saveAction = SaveQuickEditAction(cardVm);
        Assert.True(entriesVm.HasPendingQuickEditChanges());
        Assert.True(saveAction.Disabled);
    }

    /// <summary>
    /// Verifies the editability rule for an "announced" open entry (data pre-supplied by the bank but not
    /// yet booked): it cannot be edited inline in quick edit, but it can still be deleted, and doing so is
    /// collected correctly into the pending delete request - announced entries are read-only by design but
    /// not immutable.
    /// </summary>
    [Fact]
    public async Task IsAnnouncedOpenRow_IsNotEditableButCanBeDeletedInQuickEdit()
    {
        var entryId = Guid.NewGuid();
        var vm = CreateEntriesVm(new[] { Entry(entryId, isAnnounced: true, status: StatementDraftEntryStatus.Open) }, out _);
        await vm.InitializeAsync();
        await vm.BeginQuickEditAsync();
        var entry = vm.Items.Single(i => i.Id == entryId);

        Assert.True(entry.IsAnnounced);
        Assert.True(entry.CanDelete);
        Assert.True(vm.CanDeleteRow(entry));
        Assert.False(vm.IsRowEditable(entry));

        vm.MarkRowForDeletion(entryId);

        Assert.Contains(entryId, vm.CollectQuickEditSaveRequest().Deletes);
        Assert.DoesNotContain(vm.VisibleQuickEditItems, i => i.Id == entryId);
    }

    /// <summary>
    /// Verifies that trying to enter edit mode on an already-booked entry (final, posted state) is
    /// refused: edit mode stays off and a specific, ASCII-only error message is set, explaining that the
    /// status must be reset before editing - protecting already-booked entries from accidental modification.
    /// </summary>
    [Fact]
    public async Task AlreadyBookedEntry_ToggleEditMode_ShowsAsciiStableError()
    {
        var vm = await CreateLoadedEntryCardAsync(Entry(Guid.NewGuid(), status: StatementDraftEntryStatus.AlreadyBooked));

        await vm.ToggleEditModeAsync();

        Assert.False(vm.IsEditMode);
        Assert.Equal("Entry already booked - reset status first to allow editing.", vm.LastError);
    }

    /// <summary>
    /// Verifies the "reset duplicate/already-booked entry back to editable" flow within quick edit:
    /// setting the row's status back to <see cref="StatementDraftEntryStatus.Open"/> makes it editable
    /// again, and the resulting save request bundles both the status reset and the subsequent field edit
    /// (subject correction) into a single update for that entry rather than two separate operations.
    /// </summary>
    [Fact]
    public async Task ResetDuplicateQuickEdit_CollectsStatusResetWithFieldUpdates()
    {
        var entryId = Guid.NewGuid();
        var vm = CreateEntriesVm(new[] { Entry(entryId, status: StatementDraftEntryStatus.AlreadyBooked) }, out _);
        await vm.InitializeAsync();
        await vm.BeginQuickEditAsync();
        var entry = vm.Items.Single(i => i.Id == entryId);

        Assert.False(vm.IsRowEditable(entry));

        vm.SetEditValue(entryId, "Status", StatementDraftEntryStatus.Open);
        vm.SetEditValue(entryId, "Subject", "Corrected duplicate");

        Assert.True(vm.IsRowEditable(entry));
        var request = vm.CollectQuickEditSaveRequest();
        var update = Assert.Single(request.Updates);
        Assert.Equal(entryId, update.EntryId);
        Assert.Equal(StatementDraftEntryStatus.Open, update.Fields["Status"]);
        Assert.Equal("Corrected duplicate", update.Fields["Subject"]);
    }

    /// <summary>
    /// Verifies that a booking date text with an implausible two-digit-looking year ("0002-01-01",
    /// likely a UI parsing artifact rather than an intended date) is rejected outright: neither the
    /// booking date nor the valuta date field is set, guarding against silently accepting a nonsensical date.
    /// </summary>
    [Fact]
    public async Task SetBookingDateFromUi_RejectsYear0002_AndDoesNotCopyToValuta()
    {
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();
        var placeholder = entriesVm.Items.Single(i => i.IsPlaceholder);

        entriesVm.SetBookingDateFromUi(placeholder.Id, "0002-01-01");

        Assert.Null(entriesVm.GetEditValue(placeholder.Id, "BookingDate"));
        Assert.Null(entriesVm.GetEditValue(placeholder.Id, "ValutaDate"));
    }

    /// <summary>
    /// Verifies that entering a valid four-digit-year booking date accepts it and also copies it to the
    /// (previously empty) valuta date field - a convenience default for the common case where booking and
    /// valuta dates coincide.
    /// </summary>
    [Fact]
    public async Task SetBookingDateFromUi_CopiesToEmptyValuta_AndAcceptsFourDigitYear()
    {
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();
        var placeholder = entriesVm.Items.Single(i => i.IsPlaceholder);

        entriesVm.SetBookingDateFromUi(placeholder.Id, "2026-08-30");

        Assert.Equal(new DateTime(2026, 8, 30), entriesVm.GetEditValue(placeholder.Id, "BookingDate"));
        Assert.Equal(new DateTime(2026, 8, 30), entriesVm.GetEditValue(placeholder.Id, "ValutaDate"));
    }

    /// <summary>
    /// Verifies that the booking-date-to-valuta-date auto-copy only applies when valuta was previously
    /// empty: if the user already set a distinct valuta date, changing the booking date afterward leaves
    /// the existing valuta date untouched rather than overwriting the user's explicit choice.
    /// </summary>
    [Fact]
    public async Task SetBookingDateFromUi_KeepsDifferentValuta()
    {
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();
        var placeholder = entriesVm.Items.Single(i => i.IsPlaceholder);

        entriesVm.SetEditValue(placeholder.Id, "BookingDate", new DateTime(2026, 8, 30));
        entriesVm.SetEditValue(placeholder.Id, "ValutaDate", new DateTime(2026, 09, 01));
        entriesVm.SetBookingDateFromUi(placeholder.Id, "2026-08-31");

        Assert.Equal(new DateTime(2026, 8, 31), entriesVm.GetEditValue(placeholder.Id, "BookingDate"));
        Assert.Equal(new DateTime(2026, 9, 1), entriesVm.GetEditValue(placeholder.Id, "ValutaDate"));
    }

    /// <summary>
    /// Verifies that a row missing both "Subject" and "BookingDescription" fails validation with the
    /// dedicated "subject or description required" message - at least one of the two descriptive fields
    /// must be present for an entry to make sense.
    /// </summary>
    [Fact]
    public async Task ValidateRow_Fails_WhenBookingDescriptionAndSubjectMissing()
    {
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();
        var placeholder = entriesVm.Items.Single(i => i.IsPlaceholder);

        entriesVm.SetEditValue(placeholder.Id, "BookingDate", new DateTime(2026, 8, 30));
        entriesVm.SetEditValue(placeholder.Id, "Amount", 9.99m);
        entriesVm.SetEditValue(placeholder.Id, "Subject", string.Empty);
        entriesVm.SetEditValue(placeholder.Id, "BookingDescription", string.Empty);

        var errors = entriesVm.ValidateRow(placeholder).ToList();
        Assert.Contains(errors, e => e.Message.Contains("QuickEdit_Validation_SubjectOrDescriptionRequired", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Verifies that the overall "are all quick-edit rows valid" check requires every editable, visible
    /// row to individually pass validation: a placeholder row missing its subject fails the aggregate
    /// check, and filling in the subject flips it to pass - this aggregate check is what ultimately gates
    /// the ribbon's SaveQuickEdit action for edited/created rows.
    /// </summary>
    [Fact]
    public async Task QuickEditRowsAreValid_RequiresAllEditableVisibleRows()
    {
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();
        var placeholder = entriesVm.Items.Single(i => i.IsPlaceholder);

        entriesVm.SetEditValue(placeholder.Id, "BookingDate", new DateTime(2026, 8, 30));
        entriesVm.SetEditValue(placeholder.Id, "Amount", 9.99m);

        Assert.False(entriesVm.QuickEditRowsAreValid());

        entriesVm.SetEditValue(placeholder.Id, "Subject", "Valid row");

        Assert.True(entriesVm.QuickEditRowsAreValid());
    }

    /// <summary>
    /// Verifies that explicitly validating a single quick-edit row applies a non-empty hint to its grid
    /// record when the row is invalid (missing required fields), so per-row validation feedback shows up
    /// directly in the grid rather than only in an aggregate error summary.
    /// </summary>
    [Fact]
    public async Task ValidateQuickEditRow_AppliesHintForInvalidRow()
    {
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        var entriesVm = EmbeddedEntries(cardVm);
        await entriesVm.BeginQuickEditAsync();
        var placeholder = entriesVm.Items.Single(i => i.IsPlaceholder);

        entriesVm.SetEditValue(placeholder.Id, "Subject", "Incomplete");

        entriesVm.ValidateQuickEditRow(placeholder.Id);

        var record = Assert.Single(entriesVm.Records.Where(r => ((StatementDraftEntryItem)r.Item!).Id == placeholder.Id));
        Assert.False(string.IsNullOrWhiteSpace(record.Hint));
    }

    private static IEnumerable<UiRibbonAction> RibbonActions(StatementDraftCardViewModel vm)
    {
        var localizer = new DummyLocalizer();
        return ((FinanceManager.Web.ViewModels.Common.BaseViewModel)vm).GetRibbonRegisters(localizer)!
            .SelectMany(r => r.Tabs ?? Enumerable.Empty<UiRibbonTab>())
            .SelectMany(t => t.Items ?? Enumerable.Empty<UiRibbonAction>());
    }

    /// <summary>
    /// Verifies that the ribbon of a loaded draft card contains an Export group with the <c>ExportCsv</c> and
    /// <c>ExportXlsx</c> actions and that both are enabled once a draft is loaded.
    /// </summary>
    [Fact]
    public async Task Ribbon_ShouldContainExportCsvAndXlsx_WhenDraftLoaded()
    {
        var cardVm = await CreateLoadedCardAsync(new[] { Entry(Guid.NewGuid()) });

        var actions = RibbonActions(cardVm).ToList();
        var csv = Assert.Single(actions.Where(a => a.Action == "ExportCsv"));
        var xlsx = Assert.Single(actions.Where(a => a.Action == "ExportXlsx"));
        Assert.False(csv.Disabled);
        Assert.False(xlsx.Disabled);
    }

    /// <summary>
    /// Verifies that both export ribbon actions are disabled while no draft is loaded (new/empty card state),
    /// so an export cannot be triggered without a persisted draft.
    /// </summary>
    [Fact]
    public void Ribbon_ShouldDisableExportActions_WhenNoDraft()
    {
        var (vm, _) = CreateVm();

        var actions = RibbonActions(vm).ToList();
        var csv = Assert.Single(actions.Where(a => a.Action == "ExportCsv"));
        var xlsx = Assert.Single(actions.Where(a => a.Action == "ExportXlsx"));
        Assert.True(csv.Disabled);
        Assert.True(xlsx.Disabled);
    }

    /// <summary>
    /// Verifies that <c>OpenAccountDetails</c> fires with the effective account id: after an unsaved
    /// change of the assigned-account lookup the action sends the newly selected account id as its
    /// string payload instead of the persisted <c>DetectedAccountId</c>.
    /// </summary>
    [Fact]
    public async Task OpenAccountDetails_SendsEffectiveAccountId()
    {
        var persistedAccountId = Guid.NewGuid();
        var pendingAccountId = Guid.NewGuid();
        var cardVm = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>(), detectedAccountId: persistedAccountId);

        var accountField = cardVm.CardRecord!.Fields.Single(f => f.LabelKey == "Card_Caption_StatementDrafts_AssignedAccount");
        cardVm.ValidateLookupField(accountField, new BaseViewModel.LookupItem(pendingAccountId, "Konto B"));

        BaseViewModel.UiActionEventArgs? captured = null;
        cardVm.UiActionRequested += (_, e) => captured = e;

        var action = RibbonActions(cardVm).Single(a => a.Action == "OpenAccountDetails");
        Assert.False(action.Disabled);
        await action.Callback!();

        Assert.Equal("OpenAccountDetails", captured?.Action);
        Assert.Equal(pendingAccountId.ToString(), captured?.Payload);
    }

    /// <summary>
    /// Verifies that <c>OpenAccountDetails</c> is disabled while the draft has no assigned account at
    /// all (no effective value), and enabled once the persisted draft carries a detected account.
    /// </summary>
    [Fact]
    public async Task OpenAccountDetails_Disabled_WithoutEffectiveAccount()
    {
        var withoutAccount = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>());
        Assert.True(RibbonActions(withoutAccount).Single(a => a.Action == "OpenAccountDetails").Disabled);

        var withAccount = await CreateLoadedCardAsync(Array.Empty<StatementDraftEntryDto>(), detectedAccountId: Guid.NewGuid());
        Assert.False(RibbonActions(withAccount).Single(a => a.Action == "OpenAccountDetails").Disabled);
    }

    /// <summary>
    /// A split-child draft cannot be booked directly from its own card; the disabled booking action explains
    /// that it is booked together with the assigned entry.
    /// </summary>
    [Fact]
    public async Task Ribbon_SplitChildDraft_DisablesBookActionWithExplanatoryTooltip()
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, new[] { Entry(Guid.NewGuid()) }, isSplitDraft: true));
        await vm.LoadAsync(draftId);

        var action = RibbonActions(vm).Single(a => a.Action == "Book");

        Assert.True(action.Disabled);
        Assert.Equal("Ribbon_Book_Tooltip_SplitChild", action.Tooltip);
    }

    /// <summary>
    /// Validation failures without a structured API error code use the localized unhandled-error resource
    /// instead of exposing the raw HTTP exception text.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_UnhandledApiFailure_UsesUnhandledErrorCode()
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, new[] { Entry(Guid.NewGuid()) }));
        await vm.LoadAsync(draftId);
        apiMock
            .Setup(x => x.StatementDrafts_ValidateAsync(draftId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 500 (Internal Server Error)."));

        await vm.ValidateAsync();

        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.Equal("Error_Unhandled", vm.LastError);
        Assert.False(vm.LastError?.Contains("Response status code", StringComparison.Ordinal) == true);
    }

    /// <summary>
    /// Booking failures without a structured API error code use the localized unhandled-error resource
    /// instead of exposing the raw HTTP exception text.
    /// </summary>
    [Fact]
    public async Task BookAsync_UnhandledApiFailure_UsesUnhandledErrorCode()
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, new[] { Entry(Guid.NewGuid()) }));
        await vm.LoadAsync(draftId);
        apiMock
            .Setup(x => x.StatementDrafts_BookAsync(draftId, false, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 500 (Internal Server Error)."));

        await vm.BookAsync();

        Assert.Equal("Error_Unhandled", vm.LastErrorCode);
        Assert.Equal("Error_Unhandled", vm.LastError);
        Assert.False(vm.LastError?.Contains("Response status code", StringComparison.Ordinal) == true);
    }

    /// <summary>
    /// A second booking invocation while the first API request is still pending must be inert, and the
    /// ribbon must expose the transient state as a disabled spinner action before the request completes.
    /// </summary>
    [Fact]
    public async Task BookAsync_ConcurrentInvocation_UsesSingleApiCallAndShowsInProgressRibbon()
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, new[] { Entry(Guid.NewGuid()) }));
        var completion = new TaskCompletionSource<BookingResult?>(TaskCreationOptions.RunContinuationsAsynchronously);
        apiMock
            .Setup(x => x.StatementDrafts_BookAsync(draftId, false, It.IsAny<CancellationToken>()))
            .Returns(completion.Task);
        await vm.LoadAsync(draftId);

        var stateChanges = 0;
        vm.StateChanged += (_, _) => stateChanges++;
        var first = vm.BookAsync();
        await vm.BookAsync();

        apiMock.Verify(x => x.StatementDrafts_BookAsync(draftId, false, It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(stateChanges > 0);
        var stateChangesBeforeCompletion = stateChanges;
        var inProgressAction = RibbonActions(vm).Single(a => a.Action == "Book");
        Assert.True(inProgressAction.Disabled);
        Assert.Equal("Ribbon_Book_InProgress", inProgressAction.Label);
        Assert.Equal("Ribbon_Book_Tooltip_InProgress", inProgressAction.Tooltip);
        Assert.Contains("spinner", inProgressAction.IconSvg);

        completion.SetResult(new BookingResult(
            true,
            false,
            new DraftValidationResultDto(draftId, true, Array.Empty<DraftValidationMessageDto>()),
            null,
            1,
            null));
        await first;

        var completedAction = RibbonActions(vm).Single(a => a.Action == "Book");
        Assert.True(stateChanges > stateChangesBeforeCompletion);
        Assert.Equal("Ribbon_Book", completedAction.Label);
        Assert.True(completedAction.Disabled);
        Assert.Equal("Ribbon_Book_Tooltip_AlreadyProcessed", completedAction.Tooltip);
    }

    /// <summary>
    /// A draft already committed in its persisted state neither offers an enabled booking action nor
    /// reaches the booking API when the method is invoked directly.
    /// </summary>
    [Fact]
    public async Task BookAsync_CommittedDraft_IsDisabledAndDoesNotCallApi()
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, new[] { Entry(Guid.NewGuid()) }) with { Status = StatementDraftStatus.Committed });
        await vm.LoadAsync(draftId);

        var action = RibbonActions(vm).Single(a => a.Action == "Book");
        Assert.True(action.Disabled);
        Assert.Equal("Ribbon_Book_Tooltip_AlreadyProcessed", action.Tooltip);

        await vm.BookAsync();

        apiMock.Verify(x => x.StatementDrafts_BookAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// A conflicted booking request surfaces the API-provided machine-readable error code instead of the
    /// raw HTTP exception text, allowing the central resource lookup to localize the conflict.
    /// </summary>
    [Fact]
    public async Task BookAsync_ApiConflict_UsesApiErrorCodeInsteadOfRawHttpError()
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, new[] { Entry(Guid.NewGuid()) }));
        await vm.LoadAsync(draftId);
        apiMock.SetupGet(x => x.LastErrorCode).Returns("BOOKING_IN_PROGRESS");
        apiMock.SetupGet(x => x.LastError).Returns("Booking is already running: A booking operation is already running for this draft.");
        apiMock
            .Setup(x => x.StatementDrafts_BookAsync(draftId, false, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 409 (Conflict)."));

        await vm.BookAsync();

        Assert.Equal("BOOKING_IN_PROGRESS", vm.LastErrorCode);
        Assert.Equal("BOOKING_IN_PROGRESS", vm.LastError);
        Assert.False(vm.LastError?.Contains("Response status code", StringComparison.Ordinal) == true);
    }

    /// <summary>
    /// An already-processed conflict marks the loaded draft as committed locally, so the booking action
    /// does not become seemingly effective again after the failed concurrent request.
    /// </summary>
    [Fact]
    public async Task BookAsync_AlreadyProcessedConflict_DisablesBookAction()
    {
        var draftId = Guid.NewGuid();
        var (vm, apiMock) = CreateVm();
        apiMock
            .Setup(x => x.StatementDrafts_GetAsync(draftId, false, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(draftId, new[] { Entry(Guid.NewGuid()) }));
        await vm.LoadAsync(draftId);
        apiMock.SetupGet(x => x.LastErrorCode).Returns("BOOKING_ALREADY_PROCESSED");
        apiMock.SetupGet(x => x.LastError).Returns("Booking already processed: The statement draft has already been booked.");
        apiMock
            .Setup(x => x.StatementDrafts_BookAsync(draftId, false, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Response status code does not indicate success: 409 (Conflict)."));

        await vm.BookAsync();

        Assert.Equal(StatementDraftStatus.Committed, vm.Draft!.Status);
        var statusField = Assert.Single(vm.CardRecord!.Fields, f => f.LabelKey == "Card_Caption_StatementDrafts_Status");
        Assert.Equal("StatementDraftStatus_Committed", statusField.Text);
        var action = RibbonActions(vm).Single(a => a.Action == "Book");
        Assert.True(action.Disabled);
        Assert.Equal("Ribbon_Book_Tooltip_AlreadyProcessed", action.Tooltip);
    }
}
