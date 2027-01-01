# Code-Review der zustandswahren Capture-Abbruchmeldung und der zweiten Import-Abbruchkette

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Einführung von
`AccountBaselineCaptureAbortStage`, des maschinenlesbaren `BackupApplyResult.ErrorCode`, der
lokalisierten Abbruchtexte und des neuen markeraktivierten Regressionstests für die zweite
Import-Capture. Dieses Review ersetzt die vorherige Kopie dieser Datei; die früheren Durchgänge
bleiben als `review-code.1.md` bis `review-code.8.md` archiviert. Produkt- und Testcode wurden
nicht geändert; kein Commit, kein Push, kein Branchwechsel. Dies ist kein Gatter und keine
Gesamtabnahme.

## Status

**Status:** Befunde vorhanden

Die direkte zweite Import-Capture ist deutlich besser abgesichert als in `review-code.8.md`:
Sie trägt jetzt maschinell lesbar `AfterDataImport`, der Hintergrund-Restore und die erste UI-Auswertung
können daraus einen lokalisierten, im Regelfall zutreffenden Text auflösen, und der neue Test belegt
die zustandsbehaftete Kette vom erfolgreichen Pre-Capture über importierte Daten bis zum Abbruch vor
dem finalen Rebuild. Der niedrige Testbefund aus `.8` ist für diese direkte Kette weitgehend
geschlossen.

Der mittlere Altbefund ist dagegen noch nicht vollständig geschlossen. Die Abbruchstufe wird an der
inneren Rebuild-Wurfstelle weiterhin kontextblind als `BeforeDataChanges` erzeugt. Wird genau dieser
finale, in einen Restore eingebettete Rebuild wegen eines neu hinzukommenden Kontos capture-incomplete,
meldet der Restore erneut „keine Daten geändert“, obwohl der Bestand bereits ersetzt und das Backup
importiert wurde. Zusätzlich bleibt die technische englische `ex.Message` im `message`-Feld der
synchronen Legacy-Restore-API sichtbar. Schließlich ist der benannte `BR_*`-Altbefund real: Die
Fortschrittstexte des Hintergrund-Restores werden über den Pages-Localizer aufgelöst, liegen aber in
einer anderen Ressourcendatei; Schlüsselnamen wie `BR_Start` erreichen dadurch die Statusanzeige.
Dieser Fehler ist pre-existing, betrifft aber den hier geprüften Hintergrund-Wiederherstellungspfad.

Die formale erneute Abnahme der Tasks 175/178 sollte daher noch nicht starten.

## Prüfumfang

- `FinanceManager.Application/Accounts/AccountBaselineCaptureAbortStage.cs` und
  `AccountBaselineCaptureIncompleteException.cs` einschließlich technischer Message und
  `RestoreErrorCode`.
- Wurfstellen in `FinanceManager.Infrastructure/Setup/SetupImportService.cs` und
  `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`.
- Transport über `FinanceManager.Application/Backups/IBackupService.cs`,
  `FinanceManager.Infrastructure/Backups/BackupService.cs`,
  `FinanceManager.Web/Controllers/BackupsController.cs`, `FinanceManager.Shared/ApiClient.cs`,
  `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` und
  `FinanceManager.Web/ViewModels/Setup/SetupBackupsViewModel.cs`.
- Hintergrundpfade in `FinanceManager.Web/Services/BackupRestoreTaskExecutor.cs` und
  `FinanceManager.Web/Services/RebuildAggregatesTaskExecutor.cs` sowie der Statusanzeige in
  `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor`.
- Die neuen Schlüssel in `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx` und
  `Pages.en.resx`; Gegenprobe mit den vorhandenen
  `Resources/Services/BackupRestoreTaskExecutor.*.resx` und dem speziellen
  `PagesStringLocalizer`.
