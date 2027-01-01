using System.Globalization;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Admin;
using FinanceManager.Web.Components.Accounts;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Web.ViewModels.Accounts;

/// <summary>
/// Read-only detail list view model of the diverging aggregate period values of one reconciliation
/// protocol entry. Unreadable values are displayed as text evidence and never as numeric zero.
/// </summary>
public sealed class AccountReconciliationAggregateListViewModel : BaseListViewModel<AccountReconciliationAggregateListItem>
{
    private readonly Guid _entryId;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountReconciliationAggregateListViewModel"/> class.
    /// </summary>
    /// <param name="serviceProvider">Service provider used to resolve dependencies.</param>
    /// <param name="entryId">Identifier of the owning reconciliation protocol entry.</param>
    public AccountReconciliationAggregateListViewModel(IServiceProvider serviceProvider, Guid entryId)
        : base(serviceProvider)
    {
        _entryId = entryId;
    }

    /// <inheritdoc />
    public override bool AllowRangeFiltering => false;

    /// <inheritdoc />
    public override bool AllowSearchFiltering => false;

    /// <summary>
    /// Indicates whether the requested protocol entry does not exist or does not belong to the current user.
    /// </summary>
    public bool EntryMissing { get; private set; }

    /// <summary>
    /// Protocol entry of the owning account, or null while loading or when the entry is missing.
    /// Provides the account context (name, balances, difference, deviation counts) of the detail view.
    /// </summary>
    public AccountReconciliationEntryDto? Entry { get; private set; }

    /// <summary>
    /// Background task types relevant for this protocol view.
    /// </summary>
    public override BackgroundTaskType[]? VisibleBackgroundTaskTypes => [BackgroundTaskType.AccountReconciliation];

    /// <inheritdoc />
    protected override async Task LoadPageAsync(bool resetPaging, long loadGeneration)
    {
        try
        {
            var entry = await ApiClient.AccountReconciliation_GetEntryAsync(_entryId).ConfigureAwait(false);
            var details = await ApiClient.AccountReconciliation_ListAggregatesAsync(_entryId).ConfigureAwait(false);
            if (!IsCurrentLoadGeneration(loadGeneration))
            {
                return;
            }

            Entry = entry;
            EntryMissing = details == null;
            if (resetPaging)
            {
                Items.Clear();
            }

            if (details != null)
            {
                Items.AddRange(details.Select(AccountReconciliationAggregateListItem.FromDto));
            }
            CanLoadMore = false;
        }
        catch (Exception ex)
        {
            if (!IsCurrentLoadGeneration(loadGeneration))
            {
                return;
            }

            EntryMissing = false;
            SetError(ApiClient.LastErrorCode ?? null, ApiClient.LastError ?? ex.Message);
            CanLoadMore = false;
        }
    }

    /// <inheritdoc />
    public override IReadOnlyList<EmbeddedPanelSpec> GetEmbeddedPanelSpecs(EmbeddedPanelPosition position)
    {
        if (position != EmbeddedPanelPosition.BeforeList || Entry == null)
        {
            return Array.Empty<EmbeddedPanelSpec>();
        }

        return
        [
            new EmbeddedPanelSpec(
                typeof(AccountReconciliationEntryContext),
                new Dictionary<string, object?> { ["Entry"] = Entry },
                EmbeddedPanelPosition.BeforeList)
        ];
    }

