# Testinfrastruktur: StatementDrafts, ValidationResultPanel, PathBase/Reverse-Proxy

## 1. Unit-Tests (`FinanceManager.Tests`)

### StatementDrafts (`FinanceManager.Tests/Statements/`)

- `StatementDraftServiceTests.cs` (1002 Zeilen), `StatementDraftBookingTests.cs` (1775 Zeilen) plus zahlreiche Fach-Suiten (Classification, Linking, Split, Parser je Format). DbContext-Ansatz: InMemory/SQLite pro Test frisch (copilot-instructions §3.1).
- **Lücke:** Kein Test assertiert die Erzeugung von `PRELIMINARY_POSTINGS_WILL_BE_REVERSED` oder das Pfad-Segment — repoweite Suche in allen Testprojekten ohne Treffer. Die Bedingungslogik (nicht-vorläufiger Draft + vorläufige Buchung vorhanden) ist damit ungetestet.
- Hilfreich vorhanden: Buchungstests, die vorläufige Drafts buchen und Stornierung prüfen (`StatementDraftBookingTests`).

### ValidationResultPanel (`FinanceManager.Tests/Components/ValidationResultPanelTests.cs`, 96 Zeilen)

- bUnit (`BunitContext`), `PagesStringLocalizer` als Singleton, `NavigationManager` aus bUnit-DI.
- `GeneralMessage_WithRelatedRecord_RendersCardLink` (Zeile 24): pinnt den **generischen** Pfad — href exakt `card/savings-plans/{id}?back={escaped}` (relativ!) und Klasse `validation-result-related-link`; assertiert außerdem Abwesenheit von Inline-Styles (CSP-Guard).
- `EntrySpecificMessage_WithRelatedRecord_DoesNotRenderCardLink` (Zeile 66): Entry-spezifische Nachrichten rendern keinen Link.
- **Lücke:** Der Pipe-Pfad-Zweig (`PRELIMINARY_POSTINGS_WILL_BE_REVERSED`, `BuildRelatedRecordUrl` Weg A) hat **keinen** Test. Ein bUnit-Test könnte das gerenderte `href`-Attribut direkt assertieren (Muster liegt mit Zeile 56–57 vor).
- Weitere bUnit-Praxis im selben Ordner: `CardPageBackNavigationTests.cs` (back-Parameter!), `MainLayoutTests.cs`, `ListPageTests.cs` u. v. m.

### PathBase/Guard (`FinanceManager.Tests/Web/` u. a.)

- `RazorRootAbsolutePathTests.cs` — statischer Literal-Guard, siehe `querschnitt.md` Abschnitt 3.
- `AuthReturnUrlTests.cs`, `NavigationManagerExtensionsTests.cs`, `AuthenticationRedirectMiddlewareTests.cs`, `InternalApiBaseAddressResolverTests.cs`.

## 2. Integrations-Tests (`FinanceManager.Tests.Integration`)

- `TestWebApplicationFactory.cs` als Basis; MCP-Suite über `McpIntegrationTestBase.cs` (u. a. `McpStatementDraftContactAmbiguityTests.cs`).
- `FinanceManager.Tests.Integration/ApiClient/` bzw. Schwesterprojekt `FinanceManager.Tests.Integration.ApiClient`: umfangreiche `ApiClient*Tests` (u. a. `ApiClientPostingsReversalTests.cs` — fachlich nah an der Stornierungsthematik). Kein spezifischer Validate-Endpoint-Test für den Hinweis gefunden.
- Eine Integrationstest-Assertion auf das DTO-Feld `Message` wäre hier anschlussfähig.

## 3. E2E-Tests (`FinanceManager.Tests.E2E`, Playwright)

### Direkt relevant