- Enum-Absicherung in `FinanceManager.Tests/Architecture/EnumCoverageTests.cs`.
- Vollständige Sichtung von
  `FinanceManager.Tests/Infrastructure/Accounts/AccountBaselineCaptureCompletenessTests.cs`,
  insbesondere des neuen markeraktivierten Writers und des Tests
  `ImportAsync_ShouldAbortBeforeFinalRebuild_WhenRestoredCaptureStaysIncomplete`.
- Bestehende Backup-/Wiederanlauftests in
  `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationRestoreInterruptionTests.cs`.
- Volltextsuche nach weiteren produktiven Aufrufern von `RebuildForUserAsync`,
  `SetupImportService` und `Backups_ApplyAsync` sowie nach allen Verwendungen der neuen
  Fehlercodes.

## Altbefundschließung

### Altbefund 1 aus `review-code.8.md` (mittel): falsche und unlokalisierte Zustandsaussage — nur teilweise geschlossen

#### Was jetzt korrekt ist

1. **Die Abbruchstelle ist grundsätzlich maschinell lesbar.** Das neue Enum
   `AccountBaselineCaptureAbortStage` unterscheidet `BeforeDataChanges` und `AfterDataImport`
   (`AccountBaselineCaptureAbortStage.cs:10-25`). Die Exception trägt die Stufe als `AbortStage`
   und leitet daraus einen stabilen `RestoreErrorCode` ab
   (`AccountBaselineCaptureIncompleteException.cs:24-35, 52-65`).

2. **Die direkten Wurfstellen des Imports sind jetzt zutreffend.** Die Pre-Capture wirft mit
   `BeforeDataChanges`, bevor Restore-Marker, `ClearUserDataAsync` oder Importwrites laufen
   (`SetupImportService.cs:236-249` gegenüber `:255-281`). Die Post-Import-Capture wirft mit
   `AfterDataImport`, bevor der finale Rebuild startet (`SetupImportService.cs:1763-1787`).
   Die technische Message behauptet im zweiten Fall nicht mehr, es seien keine Daten geändert
   worden (`AccountBaselineCaptureIncompleteException.cs:32-35`).

3. **Der Transport des Codes ist für die direkte Kette vorhanden.** `BackupApplyResult` besitzt
   jetzt `ErrorCode` (`IBackupService.cs:20-29`); `BackupService` übernimmt
   `captureEx.RestoreErrorCode` (`BackupService.cs:351-368`); der Controller schreibt ihn in
   `ApiErrorDto.code` (`BackupsController.cs:269-278`); `ApiClient` liest `code` als
   `LastErrorCode` (`ApiClient.cs:100-108`), und `BaseViewModel.SetError` ersetzt die technische
   Nachricht durch eine Pages-Ressource, wenn der Schlüssel existiert
   (`BaseViewModel.cs:98-113`). Der konkrete Backup-ViewModel-Pfad übergibt genau diese beiden
   Werte (`SetupBackupsViewModel.cs:290-293`).

4. **Die Hintergrundpfade nutzen die neuen Schlüssel.** `BackupRestoreTaskExecutor` löst
   `result.ErrorCode` bevorzugt über den Pages-Localizer auf (`BackupRestoreTaskExecutor.cs:108-125`),
   und `RebuildAggregatesTaskExecutor` behandelt die Capture-Exception gesondert mit
   `Err_Rebuild_AbortedBeforeChanges` (`RebuildAggregatesTaskExecutor.cs:75-85`).

5. **Die neuen Ressourcen existieren neutral, deutsch und englisch** an parallel positionierten
   Schlüsseln (`Pages.resx:4078-4086`, `Pages.de.resx:4078-4086`,
   `Pages.en.resx:4078-4086`). Deutsch und Englisch sind inhaltlich äquivalent, enthalten keine
   Kontonamen, IDs, Salden oder technischen Rohwerte und nennen jeweils den nächsten Schritt.
   Für die direkte `AfterDataImport`-Wurfstelle ist der Text fachlich zutreffend: bereits
   übernommene Backup-Daten bleiben bestehen, abgeleitete Daten fehlen noch, der Kontoabgleich
   läuft weiter, und der Nutzer soll die Wiederherstellung später erneut starten.

