# Anforderung – Schritt 1: Einheitliche „Ansicht"-Gruppe auf den betroffenen Übersichtslisten

**Quelle:** Projekt Feature-Bundle (Issue #615), Entwicklungsschritt 1 von 3 — Issues #594, #595, #596, #598.
**Basisbranch (Diff-Basis):** `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle`

## Ziel

Vier Übersichtslisten erhalten bzw. vervollständigen die Ribbon-Gruppe „Ansicht" mit „Neu laden" und „Suche zurücksetzen" — einheitlich in Bezeichnung, Icon, Größe, Disabled-Bindung und Aktions-IDs.

## Fachlicher Umfang

- `SavingsPlanCategoryListViewModel` (`/list/savings-plans/categories`, #594): Neue Gruppe „Ansicht" (`Ribbon_Group_View`, `Sort: 30`) mit „Neu laden" (Aktions-ID `"Reload"`, `Ribbon_Reload`, `icons/sprite.svg#refresh`, `UiRibbonItemSize.Large`, `MobileShortcut = true`) und „Suche zurücksetzen" (Aktions-ID `"ClearSearch"`, `Ribbon_ClearSearch`, `icons/sprite.svg#clear`, `Small`, `Disabled = string.IsNullOrWhiteSpace(Search)`). Bestehende Gruppen „Navigation" (`Sort: 0`, Zurück) und „Verwalten" (`Sort: 10`, Neu) bleiben unverändert.
- `UserListViewModel` (`/list/users`, #595): Gleiche neue „Ansicht"-Gruppe (`Sort: 30`) hinter „Verwalten" (`Sort: 10`) mit denselben zwei Aktionen. Die Suche filtert clientseitig in `LoadAsync` — beide Aktionen müssen mit diesem Ladezyklus funktionieren (Reload lädt gefiltert neu; ClearSearch leert den Begriff und lädt die volle Liste).
- `McpAccessListViewModel` (`/list/mcp-accesses`, #596): „Suche zurücksetzen" (Aktions-ID `"ClearSearch"`, `Disabled` bei leerem `Search`) in die **bereits vorhandene** „Ansicht"-Gruppe (`Sort: 30`, enthält `Reload`) einreihen — keine parallele Gruppe. Auslösung via `RaiseUiActionRequested("ClearSearch")` (generischer Pfad); das bestehende `Reload` bleibt funktional unverändert.
- `SavingsPlansListViewModel` (`/list/savings-plans`, #598) und `SecuritiesListViewModel` (`/list/securities`, #598): „Neu laden" (Large) und „Suche zurücksetzen" (Small) in den **bereits vorhandenen** „Ansicht"-Gruppen (`Sort: 30`, enthalten heute nur `ToggleActive`) ergänzen; `ToggleActive` sowie die „Berichte"-Gruppe (`PortfolioAnalysisReport`, `Sort: 70`) der Wertpapier-Übersicht bleiben erhalten. Reihenfolge innerhalb der Gruppe im Schritt festlegen (Referenzmuster: `Reload` als primäre Aktion zuerst, `MobileShortcut`).
- Einheitlichkeit (bindende Bundle-Entscheidung): Aktions-IDs `"Reload"`/`"ClearSearch"`; resx-Schlüssel `Ribbon_Group_View`/`Ribbon_Reload`/`Ribbon_ClearSearch` aus `FinanceManager.Web/Resources/Pages.{de,en}.resx` (vorhanden — keine neuen Texte, keine hartkodierten Strings); ausgelöste UI-Aktionen über `RaiseUiActionRequested`; `ListPage.razor` bleibt unverändert (generische Behandlung existiert).
- ViewModel-Tests je betroffenem VM (Vorlagen `CardResetRibbonConsistencyTests`, `ContactsViewModelTests`, `RibbonConfigTests`, `McpAccessListNewActionTests`): Gruppen-/Aktionsreihenfolge und -titel (Literal-Schlüssel via Passthrough-Localizer), Sizes, Icons, `Disabled`-Bindung an `Search`, `MobileShortcut`, ausgelöste UI-Aktion.
- **Bestehende Tests anpassen/prüfen:** `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState` (`FinanceManager.Tests/Web/UsersViewModelTests.cs:265–278`) assertiert aktuell explizit das **Fehlen** der Ansicht-Gruppe — muss auf das neue Zielbild umgestellt werden. `RibbonConfigTests` (SecuritiesListViewModel-Assertions) und `SavingsPlanCategoriesViewModelTests.Ribbon_Has_Actions` auf das erweiterte Zielbild prüfen/erweitern.
- E2E (Playwright, Vorlage `ListFilterPlaywrightTests`): mindestens eine betroffene Liste e2e absichern — „Suche zurücksetzen" ist ohne Suchbegriff deaktiviert, mit Suchbegriff aktiv und leert die Suche samt Neuladen; „Neu laden" lädt bei gesetztem Suchbegriff ohne dessen Verlust.
- **Dokumentation:** `Docs/RELEASE_NOTES.md`-Eintrag mit Issue-Bezügen #594/#595/#596/#598; `CHANGELOG.md`-Eintrag unter „Unreleased"; `Docs/help/*`-Abgleich (Ansicht-Ribbon wird bereits generisch beschrieben — auf Detailabweichungen prüfen).

## Akzeptanzkriterien

- `/list/savings-plans/categories`: „Ansicht"-Gruppe mit beiden Aktionen vorhanden; Reload lädt neu; ClearSearch leert die Suche und lädt neu; ClearSearch ohne Suchbegriff deaktiviert.
- `/list/users`: „Ansicht"-Gruppe hinter „Verwalten" mit identischem Verhalten inkl. clientseitiger Filterung.
- `/list/mcp-accesses`: „Suche zurücksetzen" in der bestehenden „Ansicht"-Gruppe, deaktiviert bei leerer Suche.
- `/list/savings-plans` und `/list/securities`: „Neu laden" (Suchbegriff bleibt erhalten) und „Suche zurücksetzen" (nur aktiv bei Suchbegriff) in der „Ansicht"-Gruppe; `ToggleActive`/Reports unverändert.
- Einheitliche IDs/Labels/Icons auf allen fünf Listen; alle UI-Texte aus resx (de/en); keine Änderung an `ListPage.razor`.
- Neue/angepasste ViewModel-Tests grün; keine unbeabsichtigten Testbrüche in der Ribbon-Testsuite.
- `Docs/RELEASE_NOTES.md`-Eintrag mit Issue-Bezügen und `CHANGELOG.md`-„Unreleased"-Eintrag vorhanden; `Docs/help/*` geprüft.

## Nicht-Ziele

- Keine Änderung an `ListPage.razor`/`GenericListPage.razor` (generische Aktionen existieren).
- Keine `ClearFilter`-Parallelvariante für neue Aktionen; Bestandscode (`ContactListViewModel` mit `ClearFilter`-ID) bleibt unangetastet.
- Keine Umbenennung bestehender resx-Schlüssel, keine neuen Icons.

## Offene Fragen

Keine.
