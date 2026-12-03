# Code-Review – Schritt 1: Einheitliche „Ansicht"-Gruppe auf Übersichtslisten

Geprüft: `git diff task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle...HEAD` plus Arbeitsbaum
(die Implementierung liegt derzeit unstaged vor; committed sind bislang nur die Planungsartefakte
`requirement.md`, `inventory.md`, `plan.md`, `plan-check.md`, `todo.md`).

Verifiziert durch Build (`FinanceManager.Web`, `FinanceManager.Tests`, `FinanceManager.Tests.E2E` —
jeweils 0 Fehler) und Testlauf der betroffenen Testklassen (36/36 grün:
`McpAccessListNewActionTests`, `RibbonConfigTests`, `SavingsPlanCategoriesViewModelTests`,
`SavingsPlansViewModelTests`, `SecuritiesListViewModelTests`, `UsersViewModelTests`).

## Ergebnis

**Status:** Keine Befunde

> Nachbearbeitung durch den Orchestrierer: Der niedrige Dokumentationsbefund wurde durch Wortlaut-Präzisierung in `CHANGELOG.md:13` behoben (Mobilkurzbefehl-Ausnahme auf der KI-Zugänge-Übersicht benannt). `Docs/RELEASE_NOTES.md` enthält keinen Mobilkurzbefehl-Claim — Eintrag bereits korrekt.

## Befunde

- [x] **CHANGELOG/RELEASE_NOTES überzeichnen die Einheitlichkeit des „Mobilkurzbefehl"** — `CHANGELOG.md:13`
  und `Docs/RELEASE_NOTES.md` (en/de) behaupten „Neu laden" sei auf allen fünf Listen „groß,
  Mobilkurzbefehl". Auf `/list/mcp-accesses` trägt der bestehende `Reload` (`McpAccessListViewModel.cs:198–205`)
  bewusst kein `MobileShortcut` (Plan-Ausschluss, byte-identisch, `plan.md:92`), und die Gruppe hat mit zwei
  Items auch keinen Auto-Shortcut (`Ribbon.razor:224–227`) — mobil gibt es dort keinen Kurzbefehl.
  Entweder Wortlaut der Einträge präzisieren oder `MobileShortcut` nachrüsten. **Schweregrad: niedrig**
  (Dokumentationsungenauigkeit, planseitig bewusst entschieden).

## Hinweise

- **MCP-`Reload` ruft direkt `LoadAsync()` auf** (`McpAccessListViewModel.cs:205`): funktional konsistent —
  die Basis-`LoadAsync()` ruft `LoadPageAsync(resetPaging: true)`, reicht `Search` als `q`-Parameter an
  `Mcp_ListAccessesAsync` und erhält damit den Suchbegriff identisch zum generischen `"Reload"`-Dispatch
  in `ListPage.razor:244–250`. Kein Handlungsbedarf.
- **`ClearSearch` räumt auch den Datumsbereich:** der generische Dispatch (`ListPage.razor:251–260`) ruft
  neben `ClearSearch()` zusätzlich `ClearRange()` auf. Auf `/list/savings-plans` (Range-Filter aktiv) setzt
  „Suche zurücksetzen" damit mehr zurück als das Label suggeriert — geerbtes Verhalten des generischen
  Pfads, wie bei Kontakten/Konten; nicht verschärft durch diesen Schritt.
- **Sucheingabe auf `/list/savings-plans/categories` filtert nicht:** `SavingsPlanCategoryListViewModel.LoadPageAsync`
  (Z. 39–57) wertet `Search` nicht aus — `ClearSearch` wird nach Eingabe zwar korrekt aktiviert, hat aber
  keine sichtbare Filterwirkung. Pre-existing (das Suchfeld existierte bereits), außerhalb des Scopes.
- **Stilnit:** in `SavingsPlanCategoryListViewModel.cs` werden die Tab-Titel von `nav`/`manage` per
  impliziter `LocalizedString`-Konversion übergeben (Z. 85/94), der neue `view`-Tab nutzt `.Value` (Z. 102)
  — funktional identisch, innerhalb der Methode inkonsistent.
- **E2E-Datei ist untracked:** `FinanceManager.Tests.E2E/Tests/Lists/ListViewRibbonPlaywrightTests.cs`
  liegt noch nicht im Index; alle Implementierungsänderungen sind unstaged (Commit-Schritt in `todo.md`
  noch offen).
