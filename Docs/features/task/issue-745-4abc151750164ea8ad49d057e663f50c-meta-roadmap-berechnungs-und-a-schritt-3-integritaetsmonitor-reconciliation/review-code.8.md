# Code-Review des Capture-Vollständigkeitsvertrags und der Restore-Wiederanlaufkette

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Ergänzung der
begrenzten Capture-Vollständigkeitsrunden, des expliziten `AccountsMissingCapture`-Vertrags,
der Capture-incomplete-Abbrüche in Rebuild/Restore und der verschärften Restore-Marker-Semantik.
Dieses Review ersetzt die vorherige Kopie dieser Datei; die früheren Durchgänge bleiben als
`review-code.1.md` bis `review-code.7.md` archiviert. Produkt- und Testcode wurden nicht geändert;
kein Commit, kein Push, kein Branchwechsel. Dies ist kein Gatter und keine Gesamtabnahme.

## Status

**Status:** Befunde vorhanden

Der hohe Altbefund aus `review-code.7.md` ist in seinem zentralen Schadensszenario — dem
späteren Überschreiben von Salden/Aggregaten ohne jede dauerhaft gespeicherte Evidenz —
strukturell geschlossen: Rebuild und Restore werten die Capture-Vollständigkeit jetzt aus,
der finale Rebuild kann bei nachgewiesener Unvollständigkeit nicht mehr starten, und der
Restore-Marker bleibt im Konfliktfall erhalten. Die Wiederanlaufkette über Re-Enqueue nach
jedem Restore-Ende und über den Anwendungsstart ist vorhanden.

Die Korrektur ist aber nicht vollständig sauber vertraglich abgesichert: Die zweite Capture-Stelle
des Imports liegt notwendigerweise erst nach den meisten Importmutationen. Der dort mögliche
Abbruch ist daher kein „keine Daten wurden geändert“-Abbruch, obwohl genau diese Aussage in der
neuen Exception steht und unlokalisiert im UI/API-Fehler landet. Zusätzlich fehlt gerade für diese
zweite, zustandsbehaftete Abbruchkette der end-to-end-nahe Nachweis; die neuen Tests belegen nur
die erste Import-Capture sowie die isolierte Markerlogik. Deshalb können die formalen erneuten
Abnahmen der Tasks 175/178 noch nicht starten.

## Prüfumfang

- `FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs` vollständig:
  Bootstrap, Vollständigkeitsrunden, Freshness-Abfragen, Factory-/Shared-Modus, Guard-Persist,
  Target-Resolution, Restore-Marker, Retry/Cancellation.
- `FinanceManager.Application/Accounts/AccountBaselineCaptureResult.cs`,
  `AccountBaselineCaptureIncompleteException.cs` und `IAccountReconciliationBaselineService.cs`.
- Rebuild-Kette: `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`,
  `FinanceManager.Web/Services/RebuildAggregatesTaskExecutor.cs`.
- Import-/Restore-Kette: `FinanceManager.Infrastructure/Setup/SetupImportService.cs` mit beiden
  Capture-Stellen, Protokollimport und finalem Rebuild; `FinanceManager.Infrastructure/Backups/BackupService.cs`
  einschließlich Fehlerumwandlung und Re-Enqueue; `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs`.
- Reconciliation-Wiederanlauf und Finalisierungs-Guard in
  `FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs`; Rohleser in
  `SqliteAccountRawReader.cs`; Bounded Retry in `SqliteRetry.cs`.
- Produktive Verdrahtung in `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`.
- Neue Tests `FinanceManager.Tests/Infrastructure/Accounts/AccountBaselineCaptureCompletenessTests.cs`
  vollständig; Recovery-Tests und Architektur-Guard; bestehende Restore-Interruption-Tests stichprobenartig.
- Alle produktiven Aufrufstellen von `EnsureCapturedAsync`/`CaptureRestoredAsync` per Volltextsuche
  über `FinanceManager.Application`, `FinanceManager.Infrastructure`, `FinanceManager.Web` und die Testprojekte.

