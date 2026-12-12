# Code-Review: PBKDF2-Iterationsanhebung (Issue #652)

Status: Befunde vorhanden

(nur geringfügige, nicht-blockierende Befunde — die Kernlogik ist korrekt und sicher)

## Geprüfte Aspekte

- `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs` (Diff)
- `FinanceManager.Tests/Auth/Pbkdf2PasswordHasherTests.cs` (Diff)
- `FinanceManager.Tests/Auth/Pbkdf2RehashOnLoginIntegrationTests.cs` (neu)
- `FinanceManager.Application/Mcp/McpOptions.cs` (Diff)

### 1. Korrektheit der SuccessRehashNeeded-Logik — einwandfrei

- `TryVerify` setzt `storedIterations` ausschließlich nach erfolgreichem `FixedTimeEquals`-Vergleich (Zeile 101–105); bei falschem Passwort, malformed Hash, falschem Format oder `iterations <= 0` bleibt es 0 und `VerifyHashedPassword` liefert `Failed` — ein Rehash-Signal bei Fehlverifikation ist ausgeschlossen.
- Edge Case „höhere Iterationszahl als Sollwert": `storedIterations < Iterations` (Zeile 140) ist dann `false` → `Success` statt `SuccessRehashNeeded`. Zukünftige/manuell erzeugte Hashes mit höherer Iterationszahl werden korrekt nicht heruntergestuft. ✔
- Malformed Hashes: falsche Segmentzahl, fehlendes `pbkdf2`-Präfix, nicht parsebare Iterationszahl und Base64-Fehler (`catch (FormatException)`) führen alle zu `Failed`. ✔
- Genau eine PBKDF2-Berechnung pro Verifikation — keine doppelte Derivation. ✔

### 2. Timing-/Seitenkanal-Aspekte — unverändert korrekt

- `CryptographicOperations.FixedTimeEquals` weiterhin am zentralen Vergleichspunkt; Fehlschlagpfad verhält sich wie zuvor.
- Dass die Iterationszahl aus dem gespeicherten Hash gelesen wird (theoretisch DoS-hebel bei DB-Schreibzugriff durch extrem hohe Werte), ist vorhandenes, nicht durch diesen Change eingeführtes Verhalten — ein Angreifer mit Schreibzugriff auf die Hash-Spalte kann ohnehin beliebige Hashes setzen.

### 3. Code-Qualität — gut

- `TryVerify`-Extraktion sauber, `Verify` delegiert verhaltensgleich, XML-Doku korrekt und vollständig; `cref` auf das private `Iterations`-Feld löst der Compiler im selben Typ auf.
- `McpOptions`-Dokumentation: Die bewusste Nicht-Anhebung der Token-Iterationszahl ist fachlich korrekt begründet (≥160 Bit Entropie, Verifikation pro Request, DoS-Fläche) — kein Sicherheitsbefund.

### 4. Unit-Tests — korrekt, eine kleine Lücke

- `CreateLegacyHash` bildet das Produktivformat exakt nach (`pbkdf2|iterations|salt|key`, HMACSHA256, 16-Byte-Salt, 32-Byte-Key) und ist unabhängig vom aktuellen Sollwert — zukunftssicher.
- Testklasse `sealed`, xUnit-Konventionen eingehalten, keine Zeit-/Zufallsabhängigkeiten (kein Flaky-Risiko; Laufzeitkosten durch 600k Iterationen sind moderat, ~100–300 ms pro Derivation).

### 5. Integrationstest — realistisch und korrekt

- `AddIdentityCore<User>().AddEntityFrameworkStores<AppDbContext>()` plus nachträglicher Registrierung von `Pbkdf2IdentityPasswordHasher` als `IPasswordHasher<User>` ist korrekt: Bei MS-DI gewinnt die letzte Registrierung bei Einzelauflösung, der Produktions-Hasher wird also tatsächlich verwendet.
- `CheckPasswordAsync` ist tatsächlich der Pfad, den `SignInManager.PasswordSignInAsync` intern nutzt, und löst bei `SuccessRehashNeeded` `UpdatePasswordHash` + `UpdateUserAsync` aus — der Test prüft also die reale Persistenz der Migration.
- `db.ChangeTracker.Clear()` vor dem Reload ist korrekt, um nicht die tracked (ohnehin aktualisierte) Entität, sondern den persistierten Zustand zu prüfen; da `UserManager` und `AppDbContext` aus demselben Provider dieselbe Context-Instanz teilen, ist der Testaufbau konsistent.
- InMemory-Eigenheiten (kein SQL, keine Unique-Constraints) sind hier unerheblich, da nur Hash-Persistenz geprüft wird.
- Assertion `upgradedIterations >= 600_000` statt exaktem Wert ist bewusst zukunftssicher formuliert.

### 6. Projektregeln (AGENT.md) — keine Verstöße

- Keine neuen persistierten Felder/Entitäten → Backup-Vollständigkeit nicht betroffen.
- Kein Benutzerbezug-Problem (Hash-Logik ist benutzerneutral), keine UI-Texte, keine Razor-/Enum-/Migrationsänderungen, keine root-absoluten Pfade.

## Befunde

1. **Niedrig / Testlücke — kein Test für Hash mit höherer Iterationszahl als Sollwert.** Der Code behandelt diesen Fall korrekt (`Success` statt `SuccessRehashNeeded`, `Pbkdf2IdentityPasswordHasher.cs:140`), aber er ist nicht testseitig abgesichert. Genau das ist der Rückfall-Schutz für die nächste Iterationsanhebung bzw. manuell erzeugte Hashes. Empfehlung: Einen weiteren Test ergänzen, der `CreateLegacyHash("secret", iterations: 1_000_000)` (oder dynamisch `> aktueller Sollwert`) verifiziert und `PasswordVerificationResult.Success` erwartet.

2. **Niedrig / Optional — Undisposed ServiceProvider im Integrationstest** (`Pbkdf2RehashOnLoginIntegrationTests.cs:32`). Der `ServiceProvider` wird nie disposed; bei zwei kurzen Tests praktisch irrelevant, aber `using`- oder Dispose-Pattern wäre sauberer. Keine funktionale Auswirkung.

3. **Informativ / pre-existing — iterationsbedingte DoS-Fläche bei kompromittierten Hashes.** Die im Hash eingebettete Iterationszahl wird ungeprüft (nur `> 0`) für eine CPU-intensive Derivation verwendet. Nicht durch diesen Change eingeführt und nur bei DB-Schreibzugriff ausnutzbar; optional könnte eine Obergrenze (z. B. `iterations <= 10_000_000`) die Fläche weiter reduzieren. Kein Handlungsbedarf im Rahmen dieses Issues.

Fazit: Die Änderung ist fachlich und sicherheitstechnisch korrekt umgesetzt; die Befunde sind Verbesserungsvorschläge ohne Blockercharakter.
