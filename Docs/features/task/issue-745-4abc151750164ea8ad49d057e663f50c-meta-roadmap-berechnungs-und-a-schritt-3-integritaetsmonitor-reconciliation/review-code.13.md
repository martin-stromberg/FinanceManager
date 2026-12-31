# Code-Review der R4-Nachprüfung (fokussierte Gegenprüfung der Drosselungsiteration)

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Drosselungsiteration:
zentrale kooperative Drosselung (`AccountIntegrityScanPacing`), CPU-Vorverlagerung aus dem
Writer-Slot (`CompareAggregates`/`CaptureAnalysis` vor der Schreibtransaktion), Beseitigung der
doppelten Split-Aggregatladung auf der Kontokarte sowie die Harness-Fenster-Erweiterung auf
240 s. Dieses Review ersetzt die vorherige Kopie dieser Datei (archiviert als `review-code.12.md`);
die früheren Durchgänge bleiben als `review-code.1.md` bis `review-code.12.md` archiviert. Das
letzte vollständige Review war bis auf den dort benannten kleinen Testabsicherungsbefund grün —
geprüft wurden ausschließlich die seitdem erfolgten Änderungen. Produkt- und Testcode wurden
nicht geändert; kein Commit, kein Push, kein Branchwechsel. Dies ist kein Gatter und keine
Gesamtabnahme.

## Status

**Status:** Keine Befunde

Die Drosselung ist korrekt platziert (niemals innerhalb einer Schreibtransaktion), vollständig
cancellabel und in ihrer Laufzeitwirkung beschränkt; die Guard-Semantik der optimistischen
Korrektur/Capture ist durch die CPU-Vorverlagerung unverändert; die UI-Doppelladung ist ohne
neue Staleness-/Race-Fehler beseitigt; die Harness-Erweiterung ist keine Aufweichung.

**Abnahme-Empfehlung: Die formale Abnahme R5 kann starten — insbesondere Task 178 mit frischer
Baseline.** Die Implementierungsnachweise (finaler Lauf grün: accountCard reconciliationActive
med/p95 336/386 ms, Ratio 1,16×, Schreibprobe Max 75,3 ms bei n=12603, Buchungsinvarianz PASS,
Capture 40/40) sind durch diese Nachprüfung in ihrer codeseitigen Grundlage bestätigt. Keine
offenen Punkte aus diesem Review.

## Prüfbereich 1: Korrektheit der Drosselung (kein Befund)

`FinanceManager.Infrastructure/Accounts/AccountIntegrityScanPacing.cs` (neu, 60 Zeilen) und alle
Aufrufstellen wurden geprüft:

- **Inter-Account-Pausen niemals in einer Transaktion:** Die drei Aufrufstellen von
  `PauseBetweenAccountsAfterWorkAsync` stehen jeweils auf Schleifenebene vor Beginn jeder
  Kontoeinheit — Korrekturschleife (`AccountReconciliationService.cs:168`), Verifikation
  (`AccountReconciliationService.cs:606`), Capture-Runden
  (`AccountReconciliationBaselineService.cs:222`). Zum Prüfzeitpunkt ist keine Transaktion offen;
  die Kontoeinheit (Scan bzw. Scan+Schreiben) beginnt erst danach. Der Capture-Pfad drosselt
  zusätzlich nur im Factory-Modus (`_sharedContext == null`, Zeile 215): Der Shared-Context-Pfad
  kann in die offene Schreibtransaktion eines Rebuild/Restore-Aufrufers einlaufen und bleibt
  deshalb bewusst ungedrosselt — die Begründung im Kommentar (Zeilen 217-221) ist korrekt und
  vollständig.
