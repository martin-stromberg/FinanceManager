# Lizenzprüfung Drittanbieter-Abhängigkeiten

**Status: Keine Unstimmigkeiten**

Datum: 2026-03-19
Branch: `task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von`
Vergleichsbasis: `staging` (Merge-Base `9bd4a1f8`)
Projektlizenz: **MIT** (`LICENSE` im Repo-Wurzelverzeichnis)

## Vorgehen

Diff aller Abhängigkeitsdateien (`*.csproj`, `NuGet.config`, `package.json`, `package-lock.json`, `Directory.Packages.props`) zwischen Merge-Base mit staging und dem Branch-Stand (HEAD plus uncommitted Worktree-Änderungen).

## NuGet (.NET)

### Entfernt

| Paket | Version | Bemerkung |
|---|---|---|
| `msTools.Web.Blazor` | 1.0.0 | Aus `FinanceManager.Web.csproj` und `FinanceManager.Tests.csproj` entfernt; zugehöriger lokaler Feed `external/msTools.Web.Blazor` aus `NuGet.config` entfernt. Entfernung erfordert keine Lizenzprüfung. |

### Hinzugefügt oder aktualisiert

**Keine.** Es gibt im Branchdiff keine neuen oder versionserhöhten NuGet-Abhängigkeiten.

## npm (Node.js)

### Root-`package.json`

Unverändert gegenüber staging — keine neuen oder aktualisierten Abhängigkeiten.

### `scripts/screenshots/package.json` (playwright / pngjs / gifenc)

Die Datei ist **unverändert gegenüber staging** (`git show 9bd4a1f8:scripts/screenshots/package.json` identisch). Die Abhängigkeiten wurden bereits in PR #381 (`e3c167cc`) eingeführt und sind **nicht neu im Branchdiff**. Der Branch fügt lediglich neue Skripte hinzu (`csp-visual-compare.js`, geändertes `csp-visual-baseline.js`), die diese bereits vorhandenen Abhängigkeiten nutzen.

Zur Vollständigkeit — Lizenzprüfung der vorhandenen Abhängigkeiten (Quelle: `scripts/screenshots/node_modules/*/package.json`, Feld `license`):

| Paket | Version | Lizenz | Kompatibel mit MIT? |
|---|---|---|---|
| `playwright` | 1.62.0 | Apache-2.0 | Ja — Apache-2.0 ist mit MIT-Projekten kompatibel (permissiv, nur dev/test-seitige Nutzung, kein Copyleft) |
| `pngjs` | 7.0.0 | MIT | Ja — identische Lizenz |
| `gifenc` | 1.0.3 | MIT | Ja — identische Lizenz |

Zusätzlich sind alle drei Pakete in einem `private`-Modul deklariert (kein Publish) und dienen ausschließlich dem Screenshot-/Test-Tooling — sie werden nicht mit der Anwendung ausgeliefert. `scripts/fm-reconnect-modal.test.mjs` (neu im Branch) verwendet nur Node.js-Builtin-Module (`node:test`, `node:assert`, `node:module`, `node:path`, `node:url`) und zieht keine neue Abhängigkeit nach sich.

### `scripts/stitch/package.json`

Unverändert gegenüber staging.

## Ergebnis

- **NuGet:** ausschließlich Entfernung von `msTools.Web.Blazor` — keine Lizenzrelevanz.
- **npm:** keine neuen oder aktualisierten Abhängigkeiten im Branchdiff; die erwähnten Screenshot-Tooling-Pakete (playwright/pngjs/gifenc) stammen aus staging und sind mit ihren Lizenzen (Apache-2.0, MIT, MIT) vollständig kompatibel zur MIT-Projektlizenz.
- Keine Copyleft-Lizenzen (GPL/LGPL/AGPL/CC-BY-SA o. ä.) in den betroffenen Abhängigkeiten.

**Keine Unstimmigkeiten — keine Auflösungswege erforderlich.**
