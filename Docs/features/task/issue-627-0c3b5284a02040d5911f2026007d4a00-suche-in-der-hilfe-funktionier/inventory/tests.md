# Detail: Tests, E2E-Infrastruktur und Prüfpunkte

## Bestehende Hilfe-Tests

### Unit (`FinanceManager.Tests`)

- `Controllers/HelpControllerSecurityTests.cs` — Controller mit Temp-Content/WebRoot pro Test: Sanitizing, Integritäts-Gate, `GetSearchIndex`-Robustheit (verwirft unsafe Einträge). 304 Z.; prüft **keine** Script-Einbindung.
- `Web/Help/HelpAssetIntegrityValidatorTests.cs` — Validator (fail closed ohne Manifest, nicht gelistet, Hash-Mismatch) + Build-Vertrag (csproj-Targets `GenerateHelpSearchIndexes`/`GenerateHelpAssetManifest`/`IncludeGeneratedHelpAssetsInPublish` per XML-Parsing) + `HelpSearchIndexGeneratorRunner`-Exit-Codes.
- `Web/Help/HelpContentCatalogTests.cs`, `HelpContentRendererTests.cs` — Katalog/Sanitizer.
- `Web/RazorRootAbsolutePathTests.cs` — Guard gegen root-absolute `href`/`src`/`fetch`/`NavigateTo`/`location`/CSS-`url()` in `.razor`, `.cs`, `wwwroot/*.js|*.css` — **relevant für jeden Markup/JS-Fix**.
- `Components/MainLayoutTests.cs` (bUnit, `BunitContext`, `JSInterop.Mode = Loose`) — Rail vorhanden inkl. `a[href='help']`, `active`-Markierung auf Hilfe-Route, Guest-Chrome/`guest-help`. Fake `ICurrentUserService`/`IInstalledReleaseMetadataProvider`; kann für `data-enhance-nav`-Markup-Assertions wiederverwendet werden.

### Integration (`FinanceManager.Tests.Integration`)

- `HelpSecurityMiddlewareTests.cs` (`IClassFixture<TestWebApplicationFactory>`, HttpClient gegen In-Memory-Host):
  - CSP auf allen Hilfe-Routen (`/help`, `/help/view/…`, `/help/js/help-search.js`, `/api/help/search-index/de.json`, `/api/help/markdown/…`, `/api/help/de/f001.html`).
  - `HelpUi_RendersWithoutInlineScriptsUnderRestrictiveCsp` — HTML enthält kein `blazor.web.js`, keine Importmap, keine Inline-`<script>` (pinnt die statische-Oberflächen-Regel; ein Fix darf **keine** Inline-Skripte einführen).
  - `HelpUi_RendersAppShell`, `HelpUi_LogoutForm_PostsToRelativeAuthEndpoint`, `AuthLogout_FormPost_RedirectsToLogin`, `HelpView_RendersCatalogDocumentLinksAsInternalRoutes`.
  - Integritäts-Blockade: unbekannte Extension, fehlendes Manifest, manipulierte Assets (`css`, `js`, `de/en/search-index.json`) → 404; fehlender Index → 404.
  - `GetWebHelpPath` via `factory.HelpWebRootPath` — isolierte Kopie des gebauten wwwroot.
  - **Neuer sinnvoller Prüfpunkt:** Assert, dass das gerenderte `/help`-HTML `<script src="help/js/help-search.js">` enthält (heute ungetestet) bzw. das Attribut/Mechanismus, der den Enhanced-Nav-Ausfall behebt (z. B. `data-enhance-nav="false"` im Rail-Markup — testbar sowohl hier (HTML) als auch bUnit (`MainLayoutTests`)).
- `TestWebApplicationFactory.cs` — kopiert gebautes `FinanceManager.Web/bin/{Debug|Release}/net10.0/wwwroot` in isoliertes Temp-Webroot (`GetBuiltWebRoot`, akzeptiert auch `bin/FromFinanceManager*Tests`-Output-Namen); benötigt vorausgehenden Build mit `GenerateHelpSearchIndexes` (sonst fehlen Index + Manifest). In-Memory-SQLite, Bootstrap-Admin, Hosted Services aus.

### E2E (`FinanceManager.Tests.E2E`, Playwright)

- `Tests/Help/HelpPagePlaywrightTests.cs` — 5 Facts: Topic-Liste (13 Karten), Detail-Navigation, App-Shell angemeldet (Rail-Klick zurück), Logout-Form, Guest-Chrome. **Kein Suchtest** — der Regressionspfad (Rail → `/help` → Suche) ist ungedeckt.
- `Infrastructure/PlaywrightWebAppFixture.cs` — startet gebaute `FinanceManager.Web.dll` (Kestrel, freie Ports, Temp-SQLite, Update-Quelle), Chromium-Sessions via `CreateSessionAsync` (Locale u. a.), `TestUserSeeder` + `AuthGateway` für Logins, `CaptureAsync`-Screenshots (`acceptance-shots/`).
- **Naheliegender neuer E2E-Test (Akzeptanzkriterium „unabhängig vom Weg"):** Login → auf interaktiver Seite bleiben → Rail-Klick `a[href='help']` → `#helpSearch` füllen (`FillAsync`/`PressAsync`) → auf `#searchResults .help-topic-card` warten → Trefferklick → `/help/view/…`. Zusätzlich: Button-Klick, Enter, Live-Debounce, <2-Zeichen-Rückfall auf `#featureList`, „nicht gefunden"-Hinweis, ggf. de/en. Direktaufruf-Pfad ist durch vorhandene Tests implizit abgedeckt — der Rail-Klick macht den Unterschied (Enhanced Nav).
- CI: `pr-staging-ci.yml` baut alle Testprojekte (damit läuft `GenerateHelpSearchIndexes` für die Web-Ausgabe); Unit + Integration blockierend, E2E `continue-on-error` (Zeile ~168-181).

## Prüfpunkte für die Umsetzung (aus den Fakten)

1. `dotnet build FinanceManager.Web` erzeugt `bin/Debug/net10.0/wwwroot/help/{de,en}/search-index.json` + `help-assets.sha256` — Voraussetzung für Integration-/E2E-Läufe lokal.
2. HTTP-Ebene: `GET /help` enthält `<script src="help/js/help-search.js"`; `GET /help/js/help-search.js` = 200; `GET /api/help/search-index/de.json` = 200 — unterscheidet „nicht eingebunden" vs. „geblockt".
3. Browser-Ebene: Rail-Klick-Pfad muss die Suche funktionsfähig machen (Enhanced Nav = der zu schließende Testfall).
4. Guard-Test `RazorRootAbsolutePathTests` — neue Pfade/`<script>`/Fetch-Ziele relativ halten.
5. CSP-Tests — keine Inline-Skripte/Inline-Styles einführen (`script-src 'self'`, kein `unsafe-inline`; auch `style=""`-Attribute verboten).
6. `MainLayoutTests` (bUnit) — Attribut-Assertion am `a[href='help']` möglich.
7. Baseline-Testlauf: `dotnet test FinanceManager.Tests --no-build` / `FinanceManager.Tests.Integration --no-build`; E2E nach Web-Build (`FinanceManager.Tests.E2E --no-build`).
