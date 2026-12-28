using FinanceManager.Shared.Dtos;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Components;
using FinanceManager.Web.Extensions;
using FinanceManager.Shared.Dtos.Securities;
using FinanceManager.Shared.Dtos.Postings;

namespace FinanceManager.Web.ViewModels.Securities;

/// <summary>
/// List view model for securities. Responsible for loading securities, preparing display symbol mapping
/// and building list records for UI rendering.
/// </summary>
public sealed partial class SecuritiesListViewModel : BaseListViewModel<SecurityListItem>
{
    private readonly FinanceManager.Shared.IApiClient _api;
    private readonly NavigationManager _nav;

    /// <summary>
    /// Initializes a new instance of <see cref="SecuritiesListViewModel"/>.
    /// </summary>
    /// <param name="sp">Service provider used to resolve required services such as the API client and navigation manager.</param>
    public SecuritiesListViewModel(IServiceProvider sp) : base(sp)
    {
        _api = sp.GetRequiredService<FinanceManager.Shared.IApiClient>();
        _nav = sp.GetRequiredService<NavigationManager>();
    }

    /// <summary>
    /// Securities are master data without a list-relevant date — the date range filter is not offered.
    /// </summary>
    public override bool AllowRangeFiltering => false;

    /// <summary>
    /// When true only active securities are loaded; when false archived securities are included as well.
    /// </summary>
    public bool OnlyActive { get; private set; } = true;

    // mapping securityId -> display symbol attachment id (security symbol or category fallback)
    private readonly Dictionary<Guid, Guid?> _displaySymbolBySecurity = new();

    /// <summary>
    /// Loads the securities list from the API and prepares internal caches used for rendering.
    /// On failure the items collection is cleared and the view state is updated.
    /// </summary>
    /// <param name="ct">Cancellation token used to cancel the operation.</param>
    /// <returns>A task that completes when loading has finished.</returns>
    /// <exception cref="OperationCanceledException">Thrown when the provided cancellation token requests cancellation.</exception>
    public async Task LoadAsync(CancellationToken ct = default)
    {
        var loadGeneration = BeginIndependentListLoad();
        try
        {
            await LoadCoreAsync(loadGeneration, ct);
        }
        finally
        {
            CompleteIndependentListLoad(loadGeneration);
        }
    }

    private async Task LoadCoreAsync(long loadGeneration, CancellationToken ct)
    {
        if (!IsAuthenticated) { return; }
        try
        {
            var list = await _api.Securities_ListAsync(OnlyActive, ct);
            if (!IsCurrentLoadGeneration(loadGeneration))
            {
                return;
            }

            var search = Search?.Trim();
            var filtered = string.IsNullOrEmpty(search)
                ? list
                : list.Where(s =>
                    (s.Name?.Contains(search, StringComparison.OrdinalIgnoreCase) == true)
                    || (s.Identifier?.Contains(search, StringComparison.OrdinalIgnoreCase) == true)
                    || (s.AlphaVantageCode?.Contains(search, StringComparison.OrdinalIgnoreCase) == true)
                    || (s.CategoryName?.Contains(search, StringComparison.OrdinalIgnoreCase) == true));
            Items.Clear();
            Items.AddRange(filtered.Select(s => new SecurityListItem(s.Id, s.Name ?? string.Empty, s.Identifier ?? string.Empty, s.AlphaVantageCode, s.CategoryId, s.CategoryName, s.IsActive, s.SymbolAttachmentId)));
        }
        catch (Exception ex)
        {
            if (!IsCurrentLoadGeneration(loadGeneration))
            {
                return;
            }

            Items.Clear();
            _displaySymbolBySecurity.Clear();
            SetError(_api.LastErrorCode ?? "Error_Unhandled", _api.LastError ?? ex.Message);
            RaiseStateChanged();
            return;
        }

        // Load categories to get category symbol fallbacks
        var categorySymbolMap = new Dictionary<Guid, Guid?>();
        try
        {
            var clist = await _api.SecurityCategories_ListAsync(ct);
            if (!IsCurrentLoadGeneration(loadGeneration))
            {
                return;
            }

            foreach (var c in clist)
            {
                if (c.Id != Guid.Empty)
                {
                    categorySymbolMap[c.Id] = c.SymbolAttachmentId;
                }
            }
        }
        catch { }

        if (!IsCurrentLoadGeneration(loadGeneration))
        {
            return;
        }

        _displaySymbolBySecurity.Clear();
        foreach (var s in Items)
        {
            Guid? display = null;
            if (s.SymbolId.HasValue)
            {
                display = s.SymbolId;
            }
            else if (s.CategoryId.HasValue)
            {
                if (categorySymbolMap.TryGetValue(s.CategoryId.Value, out var catSym) && catSym.HasValue)
                {
                    display = catSym;
                }
            }
            _displaySymbolBySecurity[s.Id] = display;
        }

        BuildRecords();
        RaiseStateChanged();
    }

