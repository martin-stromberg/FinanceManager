# Test-Ergebnisse

Geprüfter Arbeitsbaum: Branch `task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action`, Datum 2026-12-11, lokale Ausführung unter Windows mit Node `v24.15.0`, npm `11.10.0` und .NET SDK `11.0.101`.

## Ergebnis

**Status:** Keine Fehler

Alle lokal auf dem aktuellen Arbeitsbaum ausführbaren Pflichtprüfungen wurden ausgeführt und sind grün. Die planmäßige Remote-Systemabnahme über GitHub Actions (`workflow_dispatch` des Wochenscans sowie reale PR-Checks) ist **noch ausstehend und ausdrücklich nicht als bestanden dokumentiert**, weil der Branch zum Prüfzeitpunkt noch nicht gepusht wurde und kein PR existiert. Sie ist im Abschnitt „Reale End-to-End-Abnahme“ als separater Pflichtschritt nach Push/PR beschrieben.

## Fehlgeschlagene Tests

Keine.

Hinweis zur Ausführungsform: Ein erster Versuch, `dotnet test` zusätzlich mit der klassischen VSTest-Option `--logger "console;verbosity=normal"` zu starten, wurde von der Microsoft.Testing.Platform der xunit.v3-Projekte erwartungsgemäß als ungültige Kommandozeile abgelehnt, bevor irgendein Test lief. Die eigentlichen Testläufe wurden danach mit den im Repository-CI bereits vorgesehenen MTP-kompatiblen Argumenten ausgeführt; diese Läufe sind unten aufgeführt und bestanden.

## Ausgeführte lokale Pflichtprüfungen

| Prüfung | Ausführung | Ergebnis |
|---------|------------|----------|
| npm-Abhängigkeiten installieren | `npm ci` | Bestanden, Exit-Code 0. Es erschienen ausschließlich die erwarteten `EBADENGINE`-Warnungen, weil lokal Node `v24.15.0` statt der geforderten `>=26.13` aktiv ist. Dadurch ist die lokale npm-Ausführung kein Ersatz für die spätere Node-26-CI-Abnahme. |
| Node-Test-Suite | `npm run test:release-version` | Bestanden, Exit-Code 0: 45 Tests, 45 bestanden, 0 fehlgeschlagen, 0 übersprungen. Enthalten sind die neuen Audit-/Workflow-Tests sowie die unveränderten Release-/Manifest-Tests. |
| Node-Testabdeckung | `node --test --experimental-test-coverage ...` | Bestanden, Exit-Code 0; erneut 45/45 grün. Gesamtabdeckung der ausgewerteten Skripte: 81,06 % Zeilen, 74,89 % Branches, 82,81 % Funktionen. |
| Echter npm-Security-Lauf | `node scripts/audit-npm-security.mjs` gegen die echte Root-`package-lock.json`, Ausgabedateien bewusst unter `%TEMP%` | Bestanden, Exit-Code 0, Status `PASS`. Rohbefund: 16 npm-Vulnerability-Paketeinträge (14 moderate, 2 high, 0 critical). Bewertung nach Ausnahme-/Kettenlogik: 0 gate-relevante Pakete, 0 nicht ausgenommene high/critical Advisories, 22 ausgenommene high/critical Advisories, 6 moderate report-only Advisories. Aktive Ausnahme: `tar`, `expiresAt: 2027-03-11`. |
| Playwright-CLI aus Root-Lockfile | `node node_modules/playwright/cli.js --version` nach `npm ci` | Bestanden: `Version 1.65.1`; die CLI ist also aus der Root-Lock-Datei ohne `npx playwright@...` aufrufbar. |
| .NET-Restore | `dotnet restore FinanceManager.sln` | Bestanden, Exit-Code 0. Zwei bereits bekannte `NU1510`-Warnungen in `FinanceManager.Web` (`Microsoft.Extensions.Http`, `Microsoft.Extensions.Identity.Core`), keine Fehler. |
| Vollständiger Solution-Build | `dotnet build FinanceManager.sln --no-restore` | Bestanden: 0 Fehler, 2 Warnungen (dieselben `NU1510`-Hinweise), alle Projekte einschließlich der drei Testprojekte erfolgreich gebaut. |
| Unit-/Komponententests | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug ... --filter-not-trait "Category=OsInterface" --coverage ...` | Bestanden, Exit-Code 0: 3156 Tests, 3156 bestanden, 0 fehlgeschlagen, 0 übersprungen, Dauer ca. 58 s. Der Filter entspricht dem CI; eine Suche im Projekt zeigte zum Laufzeitpunkt keinen Test mit diesem Trait, sodass faktisch kein vorhandener Test ausgelassen wurde. |
| Integrationstests | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug ... --coverage ...` | Bestanden, Exit-Code 0: 203 Tests, 203 bestanden, 0 fehlgeschlagen, 0 übersprungen, Dauer ca. 7 min 16 s. Die im Log sichtbaren EF-Core-`Failed executing DbCommand`-Zeilen sind erwartete SchemaPatcher-Prüfungen mit anschließender Meldung „Column ... already exists“ und keine Testfehler. |
| NuGet-Sicherheitsscan | `dotnet list FinanceManager.sln package --vulnerable --include-transitive --format json --output-version 1` | Bestanden, Exit-Code 0. Das JSON enthält alle neun Projekte, aber keine `vulnerabilities`-Treffer; keine vulnerable direkten oder transitiven Pakete gemeldet. |
| YAML-Syntax | PyYAML-`safe_load` aller Workflow-/Action-Dateien | Bestanden: 12 Dateien parsebar (10 Workflow-Dateien unter `.github/workflows` sowie `.github/actions/build-and-package/action.yml` und `.github/actions/security-scan/action.yml`). |
| Diff-Whitespace-/Konfliktprüfung | `git diff --check` | Bestanden, Exit-Code 0, keine Ausgabe. |
| Artefakt-Hygiene | Dateisuche nach temporären Ergebnisdateien | Bestanden: Keine durch diese Testausführung erzeugten `npm-audit-*.log/json`-, `vulnerable-packages-scan.log`-, `update.json`- oder `nul`-Dateien im Arbeitsbaum. Die vorhandene `.github/security/npm-audit-exceptions.json` ist ein fachlicher Konfigurationsbestandteil, und `Docs/features/.../inventory/test-results/npm-audit-baseline.json` ist eine bereits vorhandene Inventurdatei; beide sind keine temporären Testausgaben. |

