# Code-Review der optimistischen Korrektur und des Überlappungsnachweises

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Umstellung der
Reconciliation-Korrektur auf das optimistische Scan/Guard-Muster und der Härtung der
`reconciliationActive`-Überlappungsmessung. Dieses Review ersetzt die vorherige Kopie dieser
Datei; die früheren Durchgänge bleiben als `review-code.1.md` bis `review-code.5.md` archiviert.
Schwerpunkt: Schließung der beiden Befunde aus `review-code.5.md`, vollständige kritische Prüfung
der neuen optimistischen Korrektur (Guard-Exaktheit, Versuchszählung, Transaktionsgrenzen,
Nebenläufigkeit, Roh-SQL), Bewertung des benannten Restpunkts `CaptureAccountAsync`,
Messvalidität des `ReconciliationOverlapWitness` sowie neue Befunde. Produkt- und Testcode
wurden nicht geändert; kein Commit, kein Push.

## Ergebnis

**Status:** Befunde vorhanden

Die beiden Altbefunde aus `review-code.5.md` sind strukturell geschlossen, und die neue
optimistische Korrektur selbst ist in zentralen Punkten belastbar: Der Guard ist für die
verbleibenden Nebenläufigkeitsfälle durch die nachgelagerte, je Konto vollständig neu
rechnende Verifikationspassage wirksam abgesichert, die Korrekturen sind mengenorientiert
(absolut, nicht delta-relativ), die Versuchszählung ist nach oben begrenzt, und alle
Schreibzustände eines Kontos stehen in genau einem Commit. Ein mittlerer Befund verhindert
dennoch ein grünes Review:

1. **Mittel:** `CaptureAccountAsync` scannt weiterhin vollständig innerhalb einer
   Schreibtransaktion (`BEGIN IMMEDIATE`) — dieselbe, nunmehr gemessene Verhungerungsklasse,
   derentwegen die Korrektur umgebaut wurde. Die Lastmessung umgeht die Erfassung konstruktiv
   (vorab erfasste Protokollsätze), sodass das absolute 500-ms-Budget des Plans für die
   produktiv dominierende erste Phase des Erstlaufs unbewiesen ist.

## Prüfumfang

- `FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs` vollständig
  (Scan-/Guard-/Apply-Pfad, Verifikation, Finalisierung, Fehlerpersistierung),
- `FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs`
  (Capture-Pfad, Bootstrap, Restore-Erfassung),
- `FinanceManager.Infrastructure/Common/SqliteRetry.cs` und `SqliteAccountRawReader.cs`,
- `FinanceManager.Tests/Architecture/AccountIntegrityDeferredTransactionGuardTests.cs`,
- `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests.cs` und
  `..._Recovery.cs` (Nebenläufigkeits- und Wiederherstellungsnachweis),
- `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityLoadMeasurementTests.cs`
  vollständig inklusive Witness-Implementierung,
- finales Last-Artefakt `load-measurement-20261230-003914.json` (vollständig geparst),
- `plan.md` (Messbudget und Capture-Vorgabe), `continue.md`, `test-results.md`.

## Altbefundschließung

### Altbefund 1 (mittel): Verifikationslesetransaktion nicht deferred — geschlossen

`VerifyAsync` öffnet die kontobezogene Lesetransaktion jetzt explizit als
`BeginTransaction(deferred: true)` auf der `SqliteConnection`
(`AccountReconciliationService.cs:590`), mit korrektem fachlichem Kommentar. Der
Architektur-Guard wurde erweitert und pinnt jetzt exakt zwei deferred Scanpfade im Service
sowie methodenscharf das Fehlen von `BeginTransactionAsync(ct)` in beiden Scanroutinen
(`AccountIntegrityDeferredTransactionGuardTests.cs:42-75`). Der Guard läuft in der
fokussierten Suite grün (siehe Tests). Strukturell geschlossen.

### Altbefund 2 (mittel): keine erzwungene Abgleichs-Überlappung der Seitenmessung — geschlossen

Die Messung erzwingt den Überlappungsnachweis jetzt an drei Stellen wirksam:

