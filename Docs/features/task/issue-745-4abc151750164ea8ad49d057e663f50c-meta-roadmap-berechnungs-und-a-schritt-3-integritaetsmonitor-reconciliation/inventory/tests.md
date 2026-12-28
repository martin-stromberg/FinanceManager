# Tests — Bestandsaufnahme

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-28, ~20:00–21:55 UTC
- Branch und Commit-ID: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-3-integritaetsmonitor-reconciliation` @ `17b47cfdad`
- Uncommittete Änderungen im getesteten Stand: nur ungetracktes Feature-Verzeichnis `Docs/features/task/issue-745-...-integritaetsmonitor-reconciliation/` (diese Bestandsaufnahme selbst); kein geänderter Produktiv- oder Testcode
- Testumgebung und Runtime-/SDK-Versionen: Windows, Git Bash/MSYS; .NET SDK 11.0.101 (Target `net11.0`); Node.js v24.15.0 (package.json `engines` verlangt `>=26.13` — `npm run` führt die Skripte dennoch aus und die Suite lief erfolgreich; nur `npm ci` würde die Engine prüfen)
- Ermittelte Testsuiten und Quellen der Testbefehle: `.github/workflows/pr-staging-ci.yml` und `.github/workflows/staging-ci.yml` — (a) `dotnet build FinanceManager.sln -c Debug` (CI zusätzlich mit `TreatWarningsAsErrors` + `WarningsNotAsErrors`-Liste), (b) `dotnet test FinanceManager.Tests` mit `--filter-not-trait "Category=OsInterface"`, (c) `dotnet test FinanceManager.Tests.Integration`, (d) `dotnet test FinanceManager.Tests.E2E` (CI: `continue-on-error: true`, best-effort), (e) `npm run test:release-version`

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Build | `dotnet build FinanceManager.sln -c Debug` | Repo-Root | 0 (0 Fehler, 156 Warnungen — erwartete xUnit/BL-Analyzer-Warnungen, in CI via `WarningsNotAsErrors` abgedeckt) | — | — | — | [build.txt](test-results/build.txt) |
| Unit-Tests | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory FinanceManager.Tests/TestResults -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx` | Repo-Root | 0 | 3990 | 0 | 0 | [unit-tests.txt](test-results/unit-tests.txt), [unit.trx](test-results/unit.trx) |
| Integrationstests | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory FinanceManager.Tests.Integration/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx` | Repo-Root | 0 | 268 | 0 | 0 | [integration-tests.txt](test-results/integration-tests.txt), [integration.trx](test-results/integration.trx) |
| Node-Skripttests | `npm run test:release-version` | Repo-Root | 0 | 54 | 0 | 0 | [npm-tests.txt](test-results/npm-tests.txt) |
| E2E-Tests | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory FinanceManager.Tests.E2E/TestResults -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx` | Repo-Root | 0 | 341 | 0 | 0 | [e2e-tests.txt](test-results/e2e-tests.txt), [e2e.trx](test-results/e2e.trx) |

Hinweis: Coverage-Flags der CI (`--coverage --coverage-output-format cobertura`) wurden weggelassen; sie ändern nichts am Testergebnis. `OsInterface`-Trait existiert in diesem Repo nicht als eigene Kategorie — der CI-Filter wurde trotzdem identisch angewendet.

### Nachgewiesene bestehende Testfehler

Keine — alle ausgeführten Suiten sind im Ausgangslauf vollständig erfolgreich.

### Testlücken und Ausführungsprobleme

- Keine. Alle in den CI-Workflows definierten Suiten (Build, Unit-Tests, Integrationstests, E2E, Node-Skripttests) wurden real ausgeführt und sind vollständig erfolgreich. Die E2E-Suite (341 Tests, ~36 min, Playwright mit lokalem `msedge`-Channel gegen einen echten Kestrel-Prozess) ist in CI lediglich `continue-on-error`/best-effort — hier lief sie dennoch vollständig grün.
- `OsInterface`-Trait: in diesem Repo keine Tests mit `Category=OsInterface` vorhanden; der CI-Filter wurde identisch angewendet und schloss damit effektiv nichts aus.
- Coverage-Auswertung (`--coverage`) wurde nicht mitgeführt — sie ist für den Test-Ausgangszustand nicht erforderlich.

## Testklassen (relevant für die Anforderung)

### `PostingReversalServiceTests_BalanceConsistency`

- `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_BalanceConsistency.cs` — prüft, dass Stornos `Account.CurrentBalance` und Aggregat-Ebenen konsistent halten (invertierte Storno-Vorzeichen)

### `PostingReversalServiceTests` (+ `_Concurrency`, `_RollbackReset`, `_OwnerConsistency`, `_DraftNaming`, `_ErrorClassification`, `_OwnerlessPostings`)

