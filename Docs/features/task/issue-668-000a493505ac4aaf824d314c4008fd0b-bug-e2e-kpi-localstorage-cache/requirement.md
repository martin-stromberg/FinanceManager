# Übersetzte Anforderung

## Ausgangslage

GitHub-Issue #668 beschreibt einen Fehlschlag des E2E-Tests `FinanceManager.Tests.E2E.KpiLocalStorageE2ETests.EnableCache_HomeKpiDataIsPersistedInLocalStorage` im CI-Lauf zu PR #648. Der Test erwartete den user-scoped LocalStorage-Schlüssel `fm.kpi.{userId}.home.kpi.list`, las aber `null`. Der Gesamtcheck blieb wegen `continue-on-error: true` im E2E-Schritt grün.

## Ziel

1. Die Grundursache ist anhand des CI-Traces und des Codes klassifiziert.
2. Bei aktiviertem KPI-Cache werden die KPI-Liste und numerische KPI-Werte nach erfolgreichem Laden der Startseite verlässlich user-scoped in den Browser-LocalStorage geschrieben.
3. Der E2E-Test synchronisiert sich auf den tatsächlichen Cache-Schreibvorgang statt nur auf die Sichtbarkeit des KPI-Werts und läuft wiederholt stabil.
4. Diagnose- und CI-Sichtbarkeit sind geklärt. Die übergreifende Behandlung best-effort/flaky E2E-Tests bleibt ausdrücklich den Issues #555 und #667 zugeordnet; dieser Fix ändert nicht das gesamte E2E-Gate.

## Akzeptanzszenarien

### Szenario 1: Cache aktiviert, Startseite wird geladen

Gegeben ein authentifizierter Benutzer mit aktivierter Option `CacheKpisInLocalStorage` und mindestens einem numerischen Startseiten-KPI,
wenn die Startseite vollständig interaktiv geladen wird,
dann existieren im LocalStorage zeitnah die Schlüssel `fm.kpi.{userId}.home.kpi.list` und `fm.kpi.{userId}.home.kpi.numeric-{kpiId}` mit nicht leeren Werten.

### Szenario 2: Initiale Render-Reihenfolge

Gegeben die Startseite wird mit aktiviertem Cache geladen,
wenn die asynchrone Initialisierung der Seite und der KPI-Komponenten unterschiedlich schnell abgeschlossen wird,
dann darf kein KPI-Cache-Lese- oder -Schreibzugriff vor der vollständig initialisierten Cache-Konfiguration erfolgen.

### Szenario 3: Cache deaktiviert

Gegeben ein Benutzer hatte zuvor KPI-Cache-Einträge,
wenn er die Option deaktiviert und speichert,
dann werden die `fm.kpi.*`-Einträge entfernt. Dieses bestehende Verhalten bleibt erhalten.

### Szenario 4: Teststabilität

Gegeben der gehärtete E2E-Test,
wenn er wiederholt lokal ausgeführt wird,
dann besteht er ohne feste Sleep-Wartezeiten und ohne von der zufälligen Sichtbarkeits-Reihenfolge einzelner Tiles abzuhängen.

## Abgrenzung

- Die allgemeine E2E-Laufzeit, Parallelisierung, Quarantäne/Flaky-Test-Strategie und CI-Gate-Architektur werden nicht in diesem Issue gelöst; sie sind ausdrücklich #555 und #667 zugeordnet.
- Keine Änderung am fachlichen Verhalten des opt-in KPI-Caches außer der verlässlichen Initialisierungs-/Schreibreihenfolge.
