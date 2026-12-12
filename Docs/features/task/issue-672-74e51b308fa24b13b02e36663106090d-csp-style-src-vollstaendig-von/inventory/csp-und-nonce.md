# CSP-Stand und Ergebnis aus Issue #653

## 1. Aktueller erzwungener CSP-Stand

Zentrale Stelle: `FinanceManager.Web/Services/SecurityHeadersPolicy.cs:18-22`.

```text
default-src 'self';
script-src 'self' 'nonce-{nonce}';
style-src 'self' 'unsafe-inline';
img-src 'self' data:;
font-src 'self' data:;
connect-src 'self' ws: wss:;
object-src 'none';
base-uri 'self';
frame-ancestors 'self';
form-action 'self'
```

Die tatsächliche Implementierung erzeugt die Policy als eine einzeilige, semikolonseparierte Zeichenkette in `BuildContentSecurityPolicy` (`SecurityHeadersPolicy.cs:21`). `{nonce}` ist hier platzhalterisch für den response-lokalen Wert.

Weitere Header in `Apply` (`SecurityHeadersPolicy.cs:47-70`):

- `X-Content-Type-Options: nosniff`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `X-Frame-Options: SAMEORIGIN`
- `Permissions-Policy` mit deaktivierten Features `accelerometer`, `camera`, `geolocation`, `gyroscope`, `magnetometer`, `microphone`, `payment`, `usb`
- für nonce-tragende HTML-Responses: `Cache-Control: no-store, no-cache, max-age=0` und `Pragma: no-cache`

Die XML-Dokumentation in `SecurityHeadersPolicy.cs:9-14` beschreibt Inline-Styles ausdrücklich als befristete Ausnahme wegen des LoadingBar-Pakets und der noch offenen Komponentenmigration. `upgrade-insecure-requests` ist bewusst nicht enthalten, damit lokaler Plain-HTTP-/LAN-Zugriff weiter funktioniert.

## 2. Hilfe-Surface

Die Hilfe ist bereits strenger und noncefrei: `script-src 'self'; style-src 'self'`. Die Security-Header-Middleware ersetzt die CSP auf Hilfe-Pfaden durch `HelpSecurityPolicy.ContentSecurityPolicy` (`FinanceManager.Web/Extensions/MiddlewarePipelineExtensions.cs:237-245`). Diese Oberfläche belegt nicht, dass die normale interaktive Blazor-Surface bereits ohne Style-Ausnahme läuft.

## 3. Nonce-/Script-Ergebnis aus #653

Issue #653 ist im untersuchten Branch enthalten (`abe481e8` ist Vorfahre von HEAD). Der erreichte Stand ist produktiv vorhanden und wird zusätzlich in `Docs/maintenance/security-csp-inline-decision.md` dokumentiert.

### Nonce-Erzeugung und -Lebenszyklus

`FinanceManager.Web/Services/CspNonce.cs`:

- 128 Bit kryptografischer Zufall (`NonceByteCount = 16`, Zeilen 12, 34)
- Base64-Kodierung (Zeile 35)
- Werte mit `+` oder `/` werden verworfen und neu gezogen (Zeilen 31-37), damit Razors Attributencoding die rohe HTML-Form nicht gegenüber dem Header verändert (Kommentar Zeilen 39-42)
- Speicherung in `HttpContext.Items` (Zeile 43)
- Wiederverwendung innerhalb desselben Requests (Zeilen 26-29), insbesondere bei Exception-Reexecution
- `TryGet` für nicht-invasive Diagnostik (Zeilen 54-60)

### Middleware und Rendering

