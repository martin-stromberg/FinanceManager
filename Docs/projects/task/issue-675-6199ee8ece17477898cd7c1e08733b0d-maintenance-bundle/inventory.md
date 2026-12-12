# Bestandsaufnahme – maintenance bundle

Branch: `task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle`  
Stand: 2026-12-07

Hinweis zur Erstellung: Ein zunächst delegierter Bestandsaufnahme-Agent blieb ohne Abschluss hängen. Diese Bestandsaufnahme wurde daher vom Hauptagenten auf Basis direkter Repository- und Issue-/PR-Prüfung erstellt; die Phasentrennung bleibt erhalten.

## 1. Ausgangszustand und Anforderungsquellen

- Der aktuelle Branch ist bereits der vorgesehene Projektbranch und steht ohne eigene Änderungen auf `origin/staging` (`d3239236`).
- `dotnet --list-sdks` zeigt lokal `10.0.404` und `11.0.100`; `dotnet --version` löst im Repository aktuell zu `11.0.100` auf.
- Issue #675 beschreibt verbindlich ein gemeinsames Maintenance-Bundle mit einem PR gegen `staging`, erkennbaren Themencommits und den Teilissues #666, #661, #663, #654, #656.
- PR #643 ist offen und aktualisiert `Microsoft.IdentityModel.Tokens` und `System.IdentityModel.Tokens.Jwt` von 8.23.0 auf 8.25.0 sowie `Microsoft.Playwright` von 1.65.1 auf 1.65.2.
- PR #644 ist offen und aktualisiert `xunit.v3` von 4.0.3 auf 4.0.4. Die ursprüngliche Verwechslung mit #656 ist in Issue #675 inzwischen durch das abgehakte Klärungskästchen bestätigt: PR #644 ist der zweite zu integrierende Dependabot-PR.
- PR #648 ist geschlossen, aber nicht gemergt. Die Datei `Docs/maintenance/architecture-security-review-2026-12.md` ist auf dem aktuellen `staging`-Stand nicht vorhanden. PR #648 ist daher nur fachlicher Referenzpunkt, nicht direkt als Datei im Basisbranch verfügbar.

## 2. SDK- und CI-Ausgangslage (#663)

- `global.json` enthält nur:

  ```json
  {
    "test": {
      "runner": "Microsoft.Testing.Platform"
    }
  }
  ```

- Alle Projekte targetieren `net10.0`.
- Die CI verwendet mehrfach `actions/setup-dotnet` mit `dotnet-version: '10.0.x'`; u. a. in `.github/workflows/pr-staging-ci.yml`, `.github/workflows/staging-ci.yml`, `.github/workflows/security-scan.yml`, `.github/workflows/release.yml` und `.github/actions/build-and-package/action.yml`.
- Ohne SDK-Pinning wählt die lokale CLI das neueste installierte SDK (`11.0.100`). Das ist exakt der im Issue beschriebene Reproduzierbarkeitsbefund.
- `10.0.404` ist lokal installiert und kann nach einer Pinning-Regel innerhalb der 10er-Linie verwendet werden.

## 3. `ProgramExtensions` und Start-/Middleware-Struktur (#666)

`FinanceManager.Web/ProgramExtensions.cs` hat 1023 Zeilen und ist der zentrale Änderungs-Hotspot.

### Öffentliche Einstiege

- `ConfigureLogging` (Zeilen 69–82)
- `RegisterAppServices` (Zeilen 89–554, ca. 465 Zeilen)
- `BuildLocalizationOptions` (Zeilen 613–624)
- `ConfigureMiddleware` (Zeilen 631–871, ca. 240 Zeilen)
- `ApplyMigrationsAndSeed` (Zeilen 883–917)
- `ApplyPersistedUpdateSettings` (Zeilen 935–947)

### Große Concern-Blöcke innerhalb `RegisterAppServices`

