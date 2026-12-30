# Code-Review des optimistischen Capture-Umbaus und der erweiterten Lastmessung

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach dem Umbau der
Baseline-Erfassung auf das optimistische Scan/Guard-Muster sowie nach der Erweiterung der
Lastmessung um die reale Erfassungsphase. Dieses Review ersetzt die vorherige Kopie dieser Datei;
die früheren Durchgänge bleiben als `review-code.1.md` bis `review-code.6.md` archiviert.
Schwerpunkt: Schließung des mittleren Befunds aus `review-code.6.md`, kritische Prüfung von
Scan/Guard, Atomarität, Wiederanlauf, Zielauflösung, Shared-Context-Begründung, Messvalidität,
neuen Konflikttests sowie Ressourcen-, Cancellation- und Retry-Fragen. Produkt- und Testcode
wurden nicht geändert; kein Commit, kein Push, kein Branchwechsel.

## Status

**Status:** Befunde vorhanden

Der Altbefund aus `review-code.6.md` ist in seiner wörtlichen Form geschlossen: Die Factory-Modus-Erfassung scannt nicht mehr in einer `BEGIN-IMMEDIATE`-Schreibtransaktion, und die Lastmessung
umgeht die Erfassung nicht mehr konstruktiv. Scan/Guard, Ein-Commit-Atomarität, Wiederanlauf im
Reconciliation-Lauf und Crash-Atomarität sind im Kern belastbar. Die erweiterte Lastmessung ist
intern konsistent und belegt im vorliegenden Artefakt die vollständige Abdeckung von Erfassung,
Korrektur und Verifikation.

Es ist jedoch ein neuer schwerwiegender struktureller Befund entstanden: Das neutrale Deferral
eines nicht erfassten Kontos ist für die mehrpassige Reconciliation sicher, verletzt aber die
Verträge der Einmalaufrufer Rebuild und Restore. Beide rufen `EnsureCapturedAsync` nur einmal auf und
überschreiben anschließend Aggregate/Salden, ohne zu wissen, dass ein Konto weiterhin ohne
jede gesicherte Evidenz ist. Die produktive Verdrahtung nutzt entgegen der Implementierungs-
annahme gerade den Factory-Modus; der unveränderte Shared-Context-Pfad schützt diese Aufrufer
nicht. Damit ist die zentrale Invariante „ohne dauerhaft gespeicherten Nachweis ändern Rebuild
und Restore nichts“ unter genau der adressierten Konfliktlast verletzbar.

## Prüfumfang

- `FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs` vollständig
  (Factory-/Shared-Modus, Capture-Scan, Guard-Persistierung, Deferral, Zielauflösung, Retry),
- `FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs` vollständig
  (Passstruktur, Korrekturset, Verifikation, Finalisierung, `AccountRemoved`),
- `FinanceManager.Infrastructure/Accounts/SqliteAccountRawReader.cs` und
  `FinanceManager.Infrastructure/Common/SqliteRetry.cs`,
- produktive Verdrahtung in `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`,
  `FinanceManager.Infrastructure/Backups/BackupService.cs`,
  `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`,
  `FinanceManager.Infrastructure/Setup/SetupImportService.cs` und
  `FinanceManager.Web/Services/RebuildAggregatesTaskExecutor.cs`,
- `FinanceManager.Tests/Architecture/AccountIntegrityDeferredTransactionGuardTests.cs`,
- `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationBaselineServiceTests.cs`
  inklusive der zwei neuen Konflikttests,
- `FinanceManager.Tests/Infrastructure/Aggregates/PostingAggregateServiceBaselineTests.cs`
  als evidence-before-overwrite-Referenz,
- `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityLoadMeasurementTests.cs` vollständig,
- finales Last-Artefakt `load-measurement-20261230-014013.json` programmgestützt geparst,
- einschlägige Planstellen zu Evidenz vor Überschreiben, F19 und dem absoluten 500-ms-Budget.

## Altbefundschließung

### Altbefund aus `review-code.6.md` (mittel): Capture scannte in der Schreibtransaktion und war im Lastnachweis umgangen — geschlossen

