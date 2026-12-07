# Schritt 3 (#661): SchemaPatcher-Bereinigung + Legacy-SQLite-Recovery

## Architektur

### SchemaPatcher (`FinanceManager.Infrastructure/Setup/SchemaPatcher.cs`)

- `EnsureAspNetUsersColumnsAsync` (rohes `ALTER TABLE` / `CREATE INDEX` / `UPDATE`) wurde **vollständig entfernt**. Schemaevolution ist ausschließlich EF-Core-Migrationen vorbehalten.
- Verbleiben zwei klar benannte, idempotente **Post-Migration-Tasks** (Verhalten unverändert):
  1. `MigrateBackupStorageAsync` – Dateiumzug flacher Legacy-Backups in Benutzer-Unterverzeichnisse (reine Datei-/Datenmigration, keine Schemaänderung).
  2. Enqueue von `RebuildAggregates`-Hintergrundtasks, wenn keine Valuta-Aggregate existieren.
- Die öffentliche Signatur `RunPostMigrationPatches(IServiceProvider, AppDbContext, ILogger)` bleibt unverändert, damit die Webintegration nicht angepasst werden muss.

### LegacySqliteDatabaseRecovery (`FinanceManager.Infrastructure/Setup/LegacySqliteDatabaseRecovery.cs`)

Neue statische Komponente für den kontrollierten Recovery-Pfad historischer, nicht migrierbarer SQLite-Datenbanken (typisch: `EnsureCreated()`-Altbestände ohne verwertbare `__EFMigrationsHistory`; historische `Users`/`Username`-Benennung aus der Zeit vor `AddIdentityUsers`).

**API:**

| Member | Verhalten |
|---|---|
| `TryResolveDatabasePath(string? connectionString, string? basePath, out string databasePath)` | Ermittelt den DB-Dateipfad per `SqliteConnectionStringBuilder`; relative Pfade werden gegen `basePath` (ContentRoot) aufgelöst. `:memory:`/`Mode=Memory`/unparsbare Strings → `false`. |
| `IsLegacyDatabase(string databasePath)` | `true`, wenn Datei existiert, mindestens eine Benutzertabelle enthält und keine oder eine leere `__EFMigrationsHistory` hat. Read-only geöffnet, wirft nicht. |
| `IsRecoverableMigrationFailure(SqliteException)` | `true` bei `SqliteErrorCode == 1` (bekannter Migrationsfehler gegen out-of-band erzeugtes Schema). |
| `ShouldRecoverAfterMigrationFailure(SqliteException, string databasePath)` | Kombinationsguard für den Webstart: ErrorCode 1 **und** echte Legacy-DB. |
| `RenameToLegacyFile(string databasePath)` | Benennt die Datei im selben Ordner in `<name>.legacy-<yyyyMMddHHmmss><ext>` um (Kollisionen → numerisches Suffix). Move, nie Copy/Delete; Retry-Logik (3 Versuche, `SqliteConnection.ClearAllPools()` + 200 ms), weil SQLite-Connection-Pooling Dateihandles offen halten kann. |
| `Recover(string databasePath, Func<bool> recreateDatabase, ILogger)` | Vollablauf: (1) Rename, (2) Callback erzeugt frische migrierte DB am Originalpfad, (3) `CopyData`. Schlägt (2) fehl, wird die Legacy-Datei best-effort an den Originalpfad zurückverschoben (partielle DB wird gelöscht – Nutzdaten existieren nur in der Legacy-Datei) und `LegacyDatabaseRecoveryException` geworfen. Schlägt (3) fehl, wird die unvollständige neue DB entfernt und die Legacy-Datei best-effort an den Originalpfad zurückverschoben, damit ein späterer Start die Recovery erneut versuchen kann statt mit einer leeren migrierten DB hochzufahren. |
| `CopyData(string legacyPath, string targetPath, ILogger?)` | Öffnet Ziel-DB, `ATTACH` der Legacy-DB, `PRAGMA foreign_keys=OFF`, kopiert in **einer Transaktion** tabellenweise nur gemeinsame Spalten. Mapping `Users`→`AspNetUsers`, Spaltenmapping `Username`→`UserName`. `sqlite_sequence` wird für kopierte Tabellen per `INSERT OR REPLACE` übernommen. `__EFMigrationsHistory` und `sqlite_%`-Tabellen werden übersprungen. Legacy-Tabellen ohne Zielgegenstück werden **gezählt und im Report ausgewiesen** (`SkippedTables`/`SkippedRows`), nie still verworfen. Nach Commit: `foreign_keys=ON`, `PRAGMA foreign_key_check` wird ausgewertet (Verletzungen = Warnung im Report, kein Fehler). Schwerwiegende Fehler → Rollback + `LegacyDatabaseRecoveryException` mit Diagnose; Legacy-Datei bleibt immer erhalten. Rückgabe: `LegacyDatabaseCopyReport` (pro Tabelle `RowsCopied` via `changes()`). |

