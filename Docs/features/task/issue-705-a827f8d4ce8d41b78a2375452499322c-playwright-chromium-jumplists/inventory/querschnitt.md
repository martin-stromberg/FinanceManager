# Querschnitt: Alle Chromium-/Browser-Startpunkte im Repository

Stand: 2026-12-20, Branch `task/issue-705-a827f8d4ce8d41b78a2375452499322c-playwright-chromium-jumplists`.
Rein lesende Recherche, keine Codeänderungen.

## Suchraum und Suchmuster

Vollständiger Repository-Suchraum (`D:\Repositories\softwareschmiede\a827f8d4-ce8d-41b7-8a23-75452499322c`, inkl. aller Unterprojekte, `scripts/`, `tools/`, `.github/`, `Docs/`):

| Muster | Ergebnis |
|---|---|
| `chromium\.launch` | 10 Startpunkte in 9 JS-Dateien (alle unter `scripts/screenshots/`) |
| `LaunchAsync` / `BrowserTypeLaunchOptions` (`*.cs`) | 2 C#-Dateien, beide in `FinanceManager.Tests.E2E` |
| `LaunchPersistentContextAsync` / `launchPersistentContext` | **kein Treffer** im gesamten Repo |
| `BrowserNewContextOptions` | nur kontextbezogen (kein Launch), `PlaywrightWebAppFixture.cs:236` |
| `--disable-custom-jumplist` / `disable-custom-jumplist` | **kein einziger Treffer** im gesamten Repo außerhalb der requirement.md dieses Issues |
| `channel:` / `Channel` / `msedge` / `chrome` | Treffer in `cssom-gate.js`, `csp-visual-evidence.js`, `csp-visual-baseline.js` (JS) sowie `PlaywrightWebAppFixture.cs` + `PlaywrightTestOptions.cs` (C#) |
| `puppeteer` / `executablePath` / `connectOverCDP` | **kein Treffer** (Suchraum: gesamtes `scripts/`, case-insensitive) — keine alternativen Browser-Launcher |
| `firefox\.launch` / `webkit\.launch` | 4 Treffer in `cssom-gate.js` (Z. 123/126) und `csp-visual-baseline.js` (Z. 177/180) — nicht Chromium, aber in denselben `launchEngine`-Funktionen |

Negative Aussage „keine weiteren Browser-Startpunkte außerhalb der genannten Dateien": gestützt durch die repoweite Suche nach `chromium\.launch|LaunchAsync|BrowserTypeLaunchOptions|LaunchPersistentContextAsync` über alle Dateitypen; einzige Treffer außerhalb von Code waren Dokumentationsdateien (`requirement.md`, älteres Inventar `issue-662`).

## C#-Startpunkte (.NET / Microsoft.Playwright)

| # | Datei | Symbol / Zeilen | Args vorhanden | Channel / Fallback | Bewertung zentraler Schalter |
|---|---|---|---|---|---|
| C1 | `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` | `LaunchBrowserAsync`, Z. 318–353; Launchs Z. 340 und 348 | **nein** — `BrowserTypeLaunchOptions` (Z. 320–323) setzt nur `Headless` | `opts.Channel` aus `_options.BrowserChannel` (Z. 333–336), Fallback: bei Fehler `Channel = null` und erneuter Launch mit **denselben `opts`** (Z. 344–348) | **Ja, teilweise:** ein einziger Optionspfad für Primär- und Fallback-Launch. Würde `Args` am `opts`-Objekt gesetzt, wirkte der Schalter für beide Starts automatisch. Zentrale Stelle für alle E2E-Fixtures. |
| C2 | `FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs` | `BlazorServerSyncBrowserFixture.InitializeAsync`, Z. 181–185 | **nein** — nur `Headless = true` | kein Channel, kein Fallback | **Nein:** eigenständiger, vom Issue nicht genannter Launch-Punkt außerhalb des zentralen Fixtures. **Neubefund dieser Inventarisierung** — muss in den Scope. |

### Ableitungen zu C#

- `PlaywrightWebAppFixture` ist die Basis aller spezialisierten Fixtures (`CspProductionWebAppFixture`, `HairpinRedirectWebAppFixture`, `LoginRateLimitingWebAppFixture`, `PathBaseWebAppFixture`, `RegistrationGateWebAppFixture`, `ReverseProxyWebAppFixture`, `SessionExpiryWebAppFixture` — alle unter `FinanceManager.Tests.E2E/Infrastructure/`); keines davon startet selbst einen Browser (Suchmuster `LaunchAsync` in `*.cs`: nur die zwei o. g. Dateien).
- `BrowserChannel` kommt aus `PlaywrightTestOptions.cs` (Z. 16): Env `PLAYWRIGHT_BROWSER_CHANNEL`, Default `"msedge"`.
- **Wichtig für die Planung:** `LaunchBrowserAsync` startet über denselben Optionspfad auch Firefox und WebKit (Z. 325–331). Ein chromium-spezifischer Schalter in `Args` darf daher nur für `PlaywrightBrowserEngine.Chromium` gesetzt werden, nicht pauschal für alle Engines.
- `BrowserNewContextOptions` (Z. 236) ist rein kontextbezogen und launch-irrelevant.

## JS-Startpunkte (Node / playwright, CommonJS)

Alle in `scripts/screenshots/`; Abhängigkeit `playwright@1.62.0` aus `scripts/screenshots/package.json`. `require('playwright')` in genau diesen 9 Dateien (Suchmuster `playwright` in `scripts/**/*.js`).

| # | Datei | Zeile(n) | Vorhandene args | Channel / Fallback | Bewertung zentraler Schalter |
|---|---|---|---|---|---|
| J1 | `scripts/screenshots/render-proposals.js` | 27 | keine (`{ headless: true }`) | keiner | Nein — direkter Launch |
| J2 | `scripts/screenshots/probe-circuit-auth.js` | 9 | keine (`{ headless: true }`) | keiner | Nein — direkter Launch |
| J3 | `scripts/screenshots/mcp-granular-shots.js` | 55 | **ja:** `--disable-features=LocalNetworkAccessChecks,BlockInsecurePrivateNetworkRequests`, `--allow-insecure-localhost` | keiner | Nein — eigene args müssen bei Zentralisierung gemergt werden |
| J4 | `scripts/screenshots/generate-screenshots.js` | 22 | **ja:** dieselben zwei wie J3 | keiner | Nein — Merge-Anforderung wie J3 |
| J5 | `scripts/screenshots/generate-inventory.js` | 544 | keine (`{ headless: true }`) | keiner | Nein — direkter Launch |
| J6 | `scripts/screenshots/fm-verify-iter5.js` | 39 | keine — `chromium.launch()` ganz ohne Optionen (headed!) | keiner | Nein — direkter Launch |
| J7 | `scripts/screenshots/cssom-gate.js` | 117 + 119 | keine | `channel: 'msedge'`, Fallback im `catch` ohne Channel | Nein — Fallback-Pfad nutzt zwar dasselbe Muster wie C1, aber ohne gemeinsames Optionsobjekt; beide Launchs einzeln zu erfassen |
| J8 | `scripts/screenshots/csp-visual-evidence.js` | 65 + 67 | keine | wie J7 (`launchBrowser`, Z. 63–69) | Nein — dupliziertes Fallback-Muster |
| J9 | `scripts/screenshots/csp-visual-baseline.js` | 171 + 173 | keine | wie J7 (`launchEngine`, Z. 168–175) | Nein — dupliziertes Fallback-Muster |

### Ableitungen zu JS

- **Duplikation:** Das msedge-Fallback-Muster ist dreifach kopiert (J7, J8, J9). Eine Zentralisierung beseitigt neben dem Jumplist-Problem auch diese Drift.
- **Firefox/WebKit:** `cssom-gate.js` (Z. 123/126) und `csp-visual-baseline.js` (Z. 177/180) starten auch Firefox/WebKit — chromium-interne Schalter dürfen dort nicht landen (analog C1).
- **Keine Starts** in den übrigen Dateien des Verzeichnisses (`csp-visual-compare.js`, `merge-baselines.js`, `make-gif.js`) — belegt durch die repoweite Suche nach `chromium.launch` bzw. `playwright` (keine Treffer in diesen Dateien).
- **`scripts/stitch/`** (eigenes Node-Unterprojekt mit `package-lock.json`): keine Playwright-Nutzung, keine Browser-Starts (Suchmuster `chromium|playwright|launch` in `scripts/stitch/*.mjs` — kein Treffer im Repogrep).
- **Bestehendes gemeinsames Modul:** `scripts/screenshots/lib/app-harness.js` bündelt bereits App-Start/Login, startet aber **keinen** Browser. Es existiert also noch **kein** zentrales Launch-Modul (beantwortet Offene Frage 1 der Anforderung: muss neu angelegt werden), aber das `lib/`-Verzeichnis ist der etablierte Ablageort.

## Gesamtbewertung

- Der zentrale Schalter wirkt **aktuell nirgendwo** — `--disable-custom-jumplist` kommt im gesamten Repository nicht vor (repoweiter Grep, einzige Treffer in der Anforderungsdatei selbst).
- C# besitzt mit `LaunchBrowserAsync` bereits einen quasi-zentralen Optionspfad (C1), der jedoch für C2 umgangen wird und keine `Args` kennt.
- JS besitzt **keinerlei** Zentralisierung: 10 direkte `chromium.launch`-Aufrufe in 9 Dateien, davon 4 mit Channel-Fallback in 3-fach kopiertem Muster und 2 mit skriptspezifischen `args`.