Der Factory-Modus öffnet den Kontoscan jetzt explizit als deferred Lesetransaktion auf der rohen
`SqliteConnection` (`AccountReconciliationBaselineService.cs:325-346`). Erst danach folgt eine
kurze Serializable-Schreibtransaktion mit Wiederlesen der Kontenzeile und Saldo-Text-Guard
(`AccountReconciliationBaselineService.cs:358-392`). Die alte Vollscan-in-`BEGIN IMMEDIATE`-Form
existiert im Factory-Pfad nicht mehr; der Shared-Pfad ist explizit separat und wird unten bewertet.

Die Lastmessung legt keine Protokollsätze mehr vorab an. `CapturePendingReconciliationAsync`
erzeugt nur noch leere Runs und erzwingt durch eine absichtliche Saldenbeschädigung echte
Korrekturen (`AccountIntegrityLoadMeasurementTests.cs:474-507`). Die Schreibprobe startet vor dem
Neustart (`AccountIntegrityLoadMeasurementTests.cs:125-132`), die Erfassungszähler werden hart
assertiert (`:214-222`). Im finalen Artefakt sind 40/40 Entries vorhanden und alle 40 liegen im
Probenfenster. Der zweite Teil des Altbefunds — konstruktive Umgehung der Erfassung — ist damit
ebenfalls geschlossen.

Diese Schließung betrifft den wörtlichen Altbefund. Sie schließt nicht die neue, unten beschriebene
Vertragsverletzung des Deferrals gegenüber Rebuild/Restore ein.

## Bewertung des Capture-Umbaus

### 1. Scan/Guard-Korrektheit und „frisch-stale“ Evidenz — für die Integritätskorrektheit tragfähig

Der deferred Scan liefert einen in sich konsistenten Snapshot von Kontenzeile, Bank-Postings und
Bank-Aggregaten. Die Persistierung prüft in der Schreibtransaktion erneut die Kontenzeile und
vergleicht den Saldo-Rohtext ordinal (`AccountReconciliationBaselineService.cs:376-387`). Wie bei
der Korrektur ist die Grundannahme nicht invariant: Saldoneutrale, ansonsten konsistente Änderungen
(etwa eine Datumsverschiebung zwischen Perioden ohne Summenänderung oder eine Lösch-/Neufügung mit
derselben Summe) können Postings/Aggregate verändern, ohne den Saldo-Text zu ändern. Der Guard kann
dann passieren, obwohl der Scan nicht mehr den jüngsten Zustand abbildet.

Für die Erfassung ist das dennoch unschädlich in dem hier relevanten Sinn:

- Der Scan-Snapshot war ein real existierender, transaktional konsistenter Vor-Korrektur-Zustand.
  Er wird nicht mit einem anderen Snapshot vermischt.
- Die Korrektur scannt jedes Konto vollständig neu und rechnet Saldo sowie Aggregate absolut aus
  dem dann aktuellen Bestand (`AccountReconciliationService.cs:386-412, 462-532`); sie verlässt
  sich nicht auf die Capture-Werte als Rechengrundlage.
- Die Domain erwartet ausdrücklich, dass `AppliedBalanceDelta` von der ursprünglichen
  Capture-`Difference` abweichen kann, wenn sich Postings zwischen Capture und Korrektur ändern
  (`AccountReconciliationEntry.cs:159-164`).
- Die Verifikation scannt ebenfalls frisch und vollständig (`AccountReconciliationService.cs:574-617`)
  und führt Divergenzen in eine weitere Passage zurück.

Die Evidenz kann in diesem Randfall also einen etwas älteren, aber kohärenten Vor-Zustand
dokumentieren. Das ist auditierbar und gefährdet weder die korrigierten Finanzdaten noch die
Konvergenz. Eine exaktere Sperre des gesamten Scan-Gegenstands ist für diese Protokollfunktion nicht
erforderlich. Kein Befund in dieser Teilfrage.

### 2. Atomarität: weiterhin genau ein Commit je Konto, kein Teileintrag bei Deferral

`AddCaptureRows` berechnet nur in-memory und fügt Entry plus Aggregatdetails demselben Context hinzu
(`AccountReconciliationBaselineService.cs:441-545`). Der Factory-Pfad speichert und committet sie
gemeinsam in `TryPersistCaptureAsync` (`:389-392`); der Shared-Pfad tut dasselbe in
`CaptureAccountInSingleTransactionAsync` (`:430-433`). Ein Deferral erfolgt vor dem ersten Insert
beziehungsweise vor dem Commit durch Guard-Rollback beziehungsweise neutrales Return ohne Persistenz
(`:383-387, 301-310`). Es gibt keinen partiell sichtbaren Entry ohne Details.

