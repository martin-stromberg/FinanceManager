# Bestandsaufnahme: Logik

## `RateLimitPolicies`
Datei: `FinanceManager.Web/Infrastructure/RateLimitPolicies.cs`

| Konstante | Wert | Beschreibung |
|-----------|------|--------------|
| `AuthSensitive` | `"auth-sensitive"` | Fixed-Window-Policy pro Quelladresse für anonyme Auth-Endpunkte (Registrierung und User-Existence-Probe) |
| `McpEndpoint` | `"mcp-endpoint"` | Fixed-Window-Policy des `/mcp`-Endpunkts, partitioniert nach Access-Key-Hint bzw. Client-IP |

Eine Konstante `AuthLogin` existiert **nicht**.

## `ProgramExtensions` (Rate-Limiter-Registrierung und Middleware-Pipeline)
Datei: `FinanceManager.Web/ProgramExtensions.cs` (989 Zeilen)

| Methode / Abschnitt | Zeilen | Kurzbeschreibung |
|---------------------|--------|------------------|
| `AddRateLimiter(...)` | 120–154 | Registriert `RejectionStatusCode = 429` sowie die Policies `AuthSensitive` (Fixed Window pro `RemoteIpAddress?.ToString() ?? "unknown"`, `PermitLimit` aus `RateLimiting:AuthSensitive:PermitLimit` Default 20, `Window` aus `RateLimiting:AuthSensitive:WindowSeconds` Default 10 s, `QueueLimit = 0`) und `McpEndpoint` (partitioniert nach MCP-Token-Hint bzw. `mcp-ip:{RemoteIpAddress}`, konfigurierbar über `Mcp:RateLimiting:*`). Es gibt **keinen** `OnRejected`-Callback — der 429-Body ist daher aktuell leer (kein `ApiErrorDto`). Eine Login-Policy ist nicht registriert. |
| Forwarded-Headers-Konfiguration | ~651–689 | `ForwardedHeadersOptions` mit `XForwardedFor \| XForwardedProto`, `ForwardLimit = 1`; `KnownProxies`/`KnownIPNetworks` werden zunächst geleert und ausschließlich aus `ReverseProxy:KnownProxies` / `ReverseProxy:KnownNetworks` (semikolonsepariert) befüllt; ungültige Einträge werden per `LogWarning` ignoriert. Kommentar verweist explizit auf den Schutz der Rate-Limit-Partitionen gegen `X-Forwarded-For`-Spoofing (#456). |
| `app.UseForwardedHeaders(...)` | 689 | Vor `UseRateLimiter` platziert. |
| `app.UseMiddleware<RequestLoggingMiddleware>()` | 690 | Request-Logging |
| `app.UseMiddleware<IpBlockMiddleware>()` | 691 | IP-Sperrenprüfung vor Rate-Limiting |
| `app.UseRateLimiter()` | 692 | Pipeline-Reihenfolge laut Kommentar: RequestLogging → IpBlock → RateLimit → KillSwitch → Auth |

In `appsettings.json` existiert **kein** eigener Top-Level-Abschnitt `RateLimiting` — die Defaults 20/10 sind in `ProgramExtensions.cs` hartkodiert; ein Abschnitt `Mcp:RateLimiting` existiert (Zeilen ~84–98). `ReverseProxy:KnownProxies`/`KnownNetworks` sind mit Leerstrings vorhanden (Zeilen ~155–158).

## `AuthController`
Datei: `FinanceManager.Web/Controllers/AuthController.cs` (182 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `LoginAsync(LoginRequest, CancellationToken)` | public (`[HttpPost("login")]`, Zeilen 51–83) | Validiert ModelState (400), liest `HttpContext.Connection.RemoteIpAddress` für das `LoginCommand`, ruft `_auth.LoginAsync`. Bei Misserfolg generisch `401` mit `ApiErrorDto.Create(Origin, "Err_InvalidCredentials", message)` (Origin `API_Auth`); bei Erfolg Auth-Cookie `FinanceManager.Auth` + `200` mit `AuthOkResponse`. **Kein `[EnableRateLimiting]`-Attribut vorhanden**, keine 429-Response-Dokumentation. |
| `RegisterAsync(RegisterRequest, CancellationToken)` | public (`[HttpPost("register")]`, Zeilen 97–144) | Trägt `[EnableRateLimiting(RateLimitPolicies.AuthSensitive)]` (Zeile 98). Mapping: `403`/`Err_RegistrationDisabled`, `409`/`Err_Conflict_UserAlreadyExists`, sonst generisch `400`/`Err_InvalidRegistration` — jeweils als `ApiErrorDto`. |
| `Logout()` | public (`[HttpPost("logout")]`, Zeilen 153–173) | Cookie-Löschung; Redirect zu `/login` bei Form-Posts, sonst 200. |
| `PrimeTokenCache(...)` | private | Befüllt den JWT-Cache des `JwtCookieAuthTokenProvider`. |

## `UsersController.HasAnyUsersAsync`
Datei: `FinanceManager.Web/Controllers/UsersController.cs` (Zeilen 69–93)

`[HttpGet("exists")]`, `[AllowAnonymous]`, `[EnableRateLimiting(RateLimitPolicies.AuthSensitive)]` (Zeile 71), dokumentiert `429` per `[ProducesResponseType(StatusCodes.Status429TooManyRequests)]`. Vergleichsendpunkt, dessen `AuthSensitive`-Kontingent unverändert bleiben soll.

## `UserAuthService`
Datei: `FinanceManager.Infrastructure/Auth/UserAuthService.cs` (383 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `LoginAsync(LoginCommand, ct)` | public (Zeilen 253–309) | Unbekannter Benutzer → `_ipBlocks.RegisterUnknownUserFailureAsync(ip)` + generisches `"Invalid credentials"`; inaktiver Benutzer → generischer Fehler; `SignInManager.PasswordSignInAsync(..., lockoutOnFailure: true)` mit Identity-Lockout; bei Lockout zusätzlich `_ipBlocks.BlockByAddressAsync(ip, "User failed login threshold reached (Identity lockout)")` und `"Account locked"`; sonst generischer Fehler. Erfolg → Zeitzonen-Update, JWT-Erstellung. |
| `RegisterAsync(RegisterUserCommand, ct)` | public (Zeilen 100–243) | First-User-Admin-Logik unter statischem `s_registrationGate`-Semaphore, Self-Registration-Gate (`AuthOptions.AllowSelfRegistration`), Demo-Daten-Enqueue, JWT-Erstellung. |
| `ChangePasswordAsync(...)` | public | Passwortwechsel mit stabilen Fehlercodes. |
| `NoopIpBlockService` | nested public | No-op-`IIpBlockService` für Legacy-Konstruktoren/Tests. |

Events: keine (keine Event-Publikation/-Subscription). Der Service weiß nichts über HTTP-Rate-Limiting; gedrosselte Requests erreichen ihn künftig nicht mehr.

## `IpBlockMiddleware`
Datei: `FinanceManager.Web/Infrastructure/IpBlockMiddleware.cs` (72 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `InvokeAsync(HttpContext, AppDbContext)` | public | Prüft `RemoteIpAddress` gegen `db.IpBlocks` (`IsBlocked`); bei Sperre `403` mit JSON-Problem-Payload (`title`/`status`/`detail`/`ip`/`traceId`, **kein** `ApiErrorDto`), Pipeline wird nicht fortgesetzt. Läuft in der Pipeline vor `UseRateLimiter`. |

## `ApiErrorFactory`
Datei: `FinanceManager.Web/Infrastructure/ApiErrors/ApiErrorFactory.cs` (98 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `FromArgumentException(origin, ex, localizer)` | public static | `Err_Invalid_{ParamName}` bzw. `Err_InvalidArgument` |
| `FromArgumentOutOfRangeException(origin, ex, localizer)` | public static | `Err_OutOfRange_{ParamName}` bzw. `Err_OutOfRange` |
| `FromDomainValidationException(origin, ex, localizer)` | public static | `ex.Code` bzw. `Err_Validation` |
| `Unexpected(origin, localizer)` | public static | `Err_Unexpected` mit Fallback `API_Common_Err_Unexpected` |
| `ResolveMessage(...)` | private static | Lokalisiert `{origin}_{code}` mit Fallback |

Kein Verwendungspunkt für Rate-Limiting; kein `429`-/Throttling-spezifischer Erzeuger vorhanden.

## `auth.js` (Client-Integration)
Datei: `FinanceManager.Web/wwwroot/auth.js` (48 Zeilen)

| Funktion | Kurzbeschreibung |
|----------|------------------|
| `window.fmAuthLogin(username, password)` | `fetch('api/auth/login', …)` (relativer Pfad) mit `preferredLanguage`/`timeZoneId`. Bei `!resp.ok` wird `data.error` (das Legacy-Feld des `ApiErrorDto`, d. h. der **Code**, nicht die Message) als `error` zurückgegeben: `{ ok: false, error }`. Der HTTP-Statuscode wird **nicht** ausgewertet — ein 429 ist von einem 401 aktuell nicht unterscheidbar; bei leerem 429-Body ist `error` leer. |
| `window.fmAuthLogout()` | POST `api/auth/logout`, gibt `resp.ok` zurück |
| `window.fmAuthIsAuthenticated()` | GET `api/user/settings/profile`, gibt `resp.ok` zurück |

## `Login.razor` (Login-Oberfläche)
Datei: `FinanceManager.Web/Components/Pages/Login.razor` (110 Zeilen)

| Element | Kurzbeschreibung |
|---------|------------------|
| `SubmitAsync()` | Ruft `JS.InvokeAsync<AuthJsResult>("fmAuthLogin", …)`; bei `!result.ok` Anzeige von `result.error` oder Fallback `Localizer["Error_LoginFailed"]`; bei Erfolg `Nav.NavigateTo(AuthReturnUrl.Validate(ReturnUrl) ?? "", forceLoad: true)`. Kein 429-/Throttling-Sonderfall. |
| `AuthJsResult` (nested) | `{ bool ok; string? error; }` — keine Status-/Code-Unterscheidung |
| `OnInitializedAsync` / `OnAfterRender` | Redirect zu `register` (relativ), wenn noch kein Benutzer existiert |

Ressourcen `Resources/Components/Pages/Login.de.resx`: vorhandene Keys `PageTitle`, `Heading`, `Label_Username`, `Label_Password`, `Button_Login`, `Button_Wait`, `Link_RegisterPrompt`, `Link_RegisterNow`, `Error_LoginFailed` („Login fehlgeschlagen."), `Error_Unexpected` — **kein** Throttling-Schlüssel.

## Serverseitige Controller-Ressourcen
Dateien: `FinanceManager.Web/Resources/Controllers/Controller.de.resx` / `Controller.en.resx`

Vorhandene `API_Auth_*`-Keys: `API_Auth_Err_InvalidCredentials` (de Z. 104 / en Z. 106), `API_Auth_Err_RegistrationDisabled`, `API_Auth_Err_Conflict_UserAlreadyExists`, `API_Auth_Err_InvalidRegistration`. **Kein** Key für `Err_LoginRateLimited` oder ähnliches.
