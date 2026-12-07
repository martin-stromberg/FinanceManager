# Build- und Testbaseline vor der Migration

Diese Baseline wurde auf dem unveränderten Ausgangsstand vor jeder Assertions-Migration erstellt. Sie dient als Referenz für spätere Vergleichsläufe. Rohdaten liegen unter [test-results/](test-results/).

## Untersuchter Quellstand

- Erfassungszeitpunkt: `2026-12-07`, Buildbeginn etwa `06:39:36 +0100`; Unit- und Integrationstestprozesse starteten um `06:42:29 +0100` (`05:42:29 UTC`), der E2E-Prozess um `06:42:27 +0100`.
- Arbeitsverzeichnis aller Kommandos: Repositorywurzel `D:\Repositories\softwareschmiede\bcaa033f-66fa-4637-ab55-9f9720276796`.
- Branch: `task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l`
- Commit: `527aaaf781d61a88420700bb7c82b80b93d5a912` (`Backmerge from main to staging (#647)`), Commit-Zeit `2026-12-06 07:38:28 +0100`
- `git diff --name-only` und `git diff --cached --name-only`: keine nachverfolgten Änderungen.
- `git status --short`: nur `?? Docs/features/task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l/`; das ist der untracked Dokumentationsordner der Aufgabe. Die Inventory-Artefakte entstanden innerhalb dieses Ordners und veränderten keine kompilierten Quellen.
- Zielframework: `net10.0`; `global.json` aktiviert `Microsoft.Testing.Platform`.
- `dotnet sln FinanceManager.sln list` enthält genau drei Testprojekte (`FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`); diese drei Suiten wurden vollständig berücksichtigt. Das Hilfsprojekt `tools/FinanceManager.HelpSearchIndexGenerator` ist kein Testprojekt.

## Umgebung

| Komponente | Ist-Stand |
|---|---|
| Betriebssystem | Microsoft Windows 11 Pro `10.0.26300` |
| .NET SDKs | `10.0.404`, `11.0.100`; verwendet wird repo-konform SDK `11.0.100` |
| relevante Runtimes | `Microsoft.NETCore.App 10.0.15`, `Microsoft.AspNetCore.App 10.0.15` |
| Node | `v24.15.0` |
| Playwright | Projektverweis `Microsoft.Playwright` `1.65.1` (`FinanceManager.Tests.E2E.csproj:18`); lokale `npx playwright --version`-Ausgabe `1.65.2`; das im Build-Ausgabeverzeichnis liegende Treiberpaket meldet `1.65.1` |

## Ausgeführte Kernkommandos

Die folgenden Kommandos waren fachlich Inhalt der Baseline. Für die Ablage wurden stdout/stderr zusätzlich in die genannten Dateien unter `inventory/test-results/` umgeleitet; bei E2E ist die Kommandozeile durch die Prozessliste belegt.

```bash
dotnet restore
dotnet build FinanceManager.Tests/FinanceManager.Tests.csproj --no-restore -c Debug
dotnet build FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-restore -c Debug
dotnet build FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-restore -c Debug
```

Testläufe:

```bash
dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug \
  --results-directory Docs/features/task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l/inventory/test-results/unit -- \
  --filter-not-trait "Category=OsInterface" \
  --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx

dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug \
  --results-directory Docs/features/task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l/inventory/test-results/integration -- \
  --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx

PLAYWRIGHT_TRACE=1 PLAYWRIGHT_ARTIFACTS=1 \
dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug \
  --results-directory Docs/features/task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l/inventory/test-results/e2e -- \
  --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx
```

Hinweise:

- Die CI-Kommandos in `.github/workflows/pr-staging-ci.yml:161-181` und `.github/workflows/staging-ci.yml:142-156` enthalten zusätzlich Coverage-Parameter für Unit/Integration; die lokale Inventory-Baseline wurde ohne Coverage-Erhebung ausgeführt.
- Der CI-Unitlauf enthält `--filter-not-trait "Category=OsInterface"`. Im aktuellen Repository existiert kein Test mit diesem Trait; die Gesamtzahl ist davon daher nicht betroffen.
- E2E ist in beiden CI-Workflows als `continue-on-error: true` / best effort konfiguriert (`.github/workflows/pr-staging-ci.yml:168-181`, `.github/workflows/staging-ci.yml:149-156`).
- `PLAYWRIGHT_TRACE=1` und `PLAYWRIGHT_ARTIFACTS=1` entsprechen der CI-Konfiguration. Die dadurch erzeugten Browser-Traces/Screenshots schreibt die Fixture nicht nach `inventory/test-results`, sondern in den repo-weiten ignorierten Ordner `TestResults/E2E`.