Die neue Deferral-Konflikttestweise prüft genau diese Abwesenheit von Partial-State
(`AccountReconciliationBaselineServiceTests.cs:560-565`). Prozessabbruch vor dem Commit hinterlässt
nichts, nach dem Commit alles; SQLite-Commit-Atomarität und Wiederaufnahme über fehlende Entries
sind unverändert. Cancellation ist in der Kontoschleife, den Versuchsschleifen und Delays verdrahtet.
Kein neuer Atomaritätsbefund.

### 3. Wiederanlauf in der Reconciliation — vorhanden und gegen vorzeitige Finalisierung abgesichert

Innerhalb des eigentlichen Abgleichs ist der Wiederanlauf real im Code vorhanden, nicht nur behauptet:

- Jede Passage ruft erneut `EnsureCapturedAsync` auf (`AccountReconciliationService.cs:134-140`).
- `CaptureCoreAsync` ermittelt bei jedem Aufruf erneut alle Konten und die bereits vorhandenen
  Entry-Account-Ids (`AccountReconciliationBaselineService.cs:164-178`) und versucht genau die
  Konten ohne Entry (`:180-187`).
- Die Verifikation sammelt vorhandene Konten ohne Entry ausdrücklich als `MissingAccounts`
  (`AccountReconciliationService.cs:566-570`). Dadurch ist die Verifikation nicht vollständig,
  selbst wenn keine Divergenz existiert.
- Die Finalisierung wiederholt den Vollständigkeits-Guard innerhalb ihrer Serializable-
  Abschlusstransaktion und rollt zurück, wenn ein vorhandenes Konto ohne Entry oder ein `Captured`
  Entry eines vorhandenen Kontos übrig ist (`AccountReconciliationService.cs:645-654`).

Ein Konto ohne Entry kann die Reconciliation daher nicht versehentlich als abgeschlossen
hinterlassen. Bei Dauerkonflikt endet der Lauf nach höchstens drei Passagen in sicherer Richtung als
fehlgeschlagen und kann beim nächsten Start fortgesetzt werden. Diese Aussage gilt jedoch nur für den
mehrpassigen Reconciliation-Service — nicht für die Einmalaufrufer Rebuild/Restore; siehe Befund 1.

### 4. `ResolveMissingTargetsAsync` und gelöschte Konten — fachlich korrekt, mit kleiner Testlücke

Der Umbau der Zielauflösung folgt demselben Scan/Guard-Muster. Ein Account, der beim Scan nicht mehr
existiert, wird nicht mehr künstlich mit Ziel 0 aufgelöst: `scan == null` beendet die Auflösung
neutral (`AccountReconciliationBaselineService.cs:621-625`); auch der Guard in der Schreibtransaktion
behandelt eine fehlende Kontenzeile als „nichts zu tun“, nicht als Konflikt und nicht als Ziel 0
(`:663-668`). Das ist fachlich korrekt: Für ein nicht mehr vorhandenes Konto ist keine Korrektur mehr
möglich oder nötig; ein Ziel 0 wäre eine falsche finanzielle Aussage.

Konsistent dazu zählt die Verifikation `Captured` Entries gelöschter Konten nicht als offene Entries
vorhandener Konten (`AccountReconciliationService.cs:569-572`), während die Finalisierung genau diese
Entries auf `AccountRemoved` setzt (`:656-659`). Das entspricht der Planzeile, wonach die
Abschlusstransaktion Sätze nicht mehr vorhandener Konten auf `AccountRemoved` setzt. Der bestehende
Service-Test belegt den Gesamtweg für ein nach der Capture gelöschtes Konto
(`AccountReconciliationServiceTests.cs:338-368`). Nicht dediziert testbedeckt ist der schmalere Fall
„E4-Entry ohne Ziel, Konto wird vor der späteren Zielauflösung gelöscht“; die Codekette ist dennoch
eindeutig. Randnotiz, kein Befund.

### 5. Shared-Context-Begründung — nicht stichhaltig und zudem für den Produktivpfad widerlegt

