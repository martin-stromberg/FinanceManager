# Playwright-Konfiguration und Channel-Fallback

Stand: 2026-12-20. Rein lesende Recherche.

## .NET-Seite (`FinanceManager.Tests.E2E`)

### Konfiguration: `Infrastructure/PlaywrightTestOptions.cs`

| Eigenschaft | Quelle | Default |
|---|---|---|
| `BrowserChannel` (Z. 16) | Env `PLAYWRIGHT_BROWSER_CHANNEL` | `"msedge"` — Tests laufen standardmäßig gegen installiertes Edge |
| `Headless` (Z. 26) | Env `PLAYWRIGHT_HEADED` (invertiert) | `true` |
| `ActionTimeoutSeconds` / `NavigationTimeoutSeconds` | fest | 10 / 30 |
| `TraceEnabled` / `ArtifactCaptureEnabled` | Env `PLAYWRIGHT_TRACE` / `PLAYWRIGHT_ARTIFACTS` | aus |

### Launch-Pfad: `Infrastructure/PlaywrightWebAppFixture.cs`, `LaunchBrowserAsync` (Z. 318–353)

1. `BrowserTypeLaunchOptions` wird **einmal** erzeugt (Z. 320–323), nur `Headless` gesetzt, **keine `Args`**.
2. Engine-Auswahl Z. 325–331: Chromium / Firefox / WebKit laufen **alle über denselben Optionspfad** — für chromium-spezifische Schalter ist eine Engine-Bedingung nötig.
3. Nur bei Chromium und nicht-leerem `BrowserChannel`: `opts.Channel` (Z. 333–336).
4. Primär-Launch Z. 340; **Fallback** im `catch` (Z. 342–352): wenn Channel ≠ `"chromium"`, wird `opts.Channel = null` gesetzt und mit **demselben Optionsobjekt** erneut gestartet (Z. 347–348). Würden `Args` am Optionsobjekt gesetzt, wirkte der Schalter in beiden Pfaden ohne Mehraufwand — der Fallback nutzt bereits denselben Optionspfad (beantwortet Aufgabe 3 der Anforderung für die C#-Seite: **ja, gleicher Pfad**).
5. Browser-Instanzen werden pro Engine gecacht (`GetOrCreateBrowserAsync`, Z. 306–316) — der Launch erfolgt nur einmal pro Engine und Testlauf.

### Zweiter, unabhängiger Launch-Punkt

`Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs` (`BlazorServerSyncBrowserFixture`, Z. 171–197): startet eigenständig headless Chromium ohne Channel und ohne Args. Im Issue nicht genannt — **Scope-Lücke**, die die Planung schließen muss.

## Node-Seite (`scripts/screenshots/`)

### Versionen

- `scripts/screenshots/package.json`: `playwright@1.62.0` (CommonJS-Projekt).
- Root-`package.json` devDependencies: `playwright@1.66.0` — zwei verschiedene Playwright-Versionen im Repo; für den Launch-Schalter irrelevant (beide unterstützen `args`/`channel` identisch), aber als Drift notiert.

### Channel-Nutzung in JS

Dreifach kopiertes Fallback-Muster (`channel: 'msedge'`, Fallback ohne Channel im `catch`):

- `cssom-gate.js` Z. 114–121 (`launchEngine`)
- `csp-visual-evidence.js` Z. 63–69 (`launchBrowser`)
- `csp-visual-baseline.js` Z. 168–175 (`launchEngine`)

Im Gegensatz zur C#-Seite ist das Fallback-Optionsobjekt in JS **nicht gemeinsam** — jeder Launch-Aufruf erhält ein eigenes Literal; ein zentraler Helfer muss beide Aufrufe abdecken.

### Skriptspezifische args, die erhalten bleiben müssen

`--disable-features=LocalNetworkAccessChecks,BlockInsecurePrivateNetworkRequests` und `--allow-insecure-localhost` in `generate-screenshots.js` (Z. 22) und `mcp-granular-shots.js` (Z. 55). Das zentrale Argument-Array muss eine **Merge-Funktion** anbieten (Basis-Args + skriptspezifische Args), sonst gehen diese verloren (Risiko laut Anforderung).

### Gemeinsames Modul — Ablageort nach Projektstrukturregeln

AGENTS.md („Skripte und Skripttests"): Helfer gehören nach `scripts/<Bereich>/<zweck-in-kebab-case>.<ext>`. Der Bereich ist `scripts/screenshots/`; dort existiert bereits `lib/app-harness.js` als gemeinsames Modul für App-Start/Auth — der etablierte und regelkonforme Ablageort für die zentrale JS-Launch-Konfiguration ist daher **`scripts/screenshots/lib/`** (z. B. `lib/browser-launch.js`), mit zugehörigem Node-Test als `lib/browser-launch.test.mjs` bzw. — konform zur bisherigen flachen Ablage der `.test.mjs` — als Guard-Test, der alle `scripts/screenshots/*.js` auf direkte `chromium.launch`-Aufrufe scannt. Es existiert aktuell **kein** zentrales Launch-Modul (beantwortet Offene Frage 1: muss neu angelegt werden).

## Plattformaspekte

- `--disable-custom-jumplist` ist ein Chromium-interner Schalter; auf Linux/macOS wirkungslos, aber unschädlich (deckt sich mit der nicht-funktionalen Anforderung).
- Bei `channel: 'msedge'`/'chrome' werden Args ebenfalls an die Browser-Binary durchgereicht — der Schalter wirkt also auch im Edge-/Chrome-Kanal, der laut `PlaywrightTestOptions` sogar der **Default** ist. Das ist wichtig, weil die beobachteten Jumplist-Artefakte vermutlich überwiegend aus msedge-Channel-Läufen stammen.
- Temporäre Profilverzeichnisse: Die unzuverlässige Aufräumung der Playwright-Temp-Profile ist explizit **Out of Scope** (Anforderung), nur thematisch benachbart.
