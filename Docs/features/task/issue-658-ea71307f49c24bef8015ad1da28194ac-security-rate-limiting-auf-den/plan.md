# Umsetzungsplan: Security — Rate-Limiting auf den Login-Endpunkt (Issue #658)

## Übersicht

Der anonyme Endpunkt `POST /api/auth/login` erhält eine eigene, pro Client-IP partitionierte Fixed-Window-Policy `RateLimitPolicies.AuthLogin` mit den konfigurierbaren Startwerten 30 Requests je 30 Sekunden. Bei Überschreitung wird der Request bereits in der Rate-Limiting-Middleware mit HTTP 429 und einem standardisierten `ApiErrorDto` (`API_Auth` / `Err_LoginRateLimited`) abgelehnt, bevor Modellbindungsergebnisse ausgewertet, Passwortprüfung, Identity-Lockout oder IP-Fehlerzählung erreicht werden. Die Login-Seite macht diesen Fall über eine strukturierte Antwortauswertung in `auth.js` und einen neuen lokalisierten Inline-Fehlertext in `Login.razor` verständlich; Registrierung, User-Existence-Probe, Identity-Lockout und die persistente IP-Sperrlogik bleiben unverändert.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw. konkretisiert aus dem Abschnitt `Fachlicher Scope` der `requirement.md`:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein einzelner anonymer HTTP-Request an `POST /api/auth/login`, kontingentiert in einem Fixed Window pro ermittelter Quell-IP. Die Blazor-Seite `/login` ist nur die Oberfläche für die verständliche Darstellung des 429-Falls, nicht selbst der geschützte Endpunkt. Das Kontingent ist vollständig getrennt von `RateLimitPolicies.AuthSensitive` und `RateLimitPolicies.McpEndpoint`. |
| Auslösende Ereignisse | Absenden des Login-Formulars über `Login.razor`/`window.fmAuthLogin` sowie jeder direkte API-Aufruf von `POST /api/auth/login`. Jeder den Endpunkt betreffende eingehende Request verbraucht Kontingent, unabhängig davon, ob er später zu `200`, `401` oder `400` geführt hätte. |
| Erwartete Wirkung | Unterhalb des Limits bleibt das bisherige Verhalten unverändert (`200` bei gültiger Anmeldung, generisches `401` bei ungültiger Anmeldung, `400` bei ungültigem Modell). Oberhalb des Limits antwortet die Middleware mit `429 Too Many Requests` und JSON-`ApiErrorDto` (`origin=API_Auth`, `code=Err_LoginRateLimited`, Legacy-`error` mit demselben Code, generischer nicht enumerierender Message), ohne `AuthController.LoginAsync` und damit ohne `UserAuthService.LoginAsync` auszuführen. Die Login-UI zeigt eine eigene lokalisierte temporäre Meldung (de/en) und bleibt auf `/login`. |
| Umgang mit fehlenden Objekten | Es wird weder ein Benutzerkonto noch eine Sitzung vorausgesetzt oder erzeugt; Requests für unbekannte Benutzernamen zählen ebenfalls. Limiter-Partitionen sind nicht persistierte Laufzeitobjekte und werden nach Prozessneustart verworfen. Fehlt `HttpContext.Connection.RemoteIpAddress`, wird konsistent zur bestehenden Infrastruktur die Fallback-Partition `"unknown"` wiederverwendet. Reverse-Proxy-Deployments müssen die tatsächliche Client-IP über die bestehenden `ReverseProxy:KnownProxies`/`ReverseProxy:KnownNetworks`-Einstellungen vertrauenswürdig übergeben; fehlende oder ungültige Trust-Konfiguration erzeugt keine zusätzlichen Objekte, sondern belässt die vorhandene sichere Fallback-Semantik. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein Schutz gegen Password-Spraying oder Credential-Stuffing, das über viele verschiedene Quell-IPs verteilt wird | Im Scope ist „verteilt" ausdrücklich als Password-Spraying über viele Konten von derselben Quell-IP definiert; genau dieser Fall wird durch die IP-Partitionierung gebremst. Angriffe, die zusätzlich über viele Quell-IPs verteilt werden, erfordern andere oder ergänzende Mechanismen und sind nicht Teil dieser Maßnahme. | bestätigt (2026-12-08, Issue-Kommentar/Anwenderentscheidung) |
| 2 | Keine Änderung der `RateLimitPolicies.AuthSensitive`-Kontingente für `POST /api/auth/register` und `GET /api/users/exists` und kein gemeinsames Kontingent mit diesen Endpunkten | Login-Traffic darf kein Kontingent mit Registrierung oder User-Existence-Probes teilen; die Kontingenttrennung ist ausdrücklich festgelegt, damit Login-Bruteforce-Schutz und Existenz-/Registrierungsschutz unabhängig bleiben. | bestätigt (2026-12-08, Issue-Kommentar/Anwenderentscheidung) |

Nicht als Scope-Ausschlüsse geführt werden CAPTCHA, Zwei-Faktor-Authentifizierung, Geräteerkennung, zusätzliche kontenübergreifende Sperrlogik und eine ausschließlich clientseitige Drosselung: Sie sind keine Einschränkungen einer naheliegenden Nutzererwartung dieses Auftrags, sondern fehlende Zusatzfeatures bzw. bereits durch die serverseitige Zielarchitektur ausgeschlossene Alternativen. Ebenso ist die fehlende permanente Sperrwirkung des Rate-Limiters kein neuer Ausschluss, weil die bestehende `IpBlockMiddleware`/`IIpBlockService`-Logik unverändert fortbesteht.

### Bestätigte fachliche Entscheidungen

Die folgenden Festlegungen wurden am 2026-12-08 per Issue-Kommentar/Anwenderentscheidung verbindlich bestätigt und sind in den nachfolgenden Design- und Umsetzungsabschnitten eingearbeitet:

