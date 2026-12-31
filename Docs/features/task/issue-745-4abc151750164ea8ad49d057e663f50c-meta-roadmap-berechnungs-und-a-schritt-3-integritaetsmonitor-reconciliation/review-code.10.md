# Code-Review der Restore-Fehlerlokalisierung und Executor-Ressourcenkorrektur

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Korrektur der beiden
Befunde aus `review-code.9.md`: kontextwahre `AfterDataImport`-Weitergabe des eingebetteten
Final-Rebuild-Abbruchs, serverseitige Auflösung der synchronen Restore-Fehlermeldung, präzisierte
Zustandstexte sowie Umstellung der `BR_*`-/`BK_*`-/`CL_*`-Executor auf eigene Localizer-Typen.
Dieses Review ersetzt die vorherige Kopie dieser Datei; die früheren Durchgänge bleiben als
`review-code.1.md` bis `review-code.9.md` archiviert. Produkt- und Testcode wurden nicht geändert;
kein Commit, kein Push, kein Branchwechsel. Dies ist kein Gatter und keine Gesamtabnahme.

## Status

**Status:** Befunde vorhanden

Die beiden Hauptfehler aus `review-code.9.md` sind in ihrem technischen Kern deutlich verbessert:
Der eingebettete Final-Rebuild-Abbruch erreicht die Restore-Grenze jetzt als `AfterDataImport`,
die synchrone Legacy-API liefert für die bekannten maschinenlesbaren Codes keine rohe englische
Techniknachricht mehr als `ApiErrorDto.message`, und die Executor-Fortschrittstexte werden über den
jeweils eigenen Ressourcenbasisnamen aufgelöst. Die gezielten Tests sind grün.

Die Schließung ist aber noch nicht vollständig sauber: Der Kontextwrap im `SetupImportService`
verwirft die ursprüngliche Exception samt Inner-Stack, die präzisierten Before-Texte enthalten
weiterhin eine unqualifizierte und in sich widersprüchliche „bevor Daten verändert wurden“-Aussage,
und der neue Executor-Lokalisierungsguard erfasst parametrisierte Schlüsselaufrufe nicht vollständig.
Alle drei Punkte sind klein und lokal korrigierbar, sollten aber vor dem Start der aufwendigen
formalen erneuten Abnahme der Tasks 175/178 noch geschlossen werden.

Die formale erneute Abnahme 175/178 sollte daher **noch nicht** starten.

## Prüfumfang

- `FinanceManager.Infrastructure/Setup/SetupImportService.cs`, insbesondere die Post-Import-Capture,
  den eingebetteten Final-Rebuild und den neuen Catch-/Rethrow-Block.
- `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` als innerer Erzeuger der
  kontextblinden `BeforeDataChanges`-Capture-Exception.
- `FinanceManager.Application/Accounts/AccountBaselineCaptureIncompleteException.cs` und den
  `RestoreErrorCode`-Transport über `FinanceManager.Infrastructure/Backups/BackupService.cs`.
- `FinanceManager.Web/Controllers/BackupsController.cs` mit `MapApplyResult` und
  `ResolveImportFailedMessage` sowie die Controller-Ressourcen de/en.
- `FinanceManager.Web/Services/BackupRestoreTaskExecutor.cs`,
  `BookingTaskExecutor.cs`, `ClassificationTaskExecutor.cs` und zum Vergleich
  `RebuildAggregatesTaskExecutor.cs`, `DemoDataTaskExecutor.cs` und
  `FinanceManager.Application/BackgroundTaskRunner.cs`.
- Die Ressourcen `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx`,
  `Resources/Controllers/Controller.de.resx`, `Controller.en.resx` sowie alle
  `Resources/Services/*TaskExecutor.de/en.resx` der drei geänderten Executor.
- Volltextsuche nach verbliebenen `BR_*`-, `BK_*`- und `CL_*`-Konsumenten und nach den entfernten
  Pages-Duplikaten.
