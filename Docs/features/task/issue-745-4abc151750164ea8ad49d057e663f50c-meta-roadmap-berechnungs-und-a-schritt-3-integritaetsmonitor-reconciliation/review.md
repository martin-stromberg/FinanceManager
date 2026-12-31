# Plan-Review

## unbewiesen

- **AK4 (erster Lauf im bereitgestellten Zielstand mit echten Bestandsdaten)** ist planmäßig und korrekt weiterhin unbewiesen; die Übergabe an Projektschritt 7 (Abnahme-Task 184) ist noch nicht erfolgt. Es liegt kein Beleg vor, der AK4 fälschlich als bewiesen ausweisen würde — die Kennzeichnung im Plan und in der Tasks-Datei ist korrekt.
- **Kalenderzeit-Gatter (130 Minuten, zwei Instanzen, Standardintervalle)** ist nicht ausgeführt. Selbst geprüft: Im Arbeitsbaum existiert kein Gatter-Artefakt und kein Lastmessungs-Ergebnis (Suchraum: Repository ohne `bin/`/`obj/`/`.git`, Muster `*gatter*`, `*load-measurement*`, `*loadmeasurement*result*` — keine Treffer). Damit sind die Claims „stündlicher Monitortakt" und „Ausfallmeldung nach höchstens 80 Minuten in Standardkonfiguration" unbewiesen.
- **Aktivierte Lastmessung** (`FM_E2E_PERFORMANCE=1`, Vergleich gegen Ausgangsstand `17b47cfdad`) ist nicht ausgeführt; der Test ist laut `continue.md` nur compile- und skip-verifiziert (übernommener Berichtswert, nicht selbst nachgeprüft).
- **Voller Build und alle Testsuiten auf dem finalen Stand** (Abnahme-Task 175) sind nicht ausgeführt. Dieses Review hat nur zwei fokussierte Proben selbst ausgeführt (siehe Nachweise unten); die in `continue.md` genannten Suite-Ergebnisse (z. B. 15/15 E2E-Verbund, 275/275 fokussierte Regression, 169/169 UI/Guard) sind **übernommene Berichtswerte** und wurden hier nicht erneut erbracht.
- **Akzeptierte Restlücke der fehlenden Sonde** (Variante A, Anwenderentscheidung 2026-12-28): Ein Monitor, der fälschlich nie etwas findet, bleibt im Dauerbetrieb unentdeckt. Diese Restlücke ist im Plan korrekt als unbewiesen ausgewiesen und wird durch nichts in der Implementierung als bewiesen behauptet — korrekter Zustand, kein Defekt.
- **24-Stunden-Wiederholregel in echter Kalenderzeit, mehrtägiger Dauerbetrieb, physischer Wirt-Neustart, Zielplattform, Zeitumstellung, reale Last** — ausdrücklich unbewiesen, planmäßig nur mit Test-`TimeProvider` bzw. gar nicht geprüft.
- **Kettenmatrix G1–G14, Stabilitätsbilanz und Snapshots S1–S4** sind noch nicht mit echten Befunden gefüllt (Abnahme-Task 182). S5 bleibt planmäßig Projektschritt 7 vorbehalten.
- **Sichtprüfung der Screenshot-Matrix durch einen Menschen/Abnehmer** (Task 177) steht aus; die Screenshots existieren laut Bericht im Testausgabeverzeichnis (nicht im Repo, nicht selbst gesichtet).

## kaputt

- Keine bekannten. Die zwei selbst ausgeführten Testproben auf dem vorhandenen Binärstand waren vollständig grün (siehe Nachweise). Die in `continue.md` dokumentierten Produktfehler (HomeNotifications-Schaltfläche, `setup:`-Route, Mobilfallback der Listen, E4-Ausschluss nach früherer Capture, `NotificationService.ListActiveAsync`-Datumsvergleich) sind laut Bericht behoben und durch Tests abgesichert — die Existenz der zugehörigen Testklassen wurde selbst geprüft, ihre Berichts-Grünheit ist ein übernommener Wert.

## unbekannt