## Altbefundschließung

### Altbefund aus `review-code.7.md` (hoch): neutrales Capture-Deferral blieb für Rebuild/Restore unsichtbar — im Überschreibungskern geschlossen

#### 1. Expliziter Vollständigkeitsvertrag im Baseline-Service

`CaptureCoreAsync` führt jetzt bis zu drei Vollständigkeitsrunden durch
(`AccountReconciliationBaselineService.cs:170-242`). Konto- und Entry-Bestand werden zu Beginn
jeder Runde frisch gelesen (`:190-204`) und nach den Capture-Versuchen erneut frisch gelesen
(`:224-237`). Ein Konto, das nach fünf Guard-Konflikten deferriert wurde (`:367-379`), wird dadurch
im selben Aufruf erneut versucht. Erst was nach allen Runden fehlt, landet als explizite Liste in
`AccountBaselineCaptureResult.AccountsMissingCapture` (`:243-246, 311`; Vertrag in
`AccountBaselineCaptureResult.cs:11-19`). Der Interface-Vertrag benennt die Pflicht der Einmalaufrufer
ausdrücklich (`IAccountReconciliationBaselineService.cs:24-29`).

Damit ist das frühere unsichtbare neutrale Deferral beseitigt: Es bleibt für die mehrpassige
Reconciliation zulässig, ist jetzt aber für Einmalaufrufer sichtbar.

#### 2. Rebuild-Kette

`PostingAggregateService.RebuildForUserAsync` wertet `AccountsMissingCapture` unmittelbar nach
`EnsureCapturedAsync` aus (`PostingAggregateService.cs:162-166`). Der Wurf erfolgt vor der ersten
eigenen Rebuild-Mutation: Scope-Lesen beginnt erst danach (`:171-179`), die erste destruktive Aktion
ist das set-basierte Aggregatlöschen in `:182-187`. Die produktive DI-Kette injiziert die
Factory-Baseline (`ServiceCollectionExtensions.cs:167-174`); der optionale Shared-Fallback ist nicht
der produktive Pfad. Diese Kette ist geschlossen.

Restriktion: Zwischen der letzten Vollständigkeitsabfrage und dem späteren Scope-/Postings-Lesen
besteht kein globaler Schreibschutz gegen normale Buchungs-/Kontoneuanlage. Ein exakt in diesem
Fenster neu entstehendes, sofort bebuchtes Konto kann theoretisch ohne Entry in den Rebuild-Scope
gelangen. Das ist ein sehr schmales Restrisiko des optimistischen Modells, aber nicht der konkrete
Altbefund; siehe Restlücken.

#### 3. Erste Import-Capture

`SetupImportService` ruft `EnsureCapturedAsync` vor dem Restore-Marker, vor `ClearUserDataAsync`
und vor allen Importwrites auf (`SetupImportService.cs:236-249` versus Marker `:255-268`,
Löschen `:270-281`). Bei Unvollständigkeit wird geworfen, bevor irgendeine Restore-Mutation beginnt.
Diese erste Importkette ist vollständig geschlossen und durch den neuen Test belegt.

#### 4. Zweite Import-Capture und finaler Rebuild

Die zweite Capture erfolgt nach dem Protokollimport und vor dem finalen Aggregat-Rebuild
(`SetupImportService.cs:1756-1787`). Bei nichtleerer `AccountsMissingCapture` wird in `:1774-1778`
geworfen; der Rebuild in `:1780-1787` startet dann nicht. Damit kann der finale Rebuild keine
bisher unevidenceden wiederhergestellten Konten mehr überschreiben. Das ist die für den Altbefund
sicherheitsrelevante Schutzstelle.

Zugleich ist die Implementierungsbehauptung „jeweils vor der ersten eigenen Mutation“ für diese
zweite Stelle nicht wörtlich wahr: Bis dahin wurden Marker, Löschung und Importdaten bereits
geschrieben. Das ist nach dem bestehenden Restore-Unterbrechungsmodell grundsätzlich vorgesehen —
ein großer Restore wird bewusst nicht in einer einzigen Schreibtransaktion ausgeführt —, es ist aber
kein unveränderter Zustand. Diese Präzisierung ist Gegenstand von Befund 1, weil Exception- und
Nutzerbotschaft den Zustand falsch beschreiben.

