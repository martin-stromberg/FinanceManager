# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

Zweiter Prüfdurchlauf. Die drei Lücken des ersten Durchlaufs (`plan-check.1.md`) sind geschlossen:

- Der Quick-Edit-Modus ist im Scope.
- E2E-Tests sind geplant, auch für Englisch und den Quick-Edit.
- Englisch hat einen konkreten Testnachweis.

Die Korrekturen wurden in der Codebasis nachgeprüft (siehe Hinweise, „Verifizierte Planannahmen“).

## Abgleich Akzeptanzkriterien

Die Akzeptanzkriterien stammen aus `requirement.md`: Erwartete Wirkung, Scope-Ausschlüsse, Tests und offene Fragen 1–4. AK9 ist aus der Scope-Korrektur abgeleitet. Der Anwender hat sie am 2026-12-05 bestätigt.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| AK1: Die Desktop-Spalte „Status“ der Eintragstabelle (Normalansicht) zeigt für alle vier Werte den lokalisierten Text statt des Enum-Namens. Deutsch: „Offen“, „Angekündigt“, „Kontiert“, „Bereits gebucht“. | Umsetzungsschritt 2: In `BuildRecords()` (Zeile 615) wird die Zelle auf `BuildStatusText(i.Status, L)` umgestellt. Der Ablauf „Aufbau der Desktop-Status-Zelle in der Normalansicht“ ist beschrieben. | Unit: `DesktopStatusCell_ShowsLocalizedText_ForEveryStatus` (`de-DE`, echter `PagesStringLocalizer`). E2E: `EntriesTable_StatusColumn_ShowsLocalizedStatusTexts("de-DE")` mit exakten Texten und Negativprüfung auf Enum-Namen. | Abgedeckt |
| AK2: In der englischen Oberfläche zeigt die Spalte „Open“, „Announced“, „Accounted“ und „Already booked“. | Gleiche Umsetzung wie AK1. Die Werte in `Pages.en.resx` (Zeile 1308–1318) sind verifiziert. | Unit: dieselbe Theory mit `en-US` gegen die echte `Pages.en.resx`. E2E: `EntriesTable_StatusColumn_ShowsLocalizedStatusTexts("en-US")` und `QuickEdit_StatusColumn_ShowsLocalizedStatusTexts("en-US")`. Akzeptanzszenario 2 nennt die Tests jetzt konkret. | Abgedeckt |
| AK3: Die gedämpfte Darstellung bei `AlreadyBooked` bleibt in beiden Desktop-Darstellungen erhalten. | `Muted: isMuted` bleibt (Schritt 2). In `QuickEditTable` bleibt die Zeilenklasse `muted-row` unverändert (Zeile 364–366). | Unit: `DesktopStatusCell_AlreadyBooked_StaysMuted`. E2E: Beide Theories prüfen `muted-row` an der Zeile „Bereits gebucht“ bzw. „Already booked“. Die Normalansicht prüft zusätzlich, dass die drei anderen Zeilen nicht gedämpft sind. | Abgedeckt |
| AK4: Die mobile Kartenansicht ist geprüft, und die Entscheidung ist umgesetzt: Die Statuszeile erscheint weiter nur bei `Open` und ist lokalisiert. Dazu gehören die offenen Fragen 1 und 2. | Scope-Ausschluss 1 mit Begründung (Issue #193, Commit `526a0216`), Status „bestätigt (2026-12-05)“. Es gibt keine Codeänderung. Die Dämpfung der mobilen Karte bleibt erhalten. | Unit: `MobileStatusRow_Open_ShowsLocalizedText`, `MobileStatusRow_NotShown_ForNonOpenStatus` (Theory über die drei Nicht-`Open`-Werte). | Abgedeckt |
| AK5: Ein Regressionstest prüft für alle vier Statuswerte, dass die Desktop-Zelle den lokalisierten Text statt des Enum-Namens enthält. Ort und Testklasse sind festgelegt (offene Frage 3). | Schritt 1: neue Testklasse `StatementDraftEntriesListStatusTextTests` in `FinanceManager.Tests/ViewModels/`. Die Abgrenzung zu `StatementDraftsViewModelTests` (553 Zeilen) ist begründet. | Desktop-Theory, Quick-Edit-Theory und Wächtertest `StatusTestData_CoversAllEnumMembers` (volle Enum-Abdeckung je Kultur). Die Kultur wird je Testfall gesetzt und zurückgesetzt. | Abgedeckt |
| AK6 (Nicht-Anforderung): Statuswerte, ihre Ermittlung, Persistenz und die Reihenfolge der Einträge bleiben unverändert. | Scope-Ausschluss 2. Er beschreibt den Rang in `LoadPageAsync` (Zeile 520) jetzt korrekt und ist bestätigt. Laut Seiteneffekten gibt es keine Sortierung nach Zelltext. In `GenericListPage.razor` gibt es tatsächlich keine Sortierlogik (nachgeprüft). | Keine Codeänderung an diesen Stellen. Regressionslauf der Unit-Suite (Schritt 5). | Abgedeckt |
| AK7 (Nicht-Anforderung): Postenart, andere Spalten, Ressourcenschlüssel, Eintragskarte, Export und MCP-Statuswerte bleiben unverändert. | Scope-Ausschluss 3 mit Begründung, bestätigt. Er grenzt die Quick-Edit-Statusspalte ausdrücklich als dieselbe Spalte ab. `Records` haben außer `GenericListPage` und `QuickEditTable` keine Konsumenten. Der Export ist deshalb nicht betroffen (nachgeprüft). | Bestehende Postenart-Tests bleiben unverändert. Unit-Suite und E2E-Regressionslauf `StatementDraftQuickEditValueTakeoverE2ETests` (Schritt 7). | Abgedeckt |
| AK8: Für alle vier Werte, auch `Accounted`, sind Ressourcen vorhanden (offene Frage 4). Fehlt eine Ressource, wird der Enum-Name ohne Fehler angezeigt. | Die Ressourcen sind in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` verifiziert (nachgeprüft: Zeile 1308–1318, alle vier Werte). Der Fallback kommt aus `EnumDisplayTexts.GetText`. | `DesktopStatusCell_And_QuickEditStatusText_FallBackToEnumName_WhenResourceMissing`. Die echten Ressourcen werden zusätzlich über `PagesStringLocalizer` in den Theories geprüft. | Abgedeckt |
| AK9: Die Spalte „Status“ bleibt lokalisiert, wenn der Anwender auf dem Desktop in den Quick-Edit-Modus wechselt. Normalansicht und Quick-Edit sind konsistent. | Designentscheidung „Quick-Edit-Statusspalte“. Neuer Accessor `GetStatusText(StatementDraftEntryItem)` (Schritt 3). `QuickEditTable.razor` (Zeile 485–487) nutzt `@vm.GetStatusText(item)` und die Klasse `qe-status` (Schritt 4). Die Programmabläufe beschreiben den Quick-Edit. Akzeptanzszenario 3 ist vorhanden. | Unit: `QuickEditStatusText_ShowsLocalizedText_ForEveryStatus` (`de-DE`, `en-US`). E2E: `QuickEdit_StatusColumn_ShowsLocalizedStatusTexts` (`de-DE`, `en-US`) über `#qe_row_{entryId} td.qe-status`. | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kontoauszug-Detailansicht auf dem Desktop öffnen und die Spalte „Status“ lesen, Deutsch, alle vier Werte (AK1, AK5, Szenario 1). Das ist der Reproduktionsweg aus Issue #641. | `EntriesTable_StatusColumn_ShowsLocalizedStatusTexts("de-DE", …)`: Setup über die Seeding-Methode mit API-Vorbedingungsprüfung, Aufruf von `/card/statement-drafts/{draftId}`, Prüfung der exakten Texte je Zeile, der Kopfzelle „Status“ und der Abwesenheit von Enum-Namen. | Abgedeckt |
| Dieselbe Ansicht in Englisch (AK2, Szenario 2) | Dieselbe Theory mit `en-US`. Die Browser-Sprache greift, weil der Seeder-Benutzer keine `PreferredLanguage` hat und der Login sie nicht setzt (`UserAuthService`, Zeile 294–295, nachgeprüft). | Abgedeckt |
| Gedämpfte Zeile „Bereits gebucht“ (AK3) | In beiden Theories enthalten (`muted-row`) | Abgedeckt |
| Quick-Edit aktivieren und die Spalte „Status“ lesen, Deutsch und Englisch (AK9, Szenario 3) | `QuickEdit_StatusColumn_ShowsLocalizedStatusTexts`: Aufruf über `?quickEdit=true`, Prüfung von `td.qe-status` je Eintrags-Id und `muted-row` | Abgedeckt |
| Mobile Karte: Statuszeile nur bei „Offen“ (AK4, Szenario 4) | Keiner | Nicht erforderlich. Der Produktivcode ändert sich nicht (`BuildMobileRows` bleibt). Der Scope-Ausschluss 1 ist bestätigt, und neue ViewModel-Tests sichern das Verhalten ab. Die Begründung steht im Plan. |
| Fehlende Ressource, Fallback (AK8, Szenario 5) | Keiner | Nicht erforderlich. Der Fall ist über die UI nicht auslösbar, weil alle Ressourcen vorhanden sind. Der ViewModel-Test deckt ihn ab. Die Begründung steht im Plan. |
| Leerer Entwurf (Szenario 6) | Keiner | Nicht erforderlich. Das Verhalten bleibt unverändert, und es entstehen keine Statuszellen. Die Begründung steht im Plan. |
| Reihenfolge der Einträge (AK6) | Keiner (eigene Assertion) | Nicht erforderlich. Die Sortierung ändert sich nicht, und sie hängt am Statuswert, nicht am Text. |
| Geometrische Assertions (Dialog, Overlay, Panel) | Keine | Nicht erforderlich. Kein Dialog, kein Overlay und kein Panel wird geändert. Die Begründung steht im Plan. |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

**Verifizierte Planannahmen (Codebasis, Stand `aebc9bcf`)**

- **Fundstellen stimmen:**
  - `StatementDraftEntriesListViewModel`: Statuszelle in Zeile 615 (`i.Status.ToString()`), `GetPostingTypeText` in Zeile 48–51, Feld `_localizer` in Zeile 21 und 58, `BuildStatusText` in Zeile 742–743 (`private static`).
  - `QuickEditTable.razor`: `qe-posting-type` in Zeile 481–483, Statuszelle in Zeile 485–487, `qe_row_@item.Id` und `muted-row` in Zeile 364–368.
  - `GenericCardPage.razor` schaltet in Zeile 113–116 um.
  - `GenericListPage` rendert `table.fm-table`, die Zellen 1:1 und `muted-row`. Die Statuszelle ist die letzte `td`.
- **Test-Infrastruktur ist vorhanden:**
  - `PagesStringLocalizer` ist `public` und liest die Ressourcen über `ResourceManager` für `CultureInfo.CurrentUICulture`.
  - Das Muster `WithCulture` steht in `LoginStatusTests`.
  - `InternalsVisibleTo("FinanceManager.Tests")` ist gesetzt.
  - `TestStringLocalizer<T>` ist `public`.
- **Der E2E-Seeding-Weg ist tragfähig:**
  - `ING_CSV_StatementFileParser` erbt von `TemplateStatementFileParser`. Dort setzt Zeile 725–726 `IsPreview` bei einem Buchungsdatum in der Zukunft. `StatementDraft.AddEntry(..., isAnnounced)` ergibt dann `Announced`.
  - Das Batch-Update mit `Status = Announced` ruft nur `ResetOpen()` auf. Das ist im Plan korrekt erkannt.
  - `SetEntryContactAsync` ruft `MarkAccounted` auf und lässt `RecipientName` unverändert. Der Lokator über den Empfängertext funktioniert also auch für die Zeile `Accounted`.
  - Der Parser liest Datum und Betrag mit fester Kultur `de-DE`. Die `en-US`-Session beeinflusst den Import also nicht.
  - Die Klassifizierung nach dem Upload läuft synchron (`FinishDraftAsync` ruft `ClassifyInternalAsync` auf). Die API-Vorbedingungsprüfung ist daher nicht anfällig für Wettlaufsituationen.
  - Mit den Standard-Importeinstellungen (`MonthlyOrFixed`, Schwelle 250) entsteht aus vier Umsätzen genau ein Entwurf.
- **Bestehende Tests sind nicht betroffen:** Kein Test im Unit-, Integrations- oder E2E-Projekt prüft „Bereits gebucht“, „Already booked“, „Kontiert“, „Angekündigt“, `qe-status` oder `List_Th_Status`. Für `QuickEditTable` gibt es keinen bUnit-Test. Die einzige Assertion auf den Text `AlreadyBooked` steht in `StatementDraftsViewModelTests`, Zeile 462 (mobil), und bleibt gültig.

**Redaktionelle und optionale Punkte (keine Lücken)**

1. **Veralteter Verweis:** Unter „Scope-Ausschlüsse“ steht noch: „Der Anwender soll die Korrektur zur Kenntnis nehmen und bestätigen (siehe Offene Punkte, Nr. 1)“. Der Abschnitt „Offene Punkte“ meldet die Bestätigung bereits („Keine. … am 2026-12-05 bestätigt“). Der Satz kann bei Gelegenheit angepasst werden.
2. **„Reset Dup“ im Quick-Edit:** In den Seiteneffekten steht: „Der Status ist dort nicht editierbar.“ Das ist ungenau. `QuickEditTable` hat für Zeilen mit `AlreadyBooked` die Schaltfläche „Reset Dup“ (`ResetDuplicateStatus`, Zeile 95–110 und 509–512). Sie setzt `item.Status` in der UI auf `Open` und rendert die Zeile neu.
   - Ergebnis: `GetStatusText(item)` liest den Status bei jedem Rendern. Die Zelle zeigt danach automatisch „Offen“ bzw. „Open“. Der Plan braucht dafür keine zusätzliche Umsetzung, und die Aussage „Die Änderung betrifft nur die Anzeige“ bleibt richtig.
   - Optional: Die Quick-Edit-E2E-Theory kann eine Assertion ergänzen. Nach Klick auf „Reset Dup“ zeigt die Zelle „Offen“ bzw. „Open“, und die Zeile verliert `muted-row`.
3. **Quick-Edit über das Ribbon:** Die E2E-Tests aktivieren den Quick-Edit nur über `?quickEdit=true`. Die Ribbon-Aktion `ToggleQuickEdit` ruft dieselbe Methode `BeginQuickEditAsync()` auf und führt zum selben Render-Pfad (`IsQuickEditActive` → `QuickEditTable`). Ein eigener E2E-Test ist dafür nicht nötig.
4. **Möglicher Folgeauftrag außerhalb von Issue #641:** An zwei Stellen erscheint der Status des Entwurfs selbst (`StatementDraftStatus`: `Draft`, `Committed`, `Expired`) noch als roher Enum-Name. Für diesen Enum gibt es keine Ressourcenschlüssel `EnumType_StatementDraftStatus_*`.
   - das Kopffeld „Status“ der Entwurfs-Detailansicht (`StatementDraftCardViewModel`, Zeile 244 und 460)
   - die Spalte „Status“ der Entwurfsübersicht (`StatementDraftsListViewModel`, Zeile 129)

   Beides ist ein anderer Enum und nicht Teil der Eintragstabelle. Die Anforderung schließt es aus (Verarbeitungseinheit ist die Eintragszeile, keine neuen Ressourcenschlüssel). Deshalb ist es keine Planlücke. Es kann als eigenes Issue erfasst werden.
5. **`EnumCoverageTests`:** Der Plan nennt sie nicht. Das ist unkritisch, weil sich keine Enum-Mitglieder ändern. Der Wächtertest `StatusTestData_CoversAllEnumMembers` erkennt künftige Werte ohne Testfall.
6. **E2E-Laufumgebung:** Die volle E2E-Suite hatte im Ausgangszustand keinen abgeschlossenen Lauf (`e2e-run1`). Der Plan sieht einen gezielten Lauf der neuen Klasse vor, dazu den Regressionslauf `StatementDraftQuickEditValueTakeoverE2ETests`. Ein nicht ausführbarer Lauf gilt laut Plan ausdrücklich nicht als bestanden. Das sollte im Testschritt so gehandhabt werden.