- Es wird eine eigene Login-Policy verwendet; Login-Traffic teilt kein Kontingent mit Registrierung oder User-Existence-Probes.
- Startwerte sind 30 Requests je 30 Sekunden und je Client-IP.
- Alle Login-Requests zählen, unabhängig davon, ob sie später fachlich erfolgreich wären, fehlschlagen oder ein ungültiges Modell besitzen.
- Bei Drosselung wird HTTP 429 mit standardisiertem `ApiErrorDto` zurückgegeben; die Oberfläche zeigt eine lokalisierte Meldung wie „Zu viele Anmeldeversuche. Bitte versuchen Sie es in einigen Minuten erneut.".
- „Verteilt" bedeutet in diesem Scope Password-Spraying über viele Konten von derselben IP; Angriffe über viele Quell-IPs sind ausdrücklich nicht Bestandteil dieser Maßnahme.
- Vor der Umsetzung ist zu prüfen, dass Forwarded Headers korrekt konfiguriert sind und die tatsächliche Client-IP zuverlässig ermittelt wird.

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| 429-Erzeugung für Login | Neue policy-spezifische Implementierung `AuthLoginRateLimiterPolicy` als `IRateLimiterPolicy<string>` mit eigenem `OnRejected` | Ein globaler `RateLimiterOptions.OnRejected`-Callback würde für alle Policies laufen und müsste nachträglich filtern; dadurch bestünde das Risiko, das bisherige Verhalten von `AuthSensitive` und `McpEndpoint` unbeabsichtigt zu ändern. Die policy-spezifische Variante kapselt Partitionierung, Konfiguration und 429-Vertrag des Logins vollständig und folgt dem ASP.NET-Core-Policy-Muster (Service Layer/Gateway-artige Infrastrukturkomponente). |
| Kultur der serverseitigen 429-Message | Auswertung des standardmäßigen `Accept-Language`-Headers in `AuthLoginRateLimiterPolicy.OnRejected` mit erstem unterstütztem exaktem oder Elternsprachen-Treffer aus `HelpLanguages.Supported`; Fallback `HelpLanguages.DefaultLanguage` (`de`). Der Request-Body wird nicht gelesen. Für die resourcebasierte Auflösung wird die ermittelte UI-Kultur nur innerhalb des Callbacks kurzfristig gesetzt und anschließend wiederhergestellt. | `UseRateLimiter` läuft vor `UseAuthentication` und `UseRequestLocalization`; die normale Request-Lokalisierung ist daher im Ablehnungszeitpunkt noch nicht aktiv. `LoginRequest.PreferredLanguage` steht erst nach Body-Modellbindung zur Verfügung und darf die frühe Ablehnung nicht durch zusätzliches Body-Buffering belasten. Browser senden `Accept-Language` zuverlässig; die Blazor-UI lokalisert ihre sichtbare Meldung zusätzlich unabhängig über ihre eigenen resx-Ressourcen. |
| Unterscheidung des Drosselungsfalls im Browser | `auth.js` gibt zusätzlich zum bestehenden `error` die Felder `status` und `code` zurück; `Login.razor` erkennt den Fall über `status === 429` oder `code/error === "Err_LoginRateLimited"` | Der bisherige Rückgabevertrag bleibt für alle anderen Fehler kompatibel. Die doppelte Erkennung ist robust, falls ein intermediärer Proxy einen Body entfernt oder ein Client nur den Status zuverlässig erhält; gleichzeitig bleibt der stabile Fehlercode maschinenlesbar verfügbar. |
| Darstellung in der Login-UI | Wiederverwendung des bestehenden Inline-Fehlermusters in `Login.razor` (`<div class="error">`); kein neuer Dialog, kein Overlay und keine neue Auswahlkomponente | Die Anforderung erweitert nur eine vorhandene Fehleranzeige. Es gibt keine Auswahl benannter Entitäten; daher sind keine Such-/Lookup-Muster erforderlich. Ein inline angezeigter, lokalisierter Text ist das unmittelbar vergleichbare Muster der vorhandenen Seite. |
| Konfigurationsvalidierung | `RateLimiting:AuthLogin:PermitLimit` und `RateLimiting:AuthLogin:WindowSeconds` werden beim Aktivieren der Policy als positive ganze Zahlen validiert; ungültige oder nicht positive Werte führen zu einem frühen, expliziten Konfigurationsfehler | Ein sicherheitsrelevantes Limit darf nicht erst beim ersten Request als wenig verständlicher Limiter-Fehler oder als `500` sichtbar werden. Da die Werte anwendungsweit beim Start gelesen werden, ist Fail-fast betrieblich am klarsten. Fehlende Werte verwenden weiterhin die dokumentierten Defaults 30/30. |
| E2E-Testgrenzen | Neues isoliertes E2E-Fixture `LoginRateLimitingWebAppFixture` nach dem vorhandenen Muster `RegistrationGateWebAppFixture`, das `PlaywrightWebAppFixture` mit eigenen Environment-Overrides startet | Das gemeinsame E2E-Fixture muss ein hohes Login-Limit erhalten, damit bestehende Browser-Tests nicht flackern. Ein realer UI-Drosselungstest benötigt dagegen ein sehr niedriges Limit und darf andere E2E-Tests nicht beeinflussen; die vorhandene Fixture-Wrapper-Infrastruktur ist genau dafür vorgesehen. |

## Programmabläufe

### Login-Request unterhalb des Limits

1. Ein Client sendet `POST /api/auth/login` direkt oder die Login-Seite ruft über `window.fmAuthLogin` denselben Endpunkt auf.
2. `UseForwardedHeaders` aktualisiert bei einem vertrauenswürdigen unmittelbaren Peer `HttpContext.Connection.RemoteIpAddress` aus `X-Forwarded-For`; ohne Trust-Konfiguration bleibt die direkte Verbindungsadresse bzw. der Testhost-Fallback erhalten.
3. `IpBlockMiddleware` prüft zuerst die bereits bestehende persistente IP-Sperre. Eine gesperrte IP erhält weiterhin `403`; sie erreicht das Login-Rate-Limit nicht.
4. `UseRateLimiter` wendet wegen `[EnableRateLimiting(RateLimitPolicies.AuthLogin)]` die `AuthLoginRateLimiterPolicy` an.
5. `AuthLoginRateLimiterPolicy.GetPartition` bildet den Partitionsschlüssel aus `RemoteIpAddress?.ToString()` oder `"unknown"` und erwirbt im Fixed Window einen Permit.
6. Solange ein Permit verfügbar ist, läuft die Pipeline weiter. Erst jetzt werden Modellvalidierung, `AuthController.LoginAsync`, `UserAuthService.LoginAsync`, Identity-Passwortprüfung/Lockout und gegebenenfalls IP-Fehlerzählung ausgeführt.
7. Die Antwort bleibt fachlich unverändert: `200` mit Auth-Cookie bei gültigen Zugangsdaten, generisches `401` mit `Err_InvalidCredentials` bei ungültiger Anmeldung, `400` bei ungültigem Modell.

Beteiligte Klassen/Komponenten: `ProgramExtensions`, `IpBlockMiddleware`, `AuthLoginRateLimiterPolicy`, `AuthController`, `UserAuthService`, `IIpBlockService`, `auth.js`, `Login.razor`.

### Login-Request oberhalb des Limits