#### 5. Marker- und Wiederanlaufkette

`CaptureRestoredAsync` löscht `RestoreStartedUtc` nur noch bei vollständiger Capture
(`AccountReconciliationBaselineService.cs:283-304`); bei Unvollständigkeit bleibt der Marker mit
ausdrücklicher Warnung erhalten (`:305-308`). Dadurch erfassen spätere `EnsureCapturedAsync`-Läufe
fehlende Konten mit `InterruptedRestore`-Provenienz, weil die Provenienz aus dem gesetzten Marker
abgeleitet wird (`:157-165, 540-543`).

Der Wiederanlauf ist real vorhanden:

- `BackupService.ApplyAsync` ruft im `finally` nach Erfolg, Importfehler und Cancellation
  `ReenqueueOpenReconciliationAsync` auf (`BackupService.cs:381-388`); die Methode enqueuet genau
  dann, wenn ein nicht abgeschlossener Run besteht, mit `allowDuplicate: false` (`:398-422`).
- `SchemaPatcher` enqueuet bei jedem Anwendungsstart alle nicht abgeschlossenen Runs
  (`SchemaPatcher.cs:76, 144-169`).
- Der Reconciliation-Service erfasst fehlende Konten in jeder Passage erneut
  (`AccountReconciliationService.cs:134-140`), lässt Missing-Accounts in der Verifikation nicht
  als vollständig durchgehen (`:566-572`) und wiederholt den Vollständigkeits-Guard in der
  Abschlusstransaktion (`:645-654`).

Ein harter Prozessabbruch vor dem `finally` bleibt durch den Startpfad abgedeckt. Ein Marker kann
dauerhaft am Run stehen bleiben, ist aber nach Plan-/Notifier-Semantik ein historisches
Unterbrechungsmerkmal: Die Abschlussbenachrichtigung hängt genau daran den Restore-Hinweis an
(`AccountReconciliationNotifier.cs:247-250`). Er steuert nicht die Queue; diese orientiert sich am
Run-Status. Es entsteht daher weder eine Endlosschleife noch ein Dauer-Reenqueue im laufenden Prozess.

**Gesamturteil zum Altbefund:** Das konkrete Schadensszenario „späteres Überschreiben ohne jede
gesicherte Evidenz“ ist für Rebuild und beide relevanten Restore-Capture-Positionen strukturell
geschlossen. Die Schließung ist jedoch ein Unterbrechungsmodell, kein wörtlich mutationsfreier
Restore-Abbruch an der zweiten Capture-Stelle. Diese Unterscheidung ist fachlich zulässig, muss aber
korrekt vertragt, getestet und dem Nutzer erklärt werden; daran bestehen die neuen Befunde.

## Bewertung des Vollständigkeitsdesigns

### 1. Drei Runden sind als begrenztes Fail-closed-Design tragfähig

Die drei Runden mit 500 ms und 2000 ms Zwischenpause sind willkürlich gewählt, aber fachlich
vertretbar: Der konfliktfreie Normalfall hat keinen Mehraufwand über eine zusätzliche
Vollständigkeitsabfrage hinaus; transiente Konflikte erhalten zwei echte Wiederholungen; dauerhafte
Konflikte enden nicht in einer Schleife, sondern fail-closed in einer wiederholbaren Operation.
Zusammen mit den fünf inneren Guard-Versuchen entstehen höchstens etwa 15 Scan/Persist-Zyklen je
betroffenem Konto innerhalb eines Capture-Aufrufs. Das ist bei großen Konten spürbar, aber endlich
und sichtbar geloggt. Eine absolute Vollständigkeitsgarantie kann kein begrenztes optimistisches
Verfahren geben; entscheidend ist, dass der misslungene Fall nicht mehr fortfährt. Das ist erreicht.

