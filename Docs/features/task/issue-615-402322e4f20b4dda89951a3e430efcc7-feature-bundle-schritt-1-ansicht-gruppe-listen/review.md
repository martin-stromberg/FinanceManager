# Plan-Review – Schritt 1: Einheitliche „Ansicht"-Gruppe auf Übersichtslisten (#594, #595, #596, #598)

Geprüft: Arbeitsstand auf `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen` gegen `plan.md`/`requirement.md`. Diff-Basis: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle` (Working Tree inkl. untracked E2E-Datei; die Codeänderungen sind zum Prüfzeitpunkt noch uncommittet).

## Ergebnis

**Status:** Vollständig umgesetzt

## Abdeckung je Planelement

| Planelement | Status | Fundstelle / Befund |
|---|---|---|
| `SavingsPlanCategoryListViewModel`: neue View-Gruppe (`Ribbon_Group_View`, `Sort: 30`) mit `Reload` (Large, `#refresh`, `MobileShortcut`) + `ClearSearch` (Small, `#clear`, `Disabled`-Bindung) hinter `nav` (0)/`manage` (10); XML-Doc ergänzt | umgesetzt | `FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs:102–114` (view-Tab), Z. 116 (Registerliste `{nav, manage, view}`), Z. 78–82 (XML-Doc „…and view actions") |
| `UserListViewModel`: View-Tab `Sort: 30` hinter `Manage` `Sort: 10`, gleiche zwei Aktionen | umgesetzt | `FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs:135–160` (view-Liste + Tabs `{Manage 10, View 30}`), Z. 113–117 (XML-Doc erweitert) |
| `McpAccessListViewModel`: `ClearSearch` als zweites Element in bestehender View-Gruppe; bestehender `Reload` funktional unverändert | umgesetzt | `FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs:206–213` (neuer Eintrag); `Reload` (Z. 198–205) logisch identisch (`async () => await LoadAsync()`, kein `MobileShortcut` — nur abschließendes Komma durch List-Erweiterung); XML-Doc Z. 171–175 erweitert |
| `SavingsPlansListViewModel`: `{Reload, ClearSearch, ToggleActive}` — `ToggleActive` unverändert auf Position 3 | umgesetzt | `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:441–446`; `ToggleActive`-Label-Logik, Icon und Callback (`ToggleActive()` direkt) byte-identisch |
| `SecuritiesListViewModel`: analog `{Reload, ClearSearch, ToggleActive}`; Berichte-Gruppe (`Sort: 70`) unverändert | umgesetzt | `FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs:194–224`; `ToggleActive` (Small, `#check`, `Ribbon_ToggleActive`) unverändert; `reports` Z. 226–237 und Tabs-Sortierung unverändert |
| Konsistenz: IDs `"Reload"`/`"ClearSearch"`, Reload zuerst, `MobileShortcut` nur primär, `Disabled = string.IsNullOrWhiteSpace(Search)` nur auf ClearSearch, Auslösung via `RaiseUiActionRequested`, resx-Labels, relative Icon-Pfade | umgesetzt | Alle fünf VMs verwenden `localizer["Ribbon_Reload"/"Ribbon_ClearSearch"/"Ribbon_Group_View"]` und `icons/sprite.svg#refresh`/`#clear` (relativ); keine hartkodierten UI-Texte; kein `ClearFilter` bei neuen Aktionen |
| `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState` umschreiben (2 Gruppen, Reihenfolge, Sizes, Disabled-Snapshot + Neuabruf nach `SetSearch`, `UiActionRequested`-Callbacks) | umgesetzt | `FinanceManager.Tests/Web/UsersViewModelTests.cs:266–305` — jetzt `async Task`, assertiert `{Manage 10, View 30}`, `{Reload, ClearSearch}`, `MobileShortcut`, `Disabled` vor/nach `SetSearch`, ausgelöste Aktionen `{"Reload","ClearSearch"}` |
| `RibbonConfigTests.SecuritiesList_Groups_ManageViewReports_InOrder` erweitern | umgesetzt | `FinanceManager.Tests/ViewModels/RibbonConfigTests.cs:250–255` — IDs `{Reload, ClearSearch, ToggleActive}`, Sizes `{Large, Small, Small}`, `MobileShortcut`/`Disabled`-Assertions; Manage-/Reports-Assertions unverändert |
| `SavingsPlanCategoriesViewModelTests.Ribbon_Has_Actions` erweitern (`Reload`/`ClearSearch` + View-Gruppen-Assertion) | umgesetzt | `FinanceManager.Tests/ViewModels/SavingsPlanCategoriesViewModelTests.cs:93–100` — Abweichung: Titelvergleich gegen `loc["Ribbon_Group_View"].Value` statt Literal, weil `PagesStringLocalizer` echte resx-Werte liefert (Z. 34, Kommentar Z. 94) — fachlich vertretbar, ein Literalvergleich würde hier fehlschlagen |
| `McpAccessListViewModel`: neuer Test (View-Gruppe `{Reload, ClearSearch}`, `Small`/`#clear`/Disabled-Bindung, `UiActionRequested("ClearSearch")`) | umgesetzt | `FinanceManager.Tests/ViewModels/McpAccessListNewActionTests.cs:173–200` (`ViewGroup_ClearSearch_BoundToSearchAndRaisesUiAction`) in bestehender Datei — eine der beiden Plan-Optionen; Helfer `FindAction`/`FindViewTab` refaktoriert (Z. 54–71) |
| `SavingsPlansListViewModel`: `GetRibbon_Returns_Registers` ausbauen (Tabs, Reihenfolge, Sizes, Disabled-Snapshot, `MobileShortcut`-Exklusivität) | umgesetzt | `FinanceManager.Tests/ViewModels/SavingsPlansViewModelTests.cs:120–150` — inkl. `Assert.DoesNotContain(view, i => i.Id != "Reload" && i.MobileShortcut)` |
| `SecuritiesListViewModel`: optionale Zusatz-Assertion (`ClearSearch` aktiviert nach `SetSearch`) | umgesetzt | `FinanceManager.Tests/ViewModels/SecuritiesListViewModelTests.cs:163–180` (neuer Test `ClearSearch_EnabledAfterSetSearch`) |
| `ContactsViewModelTests` unverändert | umgesetzt | nicht im Diff — `ClearFilter`-Bestand unangetastet |
| `RibbonGroupOrderPlaywrightTests`-Adaptation | umgesetzt (dokumentierte Abweichung) | `FinanceManager.Tests.E2E/Tests/Navigation/RibbonGroupOrderPlaywrightTests.cs:139–157` — `UsersList_RendersNoEmptyViewGroup` → `UsersList_RendersManageThenViewGroup`, assertiert 2 Footer `Verwalten`/`Ansicht`; im Plan nicht explizit benannt, aber zwingend nötig (Bestandstest assertierte das Fehlen der Ansicht-Gruppe) und fachlich korrekt |
| Neue E2E-Datei `ListViewRibbonPlaywrightTests` (Szenerie `list/securities`, kompletter Such-Lebenszyklus) | umgesetzt | `FinanceManager.Tests.E2E/Tests/Lists/ListViewRibbonPlaywrightTests.cs` — `PlaywrightCollection`/`PlaywrightWebAppFixture`, `LoginNewUserAsync`, `CreateSecurityAsync` via `api/securities`, `button#ClearSearch`/`button#Reload`, Disabled-Polling via `WaitForFunctionAsync`, Screenshots `acceptance-shots/s1-securities-view-ribbon-*.png`; kompilierbar (`ImplicitUsings` + `<Using Include="Xunit"/>` + `GlobalUsings.cs`) |
| `RELEASE_NOTES.md`: en + de Eintrag mit Issue-Bezügen | umgesetzt | `Docs/RELEASE_NOTES.md` — „What's New" Z. 9 (en) und „Neuerungen" Z. 33 (de), jeweils mit #594/#595/#596/#598 |
| `CHANGELOG.md` Unreleased → Added | umgesetzt | `CHANGELOG.md` Z. 13 mit Issue-Bezügen |
| `Docs/help/*`-Abgleich (voraussichtlich keine Änderung) | umgesetzt | kein Diff — `plan-check.md` Z. 41 hat die Zielbild-Übereinstimmung von `beschreibung.md` Z. 17/23/48 bereits verifiziert |
| Scope-Ausschlüsse: `ListPage.razor`/`GenericListPage.razor` unverändert, kein `ClearFilter`-Parallelismus, `ContactListViewModel` unangetastet, keine neuen resx/Icons | umgesetzt | Diff enthält weder `*.razor` noch `*.resx`; `ListPage.razor:244–256` dispatcht `"Reload"`/`"ClearSearch"` generisch (Bestand) |

