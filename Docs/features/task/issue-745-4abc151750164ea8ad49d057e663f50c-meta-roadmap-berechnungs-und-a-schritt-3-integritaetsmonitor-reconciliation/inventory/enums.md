# Enums — Bestandsaufnahme

Alle für Monitor/Reconciliation relevanten Enum-Member. Neue Enum-Mitglieder müssen per AGENTS.md in `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` ergänzt werden (der Test assertiert die vollständige Memberliste).

## `PostingKind`

Datei: `FinanceManager.Shared/Dtos/Postings/PostingKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `Bank = 0` | Bankposting — Geldseite, trägt `AccountId`; einzige Ebene, die in `Account.CurrentBalance` einfließt |
| `Contact = 1` | Kontaktposting |
| `SavingsPlan = 2` | Sparplanposting |
| `Security = 3` | Wertpapierposting |

## `AggregatePeriod`

Datei: `FinanceManager.Domain/Postings/PostingAggregate.cs`

| Wert | Bedeutung |
|------|-----------|
| `Month = 0` | Monatsaggregation |
| `Quarter = 1` | Quartalsaggregation |
| `HalfYear = 2` | Halbjahresaggregation |
| `Year = 3` | Jahresaggregation |

## `AggregateDateKind`

Datei: `FinanceManager.Domain/Postings/PostingAggregate.cs`

| Wert | Bedeutung |
|------|-----------|
| `Booking = 0` | Aggregation über `Posting.BookingDate` |
| `Valuta = 1` | Aggregation über `Posting.ValutaDate` (Fallback `BookingDate` bei `DateTime.MinValue`) |

## `AccountType`

Datei: `FinanceManager.Shared/Dtos/Accounts/AccountType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Giro = 0` | Girokonto |
| `Savings = 1` | Sparkonto |
| `CreditCard = 2` | Kreditkartenabrechnung — Drafts nur indirekt über Split einer Giro-Statementzeile buchbar |

## `NotificationType`

Datei: `FinanceManager.Domain/Notifications/NotificationType.cs`

| Wert | Bedeutung |
|------|-----------|
| `MonthlyReminder = 0` | Monatserinnerung (Scheduler) |
| `EventDriven = 1` | Ereignisgesteuerte Meldung |
| `SystemAlert = 2` | Systemwarnung — von der Anforderung für Monitor-Warnungen und Reconciliations-Abschluss vorgesehen; bestehende Erzeuger: `McpAnomalyTracker`, `SecurityPriceUpdateService`, `IpBlockService` |

## `NotificationTarget`

Datei: `FinanceManager.Domain/Notifications/NotificationTarget.cs`

| Wert | Bedeutung |
|------|-----------|
| `HomePage = 0` | Startseite — einziger Wert mit Renderer (`HomeNotifications.razor` filtert `Target == HomePage`) |
| `Dashboard = 1` | Dashboard (kein Renderer vorhanden) |
| `Modal = 2` | Modaldialog (kein Renderer vorhanden) |
| `Toast = 3` | Toast (kein Renderer vorhanden) |

## `BackgroundTaskType`

Datei: `FinanceManager.Shared/Dtos/Admin/BackgroundTaskType.cs`

| Wert | Bedeutung |
|------|-----------|
| `ClassifyAllDrafts` | Alle offenen Drafts klassifizieren (`ClassificationTaskExecutor`) |
| `BookAllDrafts` | Alle offenen Drafts buchen (`BookingTaskExecutor`) |
| `BackupRestore` | Backup-Restore (`BackupRestoreTaskExecutor`) |
| `SecurityPricesBackfill` | Historische WP-Kurse (`SecurityPricesBackfillExecutor`) |
| `RebuildAggregates` | Aggregat-Rebuild je User (`RebuildAggregatesTaskExecutor`) |
| `RefreshBudgetReportCache` | Budget-Report-Cache (`ReportCacheRefreshTaskExecutor`) |
| `CreateDemoData` | Demo-Daten (`DemoDataTaskExecutor`) |
| `ReevaluatePostingTypes` | `BankPostingType` neu bewerten je Konto (`PostingTypeReevaluationTaskExecutor`) |

Ein neuer Task-Typ (z. B. `AccountReconciliation`) wäre hier zu ergänzen — `EnumCoverageTests` deckt diesen Enum ab.
