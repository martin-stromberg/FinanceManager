using System.Globalization;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Shared.Dtos.Admin;
using FinanceManager.Web.Components.Accounts;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.Localization;

namespace FinanceManager.Web.ViewModels.Accounts;

/// <summary>
/// Read-only list view model of the one-time account reconciliation protocol. It loads the run header
/// and pages of account entries; unreadable and not computable values stay nullable end-to-end.
/// </summary>
public sealed class AccountReconciliationListViewModel : BaseListViewModel<AccountReconciliationListItem>
{
    private const int PageSize = 50;
    private int _skip;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountReconciliationListViewModel"/> class.
    /// </summary>
    /// <param name="serviceProvider">Service provider used to resolve dependencies.</param>
    public AccountReconciliationListViewModel(IServiceProvider serviceProvider)
        : base(serviceProvider)
    {
    }

    /// <inheritdoc />
    public override bool AllowRangeFiltering => false;

    /// <inheritdoc />
    public override bool AllowSearchFiltering => false;

    /// <summary>
    /// Run header of the reconciliation protocol, or null when no reconciliation was required for the user.
    /// </summary>
    public AccountReconciliationRunDto? Run { get; private set; }

    /// <summary>
    /// Background task types relevant for this protocol view.
    /// </summary>
    public override BackgroundTaskType[]? VisibleBackgroundTaskTypes => [BackgroundTaskType.AccountReconciliation];

    /// <inheritdoc />
    protected override async Task LoadPageAsync(bool resetPaging, long loadGeneration)
    {
        try
        {
            if (resetPaging)
            {
                _skip = 0;
                Run = await ApiClient.AccountReconciliation_GetRunAsync().ConfigureAwait(false);
            }

            if (!IsCurrentLoadGeneration(loadGeneration))
            {
                return;
            }

            if (Run == null)
            {
                if (resetPaging)
                {
                    Items.Clear();
                }
                CanLoadMore = false;
                return;
            }

            var page = await ApiClient.AccountReconciliation_ListEntriesAsync(_skip, PageSize).ConfigureAwait(false);
            if (!IsCurrentLoadGeneration(loadGeneration))
            {
                return;
            }

            if (resetPaging)
            {
                Items.Clear();
            }

            var returnUrl = Navigation.Uri;
            Items.AddRange(page.Select(dto => AccountReconciliationListItem.FromDto(dto, returnUrl)));
            _skip += PageSize;
            CanLoadMore = page.Count >= PageSize;
        }
        catch (Exception ex)
        {
            if (!IsCurrentLoadGeneration(loadGeneration))
            {
                return;
            }

            SetError(ApiClient.LastErrorCode ?? null, ApiClient.LastError ?? ex.Message);
            CanLoadMore = false;
        }
    }