- **In-Stream-Pausen nur in deferred-read-only-Scans:** `SqliteAccountRawReader.ReadPostingsAsync`
  (Zeilen 207-237) nimmt die optionalen Pacing-Parameter; alle drei gedrosselten Aufrufstellen
  (Korrekturscan `AccountReconciliationService.cs:386`, Verifikationsscan Zeile 624,
  Capture-Scan `AccountReconciliationBaselineService.cs:437`) laufen in explizit deferred
  eröffneten Lesetransaktionen, die den Writer-Slot nie nehmen. Der einzige Scan innerhalb einer
  Schreibtransaktion — die Shared-Transaction-Capture
  (`AccountReconciliationBaselineService.cs:525`) — ruft ohne Pacing-Parameter auf (Default 0 =
  ungedrosselt). Die Einschränkung ist zudem im Parameter-XML-Kommentar (Zeilen 199-203)
  verbindlich dokumentiert.
- **Cancellation durchgehend:** `Task.Delay` mit `ct` in der In-Stream-Pause (Zeile 221), in
  `PauseBetweenAccountsAsync` (Pacing Zeile 38), in den Konflikt-Backoffs (25-ms-Staffel) und
  den Capture-Rundenverzögerungen; zusätzlich `ct.ThrowIfCancellationRequested()` pro Konto und
  pro Pass. Abbruch verlässt die Schleifen prompt; der Run bleibt dann offen und fortsetzbar.
- **Keine unbegrenzte Pausen-Dominanz bei vielen kleinen Konten:** Die adaptive Entscheidung
  (`InterAccountWorkThreshold` = 500 ms akkumulierte Arbeit seit der letzten Pause) fügt die
  300-ms-Pause nur ein, nachdem substanzielle Arbeit angefallen ist. Der worst-case Overhead ist
  damit auf rund 300 ms je 500 ms Arbeit (≈ +60 % Wandzeit der Scanphasen) beschränkt, und reine
  Kleinkonto-Installationen unter der Schwelle zahlen keine Pause. Nicht unbegrenzt, für sehr
  viele Konten vertretbar — die Entscheidung ändert zudem nie, *was* gescannt wird.
- **Nebenbedingung (kein Befund, Design-Tradeoff):** Die In-Stream-Pausen strecken die offene
  Lesesnapshots-Dauer (bei 1M Postings ≈ 40 s reine Pausenzeit pro Scan). Ein offener WAL-Leser
  begrenzt währenddessen den Checkpoint-Fortschritt; das ist dem konsistenten Scan inhärent und
  durch die regelmäßig schließenden Inter-Account-Fenster bewusst austariert — im Klassenkommentar
  von `AccountIntegrityScanPacing` (Zeilen 5-11) und im Service-Kommentar
  (`AccountReconciliationService.cs:35-49`) dokumentiert.

## Prüfbereich 2: CPU-Vorberechnung vor der Schreibtransaktion (kein Befund)

- **Korrektur:** `CompareAggregates` steht in `TryApplyCorrectionAsync`
  (`AccountReconciliationService.cs:466`) vor `BeginTransactionAsync` (Zeile 469) und arbeitet
  auf dem immutable `AccountScan`-Snapshot. Der Guard (Re-Read der Kontorow, Ordinalvergleich
  des Saldo-Rohtexts, Zeilen 476-486) liegt unverändert innerhalb der Schreibtransaktion.
- **Guard-Semantik unverändert:** Die zeitliche Verschiebung der Analyse erzeugt keine neue
  Staleness-Lücke. Scan (deferred read tx) und Schreiben (write tx) waren auch vorher zwei
  getrennte Transaktionen — die Lücke Scan→Commit existierte bereits und wird allein durch den
  Guard abgedeckt, der nicht zeit- sondern zustandsbasiert ist: Unveränderter Saldo-Rohtext
  beweist, dass kein konsistenter Schreiber seit dem Scan eingegriffen hat (konsistente
  Posting-Schreiben aktualisieren den mitgeführten Saldo atomar mit Postings und Aggregaten).
  Ob die reine CPU-Ableitung der Deviations aus dem *selben, unveränderten* Snapshot innerhalb
  oder vor der Transaktion erfolgt, ist für das Ergebnis irrelevant — die Eingabedaten sind
  identisch, die Deviation-Menge deterministisch. Inkonsistente Direktmanipulation bleibt wie
  zuvor Sache der Verifikationspass-Wiedereinsteuerung (im Kommentar Zeilen 396-403 dokumentiert).
