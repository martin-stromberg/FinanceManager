# Code-Review

Geprüft wurde der uncommittete Arbeitsstand des Branches gegen Merge-Base `24e4b1b0` sowie die verbindlichen fachlichen Festlegungen in `requirement.md` und `plan.md`. Das Review umfasste die Kernimplementierung in Domain/Application/Infrastructure/Web, Backup/Restore, Startup/Legacy-Recovery, Benachrichtigungen, API/UI-Verdrahtung, Ressourcen und die Test- bzw. Nachweislandschaft. Es wurden keine Produktivdateien geändert.

## unbewiesen

- **Eigener erneuter Testlauf in dieser Review-Sitzung:** nicht durchgeführt. Grundlage sind die im Inventar abgelegten Läufe: Unit `3990/3990`, Integration `268/268`, E2E `341/341`, Node `54/54`, Build mit 0 Fehlern und 156 Warnungen (`inventory/test-results/*.txt`). Die Warnungen betreffen überwiegend vorbestehende Analyzerbefunde in Alt-Tests.
- **Physikalisch beschädigte SQLite-Datei (`SQLITE_CORRUPT`/`SQLITE_NOTADB`):** Die Klassifizierung ist per Unit-Test abgesichert; ein echter Betriebsfall mit physisch korruptem Datenbank-Image wurde im Review nicht reproduziert. Die geprüften Unlesbarkeitsfälle sind überwiegend feldweise korrupte Textwerte.
- **Erzeugungsweise der Migration:** Die Migration besitzt Designer und aktualisierten Snapshot und folgt der im Bestand mehrfach vorhandenen Underscore-Klassenkonvention. Ob sie tatsächlich mit `dotnet ef migrations add` erzeugt und nicht nachträglich manuell umbenannt wurde, ist aus dem Code nicht beweisbar. Dies wird nicht als Befund gewertet, weil die Underscore-Form im Repository länger etabliert ist und die Migration fachlich konsistent ist.
- **Externer Erstlauf mit realem Bestand:** bleibt ausdrücklich Projektschritt 7 und ist hier nicht Teil der lokalen Beweislage.

## kaputt

Vier Befunde wurden festgestellt:

1. ein wiederholbarer Reparaturabbruch bei bereits früher erfasstem unleserlichem Kontosaldo,
2. eine unvollständige E4-Fehlermeldung ohne Anzahl und ohne den geforderten Backup-Ausweg,
3. unzulässig kopierte Roh-Parsing-Logik trotz vorhandener zentraler Implementierung,
4. eine stillschweigende `Guid.Empty`-Umwandlung ungültiger Aggregat-Zeilen-IDs mit anschließend wirkungsloser Korrektur.

Details mit Datei- und Zeilennachweisen stehen im Abschnitt „Befunde".

## unbekannt

- Ob sehr große Produktbestände innerhalb der geplanten Zeitbudgets bleiben, ist trotz Lastmessung nicht abschließend bekannt; die lokale Messung ist nur ein begrenzter Indikator.
- Ob pathologische doppelte Aggregatzeilen in einem real beschädigten Bestand vollständig bereinigt werden, ist unbekannt. Die regulären Unique-Indizes verhindern solche Duplikate im Normalbetrieb; die Korrekturlogik ist primär für einzelne divergierende Zeilen ausgelegt.
- Ob alle Rückwärtskompatibilitätsfälle sehr alter Backups weiterhin exakt wie erwartet deserialisieren, ist nicht vollständig bekannt. Die neuen Sektionen sind bewusst optional und die neuen DTO-Felder mit Defaults versehen; die vorhandenen Backup/Restore-Tests laufen erfolgreich.

## Ergebnis

**Status:** Befunde vorhanden

Die Implementierung ist insgesamt sehr weitgehend, konsistent und gut abgesichert. Zentrale Anforderungen sind erkennbar umgesetzt: atomare Protokoll- und Korrekturtransaktionen, idempotente Fortsetzung, Bootstrap- und Wiederanlaufmechanik, Backup/Restore der Protokolle, Monitor ohne Korrektur, Watchdog, Sprach- und Datensparsamkeitsregeln, UI-Verlinkung und umfangreiche Testabdeckung. Die folgenden Befunde betreffen jedoch genau den Kernzweck der Reparatur- und Korruptionsbehandlung und müssen vor einer Freigabe geschlossen werden.

