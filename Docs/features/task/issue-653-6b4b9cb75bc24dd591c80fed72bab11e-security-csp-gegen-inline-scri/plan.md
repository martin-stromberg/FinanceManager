# Umsetzungsplan: CSP gegen Inline-Scripts härten mit dokumentierter, befristeter `style-src`-Restausnahme (Issue #653)

## Übersicht

Die globale Content Security Policy der normalen interaktiven Blazor-Surface wird für Scripts vollständig gehärtet: `script-src` verliert `'unsafe-inline'`; die einzige verbleibende anwendungsrelevante Inline-Script-Quelle, die von `<ImportMap />` erzeugte Inline-Importmap, wird über eine kryptografische, responsebezogene Nonce freigegeben. Für `style-src` bleibt `'unsafe-inline'` als zeitlich befristete, ausdrücklich dokumentierte Restausnahme bestehen: Das externe LoadingBar-Paket rendert derzeit zwingend ein `<style>`-Element plus `style`-Attribut ohne CSP-Erweiterungspunkt, und zusätzlich liegen 825 serverseitige `style`-Migrationsfälle in 65 Razor-Dateien vor; eine vollständige Style-Härtung ist damit technisch möglich, aber im Rahmen dieses Issues nicht seriös und regressionsfrei lieferbar. Betroffen sind `SecurityHeadersPolicy`, die Security-Header-Middleware, `App.razor`, test-only Fehlerprobe-Infrastruktur, Integrations-/Guard-/E2E-Tests, Browser-Matrix, Screenshot-/Verifikationswerkzeuge und die Security-/Betriebsdokumentation.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine HTTP-Response einer Nicht-Hilfe-Route, die die globale CSP aus `SecurityHeadersPolicy` erhält — sicherheitswirksam insbesondere HTML der interaktiven Blazor-Surface inkl. `<ImportMap />`, Prerendering, interactivem Server-Circuit, `/Error`-Exception-Reexecution, externen Script-/Stylesheet-Referenzen sowie Dokument-Responses im Browser. |
| Auslösende Ereignisse | Jeder Browser-Request auf eine Nicht-Hilfe-Route; insbesondere initialer Seitenaufruf, Login/Logout, Blazor-Start/Hydration, enhanced Navigation, Modulimporte, Quick-Edit-/Ribbon-/Upload-/Download-Interaktionen sowie eine echte Exception mit erneuter Pipeline-Ausführung über `UseExceptionHandler("/Error", createScopeForErrors: true)`. |
| Erwartete Wirkung | Die finale globale Policy enthält `script-src 'self' 'nonce-<zufällig-pro-response>'` ohne `'unsafe-inline'` im Script-Teil und weiterhin `style-src 'self' 'unsafe-inline'` als dokumentierte Restausnahme. Header und gerendertes `<script type="importmap" nonce="…">` stimmen exakt überein; es gibt genau einen CSP-Header; noncehaltige HTML-Responses bleiben uncachebar (`no-store`). Die geforderten Kernfunktionen laufen in Chromium/Edge ohne unerwartete CSP-Verletzungen; Login/Start/Modulimport werden zusätzlich in Firefox und WebKit nachgewiesen. |
| Umgang mit fehlenden Objekten | **Nonce:** wird beim ersten Zugriff pro Request kryptografisch zufällig erzeugt, in `HttpContext.Items` abgelegt und in demselben Request — auch bei `/Error`-Reexecution — wiederverwendet; niemals responseübergreifend oder statisch. **Fehlende Browser:** Firefox/WebKit werden über die bereits vorhandene Playwright-Installation bzw. denselben Installationsmechanismus bereitgestellt. **Visual-Baseline:** existiert noch nicht und wird vor Produktcodeänderungen unter `verification/screenshots/baseline/` erzeugt. **Security-Decision-Record:** existiert noch nicht und wird unter `Docs/maintenance/` neu erzeugt. **Persistente fachliche Objekte:** nicht betroffen. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Die vollständige Migration der 825 serverseitigen `style`-Attribute und die inlinefreie Umstellung bzw. der Ersatz der LoadingBar sind nicht Teil dieses Issues; `style-src 'unsafe-inline'` bleibt befristet bestehen. | Dies ist keine Behauptung grundsätzlicher Unmöglichkeit: Die Bestandsaufnahme zeigt ausdrücklich machbare Migrationswege. Die aktuelle Unvermeidbarkeit im Issue-Rahmen ist jedoch technisch belegt: Selbst nach vollständiger Eigenmigration bliebe das externe `msTools.Web.Blazor`-LoadingBar-Paket mit nicht nonce-fähigem `<style>`-Element und nicht hash-/nonce-fähigem `style`-Attribut ein harter Blocker. Zusätzlich verteilen sich 748 statische und 77 dynamische/gemischte serverseitige Fälle auf 65 Dateien; dynamische Diagramm-, KPI-, Tabellen- und Panel-Geometrien erfordern komponentenweise Umgestaltung und Browser-Verifikation statt mechanischer Ersetzung. Eine Teilhärtung mit `style-src 'self'` ohne vollständige Migration würde breite sichtbare Layoutregressionen erzeugen; `'unsafe-hashes'` wäre für dynamische Attribute nur Scheinhärtung. Issue #653 erlaubt ausdrücklich den Abschluss mit technisch geprüfter, dokumentierter Restausnahme; das Restrisiko wird mit Angriffsszenario, Mitigationen, Verantwortlichkeit, konkretem Neubewertungsdatum und Folge-Issue dokumentiert. | bestätigt |
| 2 | Keine allgemeine UI-Neuarchitektur, kein Umbau der Hilfe-Surface, keine Lockerung anderer Security-Header und keine Änderung am bewussten Fehlen von `upgrade-insecure-requests`. | Diese Nicht-Ziele benennt die Issue-Beschreibung ausdrücklich selbst. | bestätigt |