- `Tests/StatementDrafts/PreliminaryStatementDraftE2ETests.cs` (263 Zeilen): genau das Reproduktionsszenario der Anforderung —
  - Seed-Hilfen: `TestUserSeeder` (User anlegen), `AccountsApiSeedHelper` (`CreateAccountAsync`), `BrowserApiHelper.PostJsonAsync` (Kontakt, **preliminary Draft** über `/api/statement-drafts/preliminary`, Batch-Update der Entries, `…/book?forceWarnings=false`), `BrowserApiHelper.GetJsonAsync` (Postings).
  - Test 1 bucht einen vorläufigen Entwurf und prüft `IsPreliminary`-Postings inkl. UI-Anzeige in `list/postings/account/{id}`.
  - Test 2 (ab Zeile ~100) bucht anschließend einen reellen Entwurf und prüft die Stornierung — deckt den Fachprozess ab, **nicht** den Hinweislink.
  - **Achtung:** Diese Tests laufen gegen `PlaywrightWebAppFixture` (Root-Hosting) und navigieren z. T. mit `page.GotoAsync($"/list/postings/account/…")` root-absolut (Zeile ~95) — im Playwright-Kontext funktioniert das, weil Goto keine `<base href>`-Auflösung nutzt; es ist kein Link-Klick.
- `Tests/Navigation/PathBaseSmokePlaywrightTests.cs` (213 Zeilen): das etablierte Assertion-Muster für diese Fehlerklasse:
  - `base`-Element prüfen: `Assert.Equal("/finance/", await page.Locator("base").GetAttributeAsync("href"))` (Zeile 44).
  - Pro Link: Attribut muss relativ sein (`DoesNotStartWith(href, "/")`) **und** browserseitige Auflösung muss im Präfix liegen (`link.EvaluateAsync<string>("a => a.href")` StartsWith `PrefixedRoot`) — Zeilen 56–57. Dieses Zwei-Schritt-Muster ist direkt auf den Hinweislink übertragbar.
  - Request-Escape-Beobachtung über `page.Request`-Event (Zeilen 76–118).
  - `BlazorNegotiate_UnderPathBase_ReturnsNegotiatePayload` (Zeile 130): Circuit-Gesundheit unter Präfix.
- Fixtures/Helfer: `PathBaseWebAppFixture` (`/finance`), `PathBaseCollection` (seriell), `ReverseProxyWebAppFixture`/`ReverseProxyForwarder` (echter Proxy), `AuthGateway` (Login per UI/API), `TestUserSeeder`, `AccountsApiSeedHelper`, `BrowserApiHelper`, `TestAssert.WithContext` (kontextreiche Assertion-Fehlermeldungen).

### Lücke im E2E-Bestand

Kein E2E-Test rendert das `ValidationResultPanel` unter PathBase. Ein denkbarer Testpfad: `PathBaseWebAppFixture` + Seeding wie `PreliminaryStatementDraftE2ETests` + Validate-Aufruf auf dem reellen Entwurf + Assertion auf `a.validation-result-related-link` (relatives href + Auflösung im Präfix). Alle Bausteine existieren.

## 4. Screenshots

- **Ja, E2E-Screenshots sind etabliert und produktiv in Nutzung:**
  - `PlaywrightBrowserSession` captured bei Dispose automatisch Screenshot + HTML + Browserfehler als Artefakte (`artifactPrefix`-gesteuert).
  - `page.ScreenshotAsync(new() { Path = …, FullPage = true })` in vielen Tests mit lokalem Helfer-Muster (`BudgetAnalysisNavigationPlaywrightTests.cs:229`, `AccountCardUxPlaywrightTests.cs:592`, `HelpPagePlaywrightTests.cs:211` u. a.).
  - `LoginHandoffDashboardEvidence.CaptureDashboardScreenshotAsync(page, name)` — vorgefertigter Evidenz-Helfer für Abnahme-Screenshots.
  - `PlaywrightTestOptions`/`PlaywrightWebAppFixture` (Zeile 256: `Screenshots = true`) steuern Trace-/Video-Artefakte.
  - Zusätzlich existiert `Docs/screenshot-generation.md` mit node-basiertem Skript (`scripts/screenshots/generate-screenshots.js`) für README/Abnahme-Screenshots gegen eine Release-Publikation.

## 5. Konventionen für neue Tests (aus copilot-instructions §3)

- xUnit, AAA mit Leerzeilen, Naming `<Method>_Should<Erwartung>_When<Umstand>`, XML-Doku pro Testmethode, fest codierte Mock-Daten statt programmgenerierter, keine `Thread.Sleep`/`async void`/`try-catch`/`Console.WriteLine` in Tests, InMemory-DB frisch pro Test.
