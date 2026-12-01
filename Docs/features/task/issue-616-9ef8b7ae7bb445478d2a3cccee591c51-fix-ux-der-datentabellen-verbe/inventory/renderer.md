# Renderer und Hosting-Komponenten

Alle betroffenen Datentabellen werden von `GenericListPage<TItem>` gerendert. Daneben existieren weitere `.fm-table`-Tabellen, die teilweise dieselbe CSS-Klasse `.wide` nutzen und damit indirekt von globalen `.fm-table.wide`-Regeln betroffen sind.

## `GenericListPage<TItem>`
Datei: `FinanceManager.Web/Components/Pages/GenericListPage.razor`

Zentraler generischer Listen-/Tabellen-Renderer. Wird von `ListPage.razor`, `GenericCardPage.razor` und `SetupMcpTab.razor` eingebettet.

Markup-Aufbau (Desktop-Tabelle):

| Zeile | Element | Beschreibung |
|-------|---------|--------------|
| 14–28 | `.list-filters` | Suchfeld (`.list-filter-search`, nur bei `ShowSearch && Provider.AllowSearchFiltering`) und Datumsbereich (`.list-filter-range` mit zwei `InputDate`, nur bei `ShowRange && Provider.AllowRangeFiltering`) |
| 30–33 | Ladezustand | `LoadingText` solange `Provider.Loading && Items.Count == 0` |
| 37 | `hasPixelWidths` | `Provider.Columns?.Any(c => c.Width.Trim().EndsWith("px", …))` — erkennt **nur** `px`-Endungen; `rem`- und `%`-Breiten lösen `fixed-layout` nicht aus |
| 38 | `.table-responsive .generic-list-table-wrap` | Scroll-Container der Tabelle |
| 39 | `<table class="fm-table wide @(hasPixelWidths ? "fixed-layout" : null)">` | `fixed-layout` wird nur gesetzt, wenn mindestens eine Spalte eine `px`-Breite hat |
| 44–48 | `<thead>` / `<th>` | Pro Spalte Inline-`style`: `text-align` aus `col.Align` plus `width:{col.Width}` (leere Breite → kein `width`-Teil). Kein `colgroup`. Kein `title`-Attribut |
| 53–116 | `<tbody>` / `<tr>` / `<td>` | Zeilen mit `style="cursor:pointer;"` (+ `opacity:.6` bei `Muted`), `@onclick` → `OnItemClicked(rec.Item)`. Zellen: `cellStyle` = `text-align:right;vertical-align:middle;` (bei `Right`-Align) + `width:{col?.Width}` + optional `opacity:.7;color:var(--muted)`. **Kein `title`-Attribut** |
| 71–113 | Zelleninhalt nach `cell.Kind` | `Text`: Plaintext oder `MarkupString` bei `AllowHtml`; `Symbol`: `display:flex`-Container mit `<img src="api/attachments/{SymbolId}/download">` (28px) bzw. Placeholder-SVG + `<span>@cell.Text</span>`; `Currency`: `(cell.Amount ?? 0m).ToString("C", CurrentCulture)` |
| 117–122 | Hint-Zeile | `rec.Hint` → eigene `<tr><td colspan="@rec.Cells.Count">` mit Muted-Styling und `LocalizeInline` |
| 124–127 | Loading-Zeile | `<tr><td colspan="99">LoadingText</td></tr>` bei `Provider.Loading` |
| 131–289 | `.generic-list-mobile-cards` | Mobile Kartenansicht: `rec.MobileRows` (spezialisierte Zeilen, `ListMobileRowKind.Single`/`TwoColumn`, `CssClass`) oder Fallback `GetMobileCells(rec)` (max. 4 Zellen, `ShouldShowCellOnMobile` filtert `placeholder`-Spalte und leere Zellen). `Hint` → `.generic-list-mobile-hint` |
| 290–307 | Fußbereich | `.infinite-sentinel` (bei `CanLoadMore`), `EmptyText` (nur wenn keine Records), `.end-of-list`-Text |

Code-Behind (`@code`, Zeilen 311–464):

