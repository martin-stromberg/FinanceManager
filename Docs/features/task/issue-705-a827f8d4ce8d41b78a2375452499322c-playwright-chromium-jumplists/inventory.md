# Bestandsaufnahme: Playwright-Chromium-Starts ohne `--disable-custom-jumplist`

**Issue:** #705 · **Branch:** `task/issue-705-a827f8d4ce8d41b78a2375452499322c-playwright-chromium-jumplists` · **Erstellt:** 2026-12-20
**Art der Recherche:** rein lesend, keine Codeänderungen.

## Detaildokumente

- [inventory/querschnitt.md](inventory/querschnitt.md) — vollständige Querschnittsliste aller Browser-Startpunkte (Datei, Symbol/Zeilen, Technologie, Args/Channel/Fallback, Bewertung)
- [inventory/test-infrastruktur.md](inventory/test-infrastruktur.md) — vorhandene Node-Test- und .NET-Guard-Test-Infrastruktur für den Regressionsschutz
- [inventory/playwright-konfiguration.md](inventory/playwright-konfiguration.md) — Playwright-/Channel-Konfiguration, Fallback-Pfade, Ablageort-Empfehlung

## Kernergebnisse

### 1. `--disable-custom-jumplist` existiert nirgends

Repoweiter Grep nach `disable-custom-jumplist` (gesamtes Repository, alle Dateitypen): einzige Treffer in der Anforderungsdatei selbst. Der Befund des Issues ist bestätigt.

### 2. Vollständiger Suchraum, nicht nur Issue-Dateien