- reales Scanvolumen: 20.000 zusätzliche konsistente Postings je Konto werden erst nach allen
  Vergleichsmessungen geseedet (`AccountIntegrityLoadMeasurementTests.cs:39-45, 116-124`),
- `ReconciliationOverlapWitness` als 20-ms-Zustandssampler mit erster/letzter
  Running-Beobachtung (`:604-693`),
- harte Assertions `runningObserved == true` und `OverlappingPageSamples >= 5` — ein Lauf
  ohne Überlappung ist jetzt definitionsgemäß rot, nicht grün (`:198-202`).

Das finale Artefakt `load-measurement-20261230-003914.json` belegt:
`RunningObservedBeforeMeasurement=true`, `ObservedRunningDurationMs≈14.464`,
`OverlappingPageSamples=62` (gefordert: 5), `WitnessSampleCount=450`,
`CompletedWithinMeasurement=true`. Strukturell geschlossen.

## Bewertung der optimistischen Korrektur

### 1. Guard-Exaktheit und das saldeneutrale Restfenster — tragfähig durch mengenorientierte Korrektur plus echte Nachkontrolle

Der Guard liest in der Schreibtransaktion genau die Konten-Zeile erneut und vergleicht den
Saldo-Rohtext ordinal (`AccountReconciliationService.cs:450-460`). Die Prämisse „jede
konsistente Buchung ändert den Saldo atomar mit Postings und Aggregaten" ist für den
Normalbuchungspfad zutreffend, aber nicht invariant: Saldoneutrale konsistente Schreibfolgen
sind denkbar — etwa das Löschen und erneute Einfügen gleichbewerteter Postings in anderen
Perioden in einer Transaktion oder reine Datums-Korrekturen ohne Betragsänderung, die nur
Aggregate zwischen Perioden verschieben. Der Saldo-Text bleibt dann unverändert, der Guard
passiert, und die Korrektur wendet Scan-abgeleitete Aggregate auf einen veralteten Stand an.

Dieses vom Implementierer benannte Restfenster ist **durch die Konstruktion abgesichert,
nicht nur behauptet**:

- Alle Korrekturen sind mengenorientiert/absolut: Der Saldo wird auf den Zielwert gesetzt
  (nicht inkrementell), fehlerhafte Aggregatzeilen auf den absoluten Sollbetrag, fehlende
  Zeilen vollständig eingefügt, überschüssige und unleserliche Zeilen gelöscht
  (`AccountReconciliationService.cs:462-532`). Der Nachzustand entspricht damit exakt dem
  Scan-Snapshot — eine veraltete Korrektur erzeugt eine **erkennbare** Divergenz zur
  Wirklichkeit, keine stillschweigend inkrementierte.
- Die Verifikation prüft im selben Lauf **jedes** Konto mit Protokollsatz vollständig neu:
  frischer deferred Snapshot, Zielsaldo aus den Rohpostings, vollständiger
  Aggregatvergleich inklusive Unleserlichkeit (`VerifyAsync`, `:574-617`). Divergente Konten
  werden in den Korrekturzyklus der nächsten Passage zurückgeführt (`:199-208, 320-328`) —
  unabhängig vom Satzstatus, also auch für bereits `Completed` Sätze (dann mit `entryId=null`
  unter Wahrung der unveränderlichen Evidenz).
- Der Sicherheitsnetz-Mechanismus ist testbedeckt:
  `RunAsync_ShouldPreserveConcurrentBooking_WhenBookingArrivesBeforeCorrection` und
  `..._WhenAccountWasLoadedBeforeCorrection` (Recovery-Tests) belegen, dass eine zwischen
  Erfassung/Korrektur und Verifikation landende Schreibfolge erhalten bleibt und der
  Endzustand exakt der Postingsumme entspricht. Der Nicht-Konvergenz-Pfad ist durch
  `RunAsync_ShouldFailAfterThreePasses_WhenCorrectionNeverConverges` in sicherer Richtung
  (Lauf `Failed`, keine Beschädigung) gepinnt.

Verbleibende Randnotiz ohne Befundcharakter: Bei permanent wechselnden saldeneutralen
Schreibfolgen über alle drei Passagen endet der Lauf mit `Unexpected` statt eines
sprechenderen Fehlercodes — diagnostisch ungenau, aber in sicherer Richtung und ein
ferner Edge; keine Korrekturpflicht in diesem Schritt.