1. Die Schritte 1–4 aus dem Ablauf „Login-Request unterhalb des Limits" laufen unverändert.
2. Die Fixed-Window-Partition der ermittelten Quell-IP hat kein Permit mehr frei; `QueueLimit = 0` verhindert Warteschlangen.
3. `AuthLoginRateLimiterPolicy.OnRejected` setzt HTTP 429, serialisiert ein JSON-`ApiErrorDto` mit nicht leerem `origin = "API_Auth"`, nicht leerem `code = "Err_LoginRateLimited"`, einer nicht leeren generischen lokalisierten `message` (mit generischem Fallback, falls eine Ressource fehlt) und dem Legacy-Feld `error = "Err_LoginRateLimited"` und beendet die Pipeline.
4. `AuthController.LoginAsync` wird nicht erreicht. Dadurch finden keine Passwortprüfung, kein Identity-Lockout-Zähler, keine IP-Fehlerzählung und keine Auth-Cookie-Ausstellung statt.
5. Die Message enthält keine Benutzerexistenz-, Lockout-, Kontingent- oder Zählerinformationen.

Beteiligte Klassen/Komponenten: `AuthLoginRateLimiterPolicy`, `ApiErrorDto`, `Controller.de.resx`, `Controller.en.resx`, `ProgramExtensions`.

### Anzeige des Drosselungsfalls in der Login-UI

1. Der Anwender sendet das Login-Formular ab. Der Submit-Button bleibt während `_busy` deaktiviert; die Aktion löst den Request tatsächlich aus.
2. `window.fmAuthLogin` sendet weiterhin relativ `fetch('api/auth/login', ...)` und wertet bei `!resp.ok` zusätzlich `resp.status` sowie `data.code`/`data.error` aus.
3. Bei HTTP 429 oder `Err_LoginRateLimited` gibt `auth.js` ein strukturiertes Ergebnis mit `ok = false`, `status`, `code` und dem bisherigen `error` an `Login.razor` zurück. Feldkonvention des Client-Vertrags: `status` ist der tatsächliche HTTP-Status bzw. `0` bei einem Netzwerkfehler ohne HTTP-Antwort; `code` ist `data.code`, ersatzweise `data.error` bzw. `null`, wenn kein JSON-Fehlercode vorhanden ist; das bestehende `error`-Feld behält seine bisherige Rohsemantik für Nicht-Drosselungsfehler.
4. `Login.razor` erkennt den Drosselungsfall und setzt `_error` ausschließlich auf den neuen lokalisierten Schlüssel `Error_LoginRateLimited` aus `Login.de.resx`/`Login.en.resx`.
5. Die bestehende Inline-Fehleranzeige zeigt den temporären Hinweis; `_busy` wird zurückgesetzt, es erfolgt kein Redirect, und der Anwender kann nach Ablauf des Fensters erneut absenden. Andere Fehler durchlaufen unverändert die bisherige generische Fehlerbehandlung.

Beteiligte Klassen/Komponenten: `auth.js`, `Login.razor`, `Login.de.resx`, `Login.en.resx`.

### Client-IP-Ermittlung hinter einem Reverse Proxy

1. `ProgramExtensions.ConfigureMiddleware` liest beim Start `ReverseProxy:KnownProxies` und `ReverseProxy:KnownNetworks`, leert zunächst die Standard-Trust-Listen und akzeptiert nur parsebare explizit konfigurierte IPs/CIDRs.
2. `UseForwardedHeaders` verarbeitet nur den rechtesten Hop (`ForwardLimit = 1`) und nur bei vertrauenswürdigem Peer.
3. Die dadurch aktualisierte `RemoteIpAddress` ist sowohl für `IpBlockMiddleware` als auch für die `AuthLoginRateLimiterPolicy` wirksam.
4. Ohne Trust-Konfiguration oder bei nicht vertrauenswürdigem Peer werden frei gesetzte `X-Forwarded-For`-Werte ignoriert; die Partition bleibt die direkte Peer-Adresse bzw. `"unknown"`.
5. Ungültige Trust-Einträge werden wie bisher protokolliert und ignoriert; dieses Verhalten wird nicht geändert.

Beteiligte Klassen/Komponenten: `ProgramExtensions`, ASP.NET-Core-`ForwardedHeadersMiddleware`, `IpBlockMiddleware`, `AuthLoginRateLimiterPolicy`.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `AuthLoginRateLimiterPolicy` (`FinanceManager.Web/Infrastructure`) | Klasse, `IRateLimiterPolicy<string>` | Fixed-Window-Partitionierung des Login-Endpunkts pro `RemoteIpAddress`/`"unknown"`, Lesen und Validieren der `RateLimiting:AuthLogin:*`-Konfiguration, policy-spezifisches Schreiben der standardisierten 429-`ApiErrorDto`-Antwort |
| `AuthLoginRateLimiterPolicyTests` (`FinanceManager.Tests`) | Testklasse | Unit-Abdeckung für Partitionsschlüssel, Fallback-Partition und Konfigurationsvalidierung der neuen Policy |
| `RemoteIpTestStartupFilter` (`FinanceManager.Tests.Integration`) | Test-Infrastruktur / `IStartupFilter` | Setzt in Integrationstests eine kontrollierte `RemoteIpAddress` aus einem Testheader vor der Produktivpipeline, damit Partitionierungs- und Forwarded-Headers-Szenarien über normale `HttpClient`-Requests prüfbar werden |
| `LoginRateLimitingWebAppFixture` (`FinanceManager.Tests.E2E`) | Test-Fixture | Startet eine isolierte Web-Instanz mit niedrigem `RateLimiting__AuthLogin__PermitLimit` und großem `WindowSeconds` nach dem Muster von `RegistrationGateWebAppFixture` |
| `LoginRateLimitingCollection` (`FinanceManager.Tests.E2E`) | xUnit-Collection-Definition | Serialisiert die Tests der isolierten Login-Rate-Limiting-Instanz |
| `LoginRateLimitingPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Auth`) | E2E-Testklasse | Nachweis, dass der Browser-Login bei 429 die lokalisierte temporäre Meldung anzeigt und nicht navigiert |

## Änderungen an bestehenden Klassen

### `RateLimitPolicies` (`FinanceManager.Web/Infrastructure/RateLimitPolicies.cs`)

- **Neue Konstanten:** `AuthLogin` (`"auth-login"`) — benannte Policy ausschließlich für `POST /api/auth/login`.
- **Geänderte Dokumentation:** XML-Kommentar der Konstanten beschreibt die pro Quell-IP partitionierte Login-Policy.

### `ProgramExtensions` (`FinanceManager.Web/ProgramExtensions.cs`)