- Anzahl und Ursache divergierender Konten sowie die Laufzeit von Abgleich und Monitor auf dem echten Bestand (wie im Plan, extern).
- Ob der vorhandene Binärstand der Testprojekte exakt dem uncommitteten Quellstand entspricht: Eine Quelldatei (`FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationProtocolTests.cs`) ist neuer als die Unit-Test-DLL; die E2E-/Integrations-DLLs (12:01) sind neuer als die Unit-DLL (11:59). Die selbst ausgeführten Proben laufen deshalb möglicherweise nicht auf dem allerletzten Quellstand — ohnehin ersetzen sie nicht den fälligen finalen Vollauf aus Task 175.

## Umgebungssnapshot der Prüfung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| R1, gilt für alle Befunde dieses Reviews | Branch `task/issue-745-…-schritt-3-integritaetsmonitor-reconciliation`, Ausgangscommit `17b47cfdad` plus vollständig uncommittete Implementierung (41 geänderte Dateien, +5453/−2365, plus neue Dateien); kein Commit seit Implementierungsbeginn | Windows, .NET SDK (net11.0-Ziel), nur lesende Prüfung plus zwei Testproben per `dotnet test --no-build` | Testkonfiguration der Testprojekte | keine | synthetische Testdaten der ausgeführten Tests | lokaler Lese-/Testzugriff | keine Laufzeitprüfung der Anwendung, kein Browser | laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28; Review-Zeitpunkt 2026-12-29 |

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Die Produktimplementierung der Planelemente (Klassen, Enums, Migration, Dienste, API, UI, Testinfrastruktur, Tests) ist flächendeckend vorhanden und wurde stichprobenartig mit eigenen Fundstellen und zwei selbst ausgeführten Testproben verifiziert. Offen sind die Anwenderhilfe (Task 116) sowie sämtliche Abnahme- und Nachweisaufgaben (Tasks 175–184) inklusive Kalenderzeit-Gatter, aktivierter Lastmessung und der bewusst noch nicht erfolgten AK4-Übergabe.

## Selbst erbrachte Nachweise dieses Reviews

| Nachweis | Befund |
|---|---|
| Testprobe 1: `dotnet test FinanceManager.Tests --no-build --filter "EnumCoverageTests\|AccountReconciliationRunTests\|AccountReconciliationEntryTests\|AccountReconciliationAggregateEntryTests\|AccountReconciliationResourceTests"` | **88/88 grün** (1,5 s) — eigenhändig ausgeführt, kein Berichtswert |
| Testprobe 2: `dotnet test FinanceManager.Tests --no-build --filter "Infrastructure.Accounts.AccountReconciliationServiceTests\|AccountIntegrityComparerTests\|AccountIntegrityCheckServiceTests"` | **32/32 grün** (29,3 s) — eigenhändig ausgeführt, kein Berichtswert |
| Fehlende Anwenderhilfe | `grep -ril "Abgleichsprotokoll\|Reconciliationslauf\|unterbrochene Wiederherstellung" Docs/help/` → **keine Treffer**; die vorhandenen `reconcil`-Treffer in `Docs/help/berichtswesen/` und `konten-und-buchungen/` betreffen unverwandte Inhalte (u. a. Teilstring-Abgleich der Kontaktssuche) |
| Keine neuen Produktiv-Pakete | `git diff HEAD` der Produktiv-csproj zeigt keinerlei `PackageReference`-Änderung; csproj-Diff betrifft nur `FinanceManager.Tests(.E2E)` (`None`-Einbindung des Legacy-Backups, `InternalsVisibleTo`) |
| Keine neuen root-absoluten Pfade | Diff der geänderten Razor-Dateien (`HomeNotifications.razor`, `ListPage.razor`) und die neue `AccountReconciliationSummary.razor` enthalten kein `href="/`, `src="/`, `NavigateTo("/` oder `fetch("/`; relative Navigation in `HomeNotifications.razor` Zeile 215 (`list/accounts/reconciliation?back=`) und Zeile 240 selbst gelesen |
| Kein Hand-SQL in der Migration | `grep -c "migrationBuilder.Sql" 20261228233706_AddAccountReconciliation.cs` → **0** |
| Kein Gatter-/Lastmessungs-Artefakt im Repo | Suchraum Repository ohne `bin/`, `obj/`, `.git`; Muster `*gatter*`, `*load-measurement*` → keine Treffer (negative Aussage mit benanntem Suchraum) |

