# Interfaces — Bestandsaufnahme

## `IPostingAggregateService`

Datei: `FinanceManager.Application/Aggregates/IPostingAggregateService.cs`
Implementierung: `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `UpsertForPostingAsync` | `Posting posting`, `CancellationToken ct` | `Task` | Delegiert an `ApplyAmountDeltaAsync(posting, posting.Amount, ct)` — Aggregate für ein neues Posting |
| `ApplyAmountDeltaAsync` | `Posting posting`, `decimal amountDelta`, `CancellationToken ct` | `Task` | Delta auf alle Perioden (4) × DateKinds (2) anwenden; 0 = No-op; kein `SaveChanges` (UoW des Callers) |
| `RebuildForUserAsync` | `Guid userId`, `Action<int,int> progressCallback`, `CancellationToken ct` | `Task` | Vollständiger Aggregat-Neuaufbau je User + Neuberechnung aller `CurrentBalance` aus Bank-Posting-Rohsummen |

## `IBackgroundTaskManager`

Datei: `FinanceManager.Application/BackgroundTaskManager.cs`
Implementierung: `BackgroundTaskManager` (Singleton, In-Memory: `ConcurrentQueue` + `ConcurrentDictionary` + `SemaphoreSlim(1,1)` — also Single-Consumer, nicht persistent über Neustarts)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Enqueue` | `BackgroundTaskType type`, `Guid userId`, `object? payload`, `bool allowDuplicate = false` | `BackgroundTaskInfo` | Task einstellen; `allowDuplicate: false` unterdrückt Doppel-Enqueue |
| `GetAll` | — | `IReadOnlyList<BackgroundTaskInfo>` | Alle bekannten Tasks |
| `Get` | `Guid id` | `BackgroundTaskInfo?` | Einzelner Task |
| `TryCancel` | `Guid id` | `bool` | Abbruch anfordern |
| `TryRemoveQueued` | `Guid id` | `bool` | Queued-Task entfernen |
| `TryDequeueNext` | `out Guid id` | `bool` | Nächsten Task holen (Runner) |
| `UpdateTaskInfo` | `BackgroundTaskInfo info` | `void` | Fortschritt/Status schreiben |
| `Semaphore` | — | `SemaphoreSlim` | Single-Consumer-Koordination |

## `IBackgroundTaskExecutor`

Datei: `FinanceManager.Application/BackgroundTaskRunner.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Type` | — | `BackgroundTaskType` | Behandelter Task-Typ |
| `ExecuteAsync` | `BackgroundTaskContext context`, `CancellationToken ct` | `Task` | Ausführung; Executors erstellen eigenen DI-Scope (`IServiceScopeFactory`), Fortschritt über `context.ReportProgress` |

`BackgroundTaskContext`: `TaskId`, `UserId`, `Payload`, `ReportProgress` (`Action<int, int?, string?, int, int>`).

Registrierung: `BackgroundTaskExtensions.AddBackgroundTasks` — alle Executors als Singleton `IBackgroundTaskExecutor`; `BackgroundTaskRunner` als Hosted Service nur bei `BackgroundTasks:Enabled != false` (Default: aktiv).

## `INotificationWriter`

Datei: `FinanceManager.Application/Notifications/INotificationWriter.cs`
Implementierung: `FinanceManager.Infrastructure/Notifications/NotificationWriter.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CreateForUserAsync` | `ownerUserId`, `title`, `message`, `type`, `target`, `scheduledDateUtc`, `triggerEventKey`, `ct` | `Task` | Notification für einen Benutzer; Exceptions werden geloggt und **verschluckt** — Aufrufer darf nicht auf Exceptions steuern |
| `CreateForAdminsAsync` | `title`, `message`, `type`, `target`, `scheduledDateUtc`, `triggerEventKey`, `ct` | `Task` | Notification für alle Admin-Benutzer |
| `CreateGlobalAsync` | `title`, `message`, `type`, `target`, `scheduledDateUtc`, `ct` | `Task` | Globale Notification (`OwnerUserId = null`), ohne `triggerEventKey`-Parameter |

Fail-safe-Verhalten der Implementierung passt zur Anforderung „Fehler im Monitor dürfen den Betrieb nicht beeinträchtigen".

## `INotificationService`

Datei: `FinanceManager.Application/Notifications/INotificationService.cs`
Implementierung: `FinanceManager.Infrastructure/Notifications/NotificationService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ListActiveAsync` | `ownerUserId`, `asOfUtc`, `ct` | `Task<IReadOnlyList<NotificationDto>>` | Aktive, nicht-dismissed, fällige Notifications des Users **plus** globale (`OwnerUserId == null`) |
| `DismissAsync` | `id`, `ownerUserId`, `ct` | `Task<bool>` | Dismiss; auch globale durch User dismissbar |

## `IPostingReversalService`

Datei: `FinanceManager.Application/Postings/IPostingReversalService.cs`
Implementierung: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ReversePostingAsync` | `postingId`, `userId`, `ct` | `Task<ReversalResultDto>` | Storno der gesamten Posting-Gruppe (all-or-nothing); Storno-Postings mit `Amount = -original.Amount` |
| `CanReverseAsync` | `postingId`, `userId`, `ct` | `Task<ReversalValidationDto>` | Vorprüfung |
| `GetRelatedPostingsAsync` | `postingId`, `ct` | `Task<IReadOnlyList<Posting>>` | Gruppenmitglieder |
| `GetPostingGroupAsync` | `postingId`, `ct` | `Task<IReadOnlyList<Posting>>` | Gruppe laden (`GroupId == Empty` = Einzelgruppe) |
