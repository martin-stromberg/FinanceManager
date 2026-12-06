# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### Branch-Diff (Gesamtänderung)

- **Vollständigkeit des Diffs / fehlendes Deliverable** — Das eigentliche Ergebnis des Branches, `Docs/maintenance/architecture-security-review-2026-12.md`, ist **nicht committet** (untracked im Arbeitsverzeichnis). Der committete Diff gegen `origin/staging` (Merge-Base `527aaaf7`, Branch-HEAD `12e565c0`) enthält ausschließlich Lifecycle-Artefakte unter `Docs/features/…` — der Review-Bericht selbst fehlt. Würde der Branch so gepusht/per PR gemergt, ginge das einzige fachliche Ergebnis des Issues #635 verloren.

  Empfehlung: `Docs/maintenance/architecture-security-review-2026-12.md` (sowie die ebenfalls uncommitted geänderten Lifecycle-Dateien) vor dem Push committen.

### Docs/features/task-issue-635-…-architektur-sicherheitsreview-tasks.md (Lifecycle-Artefakt)

- **Doppelter/widersprüchlicher Inhalt** — Es existieren zwei Tasks-Dateien für denselben Branch mit widersprüchlichem Stand: `Docs/features/task-issue-635-…-tasks.md` (flach unter `Docs/features/`, alle Aufgaben „Offen") und `Docs/features/task/issue-635-…-tasks.md` (unter `Docs/features/task/`, alle Aufgaben „Erledigt"). Die flache Datei ist ein veraltetes Duplikat aus der Planungsphase und widerspricht dem tatsächlichen Bearbeitungsstand.

  Empfehlung: Die veraltete flache Datei löschen (bzw. klären, welche Ablagekonvention gilt — im Repository existieren beide Muster historisch, für denselben Branch darf aber nur eine aktuelle Datei existieren).

## Verifikation des Berichts (Stichproben gegen den Code)

Der Bericht `Docs/maintenance/architecture-security-review-2026-12.md` wurde mit frischem Blick geprüft; **18 konkrete Behauptungen** wurden stichprobenartig gegen den tatsächlichen Code verifiziert — **alle zutreffend**:

| Behauptung im Bericht | Ergebnis |
|---|---|
| `KeyDerivation` 11.0.0 an `FinanceManager.Infrastructure.csproj:28`, `Hosting.Abstractions` 11.0.0 an `:29`, `Caching.Memory` 11.0.0 an `:35` | ✓ exakt |
| `Microsoft.AspNetCore.Identity` 2.3.14 an `Infrastructure.csproj:24`; `Mvc.Core` 2.3.14 an `Tests.csproj:38` | ✓ exakt |
| `itext`/`itext.bouncy-castle-adapter` 9.8.1.1 an `Infrastructure.csproj:22-23` | ✓ exakt |
| Einzige itext-Nutzung: `using iText.StyledXmlParser.Jsoup.Nodes;` in `SetupImportService.cs:16` | ✓ exakt (einziger Treffer im Produktivcode) |
| Keine `using Serilog`-Direktive im Produktivcode; `ConfigureLogging` nutzt nur MEL-Console + `FileLoggerProvider` (`ProgramExtensions.cs:64-80`) | ✓ verifiziert, kein einziger Serilog-Treffer in Web/Infrastructure/Application/Domain |
| Sechs Serilog-Pakete an `FinanceManager.Web.csproj:76-81` | ✓ exakt |
| Keine `Org.BouncyCastle`-Nutzung im Produktivcode (A-5) | ✓ verifiziert, null Treffer |
| PBKDF2-HMACSHA256 mit 100.000 Iterationen, Format `pbkdf2\|<iter>\|<salt>\|<key>` (`Pbkdf2IdentityPasswordHasher.cs`) | ✓ verifiziert (Konstante `Iterations = 100_000` liegt innerhalb des angegebenen Bereichs 33-58) |
| JWT-Validierung: alle vier Validate-Flags `true`, `ClockSkew` 10 s (`JwtTokenValidationParametersFactory.cs:35-45`) | ✓ verifiziert |
| CSP mit `'unsafe-inline'` bei script-src/style-src (`SecurityHeadersPolicy.cs:8-14`) | ✓ verifiziert |
| Login-Endpunkt `[HttpPost("login")]` an `AuthController.cs:51` **ohne** Rate-Limiting; Register mit `[EnableRateLimiting]` an `:97-99`; `Secure = Request.IsHttps` in `:70-82` | ✓ exakt (Zeile 51 stimmt auf die Zeile) |
| Kestrel `http://*:5003` ohne TLS (`appsettings.Production.json:10-15`), `Updates.Enabled=false` (`:36-48`), `AllowedHosts: "*"` (`:49-53`) | ✓ verifiziert |
| Forwarded-Headers gehärtet: `KnownProxies`/`KnownIPNetworks` geleert, nur aus Konfiguration befüllt (`ProgramExtensions.cs:648-689`); Migrate + SchemaPatcher (`:849-860`) | ✓ verifiziert |
| `AllowSelfRegistration: false` an `appsettings.json:74-75` | ✓ exakt |
| `global.json` pinnt kein SDK (nur Test-Runner) | ✓ verifiziert |
| Dependabot schließt `msTools.*` aus (`.github/dependabot.yml:54`) | ✓ verifiziert |
| Geprüfter Commit `527aaaf7` mit Zeitstempel 2026-12-06 07:38:28 +0100 und Message „Backmerge from main to staging (#647)" | ✓ exakt |
| Testzahlen 3156/3156 regulär, 203/203 Integration; Referenzen auf `inventory/test-results/*.log` | ✓ stimmen mit `inventory/tests.md` überein; alle referenzierten Rohlogs existieren |

**Konsistenzprüfung:** Keine internen Widersprüche gefunden. CVEs werden keine erfundenen behauptet — der Bericht sagt explizit „keine anfälligen Pakete" und benennt die Scan-Grenzen (vendored Pakete, npm, Actions) korrekt. Die Priorisierung ist in sich stimmig: Der als „einer der wichtigsten Befunde" bezeichnete itext-Lizenzkonflikt (A-4) ist in den Empfehlungen als M-1 mit Priorität „hoch" eingruppiert; die Einsortierung unter „strategisch" statt „sofort sicherheitsrelevant" ist für ein Lizenzthema nachvollziehbar. Der Forwarded-Headers-Befund korrigiert ausdrücklich die Erstlesart der Inventory — das ist dokumentierte Sorgfalt, kein Widerspruch.

**Anmerkungen ohne Befund-Charakter:**

- `NuGet.config` des Repos listet nur die zwei lokalen Quellen; die Berichtsaussage „nuget.org plus zwei lokale Ordnerquellen" beim CVE-Scan ist nur plausibel, wenn nuget.org über die benutzerbezogene globale NuGet-Konfiguration geerbt wird (kein `<clear/>` im Repo). Nicht widerlegbar, aber eine implizite Umgebungsannahme.
- „183 Dateien" im Migrationsverzeichnis zählt inkl. `.Designer.cs`-Dateien — wörtlich korrekt („Dateien", nicht „Migrationen"); die tatsächliche Zahl der Migrationen ist etwa halb so groß.

## Geprüfte Dateien

- `Docs/maintenance/architecture-security-review-2026-12.md` (untracked — siehe Befund 1)
- `Docs/features/task-issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview-tasks.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview-tasks.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/plan.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/plan-check.md` / `plan-check.1.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/requirement.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/todo.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory.md` sowie `inventory/*.md` (stichprobenartig, im Rahmen der Belegverifikation)

Gegenprobe im Produktivcode (nur gelesen, nicht geändert): `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj`, `FinanceManager.Web/FinanceManager.Web.csproj`, `FinanceManager.Tests/FinanceManager.Tests.csproj`, `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`, `FinanceManager.Infrastructure/Auth/JwtTokenValidationParametersFactory.cs`, `FinanceManager.Web/Services/SecurityHeadersPolicy.cs`, `FinanceManager.Web/Controllers/AuthController.cs`, `FinanceManager.Web/Controllers/HelpController.cs`, `FinanceManager.Web/Controllers/AttachmentsController.cs`, `FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs`, `FinanceManager.Web/Infrastructure/RateLimitPolicies.cs`, `FinanceManager.Web/ProgramExtensions.cs`, `FinanceManager.Web/appsettings.Production.json`, `FinanceManager.Web/appsettings.json`, `NuGet.config`, `global.json`, `.github/dependabot.yml`, `FinanceManager.Infrastructure/Setup/SetupImportService.cs`.