- Die neuen Tests `AccountBaselineCaptureCompletenessTests` (Final-Rebuild-Substitution),
  `FinanceManager.Tests/Web/Services/TaskExecutorLocalizationTests.cs` und
  `FinanceManager.Tests/Web/BackupsControllerApplyErrorTests.cs`.
- MCP-/Hintergrundpfad über `FinanceManager.Web/Mcp/Tools/FmAdminBackupsTool.cs` und
  `BackupRestoreTaskExecutor`; kein synchroner MCP-Restore.

## Altbefundschließung

### Altbefund 1 aus `review-code.9.md` (mittel): eingebetteter Final-Rebuild und rohe API-Nachricht — im Kern geschlossen, mit zwei Restmängeln

#### Was jetzt korrekt ist

1. **Der eingebettete Final-Rebuild wird kontextwahr nach außen geführt.** Der Import fängt nur
   `AccountBaselineCaptureIncompleteException` um den eigentlichen Rebuild-Aufruf
   (`SetupImportService.cs:1782-1800`) und erzeugt daraus eine neue Exception mit
   `AccountBaselineCaptureAbortStage.AfterDataImport` (`:1799`). Das ist der richtige äußere
   Operationszustand: Die Backup-Daten wurden bereits übernommen, nur der abgeleitete Datenaufbau
   fehlt noch.

2. **Der Catch ist spezifisch genug.** Er ummantelt nicht generell alle Exceptions, sondern nur den
   bekannten Capture-Abbruchtyp. Der produktive `PostingAggregateService` wirft diesen Typ nur vor
   seiner ersten eigenen Mutation in der Capture-Invariante (`PostingAggregateService.cs:162-166`);
   die Übersetzung des äußeren Restore-Kontextes ändert daher nichts an der Tatsache, dass der Rebuild
   selbst noch nicht mutiert hat. Der direkte Post-Import-Abbruch wird bereits zutreffend vor dem
   `try` als `AfterDataImport` erzeugt (`SetupImportService.cs:1774-1778`) und nicht versehentlich
   doppelt ummantelt.

3. **Der maschinenlesbare Transport bleibt erhalten.** `BackupService` übernimmt den
   `RestoreErrorCode` der Capture-Exception weiterhin in `BackupApplyResult.ErrorCode`
   (`BackupService.cs:357-368`). Dadurch gelangt die korrigierte Stufe sowohl in die synchrone API
   als auch in den Hintergrund-Executor.

4. **Die synchrone Legacy-API liefert für bekannte Codes keine rohe technische Nachricht mehr.**
   `MapApplyResult` nutzt bei `ImportFailed` jetzt `ResolveImportFailedMessage`
   (`BackupsController.cs:269-295`). Mit vorhandenem `ErrorCode` wird der Schlüssel
   `API_Backup_{code}` serverseitig lokalisiert; die technische englische Service-Message wird in
   diesem Pfad nicht mehr als anzeigbares `ApiErrorDto.message` ausgegeben. Ohne Ressourcentreffer
   wird `message` bewusst weggelassen statt Rohtext zu senden (`:294-295`).

5. **Die Ressourcenverdrahtung ist konsistent.** Für beide relevanten Codes existieren
   `API_Backup_Err_Backup_RestoreAbortedBeforeChanges` und
   `API_Backup_Err_Backup_RestoreInterruptedAfterImport` in den Controller-Ressourcen de/en
   (`Controller.de.resx:134-139`, `Controller.en.resx:138-143`). Ihre Texte sind aktuell exakt
   identisch mit den zentralen Pages-Texten. Die Pages-Schlüssel existieren neutral, deutsch und
   englisch an parallelen Positionen (`Pages.resx:4072-4079`, `Pages.de.resx:4072-4079`,
   `Pages.en.resx:4072-4079`). Die Anwendung unterstützt nur `de` und `en` mit Standard `de`; dass
   die Controller-Ressourcen der bestehenden Projektstruktur folgend keine neutrale Datei besitzen,
   ist daher hier kein neuer Konsistenzfehler.