Die Bestätigung der Ausschlüsse folgt unmittelbar aus der Issue-Alternative „vollständige Entfernung oder dokumentiertes Restrisiko“ sowie den explizit genannten Nicht-Zielen in der Issue-Beschreibung (verbindliche Klarstellung im Planungsauftrag, 2026-12-06).

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Importmap-Absicherung | **Responsebezogene Nonce** statt CSP-Hash | Ein Hash ist an exakte Bytes/Whitespace und Static-Asset-Fingerprints gekoppelt und bricht bei Framework-/Asset-Updates. Die Nonce ist inhaltsunabhängig und das modernere CSP-Muster. Die Dekompilierung von ASP.NET Core 10 belegt, dass `ImportMap.AdditionalAttributes` zusätzliche Attribute in das Script-Element durchreicht; der HTML-/Browser-Test macht das zum verbindlichen Nachweis. |
| Nonce-Speicherung | **Get-or-Create über `HttpContext.Items`** in einer statischen `CspNonce`-Hilfsklasse | Middleware und `App.razor` haben bereits denselben `HttpContext`; die Security-Header-Middleware erzeugt den Wert beim Eingang einmalig und alle späteren Zugriffe lesen ihn nur noch. `HttpContext.Items` bleibt über die `/Error`-Exception-Reexecution im selben Request stabil; ein scoped DI-Service müsste zusätzlich in den SSR-Renderkontext eingebracht werden und löst das Reexecution-Problem nicht besser. |
| Policy-Erzeugung | Parametrisierte Builder-Methode `BuildContentSecurityPolicy(string nonce)` plus erweitertem `Apply` | Es gibt derzeit nur eine Konstante und keinen Erweiterungspunkt für responseabhängige Werte. Die minimale Erweiterung folgt dem vorhandenen statischen Policy-Muster; die Hilfe-CSP bleibt unveränderte Konstante. |
| HTML-Caching | **Bestehendes No-Store-Verhalten beibehalten und testseitig pinnen** | Die Inventur weist für `/login` bereits `Cache-Control: no-store, no-cache, max-age=0` und `Pragma: no-cache` nach (auch wenn `SecurityHeadersPolicy` selbst diese Header nicht setzt). Sobald HTML eine responsebezogene Nonce enthält, ist dieses Verhalten sicherheitskritisch; es wird deshalb für normale und `/Error`-HTML-Responses verbindlich regressionsgetestet, ohne bewusstes Cache-Verhalten von Assets/APIs zu ändern. |
| `style-src`-Restausnahme | **Befristete `'unsafe-inline'`-Ausnahme mit Ratchet und Decision Record** statt `'unsafe-hashes'`, unvollständiger Migration oder bloßem Status quo | `'unsafe-hashes'` legitimiert gerade attributbasierte Inline-Ausführung und hilft bei 77 dynamischen/gemischten Fällen praktisch nicht. Die Ausnahme wird nicht stillschweigend fortgeschrieben: Ein Baseline-Ratchet verhindert neue oder wachsende serverseitige Inline-Style-Schuld, und der Decision Record benennt Grund, Risiko, Mitigationen, Verantwortlichkeit und Neubewertung. |
| `/Error`-Nachweis | **Konfigurationsgeschützte Probe-Middleware im Produktivpipeline-Pfad** | Ein Development-404 oder die vorhandene API-Fehlerinjektion testet nicht `UseExceptionHandler`. Die Probe wird nur bei `Testing:CspReexecutionProbeEnabled=true` registriert, erzeugt absichtlich eine Exception nach dem ersten Nonce-Zugriff und läuft dadurch durch denselben echten produktiven `/Error`-Reexecution-Pfad wie Produktionsfehler. |
| E2E-Nachweis von CSP-Verletzungen | **Dedizierte CSP-Smoke-Tests mit harter Konsolen-Assertion** statt globaler Aktivierung für alle 273 bestehenden Tests | So bleibt die bestehende Suite stabil und Browser-Log-Rauschen unbeteiligter Tests wird nicht zum Störfaktor; die CSP-Tests erhalten dagegen eine strikte, flowbezogene Assertion. |
| Firefox/WebKit-Ausführung | **Engine-abhängige lazy Browser-Instanzen in `PlaywrightWebAppFixture`** | Die Fixture startet bereits genau einen Server je Collection und kann mehrere `IBrowser`-Instanzen gegen denselben Server wiederverwenden. Chromium bleibt Default und unverändert; Firefox/WebKit werden nur für die Matrixtests gestartet. Dadurch entstehen keine zusätzlichen Serverfixtures oder Serverstarts pro Engine. |
| Negativtest Inline-Script | **Browserseitig injiziertes nonce-loses DOM-Script als eigener Test** | Ein reales `<script>` ohne Nonce muss vom Browser blockiert werden; Playwright-`EvaluateAsync` selbst ist nicht der geprüfte Ausführungspfad, sondern nur das Einfügen des DOM-Elements. Der erwartete CSP-Konsolenfehler und das nicht gesetzte globale Marker-Flag belegen die Härtung. |
| Statischer Schutz vor Rückfällen | **Guard plus Baseline-Ratchet** | Neue src-lose Scripts, `<style>`-Elemente und lowercase-HTML-Inline-Handler werden verboten. Zusätzlich werden die vorhandenen `style`-Attributzahlen je Datei in einer Baseline festgeschrieben; neue Dateien mit `style`-Attributen oder ein Anstieg je Datei schlagen fehl, während Reduktionen erlaubt bleiben. |
| Screenshot-Werkzeuge | **Entfernung der nachträglichen Importmap-Injektion an allen Aufrufstellen** | Die Anwendung rendert seit langem selbst `<ImportMap />`; die zusätzliche injizierte Importmap wäre unter der gehärteten CSP ohne Nonce ungültig und die Kommentare sind fachlich veraltet. Betroffen sind Implementierung und alle Aufrufer, nicht nur die zwei im Scan als Script-Artefakt geführten Dateien. |

## Programmabläufe

### Nonce-Erzeugung und -Auslieferung in einer normalen HTML-Response

1. Ein Browser-Request trifft die Security-Header-Middleware; diese ruft bereits vor `await next()` einmal `CspNonce.GetOrCreate(context)` auf und registriert wie bisher `Response.OnStarting`. Dadurch existiert die Nonce für normale Requests vor jeder Exception im nachgelagerten Render-/Endpunktbereich.
2. Der SSR-Prerender rendert `App.razor`; die Komponente ruft `CspNonce.GetOrCreate(HttpContext)` auf. Beim ersten Zugriff werden 16 kryptografisch zufällige Bytes erzeugt, Base64-codiert und in `HttpContext.Items` abgelegt.
3. `App.razor` rendert `<ImportMap nonce="@_cspNonce" />`; der `AdditionalAttributes`-Capture der Framework-Komponente schreibt dasselbe Attribut in das eine erzeugte `<script type="importmap">`-Element.
4. Beim Starten der Response liest der `OnStarting`-Block denselben Wert erneut über `CspNonce.GetOrCreate(HttpContext)` — jetzt ohne Neuerzeugung — und übergibt ihn an `SecurityHeadersPolicy.Apply` bzw. `BuildContentSecurityPolicy`.
5. Der finale Header enthält genau eine `script-src`-Quellliste aus `'self'` und derselben `'nonce-…'`; HTML und Header werden durch Integrationstests zeichengenau verglichen. Die in der Inventur für `/login` bereits beobachteten Cache-Header `Cache-Control: no-store, no-cache, max-age=0` und `Pragma: no-cache` werden nicht verändert, aber wegen der responsebezogenen Nonce erstmals verbindlich per Test gepinnt.
6. Bei API-, Asset- oder Redirect-Responses ohne `App.razor` ist die Nonce bereits beim Eintritt in die Security-Header-Middleware erzeugt worden; `OnStarting` liest denselben Wert nur noch. Das ist sicherheitsneutral und vermeidet sonderfallabhängige Headerformen.
7. Hilfe-Routen ersetzen danach unverändert die gesamte CSP durch die noncefreie `HelpSecurityPolicy.ContentSecurityPolicy`.

Beteiligte Klassen/Komponenten: `CspNonce`, `SecurityHeadersPolicy`, `ProgramExtensions`, `App.razor`, `ImportMap`, `HelpSecurityPolicy`.

### Produktive `/Error`-Exception-Reexecution