Die im Code und Implementierungsbericht verwendete Begründung, der Aufrufer halte im Shared-Context-
Modus ohnehin den Writer-Slot (`AccountReconciliationBaselineService.cs:263-270`), ist nicht
stichhaltig:

1. Der produktiv registrierte `IAccountReconciliationBaselineService` ist ausdrücklich der
   Factory-Modus (`ServiceCollectionExtensions.cs:167-174`). `BackupService.ApplyAsync` löst genau
   diesen Service auf und übergibt ihn an `SetupImportService` (`BackupService.cs:330-344`). Der
   produktive Restore nutzt damit nicht den Shared-Context-Pfad.
2. `PostingAggregateService.RebuildForUserAsync` ruft die Capture vor jeder eigenen Schreibhandlung
   auf (`PostingAggregateService.cs:149-153`); es gibt zu diesem Zeitpunkt keinen bereits vom
   Rebuild gehaltenen Writer-Slot. Auch `SetupImportService` ruft die erste Capture ausdrücklich vor
   `ClearUserDataAsync` und vor den eigentlichen Importmutationen auf (`SetupImportService.cs:233-237`).
3. Selbst wenn ein Aufrufer bereits eine Transaktion hielte, „joint“ der Shared-Pfad ihr nicht
   einfach: `CaptureAccountInSingleTransactionAsync` öffnet selbst `BeginTransactionAsync`
   (`AccountReconciliationBaselineService.cs:399-404`). Ein tatsächlich bereits offener
   EF-Transaktionskontext würde das eher scheitern lassen, als die Sperrfrage harmlos zu machen.

Damit ist die Shared-Context-Sonderbehandlung architektonisch unklar dokumentiert. Sie ist nach der
gefundenen Verdrahtung offenbar überwiegend ein Fallback/Direktkonstruktionspfad. Ich werte das nicht
als eigenständigen Produktionsbefund zusätzlich zu Befund 1, weil der produktive Schaden gerade durch
den Factory-Modus entsteht; die Begründung muss aber bei der Korrektur entweder präzisiert oder der
Modus entfernt/anders abgesichert werden. Die Testklasse `PostingAggregateServiceBaselineTests`
verstärkt die Irreführung: Sie behauptet, `new PostingAggregateService(sharedDb)` sei „the same
construction the productive restore path uses“ (`PostingAggregateServiceBaselineTests.cs:115-120`),
während die produktive DI-Verdrahtung den Factory-Baseline-Service injiziert beziehungsweise explizit
übergibt.

### 6. Ressourcen, Cancellation, Deadlock- und Retry-Risiko — unauffällig

- `ContextLease` disposed Factory-Contexts zuverlässig und den Shared-Context bewusst nicht
  (`AccountReconciliationBaselineService.cs:63-91`). Scan- und Schreibtransaktionen werden mit
  `await using` verwaltet; im Ausnahmefall rollt Dispose zurück.
- Die deferred Lesetransaktion nimmt in WAL keinen Writer-Slot; die Produktionsmigration stellt WAL
  bereit. Die anschließende Serializable-Schreibtransaktion ist kurz. Eine echte Deadlock-Kette
  zwischen beiden Transaktionen ist nicht erkennbar, weil sie sequenziell auf unterschiedlichen
  Contexts laufen und die Lesetransaktion vor der Schreibtransaktion endet.
- Die innere Konfliktschleife ist auf fünf Versuche mit 25–125 ms Gesamtbackoff begrenzt
  (`AccountReconciliationBaselineService.cs:286-313`). Der äußere Lock-Retry ist ebenfalls auf fünf
  Versuche mit 0,5–4 s begrenzt (`:682-696`). Im ungünstigsten Fall multiplizieren sich Scanversuche,
  bleiben aber endlich; es entsteht keine Endlosschleife.
- `ResolveMissingTargetOptimisticAsync` ist gleichartig begrenzt (`:616-640`).
- `TryResolveMissingTargetAsync` öffnet die kurze Schreibtransaktion ohne explizites
  `IsolationLevel.Serializable` (`AccountReconciliationBaselineService.cs:652`). Das ist asymmetrisch
  zum Capture-Persist, aber unter SQLite nicht sicherheitsentscheidend: Schreibzugriffe sind dort ohnehin
  seriell/Write-Lock-basiert, ein Snapshot- oder Lock-Konflikt würde als SQLite-Error 5/6 sichtbar und vom
  begrenzten äußeren Retry erneut versucht. Der Balance-Guard selbst bleibt wirksam. Eine explizite
  Angleichung wäre sauberer; kein Befund.
