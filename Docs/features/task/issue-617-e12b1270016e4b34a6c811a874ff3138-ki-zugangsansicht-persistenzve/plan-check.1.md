# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

Die requirement.md enthält keinen explizit nummerierten Akzeptanzkriterien-Katalog; als prüfpflichtige Kriterien wurden die fachlichen Muss-Anforderungen aus „Fachlicher Scope / Erwartete Wirkung" und „Implementierungsansatz" herangezogen.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Änderungen an allen vier Bereichen (Karte, Matrix, Filter, Grants) bleiben bis zum zentralen Speichern lokal | `McpRightsDraftState` + ViewModel als zentraler Eigentümer, Editor als Dumb Component (Designentscheidungen, Programmablauf „Bearbeiten eines Bereichs") | Unit-Tests `McpRightsDraftStateTests`, ViewModel-Aggregationstests, E2E Happy Path | Abgedeckt |
| Dirty-Badges kennzeichnen ungespeicherte Änderungen je Bereich | `DirtyBadge.razor` an vier Stellen inkl. generischer Karten-Badge über `BaseCardViewModel`/`GenericCardPage` | bUnit-Test `McpRightsEditorTests`, E2E Happy Path inkl. BoundingBox-Assertion der Badges | Abgedeckt |
| Ein einziges Ribbon-„Speichern" persistiert den Gesamtentwurf | Zentrale Orchestrierung in `SaveAsync` mit fester Schrittfolge über die vorhandenen Endpunkte | `SaveAsync_SavesAllDirtyAreas_InOrder`, E2E Happy Path mit Server-Verifikation | Abgedeckt |
| Ein einziges Ribbon-„Zurücksetzen" verwirft alle Entwürfe und stellt den zuletzt persistierten Stand wieder her | `ResetPendingAsync` leert Karten-Pending und `McpRightsDraftState` ohne API-Aufrufe | `Reset_DiscardsAllAreaDrafts_WithoutApiCalls`, E2E-Reset-Szenario, Anpassung `McpAccessCard_Reset_KeepsScopes` | Abgedeckt |
| Enabled-Zustand von „Speichern"/„Zurücksetzen" bildet den Gesamt-Pending-Stand ab | `public new HasPendingChanges`-Aggregat, Ribbon-Umstellung in `GetRibbonRegisterDefinition` | Unit-Test `Ribbon_SaveAndReset_DisabledUnlessPending`; im E2E-Szenario 1 als Schritt beschrieben, aber in der E2E-Testtabelle nicht explizit als Assertion verankert | Abgedeckt (mit Hinweis) |
| Sicherheitsbestätigungen erscheinen zentral beim Speichern | Bestätigungsphase vor erstem API-Aufruf in fester Reihenfolge, Abbruch bei jeder Ablehnung | `SaveAsync_Confirmations_InFixedOrder`, `SaveAsync_ConfirmationCancelled_PersistsNothing`, E2E-Dialog-Test inkl. Abbruch und BoundingBox | Abgedeckt |
| `PreApproved`-Prüfung berücksichtigt pending geänderte Scope-Profile | `ResultingProfileGrantsBookOrDelete` wird auf Entwurfsbasis erweitert | **Nur** Unit-Test `SaveAsync_PreApprovedCheck_UsesPendingMatrixDraft` — kein E2E, obwohl über Nutzeraktionen (ApprovalMode pending + Matrixzelle anhaken + Speichern) vollständig UI-erreichbar | Lücke |
| Filtertransport: bei dirty Matrix reisen Filter im Scope-Request mit; sonst separate Filter-API | Designentscheidung „Filtertransport beim Speichern" + `BuildScopeRows` mit CSV-Merge | `SaveAsync_MatrixDirty_TransportsFiltersInScopeRows_NoSetFiltersCall`, `BuildScopeRows_MergesFilterDraftsIntoCsvs`, E2E-Szenario „Filterbearbeitung bei offener Matrix" | Abgedeckt |
| Teilerfolg-Semantik: verbleibende Entwürfe dirty, transparente Fehlermeldung, Wiederholung idempotent | Ausführliche Teilerfolg-Spezifikation in `SaveAsync` Schritt 6 inkl. lokalisierter Meldung | Unit-Tests vorhanden; die **sichtbare Teilerfolg-Fehlermeldung** ist nur über die manuelle reale Abnahme abgedeckt — kein E2E-Szenario, obwohl der Fehlerfall über reine UI-Aktionen deterministisch auslösbar ist (s. u.) | Lücke |
| `StartIndividualEditAsync` bleibt sofort persistierender Sonderfall mit Kartenfeld-Übernahme | Unverändertes Verhalten, Entwürfe der Unterbereiche werden verworfen | `StartIndividualEdit_KeepsCardFieldCarryover_DiscardsGrantDraft` | Abgedeckt |
| Sektions-Speichern/Zurücksetzen-Schaltflächen entfallen | Entfernung in `McpRightsEditor.razor` | bUnit-Test + eigener E2E-Testfall | Abgedeckt |
| Kein Leave-Guard / Scope-Ausschlüsse | Alle sieben Ausschlüsse mit Begründung und Status `bestätigt` dokumentiert | — | Abgedeckt |
| Umgang mit fehlendem `McpAccess` (kein Creation-Modus, `Err_NotFound` bleibt) | In Scope-Klärung festgelegt, unverändertes Verhalten | Bestehende Abdeckung reicht aus, da keine Verhaltensänderung | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **E2E-Test für die sichtbare Teilerfolg-Fehlermeldung fehlt** (Akzeptanzszenario 4): Die Teilerfolg-Darstellung ist ein sichtbarer Fehlerfall, der über reine UI-Aktionen deterministisch auslösbar ist — z. B. persistiert individueller Zugang, Matrix dirty machen und gleichzeitig das Kartenfeld `Level` pending auf eine Standardstufe stellen: Schritt 1 (`Mcp_UpdateAccessAsync`) erfolgt, Schritt 2 (`Mcp_SetScopesAsync`) scheitert serverseitig zwingend an der Individuell-Level-Prüfung. Damit greift die im Plan angeführte Begründungslücke nicht: Die Bedingung „sofern über die UI auslösbar" ist erfüllt, ein reiner Unit-Test plus manuelle Sichtprüfung reicht nach Prüfmaßstab nicht aus. Zu verifizieren wären: Teilerfolg-Meldung benennt Bereich, verbleibende Badges/Entwürfe, erneutes Speichern oder Zurücksetzen.
- [ ] **E2E-Test für die PreApproved-Bestätigung auf Basis des Matrix-Entwurfs fehlt** (Akzeptanzszenario 5): Das Kriterium ist vollständig über Nutzeraktionen erreichbar (ApprovalMode pending auf `PreApproved` + Book/Delete-Matrixzelle anhaken + Speichern → Critical-Dialog erscheint, obwohl das persistierte Profil kein Book/Delete enthält). Der vorhandene E2E-Dialog-Test deckt nur die Scope-Erweiterungs-Warnung ab; die entwurfsbasierte Auslösung der PreApproved-Prüfung ist eine eigenständige, zentrale neue Fachlogik und nur per Unit-Test nachgewiesen.
- [ ] **Testdaten, Fixtures und Hilfsmethoden sind nicht genannt**: Die E2E-Szenarien setzen einen persistierten Zugang mit `Level = Individuell`, `ApprovalMode = Granular` und mindestens einer persistierten Scope-Zeile mit `Id != Guid.Empty` voraus. Der Plan benennt weder vorhandene Seed-/Fixture-Hilfsmethoden (z. B. aus `McpAccessCard_Reset_KeepsScopes`) noch deren nötige Erweiterung. Ebenso fehlt die Angabe, welche Filterwerte/Kategorien aus `McpAccessOptionsDto` im Seed verfügbar sein müssen, damit Filter-Toggles im E2E überhaupt anwählbar sind.
- [ ] **Kartentypübergreifende Badge-Verifikation nicht im Testplan verankert**: Im Abschnitt „Seiteneffekte und Risiken" fordert der Plan selbst, das neue generische Karten-Badge in den kartentypübergreifenden Reset-E2E-Tests (`ContactCard_*`, `SavingsPlanCard_*`) mitzuverifizieren; im Testabschnitt fehlt jedoch jede entsprechende Testanpassung oder Testzeile.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Happy Path: alle vier Bereiche ändern, Badges, ein zentrales Speichern, Server-Verifikation | `McpAccessCardPendingPlaywrightTests` (neu) | Abgedeckt |
| Zentrales Zurücksetzen über alle Bereiche | `McpAccessCardPendingPlaywrightTests` + Anpassung `McpAccessCard_Reset_KeepsScopes` | Abgedeckt |
| Entfall der Sektions-Speichern/Zurücksetzen-Buttons | `McpAccessCardPendingPlaywrightTests` | Abgedeckt |
| Bestätigungsdialog bei Scope-Erweiterung inkl. Abbruch und geometrischer Assertion | `McpAccessCardPendingPlaywrightTests` | Abgedeckt |
| Filterbearbeitung bei offener Matrix, gemeinsames Speichern | `McpAccessCardPendingPlaywrightTests` | Abgedeckt |
| Geometrische Assertion der Dirty-Badges | `McpAccessCardPendingPlaywrightTests` | Abgedeckt |
| Sichtbare Teilerfolg-Fehlermeldung und Wiederholungsweg | — (nur Unit-Tests + manuelle Sichtprüfung) | Lücke |
| PreApproved-Critical ausgelöst durch pending Matrixentwurf | — (nur Unit-Test) | Lücke |
| Enabled-Zustände von Save/Reset im Browser (Teil von Szenario 1, aber nicht als eigene Assertion im E2E-Test genannt) | implizit im Happy Path | Hinweis (s. u.) |

## Fehlende oder unvollständige Planbestandteile

- [ ] **Teilerfolg-Granularität innerhalb des Filter-Schritts unspezifiziert**: Schlägt `Mcp_SetFiltersAsync` bei mehreren dirty Scope-Zeilen in einer späteren Zeile fehl, ist nicht festgelegt, ob die bereits erfolgreich gespeicherten Filter-Zeilen desselben Schritts als persistiert gelten (Entwurf verworfen) oder ob der gesamte Filterbereich dirty bleibt. Die bereichsweise Teilerfolg-Regel („bereits erfolgreich persistierte Bereiche gelten als persistiert") ist hier zeilenweise zu präzisieren.
- [ ] **Sichtbarmachung der Filter-Einschränkung für neue Matrix-Tupel nicht konkretisiert**: Das Requirement verlangt für den Fall „Filter für noch nicht persistierte Scope-Zeilen nicht bearbeitbar" ausdrücklich, dass diese Einschränkung sichtbar zu machen ist. Der Plan entscheidet „nein" und begründet mit dem bisherigen Ist-Verhalten (kein Filterbereich für neue Tupel), legt aber nicht fest, ob/wie dem Anwender erkennbar wird, warum für ein frisch angehaktes Tupel kein Filterbereich erscheint (z. B. Hinweistext). Das bloße Nichtvorhandensein des Bereichs ist keine aktive Sichtbarmachung; mindestens eine explizite Entscheidung mit Begründung, dass Nichtanzeige als ausreichende Sichtbarmachung gilt, fehlt.

## Hinweise

- Die Enabled-Assertions von Ribbon-„Speichern"/„Zurücksetzen" sollten im E2E-Happy-Path explizit als Assertions benannt werden (vor Änderung disabled, nach erster Änderung enabled, nach Speichern wieder disabled), da sie ein eigenständiges Requirement-Kriterium sind.
- Bei der Umsetzung ist zu prüfen, ob die Entfernung der öffentlichen Sofort-Speichermethoden (`SaveScopesAsync` etc.) am Provider-Interface des Editors weitere Aufrufer (z. B. `McpAccessExtrasPanel` oder bestehende Tests) betrifft; die inventory nennt keine weiteren, ein kurzer Grep im Implementierungsschritt genügt.
- Die übrigen Planbestandteile (Scope-Klärung vollständig, Ausschlüsse mit Status, fester Bestätigungsreihenfolge, sequenzielle Orchestrierung mit idempotenten Ersatz-Endpunkten, Prüfpunkt synthetische Scope-IDs als Schritt 9, resx in de/en/neutral, keine Migration/Backup-Änderung, `EnumCoverageTests` nicht betroffen) sind vollständig und konsistent mit Anforderung und Bestandsaufnahme.
