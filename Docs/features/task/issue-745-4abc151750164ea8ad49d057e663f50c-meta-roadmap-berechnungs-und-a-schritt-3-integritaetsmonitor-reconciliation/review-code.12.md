# Code-Review der R3-Nachprüfung (fokussierte Gegenprüfung der Performance-/Stabilitätskorrekturen)

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Implementierungsrunde
zu den R3-Abnahmebefunden: E2E-Stabilisierung von `AccountReconciliationProtocolTests` (Task 175),
Pacing- und Fast-Path-Parser-Korrekturen gegen die Kontokarten-Latenz (Task 178) sowie das
Harness-Flag `FM_E2E_BASELINE_MODE`. Dieses Review ersetzt die vorherige Kopie dieser Datei
(archiviert als `review-code.11.md`); die früheren Durchgänge bleiben als `review-code.1.md` bis
`review-code.10.md` archiviert. Das letzte vollständige Review war grün — geprüft wurden
ausschließlich die seitdem erfolgten Änderungen. Produkt- und Testcode wurden nicht geändert;
kein Commit, kein Push, kein Branchwechsel. Dies ist kein Gatter und keine Gesamtabnahme.

## Status

**Status:** Befunde vorhanden

Genau ein Befund, klein und ausschließlich die Testabsicherung betreffend — keine
Korrektheits- oder Architekturbeanstandung der Implementierung selbst. Fast-Path-Parser,
Pacing-Platzierung, Cancellation, E2E-Synchronisationsmuster, Baseline-Mode-Härte und das
Messartefakt sind jeweils sauber (Details unten).

**Abnahme-Empfehlung: Die erneute Abnahme der Tasks 175/178 kann starten.** Der Befund betrifft
nicht die Wirksamkeit der abzunehmenden Korrekturen, sondern eine fehlende
Regressionstest-Absicherung; er sollte in einer kleinen Korrektur parallel oder unmittelbar
nach der Abnahme geschlossen werden, vor der finalen Schritt-Abnahme des Gesamttasks.

## Befund B1 (klein): Keine Bitidentitäts-/Gleichheitstests für `TryParseEfDateTimeFast`

**Ort:** `FinanceManager.Infrastructure/Accounts/SqliteAccountRawReader.cs:46-112` (Fast-Path),
Fehlstelle: `FinanceManager.Tests/Infrastructure/Accounts/` — keine Testdatei referenziert
`TryParseEfDateTimeFast` oder `TryParseDateTimeRaw` (verifiziert per Volltextsuche über alle
Testprojekte; `InternalsVisibleTo("FinanceManager.Tests")` ist in
`FinanceManager.Infrastructure.csproj:12` vorhanden, ein direkter Test wäre also ohne
Strukturänderung möglich).

**Sachverhalt:** Der Fast-Path ist der korrektheitssensitive Punkt dieser Korrekturrunde: Er
ersetzt den generischen Parse auf dem gesunden Pfad aller Scan-Ketten (Capture, Korrektur,
Verifikation, Monitor) und speist damit auch die Werte, aus denen Korrektur-INSERTs der
Posting-Aggregate abgeleitet werden. Die statische Analyse (siehe unten) ergibt, dass die
Implementierung korrekt ist — aber **kein Test** belegt die Gleichheit von Fast-Path und
generischem Parse über repräsentative Werte (mit/ohne Millisekunden, 1-7 Fraktalziffern,
Monats-/Jahresgrenzen, `0001`-Jahre, Min/Max-Werte), und kein Test belegt die
Fallback-Vollständigkeit für nicht-kanonische Eingaben. Ein künftiger Bitfehler im Fast-Path
(z. B. Skalierungsfehler in den Fraktalziffern) wäre für die bestehende Suite unsichtbar, weil
Capture, Korrektur, Verifikation und Monitor alle denselben Parser verwenden und die
Vergleiche damit selbstkonsistent blieben.