- Die Security-Header-Middleware erzeugt bzw. übernimmt die Nonce beim Pipeline-Eintritt (`MiddlewarePipelineExtensions.cs:229`).
- Im einmalig registrierten `OnStarting`-Callback wird dieselbe Nonce gelesen und an `SecurityHeadersPolicy.Apply` übergeben (`MiddlewarePipelineExtensions.cs:231-242`).
- `FinanceManager.Web/Components/App.razor` liest die Nonce in `OnInitializedAsync` aus demselben `HttpContext` (`App.razor:131`) und rendert `<ImportMap nonce="@_cspNonce" />` nur für die Nicht-Hilfe-Surface (`App.razor:70-73`).
- Externe Scripte bleiben `js/financeManager.js`, `auth.js`, `scroll.js` und `_framework/blazor.web.js` (`App.razor:10`, `86-88`). Src-lose eigene Scriptelemente wurden im Razor-Scan nicht gefunden.

### Exception-Reexecution und Tests

- Die test-only `CspReexecutionProbeMiddleware` ist nur bei `Testing:CspReexecutionProbeEnabled=true` registriert (`MiddlewarePipelineExtensions.cs:254-260`).
- Produktiv ist sie standardmäßig nicht aktiv.
- Der Entscheidungsdokumentationsstand nennt folgende Nachweise als vorhanden (`Docs/maintenance/security-csp-inline-decision.md:90-103`):
  - `CspNonceTests`
  - `SecurityHeadersTests`
  - `CspRenderTests`
  - `HelpSecurityMiddlewareTests`
  - `CspInlineArtifactGuardTests`
  - `CspHardeningPlaywrightTests` in Chromium/Edge, Firefox und WebKit
  - Negativ-E2E für ein injiziertes nonce-loses Inline-Script
  - `CspProductionReexecutionPlaywrightTests`

Aktuell im Quellbestand nachweisbare Integrationstests:

- `SecurityHeadersTests.Responses_ScriptSrcHasNonceAndNoUnsafeInline` assertiert exakt `script-src 'self' 'nonce-…'` und kein `'unsafe-inline'` in dieser Direktive (`FinanceManager.Tests.Integration/SecurityHeadersTests.cs:38-50`).
- `SecurityHeadersTests.Responses_StyleSrcRetainsDocumentedUnsafeInline` pinnt derzeit `style-src 'self' 'unsafe-inline'` (`SecurityHeadersTests.cs:52-62`).
- `CspRenderTests` enthält Tests für genau einen CSP-Header, bytidentische Nonce, Rotation, no-store/no-cache, Nicht-HTML-Ausnahmen und Error-Reexecution (`FinanceManager.Tests.Integration/CspRenderTests.cs`, Testliste u. a. Zeilen 28, 40, 56, 74, 145, 174).

## 4. Abgeleitete Fakten für Issue #672

- `'unsafe-inline'` ist aktuell nur noch in `style-src` vorhanden; `script-src` enthält keine pauschale Inline-Ausnahme.
- Es gibt keine separate `style-src-attr`- oder `style-src-elem`-Direktive in der aktuellen Policy.
- Die Nonce-Infrastruktur deckt die Importmap ab, autorisiert aber keine Inline-Styles; `nonce` auf `<style>` wäre ein anderer Mechanismus und ist für die LoadingBar aktuell nicht verfügbar.
- Da nonce-tragende HTML-Responses uncacheable bleiben müssen, ist dieser Cache-Schutz bereits vorhanden und muss bei einer Style-Härtung nicht neu eingeführt werden.

## 5. Vergleich mit der #653-Inventur

Die #653-Inventur ist im aktuellen Tree nicht mehr als Dateiverzeichnis vorhanden, weil Lifecycle-Artefakte im Merge nicht dauerhaft eingecheckt wurden. Sie ist aber vollständig im Git-Objektstand vor dem Bereinigungscommit verfügbar, insbesondere über:

```bash
git show 4eea8bf0^:Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri/inventory/inline-artefakte.md
```

Die relevanten Produktdateien sind seit diesem Stand unverändert. Ein Vergleich von `4eea8bf0` mit HEAD für Guard, Baseline und den fünf Hauptclustern ergab keine Differenz. Die Zahlen wurden dennoch neu gezählt; siehe [guard-und-baseline.md](guard-und-baseline.md).
