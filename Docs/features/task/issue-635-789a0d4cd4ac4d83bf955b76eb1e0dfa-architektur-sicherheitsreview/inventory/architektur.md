# Bestandsaufnahme: Architektur und Datenhaltung

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## Solution- und Schichtenstruktur

Die Solution enthält fünf Produktivprojekte, drei Testprojekte und ein Hilfsprojekt. Die Projektverweise zeigen folgende Richtung:

- `FinanceManager.Shared` hat keine Projektverweise.
- `FinanceManager.Domain` verweist auf `Shared` (`FinanceManager.Domain/FinanceManager.Domain.csproj`).
- `FinanceManager.Application` verweist auf `Domain` und `Shared` (`FinanceManager.Application/FinanceManager.Application.csproj`).
- `FinanceManager.Infrastructure` verweist auf `Domain` und `Application` (`FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj`).
- `FinanceManager.Web` verweist auf `Application`, `Infrastructure`, `Domain`, `Shared` und zusätzlich auf das Tool `FinanceManager.HelpSearchIndexGenerator` (`FinanceManager.Web/FinanceManager.Web.csproj`).
- Die Testprojekte verweisen direkt auf mehrere Produktivprojekte; Integrationstests referenzieren auch `FinanceManager.Tests`.

Ungefähre C#-Dateimengen im untersuchten Stand: Domain 80, Application 129, Infrastructure 367, Shared 250, Web 296. `FinanceManager.Web/Controllers` enthält 38 Controller-Dateien.

## Start und Dependency Injection

