# Security-Decision-Record: CSP-Härtung gegen Inline-Scripts und Inline-Styles

**Status:** verbindlich ab Issue #653; finaler Style-Entscheid ab Issue #672
**Datum:** 2026-12-06, Style-Finalisierung 2026-12-08
**Verantwortlichkeit:** Produktverantwortliche:r FinanceManager zusammen mit den jeweiligen Maintainer:innen von `FinanceManager.Web`; Änderungen an dieser Richtlinie erfordern einen dokumentierten Security-Review.
**Neubewertung:** spätestens **2027-06-06** (ISO-Datum); eine frühere Neubewertung ist erforderlich, wenn sich browserseitige CSP-Anforderungen ändern oder ein neuer Mechanismus Inline-Styles wieder benötigen würde.

## Entscheidung

Die globale Content Security Policy der interaktiven FinanceManager-Oberfläche lautet:

```text
default-src 'self';
script-src 'self' 'nonce-{response-nonce}';
style-src 'self';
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

`style-src` enthält ebenfalls **kein** `'unsafe-inline'` mehr. Inline-Styles werden weder über `style-src` noch über `style-src-attr`, pauschale Hashes oder `'unsafe-hashes'` wieder eingeführt. Produktive Darstellung kommt aus same-origin Stylesheets, vordefinierten Zustandsklassen und den browserverifizierten CSSOM-Wertsetzern der migrierten Komponenten.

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

## Finaler Style-Entscheid und Migrationsmechanismen

### Entscheidung

Die frühere, aus Issue #653 dokumentierte Übergangsausnahme `style-src 'unsafe-inline'` ist mit Issue #672 vollständig entfallen. Die finale Policy erlaubt Stylesheets nur noch von derselben Origin. Inline-`style`-Attribute und serverseitig gerenderte `<style>`-Elemente sind in der normalen interaktiven Surface nicht mehr zulässig.

### Migrierte Mechanismen

1. Statische Inline-Styles wurden in benannte CSS-Klassen in komponentennahen Stylesheets überführt.
2. Diskrete Zustände und Varianten werden über Modifier- oder Zustandsklassen gesteuert.
3. Kontinuierlich dynamische Breiten, Positionen und prozentuale Visualisierungswerte werden nicht als Inline-`style`-Attribut gerendert. Sie laufen über die zentrale, validierende CSSOM-Brücke `fm-css-vars.js` und serverseitig ausgegebene `data-fm-*`-Wertattribute. Die Brücke begrenzt Werte auf definierte Zahlen-, Prozent- oder Tokenformen und verhindert CSS-Injection.
4. Die lokale LoadingBar ersetzt das frühere externe Paket und setzt ihre zufällige Akzentfarbe ausschließlich über die im Guard hash-registrierte CSSOM-Zeile; Breite, Höhe, Position und Animation kommen aus dem externen Stylesheet.
5. Die Blazor-Reconnect-Anzeige verwendet den frameworkseitigen benutzerdefinierten Anzeigepfad (`#components-reconnect-modal`). Dadurch erzeugt das Framework keinen Shadow DOM mit dynamischem `<style>`-Element. Sichtbarkeit, Retry, Resume und Reload werden über externe CSS-/JS-Dateien gesteuert.
6. Die vier verbleibenden `style`-Treffer in `BudgetReportExportService.cs` sind keine Browser-Styles, sondern OpenXML-Spreadsheet-Artefakte. Sie sind hashgenau als Nicht-Browser-Ausnahme registriert; jede Änderung oder Erweiterung schlägt fehl.

### Restrisiko und Schutzgrenzen

Durch den Wegfall von Inline-CSS entfallen die früher dokumentierten Risiken wie UI-Redressing oder das Verdecken sicherheitsrelevanter Hinweise über injizierte Style-Attribute. CSSOM-Schreibzugriffe bestehender JavaScript-Module bleiben technisch möglich, sind aber auf zwei hashgenau registrierte Zeilen und die zentrale Whitelist-Brücke begrenzt. Neue direkte Style-Schreibzugriffe, dynamische `<style>`-Elemente, `cssText`, `setAttribute('style')` und `insertRule`/`addRule` werden statisch blockiert.

