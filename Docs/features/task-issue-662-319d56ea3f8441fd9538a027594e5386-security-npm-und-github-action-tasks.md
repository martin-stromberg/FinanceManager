# Tasks: npm- und GitHub-Actions-Ökosysteme ins Security-Gate einbeziehen (Issue #662)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | NuGet-Sicherheitsbaseline | `dotnet list FinanceManager.sln package --vulnerable --include-transitive` erneut ausführen und die aktuelle Advisory-Baseline mit der Inventur abgleichen | Offen | — |
| 2 | NuGet-Sicherheitsbaseline | Alle direkten `Microsoft.*`/`System.*`-Paketreferenzen der 10.0.x-Linie gemeinsam von `10.0.15` auf `10.0.16` anheben | Offen | — |
| 3 | NuGet-Sicherheitsbaseline | `Microsoft.AspNetCore.Mvc.Core` in `FinanceManager.Tests` von `2.3.14` auf `2.3.15` anheben | Offen | — |
| 4 | NuGet-Sicherheitsbaseline | `Microsoft.Bcl.Cryptography` `10.0.16` als direkten Transitive-Pin in `FinanceManager.Infrastructure`, `FinanceManager.Web` und `FinanceManager.Tests` ergänzen | Offen | — |
| 5 | NuGet-Sicherheitsbaseline | `Microsoft.Extensions.Validation` `10.0.16` als direkten Transitive-Pin in `FinanceManager.Tests` ergänzen | Offen | — |
| 6 | NuGet-Sicherheitsbaseline | `dotnet restore FinanceManager.sln`, Build und erneuten Vulnerability-Scan ausführen; die bekannten NuGet-GHSAs müssen verschwunden sein | Offen | — |
| 7 | npm-Abhängigkeiten | `playwright` `1.65.1` exakt als `devDependency` in `package.json` aufnehmen | Offen | — |
| 8 | npm-Abhängigkeiten | `semantic-release` in `package.json` von `26.0.1` auf `26.0.2` anheben | Offen | — |
| 9 | npm-Abhängigkeiten | `package-lock.json` mit npm für die geänderten Root-Abhängigkeiten regenerieren | Offen | — |
| 10 | npm-Abhängigkeiten | Nicht-brechende Audit-Fixes mit `npm audit fix --package-lock-only --ignore-scripts` in die Lock-Datei übernehmen (kein `--force`) | Offen | — |
| 11 | npm-Abhängigkeiten | Nach der Lock-Aktualisierung `npm audit --audit-level=high --json` auswerten und die verbleibenden high/critical-Befunde als Implementierungsnachweis sichern | Offen | — |
| 12 | npm-Audit-Logik | `scripts/audit-npm-security.mjs` mit modularer Struktur (`extractAdvisoryId`, `loadExceptions`, `evaluateAuditReport`, `renderReport`, `main`) anlegen | Offen | — |
| 13 | npm-Audit-Logik | In `scripts/audit-npm-security.mjs` den plattformübergreifenden Aufruf von `npm audit --audit-level=high --json` inklusive Windows-`npm.cmd`-Behandlung implementieren | Offen | — |
| 14 | npm-Audit-Logik | In `scripts/audit-npm-security.mjs` das Parsen von Audit-stdout trotz befundbedingtem Exit-Code 1 und den Fehlerpfad für nicht parsebare Ausgabe implementieren | Offen | — |
| 15 | npm-Audit-Logik | In `scripts/audit-npm-security.mjs` die Validierung der Ausnahme-Datei inklusive Pflichtfeldern, GHSA-Format und `expiresAt` implementieren | Offen | — |
| 16 | npm-Audit-Logik | In `scripts/audit-npm-security.mjs` die exakte `(package, GHSA)`-Filterung implementieren | Offen | — |
| 17 | npm-Audit-Logik | In `scripts/audit-npm-security.mjs` die rekursive Propagation verbleibender high/critical-Befunde über `via`-Abhängigkeitsverweise implementieren | Offen | — |
| 18 | npm-Audit-Logik | In `scripts/audit-npm-security.mjs` die Ausgabe von `npm-audit-report.json` und `npm-audit-scan.log` implementieren | Offen | — |
| 19 | npm-Ausnahmen | `.github/security/npm-audit-exceptions.json` mit Schema-Version 1 anlegen | Offen | — |
| 20 | npm-Ausnahmen | Die nach der Bereinigung aktuell verbleibenden high-`tar`-GHSA-IDs einzeln mit Begründung, Dependency-Path und maximal 90-tägiger Frist in `.github/security/npm-audit-exceptions.json` eintragen | Offen | — |
| 21 | Composite Action | In `.github/actions/security-scan/action.yml` den Input `scan-npm` mit Default `'false'` ergänzen | Offen | — |
| 22 | Composite Action | In `.github/actions/security-scan/action.yml` den Input `npm-exceptions-path` mit Default `.github/security/npm-audit-exceptions.json` ergänzen | Offen | — |
| 23 | Composite Action | In `.github/actions/security-scan/action.yml` den Input `npm-artifact-name` mit Default `npm-audit-scan` ergänzen | Offen | — |
| 24 | Composite Action | In `.github/actions/security-scan/action.yml` den npm-Voraussetzungs- und Audit-Schritt mit `if: always() && inputs.scan-npm == 'true'` ergänzen | Offen | — |
| 25 | Composite Action | In `.github/actions/security-scan/action.yml` den npm-Artefakt-Upload für `npm-audit-scan.log` und `npm-audit-report.json` mit `if: always()` und aktivierter npm-Option ergänzen | Offen | — |
| 26 | Composite Action | Beschreibung und Kopfkommentare von `.github/actions/security-scan/action.yml` von NuGet-only auf NuGet plus optionalem npm-Gate aktualisieren | Offen | — |
| 27 | Wochenscan-Workflow | In `.github/workflows/security-scan.yml` einen Node-26-Setup-Schritt vor dem Security-Scan ergänzen | Offen | — |
| 28 | Wochenscan-Workflow | In `.github/workflows/security-scan.yml` dem Composite-Aufruf `scan-npm: 'true'` übergeben | Offen | — |
| 29 | Wochenscan-Workflow | Kopfkommentare in `.github/workflows/security-scan.yml` auf den kombinierten NuGet-/npm-Wochenscan aktualisieren | Offen | — |
| 30 | Playwright-CI | In `.github/workflows/pr-staging-ci.yml` `npx playwright@1.64.1 install --with-deps` durch `node node_modules/playwright/cli.js install --with-deps` ersetzen | Offen | — |
| 31 | Playwright-CI | In `.github/workflows/staging-ci.yml` `npx playwright@1.64.1 install --with-deps` durch `node node_modules/playwright/cli.js install --with-deps` ersetzen | Offen | — |
| 32 | Actions-Pinning | Aktuelle Commit-SHAs und zugehörige exakte `vX.Y.Z`-Tags für `actions/checkout`, `actions/setup-dotnet`, `actions/setup-node` und `actions/upload-artifact` unmittelbar vor der Migration per `git ls-remote` auflösen und dokumentieren | Offen | — |
| 33 | Actions-Pinning | Alle externen `uses:`-Referenzen in `.github/workflows/pr-staging-ci.yml` auf Commit-SHAs mit exaktem `vX.Y.Z`-Versionskommentar umstellen | Offen | — |
| 34 | Actions-Pinning | Alle externen `uses:`-Referenzen in `.github/workflows/staging-ci.yml` auf Commit-SHAs mit exaktem `vX.Y.Z`-Versionskommentar umstellen | Offen | — |
| 35 | Actions-Pinning | Alle externen `uses:`-Referenzen in `.github/workflows/release.yml` auf Commit-SHAs mit exaktem `vX.Y.Z`-Versionskommentar umstellen | Offen | — |
| 36 | Actions-Pinning | Alle externen `uses:`-Referenzen in `.github/workflows/security-scan.yml` auf Commit-SHAs mit exaktem `vX.Y.Z`-Versionskommentar umstellen | Offen | — |
| 37 | Actions-Pinning | `actions/checkout` in `.github/workflows/staging-to-main-promotion.yml` auf Commit-SHA mit exaktem `vX.Y.Z`-Versionskommentar umstellen | Offen | — |
| 38 | Actions-Pinning | `actions/checkout` in `.github/workflows/sync-staging-with-main.yml` auf Commit-SHA mit exaktem `vX.Y.Z`-Versionskommentar umstellen | Offen | — |
| 39 | Actions-Pinning | `actions/setup-dotnet` in `.github/actions/build-and-package/action.yml` auf Commit-SHA mit exaktem `vX.Y.Z`-Versionskommentar umstellen | Offen | — |
| 40 | Actions-Pinning | `actions/upload-artifact` in `.github/actions/security-scan/action.yml` auf Commit-SHA mit exaktem `vX.Y.Z`-Versionskommentar umstellen | Offen | — |
| 41 | Workflow-Tests | `scripts/workflow-security.test.mjs` anlegen und alle Workflow-/Action-Dateien auf externe mutable `uses:`-Referenzen prüfen | Offen | — |
| 42 | Workflow-Tests | In `scripts/workflow-security.test.mjs` den Guard für erlaubte lokale `uses: ./.github/actions/...`-Referenzen ergänzen | Offen | — |
| 43 | Workflow-Tests | In `scripts/workflow-security.test.mjs` den Guard gegen `npx playwright@` und für `node node_modules/playwright/cli.js install --with-deps` ergänzen | Offen | — |
| 44 | Workflow-Tests | In `scripts/workflow-security.test.mjs` den Guard ergänzen, dass `scan-npm: 'true'` nur in `security-scan.yml` vorkommt | Offen | — |
| 45 | Audit-Tests | `scripts/audit-npm-security.test.mjs` mit Tests für GHSA-Extraktion und gültige Ausnahme-Datei anlegen | Offen | — |
| 46 | Audit-Tests | In `scripts/audit-npm-security.test.mjs` Negativtests für fehlende Pflichtfelder, ungültige GHSA/Daten, abgelaufene Ausnahmen und Fristen über 90 Tage ergänzen | Offen | — |
| 47 | Audit-Tests | In `scripts/audit-npm-security.test.mjs` Tests für nicht ausgenommene und exakt ausgenommene high/critical-Advisories ergänzen | Offen | — |
| 48 | Audit-Tests | In `scripts/audit-npm-security.test.mjs` Tests für Abhängigkeitsketten-Propagation und moderate-only-Befunde ergänzen | Offen | — |
| 49 | Audit-Tests | In `scripts/audit-npm-security.test.mjs` Tests für nicht parsebare Audit-Ausgabe und Konfigurationsfehler ergänzen | Offen | — |
| 50 | Testkonfiguration | `test:release-version` in `package.json` um `scripts/audit-npm-security.test.mjs` und `scripts/workflow-security.test.mjs` erweitern | Offen | — |
| 51 | Dokumentation | `Docs/maintenance/security-scan-gate.md` mit Scope, Gate-Platzierung, Schwellwert `high` und Fail-Verhalten erstellen | Offen | — |
| 52 | Dokumentation | In `Docs/maintenance/security-scan-gate.md` das Ausnahmeformat, den Erneuerungsprozess und die Artefakte dokumentieren | Offen | — |
| 53 | Dokumentation | In `Docs/maintenance/security-scan-gate.md` Playwright-Versionsentscheidung, SHA-Pinning und Dependabot-Kompatibilität dokumentieren | Offen | — |
| 54 | Dokumentation | In `Docs/maintenance/security-scan-gate.md` die PR-#648-Evidenz mit Befund E-1, Empfehlung M-9, Branch, Commit `4bf73a5b47ccbd435cb5b94fd64a38e61534690a` und Blob `df528f34b6a4cfa67a3b87e213cd8a5f98aff3e9` referenzieren | Offen | — |
| 55 | Validierung | `npm run test:release-version` nach den Erweiterungen ausführen | Offen | — |
| 56 | Validierung | Alle Workflow- und Composite-Action-YAML-Dateien mit PyYAML auf syntaktische Parsebarkeit prüfen | Offen | — |
| 57 | Validierung | `node scripts/audit-npm-security.mjs` gegen die echte Root-Lock-Datei ausführen und Exit-Code sowie beide Ausgabedateien prüfen | Offen | — |
| 58 | Validierung | Nach der Migration per Grep/Guard sicherstellen, dass keine externe mutable `uses: ...@v`-Referenz mehr besteht | Offen | — |
| 59 | Validierung | PR-Checks fail-fast beobachten und insbesondere den lockfile-basierten Playwright-Installationsschritt prüfen | Offen | — |
| 60 | Validierung | `security-scan.yml` nach Push per `workflow_dispatch` auf dem Taskbranch auslösen, Lauf beobachten und die Artefakte `vulnerable-packages-scan` sowie `npm-audit-scan` prüfen | Offen | — |