### 2. Freshness-Logik ist konservativ und im Kern korrekt

- Gleichzeitig gelöschte Konten fallen aus der Missing-Menge, wenn sie bei der Frischabfrage nicht
  mehr existieren; die Capture selbst behandelt fehlende Zeilen ebenfalls neutral
  (`AccountReconciliationBaselineService.cs:355-360, 446-452`).
- Gleichzeitig neu erzeugte Konten werden in der nächsten Runde erfasst, wenn sie vor deren
  Frischabfrage sichtbar sind. Werden sie erst in der letzten Runde sichtbar, führen sie zu einer
  konservativen Unvollständigkeit statt zu einem unbehandelten Erfolg.
- Bereits erfasste Konten werden über `capturedIds` nicht erneut bearbeitet (`:200-213`).

Die verbleibende kleine Lücke ist nicht die Rundlogik selbst, sondern das fehlende atomare
Schließen gegen spätere Normalschreiber vor der ersten Überschreibmutation des Rebuilds.

### 3. `AccountsMissingCapture` wird an allen vorhandenen Produktivaufrufern ausgewertet

Volltextsuche ergab nur diese Produktivaufrufer:

- `AccountReconciliationService.RunAsync` (`AccountReconciliationService.cs:139`) ignoriert das
  Ergebnis bewusst; die mehrpassige Verifikation/Finalisierung prüft fehlende Entries unabhängig.
  Das ist vertragsgemäß.
- `PostingAggregateService.RebuildForUserAsync` (`PostingAggregateService.cs:162-166`) bricht ab.
- `SetupImportService` an der Pre-Capture (`SetupImportService.cs:245-249`) und an der
  Restored-Capture (`:1774-1778`) bricht ab.

Es gibt keinen weiteren unangepassten Produktivaufrufer des Baseline-Service. `SchemaPatcher` ruft
nur `EnsureBootstrapAsync`, nicht die Capture.

### 4. Unterbrechungszustand des Imports ist fachlich nur mit klarer Nutzerführung sicher

Wenn die zweite Capture unvollständig bleibt, ist der Datenimport bereits weitgehend gelaufen; nur
der finale Rebuild fehlt. Die Reconciliation kann fehlende Bankkonten später erfassen und ihre
Bank-Aggregate reparieren, sie ersetzt aber nicht den vollständigen benutzerweiten Rebuild für
Kontakt-, Sparplan- und Wertpapier-Aggregate: Der Rohleser der Reconciliation liest ausschließlich
`PostingKind.Bank` (`SqliteAccountRawReader.cs:17-23, 102-124, 169-213`). Das ist im bestehenden
Unterbrechungsmodell grundsätzlich akzeptabel, weil der Restore als fehlgeschlagen gemeldet und
wiederholt werden soll; zusätzlich kann der Startpatch später fehlende Nicht-Bank-Valuta-Aggregate
erkennen und einen Rebuild einstellen (`SchemaPatcher.cs:78-123`). Es ist jedoch nicht zutreffend,
diesen Zustand als „keine Daten geändert“ zu verkaufen oder allein durch die Reconciliation als
vollständig abgeschlossen zu beschreiben.

### 5. Exception-Ort und Fehlerübersetzung

`AccountBaselineCaptureIncompleteException` liegt fachlich sinnvoll in `FinanceManager.Application`:
Sie ist ein schichtübergreifender Use-Case-Vertrag ohne Infrastrukturabhängigkeit, trägt nur User-Id
und Anzahl, keine Beträge/Kontonamen/Rohwerte (`AccountBaselineCaptureIncompleteException.cs:1-35`).

Sie wird nicht vollständig verschluckt: Der Rebuild-Executor protokolliert und zeigt die Message
(`RebuildAggregatesTaskExecutor.cs:75-79`); `BackupService` wandelt sie wie andere Importfehler in
`BackupApplyResult.ImportFailed` um (`BackupService.cs:351-361`); Controller und Restore-Executor
geben diese Message weiter (`BackupsController.cs:269-278`,
`BackupRestoreTaskExecutor.cs:108-112, 124-128`). Genau diese unveränderte Weitergabe macht den
falschen und technischen Nachrichtentext zum Produktverhalten.

