# Plan-Gegenprüfung

## unbewiesen

- Die gesamte Umsetzung und alle Kettenglieder. Geprüft wurde nur der Plan, ergänzt durch lesenden Abgleich mit dem Bestandscode. Es wurden keine Tests ausgeführt.
- AK4 bleibt bis zur Prüfung in Projektschritt 7 unbewiesen, auch nach vollständiger lokaler Abnahme.
- Die 24-Stunden-Wiederholregel in echter Zeit, Betrieb über mehr als 130 Minuten, physischer Wirt-Neustart und Verhalten auf der Zielplattform. Der Plan weist dies korrekt aus.
- Bewusst akzeptierte Restlücke (Entscheidung 2A vom 2026-12-28): Ein Monitor, der fälschlich nie etwas findet, kann im Dauerbetrieb unentdeckt bleiben. Dokumentiert in „Sonde und Alarmweg“ und G11.

## kaputt

- Keine. Die in der zweiten Gegenprüfung gemeldeten Defekte (dauerhaft blockierbarer Start nach Legacy-Recovery, unterbrochener Restore ohne Protokoll, unlösbare Blockade durch unlesbare Werte) sind im überarbeiteten Plan adressiert und gegen den Bestand verifiziert.

## unbekannt

- Zahl und Ursache divergierender Konten sowie die Laufzeit des Abgleichs auf dem echten Bestand (extern, Projektschritt 7).
- Verhalten des Restores, wenn die vorgeschaltete Erfassung wegen E1/E5 scheitert: Der Plan legt den Abbruch vor `ClearUserDataAsync` mit wiederholbarer Meldung fest; die fachliche Wirkung auf den Anwender im Einzelfall bleibt betrieblich zu beobachten.

Umgebungsreferenz: laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| PC3, gilt für alle Befunde | `53af73a0`; Planartefakte uncommittet | Windows, nur Dateilesezugriff | keine Anwendung gestartet | keine | keine | lokaler Lesezugriff | keine Laufzeitprüfung | r2 / 2026-12-28 |

## Ergebnis

**Status:** Plan vollständig

**Offene Lücken:** 0

Von den 4 Lücken der zweiten Gegenprüfung sind alle geschlossen (L1 bis L4). Die 11 Lücken der ersten Gegenprüfung bleiben geschlossen.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| AK1: Divergenzen erkennen und aktiv melden, ohne zu korrigieren | Lesender Drei-Ebenen-Vergleich je Konto × `DateKind` × `Period` × `PeriodStart` mit gemeinsamem `AccountIntegrityComparer`, zwei Messungen im Abstand von 60 s, Hinweis nur an den Kontobesitzer | E2E `AccountIntegrityNotificationTests` für Saldo und Aggregate mit Rücklesen; `RunPassAsync_ShouldNeverCallWriteServices_WhenDivergenceExists`; Lastmessung | Abgedeckt |
| AK2: Start nicht blockiert; alter Wert, neuer Wert und Differenz persistent | `HasData`-Marker, atomarer Bootstrap in einer Transaktion, Erfassung vor jeder Überschreibung, Transaktion je Konto, unbedingtes Re-Enqueue offener Läufe, Zustandstabelle Z1 bis Z6, E1 bis E5 für unlesbare Werte | Upgrade-, Restart-, Restore- und Unreadable-E2E; F1 bis F6, F12 bis F14, F16 bis F19; Startup-Integrationstest mit Health unter angehaltenem Lauf | Abgedeckt |
| AK3: Benachrichtigung nach Abschluss mit verweisbarer Protokollstand | `NotifiedUtc` in einer Transaktion mit dem Hinweis, Nachzustellung durch Monitor, Schlüssel `account-reconciliation:*` führt zu `list/accounts/reconciliation`, Protokoll- und Periodendetails | E2E für Upgrade, leere/konsistente Konten, Isolation, Restore, Protokollansicht, getrennte Verbindung (F15) | Abgedeckt |
| AK4: Realer Lauf im ersten bereitgestellten Zielstand | Übergabe an Projektschritt 7, Kettenglieder G1 und G14 | Extern, ausdrücklich unbewiesen | Abgedeckt als externe Übergabe; Nachweis unbewiesen |
| AK5: Vorhandener Mechanismus, persistent, Verweis auf Differenzen, kein neuer externer Kanal | Ausschließlich `INotificationWriter`/`INotificationWriter.CreateForAdminsAsync`; persistente `Notification`-Zeile mit `TriggerEventKey`; Diff-Prüfung: keine neuen Pakete oder Netzaufrufe | E2E-Verbindungsfall F15, `HomeNotificationLinksE2ETests`, API- und Notifier-Tests | Abgedeckt |