#### Warum der Befund trotzdem nicht vollständig geschlossen ist

Die Korrektur betrachtet die Wurfstelle, aber nicht den äußeren Operationszustand. Der finale
Rebuild des Imports ist derselbe produktive `PostingAggregateService.RebuildForUserAsync` wie der
eigenständig vom Nutzer gestartete Rebuild (`SetupImportService.cs:1780-1787`). Er beginnt erneut
mit `EnsureCapturedAsync` und wirft bei Unvollständigkeit hartcodiert
`AccountBaselineCaptureAbortStage.BeforeDataChanges` (`PostingAggregateService.cs:152-166`).
Diese Bewertung stimmt nur für den eigenständigen Rebuild und für die Import-Pre-Capture.

Im eingebetteten Restore ist sie falsch: Zu diesem Zeitpunkt hat der Import bereits den alten
Bestand ersetzt und Backup-Daten geschrieben. Ein konkretes Szenario ist die bekannte kleine
Race-Lücke des optimistischen Modells: Die Post-Import-Capture ist vollständig; unmittelbar danach
entsteht parallel ein neues Konto, das bis zum Ende der begrenzten Capture-Runden des finalen
Rebuilds dauerhaft schreibkonfliktbehaftet bleibt und daher keinen Protokolleintrag erhält. Der finale Rebuild bricht dann zwar
korrekt vor seiner ersten eigenen Mutation ab, aber der Restore als Gesamtoperation hat bereits
mutiert. `BackupService` übernimmt den inneren `RestoreErrorCode` unverändert
(`BackupService.cs:364-367`), sodass Controller und Hintergrundpfad
`Err_Backup_RestoreAbortedBeforeChanges` auswählen und der Nutzer erneut die falsche Zusicherung
„keine Daten verändert“ sieht.

Hinzu kommt eine zweite, zwar weniger schwere, aber reale Unschärfe: Auch vor der ersten Mutation
von Rebuild oder Restore kann die Capture bereits Protokolleinträge anderer Konten dauerhaft
geschrieben haben. Der neue Test mit genau einem Konto belegt nur den Sonderfall, dass keine
Evidence entsteht (`AccountBaselineCaptureCompletenessTests.cs:264-271` und `:321-329`). Bei
mehreren Konten kann ein Teil erfolgreich erfasst werden, während ein dauerkonfliktbehaftetes Konto
fehlt. Die Formulierung „Es wurden keine Daten verändert“ ist daher wörtlich zu breit. Die in
`.8` geforderte zulässige Aussage war eine echte „keine Finanzdaten geändert“-Aussage; die jetzigen
Texte sagen unqualifiziert „keine Daten“. Präzise wäre etwa: Konten, Buchungen und abgeleitete
Auswertungsdaten wurden nicht verändert; allenfalls interne Abgleichsnachweise wurden ergänzt.

Schließlich bleibt die synchrone Legacy-API ein unlokalisierter Pfad: `BackupService` legt die
englische technische `ex.Message` in `BackupApplyResult.Message` (`BackupService.cs:357-368`), und
`MapApplyResult` gibt sie auch bei vorhandenem `ErrorCode` als `ApiErrorDto.message` zurück
(`BackupsController.cs:269-278`). `ApiErrorDto.message` ist aber ausdrücklich als human-readable,
zur Anzeige bestimmte Nachricht deklariert (`ApiErrorDto.cs:7-10`). Die erste Blazor-UI benutzt
diesen synchronen Endpunkt derzeit nicht — Volltextsuche findet außer Client-Deklaration keinen
produktiven `Backups_ApplyAsync`-Aufrufer — und MCP reiht ebenfalls nur den Hintergrundtask ein.
Trotzdem erhält jeder direkte API-Nutzer des dokumentierten Endpunkts `POST
api/setup/backups/{id}/apply` weiterhin die englische technische Diagnose im anzuzeigenden
Nachrichtenfeld. Der Code macht die Antwort maschinell korrigierbar, lokalisiert sie aber nicht.

