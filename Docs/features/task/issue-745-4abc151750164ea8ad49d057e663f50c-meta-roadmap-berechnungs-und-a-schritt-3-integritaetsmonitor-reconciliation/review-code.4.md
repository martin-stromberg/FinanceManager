# Code-Review der Performance-Iteration des Integritätsmonitors

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Performance-Korrektur. Dieses Review ersetzt die vorherige Kopie dieser Datei; die früheren Durchgänge bleiben als `review-code.1.md`, `review-code.2.md` und `review-code.3.md` archiviert. Schwerpunkt war nicht die erneute Prüfung bereits grüner Statusdateien, sondern die technische Exaktheit und Sicherheit der neuen Änderungsdetektion: deferred Scan-Transaktionen, Trigger-Sequenz `AccountIntegrityChanges`, prozesslokaler `AccountIntegrityScanState`, Restore-/Backup-/Upgrade-Pfade, Nebenläufigkeit sowie die Bewertung der als „Umgebungsrauschen" klassifizierten Seitenmessungen. Es wurden keine Produkt- oder Testdateien geändert; eigene fokussierte Testläufe und ein SQLite-Minimalversuch ergänzten die Codeinspektion.

## Ergebnis

**Status:** Befunde vorhanden

Die Kernidee der Performance-Iteration ist überwiegend sauber: Für gewöhnliche `INSERT`-/`UPDATE`-/`DELETE`-Schreibungen ist die Sequenzverfolgung im Zusammenspiel mit dem transaktionalen Scan-Snapshot exakt, und die deferred Transaktion beseitigt den nachgewiesenen SQLite-Schreibsperrenmechanismus glaubwürdig. Zwei Punkte verhindern dennoch ein grünes Review:

1. **Mittel:** Die Trigger-Migration verletzt die verbindliche Migrationsregel und die für dieses Feature ausdrücklich dokumentierte Planvorgabe ohne genehmigte Ausnahme.
2. **Mittel:** SQLite-`REPLACE`-Konfliktlöschungen können implizit gelöschte Posting-/Aggregatzeilen des alten Kontos ohne feuernden `DELETE`-Trigger entfernen; dieser Schreibpfad ist vom behaupteten exakten Direktmanipulations-Schutz nicht vollständig abgedeckt.

## Prüfumfang

Geprüft wurden insbesondere:

- `FinanceManager.Infrastructure/Accounts/AccountIntegrityCheckService.cs` vollständig, inklusive Snapshot-/Skip-Logik,
- `FinanceManager.Infrastructure/Accounts/AccountIntegrityScanState.cs`,
- `FinanceManager.Infrastructure/Migrations/20261229213113_AddAccountIntegrityChangeTracking.cs`,
- Registrierung und Lebensdauer in `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`,
- Restore-Einstieg über `FinanceManager.Web/Services/BackupRestoreTaskExecutor.cs`, Import-/Gate-Zusammenwirken und Monitor-Deferral,
- Backup-/Restore- und Legacy-Recovery-Behandlung der Tracking-Tabelle,
- fokussierte Tests `AccountIntegrityCheckServiceTests` und `AccountIntegrityChangeTrackingMigrationTests`,
- Lastmessartefakte `baseline-load-measurement-20261229-204852.json` sowie die Final-/Replikationsläufe 221333, 222220, 222600 und 223037.

## Bewertung der Performance-Iteration

### 1. Deferred Scan-Transaktion — technisch korrekt

`AccountIntegrityCheckService.cs:90` öffnet die Konto-Transaktion ausdrücklich mit `BeginTransaction(deferred: true)`. Das ist notwendig und richtig: Microsoft.Data.Sqlite beginnt sonst als `BEGIN IMMEDIATE` und würde die SQLite-Schreibsperre auch für einen rein lesenden Scan halten. Der vorherige Befundmechanismus ist damit plausibel beseitigt. Ein eigener SQLite-Minimalversuch aus der Voranalyse sowie die Messartefakte stützen diese Erklärung.

