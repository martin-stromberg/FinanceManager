# Bestandsaufnahme: Authentifizierung, Autorisierung und Session-Verhalten

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## Konfiguration und Validierung der JWT-Optionen

- Die JWT-Standards sind Issuer `financemanager`, Audience `financemanager` und Lebensdauer `30` Minuten (`FinanceManager.Web/appsettings.json:21-24`, `FinanceManager.Web/appsettings.Production.json:17-21`).
- Der Produktionskonfiguration fehlt ein `Jwt:Key`; `appsettings.json:21-22` enthält einen leeren Schlüssel. `appsettings.Development.json:8-9` enthält den Platzhalter `PLEASE_REPLACE_WITH_LONG_RANDOM_256BIT_SECRET_BASE64`.
- `JwtOptionsValidator` fordert mindestens 32 Bytes Schlüsselmaterial in produktionsähnlichen Umgebungen, lehnt bekannte Platzhalter ab und begrenzt die Tokenlebensdauer dort auf maximal 1440 Minuten (`FinanceManager.Infrastructure/Auth/JwtOptionsValidator.cs:13`, `FinanceManager.Infrastructure/Auth/JwtOptionsValidator.cs:31-77`).
- Tokens werden mit einem symmetrischen Schlüssel und `HmacSha256` signiert (`FinanceManager.Infrastructure/Auth/JwtTokenService.cs:68-91`).
- Die Validierung prüft Issuer, Audience, Lebensdauer und Signaturschlüssel; `ClockSkew` beträgt 10 Sekunden (`FinanceManager.Infrastructure/Auth/JwtTokenValidationParametersFactory.cs:35-45`).

## Token-Claims und Sicherheitsstempel

- `JwtTokenService` erzeugt Claims für Benutzer-ID, Benutzername, Admin-Status, SecurityStamp sowie optionale Sprache/Zeitzone und setzt die Ablaufzeit aus `LifetimeMinutes` (`FinanceManager.Infrastructure/Auth/JwtTokenService.cs:55-93`).
- Während der Bearer-Validierung werden Benutzer und SecurityStamp serverseitig nachgeladen; Abweichungen führen zu `context.Fail(...)`. Admin- und Benutzername-Claims werden aus dem aktuellen Datenbankzustand synchronisiert (`FinanceManager.Web/ProgramExtensions.cs:341-367`).
- Bei Benutzeraktualisierungen, Rollenänderungen, Passwort-Reset und Deaktivierung wird der SecurityStamp über `UserManager.UpdateSecurityStampAsync` rotiert (`FinanceManager.Infrastructure/Auth/UserAdminService.cs:214-277`, `FinanceManager.Infrastructure/Auth/UserAdminService.cs:300-312`, `FinanceManager.Infrastructure/Auth/UserAdminService.cs:405-411`).
- `JwtRefreshMiddleware` ist in der Pipeline nach Authentifizierung/Autorisierung registriert und erneuert nahezu abgelaufene Token über das Auth-Cookie (`FinanceManager.Web/ProgramExtensions.cs:801-810`; Implementierung `FinanceManager.Web/Infrastructure/Auth/JwtRefreshMiddleware.cs`).

## Cookie- und Browser-Verhalten

- Login und Registrierung setzen das Cookie `FinanceManager.Auth` mit `HttpOnly=true`, `SameSite=Lax` und `Secure = Request.IsHttps`; die JSON-Antwort enthält Benutzername, Admin-Flag und Ablaufzeit, nicht das Token selbst (`FinanceManager.Web/Controllers/AuthController.cs:25`, `FinanceManager.Web/Controllers/AuthController.cs:70-82`, `FinanceManager.Web/Controllers/AuthController.cs:132-143`).
- Logout löscht dasselbe Cookie mit denselben Flags (`FinanceManager.Web/Controllers/AuthController.cs:151-165`).
- Der Bearer-Handler akzeptiert zusätzlich zum Authorization-Header das Cookie als Tokenquelle in `OnMessageReceived` (`FinanceManager.Web/ProgramExtensions.cs:317-337`).
- Für den Blazor-Circuit-Handshake existiert `CircuitAuthTokenStore` auf Basis von `IMemoryCache`; Tokens werden mit einem kurzlebigen Einmalcode übergeben und beim Zugriff entfernt (`FinanceManager.Web/Infrastructure/Auth/CircuitAuthTokenStore.cs`). LocalStorage wird für Auth-Tokens nicht verwendet; der E2E-Test `KpiLocalStorageE2ETests.cs` betrifft KPI-Cache-Daten, nicht Authentifizierung.