**Erwartete Schließung:** Ein Test in
`FinanceManager.Tests/Infrastructure/Accounts/` (z. B. `SqliteAccountRawReaderParseTests.cs`),
der über eine repräsentative Werteliste (kanonische EF-Formate mit 0-7 Fraktalziffern,
Grenzdaten, Schaltjahre) für jeden Wert `TryParseEfDateTimeFast`-Ergebnis und
`DateTime.TryParse(..., InvariantCulture, RoundtripKind)` auf exakte Tick- und Kind-Gleichheit
prüft, plus Fallback-Fälle (nicht-kanonische, korrupte, whitespace- und tz-behaftete Eingaben)
mit identischem Gesamt-Ergebnis von `TryParseDateTimeRaw` gegenüber dem rein generischen Parse.

## Prüfbereich 1: Fast-Path-Parser — statische Korrektheitsanalyse (kein Befund)

`SqliteAccountRawReader.TryParseEfDateTimeFast` (Zeilen 46-112) wurde zeilenweise gegen das
generische Verhalten geprüft:

- **Strukturakzeptanz:** Exakt `yyyy-MM-dd HH:mm:ss` mit optionalem `.fffffff` (1-7 Ziffern);
  alle Abweichungen — Länge, Separatoren, Nicht-Ziffern, Zusatzzeichen, führende/nachfolgende
  Leerzeichen — fallen in den generischen Parse zurück. Der generische Parse ist eine echte
  Obermenge des kanonischen Formats, damit ist die Korruptionstoleranz semantisch unverändert:
  jede Eingabe, die vor dem Fast-Path lesbar war, bleibt es (Zeile 121-128).
- **Fraktal-Skalierung korrekt:** `scale` startet bei 1.000.000 Ticks (= 0,1 s) für die erste
  Nachkommaziffer und halbiert dezimal pro Ziffer; für 1-7 Ziffern entsteht exakt der Tickwert,
  den der generische Parse liefert (Zeilen 88-97).
- **Kind bitidentisch:** `DateTimeKind.Unspecified` (Zeile 105) entspricht exakt dem Ergebnis
  von `DateTimeStyles.RoundtripKind` für Eingaben ohne Zeitzonenmarker — und EF Core schreibt
  für SQLite keine Zonenmarker.
- **Validierung konservativ:** `month`/`day`/`hour`/`minute`/`second`-Bereichsprüfung plus
  `try/catch (ArgumentOutOfRangeException)` um den `new DateTime(...)`-Konstruktor (Zeilen
  99-111): ungültige Tag-Monat-Kombinationen (z. B. 30. Februar) fallen in den Fallback, der
  sie ebenfalls als unlesbar einstuft — identisches Gesamtverhalten.
- **Kulturunabhängigkeit des generischen Pfads:** Das ISO-artige `yyyy-MM-dd HH:mm:ss` wird vom
  .NET-Parser kulturunabhängig jahr-first erkannt; die InvariantCulture-Vorgabe im Fallback ist
  damit konsistent.

Ergebnis: Die Implementierung ist bitidentisch für alle kanonischen EF-Formate; der Fallback
ist vollständig. Die Korrektheit beruht aber aktuell allein auf dieser Analyse — daher B1.

## Prüfbereich 2: Pacing — Platzierung, Cancellation, Laufzeitbudget (kein Befund)

- **Kein Pacing in Schreibtransaktionen — verifiziert.** Alle Inter-Konto-Delays stehen in den
  Kontoschleifen außerhalb jeder Transaktion:
  `AccountReconciliationService.cs:168` (Korrekturpass, vor `CorrectAccountAsync`),
  `AccountReconciliationService.cs:601` (Verifikationspass, vor der Deferred-Lesetransaktion),
  `AccountReconciliationBaselineService.cs:220` (Capture-Schleife),
  `AccountIntegrityCheckService.cs:60` (Monitorpass). Die Schreibtransaktionen selbst
  (`TryApplyCorrectionAsync` ab Zeile 458, Guard + UPDATE/INSERT/DELETE) enthalten keinerlei
  Delays.
