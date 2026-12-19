# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Die fachliche und technische Umsetzung des Plans ist im aktuellen Arbeitsstand vollständig erkennbar und durch zahlreiche gezielte Tests abgesichert. Einzige verbliebene Planaufgabe ist **#74 (Abschlussverifikation)**: Die geforderten vollständigen regulären Test-, Integrations- und E2E-Gesamtläufe nach dem letzten Implementierungsstand wurden nicht ausgeführt und sind nicht in `test-results.md` dokumentiert. Die vorhandenen Gesamtnachweise beziehen sich auf einen älteren Stand vor der Nachschärfung bzw. vor den letzten reviewbedingten Zusatzbehebungen.

## Umgesetzte Planelemente

| Plan-/Aufgabenbereich | Review-Befund | Fundstellen / Nachweise |
|---|---|---|
| Zentrale Storno-Bestätigung und Vertragsdetails (#1-#7, #13) | Umgesetzt. `ReverseAsync` bricht bei fehlender Buchung ab, ruft die zentrale Bestätigung erst danach und vor dem Ladezustand/API-Aufruf auf, verwendet Resource-Keys, `ContextId` und Warning-Severity und sperrt überlappende Ausführungen. Die Ribbon-Aktion ist während Laden/Storno deaktiviert und erklärt den Zustand per Tooltip. | `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs:159-172`, `:220-258`; `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs` |
| Abbruch-, Deaktiviert- und Serverfehlerpfade (#2, #5, #14, #21, #23-#25) | Umgesetzt. Abbruch löst keinen API-Aufruf, Reload oder Navigation aus; `ShowConfirmations == false` führt direkt aus; eine serverseitige Ablehnung nach Bestätigung bleibt fehlerhaft ohne Teilstornierung. | `PostingsCardViewModelReversalTests.cs`; `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs` |
| Projektregel für irreversible/hochwirksame UI-Aktionen (#15) | Umgesetzt. Die zentrale `IConfirmationService.ConfirmAsync`-Regel steht in `AGENT.md`; im Produktivcode wurde kein natives Browser-`confirm()` eingeführt. | `AGENT.md`, Abschnitt „Weitere projektspezifische Regeln" |
| bUnit-/E2E-Dialognachweis inklusive Geometrie (#16-#22) | Umgesetzt. Der Warning-Dialog ist komponenten- und browserseitig belegt; der Happy Path enthält Dialogtext-, Geometrie-, Bestätigungs- und Screenshot-Assertions. | `FinanceManager.Tests/Components/ConfirmDialogTests.cs:88`; `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs` |
| Ressourcen und nachgeschärfter jargonfreier Dialogtext (#8-#12, #30-#33, #43, #53-#55, #60) | Umgesetzt. Deutsche, englische und neutrale Ressourcen enthalten die Schlüssel und den finalen Text; der neutrale deutsche Text ist identisch zum deutschen Text und der genannte Schaltflächenname entspricht `Ribbon_OpenStatementDraft`. Die de/en-Inhalte sind durch separate Kulturtests gepinnt; die neutrale Datei wurde in diesem Review zusätzlich direkt per XML-Vergleich geprüft (Schlüssel vorhanden, Wert identisch zum deutschen Text, 1511/1511 eindeutige Keys je Datei). | `FinanceManager.Web/Resources/Pages.de.resx:3079`, `Pages.en.resx:3079`, `Pages.resx:3079`; `FinanceManager.Tests/ViewModels/PostingReversalConfirmationResourceTests.cs:43-111` |
| `ReversalStatementDraftId` und Navigations-Payload `{reversalId}?statementDraft={draftId}` (#34-#35, #38-#39) | Umgesetzt. Der vollständige Payload ist testgepinnt; bei fehlender Reversal-ID wird nicht navigiert. Die reviewbedingt entfernte doppelte Einzelprüfung ist durch den stärkeren vollständigen Payload-Test ersetzt. | `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs:251`; `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs:358`, `:404` |
| Linked-Aktion `OpenStatementDraft` inklusive Gruppenreihenfolge (#33, #36, #40-#41) | Umgesetzt inklusive späterer Hidden-Nachschärfung: Ohne validen Draft-Bezug ist die Aktion ausgeblendet; mit Draft-Bezug ist sie sichtbar/aktiviert und ruft eine app-relative Postings-URL auf. Die Gruppenreihenfolge bleibt Navigation → Actions → Linked, `MobileShortcut` nur bei `Back`. | `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs:152`; `FinanceManager.Tests/ViewModels/PostingsCardViewModelLinkedTests.cs:345`; `PostingsCardViewModelReversalTests.cs` |
| Query-Parameter-Verarbeitung inkl. `Guid.Empty`-Ablehnung (#37, #42, #56, #58-#59) | Umgesetzt. Nur parsebare, nicht-leere GUIDs werden vor der Initialisierung in das ViewModel übernommen; fehlende, malformed und Empty-GUID-Werte führen zu `ReversalStatementDraftId == null` bzw. Hidden-Zustand. Die beiden früher separat benannten Negativfälle sind reviewkonform als Theory konsolidiert. | `FinanceManager.Web/Components/Pages/CardPage.razor:104`, `:454-461`; `FinanceManager.Tests/Components/CardPageBackNavigationTests.cs:258` |
| Generisches Hidden-Verhalten des Ribbons (#57) | Umgesetzt und vorher verifiziert. Hidden-Aktionen werden generisch übersprungen; vollständig leere Gruppen werden entfernt, sodass kein leerer Gruppenrahmen entsteht. | `FinanceManager.Web/Components/Shared/Ribbon.razor:193-195`, `:217-218` |
| Zentrale wiederverwendbare E2E-Stabilitätswarte (#44-#46) | Umgesetzt. `ListPageGateway` und `PostingReversalPlaywrightTests` verwenden die zentrale Implementierung; lokale JS-Duplikate sind entfernt. Die gezielte listenbasierte E2E-Klasse bleibt grün. | `FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs:134`; `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs:236`; `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs:636-645`; `ListTableLayoutPlaywrightTests` 5/5 im Review-Lauf |
| Navigationssichere Baseline-/Departure-Semantik (#61, #63, #66, #69-#73) | Umgesetzt. Die Warte erkennt detachte Baselines, Elementersatz und In-place-`innerHTML`-Änderungen; Quiet-Zeit läuft erst nach Verlassen des Baseline-Zustands. Baselines werden vor Bestätigungs-, Direkt- und Link-Klicks erfasst. Der früher kombinierte Positivtest ist reviewkonform in Replacement- und In-place-Fall aufgeteilt. | `FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs:93-184`; Baseline-Aufrufe `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs:167`, `:354`, `:535`; Regressionstests `FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs:79`, `:99` |
| Injektionssichere JS-Erzeugung (#62, #65, #67-#68, #71) | Umgesetzt. Selektor/State-Key werden als Argumente sicher nach JavaScript übergeben; kontrollierte Tests mit Apostroph-Selektor und nicht-identifier-tauglichem State-Key sind grün. Fehlende Baseline-Elemente erzeugen einen harten `XunitException` mit Selektor und URL. | `FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs:93-132`, `:134-184`; `FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs` |
| E2E-Fachnachweis inkl. Kontoauszug-Ziel und Direktaufruf (#47-#49, #63-#64, #72-#73) | Umgesetzt. Der Happy Path prüft Dialog, Query-Parameter und sichtbare/aktivierte Linked-Aktion; der Link-Test navigiert zur erzeugten Kontoauszug-Karte und enthält die zielspezifische `ETF Kauf`-Assertion; Direktaufruf ohne Parameter bleibt fehlerfrei und blendet den Link aus. | `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`; `ETF Kauf`-Assertion u. a. Zeilen 191/196; gezielter Review-Lauf 6/6 |
| Abnahme-Screenshots (#20, #26, #50, #64) | Umgesetzt und im Review frisch erzeugt sowie sichtgeprüft. Die drei im Plan geforderten Bilder zeigen Dialog mit neuem Text, bestätigte Storno-Karte mit sichtbarem Kontoauszug-Link und Kontoauszug-Ansicht; das Abbruchbild existiert ebenfalls. | `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/posting-reversal-confirmation-dialog.png`, `posting-reversal-confirmed-card.png`, `posting-reversal-statement-draft.png` (Zeitstempel 2026-12-19 05:05) |
| Bewusste Scope-Ausschlüsse und Nichtziele | Umgesetzt bzw. eingehalten. Keine serverseitige Confirm-Pflicht, keine Änderung der Storno-Fachlogik, keine serverseitige Umkehrauflösung/dauerhafte Draft-Referenz, keine projektweite E2E-Helfer-Migration, keine Migrationen/Pakete/Konfigurationsänderungen. Der transiente Link ist anwenderbestätigt ausgeschlossen. | `plan.md:20-31`, `requirement.md:25-30`; Git-Diff ohne Migrations-/Manifeständerungen |
| Zwischenverifikationen (#26-#29, #51-#52) | Historisch erledigt, aber nicht abschließend für den finalen Stand. `test-results.md` und TRX-Artefakte belegen frühere vollständige Läufe; sie enthalten die finale Infrastrukturklasse und die letzten reviewbedingten Behebungen nicht. Deshalb ersetzen sie #74 nicht. | `test-results.md`; `TestResults/rt-unit/test-results-regular-tests.trx` (02:03), `TestResults/rt-it/test-results-regular-integration.trx` (02:10), `TestResults/rt-e2e/test-results-e2e-tests.trx` (02:37) |

## Offene Aufgaben

| Aufgabe | Status | Begründung / verbleibende Arbeit |
|---|---|---|
| 74 — Gezielte Läufe, Screenshot-Sichtprüfung sowie reguläre Tests, Integrationstests und E2E-Gesamtsuite ausführen und in `test-results.md` dokumentieren | **Offen** | Die gezielten Teile sind weitgehend erbracht (siehe Review-Nachweise unten), die Screenshots wurden erneuert und sichtgeprüft. Es fehlen aber die nach dem letzten Implementierungsstand vollständig ausgeführten regulären Tests, Integrationstests und die vollständige E2E-Suite sowie deren Eintrag in `test-results.md`. `test-results.md` beschreibt noch den älteren Stand (u. a. 314/314 E2E ohne die neue `BlazorServerSyncPlaywrightTests`-Klasse); das jüngste vollständige E2E-TRX ist vom 2026-12-19 02:37, enthält 314 Ergebnisse und weder `BlazorServerSyncPlaywrightTests` noch `LinkIsHidden`. |

### Konkret fehlende Abschlussnachweise für #74

1. Vollständiger regulärer Testlauf mit dem bestehenden CI-artigen Kommando nach dem letzten Produktiv-/Teststand.
2. Vollständiger Integrationstestlauf nach demselben Stand.
3. Vollständiger E2E-Lauf nach demselben Stand. Die Suite muss jetzt auch die sechs Infrastrukturtests der neuen `BlazorServerSyncPlaywrightTests`-Klasse enthalten; die alte 314/314-Dokumentation ist daher nicht mehr der aktuelle Gesamtstand.
4. Aktualisierung von `test-results.md` mit Kommandos, Ergebnissen, Artefaktpfaden und ggf. Flake-/Re-Run-Dokumentation.

## Unabhängige Review-Verifikation in diesem Durchlauf

Zur Beurteilung, ob #74 zumindest fachlich weitgehend vorbereitet ist, wurden gezielte Läufe unabhängig wiederholt. Sie ersetzen die geforderten Gesamtläufe nicht, belegen aber den aktuellen Zielzustand:

- Betroffene reguläre/bUnit-Tests (`PostingsCardViewModelReversalTests`, `PostingsCardViewModelLinkedTests`, `PostingReversalConfirmationResourceTests`, `ConfirmDialogTests`, `CardPageBackNavigationTests`): **58/58 bestanden**; der Lauf wurde nach dem letzten Produktivstand erneut mit Build ausgeführt.
- `BlazorServerSyncPlaywrightTests`: **6/6 bestanden**.
- `PostingReversalPlaywrightTests`: **6/6 bestanden** (ca. 28 s).
- `ListTableLayoutPlaywrightTests` als listenbasierte `ListPageGateway`-Klasse: **5/5 bestanden** (ca. 20,5 s).
- Die drei Abnahme-Screenshots wurden dabei neu erzeugt (Dateizeitstempel 2026-12-19 05:05) und vom Review sichtgeprüft.

Damit ist der gezielte Teil von #74 fachlich stark abgesichert; #74 kann aber erst nach den vollständigen Gesamtläufen und deren Dokumentation geschlossen werden.

## Bewertung der reviewbedingten Zusatzbehebungen

### Erste Nachschärfung nach `review-code.6`/`review-usability.6`

Diese Behebungen sind prozessual sauber nachvollziehbar:

1. Befunde aus den Reviews wurden vom Anwender bestätigt bzw. korrigiert.
2. `requirement.md` und `plan.md` wurden angepasst; der aktualisierte Plan wurde in Commit `9f399b5d` festgehalten.
3. Daraus entstanden die expliziten Aufgaben #53-#74.
4. Implementierung, Tests und `review.7.md` beziehen sich auf diese Aufgaben.

### Zweite, kleinere Behebungswelle nach `review-code.7`/`review-usability.7`

Die technische Zuordnung ist klar, die Prozesskette ist jedoch nur **teilweise abgeschlossen**:

- **Kombinierte Departure-Tests aufgeteilt:** Der frühere Mehrfachfall ist nun in `WaitForStableElementAsync_AfterReplacementDeparture_CompletesAfterQuietInterval` und `..._AfterInPlaceDeparture_CompletesAfterQuietInterval` getrennt. Das ist eine fachlich korrekte Behebung des Testqualitätsbefunds und geht nicht verloren, weil beide Fälle weiterhin vorhanden und grün sind.
- **Ressourcentests strukturiert:** Existenz- und Hinweistests sind nun als Theory bzw. separate de/en-Tests vorhanden (`ReversePostingConfirmationResources_Exist`, `ReversePostingConfirmationResources_ContainStatementDraftHint_De`, `ReversePostingConfirmationResources_ContainStatementDraftHint_En`). Die fachliche Abdeckung ist erhalten bzw. präziser.
- **Doppelter Payload-Test entfernt:** Der entfernte Test `ReverseAsync_ConfirmedConfirmation_NavigatesWithStatementDraftQueryParam` ist nicht als Coverage-Lücke zu werten, weil `ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates` denselben Payload zusätzlich zum API-Aufruf vollständig prüft.
- **Inerte Reverse-Aktion entschärft:** Zusätzlich zu den ursprünglich geplanten Dialogpunkten ist die Reverse-Aktion jetzt während Ladens bzw. laufendem Storno deaktiviert und erhält erklärende Tooltip-Ressourcen (`Ribbon_Reverse_Tooltip_Loading`, `Ribbon_Reverse_Tooltip_InProgress` in allen drei resx-Dateien). Das ist direkt dem Usability-Befund zuzuordnen und durch `GetRibbonRegisters_ReverseAction_DisabledWithLoadingTooltip_WhenPostingNotLoaded` sowie `..._DisabledWithInProgressTooltip_WhileReversalRuns` abgesichert.
- **Transienter Kontoauszug-Link:** Der wiederkehrende Usability-Hinweis ist keine neue Scope-Lücke. `requirement.md:29` dokumentiert den anwenderbestätigten Scope-Ausschluss, und die Hidden-Umsetzung folgt genau dieser Entscheidung. Formal bleibt aber `review-usability.7.md` ein Befund-Artefakt; erst eine neue Usability-Review oder eine ausdrückliche Abschlussentscheidung im Prozess würde diesen Punkt endgültig als erledigt/archiviert darstellen.

**Prozessuales Restrisiko:** Diese zweite Behebungswelle war bis zu diesem Plan-Review in der Aufgabenliste nur über veraltete Testnamen erkennbar und noch nicht durch `test-results.md` abgesichert. Die Aufgabenliste wurde im Rahmen dieses Reviews auf die tatsächlich vorhandenen Testmethoden aktualisiert; die fachliche Implementierung selbst wurde nicht verändert. Für eine vollständig saubere Prozesskette fehlen weiterhin die Abschlussverifikation aus #74 und anschließend eine neue Review-Runde, die die alten Befund-Artefakte sauber ablöst.

## Hinweise

- `review.7.md` blieb unverändert erhalten; dieses Dokument ist die aktuelle Plan-Review-Datei `review.md`.
- Die in der Aufgabenliste genannten ursprünglichen Testnamen wurden nicht als eigenständige offene Aufgaben gewertet, wenn ihre fachliche Abdeckung durch umbenannte, aufgeteilte oder stärkere Tests erhalten blieb. Die Zuordnung wurde in der aktualisierten Aufgabenliste explizit gemacht.
- Die neutralen Ressourcen werden nicht durch einen kulturneutralen automatisierten Test direkt gepinnt. Das ist keine offene Planlücke, weil der Plan hier Key-Gleichstand und analoge Pflege verlangt und dieser Review die XML-Dateien direkt verglichen hat; eine künftige Testverstärkung wäre dennoch sinnvoll, ist aber nicht Teil der offenen Aufgabe #74.
- Es wurden keine Produktiv-, Test- oder Ressourcendateien geändert. Geändert wurden ausschließlich `review.md` und die Testnachweise/Aufgaben-Dokumentation in der Tasks-Datei.