1. `Testing:CspReexecutionProbeEnabled=true` registriert `CspReexecutionProbeMiddleware` nach dem produktiven `UseExceptionHandler` und vor der Security-Header-Middleware.
2. Beim GET auf `/__testing/csp-reexecution-throw` ruft die Probe absichtlich zuerst `CspNonce.GetOrCreate(context)` auf, legt den Wert zusätzlich unter einem eigenen probe-spezifischen `HttpContext.Items`-Schlüssel als „Original-Nonce“ ab und wirft danach eine `InvalidOperationException`. Dadurch ist der kritische Fall „Nonce existierte bereits vor der Exception“ reproduzierbar.
3. Der echte produktive `UseExceptionHandler("/Error", createScopeForErrors: true)` fängt die Exception und führt die Pipeline im selben `HttpContext` erneut für `/Error` aus.
4. Die Probe läuft bei jedem Request zuerst über denselben entscheidenden Pfad: Sie prüft den probe-eigenen Items-Schlüssel **vor** der Pfadweiche. Ohne gesetzten Schlüssel wirft sie nur auf `/__testing/csp-reexecution-throw`; alle anderen Requests werden unverändert durchgereicht. Auf dem reexekutierten `/Error`-Pfad wirft sie nicht erneut. `App.razor` rendert die Fehlerseite samt Importmap und muss den vorhandenen `HttpContext.Items`-Wert wiederverwenden.
5. Weil der probe-eigene Items-Schlüssel auf dem `/Error`-Durchlauf bereits vorhanden ist — `HttpContext.Items` bleibt über die Reexecution im selben Request erhalten — registriert die Probe dort einen `Response.OnStarting`-Eintrag, der diesen Original-Wert in den test-only Diagnoseheader `X-CspReexecutionProbe-OriginalNonce` schreibt. Dieser Header existiert nur bei aktivierter Probe und macht die sonst nicht extern beobachtbare erste Nonce prüfbar.
6. Integrationstest und Production-E2E vergleichen drei Werte exakt: Original-Nonce aus dem Diagnoseheader, finale Nonce im einzigen CSP-Header und Nonce im einzigen Importmap-Element des `/Error`-HTML. Zusätzlich wird Status 500, ladefähiges Fehler-HTML und im Browser die Abwesenheit unerwarteter CSP-Verletzungen geprüft.

Beteiligte Klassen/Komponenten: `CspReexecutionProbeMiddleware`, `CspNonce`, `ProgramExtensions`, `Error.razor`, `App.razor`, `TestWebApplicationFactory`, `CspProductionWebAppFixture`.

### Browser-Verifikation und Negativprobe

1. Jede CSP-Smoke-Session erhält unmittelbar nach `CreateSessionAsync` eine Konsolenbeobachtung über `CspViolationAssert`. `PlaywrightBrowserSession` zeichnet `Console` und `PageError` künftig immer im Speicher auf; Artefaktdateien bleiben opt-in.
2. Die positive Login-/Start-Prüfung navigiert zu `/login`, prüft im DOM genau ein `script[type="importmap"]` und liest den Wert über die IDL-Eigenschaft `element.nonce` (nicht über das wegen Nonce-Hiding leeren `getAttribute("nonce")`), lädt per `import('./js/profile.js')` ein fingerprinted Modul und meldet sich über `AuthGateway.LoginThroughUiAsync` tatsächlich durch die UI an.
3. Nach jedem Smoke-Flow schlägt `CspViolationAssert.AssertNoViolations` fehl, sobald eine neue Konsolen- oder PageError-Meldung engineübergreifend auf eine CSP-Verletzung passt (`Content Security Policy`, `Refused to …`, `blocked … inline/script` und enginepezifische Varianten).
4. Der negative Script-Test fügt nach erfolgreichem Laden per DOM ein `<script>` ohne `nonce` ein, das `window.__cspNegativeProbeExecuted` setzen würde. Der Test wartet mit `CspViolationAssert.ConsumeExpectedInlineScriptViolation` auf genau die erwartete CSP-Konsolenverletzung, entfernt sie damit aus der unerwarteten Menge und assertiert zusätzlich, dass das globale Marker-Flag weiterhin `undefined` ist; anschließend läuft wie in jedem anderen Flow `AssertNoViolations`.
5. Für die Cache-Regression registriert der Test vor der Navigation einen `session.Page.Response`-Handler, der Responses mit `Request.ResourceType == "document"` samt URL und Headern in einer Testliste sammelt. Für `/login` und bei der Production-Probe `/Error` wird die zugehörige Dokument-Response eindeutig ausgewählt; sie muss `Cache-Control` mit `no-store` und `no-cache` tragen. Integrationstests prüfen dieselben Header direkt serverseitig; der Browser-Nachweis zeigt, dass sie bei echten Dokument-Navigationen ankommen.

Beteiligte Klassen/Komponenten: `CspViolationAssert`, `PlaywrightBrowserSession`, `PlaywrightWebAppFixture`, `AuthGateway`, `CspHardeningPlaywrightTests`.

### Browser-Matrix

1. `PlaywrightWebAppFixture` erhält eine Engine-Auswahl `PlaywrightBrowserEngine.Chromium|Firefox|WebKit` als optionalen Parameter von `CreateSessionAsync`.
2. Chromium bleibt der bisherige Default inklusive `PLAYWRIGHT_BROWSER_CHANNEL`/`msedge`-Fallback. Für Firefox und WebKit werden `playwright.Firefox` bzw. `playwright.Webkit` lazy gestartet und in einer Engine-zu-`IBrowser`-Map bis zum Fixture-Dispose gehalten.
3. Die Matrixtests verwenden denselben bereits laufenden Server und dieselbe SQLite-Datenbank, aber eigene Benutzer mit eindeutigen GUID-Präfixen je Engine. Sie belegen pro Engine: Importmap-Nonce per `element.nonce` vorhanden, `import('./js/profile.js')` erfolgreich, UI-Login erfolgreich, Blazor-Circuit interaktiv und keine CSP-Verletzung.
4. Die CI installiert bereits mit `npx playwright@1.64.1 install --with-deps` die Playwright-Browserfamilien; die Implementierung prüft lokal/CI dennoch die Launchfähigkeit und ergänzt nur dann eine explizite Browserliste im Workflow, wenn der bestehende Installationsbefehl Firefox/WebKit faktisch nicht bereitstellt.

Beteiligte Klassen/Komponenten: `PlaywrightWebAppFixture`, `PlaywrightBrowserEngine`, `PlaywrightTestOptions`, `CspHardeningPlaywrightTests`.

### Visueller Vorher/Nachher-Nachweis

1. Vor jeder Produktcodeänderung wird das neue Wartungsskript `scripts/screenshots/csp-visual-evidence.js` gegen den unveränderten Release-Publish ausgeführt. Es schreibt `verification/screenshots/baseline/login-desktop.png`, `home-desktop.png` und `measurements.json`. Alle `verification/…`-Pfade in diesem Abschnitt sind relativ zum Feature-Verzeichnis `Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri/` und werden dort als überprüfbare Nachweisartefakte abgelegt.
2. Nach Abschluss der Produktänderung und Bereinigung der Screenshot-Werkzeuge schreibt dasselbe Skript die entsprechenden Dateien unter `verification/screenshots/final/`.
3. Beide Läufe verwenden Chromium headless, Viewport 1440×1000, Locale `de-DE`, denselben Publish-Modus, denselben fachlich leeren Ausgangszustand und eine jeweils frische temporäre SQLite-Datenbank. Das Skript nutzt aus `app-harness.js` nur Serverstart/Anmeldung und ruft bewusst niemals `installImportmap` auf — auch nicht für die Baseline vor der Werkzeugbereinigung — damit beide Screenshots die reale von der Anwendung gerenderte Importmap zeigen. Es startet den Publish mit eigenen temporären Update-/Logging-Pfaden, erzeugt den festen Benutzer `csp-visual` über den echten Register-/Login-UI-Pfad der frischen Datenbank, fotografiert `/login` vor der Anmeldung und Home nach der Anmeldung und beendet den Server anschließend kontrolliert. `measurements.json` enthält Commit, Browser-/Playwright-Version, Viewport, Zeitpunkt, BoundingBoxes von `body`, Navigationsbereich, Hauptinhalt, Ribbon bzw. Login-Formular sowie die Browser-Konsolenmeldungen.
4. Vergleichskriterien: keine CSP-Verletzung; keine fehlenden Styles/Scripts; BoundingBoxes der genannten Shell-Elemente weichen höchstens ±1 px ab; keine sichtbaren Farb-, Layout- oder Positionsänderungen außerhalb nachweislich dynamischer Texte/Datumsangaben. Ein reiner Pixelvergleich ist wegen Schrift- und Zeitabhängigkeit nicht das Gate, wird aber als PR-Artefakt zur manuellen Prüfung abgelegt.

