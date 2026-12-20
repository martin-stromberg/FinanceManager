# Test-Infrastruktur für den Regressionsschutz

Stand: 2026-12-20. Rein lesende Recherche.

## Node-Tests (`node:test`, `.test.mjs`)

**Bestehende Infrastruktur** (Suchmuster `*.test.mjs` unter `scripts/`):

| Datei | Prüfgegenstand |
|---|---|
| `scripts/attachments-dragover.test.mjs` | Web-JS `wwwroot` (funktionaler Test) |
| `scripts/fm-copy-text.test.mjs` | Web-JS |
| `scripts/fm-css-vars.test.mjs` | Web-JS |
| `scripts/fm-reconnect-modal.test.mjs` | Web-JS |
| `scripts/audit-npm-security.test.mjs` | `scripts/audit-npm-security.mjs` |
| `scripts/generate-update-manifest.test.mjs` | `scripts/generate-update-manifest.mjs` |
| `scripts/resolve-release-version.test.mjs` | `scripts/resolve-release-version.mjs` |
| `scripts/workflow-security.test.mjs` | **Guard-Test**: scannt `.github/workflows` und `.github/actions` dateiweise auf Verstöße (SHA-Pinning) — direktes Vorbild für einen dateiscannenden Jumplist-Guard |

**Ausführung:** Root-`package.json`, Script `test:release-version`:

```
node --test scripts/resolve-release-version.test.mjs scripts/generate-update-manifest.test.mjs scripts/audit-npm-security.test.mjs scripts/workflow-security.test.mjs
```

Wichtige Befunde:

- Die Testliste im npm-Script ist **explizit aufgezählt** — ein neuer Guard-Test muss dort ergänzt werden, sonst läuft er nicht mit (oder die Aufrufe werden auf Verzeichnis-Glob umgestellt, was die vier Web-JS-Tests einbezöge).
- **CI-Einbindung fehlt offenbar:** `grep` nach `test.mjs` / `test:release-version` in `.github/workflows/*.yml` ergab **keine Treffer** (Suchraum: alle Workflow-Dateien). Die Node-Tests laufen damit aktuell nur lokal/auf Anforderung — für die Wirksamkeit des Regressionsschutzes in der Planung zu berücksichtigen.
- `scripts/screenshots/package.json` (CommonJS, `playwright@1.62.0`, `pngjs`, `gifenc`) hat **kein** `test`-Script und keine eigenen Tests.

### Konventionen aus AGENTS.md (Abschnitt „Skripte und Skripttests")

- Neue Helfer: `scripts/<Bereich>/<zweck-in-kebab-case>.<ext>` — für den zentralen Launcher also `scripts/screenshots/lib/browser-launch.js` (oder flach `scripts/screenshots/browser-launch.js`); das bestehende `lib/`-Verzeichnis mit `app-harness.js` ist der etablierte Ort für gemeinsame Module dieses Bereichs.
- Node-Tests: `<Name>.test.mjs` **beim Skript** — ein Guard für das Launch-Modul gehört damit als `browser-launch.test.mjs` in denselben Ordner wie das Modul. Achtung: bisherige `.test.mjs` liegen in `scripts/` und sind ESM; die Screenshot-Skripte sind CommonJS — der Guard-Test kann als reiner Datei-Scan unabhängig vom Modulsystem arbeiten (Vorbild `workflow-security.test.mjs`, das nur Dateien liest und Regex-Muster prüft).

## .NET-Guard-Tests (`FinanceManager.Tests/Architecture/`)

| Datei | Muster |
|---|---|
| `FinanceManager.Tests/Architecture/RazorRootAbsolutePathTests.cs` | Dateiscannender Regex-Guard über `*.razor`/`*.cs` mit dokumentierten Residualbereichen in den XML-Remarks — **Muster-Vorbild** für einen C#-seitigen Scan-Guard (z. B. „kein `LaunchAsync` ohne zentrale Launch-Options-Fabrik") |
| `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` | Vollständigkeits-Assertion für Enums (nicht direkt relevant) |

Hinweis: `RazorRootAbsolutePathTests` liegt zwar unter `Architecture/`, trägt aber den Namespace `FinanceManager.Tests.Web` — bei Neuanlage ist die AGENTS-Ablage `FinanceManager.Tests/Architecture/` mit passendem Namespace zu wählen.

## E2E-Infrastruktur für den funktionalen Nachweis

- `FinanceManager.Tests.E2E/Infrastructure/` enthält neben dem Fixture auch `PlaywrightBrowserSession.cs` (Artefakt-Capture), `PlaywrightTestOptions.cs` (Env-Konfiguration) und die Fixture-Sammlung. Ein „repräsentativer Chromium-Lauf" (Akzeptanzkriterium 4/5) kann über jeden beliebigen E2E-Test der `PlaywrightCollection` erfolgen; der Vorher/Nachher-Vergleich von `%AppData%\Microsoft\Windows\Recent\CustomDestinations` ist manuell/skriptgestützt zu führen — es existiert **keine** vorhandene Infrastruktur dafür (Suchmuster `CustomDestinations` repoweit: nur requirement.md).