- `Program.Main` erstellt den `WebApplicationBuilder`, ruft `ConfigureLogging`, `RegisterAppServices`, nach dem Build `ApplyMigrationsAndSeed`, `ApplyPersistedUpdateSettings` und `ConfigureMiddleware` und startet anschließend die Anwendung (`FinanceManager.Web/Program.cs:19-38`).
- Die Registrierung erfolgt nicht in einer separaten Startup-Klasse, sondern in Erweiterungsmethoden in `FinanceManager.Web/ProgramExtensions.cs`.
- `builder.Services.AddControllers()` erfolgt in `ProgramExtensions.cs:99`; MVC-Endpunkte werden über `app.MapControllers()` in `ProgramExtensions.cs:833` gemappt.
- Infrastruktur-DI erfolgt zentral über `AddInfrastructure` (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:72`).

## Persistenz

- Der zentrale EF-Core-Kontext ist `FinanceManager.Infrastructure/AppDbContext.cs`.
- Es werden sowohl `AddDbContext` als auch `AddDbContextFactory` registriert; beide verwenden SQLite mit `connectionString ?? "Data Source=financemanager.db"` (`FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:72-80`).
- Beim Start werden `db.Database.Migrate()` und anschließend `SchemaPatcher.RunPostMigrationPatches(...)` ausgeführt (`FinanceManager.Web/ProgramExtensions.cs:849-860`).
- Das Verzeichnis `FinanceManager.Infrastructure/Migrations` enthält 183 C#-Dateien im untersuchten Stand.
- `SchemaPatcher` ergänzt nach EF-Migrationen Laufzeitpatches. Unter anderem enthält er `ALTER TABLE`-Anweisungen für zusätzliche Spalten in `AspNetUsers` (`FinanceManager.Infrastructure/Setup/SchemaPatcher.cs:14-35`, `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs:182-191`). Der Kommentar beschreibt die Ausführung nach `db.Database.Migrate()` (`FinanceManager.Infrastructure/Setup/SchemaPatcher.cs:18`).
- Der `SchemaPatcher` enthält außerdem eine Migration von Backup-Dateien in benutzerspezifische Verzeichnisse und normalisiert/vergibt Dateinamen mit `Path.GetFileName*` (`FinanceManager.Infrastructure/Setup/SchemaPatcher.cs:104-161`).

## Mandanten-/Benutzerbezug

- Benutzereigene Entitäten verwenden `OwnerUserId`. In `AppDbContext` sind zahlreiche `OwnerUserId`-Pflichtfelder und zusammengesetzte Indizes konfiguriert, z. B. eindeutige Namen je Benutzer (`FinanceManager.Infrastructure/AppDbContext.cs:477-483`, `600-628`, `657-686`, `724-726`, `770-825`, `859-880`, `920-943`, `968-981`).
- `ClearUserDataAsync` löscht benutzerbezogene Daten anhand von `OwnerUserId` bzw. über Besitzerpfade wie Konto/Kontakt/Wertpapier/Sparplan (`FinanceManager.Infrastructure/AppDbContext.cs:1084-1263`).
- Als explizit globale bzw. nicht benutzerspezifische Datenpools wurden im Code/Modell dokumentiert bzw. erkennbar:
  - `CurrencyExchangeRate`: „Global reference pool (no OwnerUserId): one row per currency/date/source“ (`FinanceManager.Infrastructure/AppDbContext.cs:748`).
  - MCP-bezogene Einstellungen/Tokens, IP-Block-Einträge, SecurityTxt-/Well-known-Konfigurationen sind nicht normalen benutzerindividuellen Fachdaten zugeordnet; Details sind in den jeweiligen Entitäten und Controllern zu prüfen.
- Die Projektregeln verlangen, dass globale benutzerübergreifende Datenpools nur bei expliziter Anforderung zulässig und dokumentiert sind (`AGENT.md`, Abschnitt „Benutzerbezug der Datensätze“).

## Backup-/Restore-Architektur

- Backups werden als ZIP-Dateien mit einer einzelnen NDJSON-Nutzlast gespeichert; zusätzlich wird ein Datenbankdatensatz je Backup geführt (`FinanceManager.Infrastructure/Backups/BackupService.cs:16-26`, `109-141`).
- Backup-Dateien liegen in benutzerspezifischen Verzeichnissen; `ResolveStoragePath` akzeptiert nur reine Dateinamen (`Path.GetFileName(storagePath) == storagePath`) und kombiniert sie mit dem Owner-Verzeichnis (`FinanceManager.Infrastructure/Backups/BackupService.cs:99-105`).
- Uploads werden zunächst als `upload-{Guid}.zip` gespeichert, dann validiert und schließlich als Backupdatensatz mit `OwnerUserId` registriert (`FinanceManager.Infrastructure/Backups/BackupService.cs:154-194`).
- `SetupImportService` importiert versionierte Backupdaten; viele Sektionen werden optional per `TryGetProperty` verarbeitet, damit ältere Backups ohne neuere Sektionen lesbar bleiben (u. a. `FinanceManager.Infrastructure/Setup/SetupImportService.cs:363-422`, `919-1093`, `1179-1553`).
- Die Projektregeln verlangen, dass jedes neue persistierte Feld in Backup-DTOs, Export und Import berücksichtigt wird und neue DTO-Parameter Default-Werte erhalten (`AGENT.md`, Abschnitt „Backup-Vollständigkeit bei neuen Datenbankfeldern“).

## Anhänge

- Anhänge werden als Entitäten in der Datenbank geführt; das Modell enthält u. a. `OwnerUserId`, SHA-256 und Kategoriebezüge (`FinanceManager.Infrastructure/AppDbContext.cs:859-880`).
- Uploads laufen durch `AttachmentContentPolicy`, die den Inhalt serverseitig validiert und den MIME-Typ normalisiert (`FinanceManager.Web/Infrastructure/Attachments/AttachmentContentPolicy.cs:9-19`, `51`).

## Web-/UI-Architektur

- Die Anwendung ist eine Blazor-Server-Anwendung mit API-Controllern. `InteractiveServer` ist projektseitig für Blazor-Seiten vorgeschrieben (`AGENT.md`, Abschnitt „Weitere projektspezifische Regeln“).
- UI-Texte sollen aus resx-Ressourcen in Deutsch und Englisch stammen; interne Links/Assets sollen nicht root-absolut referenziert werden, damit Reverse-Proxy-Unterordner mit `UsePathBase()` funktionieren (`AGENT.md`, Abschnitt „Weitere projektspezifische Regeln“).
- Für diese Link-Klasse existiert der Guard-Test `RazorRootAbsolutePathTests` (siehe [tests.md](tests.md)).

## Hintergrunddienste und externe Integrationen

- Produktiv sind Hintergrundtasks und der SecurityPriceWorker aktiviert (`FinanceManager.Web/appsettings.Production.json:28-35`).
- AlphaVantage wird für Wertpapierkurse genutzt; die Produktivkonfiguration begrenzt Symbole und Requests pro Minute (`FinanceManager.Web/appsettings.Production.json:22-27`). Der allgemeine Konfigurationsteil erläutert, dass Aufrufe ohne API-Key bzw. bei `Enabled=false` deaktiviert werden (`FinanceManager.Web/appsettings.json:35`).
- Update-Funktionen sind konfigurierbar; produktiv ist `Updates.Enabled=false`, während hosted services grundsätzlich aktiviert sind (`FinanceManager.Web/appsettings.Production.json:36-48`).
- MCP-spezifische Authentifizierung und Download-Tickets existieren unter `FinanceManager.Web/Mcp` bzw. als Policy-Erweiterung in `ProgramExtensions.cs:430-437`.