6. **Die After-Import-Texte sind zustandswahr und verständlich.** Deutsch und Englisch sagen
   übereinstimmend: Die bereits übernommenen Backup-Daten bleiben erhalten, die abgeleiteten
   Auswertungsdaten fehlen noch, der offene Kontoabgleich läuft automatisch weiter, und die
   Wiederherstellung soll später erneut gestartet werden (`Pages.de.resx:4075-4076`,
   `Pages.en.resx:4075-4076`). Das entspricht dem dokumentierten Unterbrechungszustand.

#### Warum die Schließung noch nicht vollständig ist

Zwei Restmängel stehen weiterhin genau im korrigierten Bereich: Der Rethrow bewahrt die innere
Diagnose nicht (Befund 1), und die Before-Texte behaupten im ersten Satz weiterhin unqualifiziert,
es seien keine Daten verändert worden, obwohl sie im nächsten Satz interne Abgleichsnachweise als
mögliche Datenänderung einräumen (Befund 2). Beides ist kleiner als der ursprüngliche mittlere
Fehler, verhindert aber eine vollständig geschlossene und zustandswahre Korrektur.

### Altbefund 2 aus `review-code.9.md` (niedrig): `BR_*` über falschem Localizer — strukturell geschlossen

Der Fehler ist in der benannten Struktur behoben:

- `BackupRestoreTaskExecutor` injiziert jetzt `IStringLocalizer<BackupRestoreTaskExecutor>` für die
  eigenen `BR_*`-Fortschrittstexte und den bestehenden `IStringLocalizer<Pages>` nur noch für die
  zentralen `Err_Backup_*`-Codes (`BackupRestoreTaskExecutor.cs:20-24, 38-49`).
- Die Aufrufe der Start-, Fehler-, Abschluss- und Abbruchtexte nutzen jetzt den Executor-Localizer
  (`:66, 81, 87, 95, 130, 137, 141`). Die Fehlercode-Auflösung bleibt bewusst im Pages-Localizer
  (`:120-130`).
- Dieselbe Fehlerklasse ist bei `BookingTaskExecutor` und `ClassificationTaskExecutor` korrigiert:
  Beide injizieren jetzt den eigenen generischen Localizer (`BookingTaskExecutor.cs:38-43`,
  `ClassificationTaskExecutor.cs:28-33`).
- Alle verbrauchten Schlüssel existieren in den jeweiligen Service-Ressourcen de/en mit parallelen
  Schlüssel- und Platzhaltern. Die entfernten Pages-Duplikate `BK_Start` und `BK_Progress` haben
  keine weiteren produktiven Konsumenten; die Volltextsuche findet die `BK_*`-/`CL_*`-Schlüssel nur
  noch in ihren Executoren und dem Guard-Test.
- Die kompilierten Service-Ressourcen lösen die `BR_*`-Schlüssel für de/en tatsächlich zu Texten
  statt Schlüsselnamen auf; der neue Fokustest ist grün.

Damit ist der in `.9` beschriebene Basisnamen-/Localizer-Fehler geschlossen. Eine kleine Lücke in
der Aussagekraft des neuen Guards bleibt als Befund 3; eine weitergehende, pre-existing Frage der
Hintergrundkultur ist unter „Restlücken“ benannt, aber nicht als Schließungsverhinderer dieses
konkreten Altbefundes gewertet.

## Neue und verbleibende Befunde

### Befund 1 (niedrig) — Der Kontextwrap des Final-Rebuild-Abbruchs verwirft die ursprüngliche Exception und damit die eigentliche Wurfstelle

**Befund:** Der neue Catch im `SetupImportService` erzeugt eine völlig neue
`AccountBaselineCaptureIncompleteException`, übergibt aber die gefangene Exception nicht als
`InnerException` (`SetupImportService.cs:1791-1800`). Die Exception bietet derzeit auch keinen
Konstruktor mit innerer Exception an (`AccountBaselineCaptureIncompleteException.cs:24-30`).