| Member | Sichtbarkeit | Kurzbeschreibung |
|--------|-------------|------------------|
| `Provider` | `[Parameter]` `IListProvider?` | Datenquelle (Columns/Records/Items, Filter, Paging) |
| `ItemClick` | `[Parameter]` `EventCallback<object?>` | Zeilen-Klick-Callback |
| `ShowSearch`/`ShowRange` | `[Parameter]` bool (Default `true`) | Sichtbarkeit der Filter |
| `SearchPlaceholder`, `RangeFromLabel`, `RangeToLabel`, `LoadingText`, `EmptyText`, `EndOfListText` | `[Parameter]` string | Texte (Default: englische Literale) |
| `Localizer` | `[Parameter]` `IStringLocalizer?` | Lokalisierung (u. a. `LocalizeInline` für `Hint`-Texte mit `$key`-Platzhaltern) |
| `OnParametersSet` | override | Abonniert `Provider.StateChanged` → `StateHasChanged`; übernimmt `RangeFrom`/`RangeTo` des Providers |
| `OnAfterRenderAsync` | override | Hängt IntersectionObserver per `JS.InvokeVoidAsync("fmInfinite.observe", _sentinel, _selfRef, null)` (`scroll.js`) für Infinite-Scroll |
| `LoadMoreFromJs` | `[JSInvokable]` | `Provider.LoadMoreAsync()`; danach `fmInfinite.refresh` |
| `OnSearchInput` / `OnRangeChanged` | privat | `SetSearch`/`SetRange` + `ResetAndSearch` + `LoadAsync` |
| `OnItemClicked` | privat | `ItemClick.InvokeAsync(item)` |
| `GetMobileCells` / `ShouldShowCellOnMobile` | privat | Mobile-Fallback-Zellenauswahl (Spalte `placeholder` und leere Zellen übersprungen, max. 4) |
| `LocalizeInline` | privat | Ersetzt `$key`-Token via `Localizer` |

- `IJSRuntime` ist bereits injiziert (`@inject IJSRuntime JS`, Zeile 5) und wird für den IntersectionObserver genutzt.
- `DotNetObjectReference<GenericListPage<TItem>>` (`_selfRef`) für JS-Callbacks existiert bereits.

## `ListPage`
Datei: `FinanceManager.Web/Components/Pages/ListPage.razor` — Route `@page "/list/{Kind}/{SubKind?}/{Id?}"`, `@rendermode InteractiveServer`.

| Zeile | Inhalt |
|-------|--------|
| 28–51 | `.card-page-content`-Wrapper: `Ribbon`, Seitentitel, `UploadStatus`, `BackgroundTaskStatusPanel`, `GenericListPage` (Zeilen 39–48, `TItem="object"`, alle Texte aus resx), `EmbeddedPanelHost` |
| 142–167 | `OnParametersSetAsync`: `ListViewModelFactory.Create(Kind, SubKind, Id)` → `_provider`; `SetBackNavigation`, `StateChanged`- und `UiActionRequested`-Subscription, `InitializeAsync` |
| 169–178 | `OnItemClick`: navigiert bei `IListItemNavigation` zu `GetNavigateUrl()` |
| 197–294 | `HandleProviderActionAsync`: Ribbon-Aktionen `New`, `OpenCategories`, `OpenBudgetCategories`, `OpenBudgetReport`, `Back`, `Reload`, `ClearFilter`/`ClearSearch`, `ExportCsv`/`ExportXlsx`, `Import` |
| 60–92 | Generisches Overlay-Hosting (`_overlaySpec`/`DynamicComponent`) |

## `GenericCardPage<TKeyValue>`
Datei: `FinanceManager.Web/Components/Pages/GenericCardPage.razor`

- Zeilen 31–98: Kartenlayout als `<table class="fm-table card card-table">` (Row-Layout 1–2 Felder/Zeile bzw. Legacy `<th>`/`<td>`-Layout) — selbst eine `fm-table`, aber nicht `.wide`.
- Zeilen 104–116: `Provider?.EmbeddedList is BaseListViewModel emb` → `.card-embedded-list`-Wrapper; bei `StatementDraftEntriesListViewModel` mit aktivem Quick-Edit wird stattdessen `QuickEditTable` gerendert, sonst `GenericListPage` (Zeile 113, `SearchPlaceholder`/`RangeFromLabel`/`RangeToLabel` leer → Filter praktisch ausgeblendet).
- `OnEmbeddedItemClick` navigiert über `IListItemNavigation`.

Host: `CardPage.razor` (Zeilen 1–5: Routen `/card/{Kind}[/{SubKind?}][/{Id:guid}|/new]`; Zeile 47: `<GenericCardPage …>`).

Eingebettete Listen (via `BaseCardViewModel.EmbeddedList`, `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs:36`):

| CardViewModel | EmbeddedList-Typ | Datei |
|---------------|------------------|-------|
| `BudgetPurposeCardViewModel` | `BudgetRuleListViewModel` (`EmbeddedList ??= CreateSubViewModel<BudgetRuleListViewModel>()`, u. a. Zeile 50, 597, 619) | `FinanceManager.Web/ViewModels/Budget/BudgetPurposeCardViewModel.cs` |
| `BudgetCategoryCardViewModel` | `BudgetRuleListViewModel` (`InitializeForCategoryAsync`, Zeilen 54–73) | `FinanceManager.Web/ViewModels/Budget/BudgetCategoryCardViewModel.cs` |
| `StatementDraftCardViewModel` | `StatementDraftEntriesListViewModel` (Zeilen 80, 266, 467) | `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs` |

