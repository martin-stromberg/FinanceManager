# Bestandsaufnahme: Suche in der Hilfe funktioniert nicht (Issue #627)

Analyse der bestehenden Implementierung bezogen auf `requirement.md` (Issue #627, beobachtet in 1.34.0-rc.8). Nur gelesen, keine Codeänderungen.

## Zusammenfassung

- Die Hilfe (`/help`, `/help/view/{path}`) wird statisch serverseitig gerendert (kein Blazor-Circuit, kein `blazor.web.js`). `App.razor` bindet `help/js/help-search.js` nur ein, wenn die Route beim Rendern als Hilfe-Oberfläche erkannt wird (`_isHelpSurface`).
- **Primäre Fehlerursache (bestätigt durch Faktenlage):** Der Rail-Link `NavLink href="help"` in `MainLayout.razor` wird von Blazors **Enhanced Navigation** abgefangen (Fetch + DOM-Patch statt Vollladung). Die dadurch ins DOM eingefügten `<script>`-Tags werden vom Browser nicht ausgeführt — `help-search.js` startet nie, keine Event-Listener, kein `fetch` → exakt das gemeldete Bild (kein Konsolen-Fehler, kein Netzwerk-Eintrag). Direktaufruf/F5 lädt die Seite vollständig → Skript läuft.
- **Sekundärer Befund (latent):** Die vom Skript getoggelte Klasse `d-none` ist **in keinem Stylesheet des Projekts definiert** (kein Bootstrap im Projekt). Sichtbarkeits-Umschaltung von `#searchResults`/`#featureList` ist funktionslos; ebenso sind `.alert`/`.alert-warning`, `.input-group`, `.spinner-border` ungestylte Bootstrap-Reste.
- **Fehlende Soll-Elemente:** Kein Ladeindikator neben `#searchBtn` während des initialen Index-Ladens; die Fehlermeldung bei Index-Fehlschlag existiert (`showError`), ist aber inline-hardcodiert (keine resx).
- Suche selbst (Trefferliste, 2-Zeichen-Schwelle, 200-ms-Debounce, „nicht gefunden"-Hinweis, Live-Suche) ist in `help-search.js` vollständig implementiert — keine Neuimplementierung nötig.
- Suchindex wird beim Build vom Tool `FinanceManager.HelpSearchIndexGenerator` erzeugt (`{de,en}/search-index.json` + Manifest `help-assets.sha256` ins **Ausgabe**-`wwwroot`, gitignored) und zur Laufzeit über `HelpController.GetSearchIndex` + `HelpAssetIntegrityValidator`/Middleware abgesichert.
- Kein Test deckt die Suche selbst ab (weder Unit/bUnit/Integration noch Playwright-E2E). `HelpSecurityMiddlewareTests` pinnt u. a. „kein blazor.web.js / keine Inline-Skripte" auf Hilfe-Routen — jeder Fix muss externe Skripte bleiben.

Detaildokumente:

- [inventory/help-rendering.md](inventory/help-rendering.md) — statisches Rendering, `App.razor`/`_isHelpSurface`, Enhanced-Navigation-Analyse, CSP/Integritäts-Middleware
- [inventory/help-search-frontend.md](inventory/help-search-frontend.md) — `help-search.js`, Markup, CSS-Lücken, Texte/resx
- [inventory/search-index-pipeline.md](inventory/search-index-pipeline.md) — Generator-Tool, MSBuild-Targets, Manifest, `HelpController.GetSearchIndex`, Sprachen
- [inventory/tests.md](inventory/tests.md) — vorhandene Tests, E2E-Infrastruktur, Lücken und sinnvolle Prüfpunkte
- [inventory/project-rules.md](inventory/project-rules.md) — relevante Projektregeln (relative Pfade, resx, Render-Mode-Ausnahme, CSP)

## Kernbefund im Detail

### Ablauf beim Fehler (authentifizierter Nutzer, Rail-Klick auf „Hilfe")

1. Nutzer ist auf einer interaktiven Seite (Circuit läuft, `blazor.web.js` geladen).
2. Klick auf `<NavLink href="help">` (`MainLayout.razor:91`) → `blazor.web.js` fängt den internen Link ab und führt Enhanced Navigation aus (Fetch `/help` + DOM-Synchronisation), kein Vollladevorgang.
3. Server rendert die Hilfe-Variante von `App.razor` mit `<script src="help/js/help-search.js">` (`App.razor:90-93`); das Script-Element wird in den bestehenden DOM eingefügt — **nicht ausgeführt** (bekanntes Enhanced-Navigation-Verhalten; MS-Empfehlung: `data-enhance-nav="false"` oder `enhancedload`-Listener).
4. Keine `HelpPageManager`-Instanz → keine Listener auf `#helpSearch`/`#searchBtn` → Eingabetaste/Button/Live-Eingabe ohne jede Reaktion; kein `fetch` zum Suchindex → kein Netzwerk-Eintrag.

Gegenprobe aus der Anforderung bestätigend: Direktaufruf (`/help` per URL/F5) = Vollladung → Skript wird regulär ausgeführt. Gäste sehen ohnehin keine `.nav-links` (Guest-Chrome, `MainLayout.razor:111-116`) — sie erreichen `/help` praktisch nur per Vollladung und dürften den Fehler nicht sehen; der Melder war vermutlich angemeldet.

### Bewertung der übrigen Hypothesen

- **Integritäts-Blockade von `help-search.js`:** theoretisch möglich (Middleware `ProgramExtensions.cs:761-783`), aber würde einen 404-Request im Netzwerk-Tab zeigen — passt nicht zur Diagnose. Manifest/Hashes werden beim Build konsistent erzeugt (`GenerateHelpSearchIndexes`, `FinanceManager.Web.csproj:116-122`).
- **Index-Problem:** `fetch`-Fehlschlag würde „Die Hilfesuche ist aktuell nicht verfügbar." anzeigen (`help-search.js:23-26`) — erscheint nicht → kein reines Index-Problem. Achtung: die Meldung ist `.alert alert-warning` — ungestylt, aber sichtbar.

## Wichtige Dateien (Schnellreferenz)

| Bereich | Datei | Schlüsselstellen |
|---|---|---|
| Shell/Script-Einbindung | `FinanceManager.Web/Components/App.razor` | `_isHelpSurface` Z. 108-115; Script-Tag Z. 90-93; `data-culture` Z. 2; `<base>` Z. 7 |
| Hilfe-Übersicht | `FinanceManager.Web/Components/Pages/HelpHub.razor` | `@page "/help"`; Such-Panel Z. 29-44; `#searchResults`/`#featureList` Z. 55-80 |
| Hilfe-Detail | `FinanceManager.Web/Components/Pages/HelpPageView.razor` | `@page "/help/view/{*HelpPath}"`; `spinner-border` Z. 21 |
| Layout/Navigation | `FinanceManager.Web/Components/Layout/{MainLayout,HelpLayout}.razor` | Rail-Link `NavLink href="help"` Z. 91; `guest-help` |
| Suchskript | `FinanceManager.Web/wwwroot/help/js/help-search.js` | `HelpPageManager`; Fetch Z. 30; `d-none`-Toggles Z. 72-84 |
| Styles | `FinanceManager.Web/wwwroot/help/css/help-page.css` | nur `help-*`-Klassen; **kein** `.d-none`/`.alert`/`.spinner` |
| API | `FinanceManager.Web/Controllers/HelpController.cs` | `GetSearchIndex` Z. 154-193 |
| Integrität | `FinanceManager.Web/Services/Help/HelpAssetIntegrityValidator.cs`, `HelpSecurityPolicy.cs`; `ProgramExtensions.cs:740-783` | Manifest-Prüfung, CSP, 404-Blockade |
| Index-Generierung | `tools/FinanceManager.HelpSearchIndexGenerator/`; `FinanceManager.Web.csproj:96-133`; `HelpLanguages.props` | `de,en`, Default `de` |
| Tests | `FinanceManager.Tests/{Controllers,Web/Help,Components}`; `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs`; `FinanceManager.Tests.E2E/Tests/Help/` | Suchpfad ungetestet |