### Schließung der Lücken aus der zweiten Gegenprüfung

| Lücke | Befund damals | Schließung im aktuellen Plan | Status |
|---|---|---|---|
| L1 Legacy-Recovery dauerhaft blockiert | Zustandsdatei ohne berücksichtigtes intaktes Original | `ResumeInterruptedRecovery` mit Inhaltserkennung (Legacy/Vollständig/Unvollständig/Fehlt/nicht lesbar) und Z1 bis Z6; Z3 akzeptiert ein intaktes Original über alle drei Entstehungswege und startet die Recovery neu; Z2 behält eine vollständig kopierte Datenbank; Z4 holt die aufgezeichnete Altdatei zurück; Z5/Z6 und unlesbare Zustandsdatei brechen sicher ab und laufen nach Behebung weiter; `IsUserTable` nimmt `__EFMigrationsLock` aus; Checkpoint vor dem Umbenennen; F13 mit Prozess-Kill und allen Zuständen | Geschlossen |
| L2 Unterbrochener Restore bei offenem Lauf | Wiederhergestellte Konten ohne Protokoll und Korrektur | `RestoreStartedUtc` vor dem Löschen; Konten werden bereits mit dem Backup-Saldo angelegt; Protokollsektionen als letzter Schritt in einer Transaktion; `CaptureRestoredAsync` erfasst fehlende Konten als `InterruptedRestore` und leert das Kennzeichen; `AccountRemoved` für Sätze gelöschter Konten; Re-Enqueue nach jedem Restore-Ende; Hinweis und Protokoll benennen die unvollständige Wiederherstellung; F16, F17, Szenario 12 | Geschlossen |
| L3 Dauerhaft unlesbare Werte blockieren Rebuild/Restore | Kein Ausweg bei dauerhaft unlesbarem Wert | Regeln E1 bis E5: transient (Sperre, voller Datenträger) mit begrenzter Wiederholung, dauerhaft mit gespeichertem Nachweis (E2/E3 korrigierbar, E4 Konto bleibt unverändert und Lauf `Failed`, E5 Datenträgerschaden mit `LogCritical`); Rebuild setzt E3 per `ExecuteUpdateAsync` und lässt E4-Konten aus; Restore bricht bei E1/E5 vor `ClearUserDataAsync` ab und ersetzt bei E4 die Buchungen; „nicht lesbar“ statt 0; F18, F19, Szenario 13 | Geschlossen |
| L4 Dateibasierte Testfactory | Factory lud keine vorhandene DB, löschen sie per `EnsureDeleted`, legte Admin unbedingt an und entfernte den Runner fest | Optionen `DatabaseFile`, `UseExistingDatabase`, `PrepareDatabase`, `ServiceOverrides`, `BackgroundTaskRunnerMode` (Disabled/Automatic/Manual), `EnableIntegrityMonitor`; `TestDatabaseFile` mit Pool-Drain vor dem Löschen von Datei, `-wal`, `-shm`; Bootstrap-Administrator wird nur angelegt, wenn er fehlt, und unter `UseExistingDatabase` gar nicht; `InternalsVisibleTo` für Integration/E2E; Selbsttests; F5, F7 bis F10 und F14 jeweils mit konkreter Umsetzung; E2E-Hooks in `PlaywrightWebAppFixture`, `ReconciliationUpgradeWebAppFixture` (Migrationsstand `20261212225705`) und `ReverseProxyForwarder` | Geschlossen |

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Upgrade → Abgleich → Hinweis → Protokoll und Periodendetails (AK2, AK3, AK5) | `Tests/Accounts/AccountReconciliationUpgradeTests` | Abgedeckt |
| Benutzer ohne Konten → „keine Abweichungen“ und leeres Protokoll (AK3) | `AccountReconciliationUpgradeTests` | Abgedeckt |
| Vollständig konsistente Konten → „keine Abweichungen“, Differenz 0 (AK2, AK3) | `AccountReconciliationUpgradeTests` | Abgedeckt |
| Fremder Benutzer und Administrator sehen weder Hinweis noch Protokoll (AK3, Datenschutz) | `AccountReconciliationUpgradeTests` plus API-Integrationstest | Abgedeckt |
| Prozessende bei `Pending` und während des Laufs; Kaltstart (AK2, AK3) | `Tests/Accounts/AccountReconciliationRestartTests`, F1, F2 | Abgedeckt |
| Fehlschlag → manueller Rebuild im Setup → Neustart → ursprüngliche Werte (AK2, AK3) | `AccountReconciliationRestartTests`, F12 | Abgedeckt |
| Prozessende während der Legacy-Recovery; alle Zustände Z1 bis Z6 (AK2) | `AccountReconciliationRestartTests`, F13 mit `LegacyDatabaseBuilder` | Abgedeckt |
| Falscher Saldo → Hinweis → Konto öffnen, ohne Korrektur (AK1, AK5) | `Tests/Accounts/AccountIntegrityNotificationTests` | Abgedeckt |
| Geänderte und gelöschte Aggregatzeile → Hinweis mit 2 abweichenden Periodenwerten (AK1, AK5) | `AccountIntegrityNotificationTests`, T1 | Abgedeckt |
| Verbindung getrennt → Divergenz → Verbindung wiederherstellen → Neuladen (AK3, AK5) | `AccountIntegrityNotificationTests`, F15 mit `ReverseProxyForwarder.InterruptAsync` | Abgedeckt |
| Monitor-Ausfall → Hinweis nur beim Administrator ohne Finanzdetails (Betriebsvertrag) | `Tests/Accounts/AccountIntegrityMonitorStallTests`, T2 | Abgedeckt |
| Altes Backup im Setup wiederherstellen → Neustart → Protokoll über Ribbon, genau ein Lauf (AK3) | `Tests/Accounts/AccountReconciliationRestoreTests`, T3 mit echter alter Testdatei | Abgedeckt |
| Unterbrochener Restore bei offenem Lauf → Hinweis nennt die Wiederherstellung, Protokoll zeigt alte und neue Konten, Restore wiederholbar (AK2, AK3) | `AccountReconciliationRestoreTests`, F16, F17 | Abgedeckt |
| Unlesbare Werte → „nicht lesbar“ im Protokoll, Rebuild läuft mit Hinweis durch, Restore als Ausweg (AK2, AK3) | `Tests/Accounts/AccountReconciliationUnreadableTests`, F18 | Abgedeckt |
| Protokoll über Ribbon ohne Lauf, Zurück-Navigation, Details mit und ohne Periodenwerte (AK3) | `Tests/Accounts/AccountReconciliationProtocolTests` | Abgedeckt |
| Hinweise mit `security:error:`, `setup:` und unbekanntem Schlüssel (Begleitkorrektur) | `Tests/Home/HomeNotificationLinksE2ETests` | Abgedeckt |
| Start bei angehaltenem Lauf (AK2) | Keiner; Integrationstest `Startup_ShouldServeHealth_WhenReconciliationIsBlocked` | Nicht erforderlich: technischer Zustand; der Nutzerfluss ist durch das Upgrade-Szenario abgedeckt |
| Realer Zielstand (AK4) | Externe Prüfung | Nicht erforderlich in diesem Schritt: Projektschritt 7 |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