- Cancellation ist in den Schleifen und Delays verdrahtet; ein abgebrochener Lauf bleibt bewusst offen
  und wird fortgesetzt. Kein Ressourcen- oder Cancellation-Befund.

## Messvalidität der erweiterten Lastmessung

### Entfernung der Vorab-Protokollsätze

Die Entfernung ist sauber und ohne Vergleichbarkeitsnebenwirkung auf die vorherigen Monitor-Modi:
`CapturePendingReconciliationAsync` läuft erst nach `monitorDisabled`, `monitorWaiting` und
`monitorActive` (`AccountIntegrityLoadMeasurementTests.cs:104-124`). Die zusätzlichen 20.000 Postings
je Konto werden ebenfalls erst dann geseedet. Die paarweisen Modusvergleiche untereinander bleiben auf
derselben Datenbasis; für `reconciliationActive` gilt ohnehin die gleiche kopierte Messprozedur in
Baseline und Finalstand. Die künstliche +5-Saldenbeschädigung zwingt eine reale Korrektur je Konto
(`:483-490`), sodass nicht nur Erfassung, sondern auch Korrektur und anschließende Verifikation
tatsächlich durchlaufen werden.

### Assertions und Abdeckung

- `CaptureEntriesCreatedTotal == UserCount * AccountsPerUser` ist eine harte Vollzählung aller 40
  Konten (`AccountIntegrityLoadMeasurementTests.cs:219`).
- Die Fenster-Assertion verlangt mindestens die Hälfte im Probenfenster (`:220-222`). Das ist schwächer
  als „alle“, aber wirksam gegen das frühere vollständige Vorab-Einfügen. Im beurteilten Artefakt
  liegen tatsächlich 40/40 im Fenster, nicht nur 20.
- Die Probe startet vor dem Server-Neustart; im Artefakt beginnt das erste Sample um
  `01:39:24.732Z`, während der erste Running-Zustand erst um `01:39:27.084Z` beobachtet wird. Das
  letzte Probe-Sample liegt um `01:39:52.102Z`; die beobachtete Running-Dauer beträgt 25,018 s.
  Damit deckt die konkrete Messung die Ausführungszeit durchgehend ab.
- Die Zeitkorrelation ist teilweise redundant, weil die Probe konstruktiv bis zum Abschluss weiterläuft;
  sie ist dennoch nicht zirkulär: Ein verspäteter oder lückenhafter Probenstart vor der Capture würde
  Entries außerhalb des Fensters erzeugen. Für künftige Härtung wäre eine Assertion aller 40 statt der
  Hälfte oder ein expliziter Vergleich des ersten Probe-Zeitpunkts mit dem ersten Running-Zeitpunkt
  noch strenger. Das ist eine Restverbesserung, kein Befund.

### Artefakt `load-measurement-20261230-014013.json`

Programmgestützte Prüfung:

- Schreibprobe: **1276 Samples**, `SampleStartUtc`-Array ebenfalls 1276, monoton steigend,
  **Median 0,672 ms**, **P95 22,046 ms**, **Maximum 267,372 ms ≤ 500 ms**, **0 Busy-Timeout-Fehler**.
- `RunningObservedBeforeMeasurement=true`, `ObservedRunningDurationMs=25017,59`,
  `OverlappingPageSamples=76` bei geforderten 5, `WitnessSampleCount=790`,
  `CompletedWithinMeasurement=true`.
- `CaptureEntriesCreatedTotal=40`, `CaptureEntriesCreatedWithinProbeWindow=40`.
- Buchungen: `monitorDisabled` Median 50,36 ms / P95 67,38 ms; `monitorActive` Median 36,19 ms /
  P95 43,41 ms. Kein aktiver Monitor-Rückfall im selben Artefakt.
- Neustarts: Median 2265,39 ms über 5/5 Messungen.
- Alle untersuchten Sample-/Zeitarrays und Count-Felder sind intern konsistent.