**Einordnung:** Der zentrale direkte Fall aus `.8` ist korrigiert, der Vertrag aber noch nicht
geschlossen wahr. Die Stufe muss im Restore-Kontext des finalen Rebuilds als `AfterDataImport`
übersetzt oder kontextabhängig erzeugt werden; die „Before“-Texte sollten auf Finanz-/Auswertungsdaten
präzisiert werden; die synchrone API darf die technische englische Diagnose nicht als
anzeigbare `message` ausliefern.

### Altbefund 2 aus `review-code.8.md` (niedrig): zweite Import-Capture nicht end-to-end getestet — für die direkte Kette im Kern geschlossen

Der neue Test `ImportAsync_ShouldAbortBeforeFinalRebuild_WhenRestoredCaptureStaysIncomplete`
(`AccountBaselineCaptureCompletenessTests.cs:517-615`) deckt jetzt die wesentliche Zustandskette ab:

- Der Writer startet erst, wenn `RestoreStartedUtc` sichtbar ist (`:434-445`). Der Marker wird erst
  nach erfolgreicher Pre-Capture gesetzt, daher bleibt die erste Capture bewusst ungestört.
- Danach schreibt der Writer auf eigener SQLite-Verbindung in einer engen Schleife parsebare,
  eindeutige Saldenwerte auf die Konten (`:447-458`). Das ist keine bloße Mock-Erwartung, sondern
  echte gleichzeitige Schreiblast.
- Das Backup enthält ein Konto mit 20.000 Postings (`:467-515`), wodurch das Scanfenster der
  Post-Import-Capture deutlich größer ist als die Schreibkadenz.
- Der Test prüft `AfterDataImport`, den passenden `RestoreErrorCode`, das Fehlen der falschen
  „No data was changed“-Aussage, das Überleben der importierten Daten, das Nichtvorhandensein von
  Aggregaten, das Fehlen eines Eintrags für das importierte Konto und den erhaltenen Restore-Marker
  (`:567-591`).
- Anschließend belegt er den Wiederanlauf mit `InterruptedRestore`-Provenienz und eine vollständig
  erfolgreiche Wiederholung inklusive Aggregaten und gelöschtem Marker (`:593-614`).

Die Diagnostik des Writers ist sinnvoll verbessert: `MarkerSeen`, `WriteCount` und ein etwaiger
Writer-Fehler werden in den Assert-Meldungen ausgegeben (`:401-465`). Dadurch wäre ein still
verhungernder Nebenläufer analysierbar.

Restriktionen: Der Test ruft `SetupImportService` direkt und damit nicht `BackupService.ApplyAsync`;
`ImportFailed`, `ErrorCode`-Transport und das konkrete Re-enqueue werden nicht im selben Test
belegt. Die generische Re-enqueue-Pflicht bei Importfehlern ist jedoch bereits backup-level durch
`Restore_ShouldCaptureRemainingAccounts_WhenImportFails` abgesichert
(`AccountReconciliationRestoreInterruptionTests.cs:256-376`). Außerdem bleibt der Writer wie bei
den anderen Concurrency-Tests probabilistisch; er ist stark, aber keine deterministische Injektion
eines Guard-Renners. Für den ursprünglich benannten zweiten Capture-Pfad ist die Abdeckung gleichwohl
ausreichend, sodass dieser Altbefund nicht mehr als eigener offener Befund geführt wird.

## Neue und verbleibende Befunde

### Befund 1 (mittel) — Der Restore kann im finalen eingebetteten Rebuild weiterhin fälschlich „keine Daten geändert“ melden; die synchrone API liefert zusätzlich die technische englische Message als Anzeigetext