## Restore und Build

- Protokoll: [test-results/restore-build.log](test-results/restore-build.log)
- Exitcode-Datei: [test-results/restore-build.exitcode.txt](test-results/restore-build.exitcode.txt), Inhalt `0`
- Ergebnis: Restore und alle drei Testprojekt-Builds erfolgreich, jeweils `0` Fehler.
- Zusammenfassungen im Buildprotokoll:
  - `FinanceManager.Tests`: 58 Warnungen, 0 Fehler, 32,06 s
  - `FinanceManager.Tests.Integration`: 3 Warnungen, 0 Fehler, 8,51 s
  - `FinanceManager.Tests.E2E`: 2 Warnungen, 0 Fehler, 7,51 s
- Die Warnungen sind Bestandteile des unveränderten Ausgangsstands. Wiederkehrend sind `NU1510` für automatisch verfügbare Paketreferenzen in `FinanceManager.Web` sowie xUnit-Analyser- und bUnit-Warnungen in bestehenden Tests (u. a. `xUnit1031`, `xUnit2012`, `xUnit2013`, `xUnit2029`, `xUnit2031`, `BL0005`).

## Unit-Tests (`FinanceManager.Tests`)

- Konsole: [test-results/unit/console.log](test-results/unit/console.log)
- Exitcode-Datei: [test-results/unit/exitcode.txt](test-results/unit/exitcode.txt), Inhalt `0`
- TRX: [test-results/unit/test-results-regular-tests.trx](test-results/unit/test-results-regular-tests.trx)
- TRX-Zeiten (UTC): Start `2026-12-07T05:42:29.3193200+00:00`, Ende `2026-12-07T05:43:17.8240346+00:00`
- Konsendauer: 50,804 s
- Ergebnis laut TRX/Konsole: **3.156 von 3.156 bestanden; 0 fehlgeschlagen; 0 übersprungen**
- Die Konsole enthält die Xceed-/Fluent-Assertions-Lizenzwarnung (`console.log` Zeilen 3-14 sinngemäß); dieselbe Warnung ist damit Teil des aktuellen Ist-Zustands.

## Integrationstests (`FinanceManager.Tests.Integration`)

- Konsole: [test-results/integration/console.log](test-results/integration/console.log)
- Exitcode-Datei: [test-results/integration/exitcode.txt](test-results/integration/exitcode.txt), Inhalt `0`
- TRX: [test-results/integration/test-results-regular-integration.trx](test-results/integration/test-results-regular-integration.trx)
- TRX-Zeiten (UTC): Start `2026-12-07T05:42:29.1177217+00:00`, Ende `2026-12-07T05:50:13.0791101+00:00`
- Konsendauer: 7 min 45,968 s
- Ergebnis laut TRX/Konsole: **203 von 203 bestanden; 0 fehlgeschlagen; 0 übersprungen**
- Die Konsole enthält umfangreiche erwartete Anwendungs- und EF-Core-Logausgaben der Test-Infrastruktur sowie ebenfalls die Xceed-/Fluent-Assertions-Lizenzwarnung.

## E2E-Tests (`FinanceManager.Tests.E2E`)

- Konsole: [test-results/e2e/console.log](test-results/e2e/console.log)
- Exitcode-Datei: [test-results/e2e/exitcode.txt](test-results/e2e/exitcode.txt), Inhalt `2`
- TRX: [test-results/e2e/test-results-e2e-tests.trx](test-results/e2e/test-results-e2e-tests.trx)
- TRX-Zeiten (UTC): Start `2026-12-07T05:42:29.3534652+00:00`, Ende `2026-12-07T06:09:23.2173732+00:00`
- Konsendauer: 26 min 55,797 s
- Ergebnis laut TRX/Konsole: **271 von 273 bestanden; 2 fehlgeschlagen; 0 übersprungen**. Alle 273 Tests wurden ausgeführt (`executed=273`); keine Tests waren abgebrochen, nicht ausführbar oder nicht ausgeführt.
- Der Exitcode `2` ist der Microsoft-Testing-Platform-Exitcode für mindestens einen fehlgeschlagenen Test.
- Die Konsole enthält ebenfalls die Xceed-/Fluent-Assertions-Lizenzwarnung.
- Die grobe Quellzählung (251 `[Fact]`, 10 `[Theory]` mit 22 `[InlineData]`-Zeilen ≈ 273 Datenfälle in 60 Dateien) stimmt mit der TRX-Gesamtzahl 273 überein.