Damit geht der ursprüngliche Wurf-Stack aus `PostingAggregateService.RebuildForUserAsync`
(`PostingAggregateService.cs:162-166`) verloren. `BackupService` protokolliert nur die äußere,
neu erzeugte Exception (`BackupService.cs:357-368`); im Log ist anschließend zwar erkennbar, dass
der Import beteiligt war, aber nicht mehr die exakte innere Wurfstelle des Rebuilds. Gerade der
sehr seltene Race des eingebetteten Rebuilds ist operativ relevant: Er sollte von der direkten
Post-Import-Capture (`SetupImportService.cs:1774-1778`) diagnostisch unterscheidbar bleiben, obwohl
beide bewusst denselben äußeren Zustand `AfterDataImport` melden.

Die Projektregel zu Exceptions verlangt für einen Catch zur Kontextanreicherung ein echtes Wrapping.
Genau das liegt hier vor: Der Catch ändert nicht den Typ oder die Ursache, sondern reichert den
Operationskontext um die zutreffende Stufe an. Ohne `InnerException` ist diese Anreicherung
diagnostisch unvollständig.

**Auswirkung:** Keine falsche Endnutzeranzeige und keine Integritätsgefahr; die seltene
Fehleranalyse wird aber unnötig erschwert, und der Stack der ursprünglichen invarianten Wurfstelle
ist nicht mehr verfügbar.

**Erwartete Korrektur:** Der Exception-Typ sollte einen optionalen Inner-Exception-Konstruktor
erhalten (oder einen dedizierten Kontextkonstruktor), und der Catch sollte `captureEx` als innere
Exception weitergeben. Der vorhandene Substitutions-Test sollte zusätzlich
`Assert.Same(original, ex.InnerException)` oder eine gleichwertige Kette prüfen. Alternativ kann der
innere Auslösepunkt strukturell anders transportiert werden; ein bloßer Verzicht auf die innere
Exception ist hier nicht sachgerecht.

### Befund 2 (niedrig) — Die „Before“-Texte bleiben im ersten Satz unqualifiziert und damit nicht geschlossen zustandswahr

**Befund:** Die neuen Texte enthalten zwar die geforderte Präzisierung, lassen aber die alte breite
Aussage am Satzanfang stehen:

- `Err_Backup_RestoreAbortedBeforeChanges`: „Die Wiederherstellung wurde abgebrochen, bevor Daten
  verändert wurden …“ / „The restore was aborted before any data was changed …“
  (`Pages.de.resx:4072-4073`, `Pages.en.resx:4072-4073`; identisch in den Controller-Ressourcen).
- `Err_Rebuild_AbortedBeforeChanges` verwendet dieselbe Formulierung für den Rebuild
  (`Pages.de.resx:4078-4079`, `Pages.en.resx:4078-4079`).

Unmittelbar danach erklären dieselben Texte zutreffend, dass allenfalls interne
Abgleichsnachweise ergänzt wurden. Interne Abgleichsnachweise sind aber persistierte Daten. Der
erste Satz ist daher wörtlich zu breit und steht im Widerspruch zur zweiten Klarstellung. Genau
diese Breite war Teil des mittleren Altbefundes aus `.9`; die jetzige Fassung entschärft ihn durch
die ergänzte Präzisierung, schließt ihn aber textlich noch nicht.

**Auswirkung:** Die Nutzer erhalten die wesentliche Zusatzinformation, können den ersten Satz aber
weiterhin als absolute Zusicherung „keinerlei Datenbankmutation“ lesen. Das ist in einer
Restore-/Rebuild-Abbrechung keine geeignete Zustandsbeschreibung.

**Erwartete Korrektur:** Der erste Satz sollte selbst schon die Datenart benennen, etwa „bevor
Finanz- oder abgeleitete Auswertungsdaten verändert wurden“ beziehungsweise im Englischen „before
any financial or derived evaluation data was changed“. Die Pages-Texte neutral/de/en und die beiden
Controller-Texte de/en sollten dabei parallel bleiben. Die technische englische Exception-Message
kann zusätzlich präzisiert werden; sie ist aber nicht mehr der primäre Anzeigepfad.

### Befund 3 (niedrig, Testabsicherung) — Der Executor-Ressourcenguard erfasst parametrisierte `_localizer`-Aufrufe nicht