## Befunde

### 1. Hoch — Bereits erfasste unleserliche Kontosalden lassen einen späteren Rebuild/Restore nach dem destruktiven Schritt abbrechen

**Nachweis:**

- `PostingAggregateService.RebuildForUserAsync` erfasst Ausgangswerte über `EnsureCapturedAsync` (`FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs:151-155`) und löscht danach die vorhandenen Aggregate (`Zeilen 167-173`).
- Unleserliche Kontosalden sollen anschließend zuerst set-basiert ersetzt werden (`Zeilen 261-272`). Diese Liste kommt aber ausschließlich aus `capture.AccountsWithUnreadableBalance` des aktuellen `EnsureCapturedAsync`-Aufrufs.
- `AccountReconciliationBaselineService.EnsureCapturedAsync` überspringt bereits erfasste Konten (`FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs:180-187`). Nur frisch erfasste Konten können in diesem Aufruf `BalanceUnreadable` zurückmelden (`Zeilen 187-195`, Rückgabe aus `CaptureAccountAsync` in `Zeile 445`). Für persistent vorhandene Nachweise wird nicht erneut aus den Protokolleinträgen ermittelt, welche Konten einen unleserlichen Saldo hatten.
- Danach materialisiert der Rebuild alle Benutzerkonten über EF (`PostingAggregateService.cs:274`) und berechnet `val - acc.CurrentBalance` (`Zeilen 281-286`). Enthält `CurrentBalance` weiterhin unleserlichen Text, scheitert bereits die EF-Materialisierung bzw. der Decimal-Converter. Der Abbruch geschieht dann **nach** dem Aggregat-Delete.
- Dieselbe Konsequenz trifft den Restore-Pfad, weil `SetupImportService` nach erfolgreicher Erfassung den Rebuild aufruft.

**Konkreter Ablauf:**

1. Beim ersten Lauf wird ein Konto mit korruptem `CurrentBalance`, aber lesbaren Buchungen erfasst. Der Sollwert ist berechenbar.
2. Der Prozess endet oder der Lauf bricht ab, bevor dieser Rebuild dieses Konto repariert.
3. Beim nächsten Start bzw. beim manuellen/automatischen Rebuild ist der Protokollsatz bereits vorhanden. `EnsureCapturedAsync` überspringt das Konto und liefert es nicht mehr in `AccountsWithUnreadableBalance`.
4. Der set-basierte Reparaturschritt wird nicht ausgeführt; die spätere EF-Materialisierung scheitert am korrupten Saldo. Der Rebuild endet als Fehler, obwohl E3 gerade vorsieht, den unleserlichen Saldo set-basiert durch den Sollwert zu ersetzen.

**Warum die vorhandenen Tests das nicht abdecken:** Der Unlesbarkeitsnachweis deckt den frisch erfassten Fall im selben Aufruf ab. Die entscheidende Fortsetzungsreihenfolge „Capture erfolgreich, Abbruch vor Rebuild-Reparatur, späterer Rebuild/Restart mit bereits vorhandenem Protokollsatz" ist nicht nachgewiesen.

**Fachlicher Verstoß:** Verletzt die E3/F18-Zusage „unlesbarer Saldo wird nachweisbar durch den Sollwert ersetzt" sowie die Rebuild-Anforderung, dass Rebuild und Restore wiederholbar und bei offenem Lauf reparierend bleiben (`plan.md:247-254`, `plan.md:319`, `plan.md:543`). Es entsteht zusätzlich ein teilweise gelöschter Aggregatbestand, auch wenn spätere Korrekturen ihn eventuell wieder aufbauen.

**Erwartete Korrektur:** Analog zur persistenten Targetless-Ermittlung (`AccountReconciliationBaselineService.cs:198-221`) müssen unleserliche Salden nicht nur aus frischen Captures, sondern auch aus vorhandenen Protokollsätzen (`PreviousBalanceRaw != null` bzw. entsprechendem Nachweiszustand) ermittelt und dem Rebuild zurückgegeben werden. Ein Regressionstest muss Capture und Rebuild-Reparatur durch einen Neustart/zwei getrennte Aufrufe trennen.