**Bewusste Grenzen (Best-Effort):**

- Spalten, die nur im Legacy-Schema existieren, gehen pro Zeile verloren (kein Ziel); nur ganze ungemappte Tabellen werden gezählt.
- Aus dem aktuellen Schema entfernte Tabellen können nicht kopiert werden (werden reportet).
- Keine Typkonvertierung; SQLite ist lenient, aber unpassende Werte können als FK-Verletzungen oder spätere Laufzeitfehler auftauchen.
- FK-Verletzungen nach der Kopie schlagen den Recovery nicht fehl (Report/Log), weil teilweise inkonsistente Altbestände erwartet werden.


### UserImportSettingsRebuildGuard

Zusätzlich zum Recovery-Pfad schützt `UserImportSettingsRebuildGuard` künftige Upgrades von Pre-v1.20-Datenbanken vor dem bekannten Einstellungsverlust der bereits veröffentlichten `FixUserImportSplitSettings`-Migration. Wenn diese Migration noch aussteht und die früher per Runtime-Patcher ergänzten Spalten bereits existieren, liest der Guard zehn benutzerbezogene Import-/Analyse-Einstellungen vor `Database.Migrate()` in einen Snapshot, legt zusätzlich eine konservative Dateikopie `*.before-usersettings-rebuild-*` der Datenbank an und schreibt die Werte nach erfolgreicher Migration transaktional zurück. Die veröffentlichte Migration selbst bleibt unverändert. Bereits früher verlorene Werte können nicht rekonstruiert werden; für noch nicht aktualisierte Altstände wird der Verlust verhindert. Restore-Fehler sind bewusst fatal statt stillschweigend, damit kein Datenverlust als normaler Start durchgeht.

## Webstart-Integration (umgesetzt)

`StartupTaskExtensions.ApplyMigrationsAndSeed` ermittelt den SQLite-Dateipfad aus `db.Database.GetConnectionString()` und prüft vor der Migration, ob eine Legacy-DB ohne verwertbare Migrationshistorie vorliegt. In diesem Fall läuft `Recover` direkt mit `db.Database.Migrate()` als Recreate-Callback. Zusätzlich bleibt der bisherige `SqliteErrorCode == 1`-Pfad als Fallback erhalten: Schlägt die Migration mit diesem Fehlerbild fehl und die Datei ist eine erkannte Legacy-DB, wird dieselbe Recovery ausgelöst. Danach laufen unverändert `RunPostMigrationPatches`, Admin-Role-Seed und Auto-Initialisierung.

Nicht als Legacy erkannte oder anderweitig inkonsistente Datenbanken behalten das bisherige Fehlerverhalten (Log + Rethrow); es findet kein spekulativer Neuaufbau bei unklarem Schemafehler statt.

## Tests

`FinanceManager.Tests/Infrastructure/`:

- `LegacySqliteDatabaseRecoveryTests` (9 Facts) sowie `UserImportSettingsRebuildGuardTests` (2 Facts): Legacy-Erkennung ohne Migrationshistorie, Nicht-Erkennung von frischen/migrierten/fehlenden DBs, Pfadauflösung inkl. `:memory:`-Ablehnung, Rename-Kollisionsbehandlung, **End-to-End-Recovery** gegen eine realistische `EnsureCreated()`-DB mit anschließender echter EF-Migration und Datenübernahme (`AspNetUsers`), `Users`/`Username`→`AspNetUsers`/`UserName`-Mapping (isoliert), Skipped-Rows-Report für entfernte Tabellen, Restore bei fehlschlagendem Recreate-Callback, ErrorCode-1-Guard, Restore bei fehlschlagender Datenkopie (kein Zurückbleiben einer leeren Ziel-DB).
- `SchemaPatcherSourceGuardTests` (3 Facts): Reflexionstest gegen `EnsureAspNetUsers*`-Methoden, Stabilität der öffentlichen `RunPostMigrationPatches`-Signatur, Source-Guard gegen `ALTER TABLE`/`CREATE INDEX`/`CREATE TABLE`/`DROP TABLE`/`ADD COLUMN` im SchemaPatcher.
- Bestehende `SchemaPatcherBackupMigrationTests` (Backup-Umzug) laufen unverändert grün.

**Ergebnis:** `dotnet test --filter "FullyQualifiedName~LegacySqliteDatabaseRecoveryTests|FullyQualifiedName~SchemaPatcher"` → **17/17 bestanden** (0 Fehler, ~4 s).

Keine Compilefehler durch den parallelen ProgramExtensions-Umbau festgestellt; die Webintegration des Recovery ist inzwischen in `StartupTaskExtensions` ergänzt worden.