- **Batch-Pacing nur in Deferred-Lesetransaktionen — verifiziert.** Die Parametrisierung
  `ScanPacingBatchRows = 1500` / `ScanPacingBatchDelayMilliseconds = 12` wird ausschließlich an
  den beiden Scan-Stellen übergeben (`AccountReconciliationService.cs:386` und `:618`), beide in
  explizit deferred geöffneten Lesetransaktionen (`BeginTransaction(deferred: true)`), die den
  Writer-Slot nie nehmen. Alle anderen Lesepfade (Monitor, Capture) rufen `ReadPostingsAsync`
  ohne Pacing-Parameter. Die XML-Doku am Parameter (RawReader Zeilen 199-205) benennt die
  Einschränkung korrekt.
- **Shared-Context-Schutz vorhanden:** Das Capture-Pacing ist an `_sharedContext == null`
  gebunden (`AccountReconciliationBaselineService.cs:214-221`) — der Restore-/Rebuild-Pfad, der
  in eine fremde Schreibtransaktion eingebettet sein kann, bleibt bewusst ungedrosselt. Das ist
  genau die Differenzierung, die die Verhungerungsklasse vermeidet; begrüßenswert sauber.
- **Cancellation:** Sämtliche Delays übergeben den `CancellationToken` (`Task.Delay(..., ct)`);
  zusätzlich `ct.ThrowIfCancellationRequested()` an den Schleifenköpfen. Abbruchverhalten
  unverändert korrekt.
- **Laufzeitbudget/Watchdog:** Pacing-Zusatzkosten sind klein und linear: Monitor 100 ms/Konto
  (PassTimeLimit = 2/3 × StallTolerance 900 s = 600 s — selbst 1000 Konten lägen bei 100 s
  reiner Pacing-Zeit, realistische Installationen um Größenordnungen darunter); Reconciliation
  40 ms/Konto plus 12 ms je 1500 Scanzeilen. Im Finalartefakt beträgt die beobachtete
  Gesamtlaufzeit eines Laufs über 50.000 Buchungen/40 Konten 53,7 s — weit innerhalb jeder
  vernünftigen Gatterbetrachtung (auch der 130-Minuten-Betrachtung); der 24-h-Rhythmus und der
  Watchdog (StallThreshold = Intervall + Toleranz) sind durch das Pacing nicht gefährdet.

## Prüfbereich 3: E2E-Stabilitätsfix — projektkonform, kein Pseudo-Fix (kein Befund)

`AccountReconciliationProtocolTests.cs:95-117` nutzt jetzt
`CaptureElementBaselineAsync` vor dem Klick und `WaitForStableElementAsync` (quiet 400 ms)
nach der Navigation. Die Helper in `FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs:93-160+`
implementieren echte Zustandssynchronisation: Die Ruhephase beginnt erst, nachdem der
Vorgängerzustand nachweislich verlassen ist (Baseline detached, andere Elementinstanz oder
geändertes `innerHTML` — der Blazor-In-Place-Patch-Fall ist explizit abgedeckt). Kein
`force: true`, keine maßlose Timeout-Erhöhung als „Fix", keine deaktivierte Assertion: Die
abschließende Textprobe `Assert.Contains("GiroLegacy", ...)` bleibt unverändert hart. Die
Helper-Änderungen sind durch `BlazorServerSyncPlaywrightTests` abgedeckt (die dortige
Engine-Konfigurierbarkeit ist eine neutrale Infra-Verbesserung). Projektkonform.

## Prüfbereich 4: Baseline-Mode-Flag — hart und manipulationssicher (kein Befund)

- `FM_E2E_BASELINE_MODE` wird im gesamten Repository **nur gelesen, nirgends gesetzt** — kein
  Fixture, Skript oder Workflow aktiviert es automatisch; ein versehentlicher Final-Modus mit
  aufgeweichten Nachweisen ist damit ausgeschlossen
  (`AccountIntegrityLoadMeasurementTests.cs:152,230`).