### 2. Mittel — Der E4-Fehlerabschluss nennt weder die Anzahl betroffener Konten noch den geforderten Backup-Ausweg

**Nachweis:**

- Bei nicht konvergentem Lauf werden im Outcome alle Zähler als `0` zurückgegeben (`FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs:223-237`). Persistiert wird nur `run.Fail(code)` (`Zeilen 224-233`); `UnresolvedAccountCount` und die übrigen Anzahlen werden nicht aktualisiert.
- Der Executor wirft danach eine Ausnahme, deren Text nur `AccountReconciliation failed: {code}` enthält (`FinanceManager.Web/Services/Accounts/AccountReconciliationTaskExecutor.cs:71-83`).
- Die Fehlerbenachrichtigung ist generisch: „Der einmalige Kontenabgleich ist fehlgeschlagen und wird beim nächsten Anwendungsstart fortgesetzt…" (`AccountReconciliationNotifier.cs:214-219`, `Pages.de.resx:3967-3969`). Sie enthält keine Anzahl nicht abgleichbarer Konten und keinen Hinweis auf die Wiederherstellung eines Backups.
- Auch der Protokoll-Fehlertext empfiehlt nur Supportkontakt mit Fehlercode, nicht den Backup-Ausweg (`Pages.de.resx:3919-3921`).

**Fachlicher Verstoß:** Der Plan verlangt für E4 ausdrücklich: „der Task nennt die Anzahl" (`plan.md:222`) und bei dauerhaft unlesbarem Ziel: „Der Hinweis nennt die Wiederherstellung eines Backups als Ausweg" (`plan.md:229`). Beides ist nicht umgesetzt. Für `TargetUnreadable` ist die Anzahl grundsätzlich aus den Protokollsätzen bestimmbar; sie ist nicht unbekannt.

**Auswirkung:** Anwender und Support sehen zwar einen technischen Fehler, aber nicht den Umfang der betroffenen Konten und nicht den vorgesehenen Ausweg. Das schwächt die vorgeschriebene Fehlertransparenz des einmaligen Finanzdaten-Abgleichs.

**Erwartete Korrektur:** Beim `Failed`-Abschluss zumindest die Zahl der offenen/nicht abgleichbaren Konten persistieren bzw. im Task-/Benachrichtigungstext ausgeben; für `TargetUnreadable` einen lokalisierten Backup-Wiederherstellungshinweis ergänzen. Die Texte müssen weiterhin ohne Beträge, Kontonamen oder Rohtexte auskommen.

### 3. Mittel — Die Roh-Parsing-Logik ist trotz zentralem Reader mehrfach kopiert

**Nachweis:**

- `SqliteAccountRawReader` stellt bereits zentrale Implementierungen für GUID-Formatierung, Parameter, Buchungs-Rohlesen und Aggregat-Rohlesen bereit (`FinanceManager.Infrastructure/Accounts/SqliteAccountRawReader.cs:14-33`, `88-126`, `151-191`).
- `AccountReconciliationBaselineService` wiederholt denselben Buchungsleser in `CaptureAccountAsync` (`FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs:302-325`), denselben Aggregatleser in `Zeilen 330-367` und nochmals denselben Buchungsleser in `ResolveMissingTargetsAsync` (`Zeilen 477-502`).
- Zusätzlich werden private Kopien von GUID-Formatierung und Parametererzeugung gepflegt (`AccountReconciliationBaselineService.cs:515-523`), obwohl die zentralen Helfer vorhanden sind.
- Die SQL-Statements enthalten mehrfach dieselbe ungeschützte Enum-Zahl `Kind = 0` für `PostingKind.Bank` (`SqliteAccountRawReader.cs:98`, `160`; `AccountReconciliationBaselineService.cs:308`, `336`, `484`).

**Fachlicher Verstoß:** Das ist Copy-Paste von nicht-trivialer Mapping-/Parsinglogik und damit ein direkter Verstoß gegen das Anti-Pattern-Verbot „Copy-Paste Mapping" in AGENTS.md. Es ist kein bloßer Stilhinweis: Korruptionstolerantes Parsing ist sicherheits- und reparaturkritisch. Abweichungen zwischen den Kopien würden unterschiedliche Ergebnisse in Baseline, Korrektur, Monitor und Restore erzeugen.

