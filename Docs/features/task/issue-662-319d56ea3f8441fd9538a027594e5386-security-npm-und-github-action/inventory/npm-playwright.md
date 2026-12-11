# Bestand: npm-Manifeste, `package-lock.json` und Playwright-Setup

## Root-`package.json`

Datei: `package.json`

| Bereich | aktueller Bestand |
|---|---|
| Paketname | `finance-manager-release`, `private: true` (Zeilen 1-3) |
| Node-Engine | `node >=26.13` (Zeilen 4-6) |
| Scripts | `release: semantic-release`; `test:release-version: node --test scripts/resolve-release-version.test.mjs scripts/generate-update-manifest.test.mjs` (Zeilen 7-10) |
| devDependencies | exakt gepinnt: `@semantic-release/commit-analyzer` 13.0.1, `@semantic-release/github` 12.0.11, `@semantic-release/release-notes-generator` 14.1.1, `conventional-changelog-conventionalcommits` 9.3.1, `semantic-release` 26.0.1 (Zeilen 11-17) |
| Playwright | nicht in `dependencies` oder `devDependencies` vorhanden |

Die Root-Abhängigkeiten bilden die semantic-release-Kette. `release.config.js` nutzt `@semantic-release/commit-analyzer`, `@semantic-release/release-notes-generator` und `@semantic-release/github` als Plugins (Zeilen 13-53) sowie den lokalen Verifier `./scripts/verify-release-version.cjs` (Zeile 31).

## Root-`package-lock.json`

Datei: `package-lock.json`

- `lockfileVersion: 3` (Zeile 3), `requires: true` (Zeile 4).
- Der Root-Eintrag spiegelt die fünf devDependencies und die Engine `node >=26.13` (Zeilen 6-17).
- Die Lock-Datei enthält 463 Einträge im `packages`-Objekt inklusive Root-Eintrag.
- Es gibt keinen Eintrag `node_modules/playwright` oder `node_modules/playwright-core` in der Root-Lock-Datei.
- Integritäts- und Resolved-Felder sind vorhanden, z. B. `cross-spawn` 7.0.6 mit `resolved`/`integrity` in Zeilen 1400 ff., `handlebars` 4.7.9 in Zeilen 1893 ff., `undici` 7.28.0 in Zeilen 5738 ff.

## npm-Audit-Ausgangslage

Der zum Anforderungsbefehl passende Baseline-Lauf `npm audit --audit-level=high` wurde ohne `node_modules` direkt gegen die vorhandene Lock-Datei ausgeführt und endete mit Exit-Code 1. Nachweise:

- Textlog: [npm-audit-exact-baseline.log](test-results/npm-audit-exact-baseline.log)
- Exit-Code: [npm-audit-exact-baseline.exitcode.txt](test-results/npm-audit-exact-baseline.exitcode.txt)
- Maschinenlesbares JSON: [npm-audit-baseline.json](test-results/npm-audit-baseline.json)

Ergebnis zum Inventurzeitpunkt: **19 vulnerabilities (14 moderate, 3 high, 2 critical)**. Die high/critical-relevanten Paketgruppen im Textlog sind:

- `cross-spawn` 7.0.0-7.1.0, Severity critical; im Lock ist `node_modules/cross-spawn` 7.0.6.
- `handlebars` 3.0.0-4.7.9, Severity critical; im Lock ist `node_modules/handlebars` 4.7.9.
- `tar` <=8.0.1, Severity high; im Lock ist `node_modules/npm/node_modules/tar` 7.5.22.
- `undici` 7.0.0-7.30.0, Severity high; im Lock ist `node_modules/undici` 7.28.0 sowie zusätzlich `undici` 6.29.1 unter `@actions/http-client`/`npm`.

Zusätzlich werden moderate Befunde für `glob`/`minimatch` über die transitive `npm`-Abhängigkeit der semantic-release-Kette ausgewiesen. Die Audit-Ausgabe nennt teils `npm audit fix` und teils ein Breaking Change auf `semantic-release@21.1.2` bei `npm audit fix --force`; das ist nur Bestand des Scan-Logs, keine umgesetzte Maßnahme.

## Weitere npm-Manifeste im Repository

Neben der Root-Lock-Datei existieren zwei weitere, eigenständige npm-Abhängigkeitsbäume:

| Pfad | Inhalt | Lock-Stand |
|---|---|---|
| `scripts/screenshots/package.json` | `playwright` 1.62.0, `pngjs` 7.0.0, `gifenc` 1.0.3 als `dependencies` (Zeilen 5-9) | `scripts/screenshots/package-lock.json`, lockfileVersion 3, 6 `packages`-Einträge |
| `scripts/stitch/package.json` | `@google/stitch-sdk` `^0.3.5` als `dependencies` (Zeilen 13-15) | `scripts/stitch/package-lock.json`, lockfileVersion 3, 120 `packages`-Einträge |