- Lokalisierung, Razor Components, Controllers, Infrastructure, HttpContext, Attachments, Backup-/MassImport-/Auth-Optionen (ca. 91–124)
- Rate limiting inkl. MCP-spezifischer Partitionierung und Hilfsmethode `ExtractMcpHint` (ca. 125–159 und 556–573)
- DataProtection (ca. 160–166)
- BackgroundTasks und Hosted Services (ca. 168–183)
- Feiertage, Notifications, Postings/Budget, LoadingBar, Help, MonthlyReminder (ca. 185–222)
- API-/HttpClient-Verdrahtung (ca. 224–261)
- Self-Update inkl. Hilfsmethode `SetInitialConfiguration` (ca. 263–277 und 575–600)
- AlphaVantage und Frankfurter FX (ca. 279–305)
- JWT, Identity, Cookies und Antiforgery (ca. 307–431)
- MCP-Authentifizierung, Authorization, SessionHub, Dispatcher, Hosted Services (ca. 433–467)
- Umfangreicher compiled MCP-Toolkatalog mit Deskriptoren und Handlern (ca. 468–553)

### Middleware-Reihenfolge mit hoher Regressionssensitivität

Die Reihenfolge in `ConfigureMiddleware` ist mit zahlreichen begründenden Kommentaren versehen und muss erhalten bleiben:

1. optional `UsePathBase` und explizit `UseRouting` wegen Reverse-Proxy-Unterordnern
2. Forwarded Headers mit expliziter Vertrauensgrenze
3. `RequestLoggingMiddleware`, `IpBlockMiddleware`, `UseRateLimiter`
4. MCP-Kill-Switch `/mcp`
5. fail-fast MCP-Registry-Aufbau
6. HTTPS-Redirection, ExceptionHandler/HSTS bzw. DeveloperExceptionPage
7. optionale E2E-Fehlerinjektion
8. CSP/Security-Headers über `OnStarting`, inklusive Hilfspfad-/Nonce-Logik und Reexecution-Verhalten
9. optionaler CSP-Reexecution-Probe
10. Integritätsprüfung statischer Help-Assets
11. statische Dateien mit `.well-known`-Sperrlogik
12. Authentication, Authorization, Antiforgery, Cookie-CSRF
13. Localization **nach** Authentication wegen `pref_lang`-JWT-Claim
14. `JwtRefreshMiddleware`, `AuthenticationRedirectMiddleware`
15. `MapStaticAssets`, Razor Components, Antiforgery-Endpunkt, Controller, MCP-Endpunkte

Private statische Keys `CspHelpSurfaceItemKey` und `CspHeaderCallbackRegisteredItemKey` gehören eng zur CSP-Middleware und müssen mit ihr verschoben werden.

### Testabdeckung

- `FinanceManager.Tests.E2E/Tests/Navigation/PathBaseSmokePlaywrightTests.cs` referenziert die PathBase-/Routing-Problematik und ist für Reverse-Proxy-Verhalten relevant.
- Es existieren Integrations- und E2E-Projekte (`FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`). Eine vollständige direkte Testabdeckung jeder Middleware-Reihenfolge ist nicht offensichtlich; mindestens Build, Integrations-/E2E-Smokes und gezielte Sichtprüfung der Pipeline-Verschiebung sind erforderlich.

## 4. `SchemaPatcher`, EF-Migrationen und historische Datenbanken (#661)

### Laufzeit-Patcher

`FinanceManager.Infrastructure/Setup/SchemaPatcher.cs` enthält drei Verantwortlichkeiten:

1. `EnsureAspNetUsersColumnsAsync` mit schemaänderndem SQL:
   - `ALTER TABLE AspNetUsers ADD COLUMN` für `ImportSplitMode`, `ImportMaxEntriesPerDraft`, `ImportMinEntriesPerDraft`, `ImportMonthlySplitThreshold`, `BenchmarkSecurityId`, `RiskFreeRate`, `ShowSharpeRatio`, `SymbolAttachmentId`, `MassImportDialogPolicy`, `KnownContactAutoCreateEnabled`
   - `CREATE INDEX IF NOT EXISTS IX_AspNetUsers_BenchmarkSecurityId`
   - Daten-`UPDATE` für `ImportMonthlySplitThreshold`
