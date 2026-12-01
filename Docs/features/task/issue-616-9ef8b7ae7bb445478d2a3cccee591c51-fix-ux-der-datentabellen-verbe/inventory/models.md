# Datenmodelle (Listen-Rendering)

Alle Rendering-Records liegen in `FinanceManager.Web/ViewModels/Common/ListRendering.cs`.

## `ListColumn`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs:53`

`public sealed record ListColumn(string Key, string Title, string? Width = null, ListColumnAlign Align = ListColumnAlign.Left);`

| Parameter | Typ | Beschreibung / Zweck |
|-----------|-----|----------------------|
| `Key` | `string` | Eindeutiger Spaltenschlüssel; Sonderrolle `"placeholder"` (in `GenericListPage.ShouldShowCellOnMobile` für die mobile Kartenansicht ausgeblendet, `GenericListPage.razor:439`) |
| `Title` | `string` | Lokalisierter Spaltenkopf |
| `Width` | `string?` | Freier CSS-Breitenstring (Beispiele im XML-Doc: `"18%"`, `"48px"`); in der Praxis `px`, `rem`, `%`, leer/`""` oder `null` gemischt. Wird **unverändert** als Inline-`width:` in `th`/`td` gerendert (`GenericListPage.razor:47`, `:64`) |
| `Align` | `ListColumnAlign` | Ausrichtung (`Left`/`Center`/`Right`), wirkt auf `th` (`text-align`) und `td` (`text-align:right` + `vertical-align:middle` nur bei `Right`) |

Es existiert **kein** Feld für „fixe vs. flexible Spalte", Mindestbreite oder Tooltip-Steuerung.

## `ListCell`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs:67`

`public sealed record ListCell(ListCellKind Kind, string? Text = null, Guid? SymbolId = null, decimal? Amount = null, string? IconUrl = null, bool Muted = false, bool AllowHtml = false);`

| Parameter | Typ | Beschreibung / Zweck |
|-----------|-----|----------------------|
| `Kind` | `ListCellKind` | `Text` / `Symbol` / `Currency` — steuert, welche Properties gerendert werden |
| `Text` | `string?` | Textinhalt (bei `AllowHtml` rohes HTML als `MarkupString`) |
| `SymbolId` | `Guid?` | Attachment-ID → `api/attachments/{id}/download` |
| `Amount` | `decimal?` | Betrag → `ToString("C", CurrentCulture)` |
| `IconUrl` | `string?` | In `GenericListPage`/`GenericCardPage` **nicht gerendert** — derzeit ungenutztes Property |
| `Muted` | `bool` | Zelle gedimmt (`opacity:.7;color:var(--muted)`); `rec.Cells.Any(c => c.Muted)` dimmt die ganze Zeile |
| `AllowHtml` | `bool` | `Text` als `(MarkupString)` (nur servergeneriertes Markup erlaubt, laut XML-Doc) |

Keine Tooltip-/Title-Property.

## `ListRecord`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs:111`

`public sealed record ListRecord(IReadOnlyList<ListCell> Cells, object? Item = null, string? Hint = null, IReadOnlyList<ListMobileRow>? MobileRows = null);`

| Parameter | Typ | Beschreibung / Zweck |
|-----------|-----|----------------------|
| `Cells` | `IReadOnlyList<ListCell>` | Zellen pro Zeile; Index-Zuordnung zu `Columns` per Position (`GenericListPage.razor:62`) |
| `Item` | `object?` | Payload für Klick-Navigation (`IListItemNavigation`) |
| `Hint` | `string?` | Hinweiszeile unter dem Datensatz (`colspan` über `Cells.Count`); `$key`-Token via `LocalizeInline` ersetzt |
| `MobileRows` | `IReadOnlyList<ListMobileRow>?` | Spezialisierte mobile Kartenzeilen (sonst generischer Fallback) |

## `ListMobileRow` / `ListMobileCell`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs:101`, `:92`

- `ListMobileRow(IReadOnlyList<ListMobileCell> Cells, ListMobileRowKind Kind = Single, string? CssClass = null)` — `TwoColumn` rendert zwei Spalten (`grid-template-columns: minmax(0,1fr) minmax(0,1fr)`, `app.css:1000–1005`).
- `ListMobileCell(string? Label, ListCell Cell, string? CssClass = null)` — Label über Wert in der mobilen Karte.

## `CardField` / `CardRow` / `CardRecord`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs:147`, `:279`, `:288`

Kartenmodelle für `GenericCardPage` — für diese Anforderung nur relevant, weil die eingebettete Liste unter der Karte gerendert wird; die Kartenfelder selbst sind nicht Teil des Tabellen-Renderings.

## Enums (alle in `ListRendering.cs`)

| Enum | Werte | Abgesichert durch |
|------|-------|-------------------|
| `ListCellKind` | `Text`, `Symbol`, `Currency` | `EnumCoverageTests.ListCellKind_Values` (`FinanceManager.Tests/Common/EnumCoverageTests.cs:89–93`) |
| `ListColumnAlign` | `Left`, `Center`, `Right` | `EnumCoverageTests.ListColumnAlign_Values` (`:99–103`) |
| `ListMobileRowKind` | `Single`, `TwoColumn` | **nicht** in `EnumCoverageTests` aufgeführt |
| `CardFieldKind` | `Text`, `Date`, `Boolean`, `Symbol`, `Currency` | `EnumCoverageTests.CardFieldKind_Values` (`:109–115`) |

## `BaseListViewModel` / `BaseListViewModel<TItem>`
Datei: `FinanceManager.Web/ViewModels/Common/BaseListViewModel.cs`

Basisklasse aller Listen-ViewModels (implementiert `IListProvider`):

| Member | Sichtbarkeit | Kurzbeschreibung |
|--------|-------------|------------------|
| `Items` | `List<TItem>` public | Geladene Elemente |
| `Columns` | `IReadOnlyList<ListColumn>` public/protected set | In `BuildRecords()` der Ableitungen gesetzt |
| `Records` | `IReadOnlyList<ListRecord>` public/protected set | Aus `Items` gebaut |
| `AllowRangeFiltering` / `AllowSearchFiltering` | virtual bool | Steuert Filter-UI |
| `BuildRecords()` | protected virtual | Default: 1 Spalte `("__default","Item")` + ToString-Zelle (Zeile 168) |
| `LoadAsync` / `LoadMoreAsync` / `LoadPageAsync` | public/protected abstract | Paging |
| `SetSearch`/`SetRange`/`ClearSearch`/`ClearRange`/`ResetAndSearch` | public | Filter-API |
| Quick-Edit-Region (Zeilen 217–281): `EditableFields`, `IsQuickEditActive`, `IsRowEditable`, `BeginQuickEditAsync`, `EndQuickEditAsync`, `CollectChangedRows`, `ValidateRow` | virtual | Basis für `StatementDraftEntriesListViewModel`-Quick-Edit |

## `BaseCardViewModel`
Datei: `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs:36`

- `public BaseListViewModel? EmbeddedList { get; set; }` — die von `GenericCardPage` unterhalb der Karte gerenderte Liste.