- **Geänderte Methoden:** `RegisterAppServices` — in der vorhandenen `AddRateLimiter`-Registrierung wird `AuthLoginRateLimiterPolicy` unter `RateLimitPolicies.AuthLogin` registriert. Die bestehenden `AuthSensitive`- und `McpEndpoint`-Registrierungen bleiben unverändert; es wird kein globaler `OnRejected`-Callback eingeführt.
- **Geänderte Methoden:** `ConfigureMiddleware` — keine Pipeline-Umordnung; die bestehende Reihenfolge `UseForwardedHeaders` → `RequestLoggingMiddleware` → `IpBlockMiddleware` → `UseRateLimiter` wird lediglich als verbindlich bestätigt und in Tests/Dokumentation abgesichert.

### `AuthController` (`FinanceManager.Web/Controllers/AuthController.cs`)

- **Geänderte Methoden:** `LoginAsync` — erhält `[EnableRateLimiting(RateLimitPolicies.AuthLogin)]`; die fachliche Methodenlogik bleibt unverändert.
- **Geänderte Dokumentation:** XML-`<returns>`/`<response>`-Dokumentation und `[ProducesResponseType]` werden um HTTP 429 mit `ApiErrorDto` ergänzt.

### `auth.js` (`FinanceManager.Web/wwwroot/auth.js`)

- **Geänderte Funktionen:** `window.fmAuthLogin` — parst bei Fehlerantworten Statuscode sowie `code`/`error` des JSON-Bodys und gibt sie zusätzlich zum bisherigen `error` zurück. Der Fetch-Pfad bleibt relativ (`'api/auth/login'`); Erfolgspfad und Netzwerkfehlerpfad bleiben kompatibel.

### `Login.razor` (`FinanceManager.Web/Components/Pages/Login.razor`)

- **Geänderte Methoden:** `SubmitAsync` — unterscheidet den Login-Drosselungsfall über `status`/`code`/`error` und zeigt dafür `Localizer["Error_LoginRateLimited"]`; alle anderen Fehler verwenden unverändert die bisherige Fallback-/Error-Logik.
- **Geänderte Typen:** Das private `AuthJsResult` erhält additive Eigenschaften `status` (`int`) und `code` (`string?`).
- **UI-Muster:** Wiederverwendung des vorhandenen Inline-Fehlerbereichs `<div class="error">`; keine neue Dialog-, Overlay- oder Auswahlkomponente.

### `Login.de.resx` / `Login.en.resx` (`FinanceManager.Web/Resources/Components/Pages`)

- **Neue Schlüssel:** `Error_LoginRateLimited` — deutsch sinngemäß „Zu viele Anmeldeversuche. Bitte versuchen Sie es in einigen Minuten erneut.", englisch sinngemäß „Too many sign-in attempts. Please try again in a few minutes."

### `Controller.de.resx` / `Controller.en.resx` (`FinanceManager.Web/Resources/Controllers`)

- **Neue Schlüssel:** `API_Auth_Err_LoginRateLimited` — generische serverseitige Standardtexte ohne Hinweise auf Benutzerexistenz, Lockout-Zustand, verbleibendes Kontingent oder interne Zähler.

### `appsettings.json` (`FinanceManager.Web/appsettings.json`)

- **Neuer Abschnitt:** `RateLimiting:AuthLogin` mit den dokumentierten Produktiv-Defaults `PermitLimit = 30` und `WindowSeconds = 30`. `AuthSensitive` bleibt unverändert und wird nicht mit dem Login-Kontingent geteilt.

### `TestWebApplicationFactory` (`FinanceManager.Tests.Integration/TestWebApplicationFactory.cs`)

- **Geänderte Test-Overrides:** Ergänzung hoher Standardwerte `RateLimiting:AuthLogin:PermitLimit = 100000` und `RateLimiting:AuthLogin:WindowSeconds = 30`, analog zur vorhandenen 429-Flake-Vermeidung für `AuthSensitive`.

### `PlaywrightWebAppFixture` (`FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs`)

- **Geänderte Prozess-Umgebung:** Ergänzung von `RateLimiting__AuthLogin__PermitLimit = 100000` (und dokumentiertem Standardfenster) für den gemeinsamen E2E-Host. Spezialtests mit niedrigem Limit laufen nicht über dieses gemeinsame Fixture, sondern über `LoginRateLimitingWebAppFixture`.

### Dokumentationsdateien unter `Docs/help/systemverwaltung-und-setup/`

- **`api.md`:** Login-Rate-Limiting-Policy, 429-`ApiErrorDto`-Vertrag und Trennung von `auth-sensitive` ergänzen.
- **`installation.md`:** neue Schlüssel, Defaults, Environment-Variablen und Reverse-Proxy-/Forwarded-Headers-Voraussetzungen ergänzen.
- **`business-rules.md`:** fachliche Regel für Login-Rate-Limiting, Zählung unabhängig vom Login-Ergebnis und Scope-Begrenzung ergänzen.
- **`troubleshooting.md`:** Hinweise für unerwartete 429-Antworten, NAT/shared-IP-Situationen und Proxy-Fehlkonfigurationen ergänzen.

### Bewusst unveränderte Klassen

- `ApiErrorDto` bleibt strukturell unverändert; das vorhandene Schema inklusive Legacy-`Error` ist ausreichend.
- `ApiErrorFactory` bleibt unverändert; der frühe Rate-Limiting-Ablehnungspfad benötigt eine bewusst policy-spezifische Kulturauflösung und keine neue Factory-Abhängigkeit.
- `UserAuthService`, `IUserAuthService`, `IIpBlockService`, `IpBlockMiddleware`, `AuthController.RegisterAsync` und `UsersController.HasAnyUsersAsync` bleiben fachlich und signaturmäßig unverändert.

## Datenbankmigrationen

Keine. Die Limiter-Partitionen sind flüchtige Laufzeitobjekte; es werden keine persistenten Felder, Tabellen oder Backup-Daten eingeführt.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `RateLimiting:AuthLogin:PermitLimit` | Ganzzahl größer als 0; fehlende Angabe verwendet Default `30` | Ungültiger oder nicht positiver Wert führt beim Aktivieren der Policy zu einem expliziten Konfigurationsfehler mit Schlüsselangabe |
| `RateLimiting:AuthLogin:WindowSeconds` | Ganzzahl größer als 0; fehlende Angabe verwendet Default `30` | Ungültiger oder nicht positiver Wert führt beim Aktivieren der Policy zu einem expliziten Konfigurationsfehler mit Schlüsselangabe |
| `X-Forwarded-For` / Reverse-Proxy-Trust | Keine neue Validierung; die bestehende parsebasierte Behandlung von `ReverseProxy:KnownProxies`/`KnownNetworks` bleibt maßgeblich | Ungültige Einträge werden wie bisher protokolliert und ignoriert; nicht vertrauenswürdige Forwarded Headers beeinflussen die Partition nicht |
| Login-Payload | Keine neue oder verschärfte Validierung; vorhandene `LoginRequest`-DataAnnotations bleiben unverändert | Ungültige Modelle erhalten weiterhin `400`, solange das Rate-Limit nicht zuerst greift; sie verbrauchen dennoch Kontingent |