## Umgesetzte Planelemente

Alle Fundstellen wurden in diesem Review selbst gelesen bzw. per `ls`/`grep` verifiziert. Die in der Spalte „Testnachweis" der Tasks-Datei genannten Suite-Ergebnisse sind dagegen überwiegend **übernommene Berichtswerte** aus `continue.md` und tragen den Erfolg nicht allein.

### Datenmodell und Persistenz

- [x] `AccountReconciliationStatus`, `AccountReconciliationEntryStatus`, `AccountReconciliationBaselineSource`, `AggregateDeviationKind` (Enums) — `FinanceManager.Shared/Dtos/Accounts/`; `EnumCoverageTests` zählt 17 Reconciliation-Treffer und ist in Probe 1 grün
- [x] `AccountReconciliationBootstrap`, `AccountReconciliationRun`, `AccountReconciliationEntry`, `AccountReconciliationAggregateEntry` (Entitäten) — `FinanceManager.Domain/Accounts/`; Backup-Records mit Defaults, `ToBackupDto`/`AssignBackupDto` in `AccountReconciliationRun.cs` Zeilen 197–231
- [x] `BackgroundTaskType.AccountReconciliation` am Enum-Ende — `FinanceManager.Shared/Dtos/Admin/BackgroundTaskType.cs` Zeile 25
- [x] DbSets, `HasData`-Marker-Seed mit Kommentar, Indizes/Präzision/Cascade — `FinanceManager.Infrastructure/AppDbContext.cs` Zeilen 437–441, 1102–1106
- [x] Migration `20261228233706_AddAccountReconciliation` (+ Designer), per `dotnet ef` erzeugt, ohne Hand-SQL (0 `migrationBuilder.Sql`-Treffer) — `FinanceManager.Infrastructure/Migrations/`

### Kernlogik (kopfloser Kern zuerst)

- [x] `AccountBaselineCaptureResult`, `AccountIntegrityFinding`, `AccountReconciliationErrorCodes` — `FinanceManager.Application/Accounts/`
- [x] `IAccountReconciliationBaselineService`, `IAccountReconciliationService`, `IAccountIntegrityCheckService` — `FinanceManager.Application/Accounts/`; Implementierungen in `FinanceManager.Infrastructure/Accounts/` (`AccountReconciliationBaselineService.cs`, `AccountReconciliationService.cs`, `AccountIntegrityCheckService.cs`, `AccountIntegrityComparer.cs`, `AccountReconciliationErrorClassifier.cs`, `SqliteAccountRawReader.cs`)
- [x] `IUserMaintenanceGate` — `FinanceManager.Application/IUserMaintenanceGate.cs`; `UserMaintenanceGate` — `FinanceManager.Infrastructure/Common/UserMaintenanceGate.cs` Zeilen 7–11; Singleton-Registrierung `ServiceCollectionExtensions.cs` Zeile 166, Scoped-Registrierungen Zeilen 171–176
- [x] Erfassung vor Überschreiben im Rebuild, E4-Ausschluss, set-basierte Saldenkorrektur — `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` Zeilen 152–161 (Capture zuerst, Ausschlussliste), 264–277 (unlesbarer Saldo per `ExecuteUpdateAsync`, E4-Konto ausgenommen)
- [x] `RebuildAggregatesTaskExecutor` am Gate — `FinanceManager.Web/Services/RebuildAggregatesTaskExecutor.cs` Zeilen 21–30
- [x] Korrektur/Nachkontrolle/Fortsetzung des Abgleichs — durch Probe 2 (`AccountReconciliationServiceTests`, 32/32 im Verbund) selbst belegt

### Startup, Legacy-Recovery, SchemaPatcher