## E2E-Abdeckung

Geplante System-E2E-Szenarien aus `plan.md`:

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| Manueller `workflow_dispatch` von `security-scan.yml` bis zu den Artefakten `vulnerable-packages-scan` und `npm-audit-scan` | Reale GitHub-Actions-Abnahme, kein Testprojekt | Nicht ausgeführt — vor dem ersten Push/PR technisch nicht möglich; als separater Remote-Pflichtschritt nach Push einzuholen. |
| PR-/Staging-CI nutzt lockfile-basiertes Playwright ohne aktiviertes npm-Gate | Reale PR-CI-Abnahme, kein Testprojekt | Nicht ausgeführt — PR existiert noch nicht; als separater Remote-Pflichtschritt nach PR-Erstellung einzuholen. |

Browser-/UI-E2E-Screenshots sind für diese Anforderung **nicht anwendbar**: Es wurde keine Anwendungs-UI, kein Blazor-Dialog und kein browserbedienbarer Benutzerfluss geändert. Die vollständige `FinanceManager.Tests.E2E`-UI-Suite wurde deshalb bewusst nicht ausgeführt; sie wäre nicht der primäre Nachweis dieser Infrastrukturänderung. Die relevante Browserbezugsprüfung wurde stattdessen über den realen Aufruf der lockfile-basierten Playwright-CLI (`Version 1.65.1`) abgesichert. Der vorhandene Browser-Smoke in der PR-/Staging-CI bleibt Teil der ausstehenden Remote-Abnahme.

## Reale End-to-End-Abnahme

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| Lokaler echter npm-Audit-Happy-Path gegen die reale Root-Lock-Datei und reale npm-Auditdaten | Direkter CLI-Aufruf `node scripts/audit-npm-security.mjs` mit Report-/Log-Ausgabe in temporäre Dateien außerhalb des Repos | Bestanden: Status `PASS`, keine verbleibenden high/critical-Gate-Befunde, befristete `tar`-Ausnahme nachvollziehbar ausgewiesen, moderate Befunde weiterhin report-only sichtbar. |
| Remote-Happy-Path: manueller `workflow_dispatch` von `security-scan.yml` bis zu beiden Upload-Artefakten | GitHub Actions auf dem gepushten Taskbranch | Ausstehend — noch nicht durchgeführt und nicht bestanden, weil der Branch zum Prüfzeitpunkt nicht gepusht war. Nach dem Push auslösen, Run-URL, Einzelschrittstatus und Artefaktinhalte im PR dokumentieren. |
| Remote-PR-Pfad: PR-/Staging-CI ohne npm-Gate, aber mit lockfile-basierter Playwright-Installation | Reale PR-Checks nach PR-Erstellung | Ausstehend — noch nicht durchgeführt und nicht bestanden. Fail-fast zu überwachen; insbesondere `static-checks` (kein npm-Artefakt) und `build-and-test` (Playwright-Installation) prüfen. |