Beteiligte Klassen/Komponenten: `scripts/screenshots/csp-visual-evidence.js`, `scripts/screenshots/lib/app-harness.js`, `verification/screenshots/**`.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `CspNonce` (`FinanceManager.Web/Services/CspNonce.cs`) | statische Hilfsklasse | `GetOrCreate(HttpContext)`: kryptografisch zufällige 128-Bit-Nonce (Base64) pro Request erzeugen, in `HttpContext.Items` speichern und wiederverwenden. XML-Doku verbietet responseübergreifende Wiederverwendung und HTML-Caching. |
| `CspReexecutionProbeMiddleware` (`FinanceManager.Web/Services` oder `FinanceManager.Web/Infrastructure`) | Middleware | Test-only Fehlerprobe für `/__testing/csp-reexecution-throw`: erzeugt nach erstem Nonce-Zugriff eine Exception und stellt die Original-Nonce bei aktivierter Probe als Diagnoseheader bereit. Wird nur bei `Testing:CspReexecutionProbeEnabled=true` registriert. |
| `PlaywrightBrowserEngine` (`FinanceManager.Tests.E2E/Infrastructure`) | Enum | Wählt Chromium/Firefox/WebKit bei der Browsererstellung. |
| `CspProductionWebAppFixture` (`FinanceManager.Tests.E2E/Infrastructure`) | E2E-Fixture | Startet über den vorhandenen internen Fixture-Konstruktor einen zweiten echten Server mit `ASPNETCORE_ENVIRONMENT=Production`, `DOTNET_ENVIRONMENT=Production`, einem ausreichend langen test-only `Jwt__Key`, `DetailedErrors=false` und `Testing__CspReexecutionProbeEnabled=true` (Konfigurationsschlüssel `Testing:CspReexecutionProbeEnabled`); serialisiert die Production-Reexecution-E2E über eine eigene Collection. |
| `CspViolationAssert` (`FinanceManager.Tests.E2E/Infrastructure`) | statische Test-Hilfsklasse | Engineübergreifende Erkennung und Assertion von CSP-Verletzungen in den von `PlaywrightBrowserSession` gesammelten Konsolen-/PageError-Meldungen; enthält `AssertNoViolations` und `ConsumeExpectedInlineScriptViolation` für die kontrollierte Negativprobe. |
| `CspTestDataSeeder` (`FinanceManager.Tests.E2E/Helpers`) | Test-Hilfsklasse | Bündelt die konkreten Seeding-/Testdatenfunktionen für CSP-Smoke-Tests: eindeutige Benutzer/IBANs, Konto, Kontakt, Quick-Edit-Entwurf mit einer aktualisierten und zwei neu erzeugten persistenten Zeilen, ING-CSV und Attachment-Testdatei. Wiederverwendet die bestehenden Muster aus `StatementDraftQuickEditValueTakeoverE2ETests` und `HomeMassImportPlaywrightTests` statt sie zu duplizieren; API-Seeding läuft über `BrowserApiHelper.PostJsonAsync` bzw. `BrowserApiHelper.PostMultipartAsync`. |
| `CspHardeningPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Security`) | E2E-Testklasse | Positive Flows, negative Inline-Script-Probe, Cache-Dokumentprüfung und Browser-Matrix; läuft in der bestehenden `[Collection(PlaywrightCollection.CollectionName)]` gegen die gemeinsame `PlaywrightWebAppFixture`. |
| `CspProductionReexecutionPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Security`) | E2E-Testklasse | Browsernachweis des ladefähigen `/Error`-HTML gegen den Production-Host. |

## Änderungen an bestehenden Klassen

### `SecurityHeadersPolicy` (statische Klasse)

- **Neue Methoden:** `BuildContentSecurityPolicy(string nonce)` — erzeugt die finale Policy `default-src 'self'; script-src 'self' 'nonce-{nonce}'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self' ws: wss:; object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'`.
- **Geänderte Methoden:** `Apply` erhält den Nonce-Wert als Parameter und schreibt die noncebasierte CSP; alle übrigen bisherigen Header bleiben unverändert. Cache-Header werden nicht in diese Policy verlagert, weil die inventurbelegten HTML-Responses bereits `no-store/no-cache` tragen; dieses Verhalten wird stattdessen verbindlich regressionsgetestet.
- **Entfernt/ersetzt:** die Konstante `ContentSecurityPolicy` als alleinige globale Quelle. XML-Doku begründet die befristete `style-src`-Ausnahme und verweist auf den Decision Record.

### `ProgramExtensions` (Middleware-Konfiguration)

- **Geänderter Header-Block:** die Middleware beschafft die Nonce bereits beim Eingang über `CspNonce.GetOrCreate(context)`; der `OnStarting`-Aufruf liest denselben Wert erneut und übergibt ihn an `SecurityHeadersPolicy.Apply`. Die Hilfe-Ersetzung bleibt danach unverändert; am Cache-Verhalten wird bewusst nichts geändert.
- **Neuer test-only Block:** hinter `UseExceptionHandler` und vor den Security-Headern wird `CspReexecutionProbeMiddleware` ausschließlich bei `Testing:CspReexecutionProbeEnabled=true` registriert. Der Produktivdefault bleibt deaktiviert; kein Eintrag in benutzerbezogene Konfiguration.

### `App.razor` (Komponente)

- **Geändertes Markup:** `<ImportMap />` wird zu `<ImportMap nonce="@_cspNonce" />`.
- **Neue interne Eigenschaft:** `_cspNonce` wird in `OnInitializedAsync` aus `CspNonce.GetOrCreate(HttpContext)` befüllt, wenn ein `HttpContext` vorhanden ist. Keine sonstige Markup-/Layoutänderung.

### `PlaywrightWebAppFixture` (E2E-Infrastruktur)

- **Neue Signatur:** `CreateSessionAsync(PlaywrightSessionOptions? options = null, PlaywrightBrowserEngine engine = PlaywrightBrowserEngine.Chromium)`; bestehende Aufrufe bleiben kompatibel.
- **Neue interne Verwaltung:** lazy Engine-zu-`IBrowser`-Map; Chromium verwendet weiterhin Channel/Fallback, Firefox/WebKit starten über die jeweiligen Playwright-BrowserTypes ohne Channel.
- **Dispose:** schließt alle gestarteten Browser.

### `PlaywrightBrowserSession` (E2E-Infrastruktur)

- **Geänderte Aufzeichnung:** `Console` und `PageError` werden immer in-memory gesammelt, unabhängig vom Artefakt-Opt-in; Schreiben der `.browser.log` bleibt unverändert opt-in.
- **Neue Sicht:** schreibgeschützter Zugriff auf die gesammelten Nachrichten für `CspViolationAssert`.

