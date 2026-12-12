# E2E-/Browsermatrix- und Screenshot-Infrastruktur

## 1. Playwright-E2E-Infrastruktur (aus #653 vorhanden)

Projekt: `FinanceManager.Tests.E2E` — Microsoft.Playwright-basiert, eigene Testkollektion.

Zentrale Bausteine:

- `Infrastructure/PlaywrightBrowserEngine.cs` — Enum mit `Chromium`, `Firefox`, `WebKit`.
- `Infrastructure/PlaywrightWebAppFixture.cs` — startet die App in-memory (SQLite), erstellt Browser-Sessions je Engine. Chromium läuft standardmäßig über den installierten **Edge-Kanal** (`msedge`), konfigurierbar über die Umgebungsvariable `PLAYWRIGHT_BROWSER_CHANNEL` (`PlaywrightTestOptions.cs:16`). Firefox/WebKit laufen über die Playwright-gebündelten Builds.
- `Infrastructure/PlaywrightTestOptions.cs` — Optionen (Channel, Headless u. a.).
- `Helpers/CspViolationAssert.cs` — Assertionen zu CSP-Verletzungen; prüft Browserkonsolen-Muster engineübergreifend (Chromium-/Firefox-/WebKit-Wortlaute) und Nonce-Matching zwischen Header und Importmap.
- `Helpers/DocumentResponseCapture.cs` — erfasst Dokumentantworten für Header-Assertions.

## 2. CSP-E2E-Tests

- `Tests/Csp/CspHardeningPlaywrightTests.cs` — Theory über alle drei Engines. Repräsentativer Smoke-Flow: Login, Home mit `.kpi-grid`, `/list/accounts`, Account-Detail/Anlage, Report-Dashboard-Interaktionen. Pro Engine: Header-/Nonce-Prüfung des Initialdokuments, `no-store/no-cache`-Prüfung, Konsolen-CSP-Verletzungsassertionen.
- `Tests/Csp/CspProductionReexecutionPlaywrightTests.cs` — Wiederholungsläufe produktionsnaher Szenarien.

Bedeutung für #672: Die Browsermatrix kann nach der `unsafe-inline`-Entfernung direkt als Regressionstest dienen — sie schlägt fehl, sobald ein Browser einen Inline-Style blockiert und meldet. Sie deckt aber nur den Smoke-Flow ab; die großen Inline-Style-Cluster (Report-Dashboard teilweise, MCP-Panels nicht) sind nicht vollständig repräsentiert.

## 3. Screenshot-/visuelle Infrastruktur

Unter `scripts/screenshots/` (Node.js, Playwright):

- `csp-visual-evidence.js` — erzeugt Baseline-/Final-Screenshots und `measurements.json` mit Bounding-Box-Messungen für visuellen Vorher/Nachher-Vergleich. Erfasst aktuell nur **Login und Home** — nicht repräsentativ für die Inline-Style-Hauptcluster (Reports, MCP-Panels, Listen).
- `fm-verify-iter5.js` — Diagnose-/Verifikationsskript mit DOM-Messungen; enthält `.style.maxWidth`-Zugriffe (Testcode, nicht produktiv).
- `generate-screenshots.js`, `inventory-routes.json` — generische Screenshot-Generierung über eine Routeninventur; potenziell erweiterbar für breitere visuelle Abdeckung.
- `mcp-granular-shots.js` — MCP-spezifische Screenshots.

## 4. CI-Einbindung

- `.github/workflows/pr-staging-ci.yml` — CI für PRs gegen staging. Build + Tests; E2E-Läufe sind `continue-on-error` konfiguriert (nicht blocking).
- Node-Version für die CI-Skripte: Node 26.

## 5. Lücken für #672

1. Keine E2E-Abdeckung der MCP-Panels (306 Rohpunkte — größte Gruppe).
2. Screenshot-Beweis nur Login/Home.
3. Kein automatisierter Test, der die gerenderte LoadingBar auf blockierte Styles prüft (LoadingBarPlaywrightTests prüfen Verhalten, aber nicht CSP-Konformität nach Policy-Wechsel).
4. Die Konsolen-Verletzungsmuster in `CspViolationAssert` müssen ggf. um style-spezifische Browsermeldungen erweitert werden — prüfen, ob die vorhandenen Muster `style`-Violations bereits abdecken.