- **Capture:** `AnalyzeCaptureScan` (`AccountReconciliationBaselineService.cs:539-590`) wird in
  `TryPersistCaptureAsync` vor der Schreibtransaktion gerechnet (Zeile 456) und als
  `precomputedAnalysis` in `AddCaptureRows` weitergereicht; der Shared-Transaction-Pfad rechnet
  wie zuvor innerhalb der Aufrufer-Transaktion (Fallback `precomputedAnalysis ??= ...`,
  Zeile 600). Dieselbe Analysefunktion in beiden Modi — keine Divergenz der Evidence-Semantik.
  Auch hier deckt der Saldo-Rohtext-Guard (Zeilen 474-485) das gesamte Scan→Persist-Fenster.

## Prüfbereich 3: UI — Beseitigung der doppelten Split-Ladung (kein Befund)

`BankAccountCardViewModel.cs` (Zeilen 137-153, 197-244), `AggregateBarChartViewModel.cs`
(Zeilen 200, 232-301) und `AggregateBarChart.razor` (Zeilen 195-211) wurden gegen die typischen
Fehlerklassen geprüft:

- **Doppelladung beseitigt:** Während des initialen Kartenladevorgangs liefert der
  `ChartViewModel`-Getter `null` (`Loading && HasLoadedData != true`, Zeilen 205-208) — die
  Chart-Komponente mountet gar nicht und kann keine eigene Anfrage starten. Die bereits für die
  Kennzahlen geladene Split-Response wird über `SetSingleSeriesFromSplitData` direkt in dieselbe
  kanonische Mapping-Funktion (`ApplySingleSeriesFromSplitData`) gespeist, die auch der
  HTTP-Ladepfad nutzt — kein Mapping-Drift.
- **Kein Race:** Die Preload-Zuordnung (Zeile 151) liegt synchron vor dem `finally`, das
  `Loading=false` setzt und erst dort `RaiseStateChanged` auslöst (Zeile 162); dazwischen wird
  kein Render ausgelöst, der die Komponente mit leerem Zustand mounten und einen eigenen Load
  auslösen könnte. Fehlschlag des Split-Endpunkts (`split == null`) ist der saubere Fallback:
  Die Karte endet ohne Preload, das Chart erscheint mit `HasLoadedData=false` und lädt sich
  genau einmal selbst.
- **Keine veralteten Daten bei Konto-/Periodenwechsel:** `CardPage.OnParametersSetAsync`
  erzeugt bei jeder Navigation (auch in-place Parameterwechsel) über
  `ActivatorUtilities.CreateInstance` eine frische Karten-ViewModel-Instanz
  (`CardPage.razor:466`) — der Account-Wechsel startet daher stets mit `_chartViewModel == null`
  und durchläuft denselben versteckten Ladeablauf; der Mismatch-Guard
  (`_chartViewModelAccountId != Id`, Zeilen 225-241) ist reine defensive Absicherung. Der
  Intervall-Selektor der Kontokarte ist ausgeblendet (`HideIntervalSelector = true`,
  Zeile 232) — es gibt keinen Benutzer-Periodenwechsel, der Preload- und Eigenlade-Periode
  auseinanderlaufen lassen könnte. Bei Reloads desselben Kontos ist das sichtbare Weiterzeigen
  der vorhandenen Daten während der Ladephase ausdrücklich intendiert (Kommentar Zeilen 201-204)
  und endet mit der frischen Split-Response desselben Endpunkts.
- **Memory/Dispose:** Die stabile Chart-Instanz ist ein reines Feld der Karten-ViewModel ohne
  eigene Event-Abonnements oder native Ressourcen; die Komponente abonniert keine VM-Events —
  kein Leak-Muster. Dass `SetSingleSeriesFromSplitData` selbst kein `RaiseStateChanged` auslöst,
  ist unschädlich, weil das Karten-`finally` nach jedem Ladevorgang rendert und die Komponente
  in `OnParametersSetAsync` neu mappt.
