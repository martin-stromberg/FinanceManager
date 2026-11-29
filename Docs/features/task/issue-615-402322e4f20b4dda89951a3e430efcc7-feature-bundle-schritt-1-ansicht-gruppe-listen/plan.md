# Umsetzungsplan — Schritt 1: Einheitliche „Ansicht"-Gruppe auf Übersichtslisten (#594, #595, #596, #598)

Branch: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen`
(Basis: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle`)

## Scope-Klärung

- **Verarbeitungseinheit:** Die Ribbon-Registrierung je ViewModel — `GetRibbonRegisterDefinition(IStringLocalizer)` in den fünf Listen-ViewModels. Geändert werden ausschließlich die `UiRibbonTab`-/`UiRibbonAction`-Aufbauten; Lade- und Filterlogik (`LoadAsync`/`LoadPageAsync`, `MatchesSearch` usw.) bleibt unangetastet, denn `Search` steuert die Filterung bereits.
- **Auslösende Ereignisse:** Klick auf einen Ribbon-Button → `UiRibbonAction.Callback` → `RaiseUiActionRequested("<Id>")` → `ListPage.razor`-Dispatch (`UiActionRequested`-Handler, Z. 244–260):
  - `"Reload"` → `_provider.ResetAndSearch()` + `LoadingBar.RunAsync(() => _provider.LoadAsync())` — `ResetAndSearch` leert `Items` und setzt `CanLoadMore`, **verändert `Search` nicht** (`BaseListViewModel.cs:211–215`) → der Suchbegriff bleibt erhalten.
  - `"ClearSearch"` → `_provider.ClearSearch()` + `ClearRange()` + `ResetAndSearch()` + `LoadAsync()` — leert Suche und Datumsbereich und lädt die volle Liste.
- **Erwartete Wirkung:** Auf allen fünf Listen erscheint eine „Ansicht"-Gruppe (`Ribbon_Group_View`, `Sort: 30`) mit „Neu laden" (`"Reload"`, Large, `#refresh`, `MobileShortcut = true`) und „Suche zurücksetzen" (`"ClearSearch"`, Small, `#clear`, `Disabled = string.IsNullOrWhiteSpace(Search)`). `Disabled` ist eine Momentaufnahme beim Register-Abruf; `Ribbon.razor` wertet bei jedem Render neu aus, daher wirkt die Bindung live, solange `StateHasChanged` läuft.

### Scope-Ausschlüsse (entschieden — kein Handlungsbedarf)

| Ausschluss | Status | Begründung |
|---|---|---|
| `ContactListViewModel` mit Aktions-ID `"ClearFilter"` (`ContactListViewModel.cs:120`) | entschieden | Bundle-Festlegung: Bestand bleibt. Die ID `"ClearFilter"` löst ebenfalls den generischen `ClearSearch`-Pfad in `ListPage.razor` aus (Z. 251–252); eine Umbenennung ist ausdrückliches Nicht-Ziel der Anforderung. |
| `ListPage.razor` / `GenericListPage.razor` | entschieden | Generische Behandlung für `Reload`/`ClearSearch`/`ClearFilter` existiert bereits (Nicht-Ziel lt. Anforderung). |
| Bestehender `Reload`-Callback in `McpAccessListViewModel` (`McpAccessListViewModel.cs:197–205`, direktes `await LoadAsync()`, kein `MobileShortcut`) | entschieden | Anforderung #596: „das bestehende Reload bleibt funktional unverändert" — es wird nur `ClearSearch` ergänzt, der bestehende Eintrag bleibt byte-identisch. |
| resx-Schlüssel/Icons | entschieden | `Ribbon_Group_View`, `Ribbon_Reload`, `Ribbon_ClearSearch` sind in `Pages.{de,en}.resx` vorhanden; `#refresh`/`#clear` existieren in `icons/sprite.svg`. Keine neuen Texte, keine neuen Icons, keine Umbenennungen. |

## Konsistenz-Festlegungen (bindend für alle fünf VMs)