### Screenshot-/Maintenance-Werkzeuge

- `scripts/screenshots/lib/app-harness.js`: `installImportmap` entfernen; Export und veraltete Kommentare entfernen.
- `scripts/screenshots/generate-inventory.js`: Import und Aufruf von `installImportmap` entfernen.
- `scripts/screenshots/generate-screenshots.js`: Import und Aufruf von `installImportmap` entfernen.
- `scripts/screenshots/probe-circuit-auth.js`: Import und Aufruf von `installImportmap` entfernen.
- `scripts/screenshots/fm-verify-iter5.js`: Import und Aufruf von `installImportmap` entfernen. Die zwei künstlichen CSSOM-Schreibzugriffe zur Ribbon-Resize-Simulation bleiben bewusst unverändert, weil sie kein serverseitig gerendertes HTML-`style`-Attribut sind und nur ein Entwicklungs-/Verifikationsszenario steuern.
- `scripts/screenshots/mcp-granular-shots.js`: die eigene Inline-Importmap-Response-Umschreibung entfernen.
- Neu: `scripts/screenshots/csp-visual-evidence.js` für Baseline-/Final-Artefakte.

## Datenbankmigrationen

Keine.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| Nonce-Wert | Base64 aus 16 Bytes von `RandomNumberGenerator`; keine benutzersteuerbaren Bestandteile; keine Zeichen außerhalb des Base64-Alphabets in Header/Attribut | Interner Laufzeitwert; Format wird durch Unit- und Integrationstests abgesichert. |
| `Testing:CspReexecutionProbeEnabled` | boolesch, standardmäßig `false`; Probe nur in Tests aktivieren | Bei Fehlinterpretation als `false` ist die Probe nicht registriert; Produktivverhalten bleibt unverändert. |
| CSP-/HTML-Kohärenz | genau ein CSP-Header, genau eine Importmap, exakt gleiche Nonce | Integrationstest schlägt fehl, wenn Attribut oder Header fehlen, mehrfach auftreten oder abweichen. |

## Konfigurationsänderungen

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `Testing:CspReexecutionProbeEnabled` | bool, umgebungs-/testseitig; kein Eintrag in produktiven `appsettings` erforderlich | `false` | Aktiviert ausschließlich die werfende `/Error`-Reexecution-Probe für Integration- und Production-E2E-Tests. |

## Seiteneffekte und Risiken

- **Response-Caching:** Jede HTML-Antwort trägt künftig eine individuelle Nonce. Die Inventur belegt für HTML bereits `no-store, no-cache, max-age=0` und `Pragma: no-cache`; dieses Verhalten ist sicherheitskritisch und wird durch Integrations- sowie Browser-Regressionstests für normale und `/Error`-Responses gepinnt. Der Decision Record hält fest, dass noncehaltige HTML-Antworten niemals response-gecacht werden dürfen.
- **Test-only Probe:** Die Probe ist absichtlich werfender Code und wird nur über Konfiguration aktiviert. Sie ist standardmäßig ausgeschaltet, führt keine Nutzdaten aus und ist im Decision Record bzw. Testkommentar als reine Testinfrastruktur zu kennzeichnen.
- **Framework-/Paketrisiko `ImportMap`:** Die Attribut-Durchreichung ist decompiliert belegt, aber keine ausdrücklich dokumentierte CSP-API. Der HTML-/Browser-Test ist deshalb Pflicht; bricht ein Framework-Update das Verhalten, schlägt er sofort fehl.
- **Firefox/WebKit:** Die Playwright-Installation kann lokal unvollständig sein. Das ist kein optionaler Ausweg: Die Matrixtests müssen launchfähig sein; nötigenfalls ist der Installationsbefehl in Entwicklerdoku/CI präzise anzupassen. Kein neues Drittanbieterpaket und keine Lizenzänderung.
- **E2E-Instabilität:** Die Bestandsaufnahme dokumentiert eine flaky Layout-Bedingung. Die neuen Smoke-Tests verwenden vorhandene Gateways, stabile IDs und Netzwerk-/Selector-Waits statt instabiler Layout-Artefakte.
- **LoadingBar:** Sie bleibt in diesem Issue unverändert inline-style-basiert und ist der zentrale externe Treiber der `style-src`-Restausnahme. Das Folge-Issue muss Paketfix, Version oder Ersatz klären.
- **Mehrserver-E2E:** Die Production-Reexecution-Fixture startet einen zweiten Server; die Collection wird nicht parallelisiert, um Port-/DB-/Zeitprobleme zu vermeiden.
- **Keine Persistenz-/Backup-Auswirkung:** Es entstehen keine Entitäten, Felder oder Backup-Inhalte.

### Querschnittsliste

`inventory/querschnitt.md` führt Bereichsaggregate; die Einzelnachweise stehen in `inventory/querschnitt-details.md`. Alle dort genannten produktiven und projektweiten Fundbereiche werden wie folgt entschieden:

| Fundstelle | Entscheidung | Begründung |
|------------|-------------|------------|
| `Docs/design/inventory` — 140 gespeicherte HTML-Snapshots, ca. 8.236 gewichtete Vorkommen | Bewusst unverändert | Historische Design-Inventur, kein Runtime-Pfad. Nachträgliche Korrektur würde den Dokumentationscharakter verfälschen. Die darin sichtbare doppelte Importmap ist zugleich Beleg für die veraltete Screenshot-Injektion. |
| `Docs/design/proposals` — 136 HTML-Prototypen, ca. 1.324 Vorkommen inkl. echter Inline-Eventhandler | Bewusst unverändert | Eigenständige Prototypen außerhalb der Blazor-Verarbeitungseinheit. Querschnittsregel im Decision Record: Bei künftiger Produktivierung dürfen Inline-Handler/Styles nicht übernommen werden. |
| `Docs/projects` — 3 HTML-Berichte, 5 Vorkommen | Bewusst unverändert | Projektstatus-/HTML-Berichte, nicht produktiv. |
| `FinanceManager.Web/Components/App.razor` — 5 Script-Elemente | Migriert/abgesichert | Alle 5 sind externe `src`-Scripts und damit CSP-kompatibel; die Inline-Importmap entsteht über `<ImportMap />` und wird noncebasiert abgesichert. |
| `FinanceManager.Web` — 825 `style`-Attribute in 65 Dateien plus 8 `RenderTree`-Styles und 1 `AddMarkupContent`-Style in `GenericCardPage.razor` | Bewusst unverändert (befristet), mit Ratchet | Kerngegenstand der dokumentierten Restausnahme. Vollmigration ist Folge-Issue; der Ratchet verhindert neue oder wachsende Inline-Style-Schuld bereits jetzt. Die größten Cluster gemäß `inline-artefakte.md` sind u. a. `ReportDashboard.razor` 75, `McpAuditPanel.razor` 68, `BudgetReport.razor` 62, `McpRightsEditor.razor` 57, `McpApprovalsPanel.razor` 56, `McpAccessExtrasPanel.razor` 53. |
| `FinanceManager.Web/wwwroot/js/attachments.js` — 2 CSSOM-Schreibzugriffe | Bewusst unverändert, browserverifiziert | Direkte `element.style`-Zugriffe sind nach CSP-Modell keine serverseitigen HTML-`style`-Attribute; Drag/Drop-/Attachment-Smoke prüft unerwartete CSP-Meldungen. |
| `FinanceManager.Web/wwwroot/js/financeManager.js` — 4 CSSOM-Schreibzugriffe | Bewusst unverändert, browserverifiziert | Gleiche Einordnung; Ribbon-/LoadingBar-/Download-Pfade laufen in den Smoke-Tests. |
| Externe LoadingBar aus `msTools.Web.Blazor` — `<style>`-Element und `style`-Attribut | Bewusst unverändert (befristet) | Paket ohne CSP-Erweiterungspunkt; zentraler externer Blocker der Restausnahme und ausdrücklicher Bestandteil des Folge-Issues. |
| `scripts/screenshots/lib/app-harness.js` — Importmap-Injektion | Migriert | Injektion und Export entfallen; die Anwendung rendert selbst eine nonce-fähige Importmap. |
| `scripts/screenshots/mcp-granular-shots.js` — Importmap-Injektion | Migriert | Die duplizierte Response-Umschreibung entfällt. |
| `scripts/screenshots/fm-verify-iter5.js` — 2 CSSOM-Zugriffe sowie Aufruf von `installImportmap` | Teilweise migriert | Der Importmap-Aufruf entfällt. Die CSSOM-Zugriffe bleiben als bewusste Resize-Simulation eines Verifikationswerkzeugs unverändert; sie sind kein produktives serverseitiges Inline-Style-Artefakt. |
| `scripts/screenshots/generate-inventory.js` — Aufruf von `installImportmap` | Migriert | Zwar kein direkter Scanfund als Inline-Script, aber zwingend betroffener Aufrufer der entfernten Funktion. |
| `scripts/screenshots/generate-screenshots.js` — Aufruf von `installImportmap` | Migriert | Gleiche zwingende Aufruferbereinigung. |
| `scripts/screenshots/probe-circuit-auth.js` — Aufruf von `installImportmap` | Migriert | Gleiche zwingende Aufruferbereinigung. |
| Testpayloads/XSS-artige Strings in Testbereichen | Bewusst unverändert | Kein produktives Rendering; weiterhin nützlich für Sanitization-/Sicherheitsnachweise. |