## Konfigurationsänderungen

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `RateLimiting:AuthLogin:PermitLimit` | int | `30` | Maximale Login-Requests je Quell-IP und Fixed Window; Environment-Variable `RateLimiting__AuthLogin__PermitLimit` |
| `RateLimiting:AuthLogin:WindowSeconds` | int | `30` | Fenstergröße des Login-Fixed-Windows in Sekunden; Environment-Variable `RateLimiting__AuthLogin__WindowSeconds` |

Bestehende, unverändert bleibende relevante Schlüssel: `RateLimiting:AuthSensitive:PermitLimit` (`20`), `RateLimiting:AuthSensitive:WindowSeconds` (`10`), `ReverseProxy:KnownProxies` und `ReverseProxy:KnownNetworks`. `QueueLimit = 0` ist feste Policy-Semantik und nicht konfigurierbar.

## Seiteneffekte und Risiken

- **NAT, Firmennetze und gemeinsame Ausgangs-IPs:** Mehrere legitime Benutzer hinter derselben öffentlichen Adresse teilen ein Login-Kontingent und können bei vielen Fehlversuchen vorübergehend 429 erhalten. Dies ist eine inhärente Folge der geforderten IP-Partitionierung und wird dokumentiert; die Limits sind konfigurierbar.
- **Reverse-Proxy-Fehlkonfiguration:** Ohne vertrauenswürdige Proxy-Konfiguration teilen alle Clients ggf. die Proxy-Adresse; bei zu breiter Trust-Konfiguration könnten Clients Partitionen über `X-Forwarded-For` wechseln. Die vorhandene sichere Default-Konfiguration bleibt unverändert, wird aber durch Integrationstests und Dokumentation besonders abgesichert.
- **Asymmetrischer 429-Body:** Nur der Login-Endpunkt erhält im Rahmen dieser Anforderung einen standardisierten `ApiErrorDto`-429-Body. `auth-sensitive` und `/mcp` behalten ihr bisheriges Verhalten, damit keine ungeplanten Client-Vertragsänderungen entstehen.
- **Persistente IP-Sperren gehen dem Rate-Limit vor:** `IpBlockMiddleware` läuft weiterhin vor `UseRateLimiter`; bereits gesperrte IPs erhalten `403` statt 429. Diese bestehende Schutzreihenfolge bleibt bewusst erhalten.
- **Prozessneustart setzt Fenster zurück:** Da ASP.NET-Core-Rate-Limiting in-memory arbeitet, sind Partitionen nicht persistent. Das ist im Scope ausdrücklich gewünscht und keine neue permanente Sperre.
- **Erfolgreiche Logins verbrauchen Kontingent:** Auch legitime wiederholte Anmeldungen von derselben IP können das Limit erreichen. Diese Zählweise ist gefordert, damit Angreifer das Kontingent nicht durch Erfolgs-/Fehler-Muster umgehen.
- **Serverseitige 429-Kultur:** Die serverseitige Message folgt `Accept-Language`, nicht `LoginRequest.PreferredLanguage`, weil die Ablehnung vor der Modellbindung erfolgt. Die sichtbare Browser-Meldung ist davon unabhängig und wird über die Login-UI-Ressourcen lokalisiert.
- **Testlaufzeit/Ressourcen:** Das isolierte E2E-Fixture startet eine zusätzliche Web-Instanz für wenige Tests. Dies ist bewusst geringer als das Risiko von 429-Flakes im gemeinsamen Fixture.
- **Abhängigkeiten/Lizenzen:** Es ist kein neues NuGet-, npm- oder sonstiges Drittanbieterpaket erforderlich; die Umsetzung nutzt ASP.NET-Core-Bordmittel. Ein Copyleft-Risiko ist nicht absehbar.
- **Backup-/Datenmodell:** Keine neuen persistierten Felder oder benutzereigenen Datensätze; die Backup-Regeln aus `AGENT.md` sind nicht betroffen.

Es existiert kein `inventory/querschnitt.md`; die Anforderung nutzt die bestehende Partitionierungs- und Forwarded-Headers-Konvention ohne projektweite Konventionsänderung. Daher ist keine Querschnittsliste erforderlich.

## Umsetzungsreihenfolge

1. **Reverse-Proxy-Grundlage vor Produktivcodeänderungen verifizieren**
   - Voraussetzungen: Keine; die Bestandsaufnahme liegt vor.
   - Beschreibung: Vor der ersten Produktivcodeänderung an `ProgramExtensions.ConfigureMiddleware` erneut verbindlich bestätigen, dass `UseForwardedHeaders` vor `IpBlockMiddleware` und `UseRateLimiter` ausgeführt wird, die Standard-Trust-Listen zunächst geleert werden, nur explizit parsebare `ReverseProxy:KnownProxies`/`ReverseProxy:KnownNetworks` akzeptiert werden und `ForwardLimit = 1` gilt. Für die vorgesehene Betriebsumgebung ist sicherzustellen bzw. als Betriebsvoraussetzung zu dokumentieren, dass diese Schlüssel die unmittelbaren Reverse-Proxy-Peers korrekt beschreiben; nur dann ist die tatsächliche Client-IP zuverlässig ermittelbar. Wird eine Abweichung festgestellt, ist die Umsetzung zu stoppen und die Trust-/Pipeline-Konfiguration zuerst verbindlich zu klären.

2. **Login-Policy-Konstante und `AuthLoginRateLimiterPolicy` anlegen**
   - Voraussetzungen: Schritt 1 abgeschlossen; keine neuen Pakete, da ASP.NET-Core-Rate-Limiting (`System.Threading.RateLimiting`) und `ApiErrorDto` bereits im Repo vorhanden sind.
   - Beschreibung: `RateLimitPolicies.AuthLogin` ergänzen. `AuthLoginRateLimiterPolicy` als `IRateLimiterPolicy<string>` implementieren: positive Konfiguration lesen/validieren, Partitionsschlüssel aus `RemoteIpAddress`/`"unknown"`, Fixed Window mit `QueueLimit = 0`, policy-spezifisches `OnRejected` mit `ApiErrorDto` und `Accept-Language`-basierter Message-Auflösung.