Damit ist die Abdeckung **im vorliegenden Artefakt** vollständig: Die Runs starteten leer, alle 40
Capture-Entries entstanden im Probenfenster, die Beschädigung erzwang reale Korrekturen, und die
Verifikation war Voraussetzung für den beobachteten Abschluss. Die formale Back-to-back-Abnahme bleibt
dennoch ausstehend und wird durch diese Einzelmessung nicht ersetzt.

## Neuer Befund

### Befund 1 (hoch) — Neutrales Capture-Deferral bleibt für Rebuild/Restore unsichtbar und erlaubt Überschreiben ohne jede gesicherte Evidenz

**Befund:** Nach fünf Guard-Konflikten lässt der Factory-Capture das betroffene Konto vollständig
ohne Entry und meldet bewusst ein neutrales Ergebnis (`AccountReconciliationBaselineService.cs:301-310`).
`CaptureCoreAsync` prüft danach nicht, ob am Ende für jedes noch vorhandene Konto ein Entry existiert,
und gibt nur unlesbare Salden beziehungsweise nicht berechenbare Ziele zurück (`:180-199, 212-248`).
Das ist für den mehrpassigen `AccountReconciliationService` sicher, weil dieser fehlende Entries in
der nächsten Passage erneut erfasst und die Finalisierung blockiert. Rebuild und Restore sind aber
Einmalaufrufer:

- `PostingAggregateService.RebuildForUserAsync` ruft `EnsureCapturedAsync` genau einmal auf
  (`PostingAggregateService.cs:151-155`) und löscht unmittelbar danach set-basiert die vorhandenen
  Aggregatzeilen (`:167-173`), ohne eine fehlende Capture zu erkennen.
- `SetupImportService.ImportAsync` ruft die Capture einmal vor allen Datenänderungen auf
  (`SetupImportService.cs:233-237`) und fährt anschließend mit Marker, Löschen/Import und späterem
  Rebuild fort, ebenfalls ohne Vollständigkeitsantwort.
- `CaptureRestoredAsync` löscht den Restore-Marker am Ende unabhängig davon, ob Konflikt-Deferrals
  Entries fehlen (`AccountReconciliationBaselineService.cs:139-142, 233-245`).

Die produktive Verdrahtung verwendet dafür den betroffenen Factory-Modus: Die DI-Registrierung
erzeugt ausdrücklich die Factory-Variante (`ServiceCollectionExtensions.cs:167-174`), und
`BackupService.ApplyAsync` übergibt genau diese Instanz an den Restore (`BackupService.cs:335-344`).
Der Rebuild erhält dieselbe registrierte Instanz über Konstruktorinjektion. Der unveränderte
Shared-Context-Pfad ist daher keine Schutzantwort.

**Verletzte Invariante:** Interface und Plan verlangen nicht eine best-effort-Capture, sondern eine
Voraussetzung: „Without a durably stored evidence neither a rebuild nor a restore may change any
data“ (`IAccountReconciliationBaselineService.cs:3-7`). `plan.md:109` verlangt ebenfalls, dass ohne
gesicherten Nachweis weder Rebuild noch Restore etwas ändern; F19 und die bestehenden Tests legen
dasselbe Verhalten für Trigger- und Dauersperren fest (`AccountReconciliationBaselineServiceTests_Unreadable.cs:212-264`,
`PostingAggregateServiceBaselineTests.cs:162-207`). Ein Guard-Konflikt-Deferral ist funktional genau
„kein Nachweis gespeichert“, wird aber als Erfolg ohne Hinweis behandelt.

**Schadensszenario:** Während eines Rebuilds oder Restores schreibt ein paralleler Buchungs-/Importpfad
wiederholt auf dasselbe Konto. Nach fünf Konflikten bleibt das Konto ohne Entry. Der Rebuild löscht
dennoch seine Aggregate und rechnet sie neu; bei einem Konto mit unlesbarem Posting oder unlesbarem
Saldo fehlen zusätzlich die von der Capture abgeleiteten Schutzlisten `AccountsWithoutTarget` und
`AccountsWithUnreadableBalance`. Der Rebuild kann damit genau die in den Kommentaren von
`CaptureCoreAsync` beschriebene destruktive Reihenfolge wieder eröffnen: erst Aggregate löschen, dann
am unlesbaren Wert scheitern beziehungsweise einen ausgeschlossenen Fall nicht mehr ausschließen. Selbst
im erfolgreichen Fall werden Ausgangswerte überschrieben, ohne dass sie je protokolliert wurden — die
unveränderliche Beweisgrundlage des gesamten Features fehlt. Beim Restore wird zusätzlich der
Unterbrechungsmarker trotz fehlender Capture gelöscht, wodurch die korrekte `InterruptedRestore`/
`Restored`-Provenienz später verloren gehen kann.