- [x] `ResumeInterruptedRecovery` mit Z1–Z6 — `FinanceManager.Infrastructure/Setup/LegacySqliteDatabaseRecovery.cs` Zeile 619; Aufruf als erster Datenbankschritt in `FinanceManager.Web/Extensions/StartupTaskExtensions.cs` Zeile 76
- [x] `IsUserTable`-Ausnahme `__EFMigrationsLock`, Checkpoint, Zustandsdatei, Markertabellen-Ausnahme in `CopyData` — Klasse `LegacyRecoveryResumeTests` existiert (`FinanceManager.Tests/Infrastructure/Setup/`, 23/23 ist übernommener Berichtswert)
- [x] Bootstrap + Enqueue vor Valuta-Prüfung, ergänzte Nicht-Bank-Valuta-Bedingung — `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs` Zeilen 61, 76, 144 (`EnsureBootstrapAsync`, `EnqueuePendingReconciliationsAsync`), 80–83 (`hasNonBankValuta`)

### Backup und Restore

- [x] Vier optionale Sektionen im Export — `FinanceManager.Infrastructure/Backups/BackupService.cs` Zeilen 858–933
- [x] Erfassung vor `ClearUserDataAsync`, `RestoreStartedUtc` vor dem Löschen, Protokollimport als letzter Datenschritt, `CaptureRestoredAsync` vor dem Rebuild — `FinanceManager.Infrastructure/Setup/SetupImportService.cs` Zeilen 237, 243–252, 1748–1754, 1847
- [x] Importschrittzahl 44/43 — `SetupImportService.cs` Zeile 227 (`Total = 44 - (replaceExisting ? 0 : 1)`)
- [x] `account-integrity:`-Schlüssel-Remapping — `SetupImportService.cs` Zeile 1128
- [x] Re-Enqueue offener Läufe in `finally` nach jedem Restore-Ende — `BackupService.cs` Zeilen 381–389 (`ReenqueueOpenReconciliationAsync` ohne Request-Cancellation)
- [x] Altes Backup als versionierte Testdatei — `FinanceManager.Tests/TestData/Backups/legacy-backup-v3-pre-reconciliation.zip` vorhanden, gezielt eingebunden (csproj-Diff selbst gelesen)

### Hintergrunddienste, Konfiguration, Zustellung

- [x] `AccountReconciliationTaskExecutor`, `AccountReconciliationNotifier` (Schlüssel `account-reconciliation:completed/failed/interrupted` — Zeilen 74/75/176), `AccountIntegrityNotifier` (`account-integrity:{accountId}:{fingerprint}` — Zeile 69), `AccountIntegrityMonitor`, `AccountIntegrityMonitorState`, `AccountIntegrityMonitorWatchdog`, `AccountIntegrityMonitorOptions` — `FinanceManager.Web/Services/Accounts/` (vollständige Dateiliste selbst geprüft)
- [x] Executor-Registrierung — `BackgroundTaskExtensions.cs` Zeile 69; `AddAccountIntegrityServices` — Zeile 85
- [x] Konfigurationsabschnitt `Workers:AccountIntegrityMonitor` — `FinanceManager.Web/appsettings.json` Zeile 53
- [x] `NotificationService.ListActiveAsync`-Korrektur auf vollen UTC-Vergleich — `NotificationService.cs` Zeilen 29–38 selbst gelesen

### API und Oberfläche

- [x] DTOs `AccountReconciliationRunDto`/`EntryDto`/`AggregateEntryDto` — `FinanceManager.Shared/Dtos/Accounts/`
- [x] `AccountReconciliationController` — `FinanceManager.Web/Controllers/`; API-Client-Methoden — `FinanceManager.Shared/ApiClient.AccountReconciliation.cs`
- [x] `AccountReconciliationListViewModel`/`…ListItem`, `AccountReconciliationAggregateListViewModel`/`…ListItem` — `FinanceManager.Web/ViewModels/Accounts/`; `AccountReconciliationSummary.razor` — `FinanceManager.Web/Components/Accounts/`
- [x] Unterart `accounts/reconciliation` mit optionaler Satz-Id — `FinanceManager.Web/ViewModels/ListViewModelFactory.cs` Zeilen 77–84
- [x] Ribbon-Aktion „Abgleichsprotokoll" in `Ribbon_Group_Linked`/Register `LinkedInfo` — `BankAccountListViewModels.cs` Zeilen 165–173
- [x] `HomeNotifications`-Zielfunktion `TryGetEventTarget` (3 Treffer), relative Ziele, keine Schaltfläche ohne Ziel — selbst gelesen; kein root-absoluter Pfad im Diff
- [x] Fehlender Schlüssel `Open` in beiden Sprachen — `Pages.de.resx`/`Pages.en.resx` Zeile 3802; 67 Reconciliation-Treffer in `Pages.de.resx`; `AccountReconciliationResourceTests` in Probe 1 grün

