# Reconciliationsnachweis — Schritt 7

Status: in Durchführung — wird fortgeschrieben.

## Gegenstand

Nachweis gemäß project-plan.md Schritt 7: „Im selben Pre-Release-Nachweis ist außerdem zu prüfen, dass der einmalige Reconciliationslauf des Buchungskerns tatsächlich nicht blockierend gelaufen ist, persistent protokolliert wurde und die vorgesehene Benachrichtigung ausgelöst hat."

## unbewiesen

- Produktiv-representativer Erstlauf am Zielsystem (Testsystem über MCP) — abhängig von Merge (clarifications.md C3) und MCP-Erreichbarkeit. Der hier dokumentierte Generalproben-Nachweis auf der inhaltsidentischen lokalen Verifikationsinstanz ersetzt diesen nicht vollständig, weist aber Mechanik, Persistenz und Nichtblockierung mit dem realen Referenzdatenbestand nach.
- Watchdog-Dauerbetrieb/24h-Wiederholregel — dem Dauerbetrieb vorbehalten (Bewusste Zurückstellung laut plan.md).

## kaputt

Keine (Stand Verifikationsbeginn).

## unbekannt

- Reale Laufzeit des Erstlaufs gegen den vollständigen Produktivbestand (38.717 Postings) — wird hier erstmals gemessen.

## Mechanik (selbst gelesen, Produktivcode)

- Bootstrap: `AccountReconciliationBaselineService.EnsureBootstrapAsync` legt je Benutzer genau einen `AccountReconciliationRun` an (Singleton-Marker `AccountReconciliationBootstraps`, idempotent, transaktional doppelt geprüft) — `FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs:101-136`.
- Restore-Einbindung: `SetupImportService` ruft vor der ersten Datenmutation `EnsureCapturedAsync` (Vorab-Baselines; Abbruch bei Unvollständigkeit vor jeder Änderung, Zeile 245-248) und nach dem Import `CaptureRestoredAsync` (Zeile 1826) — restore-sicher, mit Restore-Marker.
- Ausführung: `AccountReconciliationTaskExecutor` (Web/Services/Accounts) führt den Lauf als Hintergrundtask aus — nicht im Request-/Startpfad, damit nicht blockierend.
- Benachrichtigung: `AccountReconciliationNotifier` persistiert die Abschlussbenachrichtigung benutzersichtbar.
- Protokoll: `api/accounts/reconciliation/entries` liefert je Konto persistent alt/neu/Differenz.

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

Verbleibende Einschränkung: Der produktiv-repräsentative Erstlauf am **Testsystem** (update-Sequenz einer bestehenden Installation statt Reproduktion über Marker-Reset) bleibt dem produktiven Nachweis nach dem automatischen Update vorbehalten und ist weiter als unbewiesen geführt, bis er über MCP (`fm_task_status`/`fm_admin_notifications`) belegt ist.
