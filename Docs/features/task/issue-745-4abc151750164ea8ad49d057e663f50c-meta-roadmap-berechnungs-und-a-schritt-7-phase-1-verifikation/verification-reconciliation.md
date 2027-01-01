# Reconciliationsnachweis — Schritt 7

Status: produktiver Erstlauf am 2027-01-01 nachgewiesen; Watchdog-Dauerbetrieb bleibt bewusst ausstehend.

## Gegenstand

Nachweis gemäß project-plan.md Schritt 7: „Im selben Pre-Release-Nachweis ist außerdem zu prüfen, dass der einmalige Reconciliationslauf des Buchungskerns tatsächlich nicht blockierend gelaufen ist, persistent protokolliert wurde und die vorgesehene Benachrichtigung ausgelöst hat."

## unbewiesen

- Direkte Sichtung der persistenten Protokoll-Endpunkte am produktiven Zielsystem — über MCP nicht verfügbar; der produktive Nachweis ist deshalb zusammengesetzt aus Taskstatus, Abschlussbenachrichtigung und unabhängiger Saldenverifikation. Persistenz und Protokollstruktur selbst sind am realen Referenzbestand in der Generalprobe sowie am Original-Artefakt direkt nachgewiesen.
- Watchdog-Dauerbetrieb/24h-Wiederholregel — dem Dauerbetrieb vorbehalten (Bewusste Zurückstellung laut plan.md).

## kaputt

Keine (Stand Verifikationsbeginn).

## unbekannt

- Keine fachlich offene Unbekannte mehr zum produktiven Erstlauf; die produktiv gemessene Ausführungsdauer betrug 11,839 s (siehe Durchführungsprotokoll).

## Mechanik (selbst gelesen, Produktivcode)

- Bootstrap: `AccountReconciliationBaselineService.EnsureBootstrapAsync` legt je Benutzer genau einen `AccountReconciliationRun` an (Singleton-Marker `AccountReconciliationBootstraps`, idempotent, transaktional doppelt geprüft) — `FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs:101-136`.
- Restore-Einbindung: `SetupImportService` ruft vor der ersten Datenmutation `EnsureCapturedAsync` (Vorab-Baselines; Abbruch bei Unvollständigkeit vor jeder Änderung, Zeile 245-248) und nach dem Import `CaptureRestoredAsync` (Zeile 1826) — restore-sicher, mit Restore-Marker.
- Ausführung: `AccountReconciliationTaskExecutor` (Web/Services/Accounts) führt den Lauf als Hintergrundtask aus — nicht im Request-/Startpfad, damit nicht blockierend.
- Benachrichtigung: `AccountReconciliationTaskExecutor` ruft bei einem abgeschlossenen Lauf `AccountReconciliationNotifier.DeliverResultAsync` unmittelbar als Teil der Laufcompletion auf; die Benachrichtigung kann daher bereits kurz vor der finalen Taskstatus-Markierung persistiert sein. Die Nachholzustellung (`DeliverPendingAsync`) am Ende eines `AccountIntegrityMonitor`-Passes ist nur der Fallback für den Fall, dass der Prozess zwischen Completion und Zustellung endet; sie startet frühestens nach `InitialDelaySeconds=120` und typischerweise plus `ConfirmationDelaySeconds=60`.
- Protokoll: `api/accounts/reconciliation/entries` liefert je Konto persistent alt/neu/Differenz. Dieser Endpunkt ist über MCP nicht verfügbar; der produktive Nachweis muss deshalb aus Taskstatus, Abschlussbenachrichtigung und einer unabhängigen Saldenverifikation über `fm_account_balance_history` (rc.15) zusammengesetzt werden. Die Benachrichtigung selbst enthält bewusst nur Anzahlen, niemals Beträge oder Kontennamen (`AccountReconciliationNotifier`, Textvertrag).

## Durchführungsprotokoll

### Generalprobe lokale Verifikationsinstanz (2026-12-31, 21:59 UTC) — NACHWEIS ERBRACHT