3. **Policy registrieren und Login-Endpunkt anbinden**
   - Voraussetzungen: Schritte 1–2 abgeschlossen; vorhandene Middleware-Pipeline mit `UseForwardedHeaders` vor `UseRateLimiter` (bereits im Repo).
   - Beschreibung: `ProgramExtensions.RegisterAppServices` registriert die neue Policy. `AuthController.LoginAsync` erhält `[EnableRateLimiting(RateLimitPolicies.AuthLogin)]` sowie 429-XML-/Response-Dokumentation. `RegisterAsync` und `UsersController.HasAnyUsersAsync` bleiben unverändert.

4. **Server- und UI-Ressourcen ergänzen**
   - Voraussetzungen: Keine; resx-Infrastruktur ist vorhanden.
   - Beschreibung: `API_Auth_Err_LoginRateLimited` in `Controller.de.resx`/`Controller.en.resx` und `Error_LoginRateLimited` in `Login.de.resx`/`Login.en.resx` pflegen. Deutsche und englische Texte müssen semantisch gleich und nicht enumerierend sein.

5. **Browser-Vertrag und Login-UI anpassen**
   - Voraussetzungen: Schritte 3–4; vorhandenes Inline-Fehlermuster in `Login.razor`.
   - Beschreibung: `auth.js` um `status`/`code` erweitern, `AuthJsResult` und `SubmitAsync` in `Login.razor` ergänzen. Keine Änderung an Redirects, anderen Fehlern, relativen Pfaden oder am `@rendermode InteractiveServer`.

6. **Konfiguration und Test-Defaults eintragen**
   - Voraussetzungen: Schritt 3.
   - Beschreibung: `RateLimiting:AuthLogin` mit Defaults in `appsettings.json` aufnehmen. Hohe Testgrenzen in `TestWebApplicationFactory` und `PlaywrightWebAppFixture` ergänzen, damit Bestandstests nicht zufällig in 429 enden.

7. **Unit-Tests für die neue Policy schreiben**
   - Voraussetzungen: Schritt 2; vorhandene `InternalsVisibleTo("FinanceManager.Tests")`-Infrastruktur in `FinanceManager.Web`.
   - Beschreibung: `AuthLoginRateLimiterPolicyTests` für Remote-IP-Partitionsschlüssel, `"unknown"`-Fallback und positive Konfigurationsvalidierung erstellen.

8. **Integrationstest-Infrastruktur für Remote-IP-Szenarien ergänzen**
   - Voraussetzungen: Schritt 6; vorhandene `TestWebApplicationFactory` und ASP.NET-Core-`TestHost`.
   - Beschreibung: Test-only `RemoteIpTestStartupFilter`/Middleware implementieren, die vor der Produktivpipeline eine kontrollierte `RemoteIpAddress` setzt. Damit werden Partitionierung, Trusted-Proxy- und Spoofing-Szenarien ohne Produktivcode-Testhook prüfbar.

9. **Integrationstests für Login-Rate-Limiting erweitern**
   - Voraussetzungen: Schritte 3, 6 und 8.
   - Beschreibung: `AuthRateLimitingTests` um niedrigere `AuthLogin`-Overrides erweitern und Tests für 429-Body, Zählung von Erfolg/Fehler/ungültigem Modell, Nicht-Erreichen von `IUserAuthService`, Kontingenttrennung, IP-Partitionierung, vertrauenswürdige bzw. ignorierte Forwarded Headers und gegebenenfalls Window-Replenishment ergänzen.

10. **Isolierte Playwright-Fixture und E2E-UI-Test erstellen**
   - Voraussetzungen: Schritte 5–6; vorhandene Muster `RegistrationGateWebAppFixture`, `TestUserSeeder` und die Submit-/Attach-Logik aus `AuthGateway.LoginThroughUiAsync`.
   - Beschreibung: `LoginRateLimitingWebAppFixture` mit `RateLimiting__AuthLogin__PermitLimit = 1` und großem Fenster erstellen. `LoginRateLimitingPlaywrightTests` erstellt eine Browser-Session mit `Locale = "de-DE"`, seedet einen Benutzer, verbraucht das erste Permit kontrolliert über einen direkten relativen Browser-API-Request (`fetch('api/auth/login', ...)`) mit ungültigem Modell, sendet danach das echte Login-Formular und assertiert den sichtbaren deutschen Drosselungstext sowie das Verbleiben auf `/login`.

11. **Betriebs- und API-Dokumentation aktualisieren**
    - Voraussetzungen: Schritte 1–6.
    - Beschreibung: `api.md`, `installation.md`, `business-rules.md` und `troubleshooting.md` um Login-Policy, 429-Vertrag, Konfiguration, Scope-Begrenzung und Reverse-Proxy-Hinweise ergänzen.

12. **Testläufe ausführen und Ergebnisse dokumentieren**
    - Voraussetzungen: Schritte 1–11.
    - Beschreibung: Unit- und Integrationstests vollständig ausführen; den neuen E2E-Test gezielt ausführen. Die nicht ausgeführte E2E-Baseline aus der Bestandsaufnahme ist kein Freifahrtschein: Bei neuen E2E-Fehlern ist zu unterscheiden, ob sie durch diesen Change verursacht wurden; unabhängige Bestandsfehler müssen nachgewiesen und dokumentiert werden.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `GetPartition_UsesRemoteIpAddress` | `FinanceManager.Tests/Infrastructure/AuthLoginRateLimiterPolicyTests.cs` | Ein `DefaultHttpContext` mit gesetzter `RemoteIpAddress` erzeugt einen `RateLimitPartition<string>`-Schlüssel mit exakt dieser IP |