## `SetupMcpTab`
Datei: `FinanceManager.Web/Components/Pages/Setup/SetupMcpTab.razor`

- Zeilen 57–67: bettet `GenericListPage` direkt ein (`Provider="_vm.Accesses"` = `McpAccessListViewModel`, `ShowRange="false"`), erzeugt in `SetupMcpViewModel` (`FinanceManager.Web/ViewModels/Setup/SetupMcpViewModel.cs:36`, `Accesses`-Property Zeile 63).

## Weitere `.fm-table.wide`-Tabellen (nicht via GenericListPage)

Diese Tabellen teilen die Klasse `.wide` und damit die globale Regel `.fm-table.wide { min-width: 1100px; }` aus `app.StatementDraftDetail.css`:

| Datei | Zeile | Kontext |
|-------|-------|---------|
| `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor` | 325 | Eigener `hasPixelWidths`-Check (duplizierte Logik, Zeile 324) + `fixed-layout`; Tabelle **ohne** `.table-responsive`-Wrapper (liegt in `.card-embedded-list`); Header-Breiten teils Inline (`width:6rem` Zeile 351); `title="@rec.Hint"` auf Warn-Indikator (Zeile 373) |
| `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor` | 56 | Overlay-Tabelle in `.table-responsive` mit `max-height: 440px; overflow: auto`; `<td class="wrap">` (Zeile 78) nutzt `.fm-table .wrap`-Regel |
| `FinanceManager.Web/Components/Pages/Setup/SetupAttachmentCategoriesTab.razor` | 38 | Setup-Tabelle in `.table-responsive`; auf Mobile ausgeblendet (`.setup-mobile-cards` stattdessen, `app.Setup.css:287–297`) |

Weitere `.fm-table`-Tabellen ohne `.wide` (von `.fm-table.wide`-Regeln nicht betroffen): `GenericCardPage.razor:32`, `SavingsPlanLinkedAccountsPanel.razor:5`, `PostingRulesPanel.razor:7`, `LinkedIbansPanel.razor:5`, `McpSecurityOverviewPanel.razor:67`, `McpRightsEditor.razor`, `McpAuditPanel.razor:218`, `McpApprovalsPanel.razor:175`, `PositionsExplanationTable.razor:4`, `PortfolioStructureCard.razor:48`, `ReportDashboard.razor` (`.projection-detail-table`, `.postings-table`, `.report-table`), `CashflowTab.razor`, `TimeSeriesTab.razor`, Setup-Tabs (`SetupUpdateTab`, `SetupSecurityTab`, `SetupBackupTab`).

## Gerenderte Ist-Zustände (Belege aus Design-Inventory)

`Docs/design/inventory/html/desktop/list-*.html`/`card-*.html` enthalten gerenderte Seiten-Snapshots und bestätigen den `hasPixelWidths`-Istzustand live:

- `list-accounts.html`, `list-budget-purposes.html`, `list-users.html`, `list-mcp-accesses.html`: `class="fm-table wide fixed-layout"`
- `list-budget-categories.html`, `list-postings-*.html`, `card-statement-draft.html` (Eintragstabelle), `card-budget-purpose.html` (Regeltabelle): `class="fm-table wide "` — **ohne** `fixed-layout` (kein `px` im Spaltenset)
- Header-Breiten als Inline-Styles sichtbar, z. B. `<th style="width:8rem">` (Postings), `<th style="text-align:right;width:120px">` (Budgets) — kein `colgroup`, kein `title` an den Zellen.

## Titel-/Tooltip-Erzeugung heute

- `GenericListPage.razor`: **kein** `title`-Attribut an `<th>`/`<td>` — weder für Header noch für Zellinhalte (kein Treffer für `title=` in der Datei).
- Präzedenzfälle für `title` existieren an anderer Stelle: `QuickEditTable.razor:373` (`title="@rec.Hint"`), `UploadStatus.razor:23` (`title="@ViewModel.CurrentFileName"` auf Dateiname), Ribbon-Buttons (`Ribbon.razor` `GetItemTitle`), Chart-Balken (`AggregateBarChart.razor`, `MiniBarChart.razor`, `ReportKpiTile.razor`) — alle statische `title="-Attribute, keine JS-Messung (`scrollWidth`/`clientWidth`) für bedingte Tooltips vorhanden.
