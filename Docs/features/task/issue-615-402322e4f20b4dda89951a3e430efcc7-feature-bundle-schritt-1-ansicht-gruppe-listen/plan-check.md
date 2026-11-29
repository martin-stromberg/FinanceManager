# Plan-Prüfung – Schritt 1: Einheitliche „Ansicht"-Gruppe auf Übersichtslisten

Geprüft: `plan.md` gegen `requirement.md`, `inventory.md` und `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/project-plan.md` (Schritt 1). Stichprobenverifikation im Code durchgeführt.

## Ergebnis

**Status:** Plan vollständig

## Abdeckung

Alle fünf geforderten ViewModels sind mit den korrekten Aktionen adressiert:

- `SavingsPlanCategoryListViewModel` (#594): neue „Ansicht"-Gruppe (`Ribbon_Group_View`, `Sort: 30`) mit `Reload` (Large, `#refresh`, `MobileShortcut`) + `ClearSearch` (Small, `#clear`, `Disabled`-Bindung) hinter `nav`/`manage`.
- `UserListViewModel` (#595): gleiche neue Gruppe hinter `Manage (10)`; Interaktion mit clientseitiger Filterung explizit beschrieben.
- `McpAccessListViewModel` (#596): `ClearSearch` in die bestehende View-Gruppe (`Sort: 30`) einreihen, bestehender `Reload` byte-identisch — entspricht Requirement „bleibt funktional unverändert".
- `SavingsPlansListViewModel` + `SecuritiesListViewModel` (#598): `Reload`/`ClearSearch` vor `ToggleActive` (Position 3) in die bestehenden View-Gruppen; Reihenfolge festgelegt und dreifach begründet (Bundle-Festlegung, Hilfedoku Z. 48, funktionale Nähe zur Suche).

Bindende Einheitlichkeit erfüllt: Aktions-IDs `"Reload"`/`"ClearSearch"` auf allen neuen Aktionen, explizit kein `ClearFilter`-Parallelismus (Nicht-Ziel + Ausschlusstabelle), resx-Wiederverwendung ohne neue Texte, `ListPage.razor`/`GenericListPage.razor` unverändert, relative Icon-Pfade (AGENT.md-konform), `@rendermode`/resx-/MobileShortcut-Konventionen beachtet.

## Verifikation im Code

Stichproben — alle Behauptungen zutreffend:

- `ListPage.razor:244–260`: Dispatch `"Reload"` → `ResetAndSearch()` + `LoadAsync()`; `"ClearFilter"`/`"ClearSearch"` (Fall-through Z. 251–252) → `ClearSearch()` + `ClearRange()` + `ResetAndSearch()` + `LoadAsync()` — wie beschrieben.
- `BaseListViewModel.cs:211–215`: `ResetAndSearch` leert `Items`/setzt `CanLoadMore`, lässt `Search` unangetastet; `Search` öffentlich lesbar (Z. 54), `SetSearch`/`ClearSearch`/`ClearRange` vorhanden (Z. 181–206).
- `SavingsPlanCategoryListViewModel.cs:83–103`: nav (Sort 0, Zurück) + manage (Sort 10, Neu) — Aufbau wie beschrieben.
- `UserListViewModel.cs:118–136`: nur Manage-Tab; clientseitige Filterung Z. 62–66; `AllowRangeFiltering => false` (Z. 45) — `ClearRange()` harmlos.
- `McpAccessListViewModel.cs:195–205`: View-Gruppe mit `Reload` (Large, `async () => await LoadAsync()`, kein `MobileShortcut`); `Sort: 30` (Z. 258), Linked `Sort: 55` (Z. 259); `LoadPageAsync` reicht `Search` an `Mcp_ListAccessesAsync` (Z. 86–90).
- `SavingsPlansListViewModel.cs:441–444`: View-Liste enthält nur `ToggleActive` (Small, dynamisches Label `OnlyActive`/`StatusArchived`, Callback `ToggleActive()`); Gruppen Manage 10/View 30 (Z. 446–449).
- `SecuritiesListViewModel.cs:194–205`: View-Liste nur `ToggleActive` (Small, `#check`, `Ribbon_ToggleActive`); Reports `Ribbon_Group_Reports` `Sort: 70` (Z. 224); clientseitige Suche Z. 57–64.
- `ContactListViewModel.cs:119–120`: Referenzbestand mit ID `"ClearFilter"` → `RaiseUiActionRequested("ClearSearch")` — Ausschluss-Begründung korrekt.
- resx: `Ribbon_Group_View`, `Ribbon_Reload`, `Ribbon_ClearSearch` in `Pages.resx`, `Pages.de.resx`, `Pages.en.resx` (jeweils Z. 333/384/552) vorhanden.
- `icons/sprite.svg`: Symbole `refresh` (Z. 21) und `clear` (Z. 31) existieren.
- `Ribbon.razor:70–71`: `<button id="@item.Id" disabled="@item.Disabled" aria-disabled=…>` — die Selektoren `button#Reload`/`button#ClearSearch` des E2E-Plans werden tatsächlich aus der Aktions-ID gerendert; `Disabled` wird je Render neu aus `GetRibbonRegisters` gelesen (Z. 170/203–209) — Momentaufnahme-Argumentation stichhaltig.
- `UiRibbonAction`-/`UiRibbonTab`-Signaturen (`RibbonModels.cs:42–85`) passen zu den geplanten Aufrufen inkl. `Sort`-Named-Parameter und init-only `MobileShortcut`.
- `UsersViewModelTests.cs:264–278`: `GetRibbon_ShouldComposeGroups_ByState` assertiert `Assert.Equal(1, groups.Count)` + `DoesNotContain "Ribbon_Group_View"` — bekannte Bruchstelle, im Plan als Umschreib-Aufgabe benannt.
- `RibbonConfigTests.cs:234–257`: `Assert.Single(view.Items)`/`ToggleActive` — Erweiterung auf `{Reload, ClearSearch, ToggleActive}` geplant, zutreffend.
- `SavingsPlanCategoriesViewModelTests.cs:85–97`, `SavingsPlansViewModelTests.cs:118–128`, `McpAccessListNewActionTests.cs` (SP-Aufbau `CreateSp`/`CreateApiMock`): Vorlagen wie behauptet vorhanden.
- `ContactsViewModelTests` (`FinanceManager.Tests/Web/ViewModels/ContactsViewModelTests.cs:231`): akzeptiert bereits `ClearFilter` oder `ClearSearch` — bleibt korrekt unverändert.
- E2E-Vorlage `ListFilterPlaywrightTests.cs`: alle referenzierten Helfer existieren (`PlaywrightWebAppFixture`, `PlaywrightCollection`, `LoginNewUserAsync` mit `AuthGateway`/`TestUserSeeder`, `CreateSecurityAsync` via `api/securities`, `ApplySearchAsync`, `input.list-filter-search`, `CaptureAsync` → `acceptance-shots`).
- `Docs/help/benutzeroberflaeche/beschreibung.md` Z. 17/23/48 entsprechen dem Zielbild (generische Ansicht-Beschreibung, ClearSearch nur bei Suchbegriff aktiv, Sparplan-Reihenfolge) — Plan-Aussage „voraussichtlich keine Änderung nötig" verifiziert.

## Testbedarf

Vollständig abgedeckt:

- Anzupassende Bestandstests namentlich benannt: `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState` (Bruchstelle), `RibbonConfigTests.SecuritiesList_Groups_ManageViewReports_InOrder` (Bruchstelle), `SavingsPlanCategoriesViewModelTests.Ribbon_Has_Actions` (Erweiterung).
- Neue Assertions je VM benannt inkl. konkreter Assert-Zielbilder (Reihenfolge, Sizes, Disabled-Momentaufnahme mit Ribbon-Neuabruf nach `SetSearch`, `UiActionRequested`-Event-Prüfung, `MobileShortcut`-Exklusivität auf `Reload`).
- E2E-Testdatei `ListViewRibbonPlaywrightTests.cs` geplant; Szenerie `list/securities` deckt den kompletten Benutzerfluss ab (deaktiviert ohne Suchbegriff → Suche → aktiviert → Reload erhält Filter → ClearSearch leert + lädt voll → wieder deaktiviert) — erfüllt die Requirement-Mindestanforderung „mindestens eine betroffene Liste".
- Weitere mögliche Bruchstellen geprüft: `SecuritiesListViewModelTests`/`SavingsPlansViewModelTests` assertieren nur Verhalten (`ToggleActive_Reloads`), keine Ribbon-Struktur; keine weiteren Tests mit `Ribbon_Group_View`-Assertions auf den fünf VMs gefunden.
- Doku-Lieferumfang (`RELEASE_NOTES.md` mit Issue-Bezügen, `CHANGELOG.md` Unreleased, `Docs/help/*`-Verifikation) wie gefordert enthalten.

## Fehlende oder unvollständige Punkte

Keine.

## Hinweise

- Plan-Aussage Z. 12 („auf allen fünf Listen … `MobileShortcut = true`") ist als generelles Zielbild zu lesen; die bewusste Ausnahme beim bestehenden MCP-`Reload` (kein `MobileShortcut`, byte-identisch, Requirement #596) ist in Z. 92 korrekt dokumentiert — keine Lücke.
- Seiteneffekt erwähnenswert, aber unproblematisch: `Ribbon.razor:224–227` vergibt `MobileShortcut` automatisch bei Einzel-Item-Gruppen; `ToggleActive` verliert damit den bisherigen impliziten Mobile-Shortcut — zugunsten des expliziten `Reload`-Shortcuts, wie von der Bundle-Festlegung gewollt.
- Kleinigkeiten ohne Verbindlichkeit: XML-Doc-Ergänzung nur bei `SavingsPlanCategoryListViewModel` explizit erwähnt (bei den anderen VMs analog sinnvoll); Zeilenreferenz `UsersViewModelTests.cs:265–278` trifft den Testkopf bei Z. 264 — irrelevant.