## Umsetzungsreihenfolge

1. **Visual-Baseline vor Produktcodeänderungen erzeugen**
   - Voraussetzungen: bestehender Release-Publish; Playwright-Chromium; `scripts/screenshots`-Node-Abhängigkeiten.
   - Beschreibung: `scripts/screenshots/csp-visual-evidence.js` anlegen, unveränderte Anwendung veröffentlichen/starten und Baseline-Screenshots plus `measurements.json` unter `verification/screenshots/baseline/` ablegen.

2. **`CspNonce` anlegen**
   - Voraussetzungen: keine (nur BCL `System.Security.Cryptography`).
   - Beschreibung: statische Get-or-Create-Hilfsklasse inkl. Unit-Tests für Wiederverwendung, Rotation und Format.

3. **`SecurityHeadersPolicy` und Header-Middleware nonce-fähig machen**
   - Voraussetzungen: Schritt 2.
   - Beschreibung: Builder-Methode/`Apply` erweitern und `ProgramExtensions`-`OnStarting`-Block anschließen; Hilfe-Ersetzung unverändert lassen.

4. **`App.razor` nonce-fähig machen**
   - Voraussetzungen: Schritte 2-3.
   - Beschreibung: `_cspNonce` aus dem kaskadierten `HttpContext` befüllen und `<ImportMap nonce="@_cspNonce" />` rendern.

5. **Test-only `/Error`-Probe implementieren**
   - Voraussetzungen: Schritte 2-4.
   - Beschreibung: `CspReexecutionProbeMiddleware` und konfigurationsgeschützte Registrierung ergänzen; Produktivdefault `false` sicherstellen.

6. **Integrationstests anpassen und ergänzen**
   - Voraussetzungen: Schritte 1-5; vorhandene `TestWebApplicationFactory` und das Production-Konfigurationsmuster aus `E2ESwitchesProductionTests`.
   - Beschreibung: finale Headerform, exakte Header↔HTML-Nonce, Header-Eindeutigkeit, Rotation, no-store/no-cache-Regressionen, `/Error`-Production-Reexecution und Hilfe-Regressionen implementieren.

7. **Guard- und Ratchet-Tests einführen**
   - Voraussetzungen: keine Produktabhängigkeit außer Dateibestand; Baseline-Zahlen aus `inline-artefakte.md` bzw. neu erzeugtem Scan.
   - Beschreibung: `CspInlineArtifactGuardTests` und Baseline-Datei für `style`-Attributzahlen je Runtime-Datei anlegen.

8. **E2E-Infrastruktur erweitern**
   - Voraussetzungen: bestehende `PlaywrightWebAppFixture`/`PlaywrightBrowserSession`; Playwright-Browserinstallation.
   - Beschreibung: Engine-Auswahl, lazy Firefox/WebKit-Launch, immer aktive Konsolenaufzeichnung, `CspViolationAssert`, `CspProductionWebAppFixture` und zugehörige Collections hinzufügen.

9. **CSP-E2E-Hilfen und Smoke-Tests implementieren**
   - Voraussetzungen: Schritte 1-8; vorhandene Helfer `TestUserSeeder`, `AuthGateway`, `AccountsApiSeedHelper`, `ListPageGateway`, `BrowserApiHelper`.
   - Beschreibung: `CspTestDataSeeder`, positive Kernflows, negative Script-Probe, Browser-Matrix und Production-`/Error`-Browsernachweis umsetzen.

10. **Screenshot-Werkzeuge bereinigen**
    - Voraussetzungen: Schritte 2-4 (finale Policy aktiv).
    - Beschreibung: Importmap-Injektion und alle Aufrufe in den sechs benannten Werkzeugdateien entfernen; einen repräsentativen Lauf von `generate-screenshots.js` oder des neuen Evidenzskripts ausführen.

11. **Finalen visuellen Nachweis erzeugen und vergleichen**
    - Voraussetzungen: Schritte 1-10.
    - Beschreibung: `verification/screenshots/final/` erzeugen, `measurements.json` vergleichen, Konsolenmeldungen prüfen und ein kurzes Vergleichsprotokoll unter `verification/screenshots/README.md` oder PR-Kommentar festhalten.

12. **Security-Decision-Record und Betriebsdoku**
    - Voraussetzungen: Schritte 6-11, damit die Nachweise im Record benannt werden können.
    - Beschreibung: `Docs/maintenance/security-csp-inline-decision.md` anlegen; `Docs/help/systemverwaltung-und-setup/business-rules.md` verlinken/aktualisieren. Der Record enthält finale Direktiven, Nonce-Lebenszyklus, Reexecution-/Cache-Randbedingungen, Restrisiko, konkretes Angriffsszenario, Mitigationen, Verantwortlichkeit, Neubewertung spätestens sechs Monate nach Merge mit konkretem ISO-Datum, LoadingBar-/Style-Backlog und Browsermatrix-Nachweis.

13. **Folge-Issue für vollständige `style-src`-Härtung anlegen**
    - Voraussetzungen: Schritt 12.
    - Beschreibung: GitHub-Issue für LoadingBar-Paketfix/-ersatz, clusterweise Migration der 825 serverseitigen Attribute gemäß `inline-artefakte.md`, dynamische Style-Mechanismen und anschließende Entfernung von `style-src 'unsafe-inline'` erstellen und im Decision Record referenzieren.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `GetOrCreate_ReturnsSameValueWithinSameHttpContext` | `FinanceManager.Tests/Web/Services/CspNonceTests.cs` | Stabilität innerhalb eines Requests — Grundbedingung für Reexecution. |
