# Bestandsaufnahme: Security — Rate-Limiting auf den Login-Endpunkt

Analysiert wurde der bestehende Projektcode rund um Authentifizierung, Rate-Limiting und die Login-Oberfläche, bezogen auf die Anforderung, den anonymen Endpunkt `POST /api/auth/login` mit einer eigenen Fixed-Window-Rate-Limiting-Policy `RateLimitPolicies.AuthLogin` (partitioniert pro Client-IP, 429 mit `ApiErrorDto`, lokalisierte UI-Meldung) zu schützen (`requirement.md`, Issue #658).

## Zusammenfassung

**Vorhanden:**

- Eine generische Rate-Limiting-Infrastruktur in `ProgramExtensions.AddRateLimiter` mit `RejectionStatusCode = 429` und zwei benannten Fixed-Window-Policies (`AuthSensitive` für Registrierung/User-Existence-Probe, `McpEndpoint`), beide partitioniert u. a. nach `RemoteIpAddress` mit Fallback-Partition `"unknown"` bei fehlender Adresse.
- Die Middleware-Pipeline ist bereits korrekt geordnet: `UseForwardedHeaders` (Zeile 689) liegt vor `UseRateLimiter` (Zeile 692); Forwarded Headers werden nur von explizit vertrauenswürdigen Proxys/Netzen (`ReverseProxy:KnownProxies`/`KnownNetworks`, `ForwardLimit = 1`) honoriert — der Spoofing-Schutz für die IP-Partitionierung existiert also bereits (Kommentar verweist auf #456).
- `[EnableRateLimiting(RateLimitPolicies.AuthSensitive)]` als etabliertes Muster an `AuthController.RegisterAsync` und `UsersController.HasAnyUsersAsync`; letzterer dokumentiert 429 bereits per `[ProducesResponseType]`.
- Der standardisierte Fehlervertrag `ApiErrorDto` (origin/code/message plus Legacy-Feld `Error` = code) und die `ApiErrorFactory`; serverseitige Lokalisierung über `Controller.de/en.resx` mit `API_Auth_*`-Keys.
- Identity-Lockout (`lockoutOnFailure: true`), IP-Zählung/-Blockierung (`IIpBlockService.RegisterUnknownUserFailureAsync`/`BlockByAddressAsync`) und generische 401-Fehlersemantik in `UserAuthService.LoginAsync`; `IpBlockMiddleware` (403 bei gesperrter IP) läuft vor dem Rate-Limiter.
- Testinfrastruktur mit hohen Rate-Limit-Testgrenzen: `TestWebApplicationFactory` setzt `RateLimiting:AuthSensitive:PermitLimit = 100000`, `PlaywrightWebAppFixture` setzt `RateLimiting__AuthSensitive__PermitLimit = 100000` — jeweils mit Kommentar zur 429-Flake-Vermeidung. `AuthRateLimitingTests` zeigt das Override-Muster für niedrige Testlimits (`ConfigurationOverrides`).
- Dokumentierte Bestandsregeln in `Docs/help/systemverwaltung-und-setup/` (api.md, installation.md, business-rules.md, troubleshooting.md) zur `auth-sensitive`-Policy und zur Reverse-Proxy-Konfiguration.

**Fehlt offensichtlich noch:**

- Keine Konstante `RateLimitPolicies.AuthLogin`, keine Login-Policy in `AddRateLimiter`, kein `[EnableRateLimiting]` an `AuthController.LoginAsync` — der Login-Endpunkt ist aktuell **nicht** ratenlimitiert.
- Kein standardisierter 429-Body: Es existiert kein `OnRejected`-Callback, die aktuellen 429-Antworten haben leeren Body (kein `ApiErrorDto`); kein Fehlercode `Err_LoginRateLimited` in den Controller-Ressourcen.
- Keine Konfigurationsschlüssel `RateLimiting:AuthLogin:*` (in `appsettings.json` existiert kein Top-Level-`RateLimiting`-Abschnitt; die `AuthSensitive`-Defaults 20/10 sind in `ProgramExtensions.cs` hartkodiert).
- `auth.js`/`fmAuthLogin` wertet den HTTP-Status nicht aus und gibt nur `{ ok, error }` zurück — ein 429 ist von generischen Login-Fehlern nicht unterscheidbar; `Login.razor` kennt keinen Drosselungsfall, in `Login.de/en.resx` fehlt der Throttling-Text.
- Keine hohen `AuthLogin`-Testgrenzen in `TestWebApplicationFactory`/`PlaywrightWebAppFixture` und keine Integrationstests für Login-Drosselung, Kontingent-Trennung oder 429-Fehlerbody (bestehende Tests prüfen nur Statuscodes).
- Keine Berichte in den Systemverwaltungs-Dokumenten zum Login-Rate-Limit.

**Test-Ausgangszustand:** Unit-Tests 3156/3156 und Integrationstests 203/203 erfolgreich, jeweils 0 Fehlschläge/Übersprünge — keine bekannten preexisting Fehler in diesen Suiten. Die Playwright-E2E-Suite wurde nicht ausgeführt (Laufzeit; Ausgangszustand unbekannt). Details und Nachweise: [inventory/tests.md](inventory/tests.md).

## Details

- [Datenmodell / DTOs](inventory/models.md)
- [Logik](inventory/logic.md)
- [Interfaces](inventory/interfaces.md)
- [Tests](inventory/tests.md)

Keine projektweite Konventionsänderung: Die Anforderung nutzt die bestehende Partitionierungs-/Forwarded-Headers-Konvention unverändert weiter, daher entfällt ein Querschnittsdokument. Relevante Enums sind nicht betroffen (kein Enum-Bezug in der Anforderung).