Die CSP bleibt Tiefenverteidigung und ersetzt weiterhin weder Output-Encoding noch Eingabevalidierung oder die Beseitigung von Injection-Lücken.

## Browsermatrix- und Testnachweis

Die Implementierung ist durch mehrere Ebenen abgesichert:

- `CspNonceTests`: Länge, Base64-Form, Alphabet-Einschränkung, Wiederverwendung innerhalb eines `HttpContext` und Rotation über Kontexte.
- `SecurityHeadersTests`: exakte Direktiven, kein `'unsafe-inline'` in `script-src` oder `style-src`, kein `style-src-attr`/`'unsafe-hashes'`, genau eine Nonce-Quelle und Unverändertheit der übrigen Security-Header.
- `CspRenderTests`: genau ein CSP-Header, bytidentischer Nonce-Vergleich zwischen Header und rohem HTML, Rotation aufeinanderfolgender Responses, Cachevermeidung sowie Produktiv-Reexecution über `/Error`.
- `HelpSecurityMiddlewareTests`: die statische Hilfe behält ihre strengere Policy ohne Nonce und ohne `'unsafe-inline'`.
- `CspInlineArtifactGuardTests`: statischer Guard gegen neue Inline-Scripts/Eventhandler sowie eine leere Null-Baseline für produktive Inline-Style-Artefakte; jede neue Datei oder jeder neue direkte JS-Style-Schreibzugriff schlägt fehl.
- `CspHardeningPlaywrightTests`: Login über die reale UI, Startseite/KPI, Listen- und Detailnavigation, Kontoanlage über die UI sowie Report-Dashboard/Ribbon/Filteroverlay ohne CSP-Verletzung in Chromium/Edge, Firefox und WebKit.
- `ReconnectModalPlaywrightTests`: kontrollierte Circuit-Trennung und Wiederherstellung in Chromium/Edge, Firefox und WebKit sowie der blockierende Fehlerzustand ohne frameworkerzeugte `<style>`-Elemente, Shadow-DOM-Reconnect-UI oder Inline-`style`-Attribute.
- Visuelle Baseline-/Post-Migration-Vergleiche derselben Routen in allen drei Browserfamilien dokumentieren unbeabsichtigte Layoutabweichungen bzw. bewusst bereinigte Unterschiede.
- Dedizierter Negativ-E2E: ein injiziertes nonce-loses Inline-Script wird blockiert und setzt seinen Ausführungsmarker nicht.
- `CspProductionReexecutionPlaywrightTests`: produktionsnahe Exception-Reexecution behält Original-, Header- und HTML-Nonce konsistent und blockiert die Importmap nicht.

Die Chromium/Edge-Ausführung nutzt den projektübergreifenden Standardkanal `PLAYWRIGHT_BROWSER_CHANNEL` mit Default `msedge`; Firefox und WebKit laufen über die entsprechenden Playwright-Engines. Die Firefox-/WebKit-Matrix deckt denselben Smoke-Flow ab und damit insbesondere Login, Start und Modulimport über die genoncete Importmap.

## Betriebsregeln

- Neue serverseitige Inline-Scripts, `<script>` ohne `src`, `<style>`-Elemente, Inline-`style`-Attribute und JavaScript-Eventhandler sind unzulässig.
- Die Security-Headers-Policy darf `'unsafe-inline'` weder für `script-src` noch für `style-src` wieder einführen; `style-src-attr` und `'unsafe-hashes'` sind ebenfalls unzulässig.
- Nonces dürfen nicht statisch, konfigurierbar, nutzerübergreifend oder responseübergreifend werden.
- Jede neue HTML-Oberfläche muss denselben `HttpContext.Items`-Mechanismus verwenden; parallele Nonce-Generatoren sind unzulässig.
- HTML-Responses dürfen nicht cachebar gemacht werden, solange sie Nonces enthalten.
- Dynamische Werte dürfen nur über die zentrale validierende CSSOM-Brücke oder eine ebenso streng geprüfte, browserseitig nachgewiesene Alternative gesetzt werden.
- Änderungen an LoadingBar, Reconnect-UI oder dynamischen Visualisierungen müssen den Nullbestand der Guards und die Browsermatrix erneut nachweisen.