## Offene Aufgaben

Keine.

## Hinweise

- **Commit-Stand:** Die Implementierung liegt zum Prüfzeitpunkt als uncommittete Working-Tree-Änderung vor (14 geänderte Dateien + untracked `ListViewRibbonPlaywrightTests.cs`); der committete Diff (`base...HEAD`) enthält nur die Feature-Docs. Für den finalen Merge muss noch committed werden.
- **Mobile-Shortcut-Seiteneffekt (gewollt):** Bei Sparplänen/Wertpapieren hatte `ToggleActive` als einziges Gruppen-Item implizit den Mobile-Shortcut (`Ribbon.razor` Einzel-Item-Regel, vgl. `plan-check.md` Z. 60); jetzt trägt `Reload` explizit `MobileShortcut = true` — entspricht der Bundle-Festlegung.
- **Kleinigkeiten ohne Verbindlichkeit:** Klassen-XML-Doc in `SavingsPlanCategoriesViewModelTests.cs:14` nennt weiter „ribbon action set (Back/New)"; die Methoden-Docs der VMs `Securities`/`SavingsPlans` sind generisch gehalten („actions and filter toggles"/„actions and filters") und weiterhin zutreffend — Plan verlangte die explizite Doc-Ergänzung nur bei der Kategorie-VM.
