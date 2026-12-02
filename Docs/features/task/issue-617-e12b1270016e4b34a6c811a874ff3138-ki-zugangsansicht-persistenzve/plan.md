# Umsetzungsplan: KI-Zugangsansicht – Persistenzverhalten vereinheitlichen

**Issue:** #617
**Branch:** `task/issue-617-e12b1270016e4b34a6c811a874ff3138-ki-zugangsansicht-persistenzve`
**PR-Ziel:** `staging`

## Übersicht

Die Kartenansicht eines einzelnen KI-Zugangs (`/card/mcp-accesses/{id}`) wird von zwei parallelen Persistenzmodellen auf ein einheitliches Pending-Modell umgestellt: Kartenfelder, Scope-Matrix, Filter und Approval-Grants werden als lokale Entwürfe eines gemeinsamen, im `McpAccessCardViewModel` zentral verwalteten Bearbeitungsstands geführt und ausschließlich über die Ribbon-Aktion „Speichern" sequenziell über die vorhandenen API-Endpunkte persistiert. „Zurücksetzen" verwirft alle nicht persistierten Entwürfe, Dirty-Badges kennzeichnen ungespeicherte Änderungen je Bereich, und die bestehenden sicherheitsrelevanten Bestätigungsdialoge werden zentral vor dem ersten API-Aufruf orchestriert. Es gibt keine serverseitigen Änderungen (keine neue API, keine Migration, keine Backup-Erweiterung).

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Der lokale Bearbeitungsstand genau eines geladenen `McpAccess` in der Kartenansicht: Kartenfelder (`Name`, `Description`, `Level`, `ApprovalMode`, `ExpiresUtc`, `AllowedIpRanges`), Scope-Profil (`McpAccessScope`-Zeilen), Filterdimensionen je Scope-Zeile, Approval-Grants (`McpAccessApprovalGrant`-Zeilen). Listenansichten, andere Zugänge und der Anlage-Wizard sind nicht Teil des Scopes. |
| Auslösende Ereignisse | Bearbeiten eines Kartenfelds, einer Matrixzelle, eines Filterwerts oder einer Grant-Zelle; Betätigen der Ribbon-Aktionen „Speichern"/„Zurücksetzen"; `StartIndividualEditAsync` als beibehaltener Sonderfall; Laden/Neuladen der Karte. |
| Erwartete Wirkung | Alle vier Bereiche bleiben bis zum zentralen Speichern lokal; Dirty-Badges zeigen ungespeicherte Änderungen je Bereich (Karte, Matrix, Filter, Grants); „Speichern"/„Zurücksetzen" sind genau dann enabled, wenn Gesamt-Pending besteht; Bestätigungsdialoge erscheinen zentral beim Speichern; „Zurücksetzen" stellt den zuletzt geladenen/persistierten Stand wieder her. |
| Umgang mit fehlenden Objekten | Fehlt der persistierte `McpAccess` oder ist er nicht auffindbar, wird kein neuer Zugang erzeugt — die bestehende `Err_NotFound`-Anzeige bleibt maßgeblich. `McpAccessLevelDto`/`McpAccessOptionsDto` werden über bestehende Endpunkte geladen und wiederverwendet. Neue, noch nicht persistierte Scope-Zeilen werden beim Speichern über `Mcp_SetScopesAsync` erzeugt; Filter für solche Zeilen werden bis dahin nicht angeboten, die Einschränkung aber über `Mcp_Filters_NewScopesAfterSave` sichtbar erklärt (siehe Designentscheidungen). Es werden keine zusätzlichen Stammdaten erzeugt; Auswahlmöglichkeiten stammen aus `McpAccessOptionsDto`. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein Leave-Guard; ungespeicherte Änderungen gehen beim Verlassen der Ansicht ohne Warnung verloren. | Im Issue verbindlich entschieden. | bestätigt (2026-12-02) |
| 2 | „Zurücksetzen" macht keine bereits persistierten Serveränderungen rückgängig und ruft keinen serverseitigen Restore ab; es stellt nur den zuletzt geladenen/persistierten Anzeige- und Entwurfsstand wieder her. | Im Issue verbindlich entschieden. | bestätigt (2026-12-02) |
| 3 | Token-Rotation, Aktivieren, Deaktivieren und Widerrufen bleiben sofort wirksame Einzelaktionen und werden nicht in das Pending-Modell überführt. | Im Issue verbindlich entschieden; sicherheitsrelevante Terminal-/Statusaktionen mit eigenen Bestätigungen. | bestätigt (2026-12-02) |
| 4 | `StartIndividualEditAsync` bleibt ein sofort persistierender Sonderfall und übernimmt ausstehende Kartenfeld-Änderungen weiterhin in denselben Update-Aufruf. | Im Issue verbindlich entschieden. | bestätigt (2026-12-02) |
| 5 | Keine Änderung der serverseitigen Scope-Validierung, Besitzerprüfung, Audit-Erfassung oder der fachlichen Bedeutung von `McpAccessLevel`, `McpApprovalMode`, `McpDataType`, `McpRightKind`. | Im Issue verbindlich entschieden; serverseitige Wahrheit bleibt unverändert. | bestätigt (2026-12-02) |
| 6 | Keine neue Auswahl-/Identifikationsanforderung für fremde Datensätze; die bestehende Auswahl von Filterwerten und Kategorien wird nur in das gemeinsame Pending-Modell überführt. | Im Issue verbindlich entschieden. | bestätigt (2026-12-02) |
| 7 | Keine neue kombinierte Server-API; Persistierung erfolgt sequenziell über die vorhandenen Endpunkte. | Technisch naheliegende Entscheidung auf Basis der Bestandsaufnahme (siehe Designentscheidungen). | bestätigt (2026-12-02) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Persistenz-Orchestrierung | **Sequenzielle Nutzung der vorhandenen Endpunkte** `Mcp_UpdateAccessAsync` → `Mcp_SetScopesAsync` → `Mcp_SetFiltersAsync` → `Mcp_SetApprovalGrantsAsync` aus dem ViewModel; keine neue kombinierte Server-API. | Alle vier Endpunkte haben vollständige Ersetzungssemantik und sind damit idempotent und beliebig wiederholbar — ein erneutes „Speichern" nach Teilerfolg ist gefahrlos möglich. Serverseitige Verträge, `IApiClient`, Controller, Service und Audit bleiben unverändert; kein Transaktionsdesign nötig. Die Teilerfolg-Semantik ist clientseitig eindeutig über die Schrittfolge bestimmbar. |
| Eigentümerschaft der Entwurfsdaten | **Das ViewModel ist zentraler Eigentümer des Gesamt-Pending-Zustands** über eine neue Zustandsklasse `McpRightsDraftState` (Matrix-, Filter-, Grant-Entwürfe samt Baseline). `McpRightsEditor` wird zur reinen Eingabe-/Darstellungskomponente (Dumb Component), die über Parameter/EventCallbacks mit dem ViewModel-Zustand arbeitet. | Requirement nennt das ViewModel fachlich als zentralen Eigentümer; ViewModel-Tests können dann Dirty-Aggregation, Reset und Orchestrierung vollständig ohne bUnit abdecken. Entspricht dem aggregierten Pending-Muster des `SetupCardViewModel`. |
| `HasPendingChanges`-Aggregation | `public new bool HasPendingChanges` im `McpAccessCardViewModel` nach dem vorhandenen Muster aus `SetupCardViewModel` (`:88-108`): Aggregat aus Karten-Pending (`base.HasPendingChanges`) und den drei Unterbereichen. | `BaseCardViewModel.HasPendingChanges` ist nicht virtuell; das Projekt hat für genau dieses Problem bereits ein etabliertes Muster. |
| Filtertransport beim Speichern | **Wenn die Matrix dirty ist, reisen die Filter-Entwürfe als CSVs in den Zeilen des `McpScopeSetRequest` mit** (`McpAccessScopeDto` trägt bereits alle fünf Filterdimensionen; der Server persistiert sie beim Scope-Ersatz). **Nur bei unveränderter Matrix** wird `Mcp_SetFiltersAsync` je dirty persistierter Scope-Zeile aufgerufen. | Da `Mcp_SetScopesAsync` das Profil vollständig ersetzt und Scope-IDs dabei neu entstehen können, wäre ein anschließender Filteraufruf mit alten IDs fehleranfällig (404/Teilerfolg). Der Mittransport im Scope-Request nutzt den vorhandenen DTO-Vertrag und benötigt keine Serveränderung. |
| Filterbearbeitung für neue Matrix-Tupel | Filterbearbeitung bleibt auf persistierte, effektive Scope-Zeilen beschränkt. Für ein neu angehaktes Matrix-Tupel erscheint der eigentliche Filterbereich erst nach erfolgreichem Speichern und Neuladen; solange der Matrix-Entwurf mindestens ein Tupel ohne persistierte Scope-Zeile enthält, zeigt der Filterabschnitt zusätzlich den lokalisierten Hinweis `Mcp_Filters_NewScopesAfterSave` („Filter für neu hinzugefügte Rechte können nach dem Speichern gesetzt werden"). | Die Nichtbearbeitbarkeit folgt dem bisherigen UI-Verhalten und der fehlenden serverseitigen Scope-ID; der Hinweis macht die Einschränkung im Sinne des Requirements aktiv sichtbar statt sie nur implizit durch fehlende Zeilen wirken zu lassen. Da die Matrix ohnehin nur einen Satz Zeilen pro Tupel abbildet, ist die Tupel-Zuordnung der Filter-CSVs im Scope-Request eindeutig. |
| Editierbarkeit/Sichtbarkeit der Unterbereiche | Die **Editierbarkeit/Sichtbarkeit** richtet sich weiterhin ausschließlich nach dem persistierten (geladenen) Zustand: Matrix/Filter nur bei persistiertem `Level = Individuell`, Grants nur bei persistiertem `ApprovalMode = Granular`. Pending-Level-/ApprovalMode-Änderungen verändern die Unterbereiche vor dem Speichern nicht. Die Matrixzellen zeigen jedoch immer den Entwurfsstand aus `McpRightsDraftState`; bei nicht erfülltem persistiertem Level sind sie lediglich disabled. Dadurch bleibt ein nach Teilerfolg verbliebener Matrixentwurf auch dann sichtbar nachvollziehbar, wenn er vorübergehend nicht mehr editierbar ist. | Verhindert neue inkonsistente Entwürfe vor dem Speichern und entspricht im Ausgangszustand dem Ist-Verhalten, weil der Entwurf dort mit dem effektiven Profil initialisiert wird. Gleichzeitig wird nach einem Teilerfolg nicht nur ein Badge, sondern auch der tatsächlich verbliebene Matrixentwurf sichtbar. Für den Levelwechsel nach `Individuell` existiert der geforderte Sonderfall `StartIndividualEditAsync`. |
| `StartIndividualEditAsync` und offene Unterbereichsentwürfe | Offene Matrix-/Filter-/Grant-Entwürfe werden beim Sonderfall **verworfen** (nicht mitpersistiert); offene Kartenfeld-Änderungen werden wie bisher in den Update-Aufruf übernommen. | Da Matrix/Filter nur bei persistiert individuellem Level editierbar sind und der Sonderfall nur bei nicht-individuellem Level verfügbar ist, können praktisch nur Grant-Entwürfe offen sein. Das Mitpersistieren würde den Sonderfall zu einer zweiten Speicherorchestrierung ausbauen; das Verwerfen entspricht dem bisherigen Reload-Verhalten (Reseeding nach Reload). |
| Dirty-Badges | Eine kleine gemeinsame Komponente `DirtyBadge.razor` (lokalisiertes Label `Badge_UnsavedChanges`), die an vier Stellen eingesetzt wird: Kartenkopf/-bereich (Karte), Matrix-Sektion, Filter-Sektion und Grant-Sektion. Die Komponente rendert die stabile CSS-Klasse `dirty-badge` sowie ein Bereichsattribut `data-dirty-area` (`card`, `matrix`, `filters`, `grants`) als Test- und Styling-Anker. | Es existiert kein Dirty-Badge-System im Projekt; eine minimale wiederverwendbare Komponente vermeidet vierfach dupliziertes Markup und hält die Lokalisierung an einer Stelle. Die stabilen Anker machen sowohl die bereichsspezifischen MCP-Nachweise als auch die kartentypübergreifenden Reset-Regressionstests eindeutig. |
| Bestätigungsorchestrierung | Alle Bestätigungen werden **vor dem ersten API-Aufruf** in fester Reihenfolge sequenziell über `IConfirmationService.ConfirmAsync` gezeigt; die Ablehnung **irgendeiner** Bestätigung bricht den gesamten Speichervorgang ab, bevor irgendetwas persistiert wird. | Da alle Prüfungen clientseitig aus dem Gesamtentwurf berechenbar sind, entsteht kein halb persistierter Zustand durch Abbruch. Das ist die einzige Semantik, bei der Abbruch garantiert nebenwirkungsfrei ist. |

## Programmabläufe

### Laden und Reseeding der Entwürfe

1. `LoadAsync` lädt wie bisher Status, Detail, Levels, Options, Usage, Monitoring und baut das `CardRecord`.
2. `McpRightsDraftState` wird aus `Access.EffectiveScopes` und `Access.ApprovalGrants` neu initialisiert (Baseline = persistierter Stand): Matrixzellen `(DataType, Right)`, Filterdimensionen je persistierter Scope-Zeile (nur Zeilen mit `Id != Guid.Empty`), Grant-Tupel.
3. Nach erfolgreichem zentralem Speichern oder beim Sonderfall `StartIndividualEditAsync` läuft derselbe Reseed über den Reload.
4. Nach einem **Teilerfolg** wird die Baseline aus dem neu geladenen Serverstand aktualisiert; die Entwürfe der fehlgeschlagenen bzw. nicht ausgeführten Bereiche bleiben als Entwurf erhalten und werden gegenüber der neuen Baseline weiterhin als dirty geführt.

Beteiligte Klassen/Komponenten: `McpAccessCardViewModel`, `McpRightsDraftState`, `McpAccessDetailDto`.

### Bearbeiten eines Bereichs (Matrix / Filter / Grants / Kartenfeld)

1. Kartenfelder laufen unverändert über `ValidateFieldValue` in `_pendingFieldValues` (bestehender Mechanismus von `GenericCardPage`/`BaseCardViewModel`).
2. `McpRightsEditor` ruft bei Matrix-Toggle, Filter-Toggle und Grant-Toggle ViewModel-Methoden auf (`ToggleScopeCell`, `ToggleScopeFilter`, `ToggleGrantCell`), die `McpRightsDraftState` mutieren und die Read-Implikation anwenden (Entfernen von `Read` löscht alle anderen Rechte desselben Datentyps; Setzen eines Nicht-Read-Rechts ergänzt `Read` — bestehende Editor-Logik wandert ins ViewModel bzw. in den Draft-State).
3. Dirty-Flags entstehen durch Vergleich Entwurf ↔ Baseline (Set-Vergleich für Matrix und Grants; Dimensionsvergleich für Filter); `HasPendingChanges` aggregiert alle vier Bereiche.
4. Das Ribbon („Speichern"/„Zurücksetzen") ist enabled genau wenn `Access != null && HasPendingChanges` — damit wird die bisherige MCP-Ausnahme (Save nicht pending-gekoppelt) beseitigt.
5. `DirtyBadge` wird je dirty Bereich gerendert: Kartenbereich in `CardPage`/`GenericCardPage`-Einbindung bzw. im Extras-Panel-Kartenkopf, Matrix/Filter/Grants in den jeweiligen Sektionen des `McpRightsEditor`.
6. Es gibt keine Sektions-Speichern/Zurücksetzen-Schaltflächen mehr; der bisherige Hinweis `Mcp_Filters_PendingMatrix` entfällt zugunsten des Badge-Modells. Die Filter-Checkboxen persistierter Zeilen bleiben bei offener Matrix **nicht** mehr generell gesperrt — da Filter beim Matrix-Speichern mittransportiert werden, ist die bisherige Sperre obsolet; Filteränderungen an persistierten Zeilen sind auch bei offener Matrix zulässig. Enthält der Matrix-Entwurf zusätzlich ein Tupel ohne persistierte Scope-Zeile, blendet der Filterabschnitt den Hinweis `Mcp_Filters_NewScopesAfterSave` ein; dadurch ist erkennbar, warum für das neue Tupel noch keine Filtercheckboxen existieren.

Beteiligte Klassen/Komponenten: `McpAccessCardViewModel`, `McpRightsDraftState`, `McpRightsEditor.razor`, `DirtyBadge.razor`, `McpAccessExtrasPanel.razor`.

### Zentrales Speichern (`SaveAsync`)

1. Auflösung der Pending-Kartenfelder (Level, ApprovalMode, Ablauf, IP, Texte) wie bisher.
2. **Bestätigungsphase (vor jedem API-Aufruf), feste Reihenfolge:**
   1. Level-Downgrade erkannt (Pending-Level niedriger als persistiertes Level) → Warning `Confirmation_McpLevelDowngrade_*`.
   2. Scope-Erweiterung erkannt (Matrix-Entwurf enthält Tupel, die im effektiven persistierten Profil fehlen) → Warning `Confirmation_McpScopeExpand_*`.
   3. Grant-Verschärfung erkannt: neue Administration-Modify/Create-Grants → Critical `Confirmation_McpGrantAdminWrite_*`; sonst neue Complete/Modify/Create-Grants → Warning `Confirmation_McpGrantWrite_*` (Admin-Critical hat wie bisher Vorrang, es erscheint nur einer der beiden Dialoge).
   4. Wechsel nach `PreApproved` mit Buch-/Löschrecht im **resultierenden Gesamtentwurf** → Critical `Confirmation_McpPreApproved_*`.
   - Jede Ablehnung bricht den gesamten Speichervorgang ab; es wurde zu diesem Zeitpunkt noch nichts persistiert.
3. `ResultingProfileGrantsBookOrDelete` wird erweitert: Bei `Individuell` (persistiert oder pending) wird das resultierende Profil aus dem **Matrix-Entwurf** (falls dirty) bzw. sonst den geladenen effektiven Scopes bestimmt; bei Standardstufen weiterhin aus `McpLevelProfiles`-Daten über die geladenen `Levels`.
4. **Persistenzphase, feste Reihenfolge** — jeder Schritt nur, wenn der Bereich dirty ist bzw. der Seed-Fall vorliegt:
   1. `Mcp_UpdateAccessAsync` mit dem `McpAccessUpdateRequest` aus den Pending-Kartenfeldern (wenn Kartenfelder dirty oder — wie bisher — im Seed-Fall zwingend).
   2. `Mcp_SetScopesAsync` wenn Matrix dirty **oder** Wechsel nach `Individuell` (Seed-Fall: Entwurf bzw. bisher effektive Scopes als Seed). Die Zeilen enthalten die gemergten Filter-CSVs: Filter-Entwurf, falls für das Tupel vorhanden, sonst persistierte CSVs der bisherigen Zeile.
   3. `Mcp_SetFiltersAsync` je dirty persistierter Scope-Zeile — **nur wenn die Matrix nicht dirty war** (andernfalls bereits in Schritt 2 transportiert). Mehrere dirty Filter-Zeilen werden in deterministischer Reihenfolge nach `(DataType, Right, Id)` abgearbeitet. Da jede Zeile einen eigenen vollständigen Ersatz-Endpunkt besitzt, gilt die Teilerfolg-Granularität innerhalb dieses Schritts **zeilenweise**: bereits erfolgreich gespeicherte Filter-Zeilen gelten als persistiert und ihre Entwürfe werden verworfen; die fehlgeschlagene Zeile sowie alle noch nicht aufgerufenen dirty Zeilen bleiben als Entwürfe dirty. Die Teilerfolg-Meldung benennt bei einem Filterfehler die betroffene Zeile über Datentyp und Recht.
   4. `Mcp_SetApprovalGrantsAsync` wenn Grants dirty.
5. **Voller Erfolg:** alle Entwürfe werden verworfen, Karte wird neu geladen, Badges verschwinden.
6. **Teilerfolg:** Schlägt Schritt *n* fehl (Rückgabe `false` oder Exception über `LastError`), werden die übrigen Schritte nicht mehr ausgeführt. Bereits erfolgreich persistierte Bereiche gelten als persistiert (ihre Entwürfe werden verworfen); der Entwurf des fehlgeschlagenen Bereichs und die Entwürfe aller nicht ausgeführten Bereiche bleiben dirty erhalten — für den Filter-Schritt gilt die oben festgelegte zeilenweise Granularität. Die Karte wird neu geladen (Baseline-Aktualisierung), die verbliebenen Entwürfe bleiben bestehen und werden weiterhin mit Badges angezeigt. Dem Anwender wird eine sichtbare, lokalisierte Teilerfolg-Fehlermeldung angezeigt, die benennt: welcher Bereich bzw. welche Filter-Zeile fehlgeschlagen ist, dass bereits erfolgte Bereiche wirksam persistiert sind, und dass „Speichern" erneut betätigt werden kann (alle Endpunkte ersetzen vollständig, Wiederholung ist idempotent) oder „Zurücksetzen" die verbliebenen Entwürfe verwirft. Scheitert bereits Schritt 1, liegt kein Teilerfolg vor; es gilt die normale Fehleranzeige und alle Entwürfe bleiben unverändert dirty.

Beteiligte Klassen/Komponenten: `McpAccessCardViewModel`, `McpRightsDraftState`, `IApiClient`, `IConfirmationService`.

### Zentrales Zurücksetzen (`ResetPendingAsync`)

1. Kein Schreib-API-Aufruf.
2. `ClearPendingChanges()` leert die Karten-Pendingwerte.
3. `McpRightsDraftState` wird auf die Baseline des zuletzt geladenen `Access` zurückgesetzt (Matrix-, Filter-, Grant-Entwürfe = persistierter Stand).
4. `CardRecord` wird aus dem geladenen `Access` neu aufgebaut; Badges verschwinden; `RaiseStateChanged`.
5. Es wird nichts neu vom Server geladen (kein GET).

Beteiligte Klassen/Komponenten: `McpAccessCardViewModel`, `McpRightsDraftState`.

### `StartIndividualEditAsync` (unveränderter Sonderfall)

1. Unverändert: nur bei geladenem, nicht-individuellem Access verfügbar; baut `McpAccessUpdateRequest` mit `Level = Individuell` und übernimmt offene Kartenfeld-Pendingwerte; ruft sofort `Mcp_UpdateAccessAsync`; seedet die persistierten Scopes aus den bisher effektiven Scopes; lädt neu.
2. Offene Matrix-/Filter-/Grant-Entwürfe (praktisch nur Grant-Entwürfe möglich) werden mit dem Reload verworfen — sie werden **nicht** in den Sonderfall-Speichervorgang übernommen.
3. Fehlerbehandlung bleibt wie bisher (erneutes Laden plus Fehleranzeige).

Beteiligte Klassen/Komponenten: `McpAccessCardViewModel`, `IApiClient`.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `McpRightsDraftState` | Datenmodellklasse (Zustand, `FinanceManager.Web/ViewModels/Mcp`) | Hält Matrix-Entwurf (`HashSet<(McpDataType, McpRightKind)>`), Filter-Entwürfe je persistierter Scope-ID (Dimension → Wertemenge) und Grant-Entwurf samt Baseline; bietet Vergleichs-/Dirty-Methoden (`IsMatrixDirty`, `IsFiltersDirty`, `IsGrantsDirty`, `IsFilterDirty(scopeId)`), Mutationsmethoden mit Read-Implikation (`ToggleScopeCell`, `ToggleFilter`, `ToggleGrantCell`), `Reset`-/`Reseed`-Methoden sowie `BuildScopeRows()` (inkl. Filter-CSV-Merge) und `BuildGrantDtos()`. |
| `DirtyBadge.razor` | UI-Komponente (`FinanceManager.Web/Components/Shared`) | Kleine lokalisierte Badge („Ungespeicherte Änderungen"), wiederverwendbar für die vier Bereiche; Parameter optional für Tooltip/Bereichskontext. |

Keine neuen DTOs, keine neuen Enums, keine neuen Interfaces. `EnumCoverageTests` ist nicht betroffen.

## Änderungen an bestehenden Klassen

### `McpAccessCardViewModel` (ViewModel)

- **Neue Eigenschaften:**
  - `Drafts` (`McpRightsDraftState`) — zentraler Unterbereichs-Entwurfsstand.
  - `HasPendingChanges` (`public new bool`) — Aggregat aus `base.HasPendingChanges` (Karte) und den drei Draft-Bereichen, nach `SetupCardViewModel`-Muster.
  - Bereichs-Dirty-Properties für die UI: `IsCardDirty` (aus `_pendingFieldValues`), `IsMatrixDirty`, `IsFiltersDirty`, `IsGrantsDirty`.
- **Neue Methoden:**
  - `ToggleScopeCell(McpDataType, McpRightKind)` — delegiert an `McpRightsDraftState`, löst `RaiseStateChanged` aus.
  - `ToggleScopeFilter(Guid scopeId, string dimension, string value)` — wie oben.
  - `ToggleGrantCell(McpDataType, McpRightKind)` — wie oben.
- **Geänderte Methoden:**
  - `SaveAsync(CancellationToken)` — Umbau zur Gesamtorchestrierung: Bestätigungsphase über alle Bereiche (feste Reihenfolge, inkl. Scope-Erweiterung und Grant-Prüfungen, die aus den bisherigen Sofort-Speichermethoden hierher wandern), anschließend sequenzielle Persistenz mit Teilerfolg-Semantik; `ResultingProfileGrantsBookOrDelete` berücksichtigt den Matrix-Entwurf.
  - `ResetPendingAsync` — verwirft zusätzlich alle Unterbereichsentwürfe über `McpRightsDraftState.Reset`; XML-Kommentar wird an die neue Semantik angepasst.
  - `LoadAsync` — initialisiert/reseeedet `McpRightsDraftState` aus dem geladenen Detail.
  - `GetRibbonRegisterDefinition` — `Save` wird zusätzlich bei `!HasPendingChanges` disabled (Angleichung an den Gesamt-Pending-Stand); `Reset` prüft nun das aggregierte `HasPendingChanges`.
  - `SaveScopesAsync` / `SaveScopeFiltersAsync` / `SaveApprovalGrantsAsync` — entfallen als öffentliche Sofort-Persistenzmethoden; ihre Bestätigungs- und Payload-Logik wandert in die interne Orchestrierung von `SaveAsync`.
  - `StartIndividualEditAsync` — Verhalten unverändert; lediglich der Reseed von `McpRightsDraftState` nach dem Reload ergänzt sich implizit über `LoadAsync`.
- **Neue Events:** keine (bestehendes `StateChanged` genügt).
- **Neue Event-Handler:** keine.

### `McpRightsEditor.razor` (UI-Komponente)

- **Entfernt:** Sektions-Schaltflächen Speichern/Zurücksetzen für Matrix und Grants sowie die zeilenweisen Filter-Speichern-Schaltflächen; private Draft-Felder `_draft`, `_dirty`, `_filterDrafts`, `_grantDraft`, `_grantDirty` samt Seed-/Reset-Logik; Aufrufe der entfallenen Provider-Sofort-Speichermethoden.
- **Geändert:** Liest Entwürfe und Dirty-Zustände ausschließlich aus `Provider.Drafts` bzw. den Provider-Dirty-Properties; Toggles rufen die neuen Provider-Methoden auf; Matrixzellen binden immer den Entwurfsstand und werden bei nicht erfülltem persistiertem Level nur disabled; Filterbereiche persistierter Zeilen bleiben bei offener Matrix editierbar (Sperre/`Mcp_Filters_PendingMatrix` entfällt); Editierbarkeit/Sichtbarkeit weiterhin nach persistiertem `Level`/`ApprovalMode` des geladenen Access.
- **Neu:** `DirtyBadge`-Einbindung in Matrix-, Filter- und Grant-Sektion; sichtbarer Hinweis `Mcp_Filters_NewScopesAfterSave`, wenn der Matrix-Entwurf ein Tupel ohne persistierte Scope-Zeile enthält. Für die geplanten E2E-Nachweise erhalten die interaktiven Zellen stabile, nicht lokalisierte Datenattribute: Matrixzellen `data-mcp-datatype`/`data-mcp-right`, Filtercheckboxen `data-mcp-scope-id`/`data-mcp-dimension`/`data-mcp-value`, Grantzellen `data-mcp-grant-datatype`/`data-mcp-grant-right`.

### `McpAccessExtrasPanel.razor` (UI-Komponente)

- **Neu:** Platzierung der bereichsbezogenen Dirty-Badges (Karten-Badge im Kopfbereich der Rechte-/Stammdaten-Sektion bzw. Übergabe an die Kartenanzeige); kein eigenes Persistenzverhalten.

### `GenericCardPage.razor` / `CardPage.razor` (UI)

- **Geändert:** Anzeige des Karten-Dirty-Badges, wenn der geladene Provider ein dirty Karten-Pending meldet — vorzugsweise über eine optionale Schnittstelle/Pattern (z. B. Prüfung auf `McpAccessCardViewModel` ist nicht generisch wünschenswert; stattdessen wird geprüft, ob das ViewModel eine kleine marker-artige Abfrage bereitstellt). **Designfestlegung:** `BaseCardViewModel` erhält eine virtuelle/öffentliche Abfrage der Karten-Dirty-Information, die `GenericCardPage` generisch nutzt — ohne MCP-Spezialfall im generischen Renderer. Keine weiteren Änderungen an den generischen Eingabehandlern.

### `BaseCardViewModel<TKeyValue>` (ViewModel-Basisklasse)

- **Neue Eigenschaft:** öffentliche, virtuelle Dirty-Abfrage für den Kartenbereich (z. B. `HasCardFieldPendingChanges` o. ä. auf Basis von `_pendingFieldValues`), damit `GenericCardPage` das Karten-Badge kartentypübergreifend rendern kann; bestehende Member bleiben unverändert (insbesondere kein Verhaltenseingriff in andere Kartentypen — das Badge ist rein additiv und wird nur gerendert, wenn dirty).

### Ressourcen (`FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx`)

Neue bzw. geänderte Keys (de/en, neutral als Fallback):
- `Badge_UnsavedChanges` — Badge-Text.
- `Mcp_SavePartialFailure_Title` / `Mcp_SavePartialFailure_Message` — sichtbare Teilerfolg-Fehlermeldung mit Platzhaltern für den fehlgeschlagenen Bereich bzw. die fehlgeschlagene Filter-Zeile.
- `Mcp_Filters_NewScopesAfterSave` — Hinweis, dass Filter für neu hinzugefügte Matrix-Tupel erst nach dem Speichern bearbeitet werden können.
- Entfallende/umgenutzte Keys: `Mcp_Matrix_Dirty`, `Mcp_Filters_PendingMatrix` werden durch das Badge-Modell ersetzt (nicht mehr referenzierte Keys dürfen entfernt oder belassen werden — Entfernen nur, wenn keine anderen Referenzen bestehen).

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine neuen Validierungen. Die serverseitige Validierung (`ValidateScopes`, `ValidateGrants`, F3-Matrix, Read-Implikation, Besitz- und Admin-Prüfungen) bleibt die verbindliche Wahrheit und wird nicht verändert oder in der UI dupliziert. Die bestehende Editor-Eingabelogik (Read-Implikation beim Togglen) wandert unverändert in den Draft-State.

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Andere Kartentypen:** Die additive Badge-Abfrage in `BaseCardViewModel`/`GenericCardPage` darf das Verhalten anderer Karten nicht ändern; das Badge erscheint dort ebenfalls bei Pending — das ist eine gewollte, konsistente Verbesserung, muss aber in den kartentypübergreifenden E2E-Tests (Reset-Tests) mitverifiziert werden.
- **`McpAccessService`/Audit:** Serverseitig unverändert; durch die Orchestrierung kann ein einzelner „Speichern"-Klick jetzt bis zu vier Schreib-Endpunkte nacheinander auslösen — Audit-Einträge entstehen je Endpunkt wie bisher, das ist fachlich korrekt.
- **Synthetische Scope-IDs (Prüfpunkt aus Bestandsaufnahme 4.6):** Abgeleitete Standard-Level-Scopes erhalten entgegen der DTO-Dokumentation keine `Guid.Empty`-ID, weil `Entity.Id` vorbelegt ist. Da die Filterdarstellung auf `Id != Guid.Empty` beruht, ist während der Umsetzung zu prüfen, ob bei Standardstufen sichtbar falsche Filterbereiche entstehen. Die Behebung (serverseitiges Mapping abgeleiteter Zeilen auf `Guid.Empty` im DTO) ist eine kleine, vom Scope-Ausschluss nicht betroffene Korrektur der Transportdarstellung und wird bei Bestätigung als Bugfix mit Test umgesetzt; sie ändert keine Validierung, Besitzprüfung oder Audit-Logik.
- **`SetupCardViewModel`:** Dient nur als Muster; keine Änderung.
- **Teilerfolg bei Netzwerkfehlern:** Da keine Transaktion über Endpunkte hinweg existiert, bleibt ein Restrisiko inkonsistenter Zwischenstände; es wird durch die feste Schrittfolge (Kartenfelder zuerst, Scopes vor Filtern) und die Idempotenz aller Endpunkte minimiert und durch die Teilerfolg-Darstellung transparent gemacht.

## Umsetzungsreihenfolge

1. **`McpRightsDraftState` anlegen**
   - Voraussetzungen: Keine (nur vorhandene DTOs/Enums).
   - Beschreibung: Zustandsklasse mit Baseline/Entwürfen, Dirty-Vergleichen, Mutationsmethoden (Read-Implikation aus `McpRightsEditor` übernehmen), `BuildScopeRows` mit Filter-CSV-Merge, `BuildGrantDtos`, `Reset`/`Reseed`. Unit-Tests für die Klasse direkt mitanlegen.

2. **ViewModel-Umbau: Draft-Integration und `HasPendingChanges`-Aggregation**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: `McpAccessCardViewModel` erhält `Drafts`, Bereichs-Dirty-Properties, `public new HasPendingChanges`, Toggle-Delegationsmethoden; `LoadAsync` reseeedet den Draft-State; Ribbon-Enabled-Zustände von Save/Reset auf das Aggregat umstellen.

3. **ViewModel-Umbau: zentrale Speicherorchestrierung mit Bestätigungsphase und Teilerfolg-Semantik**
   - Voraussetzungen: Schritt 2.
   - Beschreibung: `SaveAsync` wie im Programmablauf beschrieben umbauen; Bestätigungslogik aus `SaveScopesAsync`/`SaveApprovalGrantsAsync` in die Bestätigungsphase überführen; `ResultingProfileGrantsBookOrDelete` auf Entwurfsbasis erweitern; Teilerfolg-Pfad (Baseline-Aktualisierung nach Reload, verbleibende Entwürfe, Teilerfolg-Fehlermeldung); öffentliche Sofort-Speichermethoden entfernen.

4. **`ResetPendingAsync` erweitern**
   - Voraussetzungen: Schritt 2.
   - Beschreibung: Reset über alle Bereiche, Kommentar-/Dokumentationsanpassung.

5. **Ressourcen anlegen (`Pages.resx`, `Pages.de.resx`, `Pages.en.resx`)**
   - Voraussetzungen: Keine.
   - Beschreibung: Neue Keys für Badge, Teilerfolg-Meldung und den Hinweis `Mcp_Filters_NewScopesAfterSave` in de/en/neutral.

6. **`DirtyBadge.razor` und Badge-Integration in `GenericCardPage`/`BaseCardViewModel`**
   - Voraussetzungen: Schritt 5.
   - Beschreibung: Badge-Komponente; virtuelle Karten-Dirty-Abfrage in `BaseCardViewModel`; generische Badge-Darstellung im Kartenrenderer bei dirty Karten-Pending.

7. **`McpRightsEditor.razor` umbauen**
   - Voraussetzungen: Schritte 2, 3, 6.
   - Beschreibung: Dumb Component auf Provider-Basis; Sektionsbuttons und private Drafts entfernen; Matrixzellen an den Entwurfsstand binden; Filter-Sperre bei offener Matrix entfernen; Badges je Sektion; stabile `data-mcp-*`-Testanker an Matrix-, Filter- und Grant-Zellen; Hinweis `Mcp_Filters_NewScopesAfterSave` bei neuen Matrix-Tupeln; Sichtbarkeit/Editierbarkeit weiterhin persistenzbasiert.

8. **`McpAccessExtrasPanel.razor` anpassen**
   - Voraussetzungen: Schritt 6.
   - Beschreibung: Badge-Platzierung im Panel; keine Verhaltensänderung der Sofort-Aktionsbuttons (Rotate/Activate/Deactivate/Revoke).

9. **Prüfpunkt synthetische Scope-IDs**
   - Voraussetzungen: Keine.
   - Beschreibung: Reproduktionstest schreiben, ob Standard-Level-`EffectiveScopes` mit `Id != Guid.Empty` im DTO ankommen; bei Bestätigung serverseitiges DTO-Mapping (`ToDetail`/`McpScopeEvaluator`-Pfad) so korrigieren, dass abgeleitete Zeilen `Guid.Empty` tragen, inkl. Test in `McpAccessServiceTests`.

10. **Unit-/Komponententests**
    - Voraussetzungen: Schritte 1–8.
    - Beschreibung: Neue und angepasste Tests gemäß Testabschnitt.

11. **E2E-Tests**
    - Voraussetzungen: Schritte 6–8.
    - Beschreibung: Neue und angepasste Playwright-Tests gemäß Testabschnitt.

12. **Reale End-to-End-Abnahme mit Screenshot-Sichtprüfung**
    - Voraussetzungen: Schritte 1–11.
    - Beschreibung: Manueller/realer Durchlauf der Akzeptanzszenarien mit dokumentierter Screenshot-Sichtprüfung der Badges, Dialoge und Teilerfolg-Darstellung.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `ToggleScopeCell_NonRead_AddsReadImplicitly` | `McpRightsDraftStateTests` (neu) | Read-Implikation beim Setzen von Nicht-Read-Rechten. |
| `ToggleScopeCell_RemoveRead_RemovesOtherRights` | `McpRightsDraftStateTests` | Entfernen von `Read` löscht alle Rechte des Datentyps. |
| `IsMatrixDirty_DetectsChangesAgainstBaseline` | `McpRightsDraftStateTests` | Dirty-Erkennung Matrix inkl. Rückkehr zum Ausgangsstand (nicht dirty). |
| `IsFilterDirty_PerScopeAndDimension` | `McpRightsDraftStateTests` | Dirty-Erkennung Filter je Zeile/Dimension. |
| `IsGrantsDirty_DetectsChanges` | `McpRightsDraftStateTests` | Dirty-Erkennung Grants. |
| `BuildScopeRows_MergesFilterDraftsIntoCsvs` | `McpRightsDraftStateTests` | Filter-Entwürfe werden beim Scope-Request in die Zeilen-CSVs gemergt; unveränderte Zeilen behalten persistierte CSVs. |
| `Reset_RestoresBaselineAllAreas` | `McpRightsDraftStateTests` | Reset stellt Baseline in allen drei Bereichen wieder her. |
| `HasPendingChanges_TrueWhenOnlyMatrixDirty` / `...OnlyFilterDirty` / `...OnlyGrantsDirty` / `...OnlyCardDirty` | `McpAccessCardViewModelTests` | Gesamt-Pending aggregiert jeden Bereich einzeln. |
| `SaveAsync_SavesAllDirtyAreas_InOrder` | `McpAccessCardViewModelTests` | Aufrufreihenfolge `Mcp_UpdateAccessAsync` → `Mcp_SetScopesAsync` → `Mcp_SetFiltersAsync` (nur wenn Matrix nicht dirty) → `Mcp_SetApprovalGrantsAsync` per Mock-Verifikation. |
| `SaveAsync_MatrixDirty_TransportsFiltersInScopeRows_NoSetFiltersCall` | `McpAccessCardViewModelTests` | Bei dirty Matrix erfolgt kein `Mcp_SetFiltersAsync`; Filter stecken im Scope-Request. |
| `SaveAsync_FiltersOnly_CallsSetFiltersPerDirtyScope` | `McpAccessCardViewModelTests` | Bei sauberer Matrix werden nur dirty Zeilen per Filter-API gespeichert; Reihenfolge deterministisch nach `(DataType, Right, Id)`. |
| `SaveAsync_PartialFailureAtSecondFilterRow_CommitsFirstRowAndKeepsRemainingRowsDirty` | `McpAccessCardViewModelTests` | Zeilenweise Teilerfolg-Granularität im Filter-Schritt: erste dirty Zeile gilt als persistiert, fehlgeschlagene und noch nicht aufgerufene Zeilen bleiben dirty; Meldung benennt die fehlgeschlagene Zeile. |
| `SaveAsync_Confirmations_InFixedOrder` | `McpAccessCardViewModelTests` | Bei gleichzeitigem Level-Downgrade, Scope-Erweiterung, Write-Grant und PreApproved erscheinen die Dialoge in der festgelegten Reihenfolge (Sequenz über `IConfirmationService`-Mock). |
| `SaveAsync_ConfirmationCancelled_PersistsNothing` | `McpAccessCardViewModelTests` | Ablehnung irgendeiner Bestätigung → keinerlei API-Aufrufe (je Dialog parametrisiert). |
| `SaveAsync_PreApprovedCheck_UsesPendingMatrixDraft` | `McpAccessCardViewModelTests` | PreApproved-Critical wird durch Book/Delete aus dem Matrix-Entwurf ausgelöst, auch wenn das persistierte Profil diese Rechte nicht enthält. |
| `SaveAsync_PartialFailureAtScopes_KeepsFilterAndGrantDraftsDirty` | `McpAccessCardViewModelTests` | Teilerfolg: Update erfolgreich, Scopes fehlgeschlagen → Kartenentwurf verworfen, Matrix/Filter/Grant-Entwürfe bleiben dirty, Fehlermeldung gesetzt, Neuladen erfolgt. |
| `SaveAsync_FailureAtFirstStep_KeepsEverythingDirty` | `McpAccessCardViewModelTests` | Fehler in Schritt 1 → nichts persistiert, alle Entwürfe dirty, normale Fehleranzeige ohne Teilerfolg-Text. |
| `SaveAsync_RetryAfterPartialFailure_IsIdempotent` | `McpAccessCardViewModelTests` | Erneutes Speichern nach Teilerfolg führt nur die noch dirty Bereiche aus und endet im sauberen Zustand. |
| `SaveAsync_NoPendingChanges_DoesNothing` | `McpAccessCardViewModelTests` | Kein API-Aufruf ohne Pending. |
| `Reset_DiscardsAllAreaDrafts_WithoutApiCalls` | `McpAccessCardViewModelTests` | Ersetzt `Reset_DoesNotTouchScopesFiltersOrGrants`: Reset verwirft Matrix-/Filter-/Grant- und Kartenentwürfe ohne jeden Schreib- oder GET-Aufruf. |
| `Ribbon_SaveAndReset_DisabledUnlessPending` | `McpAccessCardViewModelTests` | Enabled-Zustände spiegeln den Gesamt-Pending-Stand (Save initial disabled). |
| `StartIndividualEdit_KeepsCardFieldCarryover_DiscardsGrantDraft` | `McpAccessCardViewModelTests` | Kartenfeld-Übernahme unverändert; offener Grant-Entwurf wird nicht persistiert und nach Reload verworfen. |
| `McpRightsEditor` Komponententests (bUnit): Badges sichtbar je dirty Bereich; keine Sektions-Speichern/Zurücksetzen-Buttons mehr; Filter persistierter Zeilen bei offener Matrix editierbar; Hinweis `Mcp_Filters_NewScopesAfterSave` bei neuem Matrix-Tupel sichtbar | `McpRightsEditorTests` (neu) | UI-Verdrahtung des Dumb Component mit dem Provider inklusive Sichtbarmachung der Filter-Einschränkung. |
| Ggf. `GetAsync_StandardLevel_DerivedScopesHaveEmptyId` | `McpAccessServiceTests` | Nur bei Bestätigung des ID-Prüfpunkts: abgeleitete Scopes tragen `Guid.Empty`. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `McpAccessCardViewModelTests.Reset_DoesNotTouchScopesFiltersOrGrants` | Dokumentiert das alte Sofortpersistenz-Modell; wird durch `Reset_DiscardsAllAreaDrafts_WithoutApiCalls` ersetzt. |
| `McpAccessCardViewModelTests.Ribbon_ContainsReset_AfterSave_InManageGroup` | Disabled-Bedingung von Save/Reset ändert sich (Gesamt-Pending); Erwartungen prüfen/angleichen. |
| `CardResetRibbonConsistencyTests` | MCP-Save/Reset-Enabled-Logik ändert sich; initiale Disabled-Erwartung bleibt bestehen, MemberData prüfen. |
| Bestehende `SaveAsync_*`-Tests in `McpAccessCardViewModelTests` | Bestätigungsreihenfolge/Orchestrierung ändert sich; Mocks müssen ggf. um Scope-/Grant-Endpunkte und Draft-State erweitert werden; fachliche Erwartungen (Seeding, PreApproved) bleiben bestehen. |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Happy Path: initial sind Ribbon-„Speichern" und „Zurücksetzen" disabled; Kartenfeld + Matrixzelle + Filter + Grant ändern aktiviert beide Aktionen und zeigt je Bereich ein Badge; ein Ribbon-„Speichern" persistiert alles; danach sind beide Aktionen wieder disabled und der Serverstand ist verifiziert | `FinanceManager.Tests.E2E/Tests/Cards/McpAccessCardPendingPlaywrightTests.cs` (neu), Test `McpAccessCard_PendingSave_PersistsAllAreas_AndTogglesRibbonEnabled` | Szenario 1 | Zentraler Benutzerfluss über Ribbon, Editor, Dialoge und Server — nur E2E nachweisbar; Enabled-Zustände werden explizit vor der ersten Änderung, nach der ersten Änderung und nach dem Speichern assertiert. |
| Pflicht | Zentrales Zurücksetzen: Entwürfe in mehreren Bereichen anlegen → Ribbon-„Zurücksetzen" → alle Entwürfe und Badges verschwinden, persistierter Stand sichtbar, keine Serveränderung | `McpAccessCardPendingPlaywrightTests`, Test `McpAccessCard_Reset_DiscardsDraftsInAllAreas` | Szenario 2 | Sichtbare Verwerfungswirkung über alle Bereiche hinweg. |
| Pflicht | Keine Sektions-Speichern/Zurücksetzen-Schaltflächen mehr im Rechte-Editor | `McpAccessCardPendingPlaywrightTests`, Test `McpAccessCard_RightsEditor_HasNoSectionSaveOrResetButtons` | Szenario 1 | Reine UI-Eigenschaft. |
| Pflicht | Bestätigungsdialog bei Scope-Erweiterung erscheint beim zentralen Speichern; Abbruch persistiert nichts; Dialoginhalt liegt vollständig innerhalb des Dialog-Containers (BoundingBox-Vergleich nach Referenz `PostingRulesOverlay_OpensAndCloses_ViaRibbon`) | `McpAccessCardPendingPlaywrightTests`, Test `McpAccessCard_ScopeExpansionConfirmation_CancelPersistsNothing_AndFitsDialog` | Szenario 3 | Dialog-Orchestrierung inkl. Abbruch und geometrischer Layout-Nachweis nur im Browserfluss prüfbar. |
| Pflicht | Filterbearbeitung einer persistierten Zeile bei offener Matrix möglich; gemeinsames Speichern überträgt beides; bei einem neu angehakten Matrix-Tupel ohne persistierte Scope-Zeile erscheint der Hinweis `Mcp_Filters_NewScopesAfterSave` | `McpAccessCardPendingPlaywrightTests`, Test `McpAccessCard_MatrixAndFilterDrafts_SaveTogether_AndShowNewTupleFilterHint` | Szenario 1 und Filter-Einschränkung | Kopplung Matrix/Filter und sichtbare Erklärung der Einschränkung sind UI-Verhalten. |
| Pflicht | Dirty-Badges liegen innerhalb ihrer Sektionscontainer (BoundingBox) | `McpAccessCardPendingPlaywrightTests`, Assertion in `McpAccessCard_PendingSave_PersistsAllAreas_AndTogglesRibbonEnabled` | Szenario 1 | Neue sichtbare UI-Elemente, Überlauf ausschließen. |
| Pflicht | Sichtbarer Teilerfolg: `Postings/Read` in der Matrix abwählen und gleichzeitig `Level` pending von `Individuell` auf `Analyse` stellen; nach Bestätigen des Level-Downgrades ist `Mcp_UpdateAccessAsync` erfolgreich, `Mcp_SetScopesAsync` scheitert serverseitig zwingend an der Individuell-Level-Prüfung; die Teilerfolg-Meldung benennt den Scope-Bereich, das Matrix-Badge und der leere Matrixentwurf bleiben sichtbar, und „Zurücksetzen" verwirft den verbleibenden Entwurf | `McpAccessCardPendingPlaywrightTests`, Test `McpAccessCard_PartialFailure_ShowsVisibleMessage_AndResetClearsRemainingDraft` | Szenario 4 | Der Fehlerfall ist ohne Netzwerk-Mock allein über UI-Aktionen deterministisch auslösbar; nur E2E beweist die tatsächliche sichtbare Fehlerdarstellung, den verbleibenden Entwurf und den Wiederherstellungsweg im Browser. Der erfolgreiche Wiederholungsfall bleibt zusätzlich per Unit-Test `SaveAsync_RetryAfterPartialFailure_IsIdempotent` abgesichert. |
| Pflicht | PreApproved-Critical auf Entwurfsbasis: `ApprovalMode` pending auf `PreApproved` stellen und `StatementDrafts/Book` in der Matrix anhaken; nach der vorhergehenden Scope-Erweiterungs-Warnung erscheint die Critical-Bestätigung, obwohl das persistierte Profil kein Book/Delete enthält | `McpAccessCardPendingPlaywrightTests`, Test `McpAccessCard_PreApprovedConfirmation_IsTriggeredByPendingMatrixDraft` | Szenario 5 | Vollständig über Nutzeraktionen erreichbar; der entscheidende neue Fachfall ist die Auslösung durch den noch nicht persistierten Matrix-Entwurf im echten Dialogfluss. |
| Pflicht | Kartentypübergreifende Badge-Regression: generisches Karten-Badge erscheint nach einer Feldänderung und verschwindet nach Reset bei Kontakt- und Sparplan-Karte ohne deren bisherige Reset-Semantik zu verändern | Bestehende `CardResetPlaywrightTests` (`ContactCard_Reset_RestoresPersistedValues`, `ContactCardNew_Reset_RestoresInitialState`, `SavingsPlanCard_Reset_RestoresPersistedValues`) | Seiteneffekt generisches Karten-Badge | Das Badge wird generisch in `GenericCardPage` gerendert; nur browserbasierte Regression verhindert Layout-/Sichtbarkeitsbrüche außerhalb der MCP-Karte. |

#### Konkrete E2E-Testdaten und Fixtures

Für alle neuen MCP-E2E-Tests wird in `McpAccessCardPendingPlaywrightTests` eine private Hilfsmethode `SeedIndividualAccessAsync(McpApprovalMode approvalMode = McpApprovalMode.Granular)` mit Rückgabe eines lokalen Seed-Records (Access-DTO, Detail-DTO, persistierte Scope-ID, ursprüngliche MCP-Einstellungen) ergänzt. Sie verwendet die vorhandene Infrastruktur aus `CardResetPlaywrightTests` bzw. dem E2E-Projekt:

- Admin-Benutzer: eindeutiger Benutzername `mcp-pending-{Guid.NewGuid():N}`, Passwort `Secret123`, Erzeugung über `TestUserSeeder.EnsureUserAsync(..., isAdmin: true)`, Login über `AuthGateway.LoginAsync`.
- MCP-Aktivierung: ursprüngliche Einstellungen per `GET /api/mcp-audit/settings` lesen, danach `PUT /api/mcp-audit/settings` mit `new McpSettingsUpdateRequest(true, true)`; jede Testmethode stellt die ursprünglichen Werte im `finally` wieder her (Muster aus `McpAccessCard_Reset_KeepsScopes`).
- Zugang: `POST /api/mcp-accesses` mit `new McpAccessCreateRequest($"mcp-access-{Guid.NewGuid():N}", null, (short)McpAccessLevel.Individuell, (short)approvalMode, null, null, new[] { scope })`.
- Initiale Scope-Zeile: `scope = new McpAccessScopeDto(Guid.Empty, (short)McpDataType.Postings, (short)McpRightKind.Read, null, null, null, null, null)`.
- Nach dem Anlegen wird `GET /api/mcp-accesses/{id}` aufgerufen; der Seed ist erst gültig, wenn genau die Zeile `Postings/Read` mit `Id != Guid.Empty` vorhanden ist. Diese ID wird für die Filterinteraktion verwendet.
- Für den Filter-Toggle wird bewusst die enum-basierte Dimension `AccountTypes` mit dem Wert `"0"` (`AccountType.Giro`) verwendet. Dieser Wert ist immer über die Enum-Werte verfügbar; es müssen **keine** Kontakt-, Wertpapier-, Sparplan- oder Anhangskategorien geseedet werden. Diese Kategorielisten in `McpAccessOptionsDto` dürfen daher leer sein.
- Wechselwirkungen der einzelnen Tests: Kartenfeld `Description` auf `desc-{Guid.NewGuid():N}`; Matrix-Erweiterung `Contacts/Read`; Write-Grant `Contacts/Modify`; PreApproved-Auslöser `StatementDrafts/Book` (die UI ergänzt `StatementDrafts/Read` implizit); Teilerfolg-Auslöser Abwahl der initialen Matrixzelle `Postings/Read` plus Pending-Level `Analyse`. Happy-Path-, Reset- und Matrix/Filter-Tests verwenden den Standardwert `McpApprovalMode.Granular`; PreApproved- und Teilerfolg-Tests rufen die Hilfsmethode mit `McpApprovalMode.PerAction` auf, damit der Moduswechsel bzw. der fachliche Auslöser eindeutig ist.
- Für die kartentypübergreifenden Badge-Regressionen werden keine neuen Fixtures benötigt: Die vorhandenen Reset-Tests seeden bereits konkret einen Kontakt über `POST /api/contacts` (`ContactCreateRequest`) und einen Sparplan über `POST /api/savings-plans` (`SavingsPlanCreateRequest`); ergänzt werden nur die Badge-Assertions im jeweils vorhandenen Ablauf.

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `CardResetPlaywrightTests.McpAccessCard_Reset_KeepsScopes` | Erwartung/Kommentar an neue Semantik anpassen: bereits persistierte Scopes bleiben erhalten, aber nicht persistierte Entwürfe aller Bereiche werden verworfen; Erweiterung um lokale Entwurfs-Badges vor/nach Reset. |
| `CardResetPlaywrightTests.ContactCard_Reset_RestoresPersistedValues` | Zusätzlich assertieren, dass `.dirty-badge[data-dirty-area='card']` nach der Namensänderung sichtbar und nach Reset wieder verborgen ist; bestehende Reset-Erwartungen unverändert. |
| `CardResetPlaywrightTests.ContactCardNew_Reset_RestoresInitialState` | Gleiche Badge-Assertion im Create-Modus; keine Persistenz des verworfenen Namens weiterhin sicherstellen. |
| `CardResetPlaywrightTests.SavingsPlanCard_Reset_RestoresPersistedValues` | Gleiche Badge-Assertion für einen zweiten bestehenden Kartentyp außerhalb MCP. |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | **Happy Path: Gesamtentwurf über alle Bereiche speichern** | Nutzer bearbeitet die Karte eines persistierten, individuellen, granular konfigurierten Zugangs | Zugang existiert und ist geladen; keine Entwürfe offen; alle benötigten Optionsdaten geladen | 1. Kartenfeld `Description` ändern → Karten-Badge erscheint, Ribbon-„Speichern"/„Zurücksetzen" werden enabled. 2. Matrixzelle anhaken → Matrix-Badge erscheint. 3. Filterwert einer persistierten Zeile ändern → Filter-Badge erscheint. 4. Grant-Zelle (Write) anhaken → Grant-Badge erscheint. 5. Ribbon-„Speichern" betätigen. 6. Scope-Erweiterungs- und Grant-Warnungen nacheinander bestätigen. | Nach den Bestätigungen werden alle Bereiche gespeichert; alle Badges verschwinden; die Karte zeigt den neu geladenen persistierten Stand; Ribbon-„Speichern"/„Zurücksetzen" sind wieder disabled. Serverseitig verifiziert: Update, Scopes inkl. Filter-CSVs und Grants persistiert. | E2E-Test (Pflicht) + reale End-to-End-Abnahme mit Screenshot-Sichtprüfung (Badges vor/nach Speichern, Dialoge) |
| 2 | **Zentrales Zurücksetzen verwirft alle Entwürfe** | Nutzer hat Entwürfe in Karte, Matrix und Grants angelegt und betätigt Ribbon-„Zurücksetzen" | Wie Szenario 1, Entwürfe in drei Bereichen offen | 1. „Zurücksetzen" betätigen. | Alle Badges verschwinden sofort; Karte, Matrix, Filter und Grants zeigen den zuletzt persistierten Stand; kein Netzwerk-Schreibzugriff erfolgt; bereits persistierte Serverdaten bleiben unverändert. | E2E-Test (Pflicht) + Unit-Test `Reset_DiscardsAllAreaDrafts_WithoutApiCalls` |
| 3 | **Abbruch einer Bestätigung persistiert nichts** | Nutzer erweitert die Matrix und speichert | Matrix-Entwurf offen | 1. „Speichern" betätigen. 2. Scope-Erweiterungs-Warnung erscheint. 3. Nutzer bricht ab. | Kein einziger Persistenzaufruf erfolgt; Entwurf und Badges bleiben unverändert erhalten; der Nutzer kann erneut speichern oder zurücksetzen. | E2E-Test (Pflicht) + Unit-Test `SaveAsync_ConfirmationCancelled_PersistsNothing` |
| 4 | **Teilerfolg wird transparent dargestellt; Wiederholung oder Zurücksetzen bleibt möglich** | Nutzer speichert einen Gesamtentwurf; der Scope-Endpunkt schlägt fehl (im E2E deterministisch durch pending Levelwechsel `Individuell` → `Analyse` bei gleichzeitig dirty Matrix) | Entwürfe in Karte und Matrix offen; Kartenfeld-Update erfolgreich, Scope-Speicherung schlägt fehl | 1. „Speichern" betätigen und Bestätigungen akzeptieren. 2. Schritt 1 (Update) erfolgreich, Schritt 2 (Scopes) schlägt fehl. 3. Nutzer verwirft den verbleibenden Entwurf mit „Zurücksetzen" oder — bei einem transienten Fehler — wiederholt „Speichern". | Die sichtbare Teilerfolg-Fehlermeldung benennt den fehlgeschlagenen Bereich und erklärt, dass bereits erfolgte Änderungen wirksam sind; der Kartenentwurf ist verworfen (persistiert); der Matrixentwurf bleibt mit Badge dirty und in den (deaktivierten) Matrixzellen sichtbar; „Zurücksetzen" entfernt den verbleibenden Entwurf und das Badge. Bei einem transienten Fehler führt erneutes „Speichern" nur die noch dirty Bereiche aus und endet bei Erfolg im sauberen Zustand. | E2E-Test `McpAccessCard_PartialFailure_ShowsVisibleMessage_AndResetClearsRemainingDraft` + Unit-Tests `SaveAsync_PartialFailureAtScopes_*`, `SaveAsync_RetryAfterPartialFailure_IsIdempotent` |
| 5 | **PreApproved-Prüfung berücksichtigt Matrix-Entwurf** | Nutzer stellt `ApprovalMode` auf `PreApproved` (pending) und hakt gleichzeitig `StatementDrafts/Book` in der Matrix an | Individueller Zugang, persistiertes Profil ohne Book/Delete | 1. Beide Änderungen anlegen. 2. „Speichern" betätigen. 3. Scope-Erweiterungs-Warnung bestätigen. | Die Critical-Bestätigung `Confirmation_McpPreApproved_*` erscheint, obwohl das persistierte Profil kein Book/Delete enthält — weil der resultierende Gesamtentwurf es enthält. | E2E-Test `McpAccessCard_PreApprovedConfirmation_IsTriggeredByPendingMatrixDraft` + Unit-Test `SaveAsync_PreApprovedCheck_UsesPendingMatrixDraft` |
| 6 | **Sonderfall „Von Vorlage anpassen" bleibt sofort wirksam** | Nutzer mit Standard-Level-Zugang und offenem Kartenfeld-Pending betätigt „Von Vorlage anpassen" | Nicht-individueller Zugang; Kartenfeld-Entwurf offen; kein Matrix-Entwurf möglich | 1. Button betätigen. | Sofortige Persistenz des Levelwechsels inkl. Kartenfeldübernahme wie bisher; Matrix wird anschließend editierbar; keinerlei Pending verbleibt. | Unit-Test `StartIndividualEdit_KeepsCardFieldCarryover_DiscardsGrantDraft` + Regression über bestehende Tests |
| 7 | **Nicht auffindbarer Zugang** | Direktaufruf der Route mit unbekannter ID | Kein `McpAccess` zur ID vorhanden | 1. Karte laden. | Bestehende `Err_NotFound`-Anzeige; kein Zugang wird erzeugt; keine Pending-Funktion aktiv. | Bestehender Unit-Testbestand (`Reset_WithoutAccess_DisabledAndNoThrow` u. a.) reicht aus |
| 8 | **Filter-Einschränkung für neue Matrix-Tupel ist erkennbar** | Nutzer hakt im individuellen Zugang ein zusätzliches Matrix-Tupel an | Persistierter Zugang mit mindestens einer bestehenden Scope-Zeile; neue Matrixauswahl noch ungespeichert | 1. Matrixzelle `Contacts/Read` anhaken. 2. Filterabschnitt betrachten. | Für das neue Tupel erscheinen noch keine Filtercheckboxen; gleichzeitig erklärt der sichtbare Hinweis `Mcp_Filters_NewScopesAfterSave`, dass Filter dafür erst nach dem Speichern gesetzt werden können. Filtercheckboxen bereits persistierter Zeilen bleiben bedienbar. | E2E-Test `McpAccessCard_MatrixAndFilterDrafts_SaveTogether_AndShowNewTupleFilterHint` + bUnit-Test in `McpRightsEditorTests` |

## Offene Punkte

Keine.
