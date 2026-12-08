# Übersetzte Anforderung

## Fachliche Zusammenfassung

Der anonyme JSON-Endpunkt `POST /api/auth/login` (`AuthController.LoginAsync`) erhält eine eigene benannte Rate-Limiting-Policy `RateLimitPolicies.AuthLogin` auf Basis des ASP.NET-Core-Fixed-Window-Limiters, partitioniert nach der tatsächlichen Client-IP. Jeder Login-Request verbraucht unabhängig vom fachlichen Ergebnis Kontingent; oberhalb der konfigurierbaren Startwerte von 30 Requests je 30 Sekunden wird der Request vor der Passwortprüfung mit HTTP 429 und einem standardisierten `ApiErrorDto` abgelehnt. Dadurch wird Password-Spraying über viele Konten von derselben Quell-IP früh gebremst, während legitime Anmeldungen unverändert möglich bleiben. Die Login-Oberfläche zeigt den Drosselungsfall als verständliche, lokalisierte temporäre Fehlermeldung an; Identity-Lockout, IP-Zählung/Blockierung und die generische Fehlersemantik gegen Benutzer-Enumeration bleiben erhalten.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein einzelner anonymer HTTP-Request an `POST /api/auth/login`, kontingentiert innerhalb eines Fixed Windows pro Quell-IP. Die Blazor-Seite `/login` ist nicht selbst der geschützte Endpunkt, sondern nur die Oberfläche, die den 429-Fall verständlich darstellt. Das Login-Kontingent ist fachlich und technisch getrennt von den Kontingenten für Registrierung und User-Existence-Probe.
- **Auslösende Ereignisse:** Absenden des Login-Formulars über `Login.razor`/`fmAuthLogin` sowie jeder direkte API-Aufruf von `POST /api/auth/login` durch einen beliebigen Client. Der Fixed-Window-Zähler startet bzw. erhöht sich bei jedem eingehenden Login-Request, unabhängig davon, ob die Anmeldung später erfolgreich ist, die Zugangsdaten ungültig sind oder das Modell ungültig ist.
- **Erwartete Wirkung:** Unterhalb des Limits bleibt das fachliche Verhalten unverändert: gültige Anmeldung `200 OK`, ungültige Anmeldung generisch `401` ohne Aufschluss über Benutzerexistenz oder Lockout-Details, ungültige Modelle `400`. Nach Überschreiten des Limits wird der Request nachweisbar mit `429 Too Many Requests` gedrosselt, bevor die Passwortprüfung erreicht wird; die Antwort enthält ein standardisiertes `ApiErrorDto` mit stabilem Fehlercode. Die Login-UI zeigt dafür eine lokalisierte Meldung in der Art von „Zu viele Anmeldeversuche. Bitte versuchen Sie es in einigen Minuten erneut.“ (de/en). Die bestehenden Schutzmechanismen Identity-Lockout, IP-Zählung/Blockierung und generische Fehlermeldungen bleiben wirksam.
- **Umgang mit fehlenden Objekten:** Es ist weder ein bestehendes Benutzerkonto noch eine bestehende Sitzung erforderlich; Requests für unbekannte Benutzernamen zählen ebenfalls und erzeugen kein Benutzerkonto. Die Limiter-Partitionen sind reine Laufzeitobjekte der Rate-Limiting-Infrastruktur und werden nicht als persistierte Sperren oder Benutzerdaten angelegt. Die Quell-IP wird aus `HttpContext.Connection.RemoteIpAddress` nach Auswertung vertrauenswürdiger Forwarded Headers bestimmt; bei fehlender Adresse wird konsistent zur bestehenden Infrastruktur eine nicht benutzerbezogene Fallback-Partition verwendet. Reverse-Proxy-Deployments müssen über die vorhandenen `ReverseProxy:*`-Einstellungen sicherstellen, dass die tatsächliche Client-IP zuverlässig ankommt.
- **Scope-Ausschlüsse:**
  - Kein Schutz gegen Password-Spraying oder Credential-Stuffing, das über viele verschiedene Quell-IPs verteilt wird.
  - Keine Einführung von CAPTCHA, Zwei-Faktor-Authentifizierung, Geräteerkennung oder einer zusätzlichen kontenübergreifenden Sperrlogik.
  - Keine Änderung der bestehenden `RateLimitPolicies.AuthSensitive`-Kontingente für `POST /api/auth/register` und `GET /api/users/exists` sowie kein gemeinsames Kontingent mit diesen Endpunkten.
  - Keine neue permanente IP-Sperre durch dieses Feature; die bestehende `IpBlockMiddleware`/`IIpBlockService`-Logik bleibt ein separater Mechanismus.
  - Keine zusätzlichen Informationen in Fehlermeldungen, die Benutzer-Enumeration erleichtern könnten.
  - Keine ausschließlich clientseitige Drosselung; die verbindliche Begrenzung erfolgt serverseitig.

## Betroffene Klassen und Komponenten

### Web-Infrastruktur und API