## Passwort-Hashing und Login-Schutz

- Passwörter werden als PBKDF2-HMACSHA256 mit formatiertem Hash `algo.iterations.salt.key` gespeichert; die Konstanten sind 100.000 Iterationen, 16 Bytes Salt und 32 Bytes Key (`FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs:33-58`).
- Die Verifikation liest die im Hash gespeicherte Iterationszahl und nutzt FixedTimeEquals (`FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs:67-97`).
- ASP.NET Identity ist mit Lockout konfiguriert: standardmäßig 5 Minuten, maximal 3 Fehlversuche, Lockout für neue Benutzer aktiviert; Passwortstandard: Ziffer erforderlich, Länge 8, kein nichtalphanumerisches Zeichen zwingend (`FinanceManager.Web/ProgramExtensions.cs:379-396`; konfigurierbar über `Identity:*`).
- `UserAuthService.LoginAsync` verwendet `SignInManager.PasswordSignInAsync(..., lockoutOnFailure: true)`. Bei Lockout wird optional die Client-IP blockiert; Login-Fehler werden als generische `Invalid credentials` zurückgegeben (`FinanceManager.Infrastructure/Auth/UserAuthService.cs:253-291`).
- Unbekannte Benutzernamen werden über `IIpBlockService.RegisterUnknownUserFailureAsync` als IP-Fehlversuch gezählt (`FinanceManager.Infrastructure/Auth/UserAuthService.cs:257-265`).
- Für auth-sensitive Endpunkte existiert eine Fixed-Window-Rate-Limit-Policy `auth-sensitive` mit Standardwerten 20 Requests je 10 Sekunden und ohne Queue; sie wird an Registrierung und Benutzerpasswort-Endpunkten aktiviert (`FinanceManager.Web/ProgramExtensions.cs:120-131`, `FinanceManager.Web/Infrastructure/RateLimitPolicies.cs:12`, `FinanceManager.Web/Controllers/AuthController.cs:97-99`, `FinanceManager.Web/Controllers/UsersController.cs:71`).

## Registrierung und Administrationsrechte

- Self-Registration ist konfigurationsgesteuert; in `appsettings.json` ist `Auth:AllowSelfRegistration` auf `false` gesetzt (`FinanceManager.Web/appsettings.json:74-75`). `UserAuthService.RegisterAsync` prüft innerhalb einer statischen Registrierungssperre, ob bereits Benutzer existieren; wenn nicht der erste Benutzer angelegt wird und `AllowSelfRegistration` deaktiviert ist, wird `AuthErrorCodes.RegistrationDisabled` zurückgegeben (`FinanceManager.Infrastructure/Auth/UserAuthService.cs:110-125`). Der `AuthController` bildet diesen Code auf HTTP 403 ab (`FinanceManager.Web/Controllers/AuthController.cs:106-129`).
- Der erste Benutzer wird mit Admin-Flag erstellt; die Registrierung versucht zusätzlich, die Identity-Rolle `Admin` sicherzustellen und zuzuweisen (`FinanceManager.Infrastructure/Auth/UserAuthService.cs:127-130`, `195-219`). Die Admin-Rolle wird zudem beim Anwendungsstart sichergestellt (`FinanceManager.Web/ProgramExtensions.cs:924-928`).
- Benutzer haben ein `Active`-Flag; inaktive Benutzer können sich nicht anmelden (`FinanceManager.Infrastructure/Auth/UserAuthService.cs:268-272`).

## MCP-PAT-Authentifizierung