### 6. Ressourcen, Cancellation, Deadlock-/Starvation-Risiken

Keine neuen Befunde:

- Context-Leases, Scan- und Schreibtransaktionen werden mit `await using` verwaltet; Factory-Contexts
  werden disposed, Shared-Contexts bewusst nicht (`AccountReconciliationBaselineService.cs:69-97`).
- Die Rundendelays und inneren Guard-Delays erhalten den Cancellation-Token (`:183-188, 352-383`).
- Auch die SQLite-Lock-Retries sind begrenzt und cancellation-aware (`:752-775`).
- Deferred Scans nehmen im WAL keinen Writer-Slot; die Schreibtransaktionen sind kurz. Es ist keine
  neue Deadlock-Kette erkennbar. Die Gesamtdauer ist bei Dauerkonflikt hoch, aber endlich.

## Neue Befunde

### Befund 1 (mittel) — Der Capture-incomplete-Restorefehler beschreibt den tatsächlichen Datenzustand falsch und ist als Nutzerfehler ungeeignet

**Befund:** `AccountBaselineCaptureIncompleteException` enthält fest verdrahtet den englischen Satz
„No data was changed; retry the operation …“ (`AccountBaselineCaptureIncompleteException.cs:19-21`).
Das stimmt bestenfalls teilweise für die erste Import-Capture und den Rebuild — und selbst dort nur
für Finanzdaten, nicht zwingend für bereits persistierte Protokollzeilen anderer Konten. Für die
zweite Import-Capture ist es eindeutig falsch: An dieser Stelle wurden der Restore-Marker gesetzt,
bestehende Daten ersetzt und Backup-Daten importiert (`SetupImportService.cs:255-281` und die
folgenden Importschritte bis `:1760`). Der Abbruch verhindert nur den finalen Rebuild
(`:1774-1787`).

Die Message wird unverändert sichtbar:

- synchrones Restore-API: `Err_Backup_ImportFailed` mit `result.Message` (`BackupsController.cs:269-278`),
- Hintergrund-Restore: Fehlermeldung aus `result.Message` bzw. `ex.Message`
  (`BackupRestoreTaskExecutor.cs:108-112, 124-128`),
- Rebuild-Hintergrundtask: `ex.Message` direkt im Fortschritt (`RebuildAggregatesTaskExecutor.cs:75-79`).

Damit sieht ein deutscher Anwender einen englischen, technischen Satz mit „baseline capture“,
„protocol entry“ und „sustained concurrent writes“, der zusätzlich behauptet, es seien keine Daten
verändert worden, obwohl ein Restore bereits Finanzdaten ersetzt haben kann. Das verletzt die
fachliche Transparenz des Unterbrechungsmodells und die Projektregel lokalisiert gepflegter UI-Texte.
Es gefährdet nicht die Evidenzinvariante selbst, wohl aber die sichere Bedienbarkeit einer
hochwirksamen Restore-Aktion: Der Nutzer kann annehmen, sein alter Bestand sei unverändert, während
bereits Backup-Daten stehen und abgeleitete Daten fehlen.

**Erwartete Korrektur:** Den technischen Fehler von der Nutzerbotschaft trennen. Die Exception darf
eine neutrale technische Diagnose tragen; UI/API müssen einen lokalisierten, zustandswahren Text
ausgeben. Für die zweite Capture-Stelle muss dieser etwa lauten: Die Wiederherstellung wurde wegen
anhaltend parallel laufender Schreibvorgänge vor dem abschließenden Neuaufbau unterbrochen; bereits
übernommene Daten bleiben erhalten, der offene Abgleich wird fortgesetzt, und die Wiederherstellung
soll nach Ende der parallelen Vorgänge erneut gestartet werden. Für die erste Capture/ den Rebuild
darf weiterhin eine echte „keine Finanzdaten geändert“-Aussage verwendet werden. Idealerweise trägt
das Ergebnis eine maschinelle Unterscheidung der Abbruchstelle statt nur eine freie Message.

