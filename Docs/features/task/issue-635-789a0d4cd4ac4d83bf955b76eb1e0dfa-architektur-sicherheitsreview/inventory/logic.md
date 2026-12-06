# Bestandsaufnahme: Sicherheitsrelevante Logikklassen

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## `UserAuthService`

Datei: `FinanceManager.Infrastructure/Auth/UserAuthService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `RegisterAsync` | `public` | Registriert Benutzer, behandelt Erstbenutzer-/Admin-Logik und erzeugt Authentifizierungsergebnis (`UserAuthService.cs:100`). |
| `LoginAsync` | `public` | Prüft Benutzer, Aktivstatus und Passwort über `SignInManager`; behandelt Identity-Lockout und IP-Fehlversuche (`UserAuthService.cs:253-309`). |
| `ChangePasswordAsync` | `public` | Ändert Passwort über `UserManager.ChangePasswordAsync` und mappt Fehler auf stabile Codes (`UserAuthService.cs:325-345`). |
| `ShouldCreateDemoDataForFirstUser` | `private` | Entscheidet, ob für den ersten Benutzer Demo-Daten erzeugt werden (`UserAuthService.cs:352-353`). |

Abonnierte Events: keine im Code erkennbar.  
Publizierte Events: keine im Code erkennbar.

## `JwtTokenService`

Datei: `FinanceManager.Infrastructure/Auth/JwtTokenService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `CreateToken` | `public` | Erzeugt JWT mit Claims und HMAC-SHA256-Signatur; verlangt `Jwt:Key` und SecurityStamp (`JwtTokenService.cs:56-93`). |

## `JwtOptionsValidator`

Datei: `FinanceManager.Infrastructure/Auth/JwtOptionsValidator.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `Validate` | `public` | Validiert Issuer, Audience, Key und Lifetime; produktionsabhängige Key-/Lifetime-Regeln (`JwtOptionsValidator.cs:35-77`). |

## `JwtTokenValidationParametersFactory`

Datei: `FinanceManager.Infrastructure/Auth/JwtTokenValidationParametersFactory.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `Create` | `public` | Erstellt zentrale `TokenValidationParameters` für Bearer- und Cookie-Tokenvalidierung (`JwtTokenValidationParametersFactory.cs:27-46`). |

## `Pbkdf2IdentityPasswordHasher`

Datei: `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `Hash` | `public` | Erzeugt PBKDF2-HMACSHA256-Hash mit Salt, Iterationen und Key im Speicherformat (`Pbkdf2IdentityPasswordHasher.cs:49-58`). |
| `Verify` | `public` | Parst gespeicherten Hash, berechnet Vergleichs-Hash und nutzt FixedTimeEquals (`Pbkdf2IdentityPasswordHasher.cs:67-97`). |
| `HashPassword` | `public` | Identity-Adapter für `IPasswordHasher<User>` (`Pbkdf2IdentityPasswordHasher.cs:99`). |
| `VerifyHashedPassword` | `public` | Identity-Adapter für Passwortverifikation (`Pbkdf2IdentityPasswordHasher.cs:108-109`). |

## `UserAdminService`

Datei: `FinanceManager.Infrastructure/Auth/UserAdminService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `ListAsync` / `GetAsync` | `public` | Lesen von Benutzerverwaltungsdaten (`UserAdminService.cs:46`, `78`). |
| `CreateAsync` | `public` | Erstellt Benutzer und weist bei Admin-Bedarf die Rolle zu (`UserAdminService.cs:114`). |
| `UpdateAsync` | `public` | Aktualisiert Benutzername, Admin-Flag, Aktivstatus und Sprache; rotiert SecurityStamp bei sicherheitsrelevanten Änderungen (`UserAdminService.cs:191-277`). |
| `ResetPasswordAsync` | `public` | Setzt Passwort zurück und rotiert SecurityStamp (`UserAdminService.cs:300-312`). |
| `UnlockAsync` | `public` | Entsperrt Identity-Lockout (`UserAdminService.cs:324`). |
| `DeleteAsync` | `public` | Löscht Benutzer (`UserAdminService.cs:361`). |
| `SetSymbolAttachmentAsync` | `public` | Setzt Benutzersymbol (`UserAdminService.cs:386`). |
| `EnsureAdmin` | `private` | Erzwingt Admin-Kontext für Verwaltungsoperationen (`UserAdminService.cs:396`). |
| `UpdateSecurityStampOrThrowAsync` | `private` | Zentrale SecurityStamp-Rotation mit Fehlerbehandlung (`UserAdminService.cs:405`). |

