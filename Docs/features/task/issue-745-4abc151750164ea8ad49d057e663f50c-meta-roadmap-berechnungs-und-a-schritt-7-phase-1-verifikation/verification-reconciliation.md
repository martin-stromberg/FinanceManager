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

(wird nach Abschluss des Restores fortgeschrieben — Befehle: `python3 _scratchpad/verify_reconciliation.py http://localhost:5003`, ergänzend Health-Proben während des Laufs für die Nichtblockierung)