**Einordnung:** Der Auslöser ist nebenläufigkeitsabhängig und erfordert wiederholte Konflikte in
mehreren Scanfenstern; es ist kein deterministischer Normalpfad. Die Konsequenz trifft jedoch die
zentrale Sicherheitsinvariante des Features und kann abgeleitete Daten zerstören sowie die
Wiederherstellungs-/Audit-Evidenz dauerhaft verlieren. Deshalb hoch statt nur diagnostisch mittel.

**Erwartete Korrektur:** Die Vollständigkeit der Capture muss wieder ein erzwingbarer Vertrag werden.
Zum Beispiel:

- `EnsureCapturedAsync`/`CaptureRestoredAsync` wiederholen fehlende Konten innerhalb desselben Aufrufs
  kontrolliert und werfen nach begrenzten Versuchen eine eindeutige Capture-incomplete-Exception; oder
- das Ergebnis erhält eine explizite Liste nicht erfasster Konten, und Rebuild/Restore müssen bei
  nichtleerer Liste vor jeder Mutation abbrechen, während der Reconciliation-Service die bekannte
  nächste Passage nutzen darf; oder
- eine gleichwertige modusbezogene Trennung, bei der Einmalaufrufer niemals mit fehlender Evidenz
  fortfahren können.

Der Restore-Marker darf erst nach nachgewiesener Capture-Vollständigkeit gelöscht werden. Ergänzend
sind Tests gegen die produktive Factory-Verdrahtung erforderlich: Dauerkonflikt während Rebuild und
Restore muss nachweisen, dass keine Aggregate/Salden/Importdaten verändert werden und die Wiederholung
nach Ende der Schreiblast vollständig gelingt. Die falsche Test-/Kommentarannahme zum produktiven
Shared-Context-Pfad ist zu korrigieren.

## Bewertung der neuen Konflikttests und des erweiterten Guards

### Konflikttests

Die beiden neuen Tests sind aussagekräftig als reale SQLite-/WAL-Nebenläufigkeitstests:

- Der Exactly-once-Test erzwingt eine kontinuierliche Schreibfolge während eines 20.000-Posting-Scans,
  wartet auf eine tatsächlich geloggte Guard-Kollision und prüft anschließend genau einen vollständigen
  Entry sowie Idempotenz (`AccountReconciliationBaselineServiceTests.cs:475-522`).
- Der Deferral-Test hält die Schreibfolge bis zum beobachteten Fünf-Konflikt-Deferral aufrecht, prüft
  das vollständige Fehlen von Entry und Details sowie die vollständige Wiederaufnahme im nächsten
  Capture-Aufruf (`:532-573`).

Sie sind probabilistisch, weil weder Scan noch Writer exakt synchronisiert werden. Die Wahrscheinlichkeit
eines Nichtüberlappens ist bei 20.000 Zeilen und einem etwa millisekündlichen Schreibintervall sehr
gering; die Tests sind daher als belastbare Concurrency-Härtung akzeptabel. Sie bleiben aber keine
deterministische Injektion des exakten Guard-Renners. Zwei fachliche Einschränkungen sind zu benennen:

- Der Writer setzt zufälligen Hex-Text statt eines parsebaren, aggregat- und postingkonsistenten
  Saldos. Für die Guard-Triggerung ist das ausreichend; es ist aber keine echte konsistente Buchung.
- Die saldeneutrale Kompositionsänderung bleibt weiterhin ohne dedizierten Test. Angesichts der oben
  bewerteten Neu-scannden Korrektur und Verifikation ist das eine Restlücke, kein Befund.

### Erweiterter Guard-Test