## `CurrentUserService`

Datei: `FinanceManager.Web/Services/CurrentUserService.cs`

| Member/Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `UserId` | `public` | Liest Benutzer-ID aus dem aktuellen Principal (`CurrentUserService.cs`). |
| `PreferredLanguage` | `public` | Liest `pref_lang`-Claim (`CurrentUserService.cs:41`). |
| `IsAuthenticated` | `public` | Liest Authentifizierungsstatus aus dem Principal (`CurrentUserService.cs`). |
| `IsAdmin` | `public` | Prüft Rolle `Admin` (`CurrentUserService.cs:52`). |

## `JwtRefreshService` und `JwtRefreshMiddleware`

Dateien: `FinanceManager.Web/Infrastructure/Auth/JwtRefreshService.cs`, `FinanceManager.Web/Infrastructure/Auth/JwtRefreshMiddleware.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `JwtRefreshResult.Success` / `Fail` | `public` | Ergebnisrecords für Refresh-Versuche (`JwtRefreshService.cs:31-47`). |
| `RefreshAsync` | `public` | Lädt Benutzer, prüft serverseitigen Zustand und erzeugt bei Erfolg ein neues Token (`JwtRefreshService.cs:79`). |
| Middleware-`InvokeAsync` | `public` | Prüft Cookie-/Principalzustand und erneuert nahezu abgelaufene Tokens in der Request-Pipeline (`JwtRefreshMiddleware.cs`). |

## `CircuitAuthTokenStore`

Datei: `FinanceManager.Web/Infrastructure/Auth/CircuitAuthTokenStore.cs`

Die Klasse kapselt kurzlebige Tokenübergabe an Blazor-Circuits auf Basis von `IMemoryCache`. Sie wird für den Handshake zwischen erster HTTP-Authentifizierung und Circuit-Initialisierung verwendet; Details zum Tokenfluss sind in [auth.md](auth.md) dokumentiert.

## `IpBlockMiddleware` / `IpBlockService`

Dateien: `FinanceManager.Web/Infrastructure/IpBlockMiddleware.cs` bzw. `FinanceManager.Application/Security/IIpBlockService.cs` mit Infrastrukturimplementierung.

Fakten zum Ist-Verhalten: Loginfehler unbekannter Benutzer werden gezählt, Identity-Lockouts können IP-Blöcke auslösen, und die Middleware ist früh in der Pipeline registriert. Implementierungsnachweise stehen in [auth.md](auth.md) und [security-basics.md](security-basics.md).

## `AttachmentContentPolicy`

Datei: `FinanceManager.Web/Infrastructure/Attachments/AttachmentContentPolicy.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---|---|---|
| `ValidateUploadAsync` | `public` | Validiert Upload-Stream/Inhalt und normalisiert Content-Type (`AttachmentContentPolicy.cs:51`). |
| `IsSafeSvg` | `private` | Prüft SVG-Wurzel und aktive Inhalte per Regex (`AttachmentContentPolicy.cs:199-200`). |
| `IsAllowed` | `private` | Prüft normalisierten MIME-Typ gegen Whitelist (`AttachmentContentPolicy.cs:203`). |

## `BackupService`

Datei: `FinanceManager.Infrastructure/Backups/BackupService.cs`

Zentrale vorhandene Verhalten:

- Erstellung von ZIP/NDJSON-Backups (`BackupService.cs:109-141`)
- Upload mit Datei-/Größenprüfung und Validierung (`BackupService.cs:154-194`)
- benutzerbezogene Listen-, Download-, Lösch- und Restore-Pfade (`BackupService.cs:225-315`)
- ZIP-/NDJSON-Validierung mit Größen-, Eintrags-, Kompressionsraten- und Versionsgrenzen (`BackupService.cs:366-501`)

Details stehen in [architektur.md](architektur.md) und [security-basics.md](security-basics.md).