**Befund:** Der neue Test `ExecutorKeys_ShouldExistInGermanAndEnglishResources` behauptet, jeden
vom Executor verbrauchten Fortschrittsschlüssel zu prüfen. Seine Extraktion verwendet jedoch den
Regex `_localizer\["([A-Za-z0-9_]+)"\]` (`TaskExecutorLocalizationTests.cs:81`). Dieser Regex
verlangt unmittelbar nach dem Schlüssel die schließende eckige Klammer und erfasst daher nur
Aufrufe ohne Formatargumente.

Die parametrisierten Aufrufe fallen dadurch aus der Prüfung heraus, obwohl sie den Großteil der
Booking- und Classification-Fortschrittstexte ausmachen:

- `BK_ErrorEntry`, `BK_WarnEntry`, `BK_ErrorDraft`, `BK_WarnDraft` und `BK_Progress`
  (`BookingTaskExecutor.cs:101, 111, 149, 159, 171`),
- `CL_Progress` und `CL_Error` (`ClassificationTaskExecutor.cs:58, 64`).

Das `Assert.NotEmpty` in `:85` verhindert kein stilles Weglassen dieser Schlüssel, weil die
unparametrisierten Schlüssel `BK_Start`, `BK_Completed`, `CL_Start` und `CL_Completed` weiterhin
Treffer liefern. Der separate Restore-Test prüft zwar alle sechs `BR_*`-Schlüssel konkret
(`TaskExecutorLocalizationTests.cs:125-140`); der ursprüngliche Restore-Altbefund ist deshalb
ausreichend abgesichert. Die behauptete Mitkorrektur derselben Fehlerklasse bei `BK_*` und `CL_*`
ist aber regressionsseitig nur teilweise belegt.

**Auswirkung:** Aktuell sind die fehlenden Schlüssel manuell nachgeprüft in beiden Ressourcendateien
vorhanden und platzhalterparallel; es besteht kein Produktfehler. Ein späteres versehentliches Löschen
oder Umbenennen gerade der parametrisierten Schlüssel würde der Guard jedoch nicht erkennen.

**Erwartete Korrektur:** Die Schlüssel-Extraktion sollte `_localizer["Schlüssel"` unabhängig von
nachfolgenden Formatargumenten erfassen oder die Aufrufe syntaxnauer auswerten. Ergänzend sollte
mindestens ein parametrisierter Schlüssel je Executor zur Laufzeit mit Beispielargumenten aufgelöst
werden. Alternativ können die vorhandenen Schlüssellisten explizit gepflegt werden; dann darf der
Testkommentar nicht mehr „every progress key consumed“ behaupten.

## Bewertung der weiteren Korrekturen

### `ResolveImportFailedMessage`: Muster, Injection- und Formatrisiken

Das Auflösungsmuster `{Origin}_{result.ErrorCode}` ist für den vorliegenden Vertrag korrekt und
ergibt die tatsächlich gepflegten Schlüssel `API_Backup_Err_Backup_*` (`BackupsController.cs:294`).
`ErrorCode` wird produktiv nicht aus Nutzereingaben gebildet, sondern aus den festen Konstanten der
Capture-Exception abgeleitet (`AccountBaselineCaptureIncompleteException.cs:62-65`). Der Wert wird
nur als Ressourcenschlüssel nachgeschlagen und nicht formatiert, in SQL/HTML eingesetzt oder als
Befehl interpretiert; ein Injection- oder Formatproblem liegt daher nicht vor.

Bei einem bekannten Code ohne Ressourcentreffer wird `message` weggelassen. Das ist als harte
Vermeidung technischen Rohtextes nachvollziehbar und im Blazor-Client tragfähig, weil
`BaseViewModel.SetError` den maschinellen Code erneut über Pages lokalisiert. Für Nicht-Blazor-API-
Nutzer bleibt dann nur der maschinelle Code; das ist eine bewusste Vertragsentscheidung und kein
neuer Befund. Für die zwei tatsächlich möglichen Capture-Codes existieren die Controller-Ressourcen
in de/en, sodass dieser Fallback im normalen Lauf nicht eintritt.

