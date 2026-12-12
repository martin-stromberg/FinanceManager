# Bestand: Composite Action `.github/actions/security-scan` und Einbindungen

## Datei und Zweck

Datei: `.github/actions/security-scan/action.yml`

Die Composite Action ist aktuell ausschließlich ein NuGet-Vulnerability-Gate. Die Beschreibung in Zeilen 3-8 sagt ausdrücklich:

- Sie führt `dotnet list package --vulnerable` aus.
- Sie wertet die Ausgabe aus und scheitert mit `exit 1`, wenn verwundbare Pakete erkannt werden.
- Sie setzt voraus, dass der Aufrufer bereits `dotnet restore` ausgeführt hat.
- Sie wird sowohl in `pr-staging-ci.yml`/`staging-ci.yml` als Gate 2 als auch im eigenständigen Wochenworkflow verwendet, damit die Scanlogik nicht dupliziert wird.

## Inputs

| Input | Pflicht | Default | aktuelle Verwendung |
|---|---|---|---|
| `solution-path` | nein | `FinanceManager.sln` | Wird an `dotnet list "<input>" package --vulnerable --include-transitive` übergeben (Zeile 26). |
| `artifact-name` | nein | `vulnerable-packages-scan` | Name des hochgeladenen Scanlog-Artefakts (Zeilen 30 und 40). |

Es gibt keinen Input für ein npm-Gate, keinen Severity-Schwellwert, keine Ausnahme-Liste und keinen Schalter zur Unterscheidung zwischen PR-/Staging-CI und Wochenscan.

## Schritte der Composite Action

| Schritt | Zeilen | aktuelle Umsetzung |
|---|---:|---|
| `Scan for vulnerable packages` | 23-34 | PowerShell-Schritt. Führt `dotnet list "${{ inputs.solution-path }}" package --vulnerable --include-transitive` aus, gibt die Ausgabe über `Tee-Object` zugleich aus und in die Variable `$scanOutput`, schreibt sie mit `Out-File` in die feste Datei `vulnerable-packages-scan.log`. Bei Regex-Treffer `has the following vulnerable packages` **oder** `Severity` wird eine GitHub-Error-Annotation geschrieben und mit `exit 1` fehlgeschlagen. Sonst wird `No vulnerable packages found.` ausgegeben. |
| `Upload scan log` | 36-42 | Läuft mit `if: always()` und lädt `vulnerable-packages-scan.log` über `actions/upload-artifact@v7` unter `${{ inputs.artifact-name }}` mit `retention-days: 14` hoch. |

### Beobachtetes Exit-/Erkennungsverhalten

- Der direkte Baseline-Befehl `dotnet list FinanceManager.sln package --vulnerable --include-transitive` endete am 2026-12-11 mit Exit-Code 0, obwohl verwundbare Pakete ausgegeben wurden; Nachweis: [nuget-vulnerable-baseline.log](test-results/nuget-vulnerable-baseline.log) und [nuget-vulnerable-baseline.exitcode.txt](test-results/nuget-vulnerable-baseline.exitcode.txt). Das Gate entsteht daher erst durch die Textauswertung in der Composite Action.
- Die lokale Ausgabe war deutsch lokalisiert (`Schweregrad`, `anfälligen Pakete`) und enthielt die englischen Suchbegriffe `has the following vulnerable packages`/`Severity` nicht in den Tabellenüberschriften. Damit ist die Erkennungslogik in dieser lokalen Locale nicht ohne Weiteres reproduzierbar. Die CI-Läufe verwenden GitHub-hosted Runner; die Workflow-Dateien setzen keine Locale explizit.
- Die Baseline-Ausgabe zeigte unter anderem `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15, `Microsoft.AspNetCore.Mvc.Core` 2.3.14, `Microsoft.Bcl.Cryptography` 10.0.2, `Microsoft.Extensions.Identity.Core` 10.0.15 und `Microsoft.Extensions.Validation` 10.0.13 mit moderaten/high-Befunden. Das ist ein aktueller Scanbefund zum Inventurzeitpunkt, keine Aussage über die ältere Referenz vom 2026-12-06.

## Einbindungen

| Aufrufer | Stelle | Inputwerte | Rolle im Bestand |
|---|---|---|---|
| `.github/workflows/security-scan.yml` | Zeilen 37-41 | `solution-path: FinanceManager.sln`, `artifact-name: vulnerable-packages-scan` | Eigenständiger wöchentlicher Scan, montags 04:00 UTC sowie manuell per `workflow_dispatch`. Vorher: Checkout, `actions/setup-dotnet@v6`, `dotnet restore` (Zeilen 25-35). Kein Node-/npm-Schritt. |
| `.github/workflows/pr-staging-ci.yml` | Zeilen 93-99 | `solution-path: FinanceManager.sln`, `artifact-name: vulnerable-packages-pr` | Gate 2 des Jobs `static-checks` für PRs gegen `staging`; davor `dotnet restore FinanceManager.sln` (Zeilen 80-82). |
| `.github/workflows/staging-ci.yml` | Zeilen 87-92 | `solution-path: FinanceManager.sln`, `artifact-name: vulnerable-packages-staging` | Gate 2 des Jobs `static-checks` bei Push auf `staging`; davor `dotnet restore FinanceManager.sln` (Zeilen 74-76). |

Damit existiert die NuGet-Scanlogik genau einmal in der Composite Action; die drei Aufrufstellen unterscheiden sich praktisch nur im Artefaktnamen.

## Nicht vorhandene Bestandteile

- Kein `npm audit`, keine Node-Einrichtung und keine `package-lock.json`-Bezugnahme in der Composite Action oder im Wochenscan.
- Kein separater Artifact-Upload für npm-Scanlogs.
- Keine Advisory-Ausnahme-Liste und keine JSON-Nachauswertung von `npm audit`.
- Kein GHSA-/Advisory-Scan von GitHub Actions.
- Kein SHA-Pinning-Check für `uses:`-Referenzen.
- Keine Unterscheidung nach Auslöser (`schedule`/`workflow_dispatch`/PR) innerhalb der Composite Action.

## Beziehung zu anderen Workflow-Schritten

- `security-scan.yml` beschreibt in den Kopfkommentaren Zeilen 3-7 das Duplikatsvermeidungsprinzip: PR-Zeitscan in `pr-staging-ci.yml`/`staging-ci.yml` und Wochenscan verwenden dieselbe Composite Action.
- `pr-staging-ci.yml` und `staging-ci.yml` enthalten zusätzlich `npm ci` und `npx playwright@1.64.1 install --with-deps` im späteren `build-and-test`-Job. Diese npm-/Playwright-Schritte sind nicht Teil des Security-Gates und laufen getrennt vom `static-checks`-Job.