- `FinanceManager.Web/Infrastructure/RateLimitPolicies.cs` — neue benannte Konstante, voraussichtlich `AuthLogin = "auth-login"`.
- `FinanceManager.Web/ProgramExtensions.cs` — Erweiterung der `AddRateLimiter`-Registrierung um eine eigenständige Fixed-Window-Policy pro Remote-IP; Prüfung der bestehenden Pipeline-Reihenfolge `UseForwardedHeaders` vor `UseRateLimiter` sowie der Trust-Konfiguration für Reverse Proxies.
- `FinanceManager.Web/Controllers/AuthController.cs` — `LoginAsync` erhält `[EnableRateLimiting(RateLimitPolicies.AuthLogin)]`; XML-/Response-Dokumentation wird um den 429-Fall ergänzt.
- `FinanceManager.Shared/Dtos/Common/ApiErrorDto.cs` — bestehender Fehlervertrag, voraussichtlich ohne Strukturänderung.
- `FinanceManager.Web/Infrastructure/ApiErrors/ApiErrorFactory.cs` — möglicher Wiederverwendungs- oder Erweiterungspunkt für die standardisierte Erzeugung des 429-Fehlerbodys.
- `FinanceManager.Web/Resources/Controllers/Controller.de.resx` und `Controller.en.resx` — serverseitige, nicht enumerierende Standardtexte für den stabilen Login-Throttling-Code.
- `FinanceManager.Web/Controllers/UsersController.cs` und `AuthController.RegisterAsync` — fachlich betroffene Vergleichsendpunkte; ihre `AuthSensitive`-Policy bleibt unverändert.

### Authentifizierungs- und Schutzmechanismen

- `FinanceManager.Infrastructure/Auth/UserAuthService.cs` — Login-, Lockout- und IP-Zählverhalten bleibt fachlich unverändert, wird aber bei gedrosselten Requests nicht mehr erreicht.
- `FinanceManager.Web/Infrastructure/IpBlockMiddleware.cs` sowie die `IIpBlockService`-Implementierung — keine neue Kopplung, aber Verträglichkeit und bestehende Schutzwirkung sind zu bewahren.
- ASP.NET-Core-Identity-Lockout-Konfiguration (`Identity:Lockout:*`) — bleibt unverändert und ergänzt das IP-basierte Rate-Limit weiterhin kontobezogen.

### Login-Oberfläche und Client-Integration

- `FinanceManager.Web/wwwroot/auth.js` — Auswertung des 429-Status und/oder des stabilen `ApiErrorDto`-Codes; der bestehende Rückgabevertrag an `Login.razor` ist so zu erweitern, dass der Drosselungsfall von generischen Login-Fehlern unterscheidbar ist.
- `FinanceManager.Web/Components/Pages/Login.razor` — Anzeige einer verständlichen temporären Drosselungsmeldung für den 429-Fall; übrige Fehlerbehandlung und Redirect-Verhalten bleiben unverändert.
- `FinanceManager.Web/Resources/Components/Pages/Login.de.resx` und `Login.en.resx` — neue lokalisierte UI-Texte für die temporäre Drosselung.

### Konfiguration und Dokumentation

- `FinanceManager.Web/appsettings.json` bzw. deploymentspezifische Konfiguration — eigene Schlüssel für die Login-Policy; Reverse-Proxy-Trust-Einstellungen bleiben über die vorhandenen `ReverseProxy:*`-Schlüssel steuerbar.
- `Docs/help/systemverwaltung-und-setup/api.md` — Endpunkt- und 429-Vertrag.
- `Docs/help/systemverwaltung-und-setup/installation.md` — Konfigurationswerte, Defaults und Reverse-Proxy-/Forwarded-Headers-Hinweise.
- `Docs/help/systemverwaltung-und-setup/business-rules.md` — fachliche Regel für das Login-Rate-Limiting und dessen Scope-Begrenzung.
- `Docs/help/systemverwaltung-und-setup/troubleshooting.md` — Betriebshinweis für unerwartete 429-Antworten und Proxy-Fehlkonfigurationen.

### Tests

- `FinanceManager.Tests.Integration/AuthRateLimitingTests.cs` — Erweiterung um zulässige und gedrosselte Login-Versuche, getrennte Kontingente sowie den standardisierten 429-Fehlerbody.
- `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs` — erhöhte Testgrenzen für die Login-Policy als Standard, damit bestehende Integrationstests frei von 429-Flakes bleiben; gezielte Tests können niedrigere Grenzen per Override setzen.
- `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` — entsprechende erhöhte Testgrenzen für browserbasierte Tests.
- Ergänzende Integrations- oder Unit-Tests für Forwarded-Headers/Partitionierung sowie für die Unterscheidung des 429-Falls in der Login-UI bzw. `auth.js`, soweit mit der bestehenden Testinfrastruktur sinnvoll abbildbar.

## Implementierungsansatz