### 2. Versuchszähler, Backoff, DeferredAfterConflict — begrenzt, kein Endlosschleifen- oder Starvation-Risiko

Der Konfliktzyklus ist mehrfach hart begrenzt: maximal fünf Scan/Apply-Versuche je Aufruf mit
linearem Backoff von 25–100 ms (`:417-425`), außen `SqliteRetry` mit vier begrenzten
Wiederholungen nur bei echter Sperrkonkurrenz (`SqliteRetry.cs:14,33`). `DeferredAfterConflict`
lässt das Konto unverändert; es wird über den weiterhin `Captured` verbleibenden Satz in der
nächsten Passage erneut aufgegriffen — für bereits abgeschlossene Sätze über die erkannte
Divergenz der Verifikation. Beide Wiederaufnahmepfade wurden verifiziert. Bei dauerhaft hoher
Schreiblast auf genau diesen Konten endet der Lauf nach höchstens drei Passagen `Failed` und
wird beim nächsten Start neu eingereiht — keine Endlosschleife, keine Writer-Verhungerung
durch den Abgleich, keine Beschädigung. Cancellation ist in allen Schleifen und Delays
verdrahtet; der Lauf bleibt dann absichtlich `Running` zur Fortsetzung.

### 3. Transaktionsgrenzen und Sichtbarkeit — sauber

Atomar ist je Konto genau ein Commit: Saldo-UPDATE, alle Aggregat-UPDATEs/DELETEs/INSERTs
und der Protokollabschluss stehen in derselben Serializable-Schreibtransaktion
(`TryApplyCorrectionAsync`). Der Scan außerhalb schreibt nicht. Ein inkonsistenter
Zwischenzustand (Saldo korrigiert, Aggregate nicht o. ä.) ist damit weder für den Monitor
noch für Buchungen sichtbar. Prozessabbruch mittendrin hinterlässt je Konto alles oder
nichts; Wiederaufnahme ist durch `RunAsync_ShouldResumeWithoutDuplicates_WhenPreviouslyCancelled`
und die Passstruktur abgesichert. Interaktion mit Rebuild/Restore ist über den prozessweiten
`IUserMaintenanceGate` exklusiv (der Lauf hält die Lease für die gesamte Ausführung,
`RunAsync:87`). Die DELETE-vor-INSERT-Reihenfolge unleserlicher Aggregatzeilen im selben
Commit vermeidet Unique-Verletzungen, weil SQLite Constraints statementweise prüft und die
Roh-DELETEs vor dem EF-`SaveChanges` ausgeführt werden.

### 4. Roh-SQL-Saldoschreiben — konsistent zum E3-Pfad

Das set-basierte `UPDATE Accounts SET CurrentBalance` schreibt `decimal` über
Microsoft.Data.Sqlite als invarianten Text — konsistent zur EF-Speicherform der Spalte; das
Wiederlesen erfolgt ohnehin parsing-tolerant (`decimal.TryParse`, invariant). Die
Guard-Ordinalvergleiche vergleichen denselben gespeicherten Wert und sind damit
formatunempfindlich. Fehlerklassen laufen zentral über `AccountReconciliationErrorClassifier`;
E5 (unleserliche Zeilenidentität) wird vor jeder Schreibhandlung erkannt und als
Datenbankbeschädigung statt als Scheinkonvergenz behandelt — testbedeckt
(`RunAsync_ShouldFailWithDatabaseDamaged_WhenAggregateRowIdIsUnreadable`).

### 5. Verbleibende Testlücken der Korrektur (Randnotizen, keine Befunde)

- Das eigentliche Guard-Renner (Schreibzugriff exakt zwischen Scan und Wiederlesen) ist nicht
  direkt testinjiziert; die beiden F11-Tests schreiben vor dem Scan beziehungsweise nach dem
  Commit. Angesichts der Einfachheit des Guardvergleichs und des testbedeckten
  Sicherheitsnetzes vertretbar, aber als unbewiesenes Zeitfenster benannt.