### Hintergrund- und MCP-Pfade

MCP reiht den Restore ausschließlich als `BackupRestore`-Hintergrundtask ein; es gibt keinen
synchronen MCP-Restore. Der Hintergrundpfad löst vorhandene `ErrorCode`-Werte zuerst über die
Pages-Ressourcen auf und nutzt erst danach die generische oder technische Fallback-Nachricht
(`BackupRestoreTaskExecutor.cs:115-132`). Für die beiden Capture-Codes existieren die zentralen
Pages-Ressourcen, daher erreicht die zustandswahre lokalisierte Nachricht die Statusanzeige. Der
Failure wird zusätzlich als `InvalidOperationException` mit derselben lokalisierten Message
weitergeworfen; der äußere Catch ändert daran nichts mehr (`:131-148`).

Eine Härtungslücke ohne aktuellen Produktfehler: Existiert künftig ein `ErrorCode`, aber keine
Pages-Ressource, fällt der Executor auf `result.Message` zurück und kann damit wieder technische
englische Diagnose anzeigen (`:129-130`). Der synchrone Controller wählt hier bewusst die strengere
Variante und lässt `message` leer. Das betrifft keinen derzeit erzeugten Code, sollte aber bei der
nächsten Vertragsvereinheitlichung bedacht werden.

### Qualität der neuen Tests

Der neue Substitutions-Test `ImportAsync_ShouldReportAfterDataImport_WhenEmbeddedRebuildAbortsCaptureIncomplete`
(`AccountBaselineCaptureCompletenessTests.cs:517-585`) ist trotz Moq-Einsatz aussagekräftig für
die hier relevante Kontextübersetzung: Er injiziert exakt die Exception, die der produktive Rebuild
in der nicht deterministisch erzeugbaren Race-Situation wirft, und prüft Stufe, Fehlercode,
technische Message und das Überleben der importierten Daten. Die Begründung für die Substitution
ist im Test dokumentiert; die direkte Post-Import-Kette bleibt zusätzlich durch den echten
Concurrency-Test abgedeckt.

Die drei Controller-Tests verwenden eine echte `ResourceManagerStringLocalizerFactory` mit
`ResourcesPath = "Resources"` statt eines lokalen Resource-Doubles (`BackupsControllerApplyErrorTests.cs:48-56`).
Sie belegen die nicht vorhandene Roh-Message, englische und deutsche Auflösung sowie den uncodierten
Legacy-Fallback (`:82-141`). Das ist für den synchronen Endpunkt ausreichend.

Der Lokalisierungstest prüft Own-Type-Injektion, vorhandene de/en-Ressourcen, kompilierte
Ressourcen-Sets und die konkrete Nicht-Schlüssel-Auflösung aller `BR_*`-Schlüssel
(`TaskExecutorLocalizationTests.cs:58-140`). Seine Schwäche bei parametrisierten Schlüsseln ist
als Befund 3 geführt; sie mindert nicht die positive Feststellung, dass der ursprüngliche
Restore-Basisnamenfehler behoben ist.

## Tests und Prüfhandlungen dieser Review-Sitzung