2. `MigrateBackupStorageAsync`: Dateimigration flacher Backup-Dateien in nutzerbezogene Unterverzeichnisse; idempotent und durch Tests abgedeckt.
3. Prüfung/Enqueue von `RebuildAggregates`-Hintergrundtasks, wenn keine Valuta-Aggregate vorhanden sind.

`ProgramExtensions.ApplyMigrationsAndSeed` ruft `db.Database.Migrate()` und danach `SchemaPatcher.RunPostMigrationPatches` auf; Fehler des Patchers werden geloggt und nicht erneut geworfen.

### Migrationslandschaft

- Die Migrationshistorie liegt in zwei Verzeichnissen:
  - `FinanceManager.Infrastructure/Migrations/` (aktuelle Hauptablage mit `AppDbContextModelSnapshot` und den neuesten Migrationen)
  - `FinanceManager.Infrastructure/Data/Migrations/Identity/` (historischer Abschnitt der Kette ab Identity-Umstellung)
- Die zweigeteilte Ablage ist historisch gewachsen; neue Migrationen sollten der aktuellen Hauptablage `FinanceManager.Infrastructure/Migrations/` folgen.
- `20250919084706_AddUserImportSplitSettings` ist leer (`Up`/`Down` ohne Operationen).
- `Data/Migrations/Identity/20251028190000_FixUserImportSplitSettings` baut `AspNetUsers` per Tabellen-Rebuild vollständig neu auf. Die neue Tabelle enthält bereits alle späteren Benutzer-Spalten (`BenchmarkSecurityId`, `RiskFreeRate`, `ShowSharpeRatio`, `SymbolAttachmentId`, `MassImportDialogPolicy`, `KnownContactAutoCreateEnabled`) plus Import-Split-Spalten, Defaults, Benchmark-Index und Benchmark-Fremdschlüssel.
- Mehrere spätere Migrationen enthalten auskommentierte `AddColumn`-/`CreateIndex`-/`AddForeignKey`-Operationen, weil sie die Spalten durch `FixUserImportSplitSettings` erwarten (u. a. `20260425085408_AddReturnAnalysisSettingsToUser`, `20260703061917_202607030850_AddMassImportDialogPolicy`, `20260710090000_AddKnownContactAutoCreateSetting`).
- Der Laufzeit-Patcher erzeugt nicht den Benchmark-Fremdschlüssel und ist damit nicht äquivalent zur Migration. Zusätzlich belegt die Detailanalyse einen bereits ausgelieferten Datenverlust-Pfad: Pre-v1.20-Datenbanken verlieren beim Upgrade Nicht-Default-Werte der Import-Split-Einstellungen, weil der Rebuild-INSERT nur Basis-Spalten kopiert.

### Historische Ausgangszustände

Mindestens diese Zustände müssen beachtet werden:

1. Frische Installation: alle Migrationen werden der Reihe nach angewendet; `FixUserImportSplitSettings` erzeugt das Zielschema.
2. Datenbank mit leerer `AddUserImportSplitSettings`-Migration und anschließend korrekt angewendeter `FixUserImportSplitSettings`: Zielschema vorhanden.
3. Datenbank, bei der ältere Laufzeit-Patcher bereits einzelne Spalten ergänzt hatten, bevor `FixUserImportSplitSettings` anlief: Der Rebuild kopiert nur die als garantiert vorhanden angenommenen Basis-Spalten; Werte in den Zusatzspalten können verloren bzw. durch Defaults ersetzt worden sein. Dieser Zustand ist historisch schwer rekonstruierbar.
4. Datenbank, die durch `EnsureCreated` statt Migrationen erzeugt wurde: `db.Database.Migrate()` kann mit SQLite-Fehler „table already exists“/SQL Error 1 scheitern. Der Nutzer verlangt in diesem Fall Erkennung, Umbenennung der alten Datenbank, Neuaufbau und Datenübernahme.
5. Datenbank mit unvollständiger oder beschädigter Migrationshistorie: nicht eindeutig automatisch reparierbar; zumindest Erkennung und sicheres Verhalten erforderlich.