`BaselineCapture_ShouldOpenScanTransactionsAsDeferred` pinnt exakt ein deferred Scan-Öffnen, das
Fehlen von `BeginTransactionAsync(ct)` im Scan sowie die strukturelle Trennung `ScanAccountForCaptureAsync`
+ `TryPersistCaptureAsync` ohne Schreibtransaktion in `CaptureAccountAsync`
(`AccountIntegrityDeferredTransactionGuardTests.cs:72-110`). Das ist gegen Rückfall in die alte
Sperrklasse wirksam. Der Test ist quelltextbasiert und daher notgedrungen syntaktisch empfindlich; im
gegebenen Zweck als Architektur-Guard akzeptabel. Er prüft nicht den neuen Vollständigkeitsvertrag von
Rebuild/Restore und kann Befund 1 folglich nicht entdecken.

## Tests und Prüfhandlungen dieser Review-Sitzung

| Lauf / Prüfung | Ergebnis | Bemerkung |
|---|---:|---|
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter "FullyQualifiedName~AccountReconciliationBaselineServiceTests\|FullyQualifiedName~AccountIntegrityDeferredTransactionGuardTests\|FullyQualifiedName~AccountReconciliationServiceTests_Recovery"` | **23/23 grün**, Exit 0, 2 min 51 s | Baseline inklusive Konflikttests, Unreadable-Teilmenge wegen Namensfilter, Guard, Recovery |
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter "FullyQualifiedName~PostingAggregateServiceBaselineTests"` | **7/7 grün**, Exit 0, ca. 15 s | bestehende evidence-before-rebuild-Tests; sie nutzen jedoch den Shared-Fallback und decken Befund 1 nicht ab |
| Vollständige Quellsichtung Capture/Reconciliation/Verifikation/Finalisierung | abgeschlossen | siehe Bewertungsabschnitte |
| Programmgestütztes Parsen von `load-measurement-20261230-014013.json` | abgeschlossen | Werte oben; Arrays/Zähler konsistent |
| Sichtung Produktivverdrahtung DI/Restore/Rebuild | abgeschlossen | Grundlage von Befund 1 |

Es wurden bewusst kein voller Lastlauf, keine Gesamtsuite und keine formale Abnahme gestartet. Ein
erster Testaufruf mit VSTest-`--logger` war mit der Microsoft.Testing.Platform des Projekts
inkompatibel und wurde ohne Testausführung verworfen; die oben genannten beiden Läufe sind die
verwertbaren Nachweise.

## Restlücken und unbewiesene Punkte

- Die formale erneute Abnahme der Tasks 175/178 kann **nicht** starten, solange Befund 1 offen ist.
- Der exakte Guard-Race zwischen Scan und Wiederlesen bleibt probabilistisch statt deterministisch
  injiziert; die saldeneutrale Aggregat-Kompositionsänderung hat keinen dedizierten Exaktheitstest.
- `plan.md:206` beschreibt weiterhin die alte Capture-Form „Schreibtransaktion öffnen, lesen,
  schreiben“. Inhaltlich wurde diese Vorgabe durch die spätere Verhungerungskorrektur überholt;
  die Diskrepanz sollte in der Implementierungsdokumentation bereinigt werden.
- Die Shared-Context-Existenzberechtigung und ihre tatsächliche Verwendung sind unklar dokumentiert;
  entweder präzise begründen und absichern oder entfernen.
- Die Fenster-Assertion der Capture-Messung verlangt zukünftig nur die Hälfte der Entries; das
  vorliegende Artefakt übererfüllt sie mit 40/40, aber eine strengere Assertion wäre robuster.
- Der gemessene Datenbestand bleibt synthetisch; sehr große echte Einzelkonten und die endgültige
  Zielplattform bleiben unbewiesen.
- `Unexpected` bei erschöpften Passagen ohne anderen Fehler bleibt diagnostisch ungenau (unveränderte
  Randnotiz aus der Vorprüfung).

**Einordnung für die weitere Abnahme:** Erst nach Schließung von Befund 1 und einem erneuten
fokussierten Nachweis der produktiven Rebuild-/Restore-Pfade kann die formale erneute Abnahme der
Tasks 175/178 sinnvoll starten. Die Lastmessung selbst ist für den Capture-Umbau bereits belastbar,
ersetzt aber weiterhin nicht die geforderte frische Back-to-back-Baseline.