| `GetOrCreate_ReturnsDifferentValuesAcrossContexts` | `CspNonceTests` | Keine responseübergreifende Nonce. |
| `GetOrCreate_ProducesBase64OfSufficientEntropy` | `CspNonceTests` | Base64-Format, 16-Byte-Quelle, keine header-/attributbrechenden Zeichen. |
| `Responses_ScriptSrcHasNonceAndNoUnsafeInline` | `FinanceManager.Tests.Integration/SecurityHeadersTests.cs` | Finale Script-Direktive exakt als `'self'` plus eine `'nonce-…'`; kein `'unsafe-inline'` in `script-src`; genau ein CSP-Header. |
| `Responses_StyleSrcRetainsDocumentedUnsafeInline` | `SecurityHeadersTests` | Pinnt die bewusste befristete Style-Ausnahme, damit sie nicht unbemerkt entfernt oder erweitert wird. |
| `LoginHtml_HasExactlyOneCspHeader` | `SecurityHeadersTests` oder neue `CspRenderTests` | `Assert.Single` auf `Content-Security-Policy` für `/login`; verhindert Doppelheader durch Blazor-`frame-ancestors`. |
| `LoginHtml_ImportMapNonceMatchesResponseHeaderExactly` | `CspRenderTests` | Genau ein `<script type="importmap">`, nicht-leeres `nonce`-Attribut; der rohe Nonce-String ist zeichenidentisch mit dem einzigen `'nonce-…'` in der `script-src`-Quellliste des Headers — keine bloße Contains-Prüfung. |
| `ConsecutiveResponses_HaveDistinctNonces` | `CspRenderTests` | Zwei aufeinanderfolgende HTML-Responses erhalten unterschiedliche Nonces und bleiben jeweils intern kohärent. |
| `HtmlResponses_KeepNoStoreNoCacheHeaders` | `CspRenderTests` | `/login` trägt weiterhin `Cache-Control` mit `no-store` und `no-cache` sowie `Pragma: no-cache`; mindestens Development-Testhost und Production-Hostkonfiguration. Für Production wird dieselbe Hilfsfactory-Konfiguration wie beim Reexecution-Test verwendet und der Request als bereits HTTPS-terminiert (`X-Forwarded-Proto: https`) gesendet. |
| `ErrorReexecution_ReusesOriginalNonceAndEmitsSingleCspHeader` | `CspRenderTests` mit eigener Production-`TestWebApplicationFactory` | Factory mit `HostEnvironment="Production"`, `ConfigurationOverrides["Testing:CspReexecutionProbeEnabled"]="true"`, ausreichend langem test-only `Jwt:Key`, `https_port=443` sowie den Loopback-`ReverseProxy:KnownProxies`/`KnownNetworks` aus dem Muster `E2ESwitchesProductionTests`; der Client sendet `X-Forwarded-Proto: https`, damit die produktive HTTPS-Umleitung den TestRequest nicht vor der Probe umleitet. GET auf `/__testing/csp-reexecution-throw` liefert 500-`/Error`-HTML. Assertiert Original-Nonce = Header-Nonce = HTML-Nonce exakt, genau einen CSP-Header, `no-store` und Fehlerseiten-Markup. |
| `Components_HaveNoInlineScriptOrStyleElementsOrHandlers` | `FinanceManager.Tests/Web/CspInlineArtifactGuardTests.cs` | Statischer Guard gegen src-lose `<script>` außer nonce-fähiger Importmap-Mechanik, `<style>`-Elemente und lowercase-`on…=`-Handler in produktivem Razor-Markup. |
| `RuntimeInlineStyleCount_DoesNotIncreaseAboveBaseline` | `CspInlineArtifactGuardTests.cs` | Ratchet: `style`-Attribute, RenderTree-Styles und `AddMarkupContent`-Styles werden je Datei gegen eine eingecheckte Baseline verglichen; neue Dateien mit Inline-Styles oder höhere Zahlen schlagen fehl, Reduktionen bleiben erlaubt. |
| `CspViolationAssert` | `FinanceManager.Tests.E2E/Infrastructure` | Engineübergreifende Konsolenfilterung und harte Assertion auf unerwartete CSP-Verletzungen. |
| `CspTestDataSeeder` | `FinanceManager.Tests.E2E/Helpers` | Eindeutige Benutzer/IBANs, Konto/Kontakt, Quick-Edit-Draft mit drei Zeilen, ING-CSV und Attachment-Testdatei. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `SecurityHeadersTests.Responses_IncludeGlobalSecurityHeaders` | Die bisherige CSP ist nicht mehr konstant; der Test muss auf die noncebasierte Form und Header-Eindeutigkeit umgestellt werden. |
| `SecurityHeadersTests.Csp_HasNoUpgradeInsecureRequests` | Inhaltlich unverändert, muss aber mit der neuen Policy weiterlaufen. |
| `HelpSecurityMiddlewareTests` | Regressionstest verpflichtend; ergänzend explizit assertieren, dass die Hilfe-CSP weder Nonce noch `'unsafe-inline'` enthält. |
| `RazorRootAbsolutePathTests` | Keine fachliche Änderung, aber nach Razor-Eingriff verpflichtend mitlaufen lassen. |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|---------------------|
| Pflicht | Login + Blazor-Start/Hydration unter Chromium/Edge: `/login`, genau eine Importmap mit Nonce, `import('./js/profile.js')` erfolgreich, Login über `AuthGateway.LoginThroughUiAsync`, danach Home sichtbar; Dokument-Response mit `no-store` | `Tests/Security/CspHardeningPlaywrightTests.cs` | Blazor-Start, Importmap/Nonce, Login, Cache-Verhalten | Nur der echte Browser entscheidet, ob Nonce/Importmap/Module unter CSP akzeptiert werden. |
| Pflicht | Browser-Matrix Firefox und WebKit: derselbe minimale Login-/Start-/Modulimport-Flow mit eigenem Benutzer je Engine | `CspHardeningPlaywrightTests` | Browsermatrix | Importmap-, Hash-/Nonce-Verhalten ist enginespezifisch. |
| Pflicht | Negative Script-Probe: nonce-loses DOM-`<script>` wird blockiert, Marker bleibt `undefined`, erwartete CSP-Verletzung erscheint | `CspHardeningPlaywrightTests` | Zentrales XSS-Schutzziel | Belegt nicht nur Header-Text, sondern tatsächliche Browser-Durchsetzung. |
| Pflicht | Logout/Login-Wechsel und interne Navigation: Login, `AuthGateway.LogoutAsync`, erneuter Login, Navigation Home → `/list/accounts` → Detail → Ribbon-Back | `CspHardeningPlaywrightTests` | Login/Logout, Navigation, Liste/Detail, Ribbon | Enhanced Navigation und Circuit-Verhalten sind nur browserseitig prüfbar. Testdaten: `TestUserSeeder.EnsureUserAsync`, `AccountsApiSeedHelper.CreateAccountAsync`, eindeutige IBAN aus `CspTestDataSeeder`, `ListPageGateway.OpenAccountsAsync/OpenRowAsync`. |
| Pflicht | Quick-Edit: vorläufiger Statement-Entwurf mit drei persistierten Zeilen, Öffnen von `/card/statement-drafts/{id}?quickEdit=true`, Fokus/Editieren einer `qe_booking_…`-Zelle | `CspHardeningPlaywrightTests` | Quick-Edit | Tastatur-/Fokusinteraktion und JS-Unterstützung müssen unter finaler CSP laufen. Testdaten über `CspTestDataSeeder.CreateQuickEditDraftAsync` nach dem Muster `StatementDraftQuickEditValueTakeoverE2ETests`: Konto über `AccountsApiSeedHelper.CreateAccountAsync`, `BrowserApiHelper.PostJsonAsync` auf `/api/statement-drafts/preliminary`, anschließend `BrowserApiHelper.PostJsonAsync` auf `/api/statement-drafts/{id}/entries/batch-update` mit `updates` für die vorhandene Zeile und zwei `creates` für weitere Zeilen, sodass insgesamt drei persistente Zeilen vorliegen. |
| Pflicht | Attachment-Upload/Download: Kontakt seeden, Attachments-Overlay über Ribbon `#Attachments` öffnen, Textdatei über `InputFile` hochladen, Download-Link der Zeile auslösen | `CspHardeningPlaywrightTests` | Upload/Download und `attachments.js`-Modul | Das Panel lädt `./js/attachments.js` per JS-Interop und nutzt CSSOM/Downloadpfade. Testdaten über `CreateBankContactAsync`, eindeutige Temp-Datei `csp-attachment-{guid}.txt`. |
| Pflicht | Setup/Import: Admin öffnet `/card/setup`, expandiert den `button.setup-section-toggle` mit Text `Sicherung`/`Backup`, klickt `button#CreateBackup` und wartet auf eine Zeile unter `.setup-backup-tab`; zusätzlich ING-CSV über Home-`#Import input[type=file]` hochladen und `.import-success` abwarten | `CspHardeningPlaywrightTests` | Setup/Import | Setup-Akkordeon, Background-Task-Status und Import-UI sind interaktive Circuit-Pfade. Testdaten: Admin über `EnsureUserAsync(..., isAdmin:true)`, Konto mit passender IBAN, CSV gemäß `HomeMassImportPlaywrightTests`; bei API-vorbereitenden Varianten ist `BrowserApiHelper.PostMultipartAsync` auf `/api/statement-drafts/upload` der benannte Helfer, der verbindliche Smoke selbst nutzt jedoch das sichtbare Home-`InputFile`. |
| Pflicht | Export-Download und Bericht/Chart: Statement-Entwurf öffnen, `#ExportCsv` per Ribbon auslösen und Download prüfen; danach `/reports/budget` öffnen und `.budget-linechart .labels text` sichtbar abwarten | `CspHardeningPlaywrightTests` | Download, Bericht/Chart | Export nutzt Browser-Downloadmechanik; Chart-/SVG-Komponenten gehören zu den dynamischsten Renderpfaden. Testdaten aus dem Quick-Edit-/Import-Draft. |
| Pflicht | Production-`/Error`: GET auf `/__testing/csp-reexecution-throw` in `CspProductionWebAppFixture`; Status 500, Fehlerseite sichtbar, Importmap nicht blockiert, keine unerwarteten CSP-Verletzungen, `no-store` | `Tests/Security/CspProductionReexecutionPlaywrightTests.cs` | Fehler-/Reexecution-Pfad mit finaler Policy | Nur Production-Host nutzt `UseExceptionHandler` statt Developer Exception Page. Der Integrationstest prüft Header/HTML exakt; der E2E belegt die Browser-Ladefähigkeit. |