Gesucht wurde repoweit nach `chromium\.launch`, `LaunchAsync`, `BrowserTypeLaunchOptions`, `LaunchPersistentContextAsync`, `BrowserNewContextOptions`, `channel:`/`Channel`, `msedge`/`chrome`, `puppeteer`, `executablePath`, `connectOverCDP`. Ergebnis: **12 Launch-Ausdrücke an 11 Startpunkten in 11 Dateien** (2 C#, 9 JS), davon 4 Launchs in Channel-Fallback-Pfaden. Keine weiteren Launcher (kein Puppeteer, kein `LaunchPersistentContextAsync`, kein CDP-Connect, keine Starts in `scripts/stitch/`, `tools/`, `.githooks/`).

### 3. C#: zentraler Optionspfad existiert, wird aber einmal umgangen

- `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs`, `LaunchBrowserAsync` (Z. 318–353) ist der quasi-zentrale Launch-Punkt aller E2E-Fixtures (7 spezialisierte Fixtures erben ohne eigenen Launch). `BrowserTypeLaunchOptions` hat **keine `Args`**; der msedge-Channel-Fallback nutzt bereits **dasselbe Optionsobjekt** (Z. 347–348) — `Args` einmal setzen würde beide Pfade abdecken.
- **Neubefund:** `FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs` Z. 184 startet eigenständig Chromium (`BlazorServerSyncBrowserFixture`) — im Issue nicht genannt, muss in den Scope.
- Achtung: Über denselben Optionspfad laufen auch Firefox/WebKit — der Schalter darf nur für die Chromium-Engine gesetzt werden.

### 4. JS: keinerlei Zentralisierung, dreifach kopierte Fallback-Logik

10 direkte `chromium.launch(...)`-Aufrufe in 9 Dateien unter `scripts/screenshots/` (Details in [querschnitt.md](inventory/querschnitt.md)). Das msedge-Fallback-Muster ist in `cssom-gate.js`, `csp-visual-evidence.js` und `csp-visual-baseline.js` dreifach dupliziert. Zwei Skripte (`generate-screenshots.js` Z. 22, `mcp-granular-shots.js` Z. 55) haben eigene `args` (`--disable-features=…`, `--allow-insecure-localhost`), die beim Zusammenführen erhalten bleiben müssen — das zentrale Array braucht eine Merge-Schnittstelle. `fm-verify-iter5.js` Z. 39 startet sogar ganz ohne Optionen (headed).

### 5. Zentrale Ablage für JS-Launch-Optionen

Nach AGENTS.md („Skripte und Skripttests": `scripts/<Bereich>/<zweck-in-kebab-case>`) und bestehender Struktur ist **`scripts/screenshots/lib/`** der regelkonforme Ort — dort liegt bereits das gemeinsame Modul `app-harness.js` (App-Start/Auth, ohne Browser-Launch). Empfehlung: neues CommonJS-Modul `scripts/screenshots/lib/browser-launch.js` mit zentralem Basis-Args-Array (inkl. `--disable-custom-jumplist`), Merge-Funktion für skriptspezifische Args und einer Launch-Hilfe mit msedge-Fallback. Ein zentrales Launch-Modul existiert bislang **nicht** (Offene Frage 1 der Anforderung damit beantwortet: Neuanlage nötig).

### 6. Test-Infrastruktur für den Regressionsschutz

- **Node:** `node:test`-Infrastruktur mit acht `.test.mjs`-Dateien existiert; `workflow-security.test.mjs` ist ein direktes Vorbild für einen dateiscannenden Guard. Achtung: die Testliste im Root-npm-Script `test:release-version` ist explizit aufgezählt — ein neuer Test muss dort ergänzt werden. **CI-Einbindung der Node-Tests fehlt offenbar** (kein Treffer für `test.mjs`/`test:release-version` in `.github/workflows/*.yml`).
- **.NET:** `FinanceManager.Tests/Architecture/RazorRootAbsolutePathTests.cs` ist das Muster-Vorbild für einen Regex-basierten Scan-Guard (inkl. dokumentierter Residualbereiche) — geeignet für „kein `LaunchAsync` ohne zentrale Optionsfabrik" bzw. „kein `chromium.launch` außerhalb des zentralen Moduls".

### 7. Konfiguration und Kanal

`PlaywrightTestOptions.BrowserChannel` defaultet auf `"msedge"` (Env `PLAYWRIGHT_BROWSER_CHANNEL`) — der Großteil der Jumplist-Artefakte stammt vermutlich aus Edge-Channel-Läufen; Args werden bei Channel-Starts ebenfalls durchgereicht, der Schalter wirkt also auch dort. Zwei verschiedene Playwright-Versionen im Repo (screenshots 1.62.0, Root-devDependency 1.66.0) — irrelevant für den Schalter, als Drift notiert.

### 8. Nachweis-Infrastruktur (Akzeptanzkriterium 5)

Für den Vorher/Nachher-Vergleich von `%AppData%\Microsoft\Windows\Recent\CustomDestinations` existiert **keine** vorhandene Infrastruktur (Suchmuster `CustomDestinations` repoweit: nur requirement.md); der Nachweis ist manuell oder per kleinem Hilfsskript zu führen. Ein repräsentativer Chromium-Lauf (AK 4) kann über die bestehende `PlaywrightCollection` der E2E-Tests erfolgen.

## Negative Aussagen mit Beleg

| Aussage | Suchmuster | Suchraum |
|---|---|---|
| Kein `--disable-custom-jumplist` im Repo | `disable-custom-jumplist` (case-insensitiv implizit) | gesamtes Repository |
| Keine Browser-Starts außerhalb der 11 genannten Dateien | `chromium\.launch\|LaunchAsync\|BrowserTypeLaunchOptions\|LaunchPersistentContextAsync` | gesamtes Repository, alle Dateitypen |
| Keine alternativen Launcher | `puppeteer\|executablePath\|launchPersistentContext\|connectOverCDP` (case-insensitiv) | `scripts/` rekursiv |
| Keine Playwright-Nutzung in `scripts/stitch/` | `chromium\|playwright\|launch` | repoweiter Grep, keine Treffer in `scripts/stitch/*.mjs`/`*.py` |
| Keine Node-Test-Ausführung in CI | `test.mjs`, `test:release-version` | `.github/workflows/*.yml` |
| Keine CustomDestinations-Nachweisinfrastruktur | `CustomDestinations` | gesamtes Repository |