**Erwartete Korrektur:** `AccountReconciliationBaselineService` verwendet `SqliteAccountRawReader` vollständig; die privaten Helfer entfallen. Falls die Baseline zusätzliche Einzelheiten braucht, gehören sie in eindeutig benannte gemeinsame Ergebnisverträge des Readers. Die Bank-Kind-Bedingung sollte wenigstens zentral dokumentiert bzw. parametrisiert werden.

### 4. Mittel — Ungültige Aggregat-Zeilen-IDs werden zu `Guid.Empty` und machen die Korrektur stillschweigend wirkungslos

**Nachweis:**

- Beim Aggregat-Rohlesen wird die ID ohne Erfolgsprüfung geparst: `Guid.TryParse(idRaw, out var rowId)` (`FinanceManager.Infrastructure/Accounts/SqliteAccountRawReader.cs:170`, entsprechend kopiert in `AccountReconciliationBaselineService.cs:346`). Bei ungültigem Text bleibt `rowId == Guid.Empty`.
- Eine Zeile mit ungültiger ID, aber gültiger Periode und gültigem Betrag wird anschließend als normale lesbare Aggregatzeile behandelt (`SqliteAccountRawReader.cs:188-189`).
- Die Korrektur führt `UPDATE`/`DELETE` ausschließlich über diese ID aus (`FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs:352-365`, `380-388`). Mit `Guid.Empty` trifft das Statement keine Zeile; es gibt keine Zeilenweitergabeprüfung.
- Die Nachkontrolle erkennt die Divergenz danach erneut. Nach höchstens drei Durchgängen endet der Lauf voraussichtlich mit `Unexpected`, obwohl die eigentliche Ursache ein nicht zuverlässig identifizierbarer Datensatz bzw. Datenbankschaden ist.

**Auswirkung:** Ein einzelner korrupt aussehender Aggregatdatensatz kann die Reparatur in eine wiederholte Scheinaktivität ohne Wirkung schicken. Das widerspricht dem Ziel, Korruptionszustände kontrolliert und mit passender Fehlerklasse zu behandeln.

**Erwartete Korrektur:** Ungültige Zeilen-IDs müssen als eigenständiger unleserlicher/korrupter Zustand behandelt werden — entweder als `DatabaseDamaged` nach E5 oder als explizit nicht reparierbarer Befund mit sauberem Protokoll. Keinesfalls darf `Guid.Empty` unmarkiert in eine id-basierte Korrektur gelangen. Ein Test mit ungültiger Aggregat-ID sollte die gewählte Klassifikation belegen.

## Strukturprüfung gegen AGENTS.md

**Erfüllt bzw. positiv festgestellt:**

- Schichten und Ablageorte passen überwiegend: fachliche Verträge unter `FinanceManager.Application/Accounts/`, Entitäten unter `FinanceManager.Domain/Accounts/`, Persistenzimplementierungen unter `FinanceManager.Infrastructure/Accounts/`, API-Verträge unter `FinanceManager.Shared/Dtos/Accounts/`, Hostdienste unter `FinanceManager.Web/Services/Accounts/`, Controller unter `FinanceManager.Web/Controllers/`, ViewModels/Komponenten in den vorgesehenen Web-Verzeichnissen.
- Neue Enums sind in `EnumCoverageTests` ergänzt, einschließlich Begleitenum `EmbeddedPanelPosition.BeforeList`.
- Backup-Vollständigkeit ist strukturell umgesetzt: neue Protokollentitäten werden exportiert und in `SetupImportService` optional importiert; `RequiredDataProperties` wurde nicht hart erweitert. ID-Remapping, Kollisionsvermeidung und atomare Übernahme der Protokollsektion wurden geprüft.
- Benachrichtigungen sind sparsam: Keine Beträge/Kontonamen in allgemeinen Monitor- und Systemmeldungen; die Protokoll-Rohtexte bleiben besitzerbezogen und gekapselt. Executor-Fehler enthalten nur Fehlercodes.
- Die Monitorimplementierung ist read-only, benutzerisolierend, fehlerverträglich je Benutzer und mit Deferral-/Doppelmessungslogik umgesetzt. Der Watchdog besitzt validierte und abgeleitete Konfigurationsgrenzen.
- Der Start- und Recovery-Pfad ist robust strukturiert: `ResumeInterruptedRecovery` läuft vor anderen Startaufgaben, die Zustandsdatei wird atomar geschrieben, `__EFMigrationsLock` ist bei der Legacy-Erkennung ausgenommen, und offene Reconciliation-Läufe werden erneut eingestellt.
- `BackgroundTaskStatusPanel` unterdrückt Abbruch/Entfernen für den Pflichtlauf und erklärt ihn; interne Links wurden relativ geprüft.
- Ressourcen für neue Texte liegen de/en vor; die Architekturtests prüfen eine große Zahl verbindlicher Schlüssel und Platzhalter konsistent.
- Die integritätsrelevanten EF-Konfigurationen enthalten sinnvolle Unique-Indizes und dokumentierte SQLite-Einschränkungen.