- **Testbeleg vorhanden:** `AggregateBarChartTests_SingleSeriesFromSplit.cs` —
  `AggregateBarChart_PreloadedSplit_DoesNotRequestEndpointAgain` (Zeilen 282-316) assertiert
  `RequestCount == 0` bei vorgeladenem Split, kontrolliert leerer Punkteliste eingeschlossen
  (HasLoadedData statt Punktezahl entscheidet); zwei weitere Tests belegen die Jahresfenster-
  und Totals-Semantik des Single-Series-Mappings.

## Prüfbereich 4: Harness-Fenster-Erweiterung (kein Befund)

`AccountIntegrityLoadMeasurementTests.cs:597` — das Write-Probe-/Completion-Fenster von früher
kürzer auf 240 s ist eine reine Abdeckungserweiterung: Die Probe misst weiterhin bis zum
tatsächlichen Abschluss der Reconciliations (oder Deadline) und der Kommentar (Zeilen 593-596)
begründet den Tradeoff nachvollziehbar (Messung nicht mitten im zweiten Benutzerlauf abbrechen
und Capture-Evidenz falsch negativ verlieren). Keine Budget- oder Assertion-Schwelle wurde
angehoben; der finale Lauf (193 s) liegt innerhalb des Fensters — die Erweiterung war für den
grünen Lauf nicht erforderlich im Sinne einer Ausweichung, sondern verhindert nur
Truncation-Artefakte.

## Prüfbereich 5: Gesamtlaufzeit-Plausibilität (kein Befund)

- **PassTimeLimit betrifft die Reconciliation nicht:** Das aus `StallToleranceSeconds`
  abgeleitete `PassTimeLimit` (900 s × 2/3 = 600 s,
  `AccountIntegrityMonitorOptions.cs:54`) begrenzt einen *Monitor*-Pass
  (`AccountIntegrityMonitor.cs:158`), nicht die Reconciliation. Diese läuft als eigener
  Hintergrundtask (`AccountReconciliationTaskExecutor.ExecuteAsync`) ohne Wandzeitlimit.
- **Fortsetzbarkeit gegeben:** Cancellation hält den Run offen (`Running`), Capture-Einträge
  und Korrekturen sind konto-granular persistent, die nächste Ausführung (Anwendungsstart,
  erneuter Trigger) setzt exakt bei den fehlenden/uncaptured Konten fort. Bei den gemessenen
  ≈ 13.200 Postings/s effektivem Durchsatz kostet ein 1M-Postings-Konto grob 4 Minuten je
  Scanphase — sehr große Bestände strecken den einmaligen Lauf auf Stunden, aber segmentiert
  und wiederaufnehmbar; das ist der dokumentierte Design-Tradeoff zugunsten interaktiver
  Latenz. Restrisiko (kein Befund): Abbruch mitten im Scan *eines* Großkontos verliert die
  Scanarbeit dieses einen Kontos der laufenden Pass — für einen einmaligen Wartungslauf mit
  Fortsetzungsmechanik vertretbar.
- **130-Minuten-Gatter:** Das Gatter des Plans betrifft die Monitor-Langzeitbeobachtung
  (Durchläufe bei Minute 2/62/122), nicht die Reconciliation; die Reconciliation-Laufzeit
  steht dem nicht entgegen.

## Teststichprobe (eigenständig ausgeführt)

- `dotnet test FinanceManager.Tests --filter FullyQualifiedName~AccountReconciliation`:
  **144/144 bestanden**, 0 fehlgeschlagen (3 min 08 s) — deckt u. a.
  `AccountReconciliationServiceTests`, `..._Recovery`, `AccountReconciliationBaselineServiceTests`
  und `..._Unreadable` ab.
- `dotnet test FinanceManager.Tests --filter FullyQualifiedName~AggregateBarChartTests_SingleSeriesFromSplit|FullyQualifiedName~BankAccountCardViewModel`:
  **8/8 bestanden**, 0 fehlgeschlagen — einschließlich des Preload-Null-Requests-Tests.

Die Implementierungsangaben (285/285, 35/35, 44/44 grün; finaler Lastlauf grün) wurden
stichprobenartig bestätigt und nicht vollumfänglich wiederholt.