**Befund:** Wie im Altbefundsteil dargestellt, erzeugt `PostingAggregateService` den Capture-Abbruch
immer als `BeforeDataChanges` (`PostingAggregateService.cs:162-166`), auch wenn derselbe Rebuild als
letzter Schritt eines bereits mutierten Imports läuft (`SetupImportService.cs:1780-1787`). Die Stufe
wird dann ohne Kontextkorrektur zu `Err_Backup_RestoreAbortedBeforeChanges` transportiert
(`BackupService.cs:364-367`, `BackupsController.cs:277`,
`BackupRestoreTaskExecutor.cs:113-124`). Die zugehörige Ressource sagt ausdrücklich, es seien keine
Daten verändert worden (`Pages.de.resx:4078-4080`, `Pages.en.resx:4078-4080`).

Dieselbe Textaussage ist zusätzlich schon im Before-Pfad zu breit, weil erfolgreich geschriebene
Reconciliation-Protokolleinträge persistierte Daten sind. Die API verschärft die Problematik:
`ApiErrorDto.message` enthält im synchronen Legacy-Pfad weiterhin die englische technische
`ex.Message`, obwohl das Feld als anzeigbare human-readable Nachricht deklariert ist
(`ApiErrorDto.cs:7-10`, `BackupsController.cs:277`, `BackupService.cs:367`).

**Auswirkung:** In einer hochwirksamen Restore-Situation kann der Nutzer erneut eine falsche
Zusicherung über den Datenbestand erhalten. Die Integritätsschutzfunktion selbst (kein Rebuild ohne
Evidence) bleibt wirksam; die Bedien- und Wiederherstellungsentscheidung ist aber unsicher. Ein
direkter API-Nutzer des synchronen Endpunkts sieht außerdem weiterhin unlokalisierten englischen
Techniktext.

**Erwartete Korrektur:** Die äußere Restore-Operation muss die Abbruchstufe kontextwahr bestimmen.
Naheliegend ist, eine Capture-Exception aus dem finalen Rebuild im `SetupImportService` als
`AfterDataImport` weiterzugeben beziehungsweise dem Rebuild/der Capture einen expliziten
Operationskontext zu geben. Die Before-Ressourcen sollten auf nicht veränderte Finanz- und
Auswertungsdaten präzisiert werden. Die synchrone API soll serverseitig lokalisiert antworten,
eine neutrale nicht zur Anzeige bestimmte Diagnose klar von `message` trennen oder zumindest bei
bekanntem Code keinen technischen Rohtext als `message` ausliefern. Für den eingebetteten
Final-Rebuild-Abbruch ist ein regressionswerter Test erforderlich; die Controller-/Executor-
Codeauflösung sollte ebenfalls testiert statt nur inspiziert werden.

### Befund 2 (niedrig, pre-existing aber im Schritt-3-Pfad wirksam) — Die `BR_*`-Ressourcen des Hintergrund-Restores werden über den falschen Localizer aufgelöst und erscheinen als Schlüsselnamen

**Befund:** Der vom Implementierer benannte Altbefund ist real. `BackupRestoreTaskExecutor` verlangt
einen `IStringLocalizer<Pages>` (`BackupRestoreTaskExecutor.cs:38-42`) und ruft damit
`BR_NoBackupId`, `BR_InvalidPayload`, `BR_Start`, `BR_ApplyFailed`, `BR_Completed` und
`BR_Canceled` ab (`:57-60, 72-81, 88, 122-134`). Der registrierte `PagesStringLocalizer` liest
ausschließlich den ResourceManager des Pages-Markertyps (`CoreServicesExtensions.cs:62-63`,
`PagesStringLocalizer.cs:18-41`). In `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` fehlen diese
`BR_*`-Schlüssel; sie liegen stattdessen in
`Resources/Services/BackupRestoreTaskExecutor.de.resx:7-12` und
`...en.resx:7-12`.

Die kompilierten Ressourcen bestätigen die Trennung: Die neuen
`Err_Backup_Restore*`-Schlüssel sind in `FinanceManager.Web.Pages*.resources` enthalten, `BR_Start`
nicht; umgekehrt ist `BR_Start` in
`FinanceManager.Web.Resources.Services.BackupRestoreTaskExecutor.*.resources` enthalten. Da
`LocalizedString.Value` bei `ResourceNotFound` gleich dem Schlüssel ist, zeigt die Statusanzeige die
Schlüssel unverändert an (`BackgroundTaskStatusPanel.razor:234-237`).