### Befund 2 (niedrig) — Gerade die zweite Capture-Abbruchkette des Imports ist nicht end-to-end abgesichert

**Befund:** Die drei neuen Completeness-Tests sind für ihre jeweilige Einzelbehauptung wertvoll,
decken aber nicht die kritischste neue Zustandskette ab:

1. `RebuildForUserAsync_ShouldAbortBeforeAnyMutation_WhenCaptureStaysIncomplete` belegt den
   Rebuild-Abbruch vor dem Aggregatlöschen und die erfolgreiche Wiederholung
   (`AccountBaselineCaptureCompletenessTests.cs:221-287`).
2. `ImportAsync_ShouldAbortBeforeAnyMutation_WhenCaptureStaysIncomplete` erzeugt den Dauerkonflikt
   bereits vor der ersten Import-Capture und belegt daher nur den mutationsfreien Pre-Capture-Pfad
   (`:289-344`).
3. `CaptureRestoredAsync_ShouldKeepRestoreMarker_WhenCaptureStaysIncomplete` ruft
   `CaptureRestoredAsync` direkt und prüft Marker/Provenienz isoliert (`:346-399`).

Es fehlt der Test, bei dem die erste Capture erfolgreich ist, der Import bereits Daten ersetzt hat
und erst `CaptureRestoredAsync` unvollständig bleibt. Nur dieser Test kann die tatsächlich neue
Kette belegen: kein finaler Rebuild, Restore-Marker gesetzt, `ImportFailed`/Task-Failure korrekt,
Re-Enqueue erfolgt, spätere Reconciliation erfasst fehlende Konten mit `InterruptedRestore`, und die
Nutzerbotschaft beschreibt den Zwischenzustand zutreffend. Da genau diese Kette jetzt Befund 1
auslöst und mehrere Infrastrukturteile kombiniert, ist die fehlende Abdeckung ein relevanter, wenn
auch gegenüber Befund 1 nachgeordneter Befund.

**Erwartete Korrektur:** Ein Test gegen die produktive Factory-Verdrahtung mit einem Backup, das
mindestens ein Konto importiert. Der Konflikt-Writer darf erst nach der ersten Capture wirksam werden
beziehungsweise muss alle nach dem Import vorhandenen Konten fortlaufend ändern. Erwartungen:
`AccountBaselineCaptureIncompleteException` beziehungsweise `ImportFailed`, kein Aufruf/Erfolg des
finalen Rebuilds, Importdaten als dokumentierter Unterbrechungszustand vorhanden, Marker gesetzt,
Re-Enqueue erfolgt, Wiederanlauf vollständig.

## Bewertung der neuen Tests und probabilistisches Risiko

Die Tests sind fachlich deutlich stärker als reine Mock-Prüfungen, weil sie ein reales dateibasiertes
SQLite im WAL-Modus, 20.000 Postings und einen echten Dauerwriter auf eigener Verbindung verwenden.
Der Writer erzeugt parsebare, eindeutige Saldenänderungen im Millisekundentakt
(`AccountBaselineCaptureCompletenessTests.cs:175-213`). Dadurch ist die Wahrscheinlichkeit sehr hoch,
dass alle Scan/Guard-Fenster tatsächlich kollidieren; der erfolgreiche Lauf in dieser Review zeigt
die Praktikabilität.

Das Risiko bleibt nicht null:

- Es ist keine deterministische Injektion des Guard-Renners. Auf einem stark verzögerten oder
  ungewöhnlich schnellen System kann theoretisch ein Capture-Fenster ohne Zwischenschreiben bleiben.
- Die Tests stoppen den Writer nicht in einem `finally`; bei einer frühen Assert- oder Infrastruktur-
  Störung kann der Hintergrundwriter bis zur Testabbruch-Cancellation weiterlaufen und Cleanup/Tempdir-
  Löschung erschweren.