Die Kontozeile, die Tracking-Sequenz und die Rohdaten werden in derselben Transaktion gelesen (`AccountIntegrityCheckService.cs:93-119`). Die Sequenz wird dabei vor dem Skip gelesen (`:109-115`); ein Skip verlässt sich also nicht auf einen Wert aus einer anderen Snapshot-Generation. Bei einem echten Scan wird die im selben Snapshot gelesene Sequenz samt Ergebnis gespeichert (`:176`, `:180-185`). Das ist die zentrale Voraussetzung für Exaktheit und ist hier korrekt umgesetzt.

### 2. Skip-Mechanismus — für normale DML-Schreibpfade exakt

Die Trigger decken `INSERT`, `UPDATE` und `DELETE` auf `Postings`, `PostingAggregates` und `Accounts` ab. Besonders wichtig: Die Update-Trigger der Postings und Aggregate invalidieren sowohl `NEW.AccountId` als auch `OLD.AccountId` (`20261229213113_AddAccountIntegrityChangeTracking.cs:34-40`, `:55-60`). Dadurch wird auch eine direkte Kontoumhängung per gewöhnlichem `UPDATE` auf beiden betroffenen Konten erkannt.

Die Sequenz ist durch den `INTEGER PRIMARY KEY AUTOINCREMENT` der Tabelle streng monoton (`:21-24`). `AccountIntegrityScanState.Record` lässt keine Sequenz rückwärts gehen (`AccountIntegrityScanState.cs:45-56`). Damit ist auch der relevante parallele Fall sicher: Scannt ein Pass einen Snapshot vor einem gleichzeitig committeten Schreiber, bleibt die höhere Sequenz des Schreibers für den nächsten Pass sichtbar. Scannt er nach dem Commit, sieht er sowohl Daten als auch Sequenz. Ein erfolgreicher Scan kann daher nicht dauerhaft einen neueren Schreibstand überdecken.

Der Fallback bei fehlendem Tracking-Schema ist korrekt defensiv: `ProbeChangeTrackingAsync` führt bei fehlender Tabelle oder fehlendem Trigger zu `ResetAll` und Vollscans (`AccountIntegrityCheckService.cs:54-60`). Der zugehörige Test belegt, dass eine während des Schemaverlusts erfolgte Direktänderung anschließend nicht aus dem Cache verdeckt wird.

### 3. Restore, Backup, Upgrade und Wartung — im normalen Produktpfad konsistent, aber teils überflüssig defensiv

- `BackupRestoreTaskExecutor` invalidiert den Scan-State zu Beginn des Restores. Das ist sicher, im konkreten JSON-Restore aber praktisch weitgehend redundant: Der Import erzeugt neue Konto-IDs, und die Tracking-Tabelle bzw. ihre `sqlite_sequence` wird nicht im Benutzer-Backup transportiert. Die Kommentarbegründung „Restore reseedet die Sequenz" ist daher für diesen Restore-Pfad nicht zutreffend. Das ist keine Laufzeitgefahr, aber eine irreführende technische Begründung.
- Da der Scan-State prozesslokal ist, entsteht nach einem echten Prozess-Neustart ohnehin kein Altproblem. Während eines laufenden Prozesses schützt zusätzlich die monotone Sequenz vor vergifteten Cache-Einträgen, selbst wenn eine Messung zeitlich mit Wartung überlappt.
- Der Monitor verzögert bei Wartungsarbeiten über den Maintenance-Gate und verwirft überlappende Messungen. Dadurch kann ein Restore/Rebuild nicht als falscher fachlicher Integritätsbefund enden. Die Cache-Exaktheit hängt zusätzlich nicht von diesem Gate ab, weil jede echte Wartungsdatenänderung eine höhere Sequenz erzeugt.
- `LegacySqliteDatabaseRecovery` behandelt die Tabelle nicht ausdrücklich als migrationsgeführtes Buchführungsobjekt. Für die vorgesehenen Legacy-Datenbanken ist das praktisch benign: Diese Datenbanken besitzen die Tabelle noch nicht, sodass nichts kopiert wird. Ein klarer dokumentierter Ausschluss wäre dennoch lesbarer; daraus ergibt sich derzeit kein reproduzierbarer Defekt.
- Nicht entfernte Tracking-Zeilen gelöschter Konten und ebenso wenig prozesslokale Scan-State-Einträge gelöschter Konten werden nie aktiv aufgeräumt. Das ist Speicher-/Tabellenmüll in der Größenordnung historisch existierender Konten, aber kein Korrektheitsproblem und bei realistischen Kontenanzahlen kein Befund.