**Einordnung:** Vergleich mit `HEAD` zeigt, dass sowohl der Pages-Localizer im Konstruktor als auch
die separaten Service-Ressourcen bereits vor diesem Schritt bestanden; der Fehler ist also nicht
durch Schritt 3 entstanden. Er ist aber nicht unverbunden: Schritt 3 ändert genau diesen Executor,
und der Hintergrund-Restore ist der produktive Pfad, dessen Unterbrechung die Reconciliation
fortsetzt. Die neue Capture-Fehlermeldung selbst ist davon nicht betroffen, weil ihre Schlüssel in
Pages liegen; Start-, Abbruch-, Abschluss- und generische Fallback-Texte des Restores sind jedoch
sichtbar betroffen.

**Erwartete Korrektur:** Entweder den Executor auf den zu seiner Ressource passenden
`IStringLocalizer<BackupRestoreTaskExecutor>` umstellen oder die `BR_*`-Texte in Pages verschieben
und die toten Service-Ressourcen konsolidieren. Die Entscheidung sollte mit dem bestehenden Muster
der übrigen Task-Executor vereinheitlicht und durch einen kleinen Lokalisierungstest abgesichert
werden. Weil der Fehler pre-existing ist, kann der Projektinhaber ihn gesondert als Folgeissue
freigeben; innerhalb dieses Reviews bleibt er wegen des betroffenen Schritt-3-Hintergrundpfads ein
sichtbarer Befund.

## Bewertung der weiteren Korrekturen

### EnumCoverage

`EnumCoverageTests` enthält `AccountBaselineCaptureAbortStage` mit exakt den beiden Mitgliedern
`BeforeDataChanges` und `AfterDataImport` (`EnumCoverageTests.cs:710-713`). Das erfüllt die
Projektregel. Die übrigen neuen Reconciliation-Enums sind ebenfalls weiterhin erfasst.

### Testqualität des markeraktivierten Writers

Der neue Writer ist fachlich richtig konstruiert: Die Markerabfrage erfolgt auf derselben eigenen
Verbindung vor der eigentlichen Schreibschleife; die Pre-Capture ist damit strukturell ausgenommen.
Die Werte sind parsebar und eindeutig, sodass der Guard eine echte Saldenänderung erkennen kann.
Die Writer-Diagnostik ist besser als ein reines Timeout. Zwei Schwächen bleiben als Testrestriktion,
nicht als Produktbefund: Die Aktivierung ist nicht deterministisch auf die Post-Import-Capture
punktgenau — der Writer kann schon während des Imports schreiben — und der Writer wird nicht in einem
`finally` gestoppt. Beides ist für diesen Regressionstest vertretbar, weil das Ergebnis den Abbruch
und den Datenstand direkt assertiert.

### Keine weiteren Produktivaufrufer

Die Volltextsuche findet produktiv nur den Hintergrund-Rebuild als direkten
`RebuildForUserAsync`-Aufrufer sowie den eingebetteten Aufruf im Import. `SetupImportService` wird
produktiv über `BackupService` und `AutoInitializationService` verwendet. MCP stellt den Restore nur
als Hintergrundtask in die Warteschlange; es gibt keinen synchronen MCP-Restore. Der synchrone
Legacy-Endpunkt existiert weiterhin, wird aber von der ersten Blazor-Oberfläche derzeit nicht
verwendet.

## Tests und Prüfhandlungen dieser Review-Sitzung

