# Detail-Bestandsaufnahme: Ribbon-Architektur und Listen-ViewModels

Zurück zu [inventory.md](../inventory.md). Gilt für #594, #595, #596, #598.

## 1. Ribbon-Datenmodell

`FinanceManager.Web/ViewModels/Common/RibbonModels.cs`:

- `UiRibbonAction` (record): `(Id, Label, IconSvg, Size, Disabled, Tooltip, Callback)`; init-only-Properties `FileCallback`, `MobileShortcut`, `Hidden`.
- `UiRibbonTab` (record): `(Title, Items, Sort = 0)` — ein Tab wird zu einer Ribbon-Gruppe.
- `UiRibbonRegister` (record): `(Kind, Tabs)`.
- `UiRibbonItemSize { Small, Large }`; `UiRibbonRegisterKind { QuickAccess, Actions, LinkedInfo, Reports, Custom }`.
- `RibbonExtensions.ToUiRibbonGroups` (`FinanceManager.Web/ViewModels/Common/RibbonExtensions.cs:36`): flacht Register → Gruppen ab, Sortierung über `UiRibbonTab.Sort` (Tests nutzen denselben Helper).

## 2. Infrastruktur in BaseViewModel / BaseListViewModel

`FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`:

- `public event UiActionRequested` (~Z. 264) — die Seite (ListPage/CardPage) abonniert es und dispatcht generisch.
- `RaiseUiActionRequested(...)`-Overloads (~Z. 284–301), u. a. mit `UiOverlaySpec`-Payload (Wizard-Overlays).
- `GetRibbonRegisters(localizer)` (~Z. 688–704): ruft eigenes `GetRibbonRegisterDefinition` auf und hängt Register aktiver Kind-ViewModels (z. B. `EmbeddedList`, Sections) an.
- `GetRibbonRegisterDefinition` (Z. 711): Default `null`, Override in den konkreten VMs.
- Kompatibilitäts-Shim `GetRibbon(localizer)` (Z. ~718) → `GetRibbonRegisterDefinition`.

`FinanceManager.Web/ViewModels/Common/BaseListViewModel.cs`:

- `Search` (Z. 54, `private set`), `SetSearch` (Z. 181), `ClearSearch` (Z. 189), `SetRange`, `ClearRange` (Z. 205).
- `ResetAndSearch` (Z. 211–215): leert `Items` und setzt `CanLoadMore = true` — **verändert `Search` nicht** (Reload erhält den Suchbegriff, wie #598 verlangt).
- `AllowRangeFiltering`/`AllowSearchFiltering` (virtuell, Default `true`; `UserListViewModel` setzt `AllowRangeFiltering = false`).
- `LoadAsync()` / `LoadPageAsync(bool resetPaging)` abstrakt/virtual.

## 3. Rendering- und Dispatch-Pfad

`FinanceManager.Web/Components/Pages/ListPage.razor`:

- Ribbon-Render: `<Ribbon TTabEnum="TabId" Provider="(IRibbonProvider)_provider" …/>` (Z. 30).
- `UiActionRequested`-Dispatch (Switch ~Z. 220–291):
  - `"Reload"` (Z. 244–250): `_provider.ResetAndSearch()` + `LoadingBar.RunAsync(() => _provider.LoadAsync())`.
  - `"ClearFilter"`/`"ClearSearch"` (Z. 251–260): `_provider.ClearSearch()` + `ClearRange()` + `ResetAndSearch()` + `LoadAsync()`.
  - `"ExportCsv"`/`"ExportXlsx"` (Z. 261–287), `"Import"` (Z. 288–290), Back-Navigation mit SubKind-Mapping (Z. 225–243).
- Laut `requirement.md` bleibt diese Datei unverändert (generische Behandlung existiert bereits).

`FinanceManager.Web/Components/Ribbon.razor`:

- Rendert Gruppen/Items, `disabled="@item.Disabled"` (~Z. 70); `OnItemClick` (~Z. 319–323) prüft `item.Disabled` und hüllt den Callback in `LoadingBar.RunAsync`.
- `MobileShortcut` rendert Icon-Only-Buttons; `FileCallback` rendert verstecktes `InputFile`-Overlay (Import-Pattern).
- `Disabled` wird bei jedem Render neu aus den `UiRibbonAction`s gelesen — die Bindung an `Search` ist „live", solange `StateHasChanged` läuft.

`FinanceManager.Web/Components/Pages/GenericListPage.razor`:

- Suchfeld `@oninput="OnSearchInput"` (Z. 17) → `SetSearch` + `ResetAndSearch` + `LoadAsync` (~Z. 386–393).
- Range-UI nur wenn `Provider.AllowRangeFiltering` — `UserListViewModel` zeigt kein Range-UI.

`FinanceManager.Web/ViewModels/Common/ListViewModelFactory.cs` (Z. 80–132): routet `list/{kind}`-Arten auf die VMs, darunter `savings-plans/categories`, `securities`, `users`, `mcp-accesses`, `securities/categories`.

## 4. Referenzimplementierung „Ansicht"-Gruppe

`FinanceManager.Web/ViewModels/Contacts/ContactListViewModel.cs:108–125`:

- Manage-Tab `Sort:10`: `New` (Large, `MobileShortcut = true`), `Groups` (Large).
- View-Tab `Ribbon_Group_View` `Sort:30`:
  - `Reload` (Large, `MobileShortcut = true`) → `RaiseUiActionRequested("Reload")`.
  - `ClearFilter` (Small, `Disabled = string.IsNullOrWhiteSpace(Search)`) → `RaiseUiActionRequested("ClearSearch")` (Aktions-ID `ClearFilter`, ausgelöste UI-Aktion `ClearSearch` — historische Divergenz, bleibt lt. Anforderung unverändert).

Varianten-Pattern: `BankAccountListViewModel.cs:130–152` nutzt eine `Ribbon_Group_Filter`-Gruppe `Sort:30` mit `ClearSearch`-Aktion (ID `ClearSearch`, Large, `MobileShortcut`, `Disabled = string.IsNullOrWhiteSpace(Search)`).

## 5. Ist-Stand je betroffenem ViewModel

### 5.1 `SavingsPlanCategoryListViewModel` (#594)

`FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs:83–103`:

- Navigation `Sort:0`: `Back` → `list/savings-plans`.
- Manage `Sort:10`: `New`.
- **Keine Ansicht-Gruppe.** Ladepfad `SavingsPlanCategories_ListAsync` lädt alle Kategorien; `Search` wird serverseitig nicht verwendet (Filterung ggf. clientseitig — ClearSearch wirkt trotzdem über `ListPage`-Generik: `ClearSearch()` + Reload).

### 5.2 `UserListViewModel` (#595)

`FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs:53–75, 118–136`:

- Manage `Sort:10`: `New`. **Keine Ansicht-Gruppe.**
- `LoadAsync` filtert clientseitig: `list.Where(u => u.Username.Contains(search))` — `Search` steuert die Client-Filterung, `Disabled`-Bindung und ClearSearch wirken damit unmittelbar.
- `AllowRangeFiltering = false` (kein Range-UI; `ClearRange()` im ClearSearch-Pfad ist harmlos).

### 5.3 `McpAccessListViewModel` (#596)

`FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs:176–262`:

- Manage `Sort:10`: `New` (Large, `MobileShortcut`, `Disabled = IsMcpDisabled`, Tooltip `Mcp_Disabled_Hint`, öffnet `McpAccessCreateWizard` via `RaiseUiActionRequested("New", UiOverlaySpec)`, Z. 160–169).
- View `Ribbon_Group_View` `Sort:30`: **`Reload` bereits vorhanden** (Z. 195–205, Large, Callback `async () => await LoadAsync()` — direkt, nicht via `RaiseUiActionRequested`).
- Linked `Ribbon_Group_Linked` `Sort:55`: `Approvals`, `AuditLog`, `Security` (Admin-only, `Disabled` für Nicht-Admins, Z. 238–252).
- **Fehlt: `ClearSearch` in der View-Gruppe.** Suche läuft serverseitig: `LoadAsync` reicht `Search` als `q` an `Mcp_ListAccessesAsync(q, skip, take)`.
- Flags: `IsMcpDisabled`, `RequestCreateWizard()`.

### 5.4 `SavingsPlansListViewModel` (#598)

`FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:433–456`:

- Manage `Sort:10`: `New`, `Categories`.
- View `Ribbon_Group_View` `Sort:30`: nur `ToggleActive` — **`Reload` und `ClearSearch` fehlen.**

### 5.5 `SecuritiesListViewModel` (#598)

`FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs:168–230`:

- Manage `Sort:10`; View `Ribbon_Group_View` `Sort:30`: nur `ToggleActive`; Reports `Sort:70`: `PortfolioAnalysisReport`.
- **`Reload` und `ClearSearch` fehlen.** Clientseitige Suche in `LoadAsync` (Z. 56–66).

## 6. resx-Bestand

`FinanceManager.Web/Resources/Pages.resx` / `Pages.de.resx` / `Pages.en.resx` enthalten bereits:

- `Ribbon_Group_View` = „Ansicht"/„View"
- `Ribbon_Reload` = „Neu laden"/„Reload"
- `Ribbon_ClearSearch` = „Suche zurücksetzen"/„Clear search"
- außerdem `Ribbon_Group_Filter`, `Nav_Help`, `Help_SkipToSearch`, `Ribbon_Group_Manage`, `Ribbon_Group_Linked`, `Ribbon_Group_Navigation`, `Ribbon_New`, `Ribbon_Reset`, `Ribbon_Save`, `Ribbon_Delete`, `Ribbon_Back`.

Hinweis: Einige seitenlokale resx unter `Resources/Components/Pages/*.resx` führen eigene `Ribbon_Reload`/`Ribbon_ClearSearch`-Schlüssel mit abweichender deutscher Formulierung (z. B. `Contacts.de.resx` „Suche leeren" vs. `Pages.de.resx` „Suche zurücksetzen"). Die betroffenen List-VMs binden `Pages` — neue Aktionen nutzen die zentralen Schlüssel.

Icons in `icons/sprite.svg` (Bestand): `#refresh` (Reload), `#clear` (Suche zurücksetzen), `#back`, `#plus`, `#undo`, `#save`, `#delete`, `#check`, `#list`, `#key`, `#external`, `#attachment`, `#layers`, `#groups`, `#calendar`, `#security`, `#postings`, `#tag`, `#chart`, `#image`, `#info`, `#settings`, `#accounts`.

## 7. Test-Infrastruktur und betroffene Tests

`FinanceManager.Tests` (xUnit, Moq):

- `FinanceManager.Tests/ViewModels/CardResetRibbonConsistencyTests.cs`: MemberData über Karten-VMs; prüft `GetRibbonRegisters(new PassthroughLocalizer())`, Gruppentitel `Ribbon_Group_Manage`, Aktionsreihenfolge, `UiRibbonItemSize`, Icon `#undo`, Label `Ribbon_Reset`, `Disabled`, `MobileShortcut=false` — direkte Vorlage für einen konsistenten Listen-Ribbon-Test.
- `FinanceManager.Tests/Web/ViewModels/ContactsViewModelTests.cs:168–232`: Tab-Titel `Ribbon_Group_Manage`/`Ribbon_Group_View`, ID-Sequenzen `{New,Groups}`/`{Reload,ClearFilter}`, Sizes; `SetFilterAsync_…` akzeptiert `ClearFilter` oder `ClearSearch`.
- `FinanceManager.Tests/Web/ViewModels/McpAccessListNewActionTests.cs`: SP-Aufbau mit `TestCurrentUserService` + `TestLocalizer` + `Mock<IApiClient>`; `FindNewAction` über `GetRibbonRegisters`; assertiert `Disabled` und `UiActionRequested`-Payload.
- `FinanceManager.Tests/ViewModels/RibbonConfigTests.cs`: `GetTabs`-Helper; abgedeckt sind `BankAccountListViewModel` (konditionale Nav-Gruppe), `BudgetReportViewModel`, `SecuritiesListViewModel` (Manage/View/Reports — Z. 226–260, assertiert Gruppen/Reihenfolge), `SecurityCardViewModel`, `SetupCardViewModel` (Sort über eigene + Section-VMs).
- `FinanceManager.Tests/Web/UsersViewModelTests.cs:265–278`: **aktuell `Assert.Equal(1, groups.Count)` + `DoesNotContain … "Ribbon_Group_View"` — muss mit #595 angepasst werden.** Außerdem `Search_ShouldFilterByUsername` (Z. 234) als Testanker für Client-Filterung.
- `FinanceManager.Tests/ViewModels/SavingsPlanCategoriesViewModelTests.cs:85–97`: `Ribbon_Has_Actions` prüft tolerant nur `Back`/`New` — bleibt grün, kann aber erweitert werden.
- `FinanceManager.Tests/ViewModels/SecuritiesListViewModelTests.cs`, `SavingsPlansViewModelTests.cs`: Initialisierungs-/Toggle-Tests, bisher keine Ribbon-Assertions für die View-Gruppe.
- Localizer-Pattern: Passthrough/Fake-Localizer geben den Schlüssel als Wert zurück → Assertions vergleichen literale resx-Schlüssel (`"Ribbon_Group_View"`), nicht Übersetzungen.

## 8. Zielbild je Issue (aus requirement.md, hier als Delta zum Ist)

- #594: Neue Tab `Ribbon_Group_View` `Sort:30` in `SavingsPlanCategoryListViewModel` mit `Reload` (Large, `#refresh`) und `ClearSearch` (Small, `#clear`, `Disabled = string.IsNullOrWhiteSpace(Search)`); Bestand (Nav 0, Manage 10) unverändert.
- #595: Gleiche Gruppe `Sort:30` hinter Manage `Sort:10` in `UserListViewModel`; Reload/ClearSearch müssen mit clientseitigem `LoadAsync`-Filter funktionieren.
- #596: `ClearSearch`-Aktion in bestehender View-Gruppe von `McpAccessListViewModel` einreihen (kein paralleler Tab).
- #598: `Reload` (Large, Suchbegriff bleibt durch `ResetAndSearch`-Semantik erhalten) + `ClearSearch` (Small) in den bestehenden View-Gruppen von `SavingsPlansListViewModel` und `SecuritiesListViewModel`; `ToggleActive`/`PortfolioAnalysisReport` bleiben.