### 4. Triggerabdeckung — gewöhnliche Direktänderungen ja, REPLACE-Semantik nein

Die normalen direkten Änderungen an Betrag, Buchungsdatum, Valutadatum, Aggregatwerten und Kontosaldo werden durch die UPDATE-Trigger erfasst. Selbst fachlich irrelevante ID-/Spaltenänderungen führen höchstens zu konservativen zusätzlichen Scans, nicht zu verpassten Befunden. Für Konto-Umhängungen per normalem `UPDATE` sind beide Seiten abgedeckt.

Diese positive Bewertung gilt jedoch nicht für SQLites `REPLACE`-Konfliktsemantik; siehe Befund 2.

### 5. Seitenlatenz und „Umgebungsrauschen" — glaubwürdige, aber noch nicht beweisend abgeschlossene Erklärung

Die Buchungslatenz ist in den vier Final-/Replikationsläufen deutlich und wiederholt im Zielbereich:

- 221333: aktiver Monitor P95 **44,1 ms**,
- 222220: P95 **40,4 ms**,
- 222600: P95 **46,0 ms**,
- 223037: P95 **59,6 ms**.

Zum Vergleich lag der fehlerhafte Lauf 205144 bei **360,4 ms**. Damit ist die performante Hauptwirkung der Korrektur gut belegt.

Die Seitenmodus-Abweichungen sind dagegen nicht als Produktregression bewiesen und die Rausch-Erklärung ist stärker als eine reine Vermutung:

- In denselben Läufen sind `monitorWaiting`-Werte teilweise deutlich höher als `monitorActive`-Werte, obwohl der Monitor in `monitorWaiting` nicht läuft (z. B. `accountCard` im Waiting-Modus: Median 298 ms in 222220 und 334 ms in 222600 gegenüber 185 ms in 223037).
- Umgekehrt zeigt 223037 im aktiven Modus hohe Werte, während der spätere `reconciliationActive`-Modus desselben Laufs wieder normale Werte erreicht.
- In 223037 beginnen die `monitorActive/home`-Rohsamples mit etwa 113-128 ms und springen erst ab Sample 12 auf eine anhaltend höhere Stufe um 185-220 ms. Ein erster voller Integritätsscan sollte eher früh als spät belasten; nach der Befüllung des Scan-Cache sollte der aktive Monitor bei unverändertem Datenbestand besonders billig sein. Das zeitliche Muster passt daher nicht zur naheliegenden Produktursache.

Trotzdem ist „Umgebungsrauschen" noch nicht abschließend bewiesen: Die Messmodi laufen in getrennten Server-/Browserphasen, sodass prozess- oder hostbezogene Störungen modusweise korreliert auftreten können. Es fehlt weiterhin die im Testergebnis selbst empfohlene frische, direkt gepaarte Baseline/Final-Messung in derselben Sitzung. Die vorliegenden Rohdaten machen ein verstecktes deterministisches Produktproblem jedoch unwahrscheinlich; es ist nicht erkennbar, dass hier ein reales Problem nur wegerklärt wird.

## Neue Befunde

### 1. Mittel — Die Trigger-Migration ist eine undokumentierte Sonderlocke gegen die verbindliche Migrationsregel

**Befund:** `20261229213113_AddAccountIntegrityChangeTracking.cs` besteht fachlich vollständig aus handgeführtem Ro-SQL: `migrationBuilder.Sql` für die Tabelle (`:20-25`) und für alle neun Trigger (`:27-96`). Das kollidiert mit zwei verbindlichen Vorgaben:

- `AGENTS.md:41`: EF-Migrationen werden nur per `dotnet ef migrations add <Name>` erzeugt, **niemals manuell geschrieben**.
- `plan.md:428`: Die generierten Migrationsdateien bleiben unverändert; ausdrücklich **kein `migrationBuilder.Sql`** und keine Handänderung.

Für diese Abweichung existiert keine Ausnahme-ID und kein genehmigender Issue-Kommentar im Sinne von `AGENTS.md:50`. `continue.md` beschreibt die Entscheidung nur nachträglich und ist keine Freigabe. Ebenfalls nicht formal als Ausnahme freigegeben ist die bewusste Nichtaufnahme der neu persistierten Laufzeitbuchführung in das Benutzer-Backup.

Das ist nicht nur ein Formfehler. Tabelle und Trigger sind für EF unsichtbar. Künftige modellgetriebene Migrationen oder SQLite-Tabellenrebuilds können Trigger verlieren, ohne dass EF oder ein Entwickler dies im Modell diff sieht. Der vorhandene Fallback verhindert zwar eine Korrektheitsverletzung, fällt aber still auf Vollscans zurück und damit genau auf das Scanvolumen, dessen Reduktion ein Kernziel dieser Iteration ist. Der Migrationstest sagt das selbst ausdrücklich (`AccountIntegrityChangeTrackingMigrationTests.cs:14-16`). Eine so zentrale, dauerhafte Schema-Sonderlocke braucht deshalb entweder eine reguläre, genehmigte und prüfbar datierte Ausnahme samt Pflegevorgabe für künftige Migrationen oder eine architektonisch regelkonforme Umsetzung.

**Erwartete Korrektur:** Architektur-/Anwenderentscheidung einholen und revisionssicher dokumentieren; dann entweder Ausnahme mit konkretem Pflege-/Testprozess für zukünftige Migrationen oder das Tracking in einer Weise umsetzen, die der verbindlichen Migrations- und Backup-Governance entspricht. Die Entscheidung muss auch den Backup-Ausschluss der Tabelle eindeutig behandeln.

### 2. Mittel — SQLite-`REPLACE`-Konfliktlöschungen können alte Konten ohne Invalidierung verlieren

**Befund:** Die Trigger berücksichtigen gewöhnliche `UPDATE`-Umhängungen korrekt über `NEW` und `OLD`. Sie erfassen aber nicht alle impliziten Löschungen durch SQLites `REPLACE`-Konfliktauflösung.

SQLite feuert bei `INSERT OR REPLACE` bzw. `UPDATE OR REPLACE` die `DELETE`-Trigger der implizit entfernten Konfliktzeile nicht, wenn `recursive_triggers` deaktiviert ist; das ist der Standard und wird in der Anwendung nicht gesetzt. Ein eigener Minimalversuch bestätigte dies direkt: bei deaktiviertem `recursive_triggers` blieb die Delete-Trigger-Protokolltabelle leer, nach `PRAGMA recursive_triggers=on` enthielt sie die ersetzte Zeile.

Konkretes Szenario:

1. Konto A wurde konsistent gescannt und besitzt einen Cache-Eintrag.
2. Eine Direktmanipulation ersetzt eine bestehende Postingzeile per `INSERT OR REPLACE` mit derselben Posting-ID, ändert aber `AccountId` von A nach B.
3. Der `AFTER INSERT`-Trigger auf `Postings` invalidiert nur `NEW.AccountId` (`20261229213113_AddAccountIntegrityChangeTracking.cs:27-33`), also B.
4. Die implizit gelöschte alte Zeile von A löst wegen der SQLite-`REPLACE`-Regel keinen `AFTER DELETE`-Trigger aus (`:41-47` feuert daher nicht).
5. Der Scan von A wird anhand des alten Cache-Eintrags übersprungen, obwohl A eine Buchung verloren hat. Analog gilt dies für `PostingAggregates`; bei `UPDATE OR REPLACE` kann zusätzlich die durch eine Schlüsselkollision verdrängte Opferzeile eines anderen Kontos unbemerkt verschwinden.