### Testinfrastruktur und Tests

- [x] `TestDatabaseFile`, `FileDatabaseFactoryTests`, `ApiClientAccountReconciliationTests` — `FinanceManager.Tests.Integration/Infrastructure/` bzw. `ApiClient/`
- [x] `LegacyDatabaseBuilder`, `ReconciliationTestServices` — `FinanceManager.Tests/TestHelpers/`; `InternalsVisibleTo` × 2 in `FinanceManager.Tests.csproj`
- [x] Integrationstests `AccountReconciliationStartupTests`, `AccountIntegrityMonitorTests` — `FinanceManager.Tests.Integration/Accounts/`
- [x] E2E-Suiten: `AccountReconciliationUpgradeTests`, `…RestartTests`, `…RestoreTests`, `…UnreadableTests`, `…ProtocolTests`, `AccountIntegrityNotificationTests`, `…MonitorStallTests`, `…LoadMeasurementTests`, `AccountReconciliationVisualEvidenceTests`, `HomeNotificationLinksE2ETests` — `FinanceManager.Tests.E2E/Tests/Accounts/` bzw. `Tests/Home/` (Existenz selbst geprüft; Grünheit der E2E-Läufe ist übernommener Berichtswert aus `continue.md`)
- [x] Unit-/Servicetestklassen der Planmatrix — Domänentests, Baseline-/Service-Tests inkl. `_Unreadable`/`_Recovery`, `PostingAggregateServiceBaselineTests`, `UserMaintenanceGateTests`, `LegacyRecoveryResumeTests`, `SchemaPatcherReconciliationTests`, Backup-/Restore-Interruption-Tests, Notifier-/Monitor-/Watchdog-/Options-Tests, `HomeNotificationsTests` — Existenz flächendeckend selbst geprüft; die dokumentierten Namensabweichungen (z. B. `RunAsync_ShouldFailAfterThreePasses…` statt `RunAsync_ShouldNotComplete_WhenAccountHasNoEntry`) sind in der Tasks-Datei begründet und fachlich plausibel zugeordnet

## Offene Aufgaben

