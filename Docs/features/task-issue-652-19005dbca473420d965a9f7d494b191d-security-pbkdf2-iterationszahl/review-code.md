# Code-Review (Runde 2): PBKDF2-Iterationsanhebung (Issue #652)

Status: Keine Befunde

Vorherige Runde: siehe `review-code.1.md`. Die dortigen Befunde 1 und 2 wurden adressiert und sind hier gegengeprüft; Befund 3 ist als akzeptiertes Risiko eingeordnet.

## Geprüfte Aspekte

### Nachprüfung der Fixes aus Runde 1

1. **Testlücke „höhere Iterationszahl als Sollwert" — geschlossen.** `VerifyHashedPassword_HigherThanTargetIterationCount_ReturnsSuccessWithoutRehash` (`Pbkdf2PasswordHasherTests.cs:160-168`) erzeugt einen Hash mit 1.000.000 Iterationen über denselben `CreateLegacyHash`-Helper (formatkorrekt: `pbkdf2|iterations|salt|key`, HMACSHA256, 16-Byte-Salt, 32-Byte-Key) und erwartet `PasswordVerificationResult.Success`. Das pinnt exakt das gewünschte Verhalten: stärkere Hashes werden beim Login nicht auf den niedrigeren Sollwert abgeschwächt. Da 1.000.000 > 600.000 gilt unabhängig vom konkreten zukünftigen Sollwert nur solange dieser unter 1 Mio. bleibt — bei einer Anhebung über 1 Mio. hinaus würde der Test in `SuccessRehashNeeded` kippen und dadurch rechtzeitig auffallen; das ist als Regressionsschutz akzeptabel.
2. **ServiceProvider-Disposal — behoben.** Beide Integrationstests nutzen `using var _ = provider` (`Pbkdf2RehashOnLoginIntegrationTests.cs:64` und `:94`); das Provider-Tupel wird korrekt weitergereicht. Da `UserManager` und `AppDbContext` aus diesem Provider stammen, ist die Disposal-Reihenfolge hier unproblematisch (Dispose erst am Testende).
3. **Eingebettete Iterationszahl ohne Obergrenze — akzeptiert, kein Blocker.** Pre-existing Verhalten, nur bei DB-Schreibzugriff ausnutzbar (ein Angreifer mit diesem Zugriff kann ohnehin Hashes beliebig setzen). Als Folgethema dokumentiert; keine Aktion in diesem Issue erforderlich.

### Kernaspekte (unverändert aus Runde 1, weiterhin gültig)

- **SuccessRehashNeeded-Logik korrekt** (`Pbkdf2IdentityPasswordHasher.cs:135-143`): Rehash-Signal nur bei erfolgreicher Verifikation UND `storedIterations < Iterations`; höhere Iterationszahlen → `Success`; malformed Hashes, falsche Passwörter und Parse-Fehler → `Failed`.
- **Timing/Seitenkanäle:** `CryptographicOperations.FixedTimeEquals` am zentralen Vergleichspunkt; Fehlschlagpfad unverändert.
- **Code-Qualität:** `TryVerify`-Extraktion sauber, genau eine PBKDF2-Derivation pro Verifikation, XML-Doku korrekt.
- **Tests:** Format der Legacy-Hash-Erzeugung exakt wie Produktivformat; xUnit-/Repo-Konventionen eingehalten; kein Flaky-Risiko; alle 14 Pbkdf2-Tests grün.
- **Integrationstest:** realistischer Identity-Aufbau (`AddIdentityCore` + EF-Stores, Custom-Hasher gewinnt per Last-Registration), `ChangeTracker.Clear()` korrekt, InMemory-Eigenheiten unerheblich.
- **McpOptions:** bewusste Nicht-Anhebung der Token-Iterationszahl fachlich korrekt begründet (≥160 Bit Entropie, Verifikation pro Request).
- **Projektregeln (AGENT.md):** keine Verstöße — keine neuen persistierten Felder, keine UI-Texte, keine Razor-/Enum-/Migrationsänderungen.

## Befunde

Keine.