Der normale EF-/Anwendungspfad schreibt nicht per `REPLACE` in diese Fachtabellen. Deshalb ist die praktische Wahrscheinlichkeit geringer als bei normalen Direktänderungen. Die Iteration behauptet jedoch ausdrücklich exakte Erkennung unabhängig davon, ob Schreibungen aus der Anwendung oder direkter Datenbankmanipulation stammen. Diese Behauptung ist für die genannte SQLite-Schreibform nicht haltbar, und es existiert kein Test für diesen Fall.

**Erwartete Korrektur:** Entweder die Exaktheitsaussage und das Bedrohungsmodell mit genehmigter Ausnahme präzise auf gewöhnliche `INSERT`/`UPDATE`/`DELETE`-Manipulationen begrenzen oder die Trigger-/Tracking-Konstruktion so ändern, dass auch `REPLACE`-Konfliktverlierer des alten Kontos invalidiert werden. In beiden Fällen ist ein regressionsichernder Test erforderlich: ein positiver Test für normale Konto-Umhängung per `UPDATE` und — je nach Entscheidung — ein Test der REPLACE-Lücke oder ihrer Korrektur.

## Tests dieser Review-Sitzung

| Lauf | Ergebnis | Bemerkung |
|---|---:|---|
| `dotnet test FinanceManager.Tests` mit Filter `AccountIntegrityCheckServiceTests` + `AccountIntegrityChangeTrackingMigrationTests` | **12/12 grün** | Serialisierte Direktmanipulations-, Lösch- und Fallback-Tests sowie Migration/Monotonie |
| `dotnet test FinanceManager.Tests --no-build` mit Filter `BackupRestoreCoverageTests` + `SetupImportServiceTests` | **24/24 grün** | Backup-/Import-Nebenwirkungsprüfung |
| `dotnet test FinanceManager.Tests --no-build` mit Filter `Web.Services.Accounts.AccountIntegrityMonitorTests` | **7/7 grün** | Monitorsteuerung/Deferral-Nebenwirkungen |
| SQLite-Minimalversuch zu `INSERT OR REPLACE` und `recursive_triggers` | reproduziert | Delete-Trigger feuert bei REPLACE nicht im Standardmodus; Grundlage von Befund 2 |
| Sichtung/Parsing der Lastmessartefakte | abgeschlossen | Buchungs-P95 final 40,4-59,6 ms; Seitenmodus-Rohsamples wie oben bewertet |

Ein erster Testaufruf mit VSTest-`--logger` wurde von der Microsoft.Testing.Platform abgelehnt und zählt nicht als Testlauf; die Wiederholung ohne diese Option war erfolgreich. Es wurden in dieser Review-Sitzung keine neuen vollständigen E2E-, Integrations- oder Lastmessungen gestartet.

## Restlücken / unbewiesen

- Die frische, direkt gepaarte Baseline-/Finalmessung in derselben Umgebung fehlt weiterhin. Die Rausch-Erklärung ist stark indiziert, aber erst durch diese Messung endgültig belastbar.
- Die parallele Scan-/Schreib-Exaktheit wurde primär aus Transaktions- und SQLite-Snapshot-Semantik heraus bewertet; die vorhandenen Tests prüfen Direktmanipulationen überwiegend seriell.
- Für Restore-/Rebuild-Überlappung existieren Schutzmechanismen und Monitorserien, aber kein neuer gezielter Racewitness in dieser Review.
- Die REPLACE-Lücke ist derzeit ungetestet und unentschieden (Befund 2).
- Die Governance-Frage der nicht modellgeführten Trigger-Migration und des Backup-Ausschlusses ist unentschieden (Befund 1).

**Einordnung für die weitere Abnahme:** Eine rein explorative oder diagnostische Messprobe kann technisch laufen, eine verbindliche Wiederholung der Re-Acceptance 175/178 sollte jedoch erst nach Entscheidung und Korrektur bzw. genehmigter Begrenzung der beiden Befunde beginnen; insbesondere eine Trigger-Korrektur würde die zu akzeptierende Implementierung erneut ändern.
