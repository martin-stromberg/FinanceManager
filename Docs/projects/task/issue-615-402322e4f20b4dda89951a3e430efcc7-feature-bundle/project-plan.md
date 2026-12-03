# Projektplan – Feature-Bundle: Ribbon-Vervollständigung, Symbolbild-Upload, Hilfe im Anwendungslayout

## Übersicht

**Projekttitel:** Feature-Bundle (#615): Einheitliche „Ansicht"-Gruppe auf Übersichtslisten (#594, #595, #596, #598), Symbolbild-Upload in der Wertpapierkategorie (#625) und Hilfeseiten im Anwendungslayout (#628)

**Gesamtziel:** Sechs Issues werden gebündelt in drei Entwicklungsschritten auf dem Projekt-Basisbranch umgesetzt: Vier Übersichtslisten erhalten bzw. vervollständigen eine einheitliche Ribbon-Gruppe „Ansicht" mit „Neu laden" und „Suche zurücksetzen" (#594, #595, #596, #598); der Symbolbild-Upload in der Wertpapierkategorie-Detailansicht wird in den Pending-Changes-/Speichern-Fluss integriert (#625); die Hilfeseiten werden ins `MainLayout` mit Programm-Menüleiste eingebettet (#628). Abschluss ist ein gemeinsamer PR gegen `staging` mit Closing-Tags für alle sechs Issues.

**Auftrags-Deliverables (Abschlussphase, nach allen Schritten):** Push des Basisbranch; EIN gemeinsamer PR gegen `staging` mit Closing-Tags `Closes #594`, `Closes #595`, `Closes #596`, `Closes #598`, `Closes #625`, `Closes #628`; Status-Kommentar je Teil-Issue mit Umsetzungsstand und dokumentierten Annahmen; Screenshots/Belege für UI-Änderungen; vollständige Dokumentationsartefakte — `Docs/RELEASE_NOTES.md` mit Issue-Bezügen für alle sechs Issues, `CHANGELOG.md`-Eintrag unter „Unreleased", `Docs/help/*`-Abgleich bzw. -Updates der Schritte; Überwachung der PR-Checks bis zum Erfolg (fail-fast).

**Betroffene Bereiche:** Web-ViewModels (`SavingsPlanCategoryListViewModel`, `UserListViewModel`, `McpAccessListViewModel`, `SavingsPlansListViewModel`, `SecuritiesListViewModel`, `SecurityCategoryCardViewModel`, `BaseCardViewModel`), Web-Components (`GenericCardPage`, `HelpHub`, `HelpPageView`, `HelpLayout`, `MainLayout`, `App.razor`), `Resources/*.resx` (de/en — überwiegend Wiederverwendung vorhandener Schlüssel), `wwwroot/help/*` (JS/CSS), `FinanceManager.Tests` (ViewModel-Tests inkl. Anpassung `UsersViewModelTests`), `FinanceManager.Tests.E2E` (Playwright), Dokumentation (`Docs/RELEASE_NOTES.md`, `CHANGELOG.md`, `Docs/help/*`), `*.csproj` (Dependabot-Merges #622/#623/#624 bereits im Branch).

## Grobe Vorgehensentscheidungen

1. **Die vier Ribbon-Issues werden in einem Schritt gebündelt** (#594, #595, #596, #598): identisches Muster (neue bzw. ergänzte „Ansicht"-Gruppe `Ribbon_Group_View`, `Sort: 30`), gleiche Infrastruktur (`UiRibbonTab`/`UiRibbonAction`, generischer `UiActionRequested`-Dispatch in `ListPage.razor`), gleiche resx-Schlüssel. Ein Schritt garantiert die im Bundle-Beschluss geforderte Einheitlichkeit und vermeidet vierfache Test-/Review-Schleifen.
2. **Bundle-Entscheidung einheitliche Aktionen:** Alle betroffenen Übersichten nutzen die Aktions-IDs `"Reload"` und `"ClearSearch"` sowie die gemeinsamen resx-Bezeichnungen `Ribbon_Group_View`, `Ribbon_Reload`, `Ribbon_ClearSearch` (in `Pages.*.resx` bereits vorhanden — keine neuen Schlüssel für Schritt 1). Es wird **keine** Parallelvariante `ClearFilter` für neue Aktionen eingeführt; Bestandscode (`ContactListViewModel`) bleibt unangetastet.
3. **`ListPage.razor` bleibt unverändert:** Die generische Behandlung der UI-Aktionen `"Reload"` (lädt neu, Suchbegriff bleibt erhalten) und `"ClearSearch"`/`"ClearFilter"` (leert Suche + lädt neu) existiert bereits; die ViewModels lösen nur `RaiseUiActionRequested` aus.
4. **#625 als Pending-/Save-Korrektur statt Eager-Upload:** Die Bildwahl wird Teil des bestehenden Pending-Changes-Modells der Karte (Speichern/Zurücksetzen aktiv); Upload und Symbolzuordnung erfolgen beim Speichern über den bestehenden Attachment-Pfad — konsistent zum Karten-Modell (Abbruch ohne Seiteneffekte, Neuanlage-Fall explizit behandelt). Keine neue Upload-Infrastruktur.
5. **#628 als Layout-Umstieg, nicht als Neulayout:** Die Hilfeseiten nutzen das bestehende `MainLayout` (App-Shell/Sidebar enthält bereits den Eintrag „Hilfe"); Hilfe-CSS/-JS und Hilfeinhalte bleiben erhalten. Die Entscheidung statisches SSR vs. Interaktivitäts-Freigabe (`_isHelpSurface` in `App.razor`) sowie die Gast-Darstellung (öffentlicher Zugriff ohne Auth) werden im Schritt festgelegt — die fachliche Anforderung (Menüleiste sichtbar, Rücknavigation möglich, Hilfefunktionen intakt) ist der Maßstab.
6. **Reihenfolge nach Risiko:** Schritt 1 (Ribbon) ist klein und risikoarm; Schritt 2 (#625) ein eingegrenzter Bugfix im Karten-Save-Fluss; Schritt 3 (#628) der größte Umbau mit SSR-/Shell-/Guest-Auswirkungen — zuletzt und separat abnehmbar. Keine fachlichen Abhängigkeiten zwischen den Schritten.
7. **Dependabot bereits integriert:** Die PRs #622/#623/#624 sind bereits in den Basisbranch gemergt (Merge-Commits `9f91cf34`, `aeefe2fb`, `36e6989a`) — kein eigener Entwicklungsschritt; die Updates gehen mit dem gemeinsamen PR mit.
8. **Bereits erledigt, nicht Teil der Umsetzung:** #593/#597 (in `staging` gemergt) sowie #599/#601/#614 und das Redesign #590 — kein eigener Schritt.
9. **Teststrategie einheitlich:** ViewModel-Tests für alle neuen Ribbon-Aktionen und den Symbol-Upload (xUnit + Moq `IApiClient` + Test-Localizer); E2E-Absicherung über Playwright (`PlaywrightWebAppFixture` hostet die App selbst; Vorlagen `ListFilterPlaywrightTests`, `CardResetPlaywrightTests`, `HelpPagePlaywrightTests`). Keine neuen Enums → `EnumCoverageTests` unberührt; `RazorRootAbsolutePathTests` und die AGENT.md-Regel „keine root-absoluten Links" sind bei allen Markup-Änderungen aktiv gegenzuprüfen.
10. **Status je Issue per Issue-Kommentar** dokumentiert (inkl. der im Schritt getroffenen Umsetzungsvarianten); der gemeinsame PR schließt die Issues erst wirksam bei Promotion `staging` → `main` (gewünscht).
11. **Dokumentationspflicht als fester Lieferumfang:** Repo-Konvention verbindlich mitführen — `Docs/RELEASE_NOTES.md` erhält einen Eintrag mit Issue-Bezügen (#594/#595/#596/#598/#625/#628), `CHANGELOG.md` wird manuell unter „Unreleased" gepflegt (kein Changelog-Plugin im Release-Prozess), und `Docs/help/*` wird dort aktualisiert, wo ein Schritt nutzerwirksames Verhalten ändert (Schritt 1: Ribbon-Aktionen auf den Listen; Schritt 3: integrierte Hilfe — hier Doku der neuen Hilfe-Einbettung sinnvoll; Schritt 2: Bugfix, Doku nur falls eine Verhaltensbeschreibung betroffen ist).

## Entwicklungsschritte

### Schritt 1: Einheitliche „Ansicht"-Gruppe auf den betroffenen Übersichtslisten (Issues #594, #595, #596, #598)

Vier Übersichtslisten erhalten bzw. vervollständigen die Ribbon-Gruppe „Ansicht" mit „Neu laden" und „Suche zurücksetzen" — einheitlich in Bezeichnung, Icon, Größe, Disabled-Bindung und Aktions-IDs.

**Fachlicher Umfang:**
- `SavingsPlanCategoryListViewModel` (`/list/savings-plans/categories`, #594): Neue Gruppe „Ansicht" (`Ribbon_Group_View`, `Sort: 30`) mit „Neu laden" (Aktions-ID `"Reload"`, `Ribbon_Reload`, `icons/sprite.svg#refresh`, `UiRibbonItemSize.Large`, `MobileShortcut = true`) und „Suche zurücksetzen" (Aktions-ID `"ClearSearch"`, `Ribbon_ClearSearch`, `icons/sprite.svg#clear`, `Small`, `Disabled = string.IsNullOrWhiteSpace(Search)`). Bestehende Gruppen „Navigation" (`Sort: 0`, Zurück) und „Verwalten" (`Sort: 10`, Neu) bleiben unverändert.
- `UserListViewModel` (`/list/users`, #595): Gleiche neue „Ansicht"-Gruppe (`Sort: 30`) hinter „Verwalten" (`Sort: 10`) mit denselben zwei Aktionen. Die Suche filtert clientseitig in `LoadAsync` — beide Aktionen müssen mit diesem Ladezyklus funktionieren (Reload lädt gefiltert neu; ClearSearch leert den Begriff und lädt die volle Liste).
- `McpAccessListViewModel` (`/list/mcp-accesses`, #596): „Suche zurücksetzen" (Aktions-ID `"ClearSearch"`, `Disabled` bei leerem `Search`) in die **bereits vorhandene** „Ansicht"-Gruppe (`Sort: 30`, enthält `Reload`) einreihen — keine parallele Gruppe. Auslösung via `RaiseUiActionRequested("ClearSearch")` (generischer Pfad); das bestehende `Reload` bleibt funktional unverändert.
- `SavingsPlansListViewModel` (`/list/savings-plans`, #598) und `SecuritiesListViewModel` (`/list/securities`, #598): „Neu laden" (Large) und „Suche zurücksetzen" (Small) in den **bereits vorhandenen** „Ansicht"-Gruppen (`Sort: 30`, enthalten heute nur `ToggleActive`) ergänzen; `ToggleActive` sowie die „Berichte"-Gruppe (`PortfolioAnalysisReport`, `Sort: 70`) der Wertpapier-Übersicht bleiben erhalten. Reihenfolge innerhalb der Gruppe im Schritt festlegen (Referenzmuster: `Reload` als primäre Aktion zuerst, `MobileShortcut`).
- Einheitlichkeit (bindende Bundle-Entscheidung): Aktions-IDs `"Reload"`/`"ClearSearch"`; resx-Schlüssel `Ribbon_Group_View`/`Ribbon_Reload`/`Ribbon_ClearSearch` aus `FinanceManager.Web/Resources/Pages.{de,en}.resx` (vorhanden — keine neuen Texte, keine hartkodierten Strings); ausgelöste UI-Aktionen über `RaiseUiActionRequested`; `ListPage.razor` bleibt unverändert (generische Behandlung existiert).
- ViewModel-Tests je betroffenem VM (Vorlagen `CardResetRibbonConsistencyTests`, `ContactsViewModelTests`, `RibbonConfigTests`, `McpAccessListNewActionTests`): Gruppen-/Aktionsreihenfolge und -titel (Literal-Schlüssel via Passthrough-Localizer), Sizes, Icons, `Disabled`-Bindung an `Search`, `MobileShortcut`, ausgelöste UI-Aktion.
- **Bestehende Tests anpassen/prüfen:** `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState` (`FinanceManager.Tests/Web/UsersViewModelTests.cs:265–278`) assertiert aktuell explizit das **Fehlen** der Ansicht-Gruppe (`Assert.Equal(1, groups.Count)`, `DoesNotContain "Ribbon_Group_View"`) — muss auf das neue Zielbild umgestellt werden. `RibbonConfigTests` (SecuritiesListViewModel-Assertions ~Z. 226–260) und `SavingsPlanCategoriesViewModelTests.Ribbon_Has_Actions` auf das erweiterte Zielbild prüfen/erweitern.
- E2E (Playwright, Vorlage `ListFilterPlaywrightTests`): mindestens eine betroffene Liste e2e absichern — „Suche zurücksetzen" ist ohne Suchbegriff deaktiviert, mit Suchbegriff aktiv und leert die Suche samt Neuladen; „Neu laden" lädt bei gesetztem Suchbegriff ohne dessen Verlust.
- **Dokumentation:** `Docs/RELEASE_NOTES.md`-Eintrag mit Issue-Bezügen #594/#595/#596/#598 (nutzerwirksam: neue Ribbon-Aktionen „Neu laden"/„Suche zurücksetzen" auf fünf Übersichten); `CHANGELOG.md`-Eintrag unter „Unreleased"; `Docs/help/*`-Abgleich — die Hilfedoku beschreibt das Ansicht-Ribbon bereits generisch (u. a. `Docs/help/benutzeroberflaeche/beschreibung.md`), auf Detailabweichungen prüfen und ggf. nachziehen.

**Akzeptanzkriterien:**
- `/list/savings-plans/categories`: „Ansicht"-Gruppe mit beiden Aktionen vorhanden; Reload lädt neu; ClearSearch leert die Suche und lädt neu; ClearSearch ohne Suchbegriff deaktiviert.
- `/list/users`: „Ansicht"-Gruppe hinter „Verwalten" mit identischem Verhalten inkl. clientseitiger Filterung.
- `/list/mcp-accesses`: „Suche zurücksetzen" in der bestehenden „Ansicht"-Gruppe, deaktiviert bei leerer Suche.
- `/list/savings-plans` und `/list/securities`: „Neu laden" (Suchbegriff bleibt erhalten) und „Suche zurücksetzen" (nur aktiv bei Suchbegriff) in der „Ansicht"-Gruppe; `ToggleActive`/Reports unverändert.
- Einheitliche IDs/Labels/Icons auf allen fünf Listen; alle UI-Texte aus resx (de/en); keine Änderung an `ListPage.razor`.
- Neue/angepasste ViewModel-Tests grün; keine unbeabsichtigten Testbrüche in der Ribbon-Testsuite.
- `Docs/RELEASE_NOTES.md`-Eintrag mit Issue-Bezügen #594/#595/#596/#598 und `CHANGELOG.md`-„Unreleased"-Eintrag vorhanden; `Docs/help/*` geprüft und bei Abweichung vom beschriebenen Verhalten aktualisiert.

**Abhängigkeiten:** Keine.

**Betroffene Bereiche:** Fünf List-ViewModels, `Resources/Pages.*.resx` (nur Wiederverwendung), `FinanceManager.Tests` (ViewModel-/Ribbon-Tests), `FinanceManager.Tests.E2E`, Dokumentation (`Docs/RELEASE_NOTES.md`, `CHANGELOG.md`, `Docs/help/*`).

### Schritt 2: Symbolbild-Upload in der Wertpapierkategorie-Detailansicht (Issue #625)

Bugfix: Die Auswahl eines Symbolbilds gilt als Pending-Change (Speichern wird aktiv) und wird beim Speichern über den bestehenden Attachment-Pfad hochgeladen und der Kategorie zugeordnet.

**Fachlicher Umfang:**
- Zielverhalten (fachlich): Datei auswählen → Speichern-Button aktiv (Pending-Changes) → Speichern lädt das Bild hoch und ordnet es als Symbol zu → Symbol sichtbar. Bisher: Bildwahl setzt `SymbolId` direkt am Feld (kein Pending → `Save` bleibt deaktiviert), lädt eager hoch und sendet beim Speichern nur den Namen.
- Bildauswahl geht über den Pending-Mechanismus der Karte (Analog zu `ValidateFieldValue`; `ApplyPendingValues` kennt den `SymbolId`-Fall bereits), sodass `HasPendingChanges` greift und `Save`/`Reset` aktiviert werden.
- Upload + Zuordnung erfolgen **beim Speichern** über den bestehenden Pfad (`AttachmentEntityKind.SecurityCategory`, `AttachmentRole.Symbol`, `SecurityCategories_SetSymbolAsync`). Der Datei-Stream aus `InputFileChangeEventArgs` ist nur im Auswahl-Handler gültig — zulässige Umsetzungsvarianten (Festlegung im Schritt, beide erfüllen das Ziel): (a) Datei bis zum Save puffern und dann hochladen, oder (b) Upload bereits bei Auswahl **ohne** Zuordnung mit der Attachment-ID als Pending-Wert und `SetSymbol` beim Save.
- **Neuanlage-Fall** (`Id == Guid.Empty`): Kategorie wird im Save-Pfad zuerst angelegt; Upload/Zuordnung erfolgt danach mit der frischen `created.Id` — der bisherige stille Fehlschlag (Parent `Guid.Empty`) entfällt.
- **Abbruch/Reset:** Verwirft die Bildwahl ohne Persistierung der Symbolzuordnung (bei Variante b verbleibt höchstens ein unverlinktes Attachment — akzeptabel, die Kategorie behält ihr bisheriges Symbol).
- **Fehlersichtbarkeit:** Fehler beim Upload/Zuordnen werden am ViewModel gemeldet, nicht mehr kommentarlos verschluckt (bisher `catch { // ignore }` im Zuordnungspfad).
- `SaveAsync` sendet weiterhin nur `SecurityCategoryRequest { Name }` — die Symbolzuordnung bleibt ein separater Schritt über den Attachment-/SetSymbol-Endpunkt; das bisherige `SymbolAttachmentId` der Kategorie wird danach persistiert gespiegelt.
- ViewModel-Tests (`SecurityCategoryDetailViewModelTests` erweitern; Mocks um `Attachments_UploadFileAsync`/`SecurityCategories_SetSymbolAsync` ergänzen): Bildwahl → `HasPendingChanges`/`Save` aktiv; Save → Upload + SetSymbol aufgerufen; Neuanlage → Zuordnung mit `created.Id`; Reset/Abbruch → keine Zuordnung; Fehlerfall → Fehlermeldung statt stillem Ignorieren; Baseline-/Rollback-Verhalten konsistent zu den bestehenden Save-/Reset-Tests.
- E2E (Playwright, Vorlage `CardResetPlaywrightTests`): Kategorie-Karte mit Datei-Upload (`setInputFiles`) — Bild wählen → Speichern aktiv → Speichern → Symbol sichtbar; Abbruch-Fall belegen, soweit im Fixture (echte App, Throwaway-SQLite) abbildbar.
- **Dokumentation:** `Docs/RELEASE_NOTES.md`-Eintrag mit Issue-Bezug #625; `CHANGELOG.md`-Eintrag unter „Unreleased"; `Docs/help/*` nur aktualisieren, falls eine Verhaltensbeschreibung des Karten-/Upload-Flusses betroffen ist (Bugfix — das Zielverhalten entspricht bereits dem beschriebenen Soll).

**Akzeptanzkriterien:**
- Die Auswahl einer neuen Symbolbild-Datei aktiviert den Speichern-Button.
- Nach dem Speichern ist das Bild hochgeladen, der Kategorie zugeordnet (`SymbolAttachmentId` persistiert) und als Symbol sichtbar.
- Neuanlage mit Symbolwahl funktioniert (Zuordnung erst nach dem Anlegen).
- Abbruch/Zurücksetzen ohne Speichern persistiert keine Symbolzuordnung.
- Fehler beim Upload oder bei der Zuordnung werden angezeigt, nicht verschluckt; bestehende Karte ohne Bildwahl verhält sich unverändert.
- Neue ViewModel-Tests grün; bestehende `SecurityCategoryDetailViewModelTests` unverändert grün.
- `Docs/RELEASE_NOTES.md`-Eintrag mit Issue-Bezug #625 und `CHANGELOG.md`-„Unreleased"-Eintrag vorhanden; `Docs/help/*`-Prüfung dokumentiert (Update nur bei betroffener Verhaltensbeschreibung).

**Abhängigkeiten:** Keine (unabhängiges Subsystem; zeitlich nach Schritt 1 geplant).

**Betroffene Bereiche:** `SecurityCategoryCardViewModel`, `BaseCardViewModel`, `GenericCardPage.razor`, `FinanceManager.Tests` (VM-Tests), `FinanceManager.Tests.E2E`, Dokumentation (`Docs/RELEASE_NOTES.md`, `CHANGELOG.md`, ggf. `Docs/help/*`).

### Schritt 3: Hilfeseiten ins Anwendungslayout integrieren (Issue #628)

`HelpHub` (`/help`) und `HelpPageView` (`/help/view/{*HelpPath}`) rendern im `MainLayout` — die Hilfe erscheint mit der Programm-Menüleiste als Teil der Anwendung statt im losgelösten `HelpLayout`.

**Fachlicher Umfang:**
- Layout-Umstieg: Beide Hilfeseiten verwenden das Anwendungslayout (`MainLayout` bzw. dessen Standard-Zuordnung aus `Routes.razor`), sodass die Programm-Menüleiste (Sidebar/Rail der App-Shell, enthält bereits den Eintrag „Hilfe", Sektionstitel `Nav_Help` ist in `UpdateChrome` bereits gemappt) auch auf Hilfeseiten sichtbar ist und die direkte Rücknavigation in die App ermöglicht.
- Erhalt der Hilfefunktionen: Suche (`#helpSearch`/`#searchBtn` via `help/js/help-search.js`, Fetch `api/help/search-index/{lang}.json` relativ), Themenliste (`.help-topic-card`), Detailansicht mit Breadcrumb und Artikel-Navigation (`.help-detail-links`), Skip-Link (`Help_SkipToSearch`), Hilfe-Styles (`help/css/help-page.css`).
- Chrome-Feinheiten: `"help"` in die `_useFullWidth`-Liste von `MainLayout.UpdateChrome` aufnehmen (Hilfe nicht im 1200px-`.inner` quetschen; `.help-shell` begrenzt selbst auf ~1120px); Hilfe-Wrapper (`.help-layout`-Klasse, Skip-Link) ggf. als geschachteltes Layout oder Seitenmarkup mitführen.
- Render-/Skript-Entscheidung (im Schritt festzulegen, beide Varianten fachlich zulässig): (a) Hilfe bleibt statisches SSR — `blazor.web.js` bleibt auf der Help-Surface unterdrückt, `MainLayout` rendert statisch, die `LoginStatus`-Island hydriert nicht, `help-search.js` wird weiter geladen; oder (b) `_isHelpSurface`-Skript-Ausnahmen in `App.razor` aufheben und `@rendermode InteractiveServer` auf den Hilfeseiten deklarieren — Shell voll interaktiv (AGENT.md-Regel „`@rendermode InteractiveServer` explizit angeben" greift dann; bei Variante a bleibt die bewusste statische Ausnahme dokumentiert). Maßstab: Menüleiste sichtbar, Rücknavigation funktioniert, Hilfesuche/Artikel-Navigation laufen weiter.
- **Guest-Fall:** `/help` ist explizit öffentlich (`AuthReturnUrl.IsPublicPath`). Nicht-authentifizierte Besucher landen im Gast-Chrome (`_isGuest`: keine Sidebar, `.inner` 440px) — im Schritt festzulegen und im Issue-Kommentar zu dokumentieren: Gast erhält die Hilfe im Guest-Chrome mit für Hilfeinhalte lesbarer Breite oder einem reduzierten Hilfe-Chrome; für authentifizierte Nutzer gilt in jedem Fall die volle Menüleiste. Der öffentliche Zugriff darf nicht verloren gehen.
- Relative interne Links beibehalten (`href="help"`, `help/view/…`, Skip-Link `help#helpSearch`) — `RazorRootAbsolutePathTests` lehnt root-absolute Pfade ab; bei allen Markup-Umbauten aktiv gegenprüfen (AGENT.md).
- Neue UI-Texte (falls erforderlich, z. B. Gast-Hinweis) in `Resources/*.resx` de + en — keine hartkodierten Strings.
- E2E (`HelpPagePlaywrightTests` erweitern, Fixture hostet die App, `AuthGateway`/`TestUserSeeder` für den angemeldeten Fall): Assertions auf `.app-shell`/`.sidebar` bzw. Menüleiste inkl. Hilfe-Eintrag auf `/help` und `/help/view/…`; Navigation Hilfe → App und App → Hilfe über die Menüleiste; Hilfesuche liefert weiter Treffer; Artikel-Navigation/Breadcrumb intakt; anonymer Zugriff auf `/help` weiterhin möglich (Guest-Fall dokumentiert).
- **Dokumentation:** `Docs/RELEASE_NOTES.md`-Eintrag mit Issue-Bezug #628; `CHANGELOG.md`-Eintrag unter „Unreleased"; `Docs/help/*` aktualisieren — die neue Einbettung der Hilfe ins Anwendungslayout (Programm-Menüleiste, Rücknavigation, Gast-Darstellung) ist in der Hilfedoku nachzuziehen.

**Akzeptanzkriterien:**
- `/help` und `/help/view/{…}` zeigen für angemeldete Nutzer die Programm-Menüleiste (inkl. Hilfe-Eintrag); Navigation zurück in die App ist ohne Adresszeilen-Eingriff möglich.
- Hilfesuche, Themenliste, Breadcrumb, Artikel-Navigation und Skip-Link funktionieren unverändert.
- `/help` bleibt für Gäste öffentlich erreichbar; die Gast-Darstellung ist festgelegt, lesbar und dokumentiert (keine gebrochene/leere Shell).
- Keine root-absoluten internen Links/Assets; `RazorRootAbsolutePathTests` grün.
- Bestehende und erweiterte Hilfe-E2E-Tests grün; keine Regression in der App-Shell anderer Bereiche.
- `Docs/RELEASE_NOTES.md`-Eintrag mit Issue-Bezug #628 und `CHANGELOG.md`-„Unreleased"-Eintrag vorhanden; `Docs/help/*` beschreibt die Hilfe-Einbettung ins Anwendungslayout.

**Abhängigkeiten:** Keine fachlichen; zeitlich nach Schritt 2 geplant (größter Umbau — separat abnehmbar).

**Betroffene Bereiche:** `HelpHub.razor`, `HelpPageView.razor`, `HelpLayout.razor`, `MainLayout.razor`, `App.razor`, `wwwroot/help/*`, `app.css`, `FinanceManager.Tests.E2E`, ggf. `Resources/*.resx`, Dokumentation (`Docs/RELEASE_NOTES.md`, `CHANGELOG.md`, `Docs/help/*`).

## Übersichtstabelle

| # | Titel | Abhängigkeiten | Betroffene Bereiche |
|---|-------|----------------|---------------------|
| 1 | Einheitliche „Ansicht"-Gruppe auf Übersichtslisten (#594, #595, #596, #598) | Keine | Fünf List-ViewModels, `Pages.*.resx` (Bestand), VM-/Ribbon-Tests, E2E, Dokumentation (Release Notes, CHANGELOG, `Docs/help/*`) |
| 2 | Symbolbild-Upload Wertpapierkategorie (#625) | Keine (zeitlich nach 1) | `SecurityCategoryCardViewModel`, `BaseCardViewModel`, `GenericCardPage`, VM-Tests, E2E, Dokumentation (Release Notes, CHANGELOG, ggf. `Docs/help/*`) |
| 3 | Hilfeseiten ins Anwendungslayout (#628) | Keine (zeitlich nach 2) | `HelpHub`, `HelpPageView`, `HelpLayout`, `MainLayout`, `App.razor`, help-JS/CSS, E2E, Dokumentation (Release Notes, CHANGELOG, `Docs/help/*`) |

## Offene Punkte

Keine. Alle Bundle-Entscheidungen (ein gemeinsamer PR gegen `staging`, Aktions-IDs `"Reload"`/`"ClearSearch"`, gemeinsame resx-Schlüssel, Disabled-Bindung, `MobileShortcut`, Testumfang, Dependabot-Integration, Basis-Branch) sind getroffen und in `requirement.md` verbindlich dokumentiert. Schrittinterne Umsetzungsvarianten (Symbol-Upload-Variante bei #625, SSR-/Guest-Behandlung bei #628) sind Gegenstand der jeweiligen Detailplanung — keine offenen Projektpunkte — und werden im Status-Kommentar des Issues transparent gemacht.