Vorgeschalteter Befund (verifikationsrelevante Umgebungsfalle, kein Produktdefekt im Hauptfall): Der Bootstrap war auf dieser Instanz bereits um 20:21 UTC gelaufen — **vor der Provisionierung des ersten Benutzers** — und hatte daher 0 Runs angelegt (`AccountReconciliationBootstraps.CompletedUtc` gesetzt, `RunCount 0`). Da `EnsureBootstrapAsync` bei gesetztem `CompletedUtc` idempotent zurückkehrt und weder `EnsureCapturedAsync` noch `CaptureRestoredAsync` selbst einen Run anlegen (CaptureCoreAsync bricht bei `run == null` mit `Empty` ab), erhielt der nachträglich per Restore mit Alt-Daten versorgte Benutzer keinen Reconciliationslauf. Für den Produktiv-Hauptfall (Update einer bestehenden Installation mit bereits vorhandenen Benutzern) ist der Pfad korrekt: Der Bootstrap legt beim ersten Start nach dem Update die Runs an. Der Randfall „Benutzer entsteht nach dem Bootstrap (Neuregistrierung oder Restore in eine frische Instanz)" ist fachlich für Neu-registrierte Benutzer vertretbar (keine Alt-Aggregate vorhanden), für den **Restore-von-Alt-Daten-in-frische-Instanz** jedoch eine echte Lücke — in clarifications.md als C5 eskaliert.

Zur Generalprobe der Mechanik wurde der Bootstrap-Marker in der **Testinstanz** (kein Produktivsystem) einmalig zurückgesetzt (`UPDATE AccountReconciliationBootstraps SET CompletedUtc=NULL`, dokumentierter Eingriff nur auf der Wegwerf-Verifikationsinstanz) und die Instanz neu gestartet. Log-Belege (app-20261231.log, selbst gelesen):

```
22:59:08.805 AccountReconciliationBaselineService: bootstrap completed with 1 runs
22:59:08.812 SchemaPatcher: Enqueued AccountReconciliation task 02087793-... for user 5980f541-...
22:59:09.139 BackgroundTaskRunner: Task of type AccountReconciliation started
22:59:13.029 AccountReconciliationService: Reconciliation run c90c3209-... completed with 11 accounts
22:59:13.093 AccountReconciliationNotifier: Reconciliation result notification delivered (status Completed)
```

Befehl: `python verify_reconciliation.py http://localhost:5003` — Ausgabe (gekürzt): Status Completed (Enum 2), startedUtc 2026-12-31T21:59:09Z, accountCount 11, **11 persistente Protokoll-Einträge** je Konto mit alt/neu/Differenz über `api/accounts/reconciliation/entries` abrufbar; **1 Benachrichtigung** mit Abgleichsbezug: Titel „Kontenabgleich abgeschlossen", Meldung „Der einmalige Kontenabgleich wurde abgeschlossen. Geprüfte Konten: 11. Es wurden keine Abweichungen gefunden."

**Kriterienbewertung (Generalprobe, realer Referenzdatenbestand 38.717 Postings):**

1. **Nicht blockierend — nachgewiesen:** Der Lauf läuft als Hintergrundtask (`BackgroundTaskRunner`), vom SchemaPatcher nur enqueued; die Instanz war ~5 s nach Prozessstart per Health-Endpunkt bedienbar, während der Lauf separat ausgeführt wurde. Der Startpfad blockiert nicht.
2. **Persistent protokolliert — nachgewiesen:** 11 Einträge mit PreviousBalance/NewBalance/Difference je Konto, dauerhaft in SQLite-Tabellen `AccountReconciliationRuns/-Entries` und über die API lesbar. `alt=None` ist erstlaufbedingt (keine Vorab-Baseline in dieser Rekonstruktionsreihenfolge); Differenzen 0 sind erwartbar, weil der Restore die Aggregate bereits neu aufgebaut hatte — die Konsistenzprüfung bestätigt den konsistenten Zustand.
3. **Benachrichtigung ausgelöst — nachgewiesen:** Persistente benutzersichtbare Benachrichtigung „Kontenabgleich abgeschlossen" (Zustellung laut Log um 22:59:13.093, ~4 s nach Laufbeginn).

Laufzeitmessung Erstlauf: rund **4 Sekunden** für 11 Konten / den vollständigen Referenzbestand — die in „unbekannt" registrierte offene Frage ist damit für diesen Datenbestand beantwortet.

Historischer Zwischenstand: Der produktiv-repräsentative Erstlauf am **Testsystem** (update-Sequenz einer bestehenden Installation statt Reproduktion über Marker-Reset) blieb zunächst dem produktiven Nachweis nach dem automatischen Update vorbehalten. Dieser Nachweis ist im folgenden Abschnitt erbracht.


### Produktiver Erstlauf nach dem rc.15-Update (2027-01-01 02:01 UTC) — NACHWEIS ERBRACHT

Der produktive Update-Nachweis wurde ausschließlich lesend über MCP geführt; die extrahierten Rohantworten liegen unversioniert unter `_scratchpad/produktiv_*_nach_update.json`.

**Hintergrundtask:**