SQLite kennt kein `ADD COLUMN IF NOT EXISTS`. Eine neue Migration kann deshalb nicht einfach dieselben `ALTER TABLE`-Befehle ausführen, ohne bei Datenbanken mit bereits vorhandenen Spalten zu scheitern. Weil `FixUserImportSplitSettings` im normalen Migrationspfad bereits das Zielschema erzeugt, ist die primäre Sanierung nicht „nochmals Spalten hinzufügen“, sondern:

- Schema-DDL aus dem Laufzeit-Patcher entfernen,
- verbleibende nicht-schemabezogene Sonderfälle (Backup-Dateien, Aggregate-Rebuild) klar benennen und testen,
- inkompatible Altdatenbanken vor bzw. während der Migration erkennen und auf den dokumentierten Neuaufbau-/Datenübernahme-Pfad führen.

### Tests

- `FinanceManager.Tests/Infrastructure/SchemaPatcherBackupMigrationTests.cs` deckt die Backup-Dateimigration mit zwei Fällen ab.
- Für die schemaändernden Patcher-Anteile wurden keine direkten Tests gefunden.
- Migrationstests für frische Datenbanken und historische Ausgangszustände sind nicht vorhanden und müssen ergänzt werden.

## 5. Paketreferenzen und Dependency-Hygiene (#654, #656, PR #643/#644)

### `FinanceManager.Web.csproj`

Relevante direkte Referenzen:

