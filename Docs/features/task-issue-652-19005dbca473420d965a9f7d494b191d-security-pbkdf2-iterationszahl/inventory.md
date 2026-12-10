# Bestandsaufnahme

## Zentrale Komponente

`FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`

- Implementiert `IPasswordHasher<User>` (ASP.NET Identity) und `IPasswordHashingService` (intern, bool-API).
- Konstanten: `Iterations = 100_000` (hartkodiert, `private const`), `SaltSize = 16`, `KeySize = 32`.
- Hash-Format: `pbkdf2|<iterations>|<salt-b64>|<key-b64>` — Iterationszahl ist pro Hash gespeichert.
- `Verify` liest die Iterationszahl aus dem gespeicherten Hash → Abwärtskompatibilität von Hause aus gegeben; malformed Hashes liefern `false` statt Exception.
- `VerifyHashedPassword` mappt `Verify` aktuell auf `Success`/`Failed` — **niemals** `SuccessRehashNeeded`.
- Registrierung: `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs` (Scoped, beide Interfaces) und `FinanceManager.Web/ProgramExtensions.cs` (Identity-Hasher).

## Verwendungsstellen

- `UserAuthService.RegisterAsync` — Neuregistrierung hasht über `_passwordHasher.Hash` (direkt, neuer Sollwert greift automatisch).
- `UserAuthService.LoginAsync` — Login über `SignInManager.PasswordSignInAsync(user, password, isPersistent: false, lockoutOnFailure: true)`. Identity-intern: `UserManager.CheckPasswordAsync` → `IPasswordHasher<User>.VerifyHashedPassword`; bei `SuccessRehashNeeded` hasht `UserManager` automatisch neu und persistiert über `UpdateUserAsync`. Der Rehash-Pfad existiert also infrastrukturell bereits vollständig — es fehlt nur die Rückgabe des Enum-Werts.
- `UserAdminService` — Benutzeranlage (Zeile 128) und Passwort-Reset (Zeile 311) über `_passwordHasher.Hash` → neuer Sollwert greift automatisch.
- `FinanceManager.Tests.E2E/Helpers/TestUserSeeder.cs` — seeded Benutzer direkt mit `new Pbkdf2IdentityPasswordHasher().Hash(password)` in SQLite-DBs; E2E-Tests sind von der Iterationszahl betroffen (Seed-Zeit + jeder UI-Login).
- `McpTokenHasher` — gleiches Hash-Format, aber **eigene, konfigurierbare** Iterationszahl (`Mcp:TokenHash:Iterations`, Default 100.000, `Math.Max(1, …)`-Floor). Keine Kopplung an die Passwort-Hasher-Konstante — die Passwort-Änderung berührt MCP nicht.

## Schutzmechanismen im Login-Pfad (DoS-Kontext)

- Identity-Lockout (`lockoutOnFailure: true`), `IIpBlockService` (IP-Block nach Fehlerschwelle).
- Korrektur nach Plan-Check: Das Rate-Limiting `RateLimitPolicies.AuthSensitive` hängt nur an Registrierungs-/Probe-Endpunkten (`AuthController.cs:97-99`); der Login-Endpunkt (`AuthController.LoginAsync`) hat **kein** eigenes Rate-Limiting — DoS-Mitigation des Logins beruht auf Lockout + IP-Block. Das ändert nichts an der Umsetzung, schärft aber die Risikobewertung.

## Tests

`FinanceManager.Tests/Auth/Pbkdf2PasswordHasherTests.cs` — 5 Tests:

1. Salt-Zufälligkeit (zwei Hashes gleichen Passworts unterscheiden sich, beide verifizieren) — erwartet `PasswordVerificationResult.Success` bei frisch erzeugtem Hash.
2. Verifikation korrektes Passwort → `Success`.
3. Verifikation falsches Passwort → `Failed`.
4. Malformed Hashes (Theory) → `Failed`.
5. Format-Pinning: 4 Segmente, `iterations > 50_000` (Sicherheitsuntergrenze), Salt 16 B, Key 32 B.

Wichtig: Tests 1+2 erwarten `Success` bei einem frisch mit dem aktuellen Sollwert erzeugten Hash — mit korrekter Implementierung (Rehash-Flag nur bei *veralteter* Iterationszahl) bleiben sie unverändert grün.

## Querschnittsliste (musterweite Erfassung)

Das Hash-Format `pbkdf2|…` wird an folgenden Stellen erzeugt/verifiziert — alle erfassen, keine weitere Stelle erzeugt Passwort-Hashes:

| Stelle | Zweck | Betroffen? |
|--------|-------|-----------|
| `Pbkdf2IdentityPasswordHasher` | Benutzerpasswörter | **Ja — Kern der Änderung** |
| `McpTokenHasher` | MCP-Token-Secrets | Nein — eigene konfigurierbare Iterationszahl, bewusst ausgenommen |
| `TestUserSeeder` (E2E) | Test-Benutzer-Seeding | Indirekt — nutzt den Passwort-Hasher, Laufzeit-Effekt |

## Weitere Beobachtungen

- `EnumCoverageTests`: `PasswordVerificationResult` ist ein Microsoft-Identity-Enum, kein Projekt-Enum — keine Enum-Coverage-Ergänzung nötig.
- Keine EF-Migration nötig: gespeichert wird weiterhin ein String im selben Format.
- Backup/Restore: Passwort-Hashes sind nicht Gegenstand des Benutzer-Backups (kein BackupDto-Feld) — AGENT.md-Backupregel nicht betroffen.
- Keine UI-Änderung: kein Razor/ViewModel/Styles betroffen → Usability-Review nicht anwendbar, keine E2E-Screenshots erforderlich. UI-interne Login-Maske bleibt unverändert.