- Jeder Dauerkonflikttest kostet durch 20.000 Postings und mehrere Runden spürbare Sekunden. Das ist
  für drei gezielte Regressionstests vertretbar, sollte aber nicht ungebremst vervielfacht werden.

Insgesamt: als Concurrency-Härtung aussagekräftig und akzeptabel, aber kein Ersatz für die fehlende
zweite Import-Kette und keine deterministische Race-Fixierung.

## Tests und Prüfhandlungen dieser Review-Sitzung

| Lauf / Prüfung | Ergebnis | Bemerkung |
|---|---:|---|
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore --filter "FullyQualifiedName~AccountBaselineCaptureCompletenessTests\|FullyQualifiedName~AccountReconciliationServiceTests_Recovery\|FullyQualifiedName~AccountIntegrityDeferredTransactionGuardTests"` | **9/9 grün**, Exit 0, 31,4 s | 3 neue Completeness-Tests, 2 Recovery-Tests, 4 Guard-Tests |
| `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-restore --filter "FullyQualifiedName~AccountReconciliationStartupTests"` | **3/3 grün**, Exit 0, 1 min 14 s | Bootstrap-/Start- und Reenqueue-Verhalten |
| Volltextsuche aller Baseline-Capture-Aufrufer | abgeschlossen | keine weiteren Produktivaufrufer gefunden |
| Vollständige Quellsichtung der Capture-/Rebuild-/Restore-/Markerkette | abgeschlossen | siehe Bewertung und Befunde |

Ein erster Testaufruf mit VSTest-`--logger` war mit der Microsoft.Testing.Platform des Projekts
inkompatibel und wurde ohne Testausführung verworfen; die beiden obigen Läufe sind die verwertbaren
Nachweise. Es wurde bewusst kein voller Lastlauf und keine Gesamtsuite gestartet.

## Restlücken und unbewiesene Punkte

- Die formale erneute Abnahme der Tasks 175/178 kann **nicht** starten, solange Befund 1 und die
  fehlende zweite Import-Testkette offen sind.
- Das optimistische Capture-Modell schließt Normalschreiber nicht atomar aus. Ein sehr schmales
  Restfenster zwischen letzter Vollständigkeitsabfrage und Rebuild-Scope kann ein gerade neu
  entstehendes, sofort bebuchtes Konto ohne Entry in den Rebuild bringen. Praktisch klein, aber als
  theoretische Invariantenlücke zu benennen.
- Der Architektur-Guard enthält weiterhin den überholten Kommentar, der Shared-Mode-Aufrufer halte
  bereits den Writer-Slot für die gesamte Operation (`AccountIntegrityDeferredTransactionGuardTests.cs:77-80`).
  Der korrigierte Produktkommentar sagt zutreffend, dass der produktive DI-Pfad die Factory-Variante
  nutzt und der Shared-Modus nur Direktkonstruktion/Caller-Transaktionsfälle abdeckt
  (`AccountReconciliationBaselineService.cs:48-58`). Dokumentationsrest, kein Produktbefund.
- Die Anzahl von drei Vollständigkeitsrunden und die Delays 500/2000 ms sind plausibel, aber nicht
  aus Messungen abgeleitet. Das ist wegen des fail-closed-Verhaltens akzeptabel.
- Der gemessene Datenbestand bleibt synthetisch; die endgültige Back-to-back-Abnahme der Lastziele
  bleibt dem formalen Schritt vorbehalten.
- Die saldeneutrale Kompositionsänderung bleibt eine bekannte, zuvor akzeptierte Restlücke der
  Guard-Exaktheit; Neu-scanende Korrektur und Verifikation begrenzen ihre Wirkung.

**Einordnung für die weitere Abnahme:** Der schwere Altbefund ist im Kern geschlossen, aber die
neue Abbruchsemantik muss zustandswahr und lokalisiert kommuniziert sowie an der zweiten
Import-Capture end-to-end belegt werden. Erst danach ist die formale erneute Abnahme der Tasks
175/178 sinnvoll startbar.