- `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15
- `Microsoft.Extensions.Http` 10.0.15
- `Microsoft.Extensions.Identity.Core` 10.0.15
- `Microsoft.IdentityModel.Tokens` 8.23.0
- `System.IdentityModel.Tokens.Jwt` 8.23.0
- sechs Serilog-Pakete: `Serilog.AspNetCore`, `Serilog.Enrichers.Environment`, `Serilog.Enrichers.Process`, `Serilog.Enrichers.Thread`, `Serilog.Settings.Configuration`, `Serilog.Sinks.Console`

Es existiert keine `using Serilog`- oder erkennbare Serilog-Nutzung im Produktivcode. Das aktive Logging läuft über `Microsoft.Extensions.Logging` und den eigenen `FileLoggerProvider` in `ConfigureLogging`.

`Microsoft.Extensions.Http` und `Microsoft.Extensions.Identity.Core` im Webprojekt sind mutmaßlich redundant bzw. durch Framework-/Identity-Referenzen abgedeckt; nach Entfernung sind Restore-Warnungen und Build zu prüfen.

### `FinanceManager.Infrastructure.csproj`

Relevante direkte Referenzen:

- `Microsoft.AspNetCore.Identity` 2.3.14 (Legacy)
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15
- `Microsoft.Extensions.Identity.Core` 10.0.15
- `Microsoft.IdentityModel.Tokens` 8.23.0
- `System.IdentityModel.Tokens.Jwt` 8.23.0
- `Portable.BouncyCastle` 1.9.0
- `Microsoft.Extensions.Http` 10.0.15

Keine Verwendung von `Org.BouncyCastle` im Produktivcode gefunden. `Portable.BouncyCastle` ist vermutlich ein Relikt; PDF-/Krypto-Pfade müssen nach Entfernung durch Tests/Smoke geprüft werden.

Die Legacy-Referenz `Microsoft.AspNetCore.Identity` 2.3.14 steht neben modernen 10er-Identity-Paketen. Verwendete Typen umfassen u. a. `IPasswordHasher<User>`, `IdentityDbContext<User, IdentityRole<Guid>, Guid>`, `RoleManager`, `IRoleStore`, `RoleStore`, `IdentityUserRole`. Nach Entfernung ist zu prüfen, ob die 10er-Pakete ausreichen oder eine `FrameworkReference` auf `Microsoft.AspNetCore.App` erforderlich ist. Die Detailanalyse zeigt zusätzlich, dass `SignInManager<User>` in `UserAuthService.cs` nur über das ASP.NET-Core-Shared-Framework bezogen werden kann; `FrameworkReference` ist deshalb die wahrscheinlich korrekte Ersatzform.

### `FinanceManager.Tests.csproj`

Relevante direkte Referenzen:

- `Microsoft.AspNetCore.Mvc.Core` 2.3.14 (Legacy)
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15
- `Microsoft.Extensions.Identity.Core` 10.0.15
- `Serilog.Sinks.Console`
- `xunit.v3` 4.0.3
- weitere ASP.NET-/Identity-nahe Pakete

Es gibt 25 Treffer für `Microsoft.AspNetCore.Mvc` in Tests, u. a. Controller-/Result-/ModelState-Typen. Nach Entfernung der 2.3.14-Referenz ist zu prüfen, ob eine explizite `<FrameworkReference Include="Microsoft.AspNetCore.App" />` erforderlich ist oder die Referenz auf `FinanceManager.Web` ausreicht.

### `FinanceManager.Tests.E2E.csproj`

- `Microsoft.Playwright` 1.65.1
- `xunit.v3` 4.0.3

PR #643 hebt Playwright auf 1.65.2 an; PR #644 hebt `xunit.v3` auf 4.0.4 an. Beide Updates müssen ggf. in mehreren Testprojekten konsistent erfolgen.

## 6. Test- und Verifikationsinfrastruktur

- Solution: `FinanceManager.sln`
- Unit-/Komponententests: `FinanceManager.Tests`
- Integrations-/API-Tests: `FinanceManager.Tests.Integration` und `FinanceManager.Tests.Integration.ApiClient`
- E2E-/Playwright-Tests: `FinanceManager.Tests.E2E`
- Microsoft.Testing.Platform ist bereits über `global.json` konfiguriert.
- `RazorRootAbsolutePathTests` und `EnumCoverageTests` sind projektspezifische Schutztests; sie sind bei relevanten Änderungen mitlaufen zu lassen.
- Backup-/Restore-Tests liegen in `FinanceManager.Tests/Infrastructure` vor und sind für Migrationsschritte relevant.

## 7. Risiken und besondere Abhängigkeiten

1. **Middleware-Reihenfolge:** Bereits kleine versehentliche Verschiebungen können Auth, Lokalisierung, Rate-Limits, CSP oder Reverse-Proxy-Verhalten ändern.
2. **Datenbankmigration:** Die Kombination aus leerer Altmigration, Tabellen-Rebuild, Laufzeit-Patcher und `EnsureCreated`-Datenbanken ist der größte fachliche Risikoblock des Bundles.
3. **Dependency-Änderungen:** Entfernen scheinbar ungenutzter Pakete kann transitive Laufzeitpfade betreffen; Build allein reicht nicht als Nachweis.
4. **Parallelität der Dependabot-PRs:** Die Änderungen müssen im Bundle übernommen werden; ein paralleler Merge würde denselben Dependency-Bereich verändern und Konflikte erzeugen.
5. **Gemischte Paketlinien:** Es existieren neben 10.0.15 auch Pakete mit 11.0.0 (z. B. `Microsoft.AspNetCore.Cryptography.KeyDerivation`, einige `Microsoft.Extensions.*`). Eine generelle Bereinigung ist nicht Teil des Scopes; nur unmittelbar betroffene Konflikte dürfen angegangen werden.

## 8. Konsequenz für die Planung

- #663 ist klein und sollte zuerst erfolgen, damit alle weiteren Builds reproduzierbar auf der .NET-10-Linie laufen.
- #666 sollte vor #661 erfolgen, damit die Start-/Migrationslogik nach der Entzerrung an klar benannten Stellen angepasst wird.
- #661 benötigt eine eigene, sorgfältige technische Teilplanung und darf nicht als reine Löschung von Patcher-SQL behandelt werden.
- #654, #656 und die Dependabot-Integration bilden einen gemeinsamen Dependency-Block und sollten erst nach der Struktur-/Migrationsarbeit oder zumindest koordiniert in klar getrennten Commits erfolgen.