1. **Reverse-Proxy-Grundlage verifizieren:** Die vorhandene `UseForwardedHeaders`-Konfiguration in `ConfigureMiddleware` liegt bereits vor `UseRateLimiter`. Zu prüfen und zu dokumentieren ist, dass `ReverseProxy:KnownProxies` bzw. `ReverseProxy:KnownNetworks` in Proxy-Deployments korrekt gesetzt sind und nur vertrauenswürdige `X-Forwarded-For`-Werte die `RemoteIpAddress` bestimmen. Ohne vertrauenswürdige Proxy-Konfiguration darf kein Client die Rate-Limit-Partition durch frei gesetzte Forwarded Headers wechseln können.
2. **Eigenständige Login-Policy registrieren:** In `RateLimitPolicies` eine eigene Konstante `AuthLogin` ergänzen und in `AddRateLimiter` einen Fixed-Window-Limiter je `RemoteIpAddress` registrieren. Startwerte: `PermitLimit = 30`, `Window = 30 Sekunden`, `QueueLimit = 0`. Die Werte werden über eigene Konfigurationsschlüssel gelesen und besitzen dokumentierte Defaults.
3. **Nur den Login-Endpunkt anbinden:** `AuthController.LoginAsync` mit `[EnableRateLimiting(RateLimitPolicies.AuthLogin)]` versehen. `RegisterAsync` und `UsersController.HasAnyUsersAsync` behalten ausschließlich `RateLimitPolicies.AuthSensitive`; es entsteht kein geteiltes Kontingent.
4. **Vor der Passwortprüfung drosseln:** Da `UseRateLimiter` in der Middleware-Pipeline vor der Endpunktausführung läuft, wird ein abgelehnter Request nicht an `LoginAsync` und damit nicht an `UserAuthService.LoginAsync`, Identity-Passwortprüfung oder IP-Fehlerzählung übergeben. Erfolgreiche, fehlerhafte und modellinvalide Login-Requests zählen gleichermaßen, solange sie den Endpunkt erreichen.
5. **429-Vertrag standardisieren:** Für Login-Drosselungen HTTP 429 mit einem JSON-`ApiErrorDto` zurückgeben, z. B. mit Origin `API_Auth` und stabilem Code `Err_LoginRateLimited`. Die Meldung bleibt generisch und enthält keine Aussage über Benutzerexistenz, Lockout-Zustand, verbleibende Kontingente oder interne Zähler. Die Umsetzung ist so zu wählen, dass das bestehende Verhalten anderer Rate-Limiting-Policies nicht unbeabsichtigt geändert wird.
6. **Login-UI anbinden:** `auth.js` wertet Statuscode und/oder stabilen Fehlercode aus und gibt eine strukturierte Unterscheidung an `Login.razor` zurück. Die Seite zeigt für den Login-Throttling-Code eine eigene lokalisierte Meldung aus den Login-Ressourcen (de/en); andere Fehler behalten die bestehende generische Darstellung.
7. **Integrationstests absichern:** Mit niedrigen Testlimits nachweisen, dass wiederholte Login-Requests derselben Quell-IP nach Überschreiten des Limits 429 liefern, dass der Body dem `ApiErrorDto`-Vertrag entspricht und dass erfolgreiche wie fehlerhafte Requests Kontingent verbrauchen. Zusätzlich nachweisen, dass das Login-Kontingent unabhängig von Registrierung und User-Existence-Probe ist. Die allgemeinen Test-Factories setzen hohe Login-Grenzen, damit bestehende Tests nicht zufällig in 429 enden.
8. **Betrieb dokumentieren:** API-Vertrag, Konfigurationsschlüssel, Defaults, Reverse-Proxy-Voraussetzung und die explizite Scope-Begrenzung (Schutz vor Angriffen von derselben IP, nicht vor verteilten Angriffen über viele IPs) in den Systemverwaltungs-Dokumenten ergänzen.

## Konfiguration

| Schlüssel | Typ | Standard | Zweck |
|---|---:|---:|---|
| `RateLimiting:AuthLogin:PermitLimit` | int | `30` | Maximale Login-Requests je Quell-IP und Zeitfenster. |
| `RateLimiting:AuthLogin:WindowSeconds` | int | `30` | Fenstergröße des Login-Rate-Limits in Sekunden. |
| `RateLimiting:AuthSensitive:PermitLimit` | int | `20` | Unverändertes Kontingent für Registrierung und User-Existence-Probe; wird nicht mit Login geteilt. |
| `RateLimiting:AuthSensitive:WindowSeconds` | int | `10` | Unveränderte Fenstergröße der bestehenden `auth-sensitive`-Policy. |
| `ReverseProxy:KnownProxies` | string | leer | Vertrauenswürdige Reverse-Proxy-IPs für korrekte Client-IP-Ermittlung. |
| `ReverseProxy:KnownNetworks` | string | leer | Vertrauenswürdige Reverse-Proxy-Netze für korrekte Client-IP-Ermittlung. |

`QueueLimit = 0` ist Teil der festen Policy-Semantik: Überschüssige Requests werden sofort mit 429 abgelehnt und nicht zwischengespeichert. Die Konfiguration ist anwendungsweit und nicht benutzerspezifisch; Environment-Variablen folgen dem üblichen Doppelunterstrich-Schema, z. B. `RateLimiting__AuthLogin__PermitLimit`.