    /// <inheritdoc />
    protected override void BuildRecords()
    {
        var localizer = ServiceProvider.GetRequiredService<IStringLocalizer<Pages>>();
        // Width tokens are limited to the registered finite set (16% is not registered) and the
        // amounts get the widest share: unreadable raw evidence text must stay readable on desktop.
        Columns =
        [
            new ListColumn("dateKind", localizer["List_Th_Reconciliation_DateKind"], "14%", ListColumnAlign.Left),
            new ListColumn("period", localizer["List_Th_Reconciliation_Period"], "10%", ListColumnAlign.Left),
            new ListColumn("periodStart", localizer["List_Th_Reconciliation_PeriodStart"], "12%", ListColumnAlign.Left),
            new ListColumn("kind", localizer["List_Th_Reconciliation_Kind"], "12%", ListColumnAlign.Left),
            new ListColumn("previous", localizer["List_Th_Reconciliation_PreviousAmount"], "18%", ListColumnAlign.Right),
            new ListColumn("new", localizer["List_Th_Reconciliation_NewAmount"], "18%", ListColumnAlign.Right),
            new ListColumn("difference", localizer["List_Th_Reconciliation_Difference"], "15%", ListColumnAlign.Right)
        ];

        if (Items.Count == 0 && !HasLoadError)
        {
            var emptyKey = EntryMissing ? "Reconciliation_Entry_NotFound" : "Reconciliation_Aggregates_Empty";
            Records =
            [
                new ListRecord(
                [
                    new ListCell(ListCellKind.Text, Text: localizer[emptyKey].Value, Muted: true),
                    new ListCell(ListCellKind.Text, Muted: true),
                    new ListCell(ListCellKind.Text, Muted: true),
                    new ListCell(ListCellKind.Text, Muted: true),
                    new ListCell(ListCellKind.Text, Muted: true),
                    new ListCell(ListCellKind.Text, Muted: true),
                    new ListCell(ListCellKind.Text, Muted: true)
                ])
            ];
            return;
        }

        Records = Items.Select(item =>
        {
            // No cell of this evidence view is dimmed: unreadable or missing values are the proof
            // the user must read and act on, not placeholders. Unreadable rows are highlighted
            // with full contrast instead (usability review finding 3).
            var cells = new List<ListCell>
            {
                new(ListCellKind.Text, Text: FormatMemberName(item.DateKind, "AggregateDateKind", localizer)),
                new(ListCellKind.Text, Text: FormatMemberName(item.Period, "AggregatePeriod", localizer)),
                new(ListCellKind.Text, Text: FormatPeriodStart(item.PeriodStart, localizer)),
                new(ListCellKind.Text, Text: localizer[$"EnumType_AggregateDeviationKind_{item.Kind}"].Value),
                new(ListCellKind.Text, Text: FormatPreviousAmount(item, localizer)),
                new(ListCellKind.Text, Text: FormatNewAmount(item, localizer)),
                new(ListCellKind.Text, Text: FormatDifference(item, localizer))
            };
            var isEvidence = item.Kind == AggregateDeviationKind.Unreadable || !string.IsNullOrWhiteSpace(item.RawValue);
            // Specialized mobile rows: the generic fallback is limited to four columns and would hide
            // every amount of this evidence view on small viewports, so all seven values are mapped
            // explicitly with the same cells and localized column titles.
            var mobileRows = new List<ListMobileRow>
            {
                new(
                [
                    new ListMobileCell(Columns[0].Title, cells[0]),
                    new ListMobileCell(Columns[1].Title, cells[1])
                ], ListMobileRowKind.TwoColumn),
                new(
                [
                    new ListMobileCell(Columns[2].Title, cells[2]),
                    new ListMobileCell(Columns[3].Title, cells[3])
                ], ListMobileRowKind.TwoColumn),
                new(
                [
                    new ListMobileCell(Columns[4].Title, cells[4]),
                    new ListMobileCell(Columns[5].Title, cells[5])
                ], ListMobileRowKind.TwoColumn),
                new(
                [
                    new ListMobileCell(Columns[6].Title, cells[6])
                ])
            };
            return new ListRecord(cells, item, null, mobileRows, isEvidence ? "evidence-row" : null);
        }).ToList();
    }

    /// <inheritdoc />
    protected override IReadOnlyList<UiRibbonRegister>? GetRibbonRegisterDefinition(IStringLocalizer localizer)
    {
        return
        [
            new UiRibbonRegister(UiRibbonRegisterKind.Actions,
            [
                new UiRibbonTab(localizer["Ribbon_Group_Navigation"].Value,
                [
                    new UiRibbonAction("Back", localizer["Ribbon_Back"].Value, "<svg><use href='icons/sprite.svg#back'/></svg>", UiRibbonItemSize.Large, false, null, () => { RaiseUiActionRequested("Back"); return Task.CompletedTask; }) { MobileShortcut = true }
                ], Sort: 0)
            ])
        ];
    }

    private static string FormatMemberName(string? memberName, string enumTypeName, IStringLocalizer<Pages> localizer)
    {
        if (string.IsNullOrWhiteSpace(memberName))
        {
            return localizer["Reconciliation_Value_Unreadable"].Value;
        }

        var localized = localizer[$"EnumType_{enumTypeName}_{memberName}"];
        return localized.ResourceNotFound ? memberName : localized.Value;
    }

    private static string FormatPeriodStart(DateTime? periodStart, IStringLocalizer<Pages> localizer)
        => periodStart.HasValue
            ? periodStart.Value.ToString("d", CultureInfo.CurrentCulture)
            : localizer["Reconciliation_Value_Unreadable"].Value;

    private static string FormatPreviousAmount(AccountReconciliationAggregateListItem item, IStringLocalizer<Pages> localizer)
    {
        if (item.PreviousAmount.HasValue)
        {
            return item.PreviousAmount.Value.ToString("C", CultureInfo.CurrentCulture);
        }

        if (!string.IsNullOrWhiteSpace(item.RawValue))
        {
            return localizer["Reconciliation_Value_UnreadableWithRaw", item.RawValue].Value;
        }

        return item.Kind == AggregateDeviationKind.Missing
            ? "-"
            : localizer["Reconciliation_Value_Unreadable"].Value;
    }

    private static string FormatNewAmount(AccountReconciliationAggregateListItem item, IStringLocalizer<Pages> localizer)
    {
        if (item.NewAmount.HasValue)
        {
            return item.NewAmount.Value.ToString("C", CultureInfo.CurrentCulture);
        }

        return item.Kind == AggregateDeviationKind.Surplus
            ? "-"
            : localizer["Reconciliation_Value_Unreadable"].Value;
    }

    private static string FormatDifference(AccountReconciliationAggregateListItem item, IStringLocalizer<Pages> localizer)
    {
        if (item.Difference.HasValue)
        {
            return item.Difference.Value.ToString("C", CultureInfo.CurrentCulture);
        }

        return item.Kind is AggregateDeviationKind.Missing or AggregateDeviationKind.Surplus
            ? "-"
            : localizer["Reconciliation_Value_Unreadable"].Value;
    }
}
