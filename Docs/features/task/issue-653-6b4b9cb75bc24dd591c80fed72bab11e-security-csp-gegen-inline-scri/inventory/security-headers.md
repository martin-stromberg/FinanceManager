# Inventar: Security-Header, CSP und Middleware-Pipeline

Stand der Inventarisierung: Branch `task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri`, Commit-Basis `527aaaf781d61a88420700bb7c82b80b93d5a912`. Es wurde kein Produktcode geändert.

## 1. Globale Policy

`FinanceManager.Web/Services/SecurityHeadersPolicy.cs` ist die einzige zentrale Definition der globalen CSP:

- `ContentSecurityPolicy` ist eine **Konstante** (`SecurityHeadersPolicy.cs:13-14`):
  `default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self' ws: wss:; object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'`
- Der Kommentar (`SecurityHeadersPolicy.cs:8-12`) begründet `'unsafe-inline'` bereits mit „Blazor import map and component markup“ und dokumentiert zugleich den bewussten Verzicht auf `upgrade-insecure-requests`.
- `Apply` setzt zusätzlich (`SecurityHeadersPolicy.cs:32-40`):
  - `X-Content-Type-Options: nosniff`
  - `Referrer-Policy: strict-origin-when-cross-origin`
  - `X-Frame-Options: SAMEORIGIN`
  - `Permissions-Policy: accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()`
  - `Content-Security-Policy` mit der Konstanten oben.

Konsequenz für die spätere Umsetzung: Es gibt derzeit **keinen Erweiterungspunkt für responseabhängige CSP-Werte**. Eine Nonce kann nicht allein in `App.razor` ergänzt werden; Header-Erzeugung und Render-Kontext müssen denselben Wert je Response verwenden.

## 2. Hilfe-CSP als bestehende Schutzgrenze

`FinanceManager.Web/Services/Help/HelpSecurityPolicy.cs` definiert eine strengere Hilfe-CSP (`HelpSecurityPolicy.cs:11-12`):

`default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self' ws: wss:; object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'`

Die Hilfepfaderkennung umfasst `/help` und `/api/help` (`HelpSecurityPolicy.cs:19-23`). Statische Hilfedateien werden über eine Dateiendung unter `/help` erkannt (`HelpSecurityPolicy.cs:30-39`) und zusätzlich gegen das Integritätsmanifest geprüft.

Diese Policy enthält bereits heute weder `script-src 'unsafe-inline'` noch `style-src 'unsafe-inline'`. Sie ist ausdrücklich Scope-Ausschluss und darf nicht aufgeweicht werden.

## 3. Middleware-Reihenfolge und Header-Anwendung

Die relevante Pipeline steht in `FinanceManager.Web/ProgramExtensions.cs`, `ConfigureMiddleware` ab Zeile 626:

1. Optional `UsePathBase` plus explizitem `UseRouting` für Reverse-Proxy-Unterordner (`ProgramExtensions.cs:634-645`).
2. Forwarded Headers nur von vertrauenswürdigen Proxys/Netzen (`ProgramExtensions.cs:647-689`).
3. Request-Logging, IP-Block, Rate-Limiting (`ProgramExtensions.cs:690-692`).
4. HTTPS-Redirection außer im speziellen E2E-Development-Fall (`ProgramExtensions.cs:704-707`).
5. Produktiv `UseExceptionHandler("/Error", createScopeForErrors: true)` und `UseHsts`; in Development `UseDeveloperExceptionPage` (`ProgramExtensions.cs:709-720`).
6. E2E-Fehlerinjektion für einen bestimmten API-Endpunkt (`ProgramExtensions.cs:722-738`).
7. Security-Header-Middleware (`ProgramExtensions.cs:740-759`): Sie registriert `Response.OnStarting`, ruft dort `SecurityHeadersPolicy.Apply` auf und ersetzt anschließend bei Hilfepfaden die CSP durch `HelpSecurityPolicy.ContentSecurityPolicy`.
8. Integritätsguard für statische Hilfedateien (`ProgramExtensions.cs:761-783`).
9. `UseStaticFiles` (`ProgramExtensions.cs:785-799`).
10. Authentication, Authorization, Antiforgery, `CookieCsrfProtectionMiddleware` (`ProgramExtensions.cs:801-804`).
11. Request-Localization und JWT-Refresh (`ProgramExtensions.cs:806-810`).
12. `AuthenticationRedirectMiddleware` (`ProgramExtensions.cs:812-815`).
13. `MapStaticAssets()` (`ProgramExtensions.cs:817-818`).
14. `MapRazorComponents<App>().AddInteractiveServerRenderMode()` (`ProgramExtensions.cs:820-821`).
15. Antiforgery-Token-Endpoint, Controller und MCP-Endpunkte (`ProgramExtensions.cs:827-836`).

