# Plan-Prüfung

Status: Plan lückenhaft

## Geprüfte Kriterien

- [x] **Neue Hashes mit 600.000 Iterationen:** Abgedeckt. Der Plan erhöht `Iterations` auf `600_000` und schärft den Format-Test auf `iterations >= 600_000` (`plan.md` Schritt 1 und 2).
- [x] **Bestehende 100k-Hashes bleiben verifizierbar:** Abgedeckt. Das Format enthält die Iterationszahl pro Hash; `Verify` verwendet bereits die gespeicherte Iterationszahl. Der geplante Legacy-Hash-Test erzeugt den Alt-Hash korrekt unabhängig von der aktuellen Konstanten.
- [~] **`SuccessRehashNeeded` und Rehash-on-Login:** Fachlich richtig geplant, aber nicht vollständig abgesichert. Der Hasher soll veraltete erfolgreiche Verifikationen als `SuccessRehashNeeded` melden, und `UserAuthService.LoginAsync` nutzt tatsächlich `SignInManager.PasswordSignInAsync` (`FinanceManager.Infrastructure/Auth/UserAuthService.cs:275`). Damit ist der Framework-Pfad grundsätzlich vorhanden. Der Plan prüft jedoch nur das Enum-Signal am Hasher; er enthält keinen automatisierten Test, der den realen Identity-/EF-Pfad durchläuft und den persistierten Austausch des gespeicherten Hashs sowie einen zweiten Login gegen den neuen Hash nachweist. Die reale Abnahme ist im Plan nur optional.
- [~] **Performance-Messung vorher/nachher:** Grundsätzlich vorgesehen, aber zu unscharf. Die geplante Einzelmessung von Hash/Verify bei 100k und 600k ist nützlich, bildet aber den migrationsrelevanten Worst Case nicht explizit ab: Beim ersten Login mit Alt-Hash fallen Verifikation mit 100k **und** Rehash mit 600k an. Außerdem bleibt offen, ob die geforderte Login-Zielzeit durch eine messbare Login-/Pfad-Messung oder nur durch eine Plausibilitätsaussage belegt wird.
- [x] **MCP-Entscheidung dokumentiert:** Themisch abgedeckt. `McpTokenHashOptions.Iterations` bleibt bei 100.000 (`FinanceManager.Application/Mcp/McpOptions.cs:42-46`), und der Plan sieht eine Dokumentation der Entscheidung vor. Zu ergänzen ist nur, dass der vorhandene XML-Kommentar verbindlich korrigiert werden muss: Er beschreibt 100.000 aktuell als Referenzwert des Passwort-Hashers; nach der Umstellung ist das ohne Zusatz erklärungsbedürftig/missverständlich.
- [x] **Testbedarf im engeren Unit-Test-Sinn:** Vollständig. Alter Hash verifizierbar bzw. `SuccessRehashNeeded`, neuer Zielwert ohne Rehash, falscher Passwort-Hash als `Failed`, malformed Hashes und Format-Pinning sind vorgesehen bzw. bereits vorhanden.
- [x] **Zentrale Behauptungen der Bestandsaufnahme zum Hasher:** Für die HEAD-Baseline zutreffend. Dort steht `Iterations = 100_000` (`Pbkdf2IdentityPasswordHasher.cs`, HEAD-Zeile 38), `Verify` parst die gespeicherte Iterationszahl und fängt `FormatException` ab (HEAD-Zeilen 67-90), und `VerifyHashedPassword` mappt nur auf `Success`/`Failed` (HEAD-Zeilen 108-109). `SuccessRehashNeeded` kommt in HEAD im Produktivcode nicht vor.
- [x] **Identity-Verdrahtung:** Zutreffend. ASP.NET Identity wird mit EF-Store eingerichtet (`FinanceManager.Web/ProgramExtensions.cs:383-394`); der benutzerdefinierte Hasher wird als `IPasswordHasher<User>` registriert (`ProgramExtensions.cs:396-397`, zusätzlich `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:85-87`).
- [x] **Keine Umgehung des Rehash-Pfads durch direkte Passwort-Verifikation gefunden:** In HEAD gibt es keine Produktivnutzung von `_passwordHasher.Verify`/`passwordHasher.Verify` und kein direktes `UserManager.CheckPasswordAsync` außerhalb von Test-Mocks. Der HTTP-Login-Endpunkt delegiert an `IUserAuthService.LoginAsync` (`FinanceManager.Web/Controllers/AuthController.cs:51-60`).
- [x] **Weitere Hash-Erzeuger erfasst:** Neben Registrierung erzeugen/ersetzen `UserAdminService.CreateAsync` (`FinanceManager.Infrastructure/Auth/UserAdminService.cs:128`) und `ResetPasswordAsync` (`UserAdminService.cs:311`) Passwort-Hashes über denselben Dienst; E2E-Seeding nutzt direkt `new Pbkdf2IdentityPasswordHasher().Hash(...)` (`FinanceManager.Tests.E2E/Helpers/TestUserSeeder.cs:58`). Diese Stellen sind in der Bestandsaufnahme berücksichtigt.
- [x] **AGENT.md-Querschnitt:** Keine neuen persistierten Felder, keine Backup-DTO-Änderung, keine EF-Migration und kein neues Projekt-Enum-Mitglied. Die Einordnung in `inventory.md` ist plausibel.
- [x] **UI-/Razor-Regeln:** Keine UI-Änderung geplant; die Root-Absolutpfad-/Ribbon-/resx-Regeln sind hier nicht relevant.

