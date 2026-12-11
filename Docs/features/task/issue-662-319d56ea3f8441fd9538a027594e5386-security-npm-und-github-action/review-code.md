# Code-Review

## Ergebnis

**Status:** Keine Befunde

## Korrektur-Nachprüfung der Iterationen 1 und 2

Alle früheren Befunde sind behoben und wurden in dieser Iteration aktiv gegengeprüft:

- **NuGet-Exit-Code vor Auswertung (Iteration 1):** `dotnet list ... --format json --output-version 1` schreibt stdout/stderr in separate Temp-Dateien, `$LASTEXITCODE` wird unmittelbar danach gesichert (`.github/actions/security-scan/action.yml`, Zeilen 93-99) und jeder Nicht-Null-Exit führt vor jeder JSON-Auswertung zu Scanfehler + `exit 1`. Empirisch verifiziert: Native Kommandos mit Nicht-Null-Exit terminieren unter `$ErrorActionPreference='Stop'` nicht vorzeitig (pwsh 7.6, `$PSNativeCommandUseErrorActionPreference` = `False`), sodass die Exit-Code-Prüfung tatsächlich erreicht wird; `finally` wird auch bei `exit` im `try`-Block ausgeführt (Temp-Dateien werden aufgeräumt).
- **Sprach-/formatabhängige Textschablonen (Iteration 2):** Die menschenlesbare Konsolenausgabe wird nicht mehr geparsed; die Auswertung erfolgt strukturiert über `ConvertFrom-Json` und das Modul `.github/actions/security-scan/NuGetVulnerabilityScan.psm1`. Die Property-Namen (`advisoryurl` klein, `topLevelPackages`/`transitivePackages`, `version` = 1) entsprechen dem tatsächlichen .NET-SDK-Schema; der PowerShell-Zugriff ist ohnehin case-insensitiv. Schemaabweichungen (fehlende/keine Arrays, Nicht-Objekte, falsche Version) werden als Scanfehler behandelt — fail-closed.
- **SCC-/Zykluslogik (Iteration 1):** Moderate/low-Zyklen ohne erreichbare high/critical-Ursache sind nicht mehr gate-relevant (`scripts/audit-npm-security.mjs`, `evaluateComponent`); die Kondensierung ist ein DAG, die Rekursion terminiert damit zwingend. High-Zyklen bleiben bis zur vollständigen Ausnahme gate-relevant. Beide Fälle sind durch die umgestellten Tests (`moderate-only dependency cycle does not trigger the high gate`, `dependency cycle with an unmitigated high advisory fails until fully excepted`) belegt.
- **Datumsvalidierung (Iterationen 1/2):** `createdAt` in der Zukunft, nicht existierende Kalendertage (reine Daten und UTC-Datetimes, inklusive Sekunde 60/Stunde 24 über die Roundtrip-Komponentenprüfung) werden abgelehnt; Sekundenfraktionen beliebiger Ziffernzahl werden jetzt vertragskonform akzeptiert und die Semantik (Millisekundenpräzision von JS-`Date`) ist in `Docs/maintenance/security-scan-gate.md` Zeile 64 dokumentiert. Positive und negative Testfälle vorhanden und grün.

## Kritische Nachprüfungen dieser Iteration