**Tragfähige Teile (verifiziert gegen den Bestand)**

- **L1, Zustandsmaschine:** `IsLegacyDatabase` erkennt eine Datenbank über Benutzertabellen und fehlende oder leere `__EFMigrationsHistory`; eine abgebrochene Migration hinterlässt `__EFMigrationsHistory` mit Einträgen und fällt damit in „Unvollständig“. `CopyData` ist eine einzige Transaktion, und keine Migration seedet Benutzer (kein `InsertData` im Migrationsbestand), daher beweist ein Benutzer tatsächlich die abgeschlossene Kopie. Z3 deckt alle drei im Vorbericht genannten Wege zum intakten Original ab; Z4 ist beliebig oft wiederholbar.
- **L2, Gate-Durchreiche:** `BackupService.ApplyAsync` erzeugt `SetupImportService` per `new` (Zeile ~330); der Plan löst `IAccountReconciliationBaselineService` und `IUserMaintenanceGate` per `GetRequiredService` aus demselves Scope auf und übergibt sie — der Singleton-Gate ist damit identisch mit dem der übrigen Pfade. `RebuildForUserAsync` ist der einzige aktive Überschreiber; der Direct-Call aus `SetupImportService` (Zeile 1678) läuft ebenfalls durch ihn.
- **L3, keine vorgetäuschten Werte:** E2/E3 speichern den Nachweis (Rohtext, höchstens 100 Zeichen, nur für den Besitzer, nie im Log) und korrigieren; E4 lässt Konto und Satz unverändert und benennt den Restore als Ausweg; E1/E5 brechen Rebuild und Restore vor jeder Datenänderung ab.
- **L4, Factory-Bedarf belegt:** Die heutige `TestWebApplicationFactory` löscht per `EnsureDeleted`, legt den Bootstrap-Administrator unbedingt an (`userManager.CreateAsync` ohne Existenzprüfung) und entfernt `BackgroundTaskRunner` per Deskriptor — alle drei Punkte erforderten die geplanten Optionen. `SqliteWriteLock` und `SimulatedSqliteBusyCommitInterceptor` sind `internal` und brauchen das geplante `InternalsVisibleTo`; die Projektverweise Integration → Tests und E2E → Integration bestehen bereits.
- **Backup-Vertrag:** Version bleibt 3, Sektionen optional per `TryGetProperty`, nicht in `RequiredDataProperties` (`BackupService`), `ClearUserDataAsync` bleibt bei 28 Schritten und lässt das Protokoll wie `PortfolioKpiConfigurations` unangetastet; die alte Testdatei wird vor der ersten Modelländerung erzeugt.
- **Migration:** `HasData` erzeugt den offenen Marker per `InsertData` ohne manuelles SQL; `CopyData` nimmt die Markertabelle ausdrücklich aus (schützt vor `EnsureCreated()`-Altdateien mit Markerzeile); `LegacyDatabaseBuilder` migriert bis `20261212225705` (verifizierter letzter Stand vor diesem Schritt) und entfernt Historie samt Sperre — der echte Recovery-Pfad wird so end-to-end geprüft.
- **Begleitkorrektur verifiziert:** `HomeNotifications.razor` zeigt die Öffnen-Schaltfläche für jeden nicht leeren `TriggerEventKey`, `NavigateToEventAsync` tut bei unbekannten Schlüsseln nichts, und der resx-Schlüssel `Open` existiert nicht in `Pages.de/en.resx`. Die geplante gemeinsame Zielfunktion behebt beides; das Abschalten wirkungsloser Schaltflächen für `mcp-access:`/`security:trend-reversal:` ist dokumentiert.
- **Kalenderzeit-Gatter:** 130 reale Minuten mit zwei Instanzen; Durchläufe um Minute 2, 62 und 122 sowie Ausfallalarm spätestens um 80 Minuten (60 Intervall + 15 Toleranz + 5 Watchdog-Takt) sind rechnerisch schlüssig; 24-Stunden-Regel und >130-Minuten-Betrieb ausdrücklich unbewiesen.