- Task `dd225295-e324-409d-9b23-68e82f9d46e1`, Typ `AccountReconciliation`, Status **Completed**, `processed/total=1/1`, Warnungen 0, Fehler 0.
- Enqueued **2027-01-01T02:01:03.359227Z**, gestartet **02:01:04.4303322Z**, beendet **02:01:16.2692917Z**. Ausführungsdauer Start→Ende **11,839 s**, Enqueue→Ende **12,910 s**.
- Die Taskliste des neuen Prozesses enthielt keinen `RebuildAggregates`-Task. Da der prozesslokale Taskmanager abgeschlossene Tasks nicht entfernt, ist das als „in diesem Prozess nicht enqueued" zu lesen, nicht als später verlorener Eintrag. Das ist mit dem bedingten Post-Migration-Pfad vereinbar: `RebuildAggregates` wird nur angelegt, wenn Bestandsdaten ohne Valuta-Aggregate vorliegen; diese Bedingung war produktiv offensichtlich nicht erfüllt. Der bedingte Rebuild-Pfad selbst ist damit produktiv nicht ausgeführt worden und bleibt durch die lokale Schritt-3-Verifikation abgedeckt.

**Benachrichtigung:**

- Persistent aktiv: Titel „Kontenabgleich abgeschlossen", Text „Der einmalige Kontenabgleich wurde abgeschlossen. Geprüfte Konten: 11. Es wurden keine Abweichungen gefunden."
- `createdUtc` **2027-01-01T02:01:15.8746546Z**, `triggerEventKey account-reconciliation:completed:469cddb3-064a-408b-8077-9ae557a4756d`. Die Zustellung liegt 0,395 s vor der finalen Task-Endmarkierung und bestätigt die direkte Zustellung im Completion-Pfad; sie wartete nicht auf den Monitor-Fallback.
- Die Zahl aktiver Benachrichtigungen stieg von 17 vor dem Update auf 18 danach; keine ältere Kontenabgleich-Benachrichtigung war aktiv.

**Unabhängige Saldenverifikation:**

Für alle 11 Konten wurde `fm_account_balance_history` mit `from=2027-01-01`, `to=2027-12-31`, `interval=year`, `dateKind=booking`, `reversalMode=includeAll` gelesen und gegen `fm_accounts_overview` geprüft. Ergebnis: **11/11 Konten exakt**, keine Saldenänderung gegenüber der rc.14-Baseline, keine fehlenden oder neuen Konten. Für zehn Konten gilt `currentBalance == endBalance` ohne Zukunftsbuchungen. Beim Girokonto gilt produktiv exakt `currentBalance == endBalance + futurePostingsSum` bei `futurePostingsCount=2`; damit ist die vorher abgeleitete Zukunftskappungsformel live bestätigt. Die konkreten Kontobeträge bleiben aus Datenschutzgründen ausschließlich im unversionierten Rohbeleg. Die frühere rc.14-Stichprobe hatte nur die jeweils neueste sichtbare Buchung gelesen und daher nur eine der zwei Zukunftsbuchungen gesehen.

**Kriterienbewertung produktiv:**

1. **Tatsächlich einmalig gelaufen und abgeschlossen:** nachgewiesen durch den produktiven Taskstatus `Completed` und den eindeutigen Trigger-Event-Key der Benachrichtigung.
2. **Nicht blockierend:** fachlich/architektonisch durch den Hintergrundtask und die lokale Generalprobe nachgewiesen; produktiv konsistent damit, dass SchemaPatcher/Runner den Task bereits 1,1 s nach Einqueue starteten und der erste vollständige rc.15-Adminstatus um 02:01:20 UTC verfügbar war. Eine separate parallel laufende Health-Sonde während der nur 11,8 s dauernden Ausführung wurde nicht gefahren; das wird nicht als eigenständiger Gleichzeitigkeitsbeweis überinterpretiert.
3. **Persistent protokolliert:** die Persistenz der Protokollstruktur ist in der Generalprobe und am Original-Artefakt direkt nachgewiesen. Am produktiven System ist der Protokoll-Endpunkt über MCP nicht erreichbar; als produktiver Ersatznachweis liegen Taskstatus, persistente Abschlussbenachrichtigung und die unabhängige 11/11-Saldenverifikation vor. Das ist eine dokumentierte Nachweisbeschränkung, kein Widerspruch.
4. **Benachrichtigung ausgelöst:** direkt produktiv nachgewiesen.
5. **Keine Abweichungen:** Die Benachrichtigung meldet ausdrücklich „keine Abweichungen"; die unabhängige saldenbasierte Gegenprüfung bestätigt das für alle 11 Konten exakt.