- [ ] **Task 116 — Anwenderhilfe fehlt vollständig.** Der Plan verlangt Hilfe zu Abgleichsprotokoll, nicht lesbaren Werten, unterbrochenem Restore und dem Ersetzen eines offenen Laufs unter `Docs/help/`. Selbst geprüft: kein Treffer für `Abgleichsprotokoll`/`Reconciliationslauf`/`unterbrochene Wiederherstellung` in `Docs/help/` (Suchraum: gesamtes Verzeichnis, rekursiv, case-insensitiv). Klein schließbar: ein Hilfethema unter `Docs/help/` (z. B. `konten-und-buchungen/` oder `systemverwaltung-und-setup/`) mit den vier Inhalten und Indexverweis.
- [ ] **Task 175 — Finaler Build und alle Testsuiten auf dem finalen Stand.** Bisher liegen nur fokussierte Läufe (übernommene Berichtswerte) und die beiden Proben dieses Reviews vor; zudem ist eine E2E-Quelldatei neuer als die Unit-Test-DLL. Klein schließbar: ein vollständiger Build plus Unit-, Integrations-, E2E- und Node-Suiten auf dem unveränderten Endstand.
- [ ] **Task 176 — Regressionseinzelbelege** `SecurityPriceErrorRecoveryTests` und `SecurityTrendReversalE2ETests` einzeln ausführen und belegen.
- [ ] **Task 177 — Sichtprüfung der Screenshot-Matrix** (24 PNGs, Desktop/mobil × hell/dunkel) durch den Abnehmer; die PNGs liegen nur im Testausgabeverzeichnis und sind bislang nicht gesichtet.
- [ ] **Task 178 — Aktivierte Lastmessung** mit `FM_E2E_PERFORMANCE=1` gegen die Baseline des Ausgangsstands `17b47cfdad` (Worktree-Verfahren) ausführen und die fünf Grenzen bewerten; vorher ist der Test nur inert verifiziert (Selbstauskunft des Implementierungsberichts, plausibel durch Skip-Test belegt, aber keine Grenzbewertung).
- [ ] **Task 179 — Diff-Prüfung** auf neue externe Kanäle, Pakete und root-absolute Pfade formal dokumentieren (die Teilaspekte Pakete und root-absolute Pfade sind in diesem Review bereits positiv vorverifiziert, der formale Abnahmebeleg fehlt).
- [ ] **Tasks 180–181 — Kalenderzeit-Gatter:** Ankündigung beim Anwender, dann 130 Minuten reale Kalenderzeit mit zwei Instanzen und Standardintervallen am finalen Codestand. **Achtung:** Jede Produktcode- oder Konfigurationsänderung aus den anderen offenen Aufgaben invalidiert das Gatter — es muss zuletzt laufen (Plan: „Pflicht am Ende").
- [ ] **Task 182 — Kettenmatrix, Stabilitätsbilanz und Snapshots** mit den echten Befunden der ausgeführten Nachweise füllen; aktuell stehen alle Glieder G1–G14 zutreffend auf „unbewiesen".
- [ ] **Task 183 — Abnahmebeleg** mit ausgewiesener akzeptierter Restlücke (fehlende Sonde), den unbewiesenen Zeitbehauptungen (24-h-Regel, Dauerbetrieb, Wirt-Neustart) und dem Migrationssperren-Betriebsrisiko. Bewusst unbewiesene Punkte dürfen dabei nicht als bewiesen erscheinen.
- [ ] **Task 184 — AK4-Übergabe an Projektschritt 7** dokumentieren. AK4 ist und bleibt unbewiesen; die Übergabe ist erst nach der lokalen Abnahme sinnvoll.

## Hinweise

- **Reihenfolgeabhängigkeit:** Tasks 175–179 müssen vor dem Gatter (180/181) abgeschlossen sein, weil das Gatter den finalen, unveränderten Codestand verlangt. Die Anwenderhilfe (116) berührt keinen Produktcode und invalidiert das Gatter nicht, sollte der Übersicht halber aber dennoch vor der Abnahme geschlossen werden.
- **Tasks-Datei:** Die Tasks-Datei wurde gegen die Prüfergebnisse abgeglichen; ihre Stände (1–115, 117–174 `Erledigt`, 116 und 175–184 `Offen`) entsprechen den Befunden dieses Reviews — keine Aktualisierung nötig. Die dortigen Testnachweise der Implementierungstasks sind größtenteils Berichtswerte der Implementierungsteilschritte; Task 175 wird sie auf dem finalen Stand erneut erbringen müssen.
- **Keine Scheinabdeckung festgestellt:** Die dokumentierten Testnamens-Abweichungen (Tasks 124–126, 129) und die dokumentierten Testskalierungen (Busy-Timeout 1 s in F5, Deferral-basierter Ausfall in T2/F10 ohne ausgeführten Rebuild) sind in `continue.md` und den Testnachweisen offen begründet statt verschwiegen. Sie mindern die Beweiskraft an den jeweiligen Rändern (z. B. Zeitfaktor des Sperrverhaltens, Gate-Warte-Aspekt nur auf Service-/Unit-Ebene) und gehören in den Abnahmebeleg (Task 182/183) als Reichweiten-Einschränkung.
- **Interferenz-/Parallelbetriebshärtung** der E2E-Harness (Port-Paar-Sondierung, Bind-Retry, Metadata-Retry) ist dokumentiert und betrifft nur Testcode.
