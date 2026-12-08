# Security-Decision-Record: CSP-Härtung gegen Inline-Scripts

**Status:** verbindlich ab Issue #653
**Datum:** 2026-12-06
**Verantwortlichkeit:** Produktverantwortliche:r FinanceManager zusammen mit den jeweiligen Maintainer:innen von `FinanceManager.Web`; Änderungen an dieser Richtlinie erfordern einen dokumentierten Security-Review.
**Neubewertung:** spätestens **2027-06-06** (ISO-Datum); eine frühere Neubewertung ist erforderlich, wenn Issue #672 abgeschlossen wird, das LoadingBar-Paket ersetzt wird oder neue browserseitige CSP-Anforderungen entstehen.

## Entscheidung

Die globale Content Security Policy der interaktiven FinanceManager-Oberfläche lautet:

```text
default-src 'self';
script-src 'self' 'nonce-{response-nonce}';
style-src 'self' 'unsafe-inline';
img-src 'self' data:;
font-src 'self' data:;
connect-src 'self' ws: wss:;
object-src 'none';
base-uri 'self';
frame-ancestors 'self';
form-action 'self'
```

Die tatsächliche Header-Zeile ist eine einzelne, semikolonseparierte Policy; `{response-nonce}` steht hier platzhalterisch für den jeweils response-lokalen Wert.

`script-src` enthält damit **kein** `'unsafe-inline'` mehr. Die einzige verbleibende produktive Inline-JavaScript-Fläche ist die von Blazor serverseitig gerenderte Importmap. Sie wird ausschließlich über die kryptografische Nonce derselben HTTP-Response autorisiert.

