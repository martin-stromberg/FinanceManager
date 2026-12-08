# Bestandsaufnahme: Datenmodelle / DTOs

## `ApiErrorDto`
Datei: `FinanceManager.Shared/Dtos/Common/ApiErrorDto.cs`

Record: `public sealed record ApiErrorDto(string? origin, string? code, string? message)`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `origin` | `string?` | Herkunftskennung (z. B. `API_Auth`), scoping der Fehlercodes für die Lokalisierung |
| `code` | `string?` | Maschinenlesbarer stabiler Fehlercode (z. B. `Err_InvalidCredentials`) |
| `message` | `string?` | Menschenlesbare, bevorzugt serverseitig lokalisierte Meldung |
| `Error` | `string?` | Legacy-Kompatibilitätseigenschaft, gibt `code` zurück; ältere Clients erwarten ein `error`-JSON-Feld |
| `Create(origin, code, message)` | statische Factory | Erzeugt standardisierte Fehlerantwort |

Wird u. a. verwendet von `AuthController.LoginAsync` (401 mit Code `Err_InvalidCredentials`), `AuthController.RegisterAsync` und `ApiErrorFactory`. Es existiert kein spezifischer Code für ein Login-Rate-Limit (`Err_LoginRateLimited` o. ä. ist nicht vorhanden).

## `LoginRequest`
Datei: `FinanceManager.Shared/Dtos/Users/LoginRequest.cs` (Zeile 13)

Record: `public sealed record LoginRequest(...)`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Username` | `string` | Benutzername (Validierung per DataAnnotations) |
| `Password` | `string` | Passwort |
| `PreferredLanguage` | `string?` | Optionaler Sprachhinweis des Clients |
| `TimeZoneId` | `string?` | Optionale Zeitzonen-ID des Clients |

Wird in `auth.js` (`fmAuthLogin`) per `fetch('api/auth/login', …)` befüllt und in `AuthController.LoginAsync` konsumiert.

## `LoginCommand`
Datei: `FinanceManager.Application/Users/UserDtos.cs` (Zeile 17)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Username` | `string` | Benutzername |
| `Password` | `string` | Passwort |
| `IpAddress` | `string?` | Quell-IP des Clients (wird in `AuthController.LoginAsync` aus `HttpContext.Connection.RemoteIpAddress` befüllt, Zeile 59) |
| `PreferredLanguage` | `string?` | Sprachhinweis |
| `TimeZoneId` | `string?` | Zeitzonen-Hinweis |

## `AuthResult`
Datei: `FinanceManager.Application/Users/UserDtos.cs` (Zeile 71)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `UserId` | `Guid` | Benutzer-ID |
| `Username` | `string` | Benutzername |
| `IsAdmin` | `bool` | Admin-Flag |
| `Token` | `string` | JWT |
| `ExpiresUtc` | `DateTime` | Token-Ablauf |

## `IpBlockDto`
Datei: `FinanceManager.Shared/Dtos/Security/IpBlockDto.cs` (Zeile 16)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Eindeutige ID des IP-Sperr-Eintrags |
| `IpAddress` | `string` | IPv4-/IPv6-Adresse |
| `IsBlocked` | `bool` | Aktueller Sperrstatus |
| `BlockedAtUtc` | `DateTime?` | Zeitpunkt der Sperre |
| `BlockReason` | `string?` | Optionaler Sperrgrund |
| `UnknownUserFailedAttempts` | `int` | Fehlversuche unbekannter Benutzer seit letztem Reset |
| `UnknownUserLastFailedUtc` | `DateTime?` | Zeitpunkt des letzten Fehlversuchs |
| `CreatedUtc` / `ModifiedUtc` | `DateTime` / `DateTime?` | Anlage-/Änderungszeitpunkt |

Persistenter IP-Sperr-Eintrag (Datenbanktabelle `IpBlocks`, abgefragt in `IpBlockMiddleware` über `db.IpBlocks`) — der bestehende, vom ASP.NET-Core-Rate-Limiting getrennte Sperrmechanismus.
