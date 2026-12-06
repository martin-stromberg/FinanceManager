# Bestandsaufnahme: Sicherheitsrelevante Interfaces

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## `IUserAuthService`

Datei: `FinanceManager.Application/Users/IUserAuthService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---|---|---|---|
| `RegisterAsync` | `RegisterUserCommand command`, `CancellationToken ct` | `Task<Result<AuthResult>>` | Registriert einen Benutzer und liefert bei Erfolg ein Authentifizierungsergebnis (`IUserAuthService.cs:11-20`). |
| `LoginAsync` | `LoginCommand command`, `CancellationToken ct` | `Task<Result<AuthResult>>` | Authentifiziert Benutzername/Passwort und erzeugt bei Erfolg ein Authentifizierungsergebnis (`IUserAuthService.cs:22-31`). |
| `ChangePasswordAsync` | `Guid userId`, `string currentPassword`, `string newPassword`, `CancellationToken ct` | `Task<Result>` | Ändert ein Passwort nach Prüfung des bisherigen Passworts; definierte Fehlercodes sind im Contract dokumentiert (`IUserAuthService.cs:33-46`). |

## `IJwtTokenService`

Datei: `FinanceManager.Infrastructure/Auth/JwtTokenService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---|---|---|---|
| `CreateToken` | `Guid userId`, `string username`, `bool isAdmin`, `string securityStamp`, `out DateTime expiresUtc`, optional `preferredLanguage`, `timeZoneId` | `string` | Erzeugt ein signiertes JWT mit Benutzer-, Admin-, SecurityStamp- und optionalen Sprach-/Zeitzonen-Claims (`JwtTokenService.cs:12-27`). |

## `IPasswordHashingService`

Datei: `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---|---|---|---|
| `Hash` | `string password` | `string` | Erzeugt einen gesalzenen Passwort-Hash inklusive Algorithmus-/Salt-Metadaten (`Pbkdf2IdentityPasswordHasher.cs:13-22`). |
| `Verify` | `string providedPassword`, `string storedHash` | `bool` | Prüft ein Klartextpasswort gegen einen gespeicherten Hash (`Pbkdf2IdentityPasswordHasher.cs:24-29`). |

## `ICurrentUserService`

Datei: `FinanceManager.Application/ICurrentUserService.cs`

| Member | Typ | Zweck |
|---|---|---|
| `UserId` | `Guid` | Identifier des aktuell authentifizierten Benutzers (`ICurrentUserService.cs:9-12`). |
| `PreferredLanguage` | `string?` | Bevorzugte Sprache/Kultur des aktuellen Benutzers (`ICurrentUserService.cs:14-18`). |
| `IsAuthenticated` | `bool` | Gibt an, ob der aktuelle Kontext authentifiziert ist (`ICurrentUserService.cs:20-23`). |
| `IsAdmin` | `bool` | Gibt an, ob der aktuelle Benutzer administrativ berechtigt ist (`ICurrentUserService.cs:25-28`). |

## `IIpBlockService`

Datei: `FinanceManager.Application/Security/IIpBlockService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---|---|---|---|
| `ListAsync` | `bool? onlyBlocked`, `CancellationToken ct` | `Task<IReadOnlyList<IpBlockDto>>` | Listet IP-Block-Einträge gefiltert nach Blockierstatus (`IIpBlockService.cs:8-14`). |
| `CreateAsync` | `string ipAddress`, `string? reason`, `bool isBlocked`, `CancellationToken ct` | `Task<IpBlockDto>` | Erstellt einen IP-Block-Eintrag (`IIpBlockService.cs:16-26`). |
| `UpdateAsync` | `Guid id`, `string? reason`, `bool? isBlocked`, `CancellationToken ct` | `Task<IpBlockDto?>` | Aktualisiert Grund/Blockierstatus eines Eintrags (`IIpBlockService.cs:28-37`). |
| `BlockAsync` | `Guid id`, `string? reason`, `CancellationToken ct` | `Task<bool>` | Markiert einen Eintrag als blockiert (`IIpBlockService.cs:39-47`). |
| `UnblockAsync` | `Guid id`, `CancellationToken ct` | `Task<bool>` | Hebt eine Blockierung auf (`IIpBlockService.cs:49-56`). |
| `ResetCountersAsync` | `Guid id`, `CancellationToken ct` | `Task<bool>` | Setzt Fehlversuchszähler zurück (`IIpBlockService.cs:58-65`). |
| `DeleteAsync` | `Guid id`, `CancellationToken ct` | `Task<bool>` | Löscht einen Eintrag (`IIpBlockService.cs:67-74`). |
| `RegisterUnknownUserFailureAsync` | `string ipAddress`, `CancellationToken ct` | `Task` | Registriert Login-Fehlversuche unbekannter Benutzer je IP (`IIpBlockService.cs:76-84`). |
| `BlockByAddressAsync` | `string ipAddress`, `string? reason`, `CancellationToken ct` | `Task` | Blockiert eine IP-Adresse unmittelbar und erstellt bei Bedarf einen Eintrag (`IIpBlockService.cs:86-95`). |