| Lauf / Prüfung | Ergebnis | Bemerkung |
|---|---:|---|
| `dotnet build FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore --nologo -v:minimal` | **0 Fehler**, Exit 0 | 41 bestehende Analyzer-/NuGet-/BL-Warnungen, kein neuer Buildfehler |
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter "FullyQualifiedName~AccountBaselineCaptureCompletenessTests"` | **5/5 grün**, Exit 0, 43,8 s | vollständige Capture-Completeness-Fokussuite einschließlich neuem Final-Rebuild-Substitutionstest |
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter "FullyQualifiedName~TaskExecutorLocalizationTests\|FullyQualifiedName~BackupsControllerApplyErrorTests"` | **7/7 grün**, Exit 0, 1,1 s | 4 Executor-Lokalisierungstests + 3 Controller-Vertragstests |
| `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter "FullyQualifiedName~AccountReconciliationRestoreInterruptionTests"` | **8/8 grün**, Exit 0, 17,4 s | gezielte Teilmenge der Restore-/Wiederanlauf-Fokussuite |
| `git diff --check` auf dem geänderten Review-Bereich | keine Treffer | nur vorhandene LF/CRLF-Hinweise, keine Whitespace-Fehler |
| XML-/Ressourcenvergleich de/en/neutral und Platzhalter | abgeschlossen | Executor-Schlüssel de/en parallel und platzhaltergleich; Controller- und Pages-Texte aktuell exakt parallel |
| Volltextsuche `BR_*`/`BK_*`/`CL_*` und entfernte Pages-Duplikate | abgeschlossen | keine produktiven Konsumenten der entfernten Pages-Duplikate; keine unauflösbaren Schlüssel im aktuellen Bestand gefunden |

Der erste versuchte Testaufruf mit VSTest-`--logger` wurde von der Microsoft.Testing.Platform des
Projekts als ungültige Option abgelehnt; dabei wurden keine Tests ausgeführt. Die oben genannten
drei Testläufe wurden anschließend ohne diese Option sauber ausgeführt und sind die alleinige
Grundlage der Testzahlen.

Es wurden bewusst keine vollständige Integrationssuite, keine E2E-Suite und keine Lastmessung
gestartet; diese bleiben der formalen Abnahme vorbehalten.

## Restlücken und unbewiesene Punkte

- Die formale erneute Abnahme der Tasks 175/178 sollte erst nach Korrektur der drei kleinen Befunde
  und einem kurzen fokussierten Gegenlauf starten.
- Hintergrundtasks erben keine Request-Kultur: `BackgroundTaskRunner` ruft die Executor ohne
  benutzerspezifische Kulturumsetzung auf (`BackgroundTaskRunner.cs:117-140`). `DemoDataTaskExecutor`
  setzt die bevorzugte Sprache dagegen selbst (`DemoDataTaskExecutor.cs:45-58`). Diese pre-existing
  Architekturfrage betrifft mehrere Executor und war nicht der benannte `.9`-Basisnamenfehler; sie
  sollte als eigener Follow-up geprüft werden, damit Statusmeldungen nicht von der Server-/Thread-
  Kultur statt von der Benutzereinstellung abhängen.
- Das optimistische Capture-Modell behält die bereits früher benannte kleine Race-Lücke zwischen
  letzter Vollständigkeitsabfrage und dem Start der Rebuild-Mutation. Die hier geprüfte Korrektur
  sorgt jetzt für die richtige äußere Zustandsstufe, schließt die Race selbst aber nicht.
- Der echte Concurrency-Writer der direkten Post-Import-Capture bleibt probabilistisch. Das ist
  weiterhin akzeptabel, weil die Kette stark belegt ist; der eingebettete Rebuild ist bewusst durch
  einen dokumentierten Moq-Substitutions-Test abgesichert.
- `BackupRestoreTaskExecutor` hat für einen künftigen unbekannten `ErrorCode` weiterhin eine
  technische Fallback-Schere über `result.Message`; aktuell erzeugt der Produktcode nur bekannte,
  lokalisierte Capture-Codes.
- Die AutoInitialization protokolliert Importfehler weiterhin nur und ist kein Endnutzerpfad dieser
  Korrektur. Eine spätere operative Härtung kann Capture-Abbrüche dort noch gesondert behandeln.

**Einordnung für die weitere Abnahme:** Die großen Vertragsfehler aus `.9` sind technisch im Kern
behoben und die fokussierten Nachweise sind grün. Wegen der drei verbleibenden kleinen, aber klar
lokalisierten Mängel ist dieser Stand noch nicht review-sauber. Nach dem Inner-Exception-Wrap, der
finalen Textpräzisierung und der Guard-Verstärkung sollte eine kurze erneute Fokussprüfung genügen;
erst danach ist der Start der formalen erneuten Abnahme 175/178 sinnvoll.