- Aktions-IDs: `"Reload"` und `"ClearSearch"` (kein `ClearFilter` bei neuen Aktionen).
- Reihenfolge innerhalb der Ansicht-Gruppe: **`Reload` zuerst** (primäre Aktion, `UiRibbonItemSize.Large`, `MobileShortcut = true`), dann **`ClearSearch`** (`UiRibbonItemSize.Small`). Bestehende `ToggleActive`-Aktionen stehen **hinten** (Position 3) — siehe Begründung bei den jeweiligen VMs.
- Disabled-Bindung: `string.IsNullOrWhiteSpace(Search)` ausschließlich auf `ClearSearch`; `Reload` immer aktiviert.
- `MobileShortcut = true` nur auf `Reload` als primärer Aktion der Gruppe.
- Auslösung neuer Aktionen immer via `RaiseUiActionRequested("Reload")` bzw. `RaiseUiActionRequested("ClearSearch")` (generischer Dispatch in `ListPage.razor`).
- Labels stets `localizer["Ribbon_Reload"].Value` / `localizer["Ribbon_ClearSearch"].Value` / `localizer["Ribbon_Group_View"].Value` — die betroffenen VMs binden den `Pages`-Localizer; keine hartkodierten Strings (AGENT.md-Regel).
- Icons: `"<svg><use href='icons/sprite.svg#refresh'/></svg>"` (Reload) und `"<svg><use href='icons/sprite.svg#clear'/></svg>"` (ClearSearch) — relative Pfade, keine root-absoluten Referenzen (AGENT.md-Regel).

## Änderungen je ViewModel

### 1. `SavingsPlanCategoryListViewModel` (#594)

`FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs:83–103`.

Die Methode baut heute zwei lokale Tabs `nav` (Sort 0) und `manage` (Sort 10). Neuen dritten Tab `view` anlegen und in die Registerliste aufnehmen:

```csharp
var view = new UiRibbonTab(localizer["Ribbon_Group_View"].Value, new List<UiRibbonAction>
{
    new UiRibbonAction("Reload", localizer["Ribbon_Reload"].Value, "<svg><use href='icons/sprite.svg#refresh'/></svg>", UiRibbonItemSize.Large, false, null, () => {
        RaiseUiActionRequested("Reload");
        return Task.CompletedTask;
    }) { MobileShortcut = true },
    new UiRibbonAction("ClearSearch", localizer["Ribbon_ClearSearch"].Value, "<svg><use href='icons/sprite.svg#clear'/></svg>", UiRibbonItemSize.Small, string.IsNullOrWhiteSpace(Search), null, () => {
        RaiseUiActionRequested("ClearSearch");
        return Task.CompletedTask;
    })
}, Sort: 30);
```

Return-Zeile wird zu `new UiRibbonRegister(UiRibbonRegisterKind.Actions, new List<UiRibbonTab> { nav, manage, view })`. Navigation (`Sort: 0`, Zurück → `list/savings-plans`) und Verwalten (`Sort: 10`, Neu) bleiben unverändert. XML-Doc-Kommentar der Methode um „view actions" ergänzen.

### 2. `UserListViewModel` (#595)

`FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs:118–136`.

Heute nur ein Manage-Tab (`Sort: 10`, `New` + `MobileShortcut`). Zweiten Tab in `tabs` einreihen:

```csharp
var view = new UiRibbonTab(localizer["Ribbon_Group_View"].Value, new List<UiRibbonAction>
{
    new UiRibbonAction(
        "Reload",
        localizer["Ribbon_Reload"].Value,
        "<svg><use href='icons/sprite.svg#refresh'/></svg>",
        UiRibbonItemSize.Large,
        false,
        null,
        new Func<Task>(() => { RaiseUiActionRequested("Reload"); return Task.CompletedTask; }))
    { MobileShortcut = true },
    new UiRibbonAction(
        "ClearSearch",
        localizer["Ribbon_ClearSearch"].Value,
        "<svg><use href='icons/sprite.svg#clear'/></svg>",
        UiRibbonItemSize.Small,
        string.IsNullOrWhiteSpace(Search),
        null,
        new Func<Task>(() => { RaiseUiActionRequested("ClearSearch"); return Task.CompletedTask; }))
}, Sort: 30);
```

`tabs` wird zu `new List<UiRibbonTab> { manageTab(Sort 10), view(Sort 30) }`. Wirkung mit clientseitiger Filterung (`LoadAsync`, Z. 62–66): `Reload` → `ResetAndSearch` + `LoadAsync` lädt mit gesetztem `Search` gefiltert neu; `ClearSearch` → `ClearSearch()` + `LoadAsync` liefert die volle Liste. `AllowRangeFiltering = false` → `ClearRange()` im Dispatch ist harmlos.

### 3. `McpAccessListViewModel` (#596)

`FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs:195–205`.