    /// <summary>
    /// Toggles the OnlyActive filter and reinitializes the view model.
    /// </summary>
    public void ToggleActive()
    {
        OnlyActive = !OnlyActive;
        _ = InitializeAsync();
        RaiseStateChanged();
    }

    /// <summary>
    /// Loads a page of securities. This implementation delegates to <see cref="LoadAsync"/>
    /// which currently loads the full list and disables further paging.
    /// </summary>
    /// <param name="resetPaging">When true reset paging state; ignored by the current implementation.</param>
    /// <param name="loadGeneration">Generation assigned centrally to this page load.</param>
    protected override async Task LoadPageAsync(bool resetPaging, long loadGeneration)
    {
        // For generic list provider load we delegate to the full-list core logic and disable paging
        await LoadCoreAsync(loadGeneration, CancellationToken.None);
        if (IsCurrentLoadGeneration(loadGeneration))
        {
            CanLoadMore = false;
        }
    }

    /// <summary>
    /// Builds the list columns and records used by the UI renderer from the current <see cref="FinanceManager.Web.ViewModels.Common.BaseListViewModel{TItem}.Items"/> collection.
    /// </summary>
    protected override void BuildRecords()
    {
        var L = ServiceProvider.GetRequiredService<IStringLocalizer<Pages>>();
        Columns = new List<ListColumn>
        {
            new ListColumn("symbol", string.Empty, "56px", ListColumnAlign.Left),
            new ListColumn("name", L["List_Th_Name"], "", ListColumnAlign.Left),
            new ListColumn("identifier", L["List_Th_Identifier"], "", ListColumnAlign.Left),
            new ListColumn("alphavantage", L["List_Th_AlphaVantage"], "", ListColumnAlign.Left),
            new ListColumn("category", L["List_Th_Category"], "120px", ListColumnAlign.Left),
            new ListColumn("status", L["List_Th_Status"], "120px", ListColumnAlign.Left)
        };

        Records = Items.Select(i => new ListRecord(new List<ListCell>
        {
            new ListCell(ListCellKind.Symbol, SymbolId: _displaySymbolBySecurity.TryGetValue(i.Id, out var sym) ? sym : null),
            new ListCell(ListCellKind.Text, Text: i.Name),
            new ListCell(ListCellKind.Text, Text: i.Identifier),
            new ListCell(ListCellKind.Text, Text: string.IsNullOrWhiteSpace(i.AlphaVantageCode) ? "-" : i.AlphaVantageCode),
            new ListCell(ListCellKind.Text, Text: string.IsNullOrWhiteSpace(i.CategoryName) ? "-" : i.CategoryName),
            new ListCell(ListCellKind.Text, Text: i.IsActive ? (ServiceProvider.GetRequiredService<IStringLocalizer<Pages>>()?[
                "StatusActive"].Value ?? "Active") : (ServiceProvider.GetRequiredService<IStringLocalizer<Pages>>()?["StatusArchived"].Value ?? "Archived"))
        }, i)).ToList();
    }