- `SimulateBooking` der Recovery-Tests schreibt keine Aggregatzeilen mit; die simulierte
  „konsistente" Buchung ist aggregatlos. Die Schlussfolgerungen bleiben gültig, weil die
  Korrektur Aggregate vollständig neu rechnet — für die reine saldeneutrale Kompositionslage
  (dieselbe Summe, andere Perioden) existiert kein dedizierter Test.

## Bewertung des Restpunkts CaptureAccountAsync — neuer Befund

### Befund 1 (mittel) — Die Erfassung hält die Schreibsperre für den vollständigen Kontoscan: dieselbe Verhungerungsklasse wie die korrigierte Korrektur, produktiv unbewiesen

**Befund:** `CaptureAccountAsync` öffnet eine Serializable-Schreibtransaktion und liest
**innerhalb** dieser Transaktion die Kontenzeile, alle Rohpostings und alle Aggregatzeilen
des Kontos (`AccountReconciliationBaselineService.cs:259-311`). Das ist exakt die Transaktionsform
der Korrektur vor dem Umbau, für die der Implementierungsstrang selbst Writer-Verhungerung von
2,2–4,4 s gemessen und den Umbau mit „Scanzeit × Kontenzahl verhungert Writer" begründet hat.
Diese Begründung gilt unverändert auch für die Erfassung: gleicher Scan, gleiche Vermehrung über
die Kontenzahl, gleiche Sperrklasse, und die Erfassung läuft back-to-back über alle Konten ohne
Eigenpause.

Die Einmaligkeit des Vorgangs relativiert die Häufigkeit, aber nicht den Mechanismus — auch die
korrigierte Korrektur lief nur einmal je Konto, und die gemessene Verhungerung entstand in genau
diesem einmaligen Erstlauf. Die Überschneidung mit Buchungsbetrieb ist zudem der Normalfall: Der
Lauf wird beim Anwendungsstart nach dem Upgrade eingereiht, also genau dann, wenn Anwender die
aktualisierte Installation erstmals benutzen.

Verschärfend kommen zwei Evidenzpunkte hinzu:

1. **Die Lastmessung umgeht die Erfassung konstruktiv.** Die Protokollsätze werden im
   angehaltenen Zustand vorab eingefügt (`CapturePendingReconciliationAsync`,
   `AccountIntegrityLoadMeasurementTests.cs:455-500`); `EnsureCapturedAsync` überspringt damit
   jedes Konto. Das gemessene Schreibproben-Maximum von 267,95 ms beweist das 500-ms-Budget von
   `plan.md:631` („Schreibsperre des Abgleichs je Konto, absolut") nur für Korrektur und
   Verifikation — für die produktiv erste und scanvolumenmäßig dominierende Phase des Erstlaufs
   liegt kein Nachweis vor. Am Messbestand von 21.250 Postings je Konto läge die Erfassungs-
   Schreibsperre je Konto in derselben Größenordnung, die beim Korrektur-Scan vor dem Umbau die
   Verhungerung erzeugte.
2. **Der Plan ist intern gespannt, aber das Budget ist absolut.** `plan.md:206` beschreibt die
   Erfassung zwar als Schreibtransaktion mit innenliegendem Scan — diese Vorgabe stammt jedoch
   von vor der Verhungerungsentdeckung und steht im Widerspruch zur absoluten Budgetzeile und zu
   der inzwischen akzeptierten Umbau-Begründung.

Die Vermeidbarkeit ist gegeben: Das jetzt bewährte Muster (deferred Scan-Snapshot, danach kurze
Schreibtransaktion mit Guard) ist auf die Erfassung direkt übertragbar. Die Evidenzkonsistenz
erfordert keinen Schreibschutz während des Scans: Der Scan-Snapshot ist in sich konsistent, und
eine zwischen Scan und Evidenzschreiben landende Buchung verfälscht keine Integritätsentscheidung —
die Korrektur rechnet ohnehin vollständig neu (durch die F11-Tests belegt); die Evidenz ist ein
Protokollsnapshot, keine Korrektheitsvoraussetzung.

**Einordnung:** Kein Korruptions- und kein Ausfallrisiko; Buchungen werden verzögert, nicht
verloren (Busy-Timeout plus Wiederholung); die Wirkung ist einmalig und zeitlich begrenzt. Es ist
dennoch ein realer, vermeidbarer Defekt derselben Klasse, die dieser Schritt gerade beseitigt hat,
und das zentrale quantitative Abnahmekriterium ist für diese Phase unbewiesen. Als gleichwertige
Auflösung kommt neben der Übertragung des Scan/Guard-Musters auch eine ausdrücklich dokumentierte
Restpunkt-Entscheidung des Projektinhabers in Betracht (Einmaligkeit, wenig-benutzerige
Selbsthosting-Installation, Upgrade-Fenster) — diese Entscheidung liegt derzeit jedoch weder in
`plan.md` noch in den Feature-Nachweisen vor; die Implementierungsrunde ist in `continue.md`/
`test-results.md` noch gar nicht dokumentiert.

**Erwartete Korrektur:** Entweder die Erfassung auf das Scan/Guard-Muster umstellen (Scan deferred,
danach kurze Schreibtransaktion für Satz und Details, bei Konflikt erneuter Scan) und den Guard
sowie die Lastmessung so erweitern, dass die Erfassungsphase im Schreibproben-Nachweis enthalten
ist — oder eine ausdrückliche, begründete und im Feature-Verzeichnis dokumentierte
Restpunkt-Freigabe durch den Projektinhaber, die das verbleibende Upgrade-Fenster-Risiko samt
fehlendem Messschutz benennt.

## Messvalidität des Überlappungs-Witness

- **Sampler-Genauigkeit:** 20-ms-Pollintervall plus eigener DB-Zugriff je Sample (450 Samples über
  das ~14,5-s-Running-Fenster ≈ effektiv 30 ms je Zyklus). Für den Nachweis ausreichend; die
  zeitliche Auflösung ist um Größenordnungen feiner als das Running-Fenster.
- **Assertion-Wirksamkeit:** Beide Assertions sind hart und vor dem (optionalen)
  Baseline-Vergleich platziert; das Artefakt wird vor allen Budget-Assertions geschrieben.
  Wirksam.
- **Fensterzählung (Randnotiz):** Samples zählen, wenn ihr Start in `[FirstRunning, LastRunning]`
  fällt — inklusive etwaiger kurzer Nicht-Running-Lücken innerhalb des Fensters. Das kann den
  Überlappungswert leicht überhöhen; bei 62 gezählten gegenüber 5 geforderten Samples ist die
  Beweiskraft dennoch erdrückend. Kein Befund.
- **+20.000 Postings je Konto:** realistisch statt verfälschend. Die Vergleichsmodi
  (`monitorDisabled`, `monitorWaiting`, `monitorActive` — Seiten und Buchungen) laufen vollständig
  vor dem Zusatz-Seed auf dem identischen Planbestand von 50.000 Postings; ihre
  Vergleichbarkeit untereinander und zur frischen Baseline (gleiche kopierte Messprozedur)
  leidet nicht. Der `reconciliationActive`-Modus misst auf dem vergrößerten Bestand, die Baseline
  nach derselben Prozedur ebenfalls — paarweise vergleichbar. Einschränkung: historische
  Baseline-Artefakte vor dieser Messprozedur sind für `reconciliationActive` nicht mehr
  vergleichbar; die ohnehin vorgesehene frische Back-to-back-Baseline löst das.
- **Artefaktsichtung `load-measurement-20261230-003914.json`:** Schreibprobe n=886,
  Median 0,69 ms, P95 2,37 ms, **Maximum 267,95 ms ≤ 500 ms**, 0 Busy-Timeout-Fehler;
  Neustart-Median 2.266 ms. Buchungen: monitorDisabled Median 35,3 ms, monitorActive 46,6 ms
  (Differenz 11,3 ms, innerhalb der 50-ms-Absolutzulage); Maxima 712,9/776,6 ms betreffen das
  erste Warm-up-Sample in beiden Modi. `reconciliationActive/accountCard`-Median 717,9 ms gegenüber
  ~308 ms ohne Abgleich ist als IO-/CPU-Konkurrenz des Scanvolumens plausibel und budgetfrei,
  da die Seitenbudgets erst im gepaarten Baseline-Vergleich wirken — der in dieser Runde bewusst
  nicht lief (baselinefreie Assertions).

## Neue Befunde

1. **Mittel — CaptureAccountAsync scannt in der Schreibtransaktion** (vollständig oben im
   eigenen Abschnitt bewertet).

Keine weiteren neuen Befunde. Insbesondere unauffällig: Transaktionssemantik der Finalisierung
(Vollständigkeits-Guard innerhalb der Serializable-Abschlusstransaktion), Ressourcen-/Dispose-Pfade
(ContextLease, explizite Rollbacks, Dispose-Rollback im Ausnahmefall), Cancellation-Verdrahtung,
EF-/Rohzugriff-Mischung auf derselben Verbindung (scanseitig rein lesend, schreibseitig über
`GetDbTransaction`), Fehlerklassenbehandlung und die Zählpersistierung im Fehlerfall. Keine
verwässerten Assertions festgestellt — im Gegenteil wurden die Überlappungs-Assertions neu hart.

## Tests und Prüfhandlungen dieser Review-Sitzung

| Lauf / Prüfung | Ergebnis | Bemerkung |
|---|---:|---|
| `dotnet test FinanceManager.Tests` Filter `AccountReconciliationServiceTests` + `AccountReconciliationServiceTests_Recovery` + `AccountReconciliationBaselineServiceTests` + `AccountIntegrityDeferredTransactionGuardTests` | **36/36 grün**, Exit 0, 2 m 52 s | inklusive Guard, F11-Nebenläufigkeit, E5, Nicht-Konvergenz, Lock-Retry, Wiederaufnahme |
| Vollständige Quellsichtung Korrektur/Verifikation/Finalisierung | abgeschlossen | siehe Bewertungsabschnitte |
| Vollständiges Parsing des Last-Artefakts `load-measurement-20261230-003914.json` | abgeschlossen | Werte oben; intern konsistent zu den Implementierungsangaben |
| Sichtung Witness, Seed-Reihenfolge, Vergleichbarkeit der Messmodi | abgeschlossen | siehe Messvalidität |

Es wurden bewusst keine volle Abnahme, keine E2E-Suite und kein erneuter Lastlauf gestartet.

## Restlücken und unbewiesene Punkte

- Die formale Back-to-back-Abnahme der Tasks 175/178 mit frischem Baseline-Worktree steht
  weiterhin aus und wurde nicht ersetzt.
- Die Produktionsphase **Erfassung** ist im Lastnachweis nicht enthalten (Teil des Befunds).
- Das Guard-Renner zwischen Scan und Wiederlesen ist nicht direkt testinjiziert; die reine
  saldeneutrale Kompositionsänderung (gleiche Summe, andere Perioden) hat keinen dedizierten
  Exaktheitstest — das Sicherheitsnetz ist aber generisch testbedeckt.
- Der gemessene Datenbestand bleibt synthetisch; sehr große echte Einzelkonten und die
  Zielplattform bleiben unbewiesen.
- Die Implementierungsrunde (optimistische Korrektur, Witness, Messwerte) ist in
  `continue.md`/`test-results.md` noch nicht dokumentiert — erwarteter Implementierungs-Schritt,
  kein Review-Befund.
- Fehlercode `Unexpected` bei erschöpften Passagen ohne anderen Fehler ist diagnostisch ungenau
  (Randnotiz).

**Einordnung für die weitere Abnahme:** Die formale erneute Abnahme der Tasks 175/178 kann nach
jetzigem Stand noch nicht beginnen: Befund 1 betrifft Produktcode beziehungsweise erfordert
mindestens eine ausdrückliche Inhaber-Entscheidung mit Dokumentation, und der Lastnachweis der
Task 178 deckt die produktiv erste Phase des Erstlaufs derzeit nicht ab. Nach Auflösung des
Befunds sind die Fokussuites zu wiederholen und die Lastmessung erneut zu fahren — mit
Erfassungspfad im Nachweis oder mit dokumentierter, bewusster Messlücke.

Maschinell lesbarer Status: **Befunde vorhanden**