**Hinweise für die Nachplanung, keine Lücken**

- **Zusammenführender Import bei offenem Lauf:** Neue Konten aus einem Merge-Import werden mit Quelle `Existing` erfasst; ihre noch nicht aufgebauten Aggregate können daher als „fehlend“ protokolliert werden, obwohl der am Importende folgende Rebuild sie ersetzt. Der Protokollsatz bleibt faktisch korrekt (Wert zum Erfassungszeitpunkt), die Darstellung kann aber nachrichtlich wirken. Optional die `InterruptedRestore`-Kennzeichnung oder einen eigenen Quellenwert für Import-Übernahmen prüfen.
- **Z4-Vereinfachung:** Während einer Recovery wird jede nicht als Legacy/Vollständig erkennbare Datei am Datenbankort als Rest des abgebrochenen Versuchs behandelt und entfernt. Eine fremd abgelegte gültige Datei an diesem Ort ginge verloren; der Plan dokumentiert die Annahme, ein Ausweg über Z5/Z6 existiert nicht. Bewusst akzeptabel, sollte dem Betreiber in der Fehlermeldung bewusst bleiben.
- **Gleichzeitiger `EnsureBootstrapAsync`:** Zwei Benutzerkontexte können den offenen Marker parallel sehen; der Verlierer der Transaktion schlägt fehl und muss den Vorgang wiederholen. Der Fehler ist wiederholbar und selbstheilend (Marker danach geschlossen), für Restore/Rebuild nur ein vorübergehender Abbruch.
- **Eindeutigkeit der Periodendetails:** Der Index `EntryId + DateKind + Period + PeriodStart` ist bei `Unreadable`-Details mit leeren Dimensionsfeldern in SQLite nicht deduplizierend (NULL-Werte). Der Schreibpfad ist je Konto atomar, ein praktischer Duplikatfall ist nicht erkennbar.
- **Ungenauigkeit im Plantext (kein Designfehler):** „Test-Overrides greifen zu spät“ gilt für `ServiceOverrides`, nicht für `ConfigurationOverrides`; der Modus `Manual` erfordert dennoch die geplante Registrierungskontrolle, weil `BackgroundTasks:Enabled` binär ist und der Runner per `AddHostedService` automatisch startet.
- **`RestoreStartedUtc` bei `Completed`-Lauf:** Der Plan setzt das Kennzeichen im Fluss des offenen Laufs; bei bereits abgeschlossenem Lauf bleibt es voraussichtlich ungesetzt. Sollte es doch gesetzt werden, ist es folgenlos (kein weiterer Lauf), beim Export harmlos.

**Status:** `Plan vollständig` — offene Lücken: 0