| `GetPartition_UsesUnknown_WhenRemoteIpMissing` | `AuthLoginRateLimiterPolicyTests` | Fehlende `RemoteIpAddress` erzeugt den Fallback-Schlüssel `"unknown"` |
| `Constructor_RejectsInvalidPermitLimit` / `Constructor_RejectsInvalidWindowSeconds` | `AuthLoginRateLimiterPolicyTests` | Null oder negative sowie nicht parsebare Konfigurationswerte werden als expliziter Konfigurationsfehler sichtbar; fehlende Werte nutzen 30/30 |
| `RemoteIpTestStartupFilter` | `FinanceManager.Tests.Integration` (Hilfscode) | Test-only-Middleware, die `RemoteIpAddress` pro Request kontrolliert setzt und so Partitionierung/Forwarded Headers prüfbar macht |
| `Login_RateLimited_Returns429WithApiErrorBody` | `FinanceManager.Tests.Integration/AuthRateLimitingTests.cs` | Mit niedrigem Login-Limit liefert ein wiederholter Login-Request 429; JSON enthält `origin=API_Auth`, `code=Err_LoginRateLimited`, Legacy-`error` und eine generische nicht leere Message ohne Zähler-/Benutzerdetails |
| `Login_RateLimited_CountsSuccessFailureAndInvalidModel` | `AuthRateLimitingTests` | Mit `PermitLimit=3` verbrauchen ein erfolgreicher Bootstrap-Admin-Login (`200`), ein Fehlversuch desselben vorhandenen Kontos (`401`) und ein ungültiges Modell (`400`) jeweils Kontingent; der vierte Request liefert 429 |
| `Login_RateLimited_DoesNotInvokeUserAuthService` | `AuthRateLimitingTests` | Mit zählendem Test-`IUserAuthService` bleibt der Aufrufzähler nach einem über dem Limit liegenden Request unverändert — Nachweis, dass die Ablehnung vor Controller/Passwortprüfung erfolgt |
| `Login_RateLimit_IsIndependentFromAuthSensitive` | `AuthRateLimitingTests` | Verbrauchtes Login-Kontingent lässt sowohl `GET /api/users/exists` als auch einen eindeutigen `POST /api/auth/register` unter `auth-sensitive` zunächst keine 429-Antwort erzeugen; es existiert kein gemeinsames Kontingent |
| `Login_RateLimit_IsPartitionedPerRemoteIp` | `AuthRateLimitingTests` | Bei `PermitLimit=1` wird dieselbe Test-IP gedrosselt, eine zweite Test-IP kann weiterhin einen Nicht-429-Response erreichen |
| `Login_RateLimit_UsesTrustedForwardedClientIp` | `AuthRateLimitingTests` | Bei vertrauenswürdigem Peer bestimmt `X-Forwarded-For` die Partition; zwei unterschiedliche forwarded Client-IPs teilen kein Kontingent |
| `Login_RateLimit_IgnoresForwardedForFromUntrustedPeer` | `AuthRateLimitingTests` | Ohne Trust-Eintrag können unterschiedliche `X-Forwarded-For`-Werte die Partition nicht wechseln; wiederholte Requests derselben direkten Peer-Partition werden gedrosselt |
| `Login_RateLimited_UsesAcceptLanguageForApiErrorMessage` | `AuthRateLimitingTests` | Für `Accept-Language: de` bzw. `en` enthält der 429-`ApiErrorDto` die jeweils serverseitig lokalisierte Standardmessage |
| `Login_RateLimit_ReplenishesAfterWindow` | `AuthRateLimitingTests` | Nach Ablauf eines sehr kleinen Testfensters ist ein erneuter Request wieder nicht 429 — Nachweis der temporären Fixed-Window-Semantik |
| `LoginRateLimitingWebAppFixture` | `FinanceManager.Tests.E2E/Infrastructure` | Isolierte E2E-Webinstanz mit `RateLimiting__AuthLogin__PermitLimit = 1` und großem `RateLimiting__AuthLogin__WindowSeconds` |
| `LoginThrottledByFirstRequest_ShowsLocalizedTemporaryMessage` | `FinanceManager.Tests.E2E/Tests/Auth/LoginRateLimitingPlaywrightTests.cs` | Browser-Happy-Path des Drosselungsfalls in einer `de-DE`-Session: Benutzer geseedet, erstes Permit per direktem API-Request mit ungültigem Modell verbraucht, echtes Formular abgesendet, HTTP 429 beobachtet, deutsche lokalisierte Meldung sichtbar, keine Navigation |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs` | Erhält hohe `AuthLogin`-Standardgrenzen, damit bestehende Integrationstests wie `UpdateControllerIntegrationTests`, die `POST /api/auth/login` nur als Authentifizierungsvorbereitung nutzen, nicht zufällig mit 429 scheitern |
| `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` | Erhält hohe `AuthLogin`-Standardgrenzen für den gemeinsamen Browser-Testhost; der Spezialfall läuft isoliert |
| `AuthRateLimitingTests` | Wird thematisch von reinen `auth-sensitive`-Tests zu Auth-Rate-Limiting-Tests erweitert; die beiden vorhandenen Assertions für Registrierung und `users/exists` bleiben unverändert |

Keine bestehenden fachlichen Test-Assertions müssen geändert werden, weil Signaturen, erfolgreiche Loginpfade und Fehlersemantik unterhalb des Limits unverändert bleiben.

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Anwender sieht nach Überschreiten des Login-Limits im echten Browser eine verständliche temporäre Drosselungsmeldung und bleibt auf `/login` | `FinanceManager.Tests.E2E/Tests/Auth/LoginRateLimitingPlaywrightTests.cs` — `LoginThrottledByFirstRequest_ShowsLocalizedTemporaryMessage` | Vollständiger Nutzerfluss vom Absenden des Login-Formulars über den serverseitigen 429 bis zur sichtbaren lokalisierten Inline-Meldung | Nur ein Browser-Test beweist gemeinsam, dass `auth.js` den Status/Code korrekt auswertet, die Blazor-Interaktivität das Formular verarbeitet, die resx-Lokalisierung greift und keine Navigation oder wirkungslose Aktion entsteht |
| Pflicht | Der Drosselungsfall wird durch einen vorherigen direkten API-Request ausgelöst und nicht durch rein clientseitige Logik | Derselbe Test, Arrange-Phase über relativen Browser-`fetch('api/auth/login', ...)` | Serverseitige Kontingentzählung auch bei nicht-ui-ausgelösten Requests | Die Anforderung verlangt ausdrücklich serverseitige Begrenzung und Zählung direkter API-Aufrufe; die Mischung aus API- und UI-Request beweist die gemeinsame IP-Partition |
| Pflicht | Bestehender erfolgreicher Login-Happy-Path bleibt unter hohem Testlimit unverändert | Bestehender `AuthenticationFlowPlaywrightTests.Register_Login_Logout_Flow_ShouldWork` (wird nicht geändert) | Unterhalb des Limits bleibt `200`, Cookie-Ausstellung und Navigation nach `/` erhalten | Die neue Middleware darf legitime Anmeldungen nicht verändern; der bestehende Browser-Login ist der direkte Regression-Nachweis |

Geometrische Assertions für Dialoge/Overlays/Panels sind nicht erforderlich, weil kein Dialog, Overlay oder Panel entsteht; die Änderung nutzt ausschließlich den bereits vorhandenen Inline-Fehlerbereich der Login-Seite.

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` | Infrastruktur-Anpassung der Server-Umgebung (hohes `AuthLogin`-Limit), keine Änderung von Test-Assertions |
| `AuthenticationFlowPlaywrightTests` und andere Auth-E2E-Tests | Keine fachliche Anpassung nötig; sie profitieren vom hohen gemeinsamen Testlimit und dienen als unveränderte Regressionstests |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: legitime Anmeldung unterhalb des Limits | Nutzer sendet gültige Zugangsdaten über `/login` ab | Benutzer existiert; keine bestehende Sitzung erforderlich; Login-Partition für die Client-IP existiert noch nicht und wird als flüchtiges Laufzeitobjekt erzeugt | `UseForwardedHeaders` → keine IP-Sperre → Permit verfügbar → `AuthController.LoginAsync` → `UserAuthService.LoginAsync` → Passwortprüfung erfolgreich → Auth-Cookie | Browser erhält `200`, Cookie wird gesetzt und die Login-Seite navigiert zum Ziel bzw. zur Home-Seite | Bestehender E2E `Register_Login_Logout_Flow_ShouldWork` bleibt grün; Integrationstest zum Zählen erfolgreicher Requests |
| 2 | Happy Path des neuen Schutzes: zweiter Login-Request wird gedrosselt und verständlich angezeigt | Nutzer sendet das Login-Formular ab, nachdem dasselbe IP-Kontingent bereits durch einen direkten API-Request verbraucht wurde | Benutzer existiert (damit keine Register-Umleitung); keine Sitzung; Browser-Session mit Locale `de-DE`; niedriges Testlimit `PermitLimit=1`; erste Limiter-Partition wurde durch den ersten Request erzeugt | Direkter ungültiger API-Request verbraucht Permit → UI-Submit → Rate-Limiter lehnt vor Controller ab → `auth.js` liest 429/Code → `Login.razor` setzt lokalisierte Inline-Meldung | HTTP 429 mit `ApiErrorDto`; Browser bleibt auf `/login`; sichtbarer deutscher Text sinngemäß „Zu viele Anmeldeversuche. Bitte versuchen Sie es in einigen Minuten erneut.“; Button ist nach der Verarbeitung wieder nutzbar | Neuer E2E `LoginThrottledByFirstRequest_ShowsLocalizedTemporaryMessage` |
| 3 | Direkter API-Client: Erfolg, Fehlversuch und ungültiges Modell zählen gleichermaßen | Beliebiger nicht-browserbasierter Client ruft `POST /api/auth/login` wiederholt auf | Benutzerkonto kann existieren oder nicht; keine Sitzung; Limit im Test auf 3 reduziert | Erfolgreicher Login → `200`; Fehlversuch eines vorhandenen Kontos → generisches `401`; ungültiges Modell → `400`; vierter Request → `429` vor weiterer Verarbeitung | Die ersten drei fachlichen Ergebnisse bleiben unverändert, der vierte Request hat stabilen `Err_LoginRateLimited`-Body und kein Auth-Cookie | Integrationstest `Login_RateLimited_CountsSuccessFailureAndInvalidModel` und `Login_RateLimited_Returns429WithApiErrorBody` |
| 4 | Gedrosselter Request erreicht keine Passwortprüfung | Wiederholter Login-Request nach Kontingentverbrauch | Test-`IUserAuthService` bzw. reale Pipeline; Partition bereits gefüllt | Erster Request erreicht den Controller und zählt Serviceaufruf; zweiter Request wird vom Rate-Limiter abgelehnt | Serviceaufrufzähler erhöht sich beim zweiten Request nicht; keine Passwortprüfung, keine IP-Fehlerzählung, kein Lockout und kein Cookie | Integrationstest `Login_RateLimited_DoesNotInvokeUserAuthService` |
| 5 | Kontingenttrennung zu Registrierung und User-Existence-Probe | Login-Kontingent einer IP wird verbraucht; anschließend werden `GET /api/users/exists` und ein eindeutiger `POST /api/auth/register` aufgerufen | Anonymer Client; beide Policies aktiv; keine persistenten Limiter-Objekte erforderlich | Login-Requests verbrauchen `auth-login`; `users/exists` und `register` verwenden weiterhin `auth-sensitive` | `users/exists` kann weiterhin `200` liefern und die eindeutige Registrierung wird nicht durch das erschöpfte Login-Kontingent mit 429 abgelehnt; die Limits beeinflussen sich nicht | Integrationstest `Login_RateLimit_IsIndependentFromAuthSensitive` |
| 6 | Fehlende Client-IP: konsistente Fallback-Partition | Testhost oder Laufzeitumgebung stellt keine `RemoteIpAddress` bereit | Kein Benutzerkonto oder keine Sitzung erforderlich; keine persistierte Limiter-Partition | Jeder Login-Request nutzt den Fallback-Schlüssel `"unknown"`; nach Überschreiten wird diese gemeinsame Partition gedrosselt | Verhalten ist deterministisch und nicht benutzerbezogen; keine Benutzer- oder Sperrobjekte werden erzeugt | Unit-Test `GetPartition_UsesUnknown_WhenRemoteIpMissing`; Integrationstests ohne Remote-IP-Override |
| 7 | Reverse Proxy mit vertrauenswürdiger Konfiguration | Login-Requests kommen über einen konfigurierten Proxy mit unterschiedlichen `X-Forwarded-For`-Client-Adressen | `ReverseProxy:KnownProxies`/`KnownNetworks` enthält den unmittelbaren Peer; keine Limiter-Partitionen persistent | Forwarded Headers werden vor dem Rate-Limiter ausgewertet; Partitionierung erfolgt nach tatsächlicher Client-IP | Zwei verschiedene Client-IPs hinter demselben Proxy haben getrennte Kontingente; dieselbe Client-IP wird korrekt gedrosselt | Integrationstest `Login_RateLimit_UsesTrustedForwardedClientIp` |
| 8 | Reverse Proxy ohne oder mit unpassender Trust-Konfiguration / Spoofing-Versuch | Client setzt frei wechselnde `X-Forwarded-For`-Werte | Kein Trust-Eintrag für den direkten Peer bzw. sichere Default-Konfiguration | Forwarded Headers werden ignoriert; alle Requests bleiben in der direkten Peer-/Fallback-Partition | Der Angreifer kann das Kontingent nicht durch Header-Rotation umgehen; wiederholte Requests werden weiterhin 429 | Integrationstest `Login_RateLimit_IgnoresForwardedForFromUntrustedPeer` |
| 9 | Fensterablauf: Drosselung ist temporär | Client wartet nach einem 429 bis zum Ende des Fixed Windows | Limit niedrig konfiguriert; Window ist endlich; keine persistente Sperre | Erster Request verbraucht Permit → zweiter 429 → nach Window-Ablauf neuer Request | Nach Ablauf ist wieder eine normale fachliche Antwort möglich; es entsteht keine permanente IP-Sperre durch dieses Feature | Integrationstest `Login_RateLimit_ReplenishesAfterWindow` |

## Offene Punkte

Keine.