- **Node-Tests führen die PowerShell-Logik real aus:** `scripts/workflow-security.test.mjs` (`evaluateNuGetScanFixture`, Zeilen 80-106) importiert das echte `NuGetVulnerabilityScan.psm1` per `pwsh`-Prozess und wertet Fixture-JSONs damit aus — keine reine Textprüfung der Auswertungslogik. Lokal ausgeführt: alle 19 Tests (beide Testdateien) grün, darunter Zählung von top-level/transitiven Befunden, leere/fehlende Sektionen, Schema-Verletzungen und unparsebares JSON. Nur die Orchestrierung im Inline-Skript der Composite Action (Reihenfolge Exit-Code-Check vor JSON-Parse) ist textual abgesichert — angesichts der nicht isoliert ausführbaren Composite-Einbettung eine vertretbare, wirksame Regressionssicherung.
- **PowerShell-Parser:** Beide Inline-`run`-Blöcke der `action.yml` wurden nach Substitution der `${{ ... }}`-Template-Ausdrücke mit dem PowerShell-Parser geprüft — beide fehlerfrei. Die Parse-Fehler ohne Substitution entstehen ausschließlich durch das noch unersetzte `${{` in doppelt quoteten Strings und sind daher Artefakte der Prüfung, nicht des Codes.
- **Composite-Action-/Artefaktverhalten:** Scanfehler-Pfade (Modul-Import, dotnet-Exit, invalides JSON, Schemaverletzung) schreiben jeweils das Artefakt vor `exit 1`; die Uploads laufen mit `if: always()` und die Artefaktnamen kollidieren nicht (ein Aufruf pro Job). Der npm-Schritt prüft Node/npm/Lockfile/Ausnahmedatei vorab fail-closed und schreibt auch im Fehlerfall Report und Log.
- **End-to-end-Verifikation des npm-Gates:** Direkter Lauf von `node scripts/audit-npm-security.mjs` gegen die echte `package-lock.json` und die echte Ausnahmedatei: `Status: PASS`, 22 exakt ausgenommene tar-high/critical-Advisories, 0 unmitigierte, 6 moderate report-only Befunde — Ausnahmedatei und Evaluierung greifen wie geplant ineinander.
- **SHA-Pinning verifiziert:** Die gepinnten SHAs stimmen mit den kommentierten exakten Tags upstream überein (`git ls-remote`: `actions/checkout` v7.0.1 = `3d3c42e5…`, `actions/setup-node` v7.2.0 = `8fccf151…`, `actions/setup-dotnet` v6.1.0 = `0f4a354d…`, `actions/upload-artifact` v7.0.2 = `cf430e03…`). Der Guard-Test deckt alle `.github/workflows/*.yml` und `.github/actions/*/action.yml` ab; lokale `uses: ./.github/actions/...` bleiben zulässig.
- **Playwright-Konsistenz:** Root-`playwright` `1.65.2` (package.json, damit lockfile-persistiert) stimmt nach dem Backmerge mit `Microsoft.Playwright` `1.65.2` überein; die Workflows verwenden `node node_modules/playwright/cli.js install --with-deps` statt der früheren Ad-hoc-Version `@1.64.1`; kein `npx playwright@` mehr vorhanden.
- **npm-Manifeste:** `semantic-release` 26.0.2, `playwright`/`playwright-core` 1.65.2 und die Lock-Datei passen zusammen. Die ursprünglich ebenfalls enthaltenen NuGet-Patchupdates sind nach dem Backmerge keine eigene Branch-Änderung mehr, weil sie bereits parallel in `origin/staging` eingeflossen waren; die Konfliktauflösung übernahm die Staging-Projektdateien unverändert.


## Backmerge-Nachprüfung gegen origin/staging

Nach dem Merge von `origin/staging` (`9dccb37e`) wurde der finale effektive Diff erneut geprüft:

- Die Konfliktauflösung ist konsistent: Workflow-Konflikte behalten die lockfile-basierte Playwright-Installation; alle Projektdatei-Konflikte übernehmen unverändert den bereits gepatchten Staging-Stand. Im finalen Diff existieren keine `*.csproj`- oder `Docs/RELEASE_NOTES.md`-Änderungen mehr.
- Die Anpassung auf `playwright`/`Microsoft.Playwright` `1.65.2` ist in Root-`package.json`, Root-Lockfile und Betreiberdokumentation konsistent; `scripts/workflow-security.test.mjs` bleibt grün.
- `changes.log`, `license-check.md` und `test-results.md` wurden an den finalen Diff angepasst; es wird keine NuGet-Baseline mehr als eigene Änderung dieses Branches behauptet.
- Keine neuen Codebefunde aus dem Backmerge.

## Geprüfte Dateien

Liste aller geprüften Dateien:
- `.github/actions/build-and-package/action.yml`
- `.github/actions/security-scan/action.yml`
- `.github/actions/security-scan/NuGetVulnerabilityScan.psm1`
- `.github/security/npm-audit-exceptions.json`
- `.github/workflows/pr-staging-ci.yml`
- `.github/workflows/release.yml`
- `.github/workflows/security-scan.yml`
- `.github/workflows/staging-ci.yml`
- `.github/workflows/staging-to-main-promotion.yml`
- `.github/workflows/sync-staging-with-main.yml`
- `Docs/maintenance/security-scan-gate.md`
- `FinanceManager.Application/FinanceManager.Application.csproj`
- `FinanceManager.Domain/FinanceManager.Domain.csproj`
- `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj`
- `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj`
- `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj`
- `FinanceManager.Tests/FinanceManager.Tests.csproj`
- `FinanceManager.Web/FinanceManager.Web.csproj`
- `package-lock.json`
- `package.json`
- `scripts/audit-npm-security.mjs`
- `scripts/audit-npm-security.test.mjs`
- `scripts/workflow-security.test.mjs`