**Verletzt:**

- Das Copy-Paste-Verbot (Befund 3).

**Nicht als Befund, aber beobachtet:**

- Die optionalen `new`-Fallbacks in Konstruktoren (z. B. Baseline-Service bzw. `SetupImportService`) sind dokumentierte Schutzmechanismen für ungeschützte Altpfade. Sie bleiben ein Design-Smell, weil sie Abhängigkeiten versteckt selbst erzeugen können, verletzen aber nach den gelesenen Regeln keine eindeutige zwingende Vorgabe und sind inzwischen kommentar- und DI-seitig abgemildert.
- Die Underscore-Migrationsklassennamen sind historisch im Bestand etabliert. Da die Migration fachlich konsistent ist, wird kein Prozessbefund erhoben; die tatsächliche Erzeugungsweise bleibt wie oben unbewiesen.

## Geprüfte Dateien

Schwerpunktmäßig vollständig oder in relevanten Abschnitten geprüft:

- `FinanceManager.Application/Accounts/AccountBaselineCaptureResult.cs`
- `FinanceManager.Application/Accounts/AccountIntegrityFinding.cs`
- `FinanceManager.Application/Accounts/AccountReconciliationErrorCodes.cs`
- `FinanceManager.Application/Accounts/AccountReconciliationProgress.cs`
- `FinanceManager.Application/Accounts/AccountReconciliationRunOutcome.cs`
- `FinanceManager.Application/Accounts/IAccountIntegrityCheckService.cs`
- `FinanceManager.Application/Accounts/IAccountReconciliationBaselineService.cs`
- `FinanceManager.Application/Accounts/IAccountReconciliationService.cs`
- `FinanceManager.Application/IUserMaintenanceGate.cs`
- `FinanceManager.Domain/Accounts/AccountReconciliationAggregateEntry.cs`
- `FinanceManager.Domain/Accounts/AccountReconciliationBootstrap.cs`
- `FinanceManager.Domain/Accounts/AccountReconciliationEntry.cs`
- `FinanceManager.Domain/Accounts/AccountReconciliationRun.cs`
- `FinanceManager.Infrastructure/Accounts/AccountIntegrityCheckService.cs`
- `FinanceManager.Infrastructure/Accounts/AccountIntegrityComparer.cs`
- `FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs`
- `FinanceManager.Infrastructure/Accounts/AccountReconciliationErrorClassifier.cs`
- `FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs`
- `FinanceManager.Infrastructure/Accounts/SqliteAccountRawReader.cs`
- `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`
- `FinanceManager.Infrastructure/AppDbContext.cs`
- `FinanceManager.Infrastructure/Backups/BackupService.cs`
- `FinanceManager.Infrastructure/Common/SqliteLockContentionDetector.cs`
- `FinanceManager.Infrastructure/Common/SqliteRetry.cs`
- `FinanceManager.Infrastructure/Common/UserMaintenanceGate.cs`
- `FinanceManager.Infrastructure/Migrations/20261228233706_AddAccountReconciliation.cs`
- `FinanceManager.Infrastructure/Migrations/20261228233706_AddAccountReconciliation.Designer.cs`
- `FinanceManager.Infrastructure/Migrations/AppDbContextModelSnapshot.cs`
- `FinanceManager.Infrastructure/Notifications/NotificationService.cs`
- `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs`
- `FinanceManager.Infrastructure/Setup/LegacySqliteDatabaseRecovery.cs`
- `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs`
- `FinanceManager.Infrastructure/Setup/SetupImportService.cs`
- `FinanceManager.Shared/ApiClient.AccountReconciliation.cs`
- `FinanceManager.Shared/Dtos/Accounts/*`
- `FinanceManager.Shared/Dtos/Admin/BackgroundTaskType.cs`
- `FinanceManager.Shared/IApiClient.cs`
- `FinanceManager.Web/Components/Accounts/AccountIntegrityHint.razor`
- `FinanceManager.Web/Components/Accounts/AccountReconciliationEntryContext.razor`
- `FinanceManager.Web/Components/Accounts/AccountReconciliationSummary.razor`
- `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor`
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Pages/GenericListPage.razor`
- `FinanceManager.Web/Components/Pages/ListPage.razor`
- `FinanceManager.Web/Components/Shared/HomeNotifications.razor`
- `FinanceManager.Web/Controllers/AccountReconciliationController.cs`
- `FinanceManager.Web/Extensions/BackgroundTaskExtensions.cs`
- `FinanceManager.Web/Extensions/StartupTaskExtensions.cs`
- `FinanceManager.Web/Mappings/*`
- `FinanceManager.Web/ProgramExtensions.cs`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Components/BackgroundTaskStatusPanel.de/en.resx`
- `FinanceManager.Web/Resources/Components/Shared/HomeNotifications.de/en.resx`
- `FinanceManager.Web/Services/Accounts/AccountIntegrityMonitor.cs`
- `FinanceManager.Web/Services/Accounts/AccountIntegrityMonitorOptions*.cs`
- `FinanceManager.Web/Services/Accounts/AccountIntegrityMonitorState.cs`
- `FinanceManager.Web/Services/Accounts/AccountIntegrityMonitorWatchdog.cs`
- `FinanceManager.Web/Services/Accounts/AccountIntegrityNotifier.cs`
- `FinanceManager.Web/Services/Accounts/AccountReconciliationNotifier.cs`
- `FinanceManager.Web/Services/Accounts/AccountReconciliationTaskExecutor.cs`
- `FinanceManager.Web/Services/Accounts/BackgroundTextFormatter.cs`
- `FinanceManager.Web/ViewModels/Accounts/AccountReconciliation*`
- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs`
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/ListRendering.cs`
- `FinanceManager.Web/appsettings.json`
- `FinanceManager.Web/wwwroot/css/app.AccountReconciliation.css`
- `FinanceManager.Web/wwwroot/css/app.GenericPages.css`
- `FinanceManager.Web/wwwroot/css/app.HomeNotifications.css`

Test- und Nachweisartefakte stichproben- bzw. tabellarisch geprüft:

- `FinanceManager.Tests/Architecture/AccountReconciliationResourceTests.cs`
- `FinanceManager.Tests/Architecture/EnumCoverageTests.cs`
- `FinanceManager.Tests/Domain/Accounts/*`
- `FinanceManager.Tests/Infrastructure/Accounts/*`
- `FinanceManager.Tests/Infrastructure/Aggregates/*`
- `FinanceManager.Tests/Infrastructure/Backups/*`
- `FinanceManager.Tests/Infrastructure/Common/*`
- `FinanceManager.Tests/Infrastructure/Migrations/*`
- `FinanceManager.Tests/Infrastructure/Setup/*`
- `FinanceManager.Tests/Web/Services/Accounts/*`
- `FinanceManager.Tests/Web/Components/Accounts/*`
- `FinanceManager.Tests.Integration/Accounts/*`
- `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountReconciliationTests.cs`
- `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliation*Tests.cs`
- `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrity*Tests.cs`
- `FinanceManager.Tests.E2E/Helpers/Reconciliation*`
- `FinanceManager.Tests.E2E/Infrastructure/Reconciliation*`
- `inventory/test-results/unit-tests.txt`, `integration-tests.txt`, `e2e-tests.txt`, `npm-tests.txt`, `build.txt`

Maschinell lesbarer Status: **Befunde vorhanden**
