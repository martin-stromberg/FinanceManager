# Interfaces

## `IListProvider`
Datei: `FinanceManager.Web/ViewModels/Common/IListProvider.cs`

Contract aller Listen-ViewModels; einzige Datenquelle des `GenericListPage`-Renderers (`Provider`-Parameter).

| Methode / Property | Parameter | Rückgabewert | Zweck |
|--------------------|-----------|--------------|-------|
| `Items` | — | `IReadOnlyList<object>` | Geladene Elemente |
| `CanLoadMore` | — | `bool` | Weitere Seiten verfügbar (steuert `.infinite-sentinel`) |
| `Loading` | — | `bool` | Ladezustand |
| `Search` | — | `string` | Aktueller Suchstring |
| `RangeFrom` / `RangeTo` | — | `DateTime?` | Datumsfilter |
| `Columns` | — | `IReadOnlyList<ListColumn>` | **Spaltendefinitionen inkl. `Width`-CSS-Strings** |
| `Records` | — | `IReadOnlyList<ListRecord>` | Gerenderte Zeilen |
| `AllowRangeFiltering` / `AllowSearchFiltering` | — | `bool` | Filter-Sichtbarkeit |
| `StateChanged` | — | `event EventHandler?` | UI-Re-Render-Trigger |
| `InitializeAsync()` | — | `Task` | Init + Erstladung |
| `LoadAsync()` | — | `Task` | Erste Seite laden |
| `LoadMoreAsync()` | — | `Task` | Nächste Seite |
| `ClearSearch()` / `ClearRange()` | — | `void` | Filter zurücksetzen |
| `SetSearch(string)` | `value` | `void` | Suchstring setzen |
| `SetRange(DateTime?, DateTime?)` | `from`, `to` | `void` | Datumsbereich setzen |
| `ResetAndSearch()` | — | `void` | Items zurücksetzen |
| `GetRibbonRegisters(IStringLocalizer)` | `localizer` | `IReadOnlyList<UiRibbonRegister>?` | Ribbon-Gruppen |

Kein Member für Spaltenlayout-/Tooltip-Steuerung; `Width` lebt ausschließlich in `ListColumn`.

Implementierungen: `BaseListViewModel<TItem>` (abstrakt) → konkret alle `*ListViewModel` (siehe [viewmodels.md](viewmodels.md)); Test-Doubles `TestListProvider`/`MobileRowsProvider` in `GenericListPageTests_MobileFilters.cs`.

## `IListItemNavigation`
Datei: `FinanceManager.Web/ViewModels/ListViewModelFactory.cs:14`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetNavigateUrl()` | — | `string` | Relative Ziel-URL für Zeilen-Klick (`ListPage.OnItemClick`, `GenericCardPage.OnEmbeddedItemClick`, `SetupMcpTab.OnItemClick`) |

## `IRibbonProvider`
Implementiert von `BaseViewModel` (alle `*ListViewModel` erben); liefert `GetRibbonRegisters` — für die Tabellen-UX nur indirekt relevant (Ribbon-Gruppen über der Liste).

## `IUploadFilesViewModel`
Datei: `FinanceManager.Web/ViewModels/Common/` — von `ListPage` an `UploadStatus` weitergegeben; tabellenunspezifisch.