Der Kommentar im Header-Block (`ProgramExtensions.cs:742-745`) ist wichtig: Blazor Server ergänzt bei interaktiv prerenderten Seiten selbst einen `frame-ancestors 'self'`-CSP-Wert. Durch das späte Schreiben in `OnStarting` wird dieser Wert ersetzt statt einen zweiten CSP-Header zu erzeugen. Die gemessenen Responses enthalten auch tatsächlich nur jeweils einen CSP-Header.

## 4. Fehler- und Reexecution-Pfade

- Produktiv: `UseExceptionHandler("/Error", createScopeForErrors: true)` (`ProgramExtensions.cs:709-713`). Der Exception-Handler führt die Pipeline für `/Error` erneut im selben `HttpContext`/derselben Response aus.
- Ein `UseStatusCodePagesWithReExecute` ist im Repository nicht vorhanden. Das wurde sowohl durch Volltextsuche als auch durch den Runtime-Probe bestätigt: Ein nicht gemapptes Objekt `/missing-inventory-probe` liefert 404 mit leerem Body, aber dennoch mit globaler CSP.
- `FinanceManager.Web/Components/Pages/Error.razor` ist eine einfache Fehlerseite ohne `<script>`, ohne `<style>` und ohne `style`-Attribute (`Error.razor:1-35`). Sie erbt aber die Root-`App.razor`; deshalb sind Importmap, LoadingBar und globale Script-/Stylesheet-Einbindungen auch für den Exception-Reexecution-Pfad relevant.
- Development nutzt die Developer Exception Page statt `/Error`; diese Framework-Fehlerseite ist nicht Teil der produktiven Blazor-Surface und wurde nicht als Zielbild inventarisiert.

Für eine zukünftige Nonce ist der zentrale Punkt: Bei Exception-Reexecution bleibt derselbe `HttpContext` erhalten. Ein in `HttpContext.Items` erzeugter und wiederverwendeter Wert wäre daher grundsätzlich stabil; ein bei jedem Zugriff neu erzeugter Wert wäre es nicht. Das ist bisher eine Pipeline-Schlussfolgerung, noch kein Implementierungsnachweis.

## 5. Gemessene Response-Header

Der verbindliche HTML-/Header-Probe liegt unter [../inventory/test-results/rendered-html/](test-results/rendered-html/) und wurde mit dem unveränderten Testhost der Integrationstests erzeugt. Zusammenfassung in `rendered-html-analysis.json`.

### Normale Blazor-Surface `/login`

Sowohl Development als auch Production liefern:

```text
Content-Security-Policy: default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self' ws: wss:; object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'
blazor-enhanced-nav: allow
X-Frame-Options: SAMEORIGIN
X-Content-Type-Options: nosniff
Referrer-Policy: strict-origin-when-cross-origin
Permissions-Policy: accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()
```

`upgrade-insecure-requests` ist nicht enthalten.

### Hilfe `/help`

Sowohl Development als auch Production liefern:

```text
Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self' ws: wss:; object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'
```

`font-src` fehlt hier bewusst; die Hilfe-CSP ist insgesamt restriktiver und bleibt unverändert.

### Nicht gefundene Nicht-Hilfe-Route `/missing-inventory-probe`

- Status 404, leerer Body.
- Die globale CSP inklusive `'unsafe-inline'` wird trotzdem gesetzt.
- Es gibt keine Statuscode-Reexecution in eine Blazor-Fehlerseite.

## 6. Bewertung als Inventarbefund

| Thema | Befund |
|---|---|
| Aktuelle globale CSP | Pauschal inline-offen für Scripts und Styles. |
| Hilfe-CSP | Bereits streng, muss unverändert bleiben. |
| Header-Anwendung | Zentral, spät in `OnStarting`, überschreibt Blazor-Zusatz-CSP bewusst. |
| Responseabhängige Werte | Nicht vorhanden; Nonce benötigt neuen Erweiterungspunkt. |
| Fehlerseite | Produktiv `/Error` per ExceptionHandler; keine Statuscodepages-Reexecution. |
| LAN-/HTTP-Bedingung | `upgrade-insecure-requests` fehlt bewusst und ist durch Tests gepinnt. |
| Hilfe-Integrität | Manifest-geschützte statische Assets; unabhängige, bestehende Schutzgrenze. |
