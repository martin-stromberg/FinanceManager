# Plan-Review (unvoreingenommen, 2. Durchlauf)

Status: Vollständig umgesetzt

Geprüft gegen Arbeitsstand (git diff acc9b7b8). Reviewumfang gemäß Vorgabe: Planelemente 1, 2, 2b, 3 sowie Scope-Einhaltung. Dokumentationsschritte (Element 4) laufen parallel und sind nicht Teil dieses Reviews. Vorgänger-Review: `review.1.md` — dessen einziger offener Punkt (Element 3, Performance-Messung) ist nun geschlossen.

## Umgesetzte Planelemente

- [x] **Element 1 – `Pbkdf2IdentityPasswordHasher` angepasst** (`FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`)
  - [x] `Iterations` auf `600_000` erhöht (Zeile 42)
  - [x] `VerifyHashedPassword` liefert `SuccessRehashNeeded` nur bei erfolgreicher Verifikation UND gespeicherter Iterationszahl < Sollwert (Zeilen 135–143); `Failed` bei negativer Verifikation/malformed unverändert
  - [x] Private Hilfsmethode `TryVerify(..., out int storedIterations)` vermeidet Doppelung der Parse-Logik (Zeilen 82–111); Iterationszahl nur bei erfolgreicher Verifikation ausgegeben, sonst 0
  - [x] bool-`Verify`-API (`IPasswordHashingService`) in Signatur und Verhalten unverändert (Zeilen 71–72)
  - [x] XML-Dokumentation mit OWASP-Bezug und Rehash-Verhalten ergänzt (Zeilen 38–41, 129–134)
- [x] **Element 2 – Unit-Tests ergänzt** (`FinanceManager.Tests/Auth/Pbkdf2PasswordHasherTests.cs`)
  - [x] Legacy-Hash (100k, programmgesteuert via `KeyDerivation.Pbkdf2` erzeugt, unabhängig von der Konstante) + korrektes Passwort → `SuccessRehashNeeded`
  - [x] Legacy-Hash + falsches Passwort → `Failed`
  - [x] Aktueller Hash (600k) + korrektes Passwort → `Success` ohne Rehash-Flag
  - [x] Format-Test geschärft: `iterations >= 600_000` mit OWASP-Begründung (Zeile 95)
  - [x] Bestehende Tests (Salt, Wrong-Password, Malformed-Theory) unverändert vorhanden
- [x] **Element 2b – Integrationstest** (`FinanceManager.Tests/Auth/Pbkdf2RehashOnLoginIntegrationTests.cs`, neu)
  - [x] Echter `UserManager<User>` mit EF-InMemory-Store und Produktions-Hasher über `AddIdentityCore`/`AddEntityFrameworkStores` — exakt der `CheckPasswordAsync`-Pfad
  - [x] Szenario 1: Legacy-Login erfolgreich → persistierter Hash nach Reload auf ≥ 600.000 angehoben; zweiter Login verifiziert ohne erneuten Rehash
  - [x] Szenario 2: falsches Passwort → Verifikation fehlgeschlagen, gespeicherter Hash unverändert
- [x] **Element 3 – Performance-Messung dokumentiert** (`test-results.md`)
  - [x] Messwerte vorhanden: 100k = 8,4 ms, 600k = 50,0 ms pro Hash (Release-Build, Warmup + Mittel aus 5 Läufen, Produktivreferenz der KeyDerivation-Bibliothek)
  - [x] Migrations-Worst-Case explizit bewertet: 100k-Verify + 600k-Rehash ≈ 58 ms in einer Anfrage — deutlich unter dem 1-s-Ziel
  - [x] Hinweis auf schwächere Zielhardware enthalten (Faktor-10-Abschätzung, Verifizierungsempfehlung für produktive Beobachtung)
  - [x] E2E-/Testlaufzeit-Auswirkungen bewertet (TestUserSeeder +~50 ms/Seed vernachlässigbar; Auth-Testgruppe ~2 s; Gesamtsuite ~46 s ohne sichtbare Verschlechterung) mit dokumentierter Entscheidung: keine Test-Iterationsreduzierung nötig
  - [x] Testsuite-Nachweis: 3161/3161 bestanden, 0 fehlgeschlagen; reale End-to-End-Abnahme über den Integrationstest des produktiven Ausführungspfads begründet dokumentiert
- [x] **MCP-Entscheidung dokumentiert** (`FinanceManager.Application/Mcp/McpOptions.cs`): XML-Kommentar mit explizitem Verweis auf Issue #652 (≥160 Bit Entropie, CPU-Kosten pro MCP-Request, DoS-Oberfläche)
- [x] **Scope-Einhaltung**: Diff umfasst ausschließlich Hasher, die beiden Testdateien und den McpOptions-Kommentar (ausdrücklich erlaubt: Plan Schritt 5 „außer ggf. Kommentar"). Keine Änderungen an `McpTokenHasher`, EF-Modell, Backup-DTOs oder UI.

## Offene Aufgaben

Keine.
