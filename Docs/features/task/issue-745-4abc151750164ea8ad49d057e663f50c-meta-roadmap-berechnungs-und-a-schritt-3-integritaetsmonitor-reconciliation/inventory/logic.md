# Logik — Bestandsaufnahme

## Transaktionale Fortschreibung (Stand nach Schritt 2)

### `PostingAggregateService`

Datei: `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `UpsertForPostingAsync` | public | Delegiert an `ApplyAmountDeltaAsync(posting, posting.Amount)` |
| `ApplyAmountDeltaAsync` | public | Schreibt Delta in alle 8 Aggregat-Zeilen (4 Perioden × Booking/Valuta); `ValutaDate == MinValue` wird auf `BookingDate` gesetzt; sucht Zeilen erst in `_db.PostingAggregates.Local`, dann per Query; legt fehlende Zeilen an; **kein SaveChanges** — UoW liegt beim Caller; negative Deltas erzeugen ggf. negative Zeilen |
| `RebuildForUserAsync` | public | (1) Owner-Scope über `Accounts`/`Contacts`/`SavingsPlans`/`Securities` des Users; (2) set-basiertes `ExecuteDeleteAsync` aller Aggregate im Scope; (3) Postings minimal laden; (4) In-Memory-Verdichtung je (Kind, Dims, Period, PeriodStart, DateKind), `Amount == 0` übersprungen; (5) Batch-Insert à 500 mit Progress-Callback; (6) **`CurrentBalance`-Neuberechnung**: `SUM(Amount)` über `Kind == Bank` je `AccountId`, Abgleich via `account.AdjustBalance(delta)` nur bei Abweichung |

Schritt 6 ist die direkte Vorlage für Sollwert-Ermittlung und `CurrentBalance`-Korrektur des Reconciliationslaufs.

### `StatementDraftService.BookAsync`

Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` (~Z. 2527)

Transaktionaler Buchungspfad mit:

- `UnitOfWorkSnapshot.Capture(_db)` (Z. 2531) vor der Operation
- `TryAcquireBookingGuardAsync` (Z. 2532): durable Lock-Entität `StatementDraftBookingGuard` mit `LockToken`, `AcquiredUtc`, `ExpiresUtc`; Claim per separatem DbContext und `ExecuteUpdateAsync`-Guarded-Update; abgelaufene Guards werden übernommen
- `RollbackBookingTransactionAsync` (Z. 2635): Rollback + Snapshot-Restore bei Fehlern, u. a. SQLite-Lock-Contention (`SQLITE_BUSY`)
- `ReleaseBookingGuardSafelyAsync` (Z. 2795): Lock-Freigabe mit `CancellationToken.None`
- `account.AdjustBalance(amount)` an Z. 2954 und Z. 3295 — die einzigen Saldo-Schreibstellen des Buchungspfads; darüber hinaus `AccountBalanceDeltaApplier` im Stornopfad

### `AccountBalanceDeltaApplier`

Datei: `FinanceManager.Infrastructure/Accounts/AccountBalanceDeltaApplier.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ApplyAsync` | public static (internal class) | Netzt `AccountBalanceDelta`-Liste je `AccountId`, lädt alle Konten mit Netto-Delta ≠ 0 tracked, wirft `InvalidOperationException` bei fehlendem Konto **vor** jeder Änderung (fail-closed), ruft genau ein `AdjustBalance` je Konto auf; speichert nicht selbst |

### `PostingReversalService`

Datei: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ReversePostingAsync` | public | All-or-nothing-Gruppenstorno; Original-Claim atomisch je Posting in deterministischer Id-Reihenfolge; Deltas via `AccountBalanceDeltaApplier` |
| `CanReverseAsync` | public | Validierung (u. a. `AlreadyReversed`) |
| `ClaimOriginalPostingForReversalAsync` (intern) | private | `ExecuteUpdateAsync` auf `ReversedByPostingId == null` — atomic guarded update; `claimedRows != 1` → `PostingAlreadyReversedException` (Z. 414–422) |
| Storno-Erzeugung (intern) | private | `amount: -original.Amount`, gleiche Datumswerte/Referenzen, `SetReversalFor`/`SetReversedBy` (Z. 447) |

## Benachrichtigungen

### `NotificationWriter`

Datei: `FinanceManager.Infrastructure/Notifications/NotificationWriter.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `CreateForUserAsync` | public | Legt `Notification` mit `OwnerUserId` an; try/catch — Fehler werden geloggt, nicht geworfen |
| `CreateForAdminsAsync` | public | Ermittelt Admin-User, legt je Admin eine Notification an; gleiche Fehlerbehandlung |
| `CreateGlobalAsync` | public | `OwnerUserId = null`; kein `TriggerEventKey`-Parameter |

