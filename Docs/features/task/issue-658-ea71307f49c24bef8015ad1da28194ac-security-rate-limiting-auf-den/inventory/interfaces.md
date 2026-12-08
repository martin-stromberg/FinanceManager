# Bestandsaufnahme: Interfaces

## `IUserAuthService`
Datei: `FinanceManager.Application/Users/IUserAuthService.cs` (im Ordner `FinanceManager.Application/Users`)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `RegisterAsync` | `RegisterUserCommand command`, `CancellationToken ct` | `Task<Result<AuthResult>>` | Registrierung mit JWT bei Erfolg |
| `LoginAsync` | `LoginCommand command`, `CancellationToken ct` | `Task<Result<AuthResult>>` | Authentifizierung mit JWT bei Erfolg; generische Fehlerstrings |
| `ChangePasswordAsync` | `Guid userId`, `string currentPassword`, `string newPassword`, `CancellationToken ct` | `Task<Result>` | Passwortwechsel mit stabilen Fehlercodes |

Implementiert von `UserAuthService` (`FinanceManager.Infrastructure/Auth/UserAuthService.cs`); konsumiert von `AuthController`.

## `IIpBlockService`
Datei: `FinanceManager.Application/Security/IIpBlockService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ListAsync` | `bool? onlyBlocked`, `CancellationToken ct` | `Task<IReadOnlyList<IpBlockDto>>` | Listet IP-Sperr-Einträge |
| `CreateAsync` | `string ipAddress`, `string? reason`, `bool isBlocked`, `CancellationToken ct` | `Task<IpBlockDto>` | Legt Eintrag an |
| `UpdateAsync` | `Guid id`, `string? reason`, `bool? isBlocked`, `CancellationToken ct` | `Task<IpBlockDto?>` | Aktualisiert Eintrag |
| `BlockAsync` | `Guid id`, `string? reason`, `CancellationToken ct` | `Task<bool>` | Markiert Eintrag als blockiert |
| `UnblockAsync` | `Guid id`, `CancellationToken ct` | `Task<bool>` | Hebt Blockierung auf |
| `ResetCountersAsync` | `Guid id`, `CancellationToken ct` | `Task<bool>` | Setzt Fehlerzähler zurück |
| `DeleteAsync` | `Guid id`, `CancellationToken ct` | `Task<bool>` | Löscht Eintrag |
| `RegisterUnknownUserFailureAsync` | `string ipAddress`, `CancellationToken ct` | `Task` | Zählt Login-Fehlversuche unbekannter Benutzer pro IP (aufgerufen aus `UserAuthService.LoginAsync`) |
| `BlockByAddressAsync` | `string ipAddress`, `string? reason`, `CancellationToken ct` | `Task` | Sofortige IP-Sperre nach Adresse (aufgerufen aus `UserAuthService.LoginAsync` bei Identity-Lockout) |

Separater, persistenter Sperrmechanismus (DB-Tabelle `IpBlocks`), unabhängig vom ASP.NET-Core-Rate-Limiting; laut Anforderung unverändert zu belassen.