### Fehlgeschlagene E2E-Tests im Ausgangslauf

#### 1. `FinanceManager.Tests.E2E.ListTableLayoutPlaywrightTests.BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow`

- Suite/Datei: `FinanceManager.Tests.E2E/Tests/Lists/ListTableLayoutPlaywrightTests.cs`
- TRX-Zeiten (UTC): Start `2026-12-07T05:46:00.8027022+00:00`, Ende `2026-12-07T05:46:02.7079743+00:00`, Dauer 1,900 s
- Fehlermeldung: `Expected hasOverflow to be False because no .generic-list-table-wrap element found, but found True.`
- Relevanter Stacktrace aus der TRX:

```text
at FluentAssertions.Primitives.BooleanAssertions`1.BeFalse(String because, Object[] becauseArgs)
at FinanceManager.Tests.E2E.ListPageGateway.AssertNoTableHorizontalOverflowAsync() in FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs:line 212
at FinanceManager.Tests.E2E.ListTableLayoutPlaywrightTests.BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow() in FinanceManager.Tests.E2E/Tests/Lists/ListTableLayoutPlaywrightTests.cs:line 112
at FinanceManager.Tests.E2E.ListTableLayoutPlaywrightTests.BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow() in FinanceManager.Tests.E2E/Tests/Lists/ListTableLayoutPlaywrightTests.cs:line 113
```

#### 2. `FinanceManager.Tests.E2E.ChangePasswordWellKnownPlaywrightTests.AuthenticatedUser_ChangesPassword_ViaUi`

- Suite/Datei: `FinanceManager.Tests.E2E/Tests/Auth/ChangePasswordWellKnownPlaywrightTests.cs`
- TRX-Zeiten (UTC): Start `2026-12-07T05:51:38.3402850+00:00`, Ende `2026-12-07T05:51:56.0092211+00:00`, Dauer 17,668 s
- Fehlermeldung: `System.TimeoutException : Timeout 15000ms exceeded.`; Playwright-Calllog: `waiting for Locator("button.setup-section-toggle").First to be visible`
- Relevanter Stacktrace aus der TRX:

```text
at Microsoft.Playwright.Transport.Connection.InnerSendMessageToServerAsync[T](ChannelOwner object, String method, Dictionary`2 dictionary, Boolean keepNulls, Nullable`1 timeout) in /_/src/Playwright/Transport/Connection.cs:line 236
at Microsoft.Playwright.Transport.Connection.WrapApiCallAsync[T](Func`1 action, Boolean isInternal, String title) in /_/src/Playwright/Transport/Connection.cs:line 558
at FinanceManager.Tests.E2E.ChangePasswordWellKnownPlaywrightTests.AuthenticatedUser_ChangesPassword_ViaUi() in FinanceManager.Tests.E2E/Tests/Auth/ChangePasswordWellKnownPlaywrightTests.cs:line 104
at FinanceManager.Tests.E2E.ChangePasswordWellKnownPlaywrightTests.AuthenticatedUser_ChangesPassword_ViaUi() in FinanceManager.Tests.E2E/Tests/Auth/ChangePasswordWellKnownPlaywrightTests.cs:line 110
```

Beide Fehler entstanden im Ausgangslauf vor jeder Migration und sind damit für exakt diese Testfälle als preexisting nachgewiesen. Es wurden keine Wiederholungsläufe ausgeführt; der ursprüngliche Ausgangslauf ist unverändert in Konsole und TRX erhalten.

## Integrität der gespeicherten Artefakte

- Die finalen Dateien unter `inventory/test-results/` wurden nach Abschluss aller Läufe auf typische Zugangsdatenmuster untersucht (bekannte Fixture-Passwortwerte aus den Testdaten, JWT-Tokenformen, Bearer-Token und Auth-Cookie-Assignments). In den abgelegten Konsolen-/TRX-Dateien wurden keine Treffer gefunden; es musste nichts redacted werden.
- Playwright-Browser-Artefakte gehören nicht zum abgelegten Inventory-Bestand. Sie liegen während des Laufs im ignorierten Ordner `TestResults/E2E` und entstehen ausschließlich als lokale Testnebenprodukte.
