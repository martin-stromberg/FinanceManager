# Bestand: Testbefehle, Ausgangstests und Testlücken

## Zeitpunkt, Branch und Umgebung

- Inventur-/Testzeitraum: **2026-12-11 06:05-06:32 +0100**; Versionsumgebung explizit erfasst um **2026-12-11 06:12:05 +0100**.
- Branch: `task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action`.
- Commit: `527aaaf781d61a88420700bb7c82b80b93d5a912` („Backmerge from main to staging (#647)", 2026-12-06 07:38:28 +0100).
- Zusätzlich im Arbeitsbaum liegen nur die uncommitteten Lifecycle-Artefakte dieses Feature-Verzeichnisses; Produktcode, Workflows und npm-Manifeste waren unverändert.
- Nachweis der Umgebung: [test-results/environment.txt](test-results/environment.txt).
- Wesentliche Umgebungsdaten: Windows x64, .NET SDK 11.0.101, .NET Runtime 10.0.16 vorhanden, Node v24.15.0, npm 11.10.0, PowerShell 7.6.11, Python 3.13.14, GitHub CLI 2.92.0. `global.json` wählt Microsoft.Testing.Platform, pinnt aber kein SDK.
- Die CI verwendet dagegen `actions/setup-dotnet` mit `10.0.x` und `actions/setup-node` mit Node 26. Das lokale Node erfüllt die in `package.json` geforderte Engine `>=26.13` nicht.
- Microsoft Edge 158.0.4370.61 sowie mehrere Playwright-Browsercaches (u. a. Chromium/Headless Shell 1200-1255, Firefox, WebKit) sind lokal vorhanden; Nachweis [test-results/playwright-browser-environment.log](test-results/playwright-browser-environment.log).

## Gefundene Testzugänge im Repository

| Quelle | Test-/Prüfzugang |
|---|---|
| `Docs/development.md:174-192` | Drei Testprojekte: `FinanceManager.Tests` (Unit/Komponenten), `FinanceManager.Tests.Integration` (API/Server), `FinanceManager.Tests.E2E` (Playwright/E2E); Gesamtbefehl `dotnet test FinanceManager.sln`. |
| `.github/workflows/pr-staging-ci.yml:150-182` | PR-CI führt reguläre Tests, Integrationstests und E2E-Tests in Debug-Konfiguration mit `--no-build` aus; reguläre Tests werden mit `--filter-not-trait "Category=OsInterface"` gestartet, E2E ist `continue-on-error: true`. |
| `.github/workflows/staging-ci.yml:140-157` | Gleiche drei Testaufrufe in der Staging-CI. |
| `.github/workflows/release.yml:91-95` | Release-Gate führt reguläre und Integrationstests in Release-Konfiguration erneut aus. |
| `package.json:7-10` | `npm run test:release-version` führt zwei Node-Testdateien für Release-Versionsauflösung und Update-Manifest aus. |

Für die Inventur wurden die Testprojekte in Debug-Konfiguration gebaut und mit `--no-build` ausgeführt. Das entspricht den Testaufrufen der PR-/Staging-CI weitgehend; lediglich das Release-Gate verwendet Release-Konfiguration. Der dokumentierte Sammelbefehl `dotnet test FinanceManager.sln` wurde nicht zusätzlich ausgeführt, weil die drei Testprojekte bereits einzeln — analog zur CI und mit getrennten TRX-Artefakten — gestartet wurden; die nicht abgeschlossene E2E-Gesamtsuite ist unten als Lücke ausgewiesen.

## Ausgeführte Build- und Testbefehle

| Zeit +0100 | Befehl / Befehlsgruppe | Ergebnis | Nachweis |
|---|---|---|---|
| 06:06:26-06:06:30 | `dotnet restore FinanceManager.sln` | Exit-Code 0. Wiederherstellung erfolgreich, aber mit NU1902/NU1903-Sicherheitswarnungen und NU1510-Hinweisen. | [dotnet-restore.log](test-results/dotnet-restore.log), [dotnet-restore.exitcode.txt](test-results/dotnet-restore.exitcode.txt) |
| 06:08:09-06:08:53 | `dotnet build FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore -c Debug`; danach dieselbe Form für `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E` | Alle drei Builds Exit-Code 0; insgesamt 27 Warnungen, 0 Fehler. Die Warnungen sind überwiegend transitive/projektorientierte NuGet-Sicherheitswarnungen. | [dotnet-build-tests.log](test-results/dotnet-build-tests.log), [dotnet-build-tests.exitcode.txt](test-results/dotnet-build-tests.exitcode.txt) |
| ca. 06:31:10-06:31:57 | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory .../regular -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx` | **Bestanden: 3156/3156**, 0 fehlgeschlagen, 0 übersprungen; Dauer 46s 788ms; Exit-Code 0. | [dotnet-test-regular.log](test-results/dotnet-test-regular.log), [dotnet-test-regular.exitcode.txt](test-results/dotnet-test-regular.exitcode.txt), [regular/test-results-regular-tests.trx](test-results/regular/test-results-regular-tests.trx) |
| 06:10:55-06:18:38 | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory .../integration -- --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx` | **Bestanden: 203/203**, 0 fehlgeschlagen, 0 übersprungen; Dauer 7m 42s 557ms; Exit-Code 0. Das sehr große Log enthält erwartbare SchemaPatcher-/DemoData-Ausgaben. | [dotnet-test-integration.log](test-results/dotnet-test-integration.log), [dotnet-test-integration.exitcode.txt](test-results/dotnet-test-integration.exitcode.txt), [integration/test-results-regular-integration.trx](test-results/integration/test-results-regular-integration.trx) |
| 06:20:43 | `dotnet FinanceManager.Tests.E2E/bin/Debug/net10.0/FinanceManager.Tests.E2E.dll -list tests -noLogo` | Discovery erfolgreich, Exit-Code 0; **261 E2E-Testfälle** aufgelistet. | [dotnet-test-e2e-discovery.log](test-results/dotnet-test-e2e-discovery.log), [dotnet-test-e2e-discovery.exitcode.txt](test-results/dotnet-test-e2e-discovery.exitcode.txt) |
| 06:21:11-06:21:21 | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory .../e2e-smoke -- --filter-method "FinanceManager.Tests.E2E.VersionDisplayPlaywrightTests.Login_ShowsVersionText_InsteadOfUserId" --report-xunit-trx --report-xunit-trx-filename test-results-e2e-smoke.trx` | **Bestanden: 1/1**, 0 fehlgeschlagen, 0 übersprungen; Dauer 9s 990ms; Exit-Code 0. Der Lauf startete den Web-Testserver und Microsoft Edge über Playwright. | [dotnet-test-e2e-smoke.log](test-results/dotnet-test-e2e-smoke.log), [dotnet-test-e2e-smoke.exitcode.txt](test-results/dotnet-test-e2e-smoke.exitcode.txt), [e2e-smoke/test-results-e2e-smoke.trx](test-results/e2e-smoke/test-results-e2e-smoke.trx) |
| 06:06:15 | `npm run test:release-version` | **26/26 Node-Tests bestanden**, 0 fehlgeschlagen; Exit-Code 0. | [node-release-version-tests.log](test-results/node-release-version-tests.log), [node-release-version-tests.exitcode.txt](test-results/node-release-version-tests.exitcode.txt) |

## E2E-Gesamtlauf: versucht, aber nicht abgeschlossen

Ein vollständiger E2E-Lauf wurde mit korrekten xUnit-Optionen um 06:18:47 gestartet und um ca. 06:21 manuell abgebrochen. Es entstand weder Exit-Code noch TRX; das Startprotokoll liegt in [dotnet-test-e2e.log](test-results/dotnet-test-e2e.log). Details und zwei vorhergehende Aufruffehler sind in [dotnet-test-e2e-attempt-notes.md](test-results/dotnet-test-e2e-attempt-notes.md) dokumentiert.

Begründung der Testlücke:

- Die Discovery zählt 261 Testfälle.
- 241 der 261 per Quelltext gefundenen `[Fact]`/`[Theory]`-Attribute gehören zu Klassen mit `[Collection(PlaywrightCollection.CollectionName)]`; diese teilen sich bewusst eine Fixture und laufen innerhalb der xUnit-Collection seriell.
- Die Session-Expiry-Suites enthalten bewusst mehrminütige Zeitabläufe; `Docs/development.md:170-172` beziffert allein die vier Pflichtfälle auf ungefähr 14 Minuten, zzgl. weiterer Tests und Hoststarts.
- Die Referenz aus PR #648 dokumentiert für einen früheren vollständigen E2E-Versuch bereits einen Abbruch nach mehr als 20 Minuten mit mindestens einem Timeout-Befund.
- Für diese Bestandsaufnahme ist daher nur der gezielte Browser-Smoke-Test belegt. **Die vollständige E2E-Suite ist weder bestanden noch fehlgeschlagen; sie bleibt eine ausdrückliche Testlücke.**

## Sicherheits-/npm-Baselines als Test- und Gate-Ausgangslage

Diese Läufe sind keine Anwendungstests, aber für die Anforderung relevante Vorher-Nachweise:

| Zeit +0100 | Befehl | Ergebnis | Nachweis |
|---|---|---|---|
| 06:06:03-06:06:04 | `npm audit --audit-level=high` | Exit-Code 1; **19 vulnerabilities (14 moderate, 3 high, 2 critical)**. Ein zukünftiges Gate ab `high` wäre auf dem unveränderten Stand bereits rot. | [npm-audit-exact-baseline.log](test-results/npm-audit-exact-baseline.log), [npm-audit-exact-baseline.exitcode.txt](test-results/npm-audit-exact-baseline.exitcode.txt), [npm-audit-baseline.json](test-results/npm-audit-baseline.json) |
| 06:07:24-06:07:25 | `npm ci --dry-run --ignore-scripts` | Exit-Code 0, aber EBADENGINE-Warnungen wegen lokalem Node 24 gegen gefordertes Node >=26.13. | [npm-ci-dry-run.log](test-results/npm-ci-dry-run.log), [npm-ci-dry-run.exitcode.txt](test-results/npm-ci-dry-run.exitcode.txt) |
| 06:07:39-06:07:56 | `dotnet list FinanceManager.sln package --vulnerable --include-transitive` | Exit-Code 0, aber es werden NuGet-Befunde ausgegeben; u. a. `Microsoft.AspNetCore.Mvc.Core` 2.3.14, `Microsoft.Bcl.Cryptography` 10.0.2 und `Microsoft.Extensions.Validation` 10.0.13 mit high-Severity. Das eigentliche Gate entsteht erst durch die Textauswertung der Composite Action. | [nuget-vulnerable-baseline.log](test-results/nuget-vulnerable-baseline.log), [nuget-vulnerable-baseline.exitcode.txt](test-results/nuget-vulnerable-baseline.exitcode.txt) |
| 06:07:16 | PyYAML-Syntaxparse aller 10 Workflows und 2 Composite Actions | 12/12 Dateien parsebar; Exit-Code 0. | [yaml-syntax-validation.log](test-results/yaml-syntax-validation.log), [yaml-syntax-validation.exitcode.txt](test-results/yaml-syntax-validation.exitcode.txt) |

## Bewertung des Testausgangszustands

- Reguläre .NET-Tests und Integrationstests sind im Ausgangszustand nachweislich grün.
- Die Node-Release-Tests sind nachweislich grün; sie decken jedoch nur Release-Versions-/Update-Manifest-Logik und zwei textuelle Regressionstests an `release.yml`, nicht das Security-Gate.
- Der E2E-Zugang ist grundsätzlich funktionsfähig: Browserstart, Webserver, Login und Assertion im Smoke-Test sind grün. Die Gesamtsuite ist nicht vollständig belegt.
- Es gibt keine automatisierten Tests für `security-scan.yml`, `.github/actions/security-scan/action.yml`, npm-Audit-Gating oder SHA-Pinning. Details zu Validierungsgrenzen: [validation.md](validation.md).
- Mehrere Sicherheitsbaselines sind bereits „rot" oder warnend: npm Audit hat high/critical-Befunde; der NuGet-Scan zeigt high/moderate-Befunde. Das ist für die spätere Umsetzung wesentlich, weil ein neu eingeführtes hartes Gate ohne Bereinigung oder Ausnahmemechanismus sofort scheitern würde.