- **Mobile-Shortcut-Übergang dokumentiert:** auf `/list/savings-plans` und `/list/securities` hatte
  `ToggleActive` als Einzel-Item der Ansicht-Gruppe implizit einen Mobilkurzbefehl (`Ribbon.razor:224–227`);
  jetzt trägt `Reload` den expliziten Shortcut — gewollt laut `plan-check.md:60`.

## Geprüfte Punkte (ohne Befund)

- **Aktions-IDs/Callbacks:** `"Reload"`/`"ClearSearch"` einheitlich auf allen vier neuen/erweiterten
  Gruppen; `RaiseUiActionRequested` korrekt verdrahtet, generischer Dispatch in `ListPage.razor`
  (`case "Reload"` Z. 244, Fall-through `ClearFilter`/`ClearSearch` Z. 251–252) deckt beide IDs ab;
  `ResetAndSearch` erhält `Search` (`BaseListViewModel.cs:211–215`) → „Neu laden" behält den Suchbegriff.
- **Disabled-Bindung:** `string.IsNullOrWhiteSpace(Search)` nur auf `ClearSearch`; Momentaufnahme beim
  Register-Abruf, aber `Ribbon.razor` baut `TabsToRender` bei jedem Render neu (Z. 164) → live, solange
  `StateHasChanged` läuft (durch `LoadAsync` nach Sucheingabe/ClearSearch gesichert).
- **Größen/Icons/Sort:** Reload Large + `#refresh` + `MobileShortcut`, ClearSearch Small + `#clear`;
  `Sort: 30` für die Ansicht-Gruppe konsistent zur Referenz (`ContactListViewModel.cs:117–121`);
  `ToggleActive` wandert unverändert auf Position 3 (`ToggleActive()`-Callback, dynamisches Label,
  Reports-Gruppe `Sort: 70` unangetastet). Reihenfolge Navigation(0) → Verwalten(10) → Ansicht(30) →
  Linked(55) entspricht der AGENT.md-Konvention.
- **Kein Ribbon-Leak in Setup-Karte:** `SetupMcpTab.razor` rendert kein Ribbon für `Accesses`, und
  `SetupCardViewModel` registriert Sektions-VMs bewusst nicht als `_childViewModels` (Z. 149–153) —
  das neue `ClearSearch` kann im Setup-Kontext nicht ausgelöst werden.
- **Projektregeln:** keine hartkodierten UI-Texte (resx-Keys `Ribbon_Group_View`/`Ribbon_Reload`/
  `Ribbon_ClearSearch` in `Pages.{resx,de.resx,en.resx}` vorhanden, de/en gepflegt), keine root-absoluten
  Pfade (`icons/sprite.svg#…` relativ, kein `.razor`-Markup geändert), keine neuen Enum-Member,
  XmlDoc an den geänderten Methoden ergänzt/aktuell.
- **Tests:** angepasste Assertions decken Reihenfolge, Sizes, Disabled-Snapshot (Ribbon-Neuabruf nach
  `SetSearch`), `UiActionRequested`-Payloads und `MobileShortcut`-Exklusivität ab; der frühere
  Negativ-Test `UsersList_RendersNoEmptyViewGroup` wurde sachgerecht in
  `UsersList_RendersManageThenViewGroup` umgebaut (kein gelöschter Test ohne Ersatz), keine
  widersprüchlichen Assertions gefunden.
- **E2E:** `ListViewRibbonPlaywrightTests.cs` folgt `ListFilterPlaywrightTests` (Fixture
  `PlaywrightWebAppFixture`, `[Collection(PlaywrightCollection.CollectionName)]`, `AuthGateway`/
  `TestUserSeeder`, `BrowserApiHelper.PostJsonAsync` mit relativem `api/securities`); Selektoren
  `button#ClearSearch`/`button#Reload` stimmen mit `Ribbon.razor:70` überein, Disabled-Flips werden per
  `WaitForFunctionAsync` gepollt, Suchanwendung per Retry-Helfer abgesichert — keine race-anfälligen
  Muster ohne Wait.
- **Formalia:** CHANGELOG-Eintrag unter `[Unreleased]` → `Added` im Datei-Stil mit Issue-Bezügen;
  RELEASE_NOTES-Einträge je in „What's New" (en) und „Neuerungen" (de) mit Issue-Bezügen #594/#595/
  #596/#598.