    /// <summary>
    /// Builds ribbon register definitions for the securities list including actions and filter toggles.
    /// </summary>
    /// <param name="localizer">Localizer used to resolve UI labels.</param>
    /// <returns>Collection of ribbon registers describing available tabs and actions.</returns>
    protected override IReadOnlyList<UiRibbonRegister>? GetRibbonRegisterDefinition(IStringLocalizer localizer)
    {
        // Actions tab
        var actions = new List<UiRibbonAction>
        {
            new UiRibbonAction(
                "New",
                localizer["Ribbon_New"].Value,
                "<svg><use href='icons/sprite.svg#plus'/></svg>",
                UiRibbonItemSize.Large,
                false,
                null,
                new Func<Task>(() => { RaiseUiActionRequested("New"); return Task.CompletedTask; })
            )
            { MobileShortcut = true },
            new UiRibbonAction(
                "Categories",
                localizer["Ribbon_Categories"].Value,
                "<svg><use href='icons/sprite.svg#groups'/></svg>",
                UiRibbonItemSize.Large,
                false,
                null,
                () => { RaiseUiActionRequested("OpenCategories"); return Task.CompletedTask; }
            )
        };

        var view = new List<UiRibbonAction>
        {
            new UiRibbonAction(
                "Reload",
                localizer["Ribbon_Reload"].Value,
                "<svg><use href='icons/sprite.svg#refresh'/></svg>",
                UiRibbonItemSize.Large,
                false,
                null,
                new Func<Task>(() => { RaiseUiActionRequested("Reload"); return Task.CompletedTask; })
            )
            { MobileShortcut = true },
            new UiRibbonAction(
                "ClearSearch",
                localizer["Ribbon_ClearSearch"].Value,
                "<svg><use href='icons/sprite.svg#clear'/></svg>",
                UiRibbonItemSize.Small,
                string.IsNullOrWhiteSpace(Search),
                null,
                new Func<Task>(() => { RaiseUiActionRequested("ClearSearch"); return Task.CompletedTask; })
            ),
            new UiRibbonAction(
                "ToggleActive",
                localizer["Ribbon_ToggleActive"].Value,
                "<svg><use href='icons/sprite.svg#check'/></svg>",
                UiRibbonItemSize.Small,
                false,
                null,
                new Func<Task>(() => { ToggleActive(); return Task.CompletedTask; })
            )
        };

        var reports = new List<UiRibbonAction>
        {
            new UiRibbonAction(
                "PortfolioAnalysisReport",
                localizer["Ribbon_PortfolioAnalysisReport"].Value,
                "<svg><use href='icons/sprite.svg#chart'/></svg>",
                UiRibbonItemSize.Large,
                false,
                null,
                () => { _nav.NavigateTo("portfolio/analysis-report"); return Task.CompletedTask; }
            )
        };

        var tabsActions = new List<UiRibbonTab>
        {
            new UiRibbonTab(localizer["Ribbon_Group_Manage"].Value, actions, Sort: 10),
            new UiRibbonTab(localizer["Ribbon_Group_View"].Value, view, Sort: 30),
            new UiRibbonTab(localizer["Ribbon_Group_Reports"].Value, reports, Sort: 70)
        };

        return new List<UiRibbonRegister>
        {
            new UiRibbonRegister(UiRibbonRegisterKind.Actions, tabsActions)
        };
    }

    /// <summary>
    /// Returns the attachment id used as display symbol for the provided security or category fallback.
    /// </summary>
    /// <param name="security">List item representing the security. May be <c>null</c>.</param>
    /// <returns>Attachment id to use for the symbol or <c>null</c> when none is available.</returns>
    public Guid? GetDisplaySymbolAttachmentId(SecurityListItem security)
    {
        if (security == null) return null;
        return _displaySymbolBySecurity.TryGetValue(security.Id, out var v) ? v : null;
    }
}