## Sichtprüfung der Abnahme-Screenshots

**Status:** Nicht erforderlich

Begründung: Die Änderung enthält keine UI, keine Browser- oder Dialogflüsse und damit keine abzunehmende sichtbare Anwendungswirkung. Es wurden keine Abnahme-Screenshots erzeugt, weil es keine UI-Szenarien gibt.

## Zusammenfassung

Gezählte automatisierte Testfälle (ohne reine Static-/Scan-Prüfungen):

- Gesamt: 3404
- Bestanden: 3404
- Fehlgeschlagen: 0
- Übersprungen: 0

Aufschlüsselung: 45 Node-Tests + 3156 `FinanceManager.Tests` + 203 `FinanceManager.Tests.Integration`.

## Testabdeckung

**Abdeckung:** Gemessen; zwei getrennte, für diese Infrastrukturänderung relevante Werte.

| Bereich | Abdeckung |
|---------|-----------|
| Node-/Release-/Security-Skripte (`node --test --experimental-test-coverage`) | 81,06 % Zeilen, 74,89 % Branches, 82,81 % Funktionen |
| `scripts/audit-npm-security.mjs` | 86,03 % Zeilen, 74,36 % Branches, 93,55 % Funktionen |
| `scripts/generate-update-manifest.mjs` | 83,64 % Zeilen, 60,00 % Branches, 85,71 % Funktionen |
| `scripts/resolve-release-version.mjs` | 71,88 % Zeilen, 81,36 % Branches, 69,23 % Funktionen |
| .NET-Gesamtbericht aus Unit- und Integrationstests (ReportGenerator, MultiReport aus zwei Cobertura-Dateien) | 72,0 % Zeilen (213132/295620 coverable lines), 56,1 % Branches |

Der .NET-Wert ist der projektweite CI-ähnliche Gesamtwert über alle instrumentierten Assemblies inklusive vorhandener UI-/Test-/DTO-Baseline und liegt über dem im Workflow erzwungenen Schwellwert von 70 %. Er ist für diese Infrastrukturänderung nur ein Regressionssignal; die eigentlich geänderte neue Auditlogik ist JavaScript und wird durch die Node-Abdeckung bewertet.

## Fehlende Tests

Quelle: `Coverage-Daten` plus Änderungsscope.

- Keine fehlenden Tests im Änderungsschema dieser Aufgabe festgestellt: `scripts/audit-npm-security.mjs` ist durch `scripts/audit-npm-security.test.mjs` direkt getestet; Workflow-/Action-Konventionen sind durch `scripts/workflow-security.test.mjs` direkt getestet; die geänderten NuGet-Versionen wurden durch Restore, Build, Unit- und Integrationstests sowie den vulnerable-package-scan abgesichert.
- Die projektweite .NET-Coverage-Baseline enthält weiterhin zahlreiche bereits bestehende Dateien unter 80 % bzw. mit 0 % Abdeckung, insbesondere Razor-/UI-Dateien, DTOs, Testhilfsdateien und teilweise nicht durch Integrationstests erreichte Infrastrukturpfade. Diese Bestandslücken werden durch die vorliegende Infrastrukturänderung nicht neu eingeführt und sind nicht als fehlgeschlagene Abnahme dieser Aufgabe gewertet. Sie bleiben unabhängig davon als allgemeine Verbesserungsfläche sichtbar.

## Aufzuräumende/entfernte temporäre Ausgaben

Die Testläufe schrieben TRX-, Cobertura-, npm-Audit-Report- und Logdateien ausschließlich in temporäre Pfade unter `%TEMP%` (`fm-issue662-*`). Diese temporären Dateien und Verzeichnisse wurden nach der Auswertung entfernt. Im Repository verbleiben keine dauerhaften Testausgaben dieser Ausführung.