Diese beiden Bäume sind nicht Teil der Root-`package-lock.json`. Der Root-`npm audit`-Lauf oben bewertet daher nicht ihre Lock-Dateien. In `.github/dependabot.yml` ist für npm nur `directory: /` konfiguriert; separate npm-Einträge für `scripts/screenshots` oder `scripts/stitch` existieren nicht.

## Playwright in CI und Tests

### CI-Workflows

Der Browser-Bezug steht aktuell nicht in `package.json`, sondern ad hoc in zwei Workflow-Schritten:

- `.github/workflows/pr-staging-ci.yml:136-137`: `npx playwright@1.64.1 install --with-deps`
- `.github/workflows/staging-ci.yml:126-127`: `npx playwright@1.64.1 install --with-deps`

Beide Jobs führen unmittelbar vorher `npm ci` aus (`pr-staging-ci.yml:133-134`, `staging-ci.yml:123-124`) und richten Node mit `actions/setup-node@v7`, `node-version: '26'` und `cache: npm` ein (`pr-staging-ci.yml:124-131`, `staging-ci.yml:114-121`).

`release.yml` nutzt `npm ci` für die Release-Toolchain (`release.yml:44-45`), enthält aber keinen Playwright-Schritt. `security-scan.yml` enthält weder Node-Setup noch `npm ci` oder `npm audit`.

### E2E-Testprojekt

Datei: `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj`

- Das E2E-Projekt ist ein .NET/xUnit-Projekt (`net10.0`, Zeilen 4-8).
- Es referenziert `Microsoft.Playwright` als NuGet-Paket in Version **1.65.1** (Zeile 18).
- Es gibt keine JavaScript-/Node-Testrunner-Konfiguration und kein `@playwright/test`-Projekt.

Die Implementierung verwendet die .NET-API:

- `PlaywrightWebAppFixture.cs` importiert `Microsoft.Playwright` (Zeile 7), erzeugt die API mit `Microsoft.Playwright.Playwright.CreateAsync()` (Zeile 120) und startet Chromium über `playwright.Chromium.LaunchAsync(...)` (Zeilen 286-312).
- `PlaywrightBrowserSession.cs` kapselt `IBrowserContext`/`IPage` und speichert Screenshots, HTML, Browserlogs und Traces (Zeilen 31-99).
- `PlaywrightTestOptions.cs` wählt standardmäßig den Browserkanal `msedge` (Zeile 16); schlägt der Start mit gesetztem Kanal fehl, wiederholt `LaunchBrowserAsync` den Start ohne Kanalangabe und nutzt damit den von Playwright gebündelten Chromium (`PlaywrightWebAppFixture.cs:298-311`). Traces/Artefakte sind über `PLAYWRIGHT_TRACE` und `PLAYWRIGHT_ARTIFACTS` steuerbar (`PlaywrightTestOptions.cs:38-52`).

Auf der Inventurmaschine ist Microsoft Edge 158.0.4370.61 vorhanden; zusätzlich existieren mehrere Playwright-Browsercaches unter dem Benutzerprofil (Nachweis [playwright-browser-environment.log](test-results/playwright-browser-environment.log)). Die CI installiert Browser trotzdem explizit per `npx playwright@1.64.1`.

### Welches npm-Playwright-Paket im Bestand tatsächlich verwendet wird

- Für die .NET-E2E-Tests wird zur Laufzeit die NuGet-Bibliothek `Microsoft.Playwright` verwendet, nicht das npm-Paket `@playwright/test`.
- Der npm-Bezug in den CI-Workflows dient ausschließlich dem CLI-Aufruf `playwright install --with-deps` zur Browserinstallation. Diese CLI ist im npm-Paket `playwright` enthalten; in `scripts/screenshots/package-lock.json` ist erkennbar, dass `playwright` die Binary `playwright: cli.js` bereitstellt und `playwright-core` als eigene Abhängigkeit enthält.
- `@playwright/test` kommt im Repository außerhalb der Anforderungsdatei nicht als Manifest- oder Codebezug vor.
- Separat davon verwendet die Screenshot-Generierung `scripts/screenshots/generate-screenshots.js` die JavaScript-API per `require('playwright')` (Zeile 1) und besitzt ihre eigene nested `package.json` mit `playwright` 1.62.0. Das ist ein eigenständiger Tooling-Baum, nicht der Root-Release- oder E2E-Testbaum.

Die Versionen sind aktuell nicht einheitlich: CI-Browserinstallation `playwright@1.64.1`, NuGet `Microsoft.Playwright` 1.65.1, Screenshot-Tooling `playwright` 1.62.0.
