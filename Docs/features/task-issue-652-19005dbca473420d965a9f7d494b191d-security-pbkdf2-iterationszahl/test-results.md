# Testergebnisse

Status: Keine Fehler

Datum: 2026-12-06 — Branch `task/issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl`

## Build

- `dotnet build FinanceManager.Tests/FinanceManager.Tests.csproj` (schließt Infrastructure/Application/Web transitiv ein): **0 Fehler** (60 Warnungen, sämtlich pre-existing xUnit-/BL-Analyzer-Hinweise in nicht veränderten Dateien plus ein xUnit1051-Hinweis in der neuen Integrationstestdatei — siehe Abschnitt „Bekannte Hinweise").

## Automatisierte Tests

- **Gesamtsuite** `FinanceManager.Tests`: **3161/3161 bestanden**, 0 fehlgeschlagen, 0 übersprungen, Dauer ~46 s (inkl. der neuen Tests).
- **Betroffene Auth-Tests** (`FullyQualifiedName~Pbkdf2`): 13/13 bestanden, ~2 s:
  - `Pbkdf2PasswordHasherTests` — Salt-Zufälligkeit, korrekte/falsche Passwörter, malformed Hashes, Format-Pinning (`iterations >= 600_000`), neu: Legacy-100k → `SuccessRehashNeeded`, Legacy-100k falsches Passwort → `Failed`, aktueller Hash → `Success` ohne Rehash-Flag.
  - `Pbkdf2RehashOnLoginIntegrationTests` (neu) — echter Identity-Stack (`UserManager<User>` + EF-Stores + Produktions-Hasher):
    - Legacy-100k-Hash + korrektes Passwort → Verifikation erfolgreich, persistierter Hash auf ≥ 600.000 Iterationen angehoben (Reload aus DB belegt), zweiter Login verifiziert gegen den neuen Hash, kein weiterer Rehash.
    - Legacy-100k-Hash + falsches Passwort → `Failed`, gespeicherter Hash unverändert.

## Performance-Messung

Benchmark (Release-Build, .NET 10.0.15, x64, Entwicklungsrechner mit 24 logischen Kernen, `Microsoft.AspNetCore.Cryptography.KeyDerivation` 11.0.0 — identisch zur Produktivreferenz; jeweils Warmup + Mittel aus 5 Läufen):

| Iterationen | Dauer pro Hash |
|---|---|
| 100.000 (bisher) | **8,4 ms** |
| 600.000 (neu) | **50,0 ms** |

Bewertung gegen das Ziel „Login < 1 s":

- **Regelfall** (aktueller Hash): ein Verify = 600k ≈ **50 ms** — deutlich unter dem Ziel.
- **Migrations-Worst-Case** (erster Login eines Bestandsbenutzers): 100k-Verifikation (8,4 ms) + 600k-Rehash (50 ms) ≈ **58 ms** plus EF-Persistenz — ebenfalls deutlich unter dem Ziel.
- **Schwächere Zielhardware:** Selbst bei einer um Faktor 10 langsameren CPU lägen die Werte bei ~500–600 ms pro Login — noch immer im Zielbereich < 1 s, wenn auch knapper. Auf sehr schwacher Hardware (kleiner VPS) ist der Wert bei der ersten produktiven Beobachtung zu verifizieren; die Messung hier ist als Entwicklungsrechner-Messung gekennzeichnet.
- **E2E-/Testlaufzeiten:** `TestUserSeeder` hasht einmalig pro Testbenutzer (~50 ms zusätzlich pro Seed gegenüber vorher ~8 ms) — vernachlässigbar gegenüber dem UI-Test-Overhead. Die betroffene Auth-Testgruppe (13 Tests mit zahlreichen Hash-/Verify-Operationen) liegt bei ~2 s Gesamtdauer; die Gesamtsuite zeigt mit ~46 s keine sichtbare Verschlechterung. **Entscheidung: keine Test-spezifische Reduzierung der Iterationszahl nötig** (Messung gemäß Plan). Die CI-/E2E-Laufzeit des PRs wird zusätzlich beobachtet.

## Reale End-to-End-Abnahme

Die Änderung berührt Persistenz (gespeicherte Passwort-Hashes), schafft aber **keinen neuen Benutzerfluss und keine UI-/CLI-/externe Schnittstelle**: Der einzige Fluss (Login) ist unverändert, einzig die interne Hash-Stärke und die transparente Migration ändern sich. Die reale Abnahme des Persistenz- und Migrationspfads erfolgt über den Integrationstest `Pbkdf2RehashOnLoginIntegrationTests`, der den **produktiven Ausführungspfad** (`UserManager.CheckPasswordAsync` — exakt der von `SignInManager.PasswordSignInAsync` im Login verwendete Pfad) mit echten EF-Stores und dem Produktions-Hasher vom Auslöser (Login-Verifikation) bis zur sichtbaren Wirkung (persistierter 600k-Hash, Zweitlogin dagegen) durchspielt. Akzeptanzszenarien 1–4 aus `plan.md` sind damit vollständig abgedeckt; ein manueller UI-Durchlauf hätte keinen zusätzlichen Erkenntnisgewinn (kein sichtbarer UI-Unterschied außer Millisekunden-Latenz). Szenario 5 (Performance) ist durch die obige Messung abgedeckt.

## Sichtprüfung der Abnahme-Screenshots

Nicht anwendbar — keine UI-Änderung, keine Screenshots (siehe `review-usability.md`).

## Fehlgeschlagene Tests

Keine.

## Bekannte Hinweise

- xUnit1051 in `Pbkdf2RehashOnLoginIntegrationTests.cs` (CancellationToken-Weitergabe) — kosmetischer Analyzer-Hinweis, konsistent mit zahlreichen pre-existing Hinweisen derselben Art im Repo; kein Testfehler.