Die `view`-Liste enthält bereits `Reload` (Large, Callback `async () => await LoadAsync()`). **Einfache Ergänzung:** `ClearSearch` als zweites Element dahinter einfügen — der bestehende `Reload`-Eintrag bleibt byte-identisch (kein Umbau auf `RaiseUiActionRequested`, kein `MobileShortcut`-Nachrüsten):

```csharp
new UiRibbonAction(
    "ClearSearch",
    localizer["Ribbon_ClearSearch"].Value,
    "<svg><use href='icons/sprite.svg#clear'/></svg>",
    UiRibbonItemSize.Small,
    string.IsNullOrWhiteSpace(Search),
    null,
    new Func<Task>(() => { RaiseUiActionRequested("ClearSearch"); return Task.CompletedTask; }))
```

Zielbild der Gruppe (`Ribbon_Group_View`, `Sort: 30`): `{Reload, ClearSearch}`. Manage (`Sort: 10`, New/Wizard) und Linked (`Sort: 55`, Approvals/AuditLog/Security) bleiben unverändert. Wirkung: `ClearSearch` leert `Search` und triggert den generischen Ladevorgang — `LoadPageAsync` reicht `Search` als `q`-Parameter an `Mcp_ListAccessesAsync` (Z. 86–90), die serverseitige Suche bleibt also ohne eigene Änderung konsistent. Hinweis zum `IsMcpDisabled`-Fall: `ClearSearch` bleibt wie spezifiziert nur an `Search` gebunden — bei deaktiviertem MCP ist es ohne Suchbegriff ohnehin deaktiviert; kein zusätzlicher Disabled-Grund nötig.

### 4. `SavingsPlansListViewModel` (#598)

`FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:441–444`.

Die `view`-Liste enthält heute nur `ToggleActive` (Small, dynamisches Label `OnlyActive`/`StatusArchived`). Zielbild — `ToggleActive` wandert von Position 1 auf Position 3:

```csharp
var view = new List<UiRibbonAction>
{
    new UiRibbonAction("Reload", localizer["Ribbon_Reload"].Value, "<svg><use href='icons/sprite.svg#refresh'/></svg>", UiRibbonItemSize.Large, false, null, () => { RaiseUiActionRequested("Reload"); return Task.CompletedTask; }) { MobileShortcut = true },
    new UiRibbonAction("ClearSearch", localizer["Ribbon_ClearSearch"].Value, "<svg><use href='icons/sprite.svg#clear'/></svg>", UiRibbonItemSize.Small, string.IsNullOrWhiteSpace(Search), null, () => { RaiseUiActionRequested("ClearSearch"); return Task.CompletedTask; }),
    new UiRibbonAction("ToggleActive", /* bestehende Label-Logik und Parameter unverändert */)
};
```