### `NotificationService`

Datei: `FinanceManager.Infrastructure/Notifications/NotificationService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ListActiveAsync` | public | `OwnerUserId == user || OwnerUserId == null`, `IsEnabled`, `!IsDismissed`, `ScheduledDateUtc <= asOfUtc` |
| `DismissAsync` | public | Dismiss für eigene und globale Notifications |

### Bestehende `SystemAlert`-Erzeuger (Präzedenz)

- `FinanceManager.Web/Mcp/McpAnomalyTracker.cs` — MCP-Anomalien
- `FinanceManager.Infrastructure/Securities/SecurityPriceUpdateService.cs` — Kursupdate-Fehler (`TriggerEventKey` `security:error:<id>`)
- `FinanceManager.Infrastructure/Security/IpBlockService.cs` — IP-Block-Meldungen

## Notification-UI und -API

### `HomeNotifications.razor`

Datei: `FinanceManager.Web/Components/Shared/HomeNotifications.razor`

Einzige Renderstelle für Notifications; filtert `Target == HomePage`. `NavigateToEventAsync` (Z. 86) interpretiert `TriggerEventKey`:

- `setup:<section>[?q=...]` → `Nav.NavigateTo($"setup{query}")`
- `security:golden-cross:<guid>` → `card/securities/{id}?back=...`
- `security:error:<guid>` → `card/securities/{id}?back=...`
- unbekannte Schlüssel: No-op (Button erscheint trotzdem, wenn `TriggerEventKey` gesetzt)

Ein Reconciliations-`TriggerEventKey` benötigt also entweder ein neues Präfix in dieser Komponente oder nur informativen Text. Dashboard/Modal/Toast-Targets haben keinen Renderer.

### `NotificationsController`

Datei: `FinanceManager.Web/Controllers/NotificationsController.cs`

| Route | Zweck |
|-------|-------|
| `[HttpGet]` (Z. 58) | Liste aktiver Notifications |
| `[HttpPost("{id:guid}/dismiss")]` (Z. 87) | Dismiss |

### `FmAdminNotificationsTool`

Datei: `FinanceManager.Web/Mcp/Tools/FmAdminNotificationsTool.cs`

MCP-Tool mit `operation list|dismiss`; `dismiss` erfordert Admin-Right (`McpRightKind.Modify`) und schreibt einen gestaged `McpAuditFieldChange`-Eintrag. Kein `create`-Operation — Notification-Erzeugung nur intern über `INotificationWriter`.

### `SetupNotificationsViewModel` / `SetupNotificationsTab.razor`

Betrifft ausschließlich Benutzer-Einstellungen (Erinnerungszeit, Feiertagsregion) — keine Notification-Erzeugung/-Anzeige.

## Hintergrundinfrastruktur

### `BackgroundTaskManager` / `BackgroundTaskRunner`

Dateien: `FinanceManager.Application/BackgroundTaskManager.cs`, `FinanceManager.Application/BackgroundTaskRunner.cs`

- In-Memory-Queue (`ConcurrentQueue`), `SemaphoreSlim(1,1)` → Single-Consumer; **nicht persistent** — verloren bei Neustart (Enqueue muss daher beim Start wiederholt werden, wenn kein Done-Kennzeichen existiert).
- Runner: Hosted Service, `Task.Delay(500)`-Poll, arbeitet Queue ab, findet Executor per `Type`, ruft `ExecuteAsync` mit `BackgroundTaskContext`.

### `RebuildAggregatesTaskExecutor`

Datei: `FinanceManager.Web/Services/RebuildAggregatesTaskExecutor.cs`

Muster-Executor: `IServiceScopeFactory`-Scope → `IPostingAggregateService.RebuildForUserAsync`; Fortschritt via `context.ReportProgress` + `taskMgr.UpdateTaskInfo`; lokalisierte Meldungen via `IStringLocalizer<Pages>`; `OperationCanceledException` → Canceled-Status, `Exception` → loggen + Fehlerstatus + rethrow.

Alle Executors liegen in `FinanceManager.Web/Services/`: `ClassificationTaskExecutor`, `BookingTaskExecutor`, `BackupRestoreTaskExecutor`, `SecurityPricesBackfillExecutor`, `RebuildAggregatesTaskExecutor`, `ReportCacheRefreshTaskExecutor`, `DemoDataTaskExecutor`, `PostingTypeReevaluationTaskExecutor`.