| Lauf / Prüfung | Ergebnis | Bemerkung |
|---|---:|---|
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore --filter "FullyQualifiedName~AccountBaselineCaptureCompletenessTests"` | **4/4 grün**, Exit 0, 44,4 s | alle vier Capture-Completeness-Tests einschließlich des neuen zweiten Import-Pfads |
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore --filter "FullyQualifiedName~FinanceManager.Tests.Architecture\|FullyQualifiedName~FinanceManager.Tests.Common.EnumCoverageTests\|FullyQualifiedName~FinanceManager.Tests.Web.RazorRootAbsolutePathTests"` | **80/80 grün**, Exit 0, 1,4 s | Architektur-/Ressourcen-Guards, EnumCoverage und Root-Path-Guard |
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore --filter "FullyQualifiedName~AccountReconciliationRestoreInterruptionTests\|FullyQualifiedName~AccountReconciliationBackupRestoreTests\|FullyQualifiedName~SetupBackupsViewModelTests"` | **20/20 grün**, Exit 0, 18,1 s | Fokussuite zu Restore-Unterbrechung, Protokoll-Backup und Backup-ViewModel |
| Volltextsuche nach Capture-/Rebuild-/Restore-Aufrufern und Fehlercode-Verwendungen | abgeschlossen | keine weiteren produktiven Direktaufrufer gefunden; synchrone Legacy-API manuell bewertet |
| Ressourcen- und Compiled-Resource-Gegenprobe | abgeschlossen | neue `Err_*`-Schlüssel in Pages-Ressourcen vorhanden; `BR_*` nur in Service-Ressourcen |
| Build | implizit erfolgreich | alle drei Testläufe kompilierten die beteiligten Projekte; nur bestehende Warnungen, keine Fehler |

Es wurden bewusst keine vollständige Unit-/Integrations-/E2E-Gesamtsuite und keine Lastmessung
gestartet; diese bleiben der formalen Abnahme vorbehalten.

## Restlücken und unbewiesene Punkte

- Die formale erneute Abnahme der Tasks 175/178 kann nach diesem Stand **nicht** starten, solange
  Befund 1 nicht korrigiert ist; die Einordnung des pre-existing Befunds 2 als Follow-up oder als
  Bestandteil dieses Schritts bedarf der Projektentscheidung.
- Der Transport `BackupApplyResult.ErrorCode` → Controller → `ApiClient.LastErrorCode` → lokalisierte
  UI ist inspiziert, aber nicht durch einen eigenen Test belegt. Ebenso fehlt ein Executor- oder
  Controller-Test, der die tatsächlich sichtbare lokalisierte Nachricht prüft.
- Die neuen drei `Err_*`-Schlüssel sind nicht Teil der Required-Key-Liste des vorhandenen
  `AccountReconciliationResourceTests`; ihre Existenz wurde hier manuell/binär geprüft, ist aber
  nicht dauerhaft guard-geschützt.
- Das optimistische Capture-Modell schließt Normalschreiber weiterhin nicht atomar aus. Die bereits
  früher benannte sehr kleine Lücke zwischen letzter Vollständigkeitsabfrage und Rebuild-Scope bleibt
  bestehen; der neue Befund betrifft gerade die falsche Zustandsmeldung, wenn diese Lücke im
  eingebetteten Rebuild sichtbar wird.
- Der Concurrency-Writer bleibt probabilistisch. Er ist für die Regression stark genug, ersetzt aber
  keine deterministische Injektion des Guard-Renners.
- Die AutoInitialization protokolliert Importfehler nur und setzt mit der nächsten Datei fort. Sie ist
  kein Nutzerpfad im Sinne des Befunds, aber operativ sollte ein Capture-incomplete-Abbruch dort bei
  einer späteren Härtung bewusst behandelt werden.

**Einordnung für die weitere Abnahme:** Die direkte zweite Import-Capture ist erheblich verbessert
und der neue Test ist belastbar. Die Korrektur ist jedoch noch nicht geschlossen zustandswahr, weil
der eingebettete finale Rebuild die Restore-Historie des Vorgangs nicht kennt und die synchrone API
weiterhin technischen Rohtext als Anzeigenachricht ausliefert. Zusätzlich ist der reale, pre-existing
`BR_*`-Lokalisierungsfehler im betroffenen Hintergrundpfad zu beheben oder ausdrücklich als
Follow-up freizugeben.