## Lücken/Hinweise

1. **Integrationstest für den echten Rehash-on-Login ergänzen.** Der Plan sollte einen automatisierten Test mit realem `UserManager`/`SignInManager` und EF-Store (z. B. SQLite-In-Memory oder der vorhandenen Test-Infrastruktur) verbindlich vorsehen:
   - Benutzer mit korrekt erzeugtem 100k-Hash anlegen,
   - Login über denselben Identity-Pfad wie `UserAuthService.LoginAsync` ausführen,
   - Login-Erfolg prüfen,
   - persistierten Hash erneut laden und `pbkdf2|600000|...` assertieren,
   - zweiten Login gegen den ersetzten Hash erfolgreich ausführen.
   
   Ohne diesen Test bleibt der zentrale Akzeptanzpunkt „gespeicherter Hash wird automatisch ersetzt“ nur aus Framework-Wissen abgeleitet. Die optionale reale Abnahme kann zusätzlich erfolgen, ersetzt den automatisierten Nachweis aber nicht.

2. **Performance-Messung konkretisieren.** Der Plan sollte mindestens folgende Messgrößen verbindlich benennen und in `test-results.md` dokumentieren:
   - Verifikation eines aktuellen 600k-Hashs (normaler Login nach Migration),
   - Migrations-Login als Worst Case: Verify des 100k-Alt-Hashs + Rehash mit 600k,
   - optional zusätzlich eine echte `LoginAsync`- oder HTTP-Login-Messung, sofern technisch vertretbar,
   - Hardware/CPU, Datum, Wiederholungsanzahl und Streuung/Median,
   - Auswirkung auf E2E-Seeding und UI-Logins, da `TestUserSeeder` und die zahlreichen E2E-Logins den Produktiv-Hasher verwenden.
   
   Die Formulierung „Richtwert < 1 s plausibel“ sollte durch einen expliziten Vergleich der Messwerte mit dem Zielbereich ersetzt werden.

3. **Falsche bzw. zu breite Schutzbehauptung zum Rate-Limiting korrigieren und als Risiko einordnen.** `inventory.md` nennt Rate-Limiting `AuthSensitive` auf Auth-Endpunkten. Tatsächlich ist das Attribut am Register-Endpunkt vorhanden (`FinanceManager.Web/Controllers/AuthController.cs:97-99`), nicht aber am Login-Endpunkt (`AuthController.cs:51-60`). Durch die sechsfache Hash-Kosten wird der Login-CPU-DoS-Hebel größer. Der Plan muss das nicht zwingend im selben Issue beheben, sollte aber eine ausdrückliche Risikoentscheidung verlangen: ausreichender Bestandsschutz durch Lockout/IP-Block oder Rate-Limiting für Login als Teil/Folge-Issue.

4. **MCP-Kommentar verbindlich aktualisieren.** Die Aussage in `McpTokenHashOptions`, dass der Default dem Referenzwert des Passwort-Hashers folge, muss nach der Erhöhung eindeutig in eine bewusste Abweichung umformuliert werden (≥160-Bit-Secret, per-request-Verifikation, Entscheidung aus Issue #652). Eine reine Erwähnung in Release Notes reicht nicht, wenn der Code-Kommentar sonst weiterhin eine falsche Kopplung suggeriert.

5. **Arbeitsstand beachten:** Während dieser Prüfung enthielt der Arbeitsbaum bereits uncommittete Umsetzungsänderungen an `Pbkdf2IdentityPasswordHasher.cs` und `Pbkdf2PasswordHasherTests.cs` (600k, `TryVerify`, neue Legacy-Tests). Die obigen Baseline-Feststellungen beziehen sich daher bewusst auf HEAD bzw. die ursprünglich gelesene Fassung. Das ist kein Planfehler, aber die Bestandsaufnahme beschreibt nicht mehr den aktuellen uncommitteten Zwischenstand.