`style-src 'unsafe-inline'` bleibt ausnahmsweise und zeitlich begrenzt bestehen. Das ist keine Zielarchitektur, sondern eine risikobewusste Übergangsentscheidung. Das Folge-Issue für die vollständige Entfernung ist [martin-stromberg/FinanceManager#672](https://github.com/martin-stromberg/FinanceManager/issues/672).

## Nonce-Lebenszyklus

1. Die Security-Header-Middleware erzeugt beim Eintritt in die Pipeline eine Nonce über `CspNonce.GetOrCreate(HttpContext)` oder übernimmt die bereits vorhandene Nonce desselben `HttpContext`.
2. `CspNonce` erzeugt 128 Bit kryptografischen Zufall und kodiert ihn als Base64.
3. Der Wert wird in `HttpContext.Items` abgelegt und ist damit an genau einen eingehenden Request bzw. genau eine Response gebunden.
4. `App.razor` liest denselben Wert erneut über `CspNonce.GetOrCreate(HttpContext)` und rendert ihn als `nonce`-Attribut der Importmap.
5. Die Security-Header-Middleware setzt im `OnStarting`-Callback denselben Wert in `script-src 'nonce-…'`. Dadurch kann Blazor seine eigene zusätzliche CSP nicht als zweite, konkurrierende Header-Zeile durchschleifen; die finale Middleware-Zuweisung ersetzt sie.
6. Aufeinanderfolgende Responses erhalten neue, voneinander unabhängige Nonces. Es gibt keinen response- oder nutzerübergreifenden Wiederverwendungspfad.

### Base64- und Razor-Encoding-Randbedingung

Razors HTML-Attributencoder kodiert `+` und `/` in Attributwerten als Character References. Ein beliebiger Base64-Nonce könnte daher im rohen HTML anders aussehen als im CSP-Header. Damit Header-Bytes und HTML-Bytes exakt übereinstimmen, verwirft `CspNonce` Zufallswerte mit diesen beiden Alphabetzeichen und zieht erneut Zufall. Die Nonce bleibt die Base64-Kodierung von 16 Zufallsbytes; die kleine Reduktion des effektiven Auswahlraums ist bei 128 Bit Ausgangslänge nicht sicherheitsrelevant. Browser verbergen Nonce-Attribute außerdem in der DOM-Serialisierung; E2E-Vergleiche müssen daher den rohen Response-Body lesen, nicht `page.content()`.

## Exception-Reexecution und Caching

Der Produktivfehlerpfad verwendet `UseExceptionHandler("/Error", createScopeForErrors: true)`. Die Reexecution läuft im selben `HttpContext`; deshalb bleibt die bereits vor der Ausnahme erzeugte Nonce in `HttpContext.Items` erhalten und wird nicht rotiert. Das ist erforderlich und sicher: Eine neue Nonce in der Fehler-Reexecution würde zwar ebenfalls intern kohärent sein, aber der Nachweis der tatsächlichen Pipeline wäre schwächer, und ein versehentlicher Wechsel in einen anderen Request-Kontext würde nicht auffallen.

Die test-only Probe `CspReexecutionProbeMiddleware` ist ausschließlich über `Testing:CspReexecutionProbeEnabled` aktivierbar und im Produktivdefault nicht registriert. Sie wirft nach Erzeugung einer Nonce absichtlich eine Ausnahme und stellt die Original-Nonce über einen diagnostischen Testheader bereit.

Nonce-tragende HTML-Responses bleiben uncacheable (`Cache-Control: no-store, no-cache`, `Pragma: no-cache`). Diese Bedingung ist sicherheitsrelevant, weil ein zwischengespeichertes HTML-Dokument eine alte Nonce erneut ausliefern könnte. Reverse-Proxy- oder Browser-Caches dürfen diese Responses nicht als wiederverwendbare HTML-Dokumente behandeln.

## Warum `'unsafe-inline'` bei Scripts entfernt wurde

Konkretes Angriffsszenario: Eine noch unentdeckte HTML-Injection- oder XSS-Lücke schreibt ein nonce-loses `<script>`-Element oder ein Inline-Eventhandler-Attribut in die Seite. Unter der früheren Policy mit `script-src 'unsafe-inline'` hätte der Browser dieses JavaScript ausgeführt; Angreifer:innen hätten damit im Sitzungskontext Aktionen auslösen, Eingaben ausspähen oder Blazor-/Fetch-Aufrufe manipulieren können.

Mit der finalen Policy werden nonce-lose Inline-Scripts und Inline-Eventhandler auch dann blockiert, wenn sie erfolgreich ins DOM injiziert werden. Der automatisierte Negativnachweis fügt ein solches Script ein und prüft, dass sein Marker nicht gesetzt wird und der Browser eine CSP-Verletzung meldet.

Die Nonce schützt nicht gegen jedes XSS-Szenario. Wenn Angreifer:innen serverseitig vollständige, korrekt genoncete Markup-Ausgabe kontrollieren oder bereits lesend auf die rohe Response zugreifen können, sinkt der Schutzwert. Die CSP ist deshalb eine Tiefenverteidigung und ersetzt weder Output-Encoding noch Eingabevalidierung oder die Beseitigung von Injection-Lücken.

## Verbleibende Ausnahme: Inline-Styles

### Befund

Die Inventur `Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri/inventory/inline-artefakte.md` identifiziert **825 serverseitige Inline-Style-Vorkommen in 65 Dateien**. Die automatische Ratchet-Baseline `FinanceManager.Tests/Web/Security/csp-inline-style-baseline.json` zählt bewusst rohe, reproduzierbare Regex-Treffer und kann deshalb von der semantischen Inventurzahl abweichen; sie ist dennoch verbindlich, weil sie jede Zunahme zuverlässig verhindert.

### Restrisiko

`style-src 'unsafe-inline'` erlaubt weiterhin Inline-CSS. Moderne Browser führen JavaScript in CSS nicht mehr direkt aus, dennoch verbleiben Risiken wie UI-Redressing, Verdecken sicherheitsrelevanter Hinweise, Exodus-of-data über von CSS ausgelöste externe Ressourcenanfragen oder gezielte Veränderung sichtbarer Bedienelemente. Die Policy begrenzt externe Ressourcen zusätzlich über `img-src`, `font-src` und `connect-src`; `object-src 'none'` und `base-uri 'self'` reduzieren weitere Missbrauchswege.

### Mitigationen

- Inline-Scripts und Inline-Eventhandler sind vollständig verboten und statisch wie browserseitig abgesichert.
- `CspInlineArtifactGuardTests` lehnen neue Inline-Scripts, `<style>`-Elemente und JavaScript-Eventhandler ab.
- Dieselbe Testsuite enthält einen Style-Ratchet: bestehende Inline-Style-Zahlen dürfen sinken, aber nicht steigen; neue Dateien mit Inline-Styles schlagen fehl.
- Inline-Styles sind ausschließlich serverseitig gerenderte Bestandsartefakte; clientseitig injizierte Scripts bleiben blockiert.
- Die Hilfe-Surface behält ihre strengere, noncefreie Policy `script-src 'self'; style-src 'self'` und ist von der Ausnahme nicht betroffen.
- Issue #672 ist der verbindliche Abbau-Backlog.

## Style-Backlog und LoadingBar-Blocker

Der Abbau ist nicht Bestandteil von Issue #653, weil er mehr als eine mechanische Ersetzung ist:

1. Das externe `msTools.Web.Blazor`-LoadingBar-Paket rendert bzw. konfiguriert Darstellung teilweise über mechanismen, die derzeit unter einem strengen `style-src` nicht ohne Paketfix oder Ersatz auskommen.
2. Die 825 inventarisierten Vorkommen verteilen sich auf große, fachlich unterschiedliche Komponentencluster. Größere Cluster liegen u. a. in `ReportDashboard.razor`, `McpAuditPanel.razor`, `BudgetReport.razor`, `McpRightsEditor.razor` und `McpApprovalsPanel.razor`.
3. RenderTree-Styles (`builder.AddAttribute(..., "style", ...)`) und in `AddMarkupContent` eingebettete Styles benötigen gesonderte Migrationen.
4. Dynamische Breiten, Positionen, Fortschrittswerte und Farben müssen auf CSS-Custom-Properties, vordefinierte Klassen oder nicht-inline generierte Stylesheets umgestellt werden, ohne Visualisierungen unleserlich zu machen.

Issue #672 enthält die verbindlichen Schritte Paketfix/-ersatz, clusterweise Migration, dynamische Mechanismen, Ratchet-Reduktion und finale Entfernung von `style-src 'unsafe-inline'`.

## Browsermatrix- und Testnachweis

Die Implementierung ist durch mehrere Ebenen abgesichert:

- `CspNonceTests`: Länge, Base64-Form, Alphabet-Einschränkung, Wiederverwendung innerhalb eines `HttpContext` und Rotation über Kontexte.
- `SecurityHeadersTests`: exakte Direktiven, kein `'unsafe-inline'` in `script-src`, genau eine Nonce-Quelle, zeitlich begrenzte Style-Ausnahme und Unverändertheit der übrigen Security-Header.
- `CspRenderTests`: genau ein CSP-Header, bytidentischer Nonce-Vergleich zwischen Header und rohem HTML, Rotation aufeinanderfolgender Responses, Cachevermeidung sowie Produktiv-Reexecution über `/Error`.
- `HelpSecurityMiddlewareTests`: die statische Hilfe behält ihre strengere Policy ohne Nonce und ohne `'unsafe-inline'`.
- `CspInlineArtifactGuardTests`: statischer Guard gegen neue Inline-Scripts/Eventhandler und Ratchet für Inline-Styles.
- `CspHardeningPlaywrightTests`: Login über die reale UI, Startseite/KPI, Listen- und Detailnavigation, Kontoanlage über die UI sowie Report-Dashboard/Ribbon/Filteroverlay ohne CSP-Verletzung in Chromium/Edge, Firefox und WebKit.
- Dedizierter Negativ-E2E: ein injiziertes nonce-loses Inline-Script wird blockiert und setzt seinen Ausführungsmarker nicht.
- `CspProductionReexecutionPlaywrightTests`: produktionsnahe Exception-Reexecution behält Original-, Header- und HTML-Nonce konsistent und blockiert die Importmap nicht.

Die Chromium/Edge-Ausführung nutzt den projektübergreifenden Standardkanal `PLAYWRIGHT_BROWSER_CHANNEL` mit Default `msedge`; Firefox und WebKit laufen über die entsprechenden Playwright-Engines. Die Firefox-/WebKit-Matrix deckt denselben Smoke-Flow ab und damit insbesondere Login, Start und Modulimport über die genoncete Importmap.

## Betriebsregeln

- Neue serverseitige Inline-Scripts, `<script>` ohne `src`, `<style>`-Elemente und JavaScript-Eventhandler sind unzulässig.
- Die Security-Headers-Policy darf `'unsafe-inline'` für `script-src` nicht wieder einführen.
- Nonces dürfen nicht statisch, konfigurierbar, nutzerübergreifend oder responseübergreifend werden.
- Jede neue HTML-Oberfläche muss denselben `HttpContext.Items`-Mechanismus verwenden; parallele Nonce-Generatoren sind unzulässig.
- HTML-Responses dürfen nicht cachebar gemacht werden, solange sie Nonces enthalten.
- Neue Inline-Styles sind nur dann zulässig, wenn gleichzeitig eine begründete Senkung an anderer Stelle erfolgt und die Ratchet-Baseline aktualisiert wird; der Normalfall ist `assert`-bar verboten bzw. CSS-Klassenmigration.
- Änderungen am LoadingBar-Paket oder dessen Ersatz müssen Issue #672 berücksichtigen.
