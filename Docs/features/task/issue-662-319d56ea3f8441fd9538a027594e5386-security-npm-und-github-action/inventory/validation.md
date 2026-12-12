# Bestand: Validierungs- und Testmöglichkeiten für Workflow-/npm-Änderungen

## In dieser Umgebung verfügbare Werkzeuge

Nachweis der Versionsumgebung: [environment.txt](test-results/environment.txt).

| Werkzeug | Stand auf der Inventurmaschine | Eignung/Grenze |
|---|---|---|
| Node.js | `v24.15.0` | Für reine Node-Tests nutzbar, aber niedriger als die in `package.json` geforderte Engine `>=26.13`; dadurch entstehen bei `npm ci` EBADENGINE-Warnungen. Die CI richtet dagegen Node 26 ein. |
| npm | `11.10.0` | Kann `npm audit` und `npm ci` ausführen; Audit basiert auch ohne installiertes `node_modules` auf der Lock-Datei. |
| .NET SDK | `11.0.101` | Baut/testet `net10.0` lokal; CI verwendet `actions/setup-dotnet` mit `10.0.x`. `global.json` enthält nur den Microsoft.Testing.Platform-Runner und pinnt kein SDK. |
| PowerShell | `7.6.11` | Kann die gleichen pwsh-Kommandos wie die Workflows ausführen. |
| Python/PyYAML | Python `3.13.14`, PyYAML `6.0.3` | YAML-Syntax der Workflow-/Action-Dateien lokal parsebar; keine GitHub-Actions-Semantikprüfung. |
| GitHub CLI | `gh 2.92.0`; `gh extension list` ohne installierte Erweiterungen | Kann Workflow-Läufe nach Push/auf dem Remote-Branch auslösen und beobachten. Für `security-scan.yml` ist `workflow_dispatch` bereits deklariert. Die optionale `gh-actions-lock`-Erweiterung ist nicht installiert; Nachweis [gh-extension-list.log](test-results/gh-extension-list.log). |
| `actionlint` | nicht installiert; `npx --yes actionlint -version` scheitert mit „could not determine executable to run" | Keine semantische Workflow-Linting-Möglichkeit ohne zusätzliche Installation. |
| Docker/Go | nicht installiert | Kein einfacher lokaler Bezug von `actionlint` über Container oder `go install` in dieser Umgebung. |

## Bereits ausgeführte Validierungen im Bestand

| Prüfung | Ergebnis | Nachweis |
|---|---|---|
| YAML-Syntaxparse aller 10 Workflows und 2 Composite Actions mit PyYAML | 12/12 Dateien syntaktisch parsebar, Exit-Code 0 | [yaml-syntax-validation.log](test-results/yaml-syntax-validation.log), [yaml-syntax-validation.exitcode.txt](test-results/yaml-syntax-validation.exitcode.txt) |
| `npm run test:release-version` | 26/26 Node-Tests bestanden, Exit-Code 0 | [node-release-version-tests.log](test-results/node-release-version-tests.log), [node-release-version-tests.exitcode.txt](test-results/node-release-version-tests.exitcode.txt) |
| `npm ci --dry-run --ignore-scripts` | Exit-Code 0; Lock/Manifest konsistent genug für Dry-Run, aber EBADENGINE-Warnungen wegen lokalem Node 24 statt gefordertem Node >=26.13 | [npm-ci-dry-run.log](test-results/npm-ci-dry-run.log), [npm-ci-dry-run.exitcode.txt](test-results/npm-ci-dry-run.exitcode.txt) |
| `npm audit --audit-level=high` | Exit-Code 1; 19 Befunde (14 moderate, 3 high, 2 critical) | [npm-audit-exact-baseline.log](test-results/npm-audit-exact-baseline.log), [npm-audit-baseline.json](test-results/npm-audit-baseline.json) |
| `dotnet restore FinanceManager.sln` | Exit-Code 0, aber NU1902/NU1903-Sicherheitswarnings und NU1510-Warnungen | [dotnet-restore.log](test-results/dotnet-restore.log), [dotnet-restore.exitcode.txt](test-results/dotnet-restore.exitcode.txt) |
| Build der drei Testprojekte | Exit-Code 0 | [dotnet-build-tests.log](test-results/dotnet-build-tests.log), [dotnet-build-tests.exitcode.txt](test-results/dotnet-build-tests.exitcode.txt) |
| NuGet-Vulnerability-Scan direkt | Exit-Code 0 trotz ausgegebener Befunde; das Gate hängt daher vollständig von der Textauswertung der Composite Action ab, deren englische Suchmuster in der lokalen deutschen Ausgabe nicht vorkamen | [nuget-vulnerable-baseline.log](test-results/nuget-vulnerable-baseline.log), [nuget-vulnerable-baseline.exitcode.txt](test-results/nuget-vulnerable-baseline.exitcode.txt) |

## Einschränkungen lokaler Workflow-Validierung

1. **Kein echter GitHub-Actions-Runner lokal:** Composite Actions und `uses:`-Semantik können nicht vollständig lokal ausgeführt werden. Nur die darin enthaltenen Shell-Kommandos lassen sich reproduzieren.
2. **PyYAML ist nur Syntaxvalidierung:** Es erkennt keine ungültigen GitHub-Expressions, falsche Input-Namen, fehlende Permissions oder Runner-/Action-Fehler.
3. **Locale-abhängige Scan-Textauswertung:** Der lokale NuGet-Scan ist deutsch lokalisiert; die Composite Action sucht englische Textmarker. Die GitHub-hosted Runner verwenden üblicherweise eine englische Umgebung, aber die Workflows setzen keine Locale explizit.
4. **Node-Versionsunterschied:** Die Root-`package.json` erwartet Node >=26.13, lokal ist Node 24.15.0. `npm ci --dry-run` ist dadurch nur eingeschränkt aussagekräftig; in CI wird Node 26 installiert.
5. **Kein Secrets-/Remote-Kontext:** Schritte mit `github.token`, Releases, PR-Erzeugung oder Artefakt-Upload lassen sich lokal nicht gleichwertig prüfen.
6. **Workflow_dispatch ist die vorgesehene End-to-end-Validierung:** `security-scan.yml` hat bereits `workflow_dispatch` (Zeile 13). Ein solcher Lauf wurde für die Bestandsaufnahme nicht ausgelöst, weil er den Remote-Branch/GitHub-Aktionszustand verändert bzw. nach der Implementierung erfolgen muss.

## Vorhandene automatisierte Testabdeckung im CI-/Release-Bereich

- `scripts/resolve-release-version.test.mjs` enthält 22 Node-Tests, darunter zwei Workflow-Regressionstests: `uses one repository-wide release concurrency group` und `checks out the release tag before repairing an existing release asset` lesen `.github/workflows/release.yml` als Text und prüfen konkrete Muster (Zeilen 290-304).
- `scripts/generate-update-manifest.test.mjs` enthält 4 Node-Tests für Manifest-Erzeugung, Tag-basierte Asset-URLs, leere `publishedAt`-Werte und den `main`-Fallback (Zeilen 8-99).
- Es gibt keine Node- oder .NET-Tests, die `.github/actions/security-scan/action.yml`, `security-scan.yml`, Dependabot-Konfiguration, SHA-Pinning oder npm-Audit-Gating prüfen. Eine Suche nach `security-scan`, `vulnerable-packages`, `npm audit`, `upload-artifact`, `setup-node`, `setup-dotnet` und `actions/checkout` in `*.cs`, `*.mjs`, `*.js` und `*.cjs` fand keine Treffer; Nachweis [workflow-test-coverage-search.log](test-results/workflow-test-coverage-search.log).