- `FinanceManager.Tests/Infrastructure/Postings/` — Storno-Gruppenlogik, atomarer Claim, Rollback-Verhalten, Owner-Filter

### `PostingAggregateServiceTests_Delta` / `PostingAggregatesTests` / `PostingAggregateServiceSecuritySubTypeTests` / `PostingAggregateServiceSubtypeSplitTests` / `PostingAggregateService_SubtypeAggregationTests`

- `FinanceManager.Tests/Aggregates/` — Delta-Fortschreibung (negative Deltas, Zero-No-op), Upsert-Semantik, SubType-Split

### `AccountBalanceDeltaApplierTests`

- `FinanceManager.Tests/Infrastructure/Accounts/AccountBalanceDeltaApplierTests.cs` — Netting je Konto, genau ein `AdjustBalance`, Netto-Null-Skip, fail-closed bei fehlendem Konto

### `StatementDraftBookingTests*` (5 Klassen)

- `FinanceManager.Tests/Statements/` — Buchungspfad inkl. `_AuditAtomicity`, `_PreliminaryConsistency`, `_NonBookableEntries`, `_SplitNonBookableEntries`

### `MonthlyReminderSchedulerTests`

- `FinanceManager.Tests/Notifications/MonthlyReminderSchedulerTests.cs` — Idempotenz der einmaligen Tages-Notification (Type+Owner+ScheduledDateUtc) — Muster für Einmal-Kennzeichen-Tests

### `SchemaPatcherSourceGuardTests`

- `FinanceManager.Tests/Infrastructure/SchemaPatcherSourceGuardTests.cs` — Guard: `SchemaPatcher` darf kein Schema-SQL enthalten (ALTER/CREATE/DROP) — neue Post-Migration-Patches müssen diesen Vertrag einhalten

### `SchemaPatcherBackupMigrationTests`

- `FinanceManager.Tests/Infrastructure/SchemaPatcherBackupMigrationTests.cs` — `MigrateBackupStorageAsync`-Migration

### `BackupRestoreCoverageTests` / `BackupServiceTests` / `BackupServiceFullExportTests` / `PostingReferenceBackupRestoreTests` / `ReportFavoriteBackupTests` / `CurrencyExchangeRateBackupRestoreTests` / `ReportSuppressedExpectationBackupRestoreTests` / `SavingsPlanLinkBackupRestoreTests`

- `FinanceManager.Tests/Infrastructure/` — Backup-Vollständigkeit; neue Entitäten müssen hier analog abgedeckt werden

### `EnumCoverageTests`

- `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` — assertiert vollständige Memberliste aller Enums; neue Enum-Mitglieder (z. B. `BackgroundTaskType`, Laufstatus) schlagen sonst fehl

### `BackgroundTaskStatusPanelTests` / `BackgroundTasksControllerTests` / `PostingTypeReevaluationTaskExecutorTests`

- `FinanceManager.Tests/Components/`, `FinanceManager.Tests/Controllers/`, `FinanceManager.Tests/Web/` — Task-Status-UI und Executor-Muster (nächstes Vorbild für einen Reconciliations-Executor-Test)

### `PostingCheckConstraintTests` / `PostingTypeMigrationBackfillTests`

- `FinanceManager.Tests/Infrastructure/` — EF-Check-Constraints auf Postings; Post-Migration-Backfill-Muster

### Integrationstests (relevant)

- `ApiClientNotificationsTests.cs`, `ApiClientBackupsTests.cs`, `ApiClientPostingsReversalTests.cs`, `ApiClientAccountAggregateSplitTests.cs`, `McpPostingReverseEndToEndTests.cs` — `FinanceManager.Tests.Integration/` (SQLite via `TestWebApplicationFactory`, selbstständig lauffähig)

## Hilfsmethoden

### `TestEntityHelper`

- `FinanceManager.Tests/TestHelpers/TestEntityHelper.cs` — Erzeugt Domain-Entities (Kontakte, Konten, Postings) für SQLite-Testkontexte

### `SimulatedSqliteBusyCommitInterceptor`

- `FinanceManager.Tests/TestHelpers/SimulatedSqliteBusyCommitInterceptor.cs` — Simuliert `SQLITE_BUSY` beim Commit (Lock-Contention-/Rollback-Tests)

### `SqliteWriteLock`

- `FinanceManager.Tests/TestHelpers/SqliteWriteLock.cs` — Hält echte SQLite-Schreiblocks für Concurrency-Tests

### `PostingRecordScopeGuardTestHelper` / `SecurityReversalTestData` / `StubAccountService`

- `FinanceManager.Tests/Mcp/` bzw. `TestHelpers/` — Scope-Guard- und Storno-Testdaten

### `TestWebApplicationFactory` (Integration)

- `FinanceManager.Tests.Integration/Infrastructure/TestWebApplicationFactory.cs` — SQLite-In-Memory-`AppDbContext`, führt Migrationen aus; Basis für Integrations-/API-Tests
