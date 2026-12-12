# Umsetzungsplan

Anforderung: PBKDF2-Iterationszahl auf OWASP-Empfehlung (600.000) anheben, transparente Migration per Rehash-on-Login (Issue #652).

## Scope-Klärung

- **Verarbeitungseinheit:** `Pbkdf2IdentityPasswordHasher` (Hash + Verify + Identity-Adapter).
- **Auslöser:** Passwort-Hashing (Registrierung, Admin-Anlage, Reset, Test-Seeding) und Login-Verifikation.
- **Wirkung:** neue Hashes mit 600.000 Iterationen; alte Hashes verifizierbar; Rehash-on-Login via `SuccessRehashNeeded`.
- **Scope-Ausschlüsse:** MCP-Token-Hash-Iterationen unverändert (Status: bestätigt durch Issue-Anweisung/Empfehlung, 2026-12-06); kein Argon2id-Umstieg (Status: bestätigt — Folge-Thema); keine DB-Migration.

## Umsetzungsschritte

### 1. `Pbkdf2IdentityPasswordHasher` anpassen

- `Iterations` von `100_000` auf `600_000` erhöhen.
- `VerifyHashedPassword` so umbauen, dass bei erfolgreicher Verifikation die im gespeicherten Hash stehende Iterationszahl mit dem Sollwert verglichen wird:
  - gespeicherte Iterationen < `Iterations` → `PasswordVerificationResult.SuccessRehashNeeded`
  - gespeicherte Iterationen ≥ `Iterations` → `PasswordVerificationResult.Success`
  - Verifikation negativ/malformed → `PasswordVerificationResult.Failed` (unverändert)
- Implementierungshinweis: Iterationszahl im Verify-Pfad ohnehin schon geparst; die bestehende bool-`Verify`-API (`IPasswordHashingService`) bleibt in Verhalten und Signatur unverändert (sie wird intern nicht für den Login verwendet — der läuft über `SignInManager`/`IPasswordHasher<User>`). Um Doppelung der Parse-Logik zu vermeiden, private Hilfsmethode, die Iterationszahl + Verifikationsergebnis gemeinsam liefert.
- XML-Dokumentation der Klasse/des Members um den OWASP-Bezug und das Rehash-Verhalten ergänzen (Kurzkommentar im Stil der vorhandenen Doku).

### 2. Tests ergänzen (`FinanceManager.Tests/Auth/Pbkdf2PasswordHasherTests.cs`)

Testklasse bleibt fokussiert (test-class-structure-Skill: Thema unverändert „PBKDF2-Hasher" — Erweiterung derselben Klasse ist fachlich kohärent, Klasse bleibt klein):

- Neuer Test: Hash mit alter Iterationszahl (100.000), korrektes Passwort → `SuccessRehashNeeded`. Erzeugung des Alt-Hashes: Hash-String programmgesteuert mit `KeyDerivation.Pbkdf2` und 100.000 Iterationen im selben Format aufbauen (nicht über die Konstante, damit der Test gegen künftige Sollwert-Erhöhungen stabil bleibt) bzw. Formatmanipulation eines frischen Hashs ist unzureichend — der Key muss zur Iterationszahl passen, daher eigenständige Herleitung im Test.
- Neuer Test: frischer Hash (600.000), korrektes Passwort → `Success` (kein Rehash-Flag). — durch bestehende Tests implizit abgedeckt, aber explizit als eigenes Szenario festzurren.
- Neuer Test: alter Hash (100.000), falsches Passwort → `Failed` (kein Rehash trotz vorhandener Veraltung).
- Format-Test schärfen: `iterations >= 600_000` statt `> 50_000` (pinnt die OWASP-Empfehlung); Testnamen/Kommentar ggf. anpassen.
- Bestehende Tests müssen unverändert grün bleiben.

### 2b. Integrationstest Rehash-on-Login (neue Testklasse `Pbkdf2RehashOnLoginIntegrationTests`)

Verbindlicher Nachweis des echten Identity-/EF-Pfads (nach Plan-Check ergänzt):

- Echter `UserManager<User>` mit Entity-Framework-Stores (InMemory) und dem Produktions-`Pbkdf2IdentityPasswordHasher` — exakt der Pfad, den `SignInManager.PasswordSignInAsync` intern über `UserManager.CheckPasswordAsync` nutzt.
- Szenario 1: Benutzer mit 100k-Legacy-Hash + korrektes Passwort → Verifikation erfolgreich, persistierter Hash wird auf ≥600.000 Iterationen angehoben (Reload aus DB), zweiter Login verifiziert gegen den neuen Hash ohne erneuten Rehash.
- Szenario 2: 100k-Legacy-Hash + falsches Passwort → Verifikation fehlgeschlagen, gespeicherter Hash bleibt unverändert.

### 3. Performance-Messung

- Kleine Messung (Konsolen-Benchmark, kein dauerhafter Assert): Dauer eines einzelnen Hash-/Verify-Vorgangs bei 100.000 vs. 600.000 Iterationen auf dem Entwicklungsrechner. Ergebnis in `test-results.md` dokumentieren inkl. Hinweis auf schwächere Zielhardware.
- **Migrations-Worst-Case explizit bewerten:** Erster Login eines Bestandsbenutzers zahlt 100k-Verifikation + 600k-Rehash in einer Anfrage (Summe beider Messwerte) — dieser Fall ist die Obergrenze der Login-Latenz und wird in der Bewertung gegen das 1-s-Ziel geprüft.
- **E2E-Auswirkungen explizit messen:** Die versechsfachten Hash-Kosten treffen `TestUserSeeder` (pro Seeding) und jeden UI-Login der E2E-Suite. Bewertung anhand der beobachteten Unit-Test-Dauer der Auth-Tests sowie der E2E-/CI-Laufzeit des PRs — Entscheidung über Test-Iterationsreduzierung nur bei sichtbarem Problem (dokumentiert in `test-results.md`).

### 4. Dokumentation

- `Docs/RELEASE_NOTES.md`: Eintrag der Sicherheitsverbesserung.
- MCP-Entscheidung dokumentieren: XML-Kommentar bei `McpTokenHashOptions.Iterations` bereits vorhanden („non-critical") — um expliziten Verweis auf die Entscheidung aus Issue #652 ergänzen bzw. in der Feature-Doku/Release Notes festhalten.
- `docs/help`-Prüfung: Passwort-Hashing ist keine Endanwender-Funktion — kein Hilfethema erwartet; falls ein Security/Admin-Hilfethema existiert, prüfen und ggf. minimal ergänzen.
- README: prüfen, ob Security-/Passwort-Hinweise existieren; voraussichtlich keine Änderung nötig (interne Implementierungsdetail).

### 5. Keine Änderungen an

- `McpTokenHasher`, `McpOptions` (außer ggf. Kommentar), EF-Modell, Backup-DTOs, UI.

## Akzeptanzszenarien (prüfbar)

1. **Happy Path Neuregistrierung:** `Hash("pw")` erzeugt String mit Segment `600000` — Unit-Test.
2. **Happy Path Rehash-on-Login:** Verify eines 100k-Hashs mit korrektem Passwort → `SuccessRehashNeeded`; in Identity eingebettet bewirkt `PasswordSignInAsync` die automatische Neuhashspeicherung — Unit-Test am Hasher + Integrationspfad unverändert (Identity-intern).
3. **Fehlerfall:** 100k-Hash + falsches Passwort → `Failed`.
4. **Robustheit:** malformed Hashes → `Failed` (bestehende Theory).
5. **Performance:** dokumentierte Messung; Richtwert Login < 1 s plausibel (Hash dominierend, einmalig pro Login).

## Testbedarf

- Unit-Tests wie in Schritt 2 (xunit, `FinanceManager.Tests`).
- Reale End-to-End-Abnahme: Die Änderung berührt Persistenz (gespeicherte Hashes), hat aber keinen neuen Benutzerfluss und keine UI. Die Abnahme erfolgt über die Unit-/Integrations-Testebene plus — falls in der Umgebung ausführbar — einen realen Login-Durchlauf der Anwendung mit einem Alt-Hash-Benutzer. Wird die reale Abnahme nicht durchgeführt werden können, ist das in `test-results.md` mit Begründung zu dokumentieren (Anwender-Entscheidung nicht erforderlich, da kein UI-/CLI-/Externer-Dienst-Fluss neu entsteht — Persistenzverhalten ist durch Unit-Tests auf Identity-Ebene prüfbar; Entscheidung wird im Testschritt final bewertet).

## Querschnittsliste

Alle Verwendungsstellen des Hash-Formats wurden in `inventory.md` erfasst: `Pbkdf2IdentityPasswordHasher` (geändert), `McpTokenHasher` (bewusst unverändert), `TestUserSeeder` (indirekt). Keine weiteren Erzeuger/Verifizierer von `pbkdf2|`-Strings im Repo.

## Risiko-Präzisierung (nach Plan-Check)

Der Login-Endpunkt hat kein eigenes Rate-Limiting (nur Lockout + IP-Block). Die 6× CPU-Kosten pro Login-Versuch erhöhen damit die DoS-Expose stärker als ursprünglich angenommen — mit ~50 ms/Hash auf moderner Hardware bleibt die absolute Last jedoch klein; Lockout nach 3 Fehlversuchen und IP-Blockierung begrenzen Wiederholungsangriffe pro Konto/IP. Eine Verschärfung des Login-Rate-Limitings ist **nicht** Teil dieses Issues, wird aber als mögliche Folgemaßnahme notiert.

## Offene Punkte

Keine — die drei offenen Punkte der Issue-Beschreibung sind in `requirement.md` verbindlich geklärt (MCP unverändert; Testlaufzeit-Entscheidung nach Messung; Zielhardware-Hinweis in Messdoku).
