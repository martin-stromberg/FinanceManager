# Tasks: Integritätsmonitor und nicht blockierender Reconciliationslauf

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Testinfrastruktur | Synthetisches Backup des alten Standes vor der ersten Modelländerung erzeugen und unter `FinanceManager.Tests/TestData/Backups/` ablegen | Offen | — |
| 2 | Testinfrastruktur | Altes Backup gezielt in Unit- und E2E-Projekt einbinden | Offen | — |
| 3 | Testinfrastruktur | `TestDatabaseFile` als alleinigen Besitzer von Datei, `-wal` und `-shm` anlegen (T6, L4) | Offen | — |
| 4 | Testinfrastruktur | Dateimodus `DatabaseFile` ohne `EnsureDeleted` in `TestWebApplicationFactory` ergänzen (T6, L4) | Offen | — |
| 5 | Testinfrastruktur | Modus `UseExistingDatabase` ohne eigene Migration und eigenen Seed ergänzen (L4) | Offen | — |
| 6 | Testinfrastruktur | Hook `PrepareDatabase` vor dem Hoststart ergänzen (L4) | Offen | — |
| 7 | Testinfrastruktur | Hook `ServiceOverrides` nach allen Registrierungen ergänzen (L4) | Offen | — |
| 8 | Testinfrastruktur | `BackgroundTaskRunnerMode` mit `Disabled`, `Automatic` und `Manual` sowie `StartBackgroundTaskRunnerAsync` ergänzen (L4) | Offen | — |
| 9 | Testinfrastruktur | Bootstrap-Administrator nur bei Fehlen anlegen, damit der zweite Start gelingt (L4) | Offen | — |
| 10 | Testinfrastruktur | `InternalsVisibleTo` für Integrations- und E2E-Projekt in `FinanceManager.Tests.csproj` ergänzen (T6) | Offen | — |
| 11 | Testinfrastruktur | Option `EnableIntegrityMonitor` ergänzen; Monitor standardmäßig deaktiviert (L4) | Offen | — |
| 12 | Testinfrastruktur | `FileDatabaseFactoryTests` für Sperre, Neustart, Vorbereitungs-Hook und Runner-Modi schreiben (T6, L4) | Offen | — |
| 13 | Testinfrastruktur | `LegacyDatabaseBuilder` auf Migrationsstand `20261212225705` ohne EF-Historie anlegen (L1, F13) | Offen | — |
| 14 | Testinfrastruktur | `ReconciliationTestServices` für Backup-Tests mit eigenem `ServiceProvider` anlegen | Offen | — |
| 15 | Datenmodell | `AccountReconciliationStatus` anlegen | Offen | — |
| 16 | Datenmodell | `AccountReconciliationEntryStatus` anlegen | Offen | — |
| 17 | Datenmodell | `AccountReconciliationBaselineSource` mit `InterruptedRestore` anlegen (L2) | Offen | — |
| 18 | Datenmodell | `AggregateDeviationKind` mit `Unreadable` anlegen (L3) | Offen | — |
| 19 | Datenmodell | `AccountReconciliationBootstrap` mit dokumentiertem Installationsbezug anlegen | Offen | — |
| 20 | Datenmodell | `AccountReconciliationRun` mit Statusübergängen, `RestoreStartedUtc` und `UnresolvedAccountCount` anlegen (L2, L3) | Offen | — |
| 21 | Datenmodell | `AccountReconciliationEntry` mit unveränderlichen Ausgangswerten, leeren Werten für Unlesbares und einmalig ergänzbarem Sollwert anlegen (L3) | Offen | — |
| 22 | Datenmodell | `AccountReconciliationAggregateEntry` mit Rohtext für unlesbare Werte anlegen (L3) | Offen | — |
| 23 | Datenmodell | `BackgroundTaskType.AccountReconciliation` am Ende ergänzen | Offen | — |
| 24 | Datenmodell | DbSets und Mapping mit Indizes, Präzision und Cascade in `AppDbContext` ergänzen | Offen | — |
| 25 | Datenmodell | Offenen Marker über `HasData` definieren und gegen spätere Änderung kommentieren (P2) | Offen | — |
| 26 | Datenmodell | Migration `AddAccountReconciliation` mit `dotnet ef` gegen eine Wegwerf-Verbindung erzeugen und unverändert lassen | Offen | — |
| 27 | Logik | `AccountIntegrityFinding` mit Fingerprint anlegen | Offen | — |
| 28 | Logik | `AccountBaselineCaptureResult` anlegen (L3) | Offen | — |
| 29 | Logik | `AccountIntegrityComparer` mit exaktem Drei-Ebenen-Vergleich implementieren | Offen | — |
| 30 | Logik | `IAccountReconciliationBaselineService` anlegen | Offen | — |
| 31 | Logik | `EnsureBootstrapAsync` atomar und idempotent implementieren (P2) | Offen | — |
| 32 | Logik | `EnsureCapturedAsync` mit Transaktion je Konto implementieren; bis `Completed` jedes Konto ohne Satz aufnehmen (P1, L2) | Offen | — |
| 33 | Logik | Kennzeichnung `InterruptedRestore` bei gesetztem `RestoreStartedUtc` implementieren (L2) | Offen | — |
| 34 | Logik | Einzelwertlesung und Nachweis unlesbarer Salden, Aggregatwerte und Buchungen implementieren (L3) | Offen | — |
| 35 | Logik | Fehlerklassen E1 bis E5 mit technischen Fehlercodes unterscheiden (L3) | Offen | — |
| 36 | Logik | Einmalige Ergänzung des Sollwerts bei später lesbarer Buchung implementieren (L3) | Offen | — |
| 37 | Logik | `CaptureRestoredAsync` implementieren und `RestoreStartedUtc` danach leeren (P1, L2) | Offen | — |
| 38 | Logik | `IUserMaintenanceGate` anlegen | Offen | — |
| 39 | Logik | `UserMaintenanceGate` anlegen | Offen | — |
| 40 | Logik | Erfassung vor jede Änderung in `RebuildForUserAsync` setzen; ohne speicherbaren Nachweis abbrechen (P1, L3) | Offen | — |
| 41 | Logik | Offene Transaktion des Aufrufers bei der Erfassung im Rebuild mitbenutzen | Offen | — |
| 42 | Logik | Unlesbaren Saldo im Rebuild set-basiert ersetzen (L3) | Offen | — |
| 43 | Logik | Konten mit unlesbarer Buchung aus dem Rebuild ausnehmen (L3) | Offen | — |
| 44 | Logik | `RebuildAggregatesTaskExecutor` an den Gate anbinden und ausgelassene Konten melden (L3) | Offen | — |
| 45 | Logik | `IAccountReconciliationService` anlegen | Offen | — |
| 46 | Logik | `AccountReconciliationService.RunAsync` mit Saldokorrektur je Konto implementieren | Offen | — |
| 47 | Logik | Korrektur falscher, fehlender und überzähliger Aggregatzeilen implementieren | Offen | — |
| 48 | Logik | Ersetzen unlesbarer Salden und Aggregatwerte im Abgleich implementieren (L3) | Offen | — |
| 49 | Logik | Begrenzte Wiederholung mit `SqliteLockContentionDetector` für Erfassung und Korrektur implementieren (L3) | Offen | — |
| 50 | Logik | Fortsetzung offener Läufe implementieren | Offen | — |
| 51 | Logik | Nachkontrolle der Konten mit Protokollsatz mit höchstens drei Durchgängen implementieren | Offen | — |
| 52 | Logik | Abschlusstransaktion mit Vollständigkeitsprüfung und `AccountRemoved` implementieren (L2) | Offen | — |
| 53 | Logik | Owner-gefilterte Leseabfragen für Lauf, Sätze und Details implementieren | Offen | — |
| 54 | Logik | `IAccountIntegrityCheckService` anlegen | Offen | — |
| 55 | Logik | `AccountIntegrityCheckService` mit kurzen Lesetransaktionen implementieren | Offen | — |
| 56 | Logik | Neue Services und Gate in `AddInfrastructure` registrieren | Offen | — |
| 57 | Startup | Altdatenbank vor dem Umbenennen per Checkpoint abschließen (L1) | Offen | — |
| 58 | Startup | Zustandsdatei in `LegacySqliteDatabaseRecovery.Recover` atomar schreiben und nach Erfolg löschen (P2, L1) | Offen | — |
| 59 | Startup | Zustandsdatei nach erfolgreichem Zurückstellen in `TryRestoreOriginalFile` löschen und `-wal`/`-shm` mit entfernen (L1) | Offen | — |
| 60 | Startup | Einordnung einer Datenbankdatei in Legacy, vollständig, unvollständig, fehlend und nicht lesbar implementieren (L1) | Offen | — |
| 61 | Startup | `__EFMigrationsLock` in `IsUserTable` ausnehmen (L1) | Offen | — |
| 62 | Startup | Markertabelle in `CopyData` ausnehmen und den Ausschluss loggen (L1) | Offen | — |
| 63 | Startup | `ResumeInterruptedRecovery` mit Zustandstabelle Z1 bis Z6 implementieren (P2, L1) | Offen | — |
| 64 | Startup | `ResumeInterruptedRecovery` als ersten Datenbankschritt in `ApplyMigrationsAndSeed` aufrufen | Offen | — |
| 65 | Startup | Bootstrap und Enqueue offener Läufe in `SchemaPatcher` vor der Valuta-Prüfung ausführen | Offen | — |
| 66 | Startup | Valuta-Prüfung um fehlende Nicht-Bank-Aggregate ergänzen | Offen | — |
| 67 | Backup/Restore | `AccountReconciliationRunBackupDto` mit Defaults, `ToBackupDto` und `AssignBackupDto` ergänzen | Offen | — |
| 68 | Backup/Restore | `AccountReconciliationEntryBackupDto` mit Defaults, `ToBackupDto` und `AssignBackupDto` ergänzen | Offen | — |
| 69 | Backup/Restore | `AccountReconciliationAggregateEntryBackupDto` mit Defaults, `ToBackupDto` und `AssignBackupDto` ergänzen | Offen | — |
| 70 | Backup/Restore | `AccountReconciliationBootstrapBackupDto` ergänzen | Offen | — |
| 71 | Backup/Restore | Vier optionale Sektionen in `BuildBackupDataAsync` exportieren | Offen | — |
| 72 | Backup/Restore | Lauf, Sätze und Details mit `TryGetProperty`-Guard und Id-/Besitzer-Zuordnung importieren | Offen | — |
| 73 | Backup/Restore | Nichtübernahme des Markers im Import begründen | Offen | — |
| 74 | Backup/Restore | Ersetzenden und zusammenführenden Import für vorhandene Läufe unterscheiden | Offen | — |
| 75 | Backup/Restore | Erfassung vor `ClearUserDataAsync` ergänzen; ohne speicherbaren Nachweis vor dem Löschen abbrechen (P1, L2, L3) | Offen | — |
| 76 | Backup/Restore | `RestoreStartedUtc` vor dem Löschen speichern (L2) | Offen | — |
| 77 | Backup/Restore | Konten beim Import sofort mit dem Saldo aus dem Backup anlegen (L2) | Offen | — |
| 78 | Backup/Restore | Protokollsektionen als letzten Datenschritt in einer Transaktion übernehmen (L2) | Offen | — |
| 79 | Backup/Restore | `CaptureRestoredAsync` vor dem abschließenden Rebuild aufrufen (P1, L2) | Offen | — |
| 80 | Backup/Restore | Optionale Konstruktorparameter für Erfassung und Gate in `SetupImportService` ergänzen und `ImportAsync` anbinden | Offen | — |
| 81 | Backup/Restore | Erfassung und gemeinsamen Gate in `BackupService.ApplyAsync` auflösen und an den Importer übergeben | Offen | — |
| 82 | Backup/Restore | Offenen Lauf nach Erfolg, Importfehler und Abbruch in `BackupService.ApplyAsync` erneut einstellen (L2) | Offen | — |
| 83 | Backup/Restore | Konto-Id in `account-integrity:`-Schlüsseln beim Import umsetzen | Offen | — |
| 84 | Backup/Restore | Importschrittzahl von 43 auf 44 anpassen | Offen | — |
| 85 | Backup/Restore | Beibehaltung des Protokolls in `ClearUserDataAsync` kommentieren | Offen | — |
| 86 | Hintergrunddienste | `AccountReconciliationNotifier` mit atomarer Zustellung implementieren | Offen | — |
| 87 | Hintergrunddienste | Unterbrechungsmeldung einmal je Versuch implementieren | Offen | — |
| 88 | Hintergrunddienste | Hinweistext für nicht abgleichbare Konten und unterbrochene Wiederherstellung implementieren (L2, L3) | Offen | — |
| 89 | Hintergrunddienste | `AccountIntegrityNotifier` mit 24-Stunden-Regel implementieren | Offen | — |
| 90 | Hintergrunddienste | `AccountReconciliationTaskExecutor` mit bereinigten Fehlertexten implementieren | Offen | — |
| 91 | Hintergrunddienste | `AccountIntegrityMonitorState` implementieren | Offen | — |
| 92 | Hintergrunddienste | `AccountIntegrityMonitor` mit Zeitplan, Aufschub und zweiter Messung implementieren | Offen | — |
| 93 | Hintergrunddienste | `AccountIntegrityMonitorWatchdog` implementieren | Offen | — |
| 94 | Hintergrunddienste | Executor in `AddBackgroundTasks` registrieren | Offen | — |
| 95 | Hintergrunddienste | `AddAccountIntegrityServices` anlegen und im Host aufrufen | Offen | — |
| 96 | Konfiguration | `AccountIntegrityMonitorOptions` mit abgeleiteten Werten und Startvalidierung anlegen | Offen | — |
| 97 | Konfiguration | Abschnitt `Workers:AccountIntegrityMonitor` mit fünf Einträgen in `appsettings.json` ergänzen | Offen | — |
| 98 | API | `AccountReconciliationRunDto` anlegen | Offen | — |
| 99 | API | `AccountReconciliationEntryDto` anlegen | Offen | — |
| 100 | API | `AccountReconciliationAggregateEntryDto` anlegen | Offen | — |
| 101 | API | `AccountReconciliationController` mit drei Leseendpunkten anlegen | Offen | — |
| 102 | API | `IApiClient` und `ApiClient.AccountReconciliation.cs` ergänzen | Offen | — |
| 103 | UI | `AccountReconciliationListItem` anlegen | Offen | — |
| 104 | UI | `AccountReconciliationListViewModel` anlegen | Offen | — |
| 105 | UI | `AccountReconciliationAggregateListItem` anlegen | Offen | — |
| 106 | UI | `AccountReconciliationAggregateListViewModel` anlegen | Offen | — |
| 107 | UI | `AccountReconciliationSummary` mit nicht abgleichbaren Konten und unterbrochener Wiederherstellung anlegen (L2, L3) | Offen | — |
| 108 | UI | Darstellung „nicht lesbar“ statt 0 in beiden Listen umsetzen (L3) | Offen | — |
| 109 | UI | Unterart `accounts/reconciliation` mit optionaler Satz-Id in `ListViewModelFactory` ergänzen | Offen | — |
| 110 | UI | Seitentitel in `ListPage` ergänzen | Offen | — |
| 111 | UI | Ribbon-Aktion „Abgleichsprotokoll“ in `BankAccountListViewModel` ergänzen | Offen | — |
| 112 | UI | Neue relative Hinweisziele in `HomeNotifications` ergänzen | Offen | — |
| 113 | UI | Öffnen-Schaltfläche bei Hinweisen ohne bekanntes Ziel ausblenden | Offen | — |
| 114 | Lokalisierung | Neue Texte und fehlenden Schlüssel `Open` in `Pages.de.resx` ergänzen | Offen | — |
| 115 | Lokalisierung | Neue Texte und fehlenden Schlüssel `Open` in `Pages.en.resx` ergänzen | Offen | — |
| 116 | Dokumentation | Anwenderhilfe zu Abgleichsprotokoll, nicht lesbaren Werten, unterbrochenem Restore und Ersetzen eines offenen Laufs unter `Docs/help/` ergänzen | Offen | — |
| 117 | Tests | `EnumCoverageTests` um neues Mitglied und vier Enums ergänzen | Offen | — |
| 118 | Tests | `AccountReconciliationRunTests` schreiben | Offen | — |
| 119 | Tests | `AccountReconciliationEntryTests` schreiben | Offen | — |
| 120 | Tests | `AccountReconciliationAggregateEntryTests` schreiben | Offen | — |
| 121 | Tests | `AccountReconciliationMigrationTests` schreiben | Offen | — |
| 122 | Tests | `AccountReconciliationBaselineServiceTests` schreiben (F14) | Offen | — |
| 123 | Tests | `AccountReconciliationBaselineServiceTests_Unreadable` schreiben (F18, F19) | Offen | — |
| 124 | Tests | `AccountReconciliationServiceTests` schreiben | Offen | — |
| 125 | Tests | `AccountReconciliationServiceTests_Recovery` schreiben (F3, F4, F6, F11) | Offen | — |
| 126 | Tests | `AccountReconciliationServiceTests_Unreadable` schreiben (F18, F19) | Offen | — |
| 127 | Tests | `PostingAggregateServiceBaselineTests` schreiben (F12, F18, F19) | Offen | — |
| 128 | Tests | `AccountIntegrityComparerTests` schreiben | Offen | — |
| 129 | Tests | `AccountIntegrityCheckServiceTests` schreiben | Offen | — |
| 130 | Tests | `UserMaintenanceGateTests` schreiben | Offen | — |
| 131 | Tests | `LegacyRecoveryResumeTests` für Z1 bis Z6, drei Wege ohne Altdatei, behandelte Fehler und WAL schreiben (L1, F13) | Offen | — |
| 132 | Tests | `LegacySqliteDatabaseRecoveryTests` an die Zustandsdatei anpassen | Offen | — |
| 133 | Tests | `SchemaPatcherReconciliationTests` schreiben | Offen | — |
| 134 | Tests | `AccountReconciliationBackupRestoreTests` schreiben | Offen | — |
| 135 | Tests | `AccountReconciliationRestoreInterruptionTests` für Prozessende, Importfehler, fehlenden Nachweis und gemeinsamen Gate schreiben (L2, L3, F16 bis F19) | Offen | — |
| 136 | Tests | `BackupRestoreCoverageTests` und `SetupImportServiceTests` anpassen | Offen | — |
| 137 | Tests | Übrige Backup-Testklassen mit `ApplyAsync` auf `ReconciliationTestServices` umstellen | Offen | — |
| 138 | Tests | `AccountReconciliationNotifierTests` schreiben | Offen | — |
| 139 | Tests | `AccountIntegrityNotifierTests` schreiben | Offen | — |
| 140 | Tests | `AccountReconciliationTaskExecutorTests` schreiben | Offen | — |
| 141 | Tests | `AccountIntegrityMonitorTests` als Unit-Tests schreiben | Offen | — |
| 142 | Tests | `AccountIntegrityMonitorWatchdogTests` schreiben | Offen | — |
| 143 | Tests | `AccountIntegrityMonitorOptionsTests` schreiben | Offen | — |
| 144 | Tests | `HomeNotificationsTests` mit bestehenden, neuen und unbekannten Schlüsseln schreiben | Offen | — |
| 145 | Tests | `AccountReconciliationListViewModelTests` schreiben | Offen | — |
| 146 | Tests | `AccountReconciliationAggregateListViewModelTests` schreiben | Offen | — |
| 147 | Tests | `AccountReconciliationResourceTests` schreiben | Offen | — |
| 148 | Tests | Bestehende Factory-, Kontenlisten- und Startup-Task-Tests bei Bedarf anpassen | Offen | — |
| 149 | Integrationstests | `AccountReconciliationStartupTests` schreiben (AK2, F5, F14) | Offen | — |
| 150 | Integrationstests | `AccountIntegrityMonitorTests` schreiben (F7, F8, F9, F10) | Offen | — |
| 151 | Integrationstests | `ApiClientAccountReconciliationTests` schreiben | Offen | — |
| 152 | E2E-Infrastruktur | Hook zur DB-Vorbereitung in `PlaywrightWebAppFixture` ergänzen (L4) | Offen | — |
| 153 | E2E-Infrastruktur | Beenden und Neustarten mit derselben DB in `PlaywrightWebAppFixture` ergänzen (L4) | Offen | — |
| 154 | E2E-Infrastruktur | Monitor in `PlaywrightWebAppFixture` standardmäßig deaktivieren | Offen | — |
| 155 | E2E-Infrastruktur | `ReconciliationUpgradeWebAppFixture` anlegen | Offen | — |
| 156 | E2E-Infrastruktur | `ReverseProxyForwarder` um Unterbrechen und Fortsetzen erweitern (T5) | Offen | — |
| 157 | E2E-Tests | Upgrade bis Hinweis, Protokoll und Periodendetails abdecken | Offen | — |
| 158 | E2E-Tests | Abschlusshinweis für Benutzer ohne Konten abdecken (T4) | Offen | — |
| 159 | E2E-Tests | Abschlusshinweis bei vollständig konsistenten Konten abdecken | Offen | — |
| 160 | E2E-Tests | Isolation gegenüber fremdem Benutzer und Administrator abdecken | Offen | — |
| 161 | E2E-Tests | Prozessabbruch und Kaltstart abdecken (F1, F2) | Offen | — |
| 162 | E2E-Tests | Fehlschlag, manuellen Rebuild und Wiederaufnahme mit ursprünglichen Werten abdecken (P1, F12) | Offen | — |
| 163 | E2E-Tests | Prozessende während der Legacy-Recovery mit Datei aus `LegacyDatabaseBuilder` abdecken (P2, L1, F13) | Offen | — |
| 164 | E2E-Tests | Saldodivergenz bis zum geöffneten Konto ohne Korrektur abdecken | Offen | — |
| 165 | E2E-Tests | Aggregatdivergenz bis zum geöffneten Konto ohne Korrektur abdecken (T1) | Offen | — |
| 166 | E2E-Tests | Hinweis nach getrennter Verbindung und Neuladen abdecken (T5, F15) | Offen | — |
| 167 | E2E-Tests | Monitor-Ausfall beim Administrator und Unsichtbarkeit beim Benutzer abdecken (T2) | Offen | — |
| 168 | E2E-Tests | Restore des alten Backups über die Oberfläche mit Neustart abdecken (T3) | Offen | — |
| 169 | E2E-Tests | Unterbrochenen Restore bei offenem Lauf mit Neustart und Wiederholung abdecken (L2, F16) | Offen | — |
| 170 | E2E-Tests | Unlesbaren Aggregatwert und unlesbare Buchung bis Hinweis, Protokoll und Rebuild abdecken (L3, F18) | Offen | — |
| 171 | E2E-Tests | Protokoll-Leerzustand, Details und Zurück-Navigation abdecken | Offen | — |
| 172 | E2E-Tests | `HomeNotificationLinksE2ETests` schreiben | Offen | — |
| 173 | E2E-Tests | Screenshots und geometrische Prüfungen für Desktop und mobil ergänzen | Offen | — |
| 174 | E2E-Tests | `AccountIntegrityLoadMeasurementTests` mit Aktivierung per `FM_E2E_PERFORMANCE` schreiben | Offen | — |
| 175 | Abnahme | Build und alle Testsuiten auf dem finalen Stand ausführen | Offen | — |
| 176 | Abnahme | `SecurityPriceErrorRecoveryTests` und `SecurityTrendReversalE2ETests` als Regression einzeln belegen | Offen | — |
| 177 | Abnahme | Screenshots hell/dunkel, Desktop und mobil sichten | Offen | — |
| 178 | Abnahme | Lastmessung gegen den Ausgangsstand ausführen und Grenzen bewerten | Offen | — |
| 179 | Abnahme | Diff auf neue externe Kanäle, Pakete und root-absolute Pfade prüfen | Offen | — |
| 180 | Abnahme | Kalenderzeit-Gatter dem Anwender ankündigen | Offen | — |
| 181 | Abnahme | Kalenderzeit-Gatter über 130 Minuten mit zwei Instanzen am finalen Codestand ausführen (P4) | Offen | — |
| 182 | Abnahme | Kettenmatrix, Stabilitätsbilanz und Snapshots mit echten Befunden füllen | Offen | — |
| 183 | Abnahme | Akzeptierte Restlücke der fehlenden Sonde, unbewiesene Zeitbehauptungen und Migrationssperre im Abnahmebeleg ausweisen (P3, P4) | Offen | — |
| 184 | Abnahme | AK4 als unbewiesen an Projektschritt 7 übergeben | Offen | — |
