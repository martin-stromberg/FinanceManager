# Detail: Migrationslandschaft, `SchemaPatcher` und historische DB-Zustände (#661)

## 1. Migrationslandschaft

- **Zwei Ordner, eine Kette, ein Snapshot:**
  - `FinanceManager.Infrastructure/Migrations` — 183 Dateien inkl. `AppDbContextModelSnapshot.cs` (einziger Snapshot im Repo), Namespace `FinanceManager.Infrastructure.Migrations`.
  - `FinanceManager.Infrastructure/Data/Migrations/Identity` — 42 Dateien (20251027–20260221), Namespace `FinanceManager.Infrastructure.Data.Migrations.Identity`, **kein** eigener Snapshot.
  - Beide liegen in derselben Assembly; EF Core scannt migrations assembly-weit per `[Migration]`-Attribut — Ordner/Namespace sind irrelevant für die Kette. Die Timeline ist lückenlos: Hauptordner 20250831 (`InitialCreate`) bis 20251009 → Identity-Ordner 20251027 (`AddIdentityUsers`) bis 20260221 (`Postings_OriginalAmount`) → Hauptordner ab 20260222 bis 20261123.
  - **Auffällig:** Der Identity-Ordner ist vermutlich ein versehentlich abweichendes `--output-dir` aus der Identity-Umstellungsphase — bei neuen Migrationen (#661) ist auf einheitlichen Output zu achten.
- `AppDbContext`-Registrierung: `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs` Z. 74–80 (`UseSqlite`, `AddDbContext` + `AddDbContextFactory`, Default `Data Source=financemanager.db`). Kein `MigrationsAssembly`-/`MigrationsHistoryTable`-Override.
- EF-Migrations werden per `dotnet ef migrations add` erzeugt (Projektregel AGENT.md).

## 2. Die zentrale historische Kette um die User-Spalten

| Schritt | Datei | Inhalt |
|---|---|---|
| 20250919 `AddUserImportSplitSettings` | `Migrations/20250919084706_*` | **komplett leer** (Up/Down ohne Operationen) — veröffentlicht seit frühen Releases |
| 2025-09-19 `SchemaPatcher` erstellt | Commit `8b75c3a4` | Runtime-Workaround am selben Tag: rohe `ALTER TABLE`-Statements beim Start |
| 20251027 `AddIdentityUsers` | `Data/Migrations/Identity/20251027051958_*` | Umbenennung `Users`→`AspNetUsers`, Identity-Umstellung; in **v1.0.0** bereits enthalten |
| 20251028 `RemoveUserLockFields` | Identity-Ordner | entfernt Lock-Felder |
| 20251028 `FixUserImportSplitSettings` | Identity-Ordner; **erst Commit `dc74ae70` (2026-08-12), erster Release v1.20.0** | vollständiger SQLite-Rebuild von `AspNetUsers` (`ef_temp_AspNetUsers`) mit allen Import-Split-Spalten **und den Spalten späterer Migrationen** (`BenchmarkSecurityId`, `RiskFreeRate`, `ShowSharpeRatio`, `SymbolAttachmentId`, `MassImportDialogPolicy`, `KnownContactAutoCreateEnabled`) inkl. Index-/FK-Nachbau und `UPDATE` für `ImportMonthlySplitThreshold`; `suppressTransaction: true`, eigenes `BEGIN TRANSACTION`/`PRAGMA foreign_keys` |
| 20251101 `AddSymbolAttachmentIds` | Identity-Ordner | AspNetUsers-Spalte auskommentiert („already created by FixUserImportSplitSettings") |
| 20260425 `AddReturnAnalysisSettingsToUser` | Hauptordner | AspNetUsers-Spalten/Index/FK auskommentiert; nur `IX_Postings_SecurityId_BookingDate` aktiv |
| 20260703 `AddMassImportDialogPolicy` | Hauptordner | No-op mit Kommentar |
| 20260710 `AddKnownContactAutoCreateSetting` | Hauptordner | No-op mit Kommentar |

**Kernproblem der Historie:** `FixUserImportSplitSettings` wurde erst v1.20.0 ausgeliefert, enthält aber Spalten von Migrationen, die zeitlich (Migrations-IDs) und release-mäßig später liegen. Datenbanken durchlaufen die Kette zwar konsistent, aber:

- **Datenverlust-Pfad (bereits ausgeliefert):** Pre-v1.20-Installationen erhielten die Spalten per `SchemaPatcher` zur Laufzeit und konnten Werte ≠ Default haben (z. B. `ImportSplitMode`). Beim Upgrade auf ≥ v1.20 läuft erstmals `FixUserImportSplitSettings`; dessen `INSERT` kopiert nur 28 Basis-Spalten — die Import-Split-/Return-/MassImport-Werte werden auf Defaults zurückgesetzt. Einstellungsdaten gehen verloren (kein Datenverlust von Fachdaten, aber von Benutzereinstellungen). Dieser Zustand ist in der Upgrade-Matrix zu dokumentieren; eine nachträgliche Reparatur ist nicht mehr möglich (Daten bereits überschrieben), für künftige Migrationen aber das zentrale Lehrstück.
- **Umgekehrter Pfad unklar:** Datenbanken, die nach v1.20 neu erstellt wurden, haben alle Spalten über den Rebuild — konsistent.

## 3. `SchemaPatcher` heute — `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs` (235 Zeilen)

`RunPostMigrationPatches` (Z. 26–30 synchroner Wrapper) → `RunPostMigrationPatchesAsync`:

1. **`EnsureAspNetUsersColumnsAsync`** (Z. 174–233): rohe `ALTER TABLE "AspNetUsers" ADD COLUMN`-Statements für 10 Spalten (`ImportSplitMode` Default 2, `ImportMaxEntriesPerDraft` 250, `ImportMinEntriesPerDraft` 8, `ImportMonthlySplitThreshold` nullable, `BenchmarkSecurityId`, `RiskFreeRate` TEXT Default '0.0', `ShowSharpeRatio`, `SymbolAttachmentId`, `MassImportDialogPolicy` Default 1, `KnownContactAutoCreateEnabled` Default 1). Idempotenz ausschließlich über `catch (SqliteException)` auf die **Meldung** „duplicate column name" (stringbasiert, kulturabhängig riskant). Danach `UPDATE ... SET ImportMonthlySplitThreshold = ImportMaxEntriesPerDraft WHERE ... IS NULL` und `CREATE INDEX IF NOT EXISTS "IX_AspNetUsers_BenchmarkSecurityId"`.
   - **Beobachtung:** Auf aktuellen Datenbanken (mit `FixUserImportSplitSettings` in der Kette) ist diese Methode ein reiner No-op-Durchlauf mit 10 erwarteten Fehlern pro Start — sie existiert nur noch für Datenbanken, deren `FixUserImportSplitSettings` die Spalten nicht enthält … was nach der aktuellen Kette nicht vorkommen kann. Mögliche Restbedeutung: Datenbanken mit kaputten/manipulierten `__EFMigrationsHistory`-Einträgen oder der EnsureCreated-Fall. Das ist genau der Punkt, den #661 klären muss.
2. **`MigrateBackupStorageAsync`** (Z. 106–172): **kein Schema-, sondern Dateisystem-/Datenumzug** — verschiebt flach unter `backups/` liegende Dateien in Besitzer-Unterverzeichnisse, aktualisiert `BackupRecord.StoragePath`. Gehört nicht in EF-Migrationen; Kandidat für den „ausdrücklich begründeten, getesteten Sonderfall" (Post-Migration-Task). Test vorhanden: `FinanceManager.Tests/Infrastructure/SchemaPatcherBackupMigrationTests.cs`.
3. **RebuildAggregates-Enqueue** (Z. 44–95): prüft, ob `PostingAggregates.DateKind`-Werte existieren; wenn nicht, wird pro Benutzer ein `RebuildAggregates`-Hintergrundtask eingereiht. Ebenfalls kein Schema-Eingriff — Post-Migration-Background-Trigger. Toleriert fehlende Spalte per try/catch.

Aufrufstelle: `ProgramExtensions.ApplyMigrationsAndSeed` (Z. 890–899) — Patcher-Fehler werden geloggt und **nicht** weitergeworfen (Startup läuft weiter), außer im inneren `EnsureAspNetUsersColumnsAsync` rethrow-Pfad (Z. 229–232), der aber wiederum im äußeren catch landet.

## 4. Historische DB-Ausgangszustände (für die Upgrade-Matrix)

Datenquelle: 169 Release-Tags (v1.0.0 … v1.37.0-rc.2). Erste grobe Einordnung:

| Ausgangszustand | Schema-Merkmale | Upgrade auf aktuellen Stand heute | Unterstützung |
|---|---|---|---|
| **A: EnsureCreated-DB** (sehr frühe Dev-/Beta-Installation, keine `__EFMigrationsHistory`) | Tabellen vorhanden, keine Migrationshistorie | `Migrate()` schlägt mit SqliteException ErrorCode 1 fehl; App startet nicht (ProgramExtensions.cs:902–906) | **unklar/nicht unterstützt** — genau der in #661 geforderte Erkennen/Umbenennen/Neuanlegen/Datenübernahme-Fall |
| **B: v1.0.0–v1.19.x** (vor `FixUserImportSplitSettings`) | Historie bis dahin; User-Spalten per SchemaPatcher nachgerüstet; mögliche Nicht-Default-Werte in Import-Split-Einstellungen | `FixUserImportSplitSettings` läuft; Rebuild kopiert nur Basis-Spalten → **Einstellungswerte gehen verloren** (Defaults), Rest konsistent | funktioniert, mit bekanntem Einstellungsverlust |
| **C: v1.20.0+** | Rebuild in Historie; alle Spalten vorhanden | reguläre Migration, Patcher no-op | voll unterstützt |
| **D: Frischinstallation aktuell** | komplette Kette ab `InitialCreate` | regulär | voll unterstützt |
| **E: manipulierte/inkonsistente Historie** (z. B. `__EFMigrationsHistory`-Einträge fehlen, aber Spalten vorhanden — z. B. durch Restore fremder DB-Dateien) | uneindeutig | Einzelfall; SQLite-Rebuilds können an bereits vorhandenen Indizes/Constraints scheitern | **unklar** — Risikoquelle |

**Hinweis zur Matrix-Ausarbeitung:** Die konkrete Migrations-Endmarke je Release lässt sich mechanisch erheben (`git ls-tree` der Tags auf die Migrationsordner bzw. Auswertung des Snapshots je Tag). Empfehlung: repräsentative Stützstellen statt aller 169 Tags — mindestens v1.0.0, erste Version mit Identity-Umstellung, v1.19.x (letzte vor v1.20), v1.20.0, aktuell.

## 5. Warum SQLite-Schema-Migrationen hier schwierig sind (Beleglage aus dem Bestand)

1. **Kein idempotentes `ADD COLUMN`** in SQLite — `IF NOT EXISTS` existiert für Spalten nicht. Der SchemaPatcher „löst" das über catch auf die englische Fehlermeldung; robuste Alternativen: `PRAGMA table_info`-Abfrage vor dem ALTER (im Patcher nicht implementiert).
2. **Kein `DROP COLUMN`/`ALTER COLUMN` in älteren SQLite-Versionen** bzw. eingeschränkt — EF erzeugt deshalb Tabellenrebuilds; der manuelle Rebuild in `FixUserImportSplitSettings` zeigt den vollständigen Aufwand: `PRAGMA foreign_keys=0`, Temp-Tabelle mit kompletter Zielschema-Definition, spaltenselektives INSERT, DROP, RENAME, Index-/FK-Nachbau, `suppressTransaction` nötig (SQLite-Peculiaritäten mit PRAGMA in Transaction).
3. **Rebuilds sind nicht datenerhaltend für nicht kopierte Spalten** — der INSERT selektiert explizit; jede vergessene Spalte ist Datenverlust (siehe Import-Split-Fall).
4. **EF-Migrationen sind nicht reentrant**: einmal in `__EFMigrationsHistory` eingetragene Migrationen laufen nie wieder — nachträgliche Fixes an bereits ausgelieferten Migrationen (wie das nachträgliche Hineinziehen späterer Spalten in `FixUserImportSplitSettings`) wirken nur auf Datenbanken, die diese Migration noch nicht ausgeführt haben. Genau deshalb existiert der SchemaPatcher überhaupt noch.
5. **Reihenfolge-Zwang:** Migrationen laufen strikt nach ID; eine Migration kann nicht „wissen", ob eine spätere Spalte schon existiert — die kommentierten No-op-Migrationen (MassImport/KnownContact/ReturnAnalysis) sind das Symptom: Der Rebuild hatte die Spalten „vorweggenommen", die Originalmigrationen mussten kastriert werden, statt doppelte Spalten zu riskieren. Jede #661-Lösung muss diese veröffentlichte Historie unverändert lassen und darf nur **neue** Migrationen anhängen bzw. den Runtime-Pfad ersetzen.

## 6. Vorhandene Tests

- `FinanceManager.Tests/Infrastructure/SchemaPatcherBackupMigrationTests.cs` — deckt `MigrateBackupStorageAsync` ab.
- `FinanceManager.Tests/Infrastructure/PostingTypeMigrationBackfillTests.cs` — Backfill-Logik (PostingType), kein SchemaPatcher.
- **Keine Tests** für `EnsureAspNetUsersColumnsAsync`, keine Upgrade-Tests gegen historische DB-Stände, kein Test des EnsureCreated-Fehlerpfads.
- Integrationsseitig fährt `TestWebApplicationFactory` die Migrationen implizit bei jedem Factory-Start (frische DB, Pfad D) — ein indirekter Regressionsschutz für „frische Kette läuft".

## 7. Wiederverwendbare Bausteine für #661

- `FixUserImportSplitSettings` als Vorlage für einen korrekt strukturierten SQLite-Rebuild in einer Migration (inkl. PRAGMA-/Transaction-Behandlung).
- `SchemaPatcher.MigrateBackupStorageAsync` und Rebuild-Enqueue sind als **Post-Migration-Hooks** bereits sauber vom Schema-Teil getrennt — sie können in eine entzerrte Startstruktur (#666) unter „PostMigrationTasks" umziehen, ohne EF-Migrationen zu belasten.
- `TestWebApplicationFactory` + file-basierte SQLite-DBs als Testgerüst für Upgrade-Matrix-Tests (DB-Datei auf Stand X präparieren → Migrationen fahren → Schema/Werte assertieren).