### `MonthlyReminderScheduler` / `MonthlyReminderJob`

Dateien: `FinanceManager.Web/Services/MonthlyReminderScheduler.cs`, `FinanceManager.Web/Services/MonthlyReminderJob.cs`

- Scheduler: `BackgroundService` mit `Task.Delay`-Loop (stündlich).
- Job: scoped; iteriert Benutzer, berechnet je Zeitzone/Sprache den fälligen Zeitpunkt; **Idempotenz** über `AnyAsync(n => n.Type == MonthlyReminder && n.OwnerUserId == u.Id && n.ScheduledDateUtc == scheduledDateUtc)` (Z. 120–123); schreibt `Notification` direkt via `db.Notifications.Add` (Z. 156); Benutzersprache via `CultureInfo.CurrentUICulture`.

Präzedenz für „scheduled Date als Einmal-/Idempotenzschlüssel" — übertragbar auf ein persistentes Reconciliations-Kennzeichen.

### `SecurityPriceWorker`

Datei: `FinanceManager.Web/Services/SecurityPriceWorker.cs`

`BackgroundService` mit `Task.Delay(TimeSpan.FromHours(1))` — zweites Vorbild für periodische Hintergrundläufe.

### `BackgroundTaskStatusPanel.razor`

Datei: `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor`

Bestehende UI-Komponente für Background-Task-Status (`BackgroundTaskInfo`/`BackgroundTaskStatus`-DTOs in `FinanceManager.Shared/Dtos/Admin/`).

## Startup / Migration / Update

### `Program.Main` → `ApplyMigrationsAndSeed`

Dateien: `FinanceManager.Web/Program.cs` (Z. 30), `FinanceManager.Web/Extensions/StartupTaskExtensions.cs` (Z. 64)

Führt EF-Migrationen aus, seeded Admin-Rolle, ruft dann `SchemaPatcher.RunPostMigrationPatches(scope.ServiceProvider, db, schemaLogger)` (Z. 117).

### `SchemaPatcher`

Datei: `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `RunPostMigrationPatches` | public static | Enthält **kein Schema-SQL**; ruft `MigrateBackupStorageAsync` und das Enqueue-Muster auf |
| `MigrateBackupStorageAsync` | private | Verschiebt flache Legacy-Backup-Dateien in User-Verzeichnisse |
| Enqueue-Block (Z. ~79–92) | inline | Prüft pro User, ob Valuta-Aggregate fehlen; dann `taskManager.Enqueue(BackgroundTaskType.RebuildAggregates, uid, null, allowDuplicate: false)` — **das vom Requirement referenzierte nicht-blockierende Start-Muster** |

Weitere Startup-Mechanismen: `FinanceManager.Infrastructure/Setup/LegacySqliteDatabaseRecovery.cs` (Legacy-DB-Recovery), Update-Mechanismus über `msTools.Updater` (`UpdateOrchestratorAdapter`, `IUpdateServiceCatalog` in `Web/Services/Updates/`).

## Backup/Restore-Vertrag

### `BackupService` / `SetupImportService`

Dateien: `FinanceManager.Infrastructure/Backups/BackupService.cs`, `FinanceManager.Infrastructure/Setup/SetupImportService.cs`

- `BuildBackupDataAsync` exportiert pro Sektion `*BackupDto`-Listen; `SetupImportService` importiert jede Sektion mit `TryGetProperty`-Guard (fehlende Sektion = leere Liste); `RequiredDataProperties` darf neue Sektionen nicht enthalten.
- `BackupRestoreTaskExecutor` führt Restore als Background-Task aus.

### `AppDbContext.ClearUserDataAsync`

Datei: `FinanceManager.Infrastructure/AppDbContext.cs` (Z. 1077, `total = 28`)

Set-basierte Löschung aller User-Daten in fester Reihenfolge (Notifications → AliasNames → AccountShares → Reports → HomeKpis → PostingAggregates je Dimension → Postings je Dimension → …). MCP-State wird bewusst **nicht** gelöscht (Kommentar Z. 1088–1092: operational/installation state, nicht User-Finance-Daten). Neue Owner-Entitäten müssen hier ergänzt werden (Anzahl `total` anpassen); eine Protokoll-Entität des Reconciliationslaufs ist User-Daten und gehört in diese Liste — ob ein systemweites Lauf-Kennzeichen analog MCP-State ausgenommen wird, ist im Plan zu entscheiden.
