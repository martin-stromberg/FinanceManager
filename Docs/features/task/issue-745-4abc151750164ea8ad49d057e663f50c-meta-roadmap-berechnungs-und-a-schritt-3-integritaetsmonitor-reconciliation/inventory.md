# Bestandsaufnahme: Integritätsmonitor und nicht blockierender Reconciliationslauf

Analyse des FinanceManager-Codestands nach Schritt 2 (transaktional konsistenter Buchungskern) bezogen auf die Anforderung eines periodischen Integritätsmonitors über die drei Ebenen `Posting`-Rohsummen / `PostingAggregate` / `Account.CurrentBalance` sowie eines einmaligen, nicht blockierenden Reconciliationslaufs beim Deployment.

## Zusammenfassung

**Vorhanden und wiederverwendbar (keine Parallelstrukturen nötig):**

- **Kanonische Sollwert-Logik:** `PostingAggregateService.RebuildForUserAsync` berechnet `CurrentBalance` bereits als `SUM(Posting.Amount)` über `Kind == Bank` je `AccountId` — inkl. invertierter Storno-Vorzeichen (Stornos speichern `Amount = -original.Amount`; keine Paar-Eliminierung). Das ist exakt die vom Requirement geforderte Rohsummen-Definition samt Owner-Scoping.
- **Benachrichtigung:** `INotificationWriter` (`CreateForUserAsync`/`CreateForAdminsAsync`/`CreateGlobalAsync`) mit `NotificationType.SystemAlert` — drei bestehende Erzeuger als Präzedenz (`McpAnomalyTracker`, `SecurityPriceUpdateService`, `IpBlockService`). Fehler werden intern geloggt statt geworfen (fail-safe, passt zu „Monitor darf Betrieb nicht beeinträchtigen").
- **Hintergrund-Infrastruktur in zwei Varianten:** (a) `IBackgroundTaskManager`-Queue + `IBackgroundTaskExecutor` + `BackgroundTaskRunner` (8 Executors, Vorbild `RebuildAggregatesTaskExecutor`, In-Memory → nicht persistent), (b) selbststeuernde `BackgroundService`s (`MonthlyReminderScheduler` stündlich mit Scoped-Job + Notification-Idempotenz über `ScheduledDateUtc`, `SecurityPriceWorker` stündlich).
- **Start-Anker ohne Blockierung:** `SchemaPatcher.RunPostMigrationPatches` (aus `Program.Main` → `ApplyMigrationsAndSeed`) enthält das vom Requirement referenzierte Enqueue-Muster (Valuta-Aggregate fehlen → `Enqueue(RebuildAggregates, allowDuplicate: false)` je User). `SchemaPatcherSourceGuardTests` verankern, dass dort kein Schema-SQL erlaubt ist.
- **Transaktions-/Lock-Präzedenz:** `StatementDraftService.BookAsync` (UnitOfWorkSnapshot, durable `StatementDraftBookingGuard`-Lock-Entität, SQLite-BUSY-Rollback), `AccountBalanceDeltaApplier` (Netting, genau ein `AdjustBalance`, fail-closed), `PostingReversalService` (atomarer Claim via `ExecuteUpdateAsync`).
- **Backup/Restore-Vertrag:** `*BackupDto`-Records, `BackupService.BuildBackupDataAsync` + `SetupImportService` mit `TryGetProperty`-Guard, `AppDbContext.ClearUserDataAsync` (28 Schritte — neue Owner-Entitäten einhängen), Guard- und Coverage-Tests.
- **Testinfrastruktur:** SQLite-In-Memory-DbContext in Unit-Tests, `TestWebApplicationFactory` für Integrationstests, `SimulatedSqliteBusyCommitInterceptor`/`SqliteWriteLock`/`TestEntityHelper`, `EnumCoverageTests`-Guard.

**Noch nicht vorhanden / neu zu schaffen:**

- Kein Integritätsmonitor, kein Reconciliationslauf, keine Protokoll-Entität — keine `Integrity*`/`Reconcil*`-Artefakte im Code.
- Persistente Einmal-Kennzeichnung für den Deployment-Lauf (In-Memory-Queue allein reicht nicht; Muster: `MonthlyReminderJob`-Idempotenz oder Guard-Entität).
- UI für das Protokoll: `HomeNotifications.razor` ist die einzige Notification-Renderstelle (nur `Target.HomePage`) und kennt nur `setup:`/`security:`-`TriggerEventKey`-Präfixe — ein Protokoll-Verweis braucht neues Präfix oder bleibt Text. `Dashboard`/`Modal`/`Toast` ohne Renderer.
- Neue Enum-Mitglieder (z. B. `BackgroundTaskType`) → `EnumCoverageTests`-Pflicht.

**Wichtige Detailfalle:** Jedes Bank-Posting erzeugt 8 `PostingAggregate`-Zeilen (4 Perioden × 2 DateKinds) — Aggregat-Vergleiche müssen je `Period`+`DateKind` erfolgen, sonst Achtfach-Summe. `Amount == 0`-Zeilen werden nicht geschrieben.

**Test-Ausgangszustand:** Alle projektüblichen Suiten grün — Build (0 Fehler), Unit-Tests 3990/0/0, Integrationstests 268/0/0, E2E 341/0/0, Node-Skripttests 54/0. Keine bekannten Testfehler; Nachweis in [tests.md](inventory/tests.md).

## Details

- [Datenmodell](inventory/models.md)
- [Logik](inventory/logic.md)
- [Enums](inventory/enums.md)
- [Interfaces](inventory/interfaces.md)
- [Tests](inventory/tests.md)

Die Anforderung ändert keine projektweite Konvention — `querschnitt.md` entfällt.
