# Plan-Review (unvoreingenommen)

Status: Offene Aufgaben vorhanden

Geprüft gegen Arbeitsstand (git diff acc9b7b8, uncommitted Changes). Reviewumfang gemäß Vorgabe: Planelemente 1, 2, 2b, 3 sowie Scope-Einhaltung. Dokumentationsschritte (Element 4) laufen parallel und sind nicht Teil dieses Reviews.

## Umgesetzte Planelemente

- [x] **Element 1 – `Pbkdf2IdentityPasswordHasher` angepasst** (`FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`)
  - [x] `Iterations` auf `600_000` erhöht (Zeile 42)
  - [x] `VerifyHashedPassword` liefert `SuccessRehashNeeded` nur bei erfolgreicher Verifikation UND gespeicherter Iterationszahl < Sollwert (Zeilen 135–143); `Failed` bei negativer Verifikation/malformed unverändert
  - [x] Private Hilfsmethode `TryVerify(..., out int storedIterations)` vermeidet Doppelung der Parse-Logik (Zeilen 82–111) — Iterationszahl wird nur bei erfolgreicher Verifikation ausgegeben, sonst 0
  - [x] bool-`Verify`-API (`IPasswordHashingService`) in Signatur und Verhalten unverändert (Zeilen 71–72)
  - [x] XML-Dokumentation mit OWASP-Bezug und Rehash-Verhalten ergänzt (Zeilen 38–41, 129–134)
- [x] **Element 2 – Unit-Tests ergänzt** (`FinanceManager.Tests/Auth/Pbkdf2PasswordHasherTests.cs`)
  - [x] Legacy-Hash (100k, programmgesteuert via `KeyDerivation.Pbkdf2` erzeugt, nicht über die Konstante) + korrektes Passwort → `SuccessRehashNeeded` (`VerifyHashedPassword_LegacyIterationCount_ReturnsSuccessRehashNeeded`)
  - [x] Legacy-Hash + falsches Passwort → `Failed` (`..._WrongPassword_ReturnsFailed`)
  - [x] Aktueller Hash (600k) + korrektes Passwort → `Success` ohne Rehash (`..._CurrentIterationCount_ReturnsSuccessWithoutRehash`)
  - [x] Format-Test geschärft: `iterations >= 600_000` mit OWASP-Begründung (Zeile 95)
  - [x] Bestehende Tests (Salt, Wrong-Password, Malformed-Theory) unverändert vorhanden
- [x] **Element 2b – Integrationstest** (`FinanceManager.Tests/Auth/Pbkdf2RehashOnLoginIntegrationTests.cs`, neu)
  - [x] Echter `UserManager<User>` mit EF-InMemory-Store und Produktions-Hasher über `AddIdentityCore`/`AddEntityFrameworkStores` — exakt der `CheckPasswordAsync`-Pfad
  - [x] Szenario 1: Legacy-Login erfolgreich → persistierter Hash nach Reload auf ≥ 600.000 angehoben; zweiter Login verifiziert ohne erneuten Rehash (Hash-String unverändert) (Zeilen 61–83)
  - [x] Szenario 2: falsches Passwort → Verifikation fehlgeschlagen, gespeicherter Hash unverändert (Zeilen 90–104)
- [x] **MCP-Entscheidung dokumentiert** (`FinanceManager.Application/Mcp/McpOptions.cs`): XML-Kommentar erläutert explizit den Verzicht auf die Erhöhung mit Verweis auf Issue #652 (≥160 Bit Entropie, CPU-Kosten pro MCP-Request, DoS-Oberfläche)
- [x] **Scope-Einhaltung**: Diff umfasst ausschließlich Hasher, die beiden Testdateien und den McpOptions-Kommentar (letzterer ausdrücklich erlaubt: Plan Schritt 5 „außer ggf. Kommentar"). Keine Änderungen an `McpTokenHasher`, EF-Modell, Backup-DTOs oder UI.

## Offene Aufgaben

- [ ] **Element 3 – Performance-Messung fehlt vollständig**: Weder existiert `test-results.md` im Feature-Verzeichnis noch liegen irgendwo dokumentierte Messwerte (100k vs. 600k, Migrations-Worst-Case 100k-Verify + 600k-Rehash als Login-Latenz-Obergrenze, E2E-/Seeding-Auswirkungen) vor. Die im Plan geforderte Bewertung gegen das 1-s-Ziel inkl. Zielhardware-Hinweis und die dokumentierte Entscheidung zur Test-Iterationsreduzierung sind noch zu erbringen.