Bestehende E2E-Anpassungen: Keine fachlich erforderliche Anpassung bestehender Testfälle. Die Fixture-/Session-Erweiterung bleibt rückwärtskompatibel; bestehende Flows laufen unverändert weiter. Die dedizierten CSP-Tests verwenden bewusst bestehende Gateways und extrahieren nur duplizierte Seeding-Muster in `CspTestDataSeeder`.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: Login mit gehärteter CSP | Browser ruft `/login` auf | Keine Sitzung; Nonce existiert noch nicht | Nonce wird einmalig erzeugt, in Importmap und CSP-Header geschrieben; Browser lädt Importmap, externe Scripts und Module; Benutzer meldet sich an und navigiert | Anwendung startet und funktioniert; keine CSP-Verletzung; `script-src` ohne `'unsafe-inline'` | Integrationstest auf exakte Header↔HTML-Kohärenz + Chromium-E2E + reale Abnahme |
| 2 | Produktiver Fehlerpfad | Probe wirft nach bereits erzeugter Nonce in Production-Konfiguration | Probe aktiviert nur im Testhost; keine Sitzung erforderlich | `UseExceptionHandler` führt `/Error` im selben `HttpContext` erneut aus; Original-Nonce wird wiederverwendet | Fehlerseite lädt inkl. Importmap; Original-, Header- und HTML-Nonce sind identisch; genau ein CSP-Header; keine CSP-Verletzung | `ErrorReexecution_ReusesOriginalNonceAndEmitsSingleCspHeader` + `CspProductionReexecutionPlaywrightTests` |
| 3 | Angriff: eingeschleustes Inline-Script | Test fügt ein nonce-loses DOM-`<script>` ein | Finale Policy aktiv; Seite bereits geladen | Browser verarbeitet das Script-Element unter CSP | Ausführung wird blockiert; Marker bleibt `undefined`; CSP-Verletzung wird beobachtet | Dedizierter automatisierter Negativ-E2E |
| 4 | Wiederholte Requests/Caching | Zwei aufeinanderfolgende Dokument-Aufrufe | Bestehende HTML-Cachevermeidung gemäß Inventur | Zwei HTML-Responses werden erzeugt und geprüft | Unterschiedliche Nonces; `no-store/no-cache` bleibt erhalten | `ConsecutiveResponses_HaveDistinctNonces`, `HtmlResponses_KeepNoStoreNoCacheHeaders`, Browser-Dokument-Response-Assertion |
| 5 | Hilfe-Surface unverändert | Aufruf `/help` | Hilfe-Surface statisch | Hilfe-Pipeline ersetzt CSP | Hilfe-CSP bleibt `script-src 'self'; style-src 'self'`, noncefrei und ohne `'unsafe-inline'` | Bestehende `HelpSecurityMiddlewareTests` plus Noncefreiheits-Assertion |
| 6 | Betreuer-/Betriebssicht | Nutzerbetreuer liest Security-Doku | Decision Record und Betriebsregel existieren | Lektüre von `security-csp-inline-decision.md` und `business-rules.md` | Eindeutig dokumentiert: betroffene Direktive, externer LoadingBar-Blocker, 825-Fälle-Migrationsumfang, Restrisiko, Angriffsszenario, Mitigationen, Ratchet, Verantwortlichkeit, konkretes Neubewertungsdatum und Folge-Issue | Dokumentationsreview im PR |

## Offene Punkte

Keine. — Die sechs offenen Fragen der Anforderung sind durch die Bestandsaufnahme beantwortet und in diesem Plan konkretisiert: (1)+(2) Nonce-Integration über `HttpContext.Items`/`AdditionalAttributes` mit exakten Reexecution-Nachweisen; (3)+(4) Style-Klassifikation liegt vor, Vollmigration ist im Issue-Rahmen begründet ausgeschlossen, `'unsafe-hashes'` verworfen; (5) Browsermatrix = Chromium/Edge für alle CSP-Smoke-Flows plus Firefox/WebKit für Login/Start/Modulimport; (6) Dokumentationsort = neuer Record unter `Docs/maintenance/` plus Verweis in `business-rules.md`.
