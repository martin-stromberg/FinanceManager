# Tasks: CSP gegen Inline-Scripts härten mit dokumentierter, befristeter `style-src`-Restausnahme (Issue #653)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | UI-Nachweis | `scripts/screenshots/csp-visual-evidence.js` für reproduzierbare Login-/Home-Screenshots und `measurements.json` anlegen; nur Serverstart/Anmeldung aus `app-harness.js` nutzen und `installImportmap` niemals aufrufen | Offen | — |
| 2 | UI-Nachweis | Vor Produktcodeänderungen Baseline-Artefakte feature-relativ unter `verification/screenshots/baseline/` im Issue-653-Feature-Verzeichnis erzeugen und ablegen | Offen | — |
| 3 | Security-Infrastruktur | `CspNonce`-Hilfsklasse in `FinanceManager.Web/Services/CspNonce.cs` anlegen (Get-or-Create über `HttpContext.Items`, 128-Bit-Zufallsnonce, Base64) | Offen | — |
| 4 | Tests (Unit) | `CspNonceTests` anlegen: Stabilität im selben `HttpContext`, Rotation über Contexts, Base64-/Entropie-Format | Offen | — |
| 5 | Security-Infrastruktur | `SecurityHeadersPolicy` umstellen: `BuildContentSecurityPolicy(string nonce)` einführen, `Apply` um Nonce-Parameter erweitern, Konstante ersetzen, XML-Doku mit Decision-Record-Verweis | Offen | — |
| 6 | Security-Infrastruktur | Header-Middleware in `ProgramExtensions` anpassen: Nonce bereits beim Middleware-Eingang per `GetOrCreate` erzeugen und im `OnStarting`-Block denselben Wert an `Apply` übergeben; Hilfe-Ersetzung unverändert belassen | Offen | — |
| 7 | UI/Rendering | `App.razor`: `_cspNonce` aus kaskadiertem `HttpContext` befüllen und `<ImportMap nonce="@_cspNonce" />` setzen | Offen | — |
| 8 | Testinfrastruktur (Produkt) | `CspReexecutionProbeMiddleware` für `/__testing/csp-reexecution-throw` implementieren: erste Nonce erzeugen, unter probe-eigenem `HttpContext.Items`-Schlüssel merken, danach werfen und bei `/Error`-Reexecution die Original-Nonce per test-only Diagnoseheader bereitstellen | Offen | — |
| 9 | Testinfrastruktur (Produkt) | Probe-Middleware in `ProgramExtensions` ausschließlich bei `Testing:CspReexecutionProbeEnabled=true` nach `UseExceptionHandler` und vor der Security-Header-Middleware registrieren | Offen | — |
| 10 | Tests (Integration) | `SecurityHeadersTests.Responses_IncludeGlobalSecurityHeaders` auf noncebasierte finale CSP und genau einen CSP-Header umstellen | Offen | — |
| 11 | Tests (Integration) | Test `Responses_ScriptSrcHasNonceAndNoUnsafeInline` hinzufügen | Offen | — |
| 12 | Tests (Integration) | Test `Responses_StyleSrcRetainsDocumentedUnsafeInline` hinzufügen (bewusste befristete Ausnahme pinnen) | Offen | — |
| 13 | Tests (Integration) | Test `LoginHtml_HasExactlyOneCspHeader` hinzufügen | Offen | — |
| 14 | Tests (Integration) | Test `LoginHtml_ImportMapNonceMatchesResponseHeaderExactly` hinzufügen: genau eine Importmap, roher Nonce-String in Header und HTML zeichenidentisch | Offen | — |
| 15 | Tests (Integration) | Test `ConsecutiveResponses_HaveDistinctNonces` hinzufügen | Offen | — |
| 16 | Tests (Integration) | Test `HtmlResponses_KeepNoStoreNoCacheHeaders` hinzufügen (`Cache-Control` mit `no-store`/`no-cache`, `Pragma: no-cache`, Development- und Production-Hostkonfiguration) | Offen | — |
| 17 | Tests (Integration) | Production-`TestWebApplicationFactory` im Test mit `HostEnvironment="Production"`, `Testing:CspReexecutionProbeEnabled=true`, test-only `Jwt:Key`, `https_port=443` und Loopback-ReverseProxy-Konfiguration nach `E2ESwitchesProductionTests` aufsetzen | Offen | — |
| 18 | Tests (Integration) | Test `ErrorReexecution_ReusesOriginalNonceAndEmitsSingleCspHeader` schreiben: GET mit `X-Forwarded-Proto: https`, Status 500, `/Error`-HTML, Original-Nonce = Header-Nonce = HTML-Nonce, genau ein CSP-Header, `no-store` | Offen | — |
| 19 | Tests (Integration) | `HelpSecurityMiddlewareTests` um Assertionen ergänzen, dass die Hilfe-CSP noncefrei und ohne `'unsafe-inline'` bleibt | Offen | — |
| 20 | Tests (Guard) | `CspInlineArtifactGuardTests` anlegen: keine src-losen `<script>` ohne Importmap-Nonce-Mechanik, keine `<style>`-Elemente, keine lowercase-Inline-Eventhandler in produktivem Razor-Markup | Offen | — |
| 21 | Tests (Guard) | Baseline-Datei für serverseitige Inline-Style-Zahlen je Runtime-Datei anlegen (`style`-Attribute, RenderTree-Styles, `AddMarkupContent`-Styles) | Offen | — |
| 22 | Tests (Guard) | Test `RuntimeInlineStyleCount_DoesNotIncreaseAboveBaseline` implementieren (neue Dateien oder steigende Zahlen schlagen fehl, Reduktionen erlaubt) | Offen | — |
| 23 | Tests (E2E-Infrastruktur) | `PlaywrightBrowserEngine` Enum einführen und `PlaywrightWebAppFixture` um lazy Engine-zu-`IBrowser`-Verwaltung für Chromium/Firefox/WebKit erweitern | Offen | — |
| 24 | Tests (E2E-Infrastruktur) | `CreateSessionAsync` um optionalen Engine-Parameter rückwärtskompatibel erweitern und alle Browser im Fixture-Dispose schließen | Offen | — |
| 25 | Tests (E2E-Infrastruktur) | `PlaywrightBrowserSession` so erweitern, dass `Console`/`PageError` immer in-memory verfügbar sind; Artefaktschreiben bleibt opt-in | Offen | — |
| 26 | Tests (E2E-Infrastruktur) | `CspViolationAssert` mit engineübergreifender CSP-Verletzungserkennung, `AssertNoViolations` und `ConsumeExpectedInlineScriptViolation` anlegen | Offen | — |
| 27 | Tests (E2E-Infrastruktur) | `CspProductionWebAppFixture` inklusive serialisierter Collection anlegen (`ASPNETCORE_ENVIRONMENT=Production`, `DOTNET_ENVIRONMENT=Production`, ausreichend langem test-only `Jwt__Key`, `DetailedErrors=false`, `Testing__CspReexecutionProbeEnabled=true`, gemappt auf `Testing:CspReexecutionProbeEnabled`) | Offen | — |
| 28 | Tests (E2E-Infrastruktur) | Launchfähigkeit von Firefox/WebKit lokal und in CI verifizieren; nur bei tatsächlichem Fehlen den Playwright-Installationsbefehl präzisieren | Offen | — |
| 29 | Tests (E2E-Hilfen) | `CspTestDataSeeder` anlegen: eindeutige Benutzer/IBANs, Konto/Kontakt, Quick-Edit-Draft mit einer aktualisierten und zwei neu erzeugten persistenten Zeilen, ING-CSV und Attachment-Testdatei | Offen | — |
| 30 | Tests (E2E) | Chromium-Login-/Start-Test in `CspHardeningPlaywrightTests` schreiben: Importmap-Nonce im DOM per `element.nonce`, `import('./js/profile.js')`, UI-Login, Home sichtbar, keine CSP-Verletzung, Dokument-Response per `Page.Response`-Handler mit `no-store` | Offen | — |
| 31 | Tests (E2E) | Negative Script-Probe schreiben: nonce-loses DOM-`<script>` einfügen, erwartete Verletzung per `ConsumeExpectedInlineScriptViolation` bestätigen/entfernen, Marker `window.__cspNegativeProbeExecuted` bleibt `undefined`, danach `AssertNoViolations` | Offen | — |
| 32 | Tests (E2E) | Smoke-Flow Logout/Login und interne Navigation Home → Kontoliste → Kontodetail → Ribbon-Back ohne CSP-Verletzung implementieren | Offen | — |
| 33 | Tests (E2E) | Smoke-Flow Quick-Edit mit vorläufigem Entwurf mit drei persistenten Zeilen implementieren (`?quickEdit=true`, Fokus/Editieren einer `qe_booking_…`-Zelle) | Offen | — |
| 34 | Tests (E2E) | Smoke-Flow Attachment-Upload/Download implementieren (Kontakt, Ribbon `#Attachments`, Textdatei über `InputFile`, Download-Link) | Offen | — |
| 35 | Tests (E2E) | Smoke-Flow Setup/Import implementieren (Admin, `/card/setup`, Backup-Bereich über `button.setup-section-toggle` expandieren und `button#CreateBackup` ausführen; ING-CSV über Home-`#Import` hochladen und `.import-success` abwarten) | Offen | — |
| 36 | Tests (E2E) | Smoke-Flow Export-Download und Bericht/Chart implementieren (`#ExportCsv` Download, `/reports/budget`, `.budget-linechart .labels text` sichtbar) | Offen | — |
| 37 | Tests (E2E) | Browser-Matrixtest für Firefox und WebKit implementieren: Importmap-Nonce per `element.nonce`, `import('./js/profile.js')`, UI-Login, Circuit-Interaktivität, keine CSP-Verletzung | Offen | — |
| 38 | Tests (E2E) | `CspProductionReexecutionPlaywrightTests` implementieren: Production-Probe aufrufen, Status 500/Fehlerseite prüfen, Importmap ladefähig, keine unerwarteten CSP-Verletzungen, `no-store` | Offen | — |
| 39 | Maintenance-Werkzeuge | `installImportmap` aus `scripts/screenshots/lib/app-harness.js` entfernen (Implementierung, Export, veraltete Kommentare) | Offen | — |
| 40 | Maintenance-Werkzeuge | Import/Aufruf von `installImportmap` aus `scripts/screenshots/generate-inventory.js` entfernen | Offen | — |
| 41 | Maintenance-Werkzeuge | Import/Aufruf von `installImportmap` aus `scripts/screenshots/generate-screenshots.js` entfernen | Offen | — |
| 42 | Maintenance-Werkzeuge | Import/Aufruf von `installImportmap` aus `scripts/screenshots/probe-circuit-auth.js` entfernen | Offen | — |
| 43 | Maintenance-Werkzeuge | Import/Aufruf von `installImportmap` aus `scripts/screenshots/fm-verify-iter5.js` entfernen; die zwei CSSOM-Resize-Schreibzugriffe bewusst unverändert lassen | Offen | — |
| 44 | Maintenance-Werkzeuge | Inline-Importmap-Response-Umschreibung aus `scripts/screenshots/mcp-granular-shots.js` entfernen | Offen | — |
| 45 | Maintenance-Werkzeuge | Repräsentativen Lauf eines bereinigten Screenshot-/Evidenzwerkzeugs ausführen und Ergebnis dokumentieren | Offen | — |
| 46 | UI-Nachweis | Finale Screenshots und `measurements.json` feature-relativ unter `verification/screenshots/final/` im Issue-653-Feature-Verzeichnis erzeugen | Offen | — |
| 47 | UI-Nachweis | Baseline/Final nach den geplanten Kriterien vergleichen (BoundingBoxes ±1 px, keine fehlenden Assets/Styles, keine CSP-Verletzungen) und Vergleichsprotokoll ablegen | Offen | — |
| 48 | Dokumentation | `Docs/maintenance/security-csp-inline-decision.md` anlegen (finale Direktiven, Nonce-Lebenszyklus, Reexecution-/Cache-Randbedingungen, `style-src`-Restrisiko, Angriffsszenario, Mitigationen, Verantwortlichkeit, konkretes halbjährliches Neubewertungsdatum, Backlog, Browser-Nachweis) | Offen | — |
| 49 | Dokumentation | `Docs/help/systemverwaltung-und-setup/business-rules.md` um verbindliche Betriebsregel zur CSP ergänzen und auf den Decision Record verlinken | Offen | — |
| 50 | Dokumentation/Prozess | Folge-Issue für vollständige `style-src`-Härtung anlegen (LoadingBar-Paketfix/-ersatz, 825 Inline-Styles clusterweise, dynamische Style-Mechanismen, Entfernen der Ausnahme) und im Decision Record referenzieren | Offen | — |