- Für `/mcp` existiert ein eigenes Authentication-Scheme. Es wird zusätzlich zur JWT-Authentifizierung registriert und in einer Authorization-Policy verwendet (`FinanceManager.Web/ProgramExtensions.cs:430-437`).
- MCP-PATs haben das Format `fm_mcp_<hint>_<secret>`; der nicht geheime Hint wird zum Auflösen des Access-Datensatzes verwendet (`FinanceManager.Web/Mcp/McpAuthHandler.cs:17-23`, `FinanceManager.Infrastructure/Mcp/McpTokenIssuer.cs:9-16`).
- Das Secret wird als PBKDF2-HMACSHA256-Hash im Format `pbkdf2|<iterations>|<salt-b64>|<key-b64>` gespeichert; die Iterationszahl ist über `Mcp:TokenHash:Iterations` konfigurierbar, Standard in `appsettings.json` ist 100000 (`FinanceManager.Infrastructure/Mcp/McpTokenHasher.cs:9-14`, `FinanceManager.Web/appsettings.json:80-83`).
- Bei jeder MCP-Anfrage werden Secret, Status, Ablauf, Revocation und IP-Bindung serverseitig geprüft; Fehler erzeugen einheitlich 401 und nicht-geheimnisbezogene Fehlversuche werden in IP-Zähler/Audit geschrieben (`FinanceManager.Web/Mcp/McpAuthHandler.cs:56-99`, `123-140`).
- MCP-Zugriffsdatensätze werden benutzerbezogen über `OwnerUserId` verwaltet; Scopes, Filter, Aktivierung/Deaktivierung, Tokenrotation und Revoke sind in `McpAccessService` implementiert (`FinanceManager.Infrastructure/Mcp/McpAccessService.cs:60-118`, `146-204`, `272-342`).
- MCP besitzt zwei datenbankgestützte globale Schalter: `Enabled` und `WriteAccessEnabled`. Beide defaulten auf `false`; `McpSettings` ist ausdrücklich als globaler benutzerübergreifender Datenpool ohne `OwnerUserId` dokumentiert (`FinanceManager.Domain/Mcp/McpSettings.cs:4-17`, `28-58`). Der Read-Path materialisiert keine fehlende Zeile und behandelt sie als ausgeschaltet (`FinanceManager.Infrastructure/Mcp/McpSettingsService.cs`).

## Controller-Autorisierung

- Die API-Controller verwenden überwiegend `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]` oder `[Authorize]`; Beispiele sind `AccountsController`, `UsersController`, `AttachmentsController` und fachliche Controller unter `FinanceManager.Web/Controllers`.
- Bewusste Ausnahmen/sondergelagerte Endpunkte:
  - `AuthController` ohne Controller-weites `[Authorize]`, da Login/Registrierung anonym erreichbar sein müssen (`FinanceManager.Web/Controllers/AuthController.cs`).
  - `HealthController` mit `[AllowAnonymous]` (`FinanceManager.Web/Controllers/HealthController.cs`).
  - `SecurityTxtController` für Well-known-Endpunkte ohne Authentifizierung (`FinanceManager.Web/Controllers/SecurityTxtController.cs`).
  - `AttachmentsController.DownloadAsync` ist `[AllowAnonymous]`. Authentifizierte Benutzer laden über ihren Owner-Kontext; anonyme Downloads benutzerbezogener Anhänge benötigen ein downloadspezifisches, per ASP.NET Core Data Protection geschütztes Token mit Attachment-ID, Owner-ID und Ablauf (`FinanceManager.Web/Controllers/AttachmentsController.cs:248-260`, `277-331`). Zusätzlich werden IDs aus dem dokumentierten globalen `StandardSymbolCatalog` ohne Authentifizierung als statische Assets ausgeliefert (`FinanceManager.Web/Controllers/AttachmentsController.cs:282-300`).
  - `HelpController` besitzt kein klassisches `[Authorize]` auf Controllerebene, enthält aber Integritätsprüfungen und HTML-Sanitization (`FinanceManager.Web/Controllers/HelpController.cs`).
- Fachliche Services erhalten die Benutzer-ID aus `CurrentUserService`/Auth-Kontext und filtern serverseitig auf `OwnerUserId`; Beispiele sind Konto-, Kontakt-, Wertpapier-, Budget- und Posting-Services. Die Projektregel verlangt, dass UserIds nicht aus Client-Parametern übernommen werden (`AGENT.md`, Abschnitt „Benutzerbezug der Datensätze“).

## Authentifizierungsnahe Middleware-Reihenfolge

`ConfigureMiddleware` nutzt u. a. folgende Reihenfolge: Forwarded Headers, Request Logging, IP-Block-Middleware, HTTPS/HSTS je Umgebung, statische Dateien/Routing, `UseAuthentication`, `UseAuthorization`, CSRF-Cookie-Schutz, JWT-Refresh, Authentication-Redirect, Controller-Mapping (`FinanceManager.Web/ProgramExtensions.cs:626-833`).