**Festlegung der Reihenfolge `Reload` → `ClearSearch` → `ToggleActive`:** (a) Bundle-Festlegung sieht `Reload` als primäre Aktion zuerst mit `MobileShortcut` vor; (b) die bestehende Hilfe-Dokumentation beschreibt die Sparplan-Ansicht bereits exakt in dieser Reihenfolge („Ansicht": Neu laden, Suche zurücksetzen, Nur aktive/Archiviert — `Docs/help/benutzeroberflaeche/beschreibung.md:48`); (c) `Reload`/`ClearSearch` gehören funktional zur Suche, `ToggleActive` ist ein eigenständiger Anzeigefilter und bleibt als Ergänzung sichtbar hinten. `ToggleActive` behält Label-Logik, Icon und Callback (`ToggleActive()` direkt, nicht via `RaiseUiActionRequested`).

### 5. `SecuritiesListViewModel` (#598)

`FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs:194–205`.

Analog zu Sparplänen: `view`-Liste wird zu `{Reload, ClearSearch, ToggleActive}` mit denselben Parametern wie oben; der bestehende `ToggleActive`-Eintrag (Small, `#check`, Label `Ribbon_ToggleActive`, Callback `ToggleActive()`) wandert unverändert auf Position 3. Manage (`Sort: 10`, `New`/`Categories`) und Berichte (`Sort: 70`, `PortfolioAnalysisReport` → `portfolio/analysis-report`) bleiben unverändert. Wirkung mit clientseitiger Suche (`LoadAsync`, Z. 57–64): wie bei Benutzern/Sparplänen — Reload erhält den Suchbegriff, ClearSearch liefert die volle Liste.

## Tests

### Bestehende Tests anpassen

- **`FinanceManager.Tests/Web/UsersViewModelTests.cs:265–278` — `GetRibbon_ShouldComposeGroups_ByState` umschreiben** (assertiert heute das *Fehlen* der Ansicht-Gruppe):
  - `Assert.Equal(2, groups.Count)`; Tabs: `[0]` Titel `"Ribbon_Group_Manage"` (Sort 10, Items `{New}`), `[1]` Titel `"Ribbon_Group_View"` (Sort 30, Items `{Reload, ClearSearch}` in dieser Reihenfolge).
  - `Reload`: `UiRibbonItemSize.Large`, `MobileShortcut == true`, `Disabled == false`.
  - `ClearSearch`: `UiRibbonItemSize.Small`, `Disabled == true` bei leerem `Search`; nach `vm.SetSearch("x")` und erneutem `GetRibbon(loc)`/`ToUiRibbonGroups` → `Disabled == false` (Disabled ist Momentaufnahme beim Register-Abruf — im Test muss das Ribbon nach `SetSearch` neu geholt werden).
  - Callback-Prüfung: `UiActionRequested`-Event abonnieren, `Callback()` der beiden Aktionen ausführen → `"Reload"` bzw. `"ClearSearch"` als ausgelöste Aktion.
- **`FinanceManager.Tests/ViewModels/RibbonConfigTests.cs:234–257` — `SecuritiesList_Groups_ManageViewReports_InOrder` erweitern:**
  - `view.Items.Select(a => a.Id)` wird zu `{"Reload", "ClearSearch", "ToggleActive"}`; Sizes `{Large, Small, Small}`; `Reload.MobileShortcut == true`; `ClearSearch.Disabled == true` (kein Suchbegriff im Testaufbau).
  - Manage- und Reports-Assertions bleiben unverändert.
- **`FinanceManager.Tests/ViewModels/SavingsPlanCategoriesViewModelTests.cs:85–97` — `Ribbon_Has_Actions` erweitern:** zusätzlich `Assert.Contains(items, i => i.Action == "Reload")` und `… == "ClearSearch"`; ergänzend Assertion, dass eine Gruppe mit Titel `"Ribbon_Group_View"` existiert (über `groups`-Liste, die `ToUiRibbonGroups` liefert).

### Neue Assertions je VM (in bestehenden Testdateien)

- **`McpAccessListViewModel`** — neuer Test in `FinanceManager.Tests/ViewModels/McpAccessListNewActionTests.cs` (SP-Aufbau wiederverwenden) oder neue Datei `McpAccessListViewRibbonTests.cs`: View-Gruppe enthält `{Reload, ClearSearch}`; `ClearSearch` ist `Small`, `#clear`, `Disabled` bei leerem `Search` und aktiviert nach `SetSearch` (Ribbon neu abrufen); Aufruf des Callbacks löst `UiActionRequested` mit `"ClearSearch"` aus (Event-Handler wie in `New_McpEnabled_EnabledAndWizardIsRaised`).
- **`SavingsPlansListViewModel`** — `SavingsPlansViewModelTests.GetRibbon_Returns_Registers` (Z. 118–128) zu einer vollständigen Assertion ausbauen (oder neuer Test `GetRibbon_ViewGroup_HasReloadClearSearchToggleActive`): Tabs `{Manage(10), View(30)}`, View-Items `{Reload, ClearSearch, ToggleActive}`, Sizes, `Disabled`-Bindung von `ClearSearch`, `MobileShortcut` nur auf `Reload`. TestLocalizer gibt Schlüssel durch → Literale `"Ribbon_Group_View"` etc. assertierbar.
- **`SecuritiesListViewModel`** — durch die `RibbonConfigTests`-Erweiterung abgedeckt; optional zusätzliche Assertion in `SecuritiesListViewModelTests`, dass `ClearSearch` nach `SetSearch` aktiviert wird.
- **`ContactsViewModelTests`** — bleibt unverändert (Referenz-Bestand; `SetFilterAsync_…` akzeptiert bereits `ClearFilter` oder `ClearSearch`); nur im Testlauf auf Grün prüfen.

### E2E-Absicherung (Playwright)

Neue Testdatei `FinanceManager.Tests.E2E/Tests/Lists/ListViewRibbonPlaywrightTests.cs` (Vorlage `ListFilterPlaywrightTests.cs`, Collection `PlaywrightCollection.CollectionName`, Fixture `PlaywrightWebAppFixture`).

**Szenerie — `list/securities`** (Empfehlung: Securities statt MCP-Zugänge — per `api/securities` direkt seedbar, kein Admin-/MCP-Setup nötig; der getestete Dispatch-Pfad in `ListPage.razor` ist identisch für alle Listen):

1. Neuen Benutzer anlegen/einloggen (`AuthGateway` + `TestUserSeeder`, Muster `LoginNewUserAsync`).
2. Zwei Wertpapiere per `BrowserApiHelper.PostJsonAsync` anlegen (Helfer `CreateSecurityAsync` aus der Vorlage übernehmen).
3. `list/securities` öffnen, beide Zeilen sichtbar; `button#ClearSearch` ist deaktiviert (`disabled`-Attribut / `aria-disabled="true"` — die Ribbon-Buttons tragen ihre Aktions-ID als `id`, `Ribbon.razor:70–71`).
4. Suchbegriff `alphasec` in `input.list-filter-search` eingeben (Retry-Helfer `ApplySearchAsync` aus der Vorlage wiederverwenden) → nur AlphaSec sichtbar; `button#ClearSearch` wird aktiviert.
5. `button#Reload` klicken → Liste bleibt auf AlphaSec gefiltert, Suchfeld behält den Begriff (Reload erhält `Search`).
6. `button#ClearSearch` klicken → Suchfeld leer, beide Zeilen wieder sichtbar, `button#ClearSearch` wieder deaktiviert.
7. Screenshots via `CaptureAsync` (`acceptance-shots/s1-securities-view-ribbon-*.png`).

## Akzeptanzszenarien

### Happy Path (Beispiel `/list/securities`, analog auf den vier anderen Listen)

1. Nutzer öffnet die Wertpapier-Übersicht → Ribbon-Gruppe „Ansicht" zeigt „Neu laden" (groß) und „Suche zurücksetzen" (klein, deaktiviert) sowie „Nur aktive/Archiviert".
2. Nutzer tippt einen Suchbegriff → Liste filtert; „Suche zurücksetzen" wird aktiviert.
3. Klick auf „Neu laden" → Liste lädt gefiltert neu, Suchbegriff und Treffermenge bleiben unverändert.
4. Klick auf „Suche zurücksetzen" → Suchfeld wird geleert, die volle Liste lädt, „Suche zurücksetzen" ist wieder deaktiviert.

### Teilpfade je Liste

- `/list/savings-plans/categories`: Ansicht-Gruppe hinter Navigation (Zurück) und Verwalten (Neu); beide Aktionen funktional wie Happy Path.
- `/list/users`: Ansicht-Gruppe hinter Verwalten; Reload/ClearSearch wirken auf die clientseitige Username-Filterung.
- `/list/mcp-accesses`: „Suche zurücksetzen" steht hinter dem bestehenden „Neu laden" in derselben Ansicht-Gruppe; ohne Suchbegriff deaktiviert.
- `/list/savings-plans` + `/list/securities`: Reihenfolge Neu laden → Suche zurücksetzen → Nur aktive/Archiviert; Berichte-Gruppe der Wertpapiere unverändert.

## Dokumentation

- **`Docs/RELEASE_NOTES.md`:** je ein Eintrag unter „What's New" (en) und „Neuerungen" (de), z. B.: „UI: uniform 'View' ribbon group on the savings plan category, user, MCP access, savings plan and securities overviews — 'Reload' and 'Clear search' with consistent labels, icons, sizes and disabled binding (issues #594, #595, #596, #598)."
- **`CHANGELOG.md`:** Eintrag unter „[Unreleased]" → „Added" (kurz, z. B. „Einheitliche Ribbon-Gruppe ‚Ansicht' (Neu laden, Suche zurücksetzen) auf den Übersichten Sparplankategorien, Benutzer, KI-Zugänge, Sparpläne und Wertpapiere — Issues #594/#595/#596/#598").
- **`Docs/help/benutzeroberflaeche/beschreibung.md`:** Abgleich — Z. 17 (generische Ansicht-Beschreibung), Z. 23 (ClearSearch-Aktivierung nur bei Suchbegriff) und Z. 48 (Sparplan-Reihenfolge) entsprechen bereits dem Zielbild → voraussichtlich keine Änderung nötig, im Implementierungsschritt verifizieren (insb. ob weitere Listen spezifisch benannt werden).

## Offene Punkte

Keine.