- Der Flag entfernt exakt die vier strukturell im Baseline-Worktree unerfüllbaren Assertions
  (runningObserved, overlappingSamples, Capture-Total/WithinWindow inkl. 30-s-Running-Wait);
  Artefakt-Schreiben, Schreibproben-Budget (500 ms) und sämtliche Regressionsvergleiche bleiben
  im Baseline-Modus hart aktiv (Zeilen 215-260, Kommentar Zeilen 223-229 korrekt und ehrlich).
- Dokumentiert in `plan.md:624` und `test-results.md:687-689` inklusive der Aussage, dass die
  Finalmessung immer ohne das Flag läuft. Der Final-Nachweis ist unverändert hart.

## Prüfbereich 5: Artefakt `load-measurement-20261230-073523.json` — intern konsistent (kein Befund)

Gesichtet: `FinanceManager.Tests.E2E/bin/Debug/net11.0/artifacts/account-integrity-load/load-measurement-20261230-073523.json`.

- `ReconciliationActive.accountCard` P95 = **1336,23 ms** (Grenze 1532 ms) — grün, Median
  785,3 ms, n = 30. `WriteLatencyProbe`: n = **2812**, Median 0,7 ms, P95 1,0 ms, Max **130,5 ms**
  — klar innerhalb des 500-ms-Budgets, 0 Busy-Evidenz konsistent.
- Capture-Nachweis 40/40 (`UserCount × AccountsPerUser` = 2 × 20), `OverlappingPageSamples` = 90,
  `RunningObservedBeforeMeasurement` = true, `CompletedWithinMeasurement` = true,
  beobachtete Laufzeit 53,7 s — alle Strukturnachweise des Final-Modus im Artefakt belegt.
- Interne Konsistenz: Sample-Zeitstempel liegen innerhalb des Messfensters
  (`MeasurementStartedUtc`/`EndedUtc` 07:34:18-07:35:02), PostingModes je n = 200, der
  Max-Ausreißer 911,9 ms im Modus `monitorDisabled` ist der erste Sample (Kaltstart) und durch
  P95 67 ms korrekt abgebildet.
- **Risikobeobachtung (kein Befund):** Die Verteilung von `reconciliationActive.accountCard` ist
  breit (Min 580,9 / Median 785,3 / P95 1336,2 / Max 1366,1 ms). Der P95-Abstand zur Grenze
  beträgt 196 ms; bei dokumentiertem Cross-Run-Rauschen von ±100 ms ist der Nachweis grün, aber
  nicht großzügig. Für die Abnahme 178 ist das akzeptabel — die Methodikrestriktion ist in
  `test-results.md` ehrlich dokumentiert.

## Prüfbereich 6: Teststichprobe

`dotnet test FinanceManager.Tests --filter FullyQualifiedName~Infrastructure.Accounts`:
**67/67 bestanden**, 0 fehlgeschlagen, 0 übersprungen (Dauer 2 min 57 s). Die Stichprobe deckt
die Reader-/Comparer-/Capture-/Korrektur-Unit-Tests der Accounts-Infrastruktur ab. Kein voller
Lastlauf (auftragsgemäß).

## Gesamteinordnung für die Abnahme 175/178

Die beiden Abnahmeblocker aus R3 sind adressiert: Der E2E-Defekt (175) durch ein echtes
Synchronisationsmuster statt Textprobe, die Kontokarten-Latenz (178) durch Duty-Cycle-Pacing
außerhalb aller Schreibtransaktionen plus korrektem Fast-Path-Parser — mit nachgewiesener
Finalmessung (P95 1336 ms < 1532 ms, Schreibprobe Max 130,5 ms, kein Busy). Die Implementierung
ist in allen geprüften Punkten korrekt und projektkonform. Der einzige Befund B1 ist eine
kleine Testlücke in der Regressionstest-Absicherung des korrektheitssensitiven Parsers; er
steht der erneuten Abnahme von 175/178 nicht entgegen, sollte aber vor dem Abschluss des
Gesamtschritts geschlossen werden (kleiner Test, keine Produktcodeänderung).
