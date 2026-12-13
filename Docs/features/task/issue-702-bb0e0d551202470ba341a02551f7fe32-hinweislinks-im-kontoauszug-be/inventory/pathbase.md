# PathBase-Mechanik in Anwendung und Test-Setup

## 1. Serverseitige Konfiguration

`FinanceManager.Web/Extensions/MiddlewarePipelineExtensions.cs`:

- Zeile 66: `app.UsePathBaseRouting()` in der Middleware-Pipeline.
- Zeile 74–91 (`UsePathBaseRouting`): liest Konfigurationsschlüssel `PathBase`; bei gesetztem Wert `app.UsePathBase(pathBase)`. Kommentar dokumentiert den anschließenden Routing-Fix (#612): da `UsePathBase` das Präfix strippt, muss Endpoint-Matching den gestrippten Pfad sehen — sonst 405 auf `POST /{pathBase}/_blazor/negotiate` (toter Blazor-Circuit).
- Deployment-Doku: `Docs/development.md` (Zeilen ~99–123) beschreibt `ReverseProxy:KnownProxies`/`KnownNetworks`, Forwarded-Headers und die interne API-Adressierung hinter TLS-terminierenden Proxys. Der `PathBase`-Konfigurationsschlüssel selbst wird dort nicht gesondert tabelliert — er ist in `PathBaseWebAppFixture` und den Auth-/HttpClient-Codestellen dokumentiert.

## 2. `<base href>`-Erzeugung

`FinanceManager.Web/Components/App.razor:7`:

```html
<base href="@((HttpContext?.Request.PathBase.Value ?? string.Empty) + "/")" />
```

- Dynamisch pro Request: bei Root-Hosting `/`, unter Präfix `/finance/`.
- Alle **relativen** URLs im Dokument (href/src/fetch ohne führenden Slash) löst der Browser gegen diese Basis auf → sie bleiben im Präfix.
- Root-absolute URLs (`/list/…`) ignorieren `<base href>` vollständig und zielen auf die Domain-Wurzel — genau der Fehler.

## 3. Korrekte serverseitige Pfadkonstruktion

Ausnahmen, die explizit mit `Request.PathBase` bauen (erlaubt laut `AGENT.md`):

- `AuthenticationRedirectMiddleware.cs:57-58`: Redirect zu `{PathBase}/login?returnUrl={PathBase}{route}`; Kommentar verweist auf `CookieAuthenticationHandler.BuildRedirectUri` als Vorbild.
- `AuthController.cs:173`: `LocalRedirect(Request.PathBase + "/login")`.
- `InternalApiBaseAddressResolver.cs` (Zeilen 18/59/70/120-144): serverinterne API-Basisadresse inkl. `PathBase`-Suffix (`Path = …{pathBase}/`), prozessstabil aufgelöst.
- `HttpClientExtensions.cs:104-114`: serverseitiger API-Client bezieht `PathBase` aus Konfiguration bzw. Request.
- `FmAdminBackupsTool.cs:390`: absolute Download-URL mit `PathBase`.

## 4. Clientseitige Pfadbehandlung

- `MainLayout.razor:233-234`: `ToBaseRelativePath` strippt Scheme+Host+PathBase und liefert Pfade **ohne** führenden Slash (`list/accounts`) — Konvention für interne Ziele und `back`-Parameter.
- `ValidationResultPanel.razor:80` nutzt denselben Mechanismus für den `back`-Wert.
- `AuthReturnUrl.cs:82` (Kommentar): der returnUrl-Aufbau muss mit und ohne Präfix korrekt auflösen; `returnUrl` trägt den Präfix (`/finance/list/accounts`), weil die Force-Load-Navigation nach dem Login gegen die Domain-Wurzel auflöst (belegt durch E2E-Test, s. u.).
- `AuthRedirect.razor:85`: Kommentar zur Präfix-Problematik beim clientseitigen Redirect.

## 5. Reverse-Proxy-/Test-Setup

E2E-Infrastruktur (`FinanceManager.Tests.E2E/Infrastructure`):

| Fixture/Helfer | Zweck |
|---|---|
| `PathBaseWebAppFixture.cs` | Isolierter Server mit `PathBase=/finance` (Konstante `PathBasePrefix`, Zeile 11); eigene SQLite-DB; `CreateSessionAsync`, Server-Log-Diagnosehilfen. Collection `PathBaseCollection` (`DisableParallelization`). |
| `ReverseProxyWebAppFixture.cs` + `ReverseProxyForwarder.cs` | Echter vorgeschalteter Forwarder-Prozess, der den Reverse-Proxy simuliert (für Login-Handoff-Szenarien). |
| `HairpinRedirectWebAppFixture.cs` | Hairpin/Redirect-Topologie. |
| `PlaywrightWebAppFixture.cs` | Basis-Fixture (konfigurierbar über Dictionary, Zeile 256: `Screenshots = true` in den Playwright-Optionen-Kontext). |
| `PlaywrightBrowserSession.cs` | Session-Wrapper: captured bei Dispose automatisch Screenshot, HTML-Snapshot, Konsolen-/Seitenfehler und optional Trace als Artefakte. |

E2E-Tests mit PathBase-Bezug (`FinanceManager.Tests.E2E/Tests`):

- `Navigation/PathBaseSmokePlaywrightTests.cs` — zentrale Smoke-Suite (#612), s. Detailabschnitt in `tests.md`.
- `Auth/LoginHandoffPathBasePlaywrightTests.cs`, `Auth/LoginHandoffReverseProxyPlaywrightTests.cs`, `Auth/LoginHandoffHairpinPlaywrightTests.cs` — Redirect-/Handoff-Verhalten unter Präfix bzw. Proxy, mit Screenshot-Evidenz (`LoginHandoffDashboardEvidence`).

Unit-Tests mit PathBase-Bezug (`FinanceManager.Tests`):

- `Web/RazorRootAbsolutePathTests.cs` — statischer Guard (Details in `querschnitt.md`).
- `Infrastructure/Auth/AuthenticationRedirectMiddlewareTests.cs`, `Infrastructure/InternalApiBaseAddressResolverTests.cs`, `Infrastructure/Auth/InternalApiDiagnosticMarkerTests.cs`, `Web/AuthReturnUrlTests.cs` — Pfad-/Präfix-Logik isoliert.
- `Web/NavigationManagerExtensionsTests.cs` — relative Linkerzeugung der Navigationshilfen.