    /// <inheritdoc />
    protected override void BuildRecords()
    {
        var localizer = ServiceProvider.GetRequiredService<IStringLocalizer<Pages>>();
        // Desktop columns are deliberately limited to the values needed to scan and compare
        // accounts: eleven columns forced fixed-layout cells into one-letter ellipses already at
        // 1280 px (usability review). The aggregate deviation counts moved into the account
        // context of the detail view; the specialized mobile rows still carry every value.
        Columns =
        [
            new ListColumn("account", localizer["List_Th_Reconciliation_Account"], "22%", ListColumnAlign.Left),
            new ListColumn("source", localizer["List_Th_Reconciliation_Source"], "12%", ListColumnAlign.Left),
            new ListColumn("previous", localizer["List_Th_Reconciliation_PreviousBalance"], "14%", ListColumnAlign.Right),
            new ListColumn("new", localizer["List_Th_Reconciliation_NewBalance"], "14%", ListColumnAlign.Right),
            new ListColumn("difference", localizer["List_Th_Reconciliation_Difference"], "14%", ListColumnAlign.Right),
            new ListColumn("status", localizer["List_Th_Reconciliation_Status"], "10%", ListColumnAlign.Left),
            new ListColumn("captured", localizer["List_Th_Reconciliation_CapturedUtc"], "14%", ListColumnAlign.Left)
        ];

        Records = Items.Select(item =>
        {
            var cells = new List<ListCell>
            {
                new(ListCellKind.Text, Text: DisplayAccountName(item.AccountName, localizer)),
                new(ListCellKind.Text, Text: localizer[$"EnumType_AccountReconciliationBaselineSource_{item.BaselineSource}"].Value),
                new(ListCellKind.Text, Text: FormatAmount(item.PreviousBalance, item.PreviousBalanceRaw, localizer)),
                new(ListCellKind.Text, Text: FormatTargetAmount(item.NewBalance, localizer)),
                new(ListCellKind.Text, Text: FormatDifference(item.Difference, item.NewBalance, item.PreviousBalanceRaw, localizer)),
                new(ListCellKind.Text, Text: localizer[$"EnumType_AccountReconciliationEntryStatus_{item.Status}"].Value),
                new(ListCellKind.Text, Text: item.CapturedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
            };
            // Rows with unreadable or not computable values are evidence the user must act on:
            // they are never dimmed like disabled rows but highlighted with full contrast.
            var isEvidence = item.PreviousBalanceRaw != null || !item.NewBalance.HasValue || item.UnreadableAggregateCount > 0;
            // Specialized mobile rows: the generic fallback is limited to four columns and would hide
            // difference, aggregate counts and status of this evidence view on small viewports, so all
            // values are mapped explicitly with localized titles. The mobile card stacks vertically
            // and can afford the deviation counts the slim desktop table no longer shows.
            var aggregateCells = new List<ListCell>
            {
                new(ListCellKind.Text, Text: item.WrongAggregateCount.ToString(CultureInfo.CurrentCulture)),
                new(ListCellKind.Text, Text: item.MissingAggregateCount.ToString(CultureInfo.CurrentCulture)),
                new(ListCellKind.Text, Text: item.SurplusAggregateCount.ToString(CultureInfo.CurrentCulture)),
                new(ListCellKind.Text, Text: item.UnreadableAggregateCount.ToString(CultureInfo.CurrentCulture))
            };
            var mobileRows = new List<ListMobileRow>
            {
                new(
                [
                    new ListMobileCell(null, cells[0])
                ]),
                new(
                [
                    new ListMobileCell(Columns[1].Title, cells[1]),
                    new ListMobileCell(Columns[5].Title, cells[5])
                ], ListMobileRowKind.TwoColumn),
                new(
                [
                    new ListMobileCell(Columns[2].Title, cells[2]),
                    new ListMobileCell(Columns[3].Title, cells[3])
                ], ListMobileRowKind.TwoColumn),
                new(
                [
                    new ListMobileCell(Columns[4].Title, cells[4]),
                    new ListMobileCell(Columns[6].Title, cells[6])
                ], ListMobileRowKind.TwoColumn),
                new(
                [
                    new ListMobileCell(localizer["List_Th_Reconciliation_WrongAggregates"].Value, aggregateCells[0]),
                    new ListMobileCell(localizer["List_Th_Reconciliation_MissingAggregates"].Value, aggregateCells[1])
                ], ListMobileRowKind.TwoColumn),
                new(
                [
                    new ListMobileCell(localizer["List_Th_Reconciliation_SurplusAggregates"].Value, aggregateCells[2]),
                    new ListMobileCell(localizer["List_Th_Reconciliation_UnreadableAggregates"].Value, aggregateCells[3])
                ], ListMobileRowKind.TwoColumn)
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

    /// <inheritdoc />
    public override IReadOnlyList<EmbeddedPanelSpec> GetEmbeddedPanelSpecs(EmbeddedPanelPosition position)
    {
        if (position != EmbeddedPanelPosition.AfterList)
        {
            return Array.Empty<EmbeddedPanelSpec>();
        }

        return
        [
            new EmbeddedPanelSpec(
                typeof(AccountReconciliationSummary),
                new Dictionary<string, object?> { ["Run"] = Run, ["Entries"] = Items.ToList() },
                EmbeddedPanelPosition.AfterList)
        ];
    }

    private static string DisplayAccountName(string accountName, IStringLocalizer<Pages> localizer)
        => string.IsNullOrWhiteSpace(accountName) ? localizer["Reconciliation_UnnamedAccount"].Value : accountName;

    private static string FormatAmount(decimal? amount, string? rawValue, IStringLocalizer<Pages> localizer)
    {
        if (amount.HasValue)
        {
            return amount.Value.ToString("C", CultureInfo.CurrentCulture);
        }

        if (!string.IsNullOrWhiteSpace(rawValue))
        {
            return localizer["Reconciliation_Value_UnreadableWithRaw", rawValue].Value;
        }

        return localizer["Reconciliation_Value_Unreadable"].Value;
    }

    private static string FormatTargetAmount(decimal? amount, IStringLocalizer<Pages> localizer)
        => amount.HasValue
            ? amount.Value.ToString("C", CultureInfo.CurrentCulture)
            : localizer["Reconciliation_Value_NotComputable"].Value;

    private static string FormatDifference(decimal? difference, decimal? newBalance, string? previousRaw, IStringLocalizer<Pages> localizer)
    {
        if (difference.HasValue)
        {
            return difference.Value.ToString("C", CultureInfo.CurrentCulture);
        }

        if (!string.IsNullOrWhiteSpace(previousRaw))
        {
            return localizer["Reconciliation_Value_Unreadable"].Value;
        }

        return newBalance.HasValue
            ? localizer["Reconciliation_Value_Unreadable"].Value
            : localizer["Reconciliation_Value_NotComputable"].Value;
    }
}
