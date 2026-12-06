# Testbestand und Ausgangszustand der Tests

Ermittelt am 2026-12-06 auf Commit `527aaaf` (Branch `task/issue-650-68d8ba44f4854bafa3d765266b207622-maintenance-itext-abhaengigkei`, Stand des Backmerge aus main #647). Alle exakten Kommandos, Exit-Codes und Ergebnisdateien liegen unter `inventory/test-results/` (`*.command.txt`, `*.exitcode.txt`, `*.log`, `*.trx`, Coverage-Archive).

## Testumgebung

- Windows 11, .NET SDK 11.0.100 und 10.0.404, Laufzeit 10.0.15, Ziel-Framework der Projekte `net10.0`
- Node.js v24.15.0, Python 3.13.14
- Playwright-Browser installiert; E2E-Lauf mit `PLAYWRIGHT_TRACE=1` und `PLAYWRIGHT_ARTIFACTS=1`
- Test-Runner: Microsoft.Testing.Platform mit xUnit (Ausgabe deutsch lokalisiert)

## Ergebnisse im Ausgangszustand (Baseline)

| Suite | Ergebnis | Exit-Code | Nachweis |
|---|---|---:|---|
| `dotnet restore FinanceManager.sln` | erfolgreich | 0 | `test-results/restore.*` |
| `dotnet build FinanceManager.sln --no-restore -c Debug` | erfolgreich; 59 bereits vorhandene xUnit-Analysewarnungen sowie NU1510-Hinweise (vorhandener Stand, kein iText-Bezug) | 0 | `test-results/build-solution.*` |
| Unit-Tests `FinanceManager.Tests` (Filter `--filter-not-trait "Category=OsInterface"`) | **3156/3156 bestanden, 0 fehlgeschlagen** | 0 | `test-results/test-results-regular-tests.trx` |
| Integrations-Tests `FinanceManager.Tests.Integration` | **203/203 bestanden, 0 fehlgeschlagen** (inklusive aller `ApiClientBackupsTests`) | 0 | `test-results/test-results-regular-integration.trx` |
| Node-Release-Skripttests (`node --test`) | **26/26 bestanden** | 0 | `test-results/test-node-release.log` |
| E2E-Tests `FinanceManager.Tests.E2E` (Playwright) | **272/273 bestanden, 1 fehlgeschlagen** — der einzige Fehler ist der unten dokumentierte, bereits vorhandene und nicht iText-bezogene `BudgetReportBackNavigationPlaywrightTests`-Fehler (Dauer 26 min) | 2 | `test-results/test-results-e2e-tests.trx` |

## Backup-/Import-relevante Testklassen

Die Änderung betrifft `SetupImportService` (Backup-Import) und die Paketkonfiguration; die folgenden Testklassen unter `FinanceManager.Tests/Infrastructure/` decken den betroffenen Funktionsumfang ab. Alle Tests dieser Klassen sind in der Baseline grün.

### `SetupImportServiceTests` (4 Tests)

- `ImportAsync_RestoresBudgetRulesForPurposeAndCategory` — Budgetregeln für Zweck und Kategorie werden beim Import wiederhergestellt.
- `ImportAsync_RestoresBudgetRulePattern` — Budgetregel-Muster überstehen den Import.
- `ImportAsync_SkipsPosting_WhenAllRemappedReferencesAreNull` — Postings ohne mappbare Referenzen werden verworfen.
- `ImportAsync_RemapsReportFavoriteFilterEntityIds` — Entity-IDs in Report-Favoriten-Filtern werden remapped.

### `BackupRestoreCoverageTests` (15 Tests)

- `ImportAsync_RestoresStatementImportsAndEntries_WithRemappedIds` — Statement-Imports/-Entries mit ID-Remapping.
- `ImportAsync_RestoresNotifications_WithOwnerUserId` — Notifications erhalten die Besitzer-ID.
- `ImportAsync_RestoresAccountShares_RemapsOwnAccount` — Account-Shares mit Remapping.
- `ImportAsync_RestoresAccountLinkedIbans_SkipsUnmapped` — nicht mappbare IBAN-Verknüpfungen werden übersprungen.
- `ImportAsync_RestoresPortfolioKpiConfiguration_AsUpsert` — Portfolio-KPI-Konfiguration als Upsert.
- `RoundTrip_PreservesNewSections` — neue Backup-Sektionen überstehen den Roundtrip.
- `BudgetRule_PurposePattern_SurvivesBackupRestore` — Budgetregel-Purpose-Pattern-Roundtrip.
- `Security_ErrorAndNotifiedFields_SurviveBackupRestore` — Security-Fehler-/Notified-Felder-Roundtrip.
- `ClearUserDataAsync_RemovesCategoryBoundBudgetRules` — Leeren der Benutzerdaten entfernt kategoriegebundene Budgetregeln.
- `ReportFavorite_TextFilters_SurviveBackupRestore` — Textfilter in Report-Favoriten.
- `ImportAsync_OldBackupWithoutTextFilterFields_StillWorks` — alte Backups ohne Textfilterfelder bleiben importierbar.
- `ImportAsync_OldBackupWithoutNewSections_StillWorks` — alte Backups ohne neue Sektionen bleiben importierbar.
- `ImportAsync_RestoresAccountPostingRules_SkipsUnmappedAndDuplicates` — Posting-Rules: unmapped/Duplikate werden verworfen.
- `ImportAsync_OldBackupWithoutPostingTypeFields_StillWorks` — alte Backups ohne PostingType-Felder.
- `BackupRestore_PostingTypesAndAccountPostingRules_RoundTrip` — Roundtrip PostingTypes/AccountPostingRules.

### `BackupServiceTests` (13 Tests)

- `CreateAsync_CreatesZipAndPersistRecord` — Backup-Erzeugung erzeugt Zip und Datensatz.
- `UploadAsync_NonZip_IsRejected` — Nicht-Zip-Uploads werden abgelehnt.
- `UploadAsync_ValidZip_Persists` — gültige Zip-Uploads werden persistiert.
- `UploadAsync_SameFileNameTwoUsers_BothSucceed` — gleiche Dateinamen bei zwei Benutzern kollidieren nicht.
- `OpenDownloadAsync_StoragePathTraversal_IsRejected` — Pfad-Traversal wird abgelehnt.
- `UploadAsync_UnexpectedEntryName_IsRejected` — unerwarteter Zip-Eintragsname wird abgelehnt.
- `UploadAsync_MultipleEntries_IsRejected` — Zip mit mehreren Einträgen wird abgelehnt.
- `UploadAsync_UnsupportedVersion_IsRejected` — nicht unterstützte Backup-Version wird abgelehnt.
- `UploadAsync_UncompressedLimit_IsRejected` — Überschreitung des Entpack-Limits wird abgelehnt.
- `ListAsync_ReturnsPersistedBackups` — Auflistung persistierter Backups.
- `DeleteAsync_RemovesFileAndRecord` — Löschen entfernt Datei und Datensatz.
- `OpenDownloadAsync_ReturnsStream_WhenFileExists` — Download liefert Stream.
- `CreateAsync_IncludesBudgetRulesForCategoryAndPurpose` — Backup enthält Budgetregeln.

### Weitere Backup-/Schema-Testklassen

- `BackupServiceFullExportTests` — `CreateAsync_FullBackup_IncludesAllSeededData` (1 Test).
- `CurrencyExchangeRateBackupRestoreTests` — 3 Tests (Sektion vorhanden, Dedup-Import, alte Backups ohne Sektion).
- `ReportSuppressedExpectationBackupRestoreTests` — 3 Tests analog.
- `SavingsPlanLinkBackupRestoreTests` — 3 Tests analog (Links und Report-Marker).
- `SchemaPatcherBackupMigrationTests` — 2 Tests (Migration alter Backup-Dateien, Kollisionsumbenennung).
- `AppDbContextMassImportDialogPolicyTests` — 2 Tests (Modellkonfiguration, Persistenz).

### Integrations-Tests `ApiClientBackupsTests` (FinanceManager.Tests.Integration)

- `List_InitiallyEmpty_Create_AddsEntry` — Create/List-Roundtrip über die Backup-API.
- `Upload_AllowsValidZip_AndRejectsNdjson` — Zip-Pflicht des Upload-Endpunkts.
- `Upload_InvalidZip_ReturnsBadRequest` — defektes Zip liefert `Err_Backup_InvalidZip`.
- `Download_ReturnsStream_AndDelete_Removes` — Download/Delete-Verhalten.
- `StartApply_Status_Cancel_Flow` — Bestätigungszwang (`Err_Backup_ConfirmationRequired`), Status-Polling und Abbruch des Restore-Ablaufs.

## iText-Bezug der Tests

Kein Test referenziert iText-Typen fachlich. Die direkte `PackageReference` auf `itext.bouncy-castle-adapter` in `FinanceManager.Tests/FinanceManager.Tests.csproj:14` ist eine reine Paketreferenz ohne zugehörige Verwendung im Testcode (Volltextsuche, siehe `itext-references.md`).

## Bekannte, bereits vorhandene Abweichungen (nicht iText-bedingt)

- 59 xUnit-Analysewarnungen und NU1510-Hinweise beim Build — vorhandener Stand, unverändert.
- E2E: siehe folgenden Abschnitt.

## E2E-Baseline (Playwright)

Der vollständige E2E-Lauf (Kommando in `test-e2e.command.txt`, Exit-Code 2 in `test-e2e.exitcode.txt`, trx in `test-results-e2e-tests.trx`) endete mit **273 ausgeführten Tests: 272 erfolgreich, 1 fehlgeschlagen, 0 übersprungen** (Dauer 26 m 28 s). Der einzige Fehler ist bereits vor der Änderung vorhanden und fachlich nicht iText-bezogen:

- `BudgetReportBackNavigationPlaywrightTests.BudgetReport_ViaBudgetList_ShowsBackAndReturnsToList` — erwartet genau ein `#Back`-Element in der ersten Ribbon-Gruppe, gefunden wurde 0 (`FinanceManager.Tests.E2E/Tests/Budget/BudgetReportBackNavigationPlaywrightTests.cs:46`). Das ist ein UI-/Ribbon-Thema aus dem Redesign, kein Bezug zu iText oder Backup/Import.

Dieser Fehler ist als bekannter Ausgangszustand zu werten: Bei der Erfolgsprüfung nach der Umsetzung gilt ein E2E-Lauf mit höchstens diesem einen, identischen Fehler als unverändert.
