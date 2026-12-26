# Bestandsaufnahme: Interfaces / Verträge

## `IPostingReversalService`
Datei: `FinanceManager.Application/Postings/IPostingReversalService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ReversePostingAsync` | `postingId, userId, ct` | `Task<ReversalResultDto>` | Einzelstorno einer ganzen Buchungsgruppe (all-or-nothing) |
| `CanReverseAsync` | `postingId, userId, ct` | `Task<ReversalValidationDto>` | Validierung mit `ErrorKinds` (maschinenlesbar) |
| `GetPostingGroupAsync` | `postingId, ct` | Gruppenpostings | Auflösung der Buchungsgruppe (u. a. für `fm_posting_reversal_check`) |

Fehlerbilder: `PostingAlreadyReversedException`, `PostingReversalTargetNotVerifiableException` (Existenz/Berechtigung bewusst nicht unterscheidbar).

## `IPostingAggregateService`
Datei: `FinanceManager.Application/Aggregates/IPostingAggregateService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `UpsertForPostingAsync` | `posting, ct` | `Task` | Additive Fortschreibung aller Periodenaggregate je Buchung |
| `RebuildForUserAsync` | `userId, progressCallback, ct` | `Task` | Vollständiger Neuaufbau der Aggregate **und** der Kontosalden eines Benutzers |

## `IEffectiveSecurityTransactionService` (#740)
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/IEffectiveSecurityTransactionService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `LoadAsync` | `ownerUserId, securityId (nullable), ct` | `Task<IReadOnlyDictionary<Guid, EffectiveSecurityTransactions>>` | Gemeinsamer Lade-/Filterweg wirksamer Wertpapiertransaktionen nach Storno-Auflösung |

Verbraucher im Bestand: `ReturnAnalysisService`, `PortfolioAnalysisReportService`. Nicht-Verbraucher (eigener, storno-blinder Pfad): `SecurityService` (`OpenQuantity`), `fm_securities_analysis` (über `SecurityService`).

## `IFxRateService` / `IFxRateProvider`
Dateien: `FinanceManager.Application/Securities/IFxRateService.cs`, Provider-Vertrag `IFxRateProvider` (Implementierung `FinanceManager.Web/Services/FrankfurterFxRateProvider.cs`)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `IFxRateService.GetRateAsync` | `currencyCode, date, ct` | `Task<FxRate?>` | Kurs zum Stichtag (gespeichert ≤ Datum, sonst Provider, sonst frühester Ersatz) |
| `IFxRateProvider.GetRateAsync` / `GetLatestRateAsync` | `currencyCode, date?, ct` | `Task<FxRate?>` | Externer Abruf |

`FxRate` = Record `(DateTime Date, decimal RatePerEur, string Source)` — ohne Staleness-/Ersatzkurs-Kennzeichnung.

## `ISecurityService`
Datei: `FinanceManager.Application/Securities/ISecurityService.cs`

Zentrale Methoden: `ListAsync(ownerUserId, onlyActive, ct)` (mit gruppiert vor berechnetem `OpenQuantity`), `GetAsync`, `CreateAsync`, `UpdateAsync`, `ArchiveAsync` (wirft bei `openQuantity > 0`), `UnarchiveAsync`, `DeleteAsync`, `CountAsync`, `SetSymbolAttachmentAsync`. `OpenQuantity` ist kein eigener Vertragsbestandteil, sondern Feld des `SecurityDto`.

## `IReturnAnalysisService` (Auszug)
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisService.cs`

`GetReturnSummaryAsync`, `GetSparklineDataAsync`, `GetDetailedMetricsAsync`, `GetPeriodicReturnsAsync`, `GetCashflowTimelineAsync`, `GetPerformanceChartDataAsync`, `GetBenchmarkComparisonAsync`, `GetKpiBreakdownsAsync`, `GetUserSettingsAsync`/`UpdateUserSettingsAsync`, `InvalidateCacheAsync(securityId, ownerUserId)`, `InvalidateAllUserCachesAsync(ownerUserId)`.

## `IPortfolioAnalysisReportService` / `IPortfolioAnalysisReportCacheService`
Dateien: `FinanceManager.Application/Portfolio/`

| Methode | Zweck |
|---------|-------|
| `IPortfolioAnalysisReportService.GetPortfolioAnalysisReportAsync(ownerUserId, ct)` | Berechnung des Berichts (ohne Cache) |
| `IPortfolioAnalysisReportCacheService.GetPortfolioReportAsync(ownerUserId, ct)` | Cache-first-Zugriff (Schemaversion „8") |
| `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync(ownerUserId, ct)` | Löschung des Cache-Eintrags |

## `IStatementDraftService` (Auszug, relevante Vertragsfläche)
Datei: `FinanceManager.Application/Statements/IStatementDraftService.cs`

| Methode | Zweck |
|---------|-------|
| `GetDraftAsync`/`GetDraftHeaderAsync`/`GetDraftEntriesAsync`/`GetDraftEntryAsync` | Lesen |
| `UpdateEntryCoreAsync` (Z. 236) | Patch der Kernfelder bookingDate/valutaDate/amount/subject/recipientName/currencyCode/bookingDescription |
| `SaveEntryAllAsync` (Z. 305) | Patch der Zuordnungs-/Klassifikationsfelder über `StatementDraftSaveEntryAllRequest` |
| `SetEntryContactAsync`/`SetEntryCostNeutralAsync`/`AssignSavingsPlanAsync`/`SetEntrySecurityAsync`/`SetEntrySplitDraftAsync`/`SetEntryArchiveSavingsPlanOnBookingAsync` | Einzelfeld-Setter (REST-Detailpfade) |
| `ApplyBatchEntryUpdatesAsync` | Batch-Update über `BatchUpdateRequestDto` |
| `ClassifyAsync` | (Re-)Klassifizierung der Pipeline |
| `BookAsync`/`ValidateAsync` | Buchung mit `forceWarnings`, Vorab-Validierung |
| `CommitAsync`/`CancelAsync` | Abschluss/Verwerfen des Entwurfs |
| `AddEntryAsync`/`DeleteEntryAsync`/`ResetDuplicateEntryAsync` | Strukturmutationen |
| `CreatePreliminaryDraftAsync`/`CreateEmptyDraftAsync` | Entwurfsanlage |

## MCP-Vertragsstruktur
Dateien: `FinanceManager.Application/Mcp/IMcpToolHandler.cs`, `FinanceManager.Web/Mcp/` (Dispatcher, Guards, Filter)

| Vertrag | Bedeutung |
|---------|-----------|
| `IMcpToolHandler.InvokeAsync(JsonElement arguments, McpToolCallContext context, CancellationToken ct)` | Einzige Handler-Schnittstelle; Rückgabe `Task<object>` wird JSON-serialisiert |
| `McpToolDescriptorBase` | Name, Beschreibung, JSON-Eingabeschema, `McpToolSecurityClass` (`Lesend`, `Schreibvorbereitend`, …), `RequiredScopes` |
| `IMcpScopeEvaluator` / `McpRecordScopeFilter` | Scope-Auswertung bzw. Record-Level-Filterung (dimensionsbasiert) |
| `IMcpAuditWriter` | Audit-Protokollierung schreibender Operationen inkl. Feldänderungen |
| `McpToolArguments` | Zentrale Argument-Parsing-Helfer (`OptionalGuid`, `Skip`, `Take` mit `MaxTake = 200`) |
| `McpPostingRecordScopeGuard` / `McpStatementDraftGuards` | Record-Scope-Prüfung bzw. Plausibilitätsregeln |

Erweiterungspunkt für #739/#742: ein neues Tool entsteht durch ein weiteres Descriptor/Handler-Paar im selben Muster; die Serialisierung folgt dem untrusted_data-Muster, die Berechtigung den Scope-/Recordfilter-Konventionen.

## REST-Verträge (relevante Endpunkte)
Dateien: `FinanceManager.Web/Controllers/`

| Endpunkt | Bedeutung |
|----------|-----------|
| `GET /api/accounts` / `GET /api/accounts/{id}` / `GET /api/accounts/statistics` | Kontosalden (`CurrentBalance`) und Statistik |
| `GET /api/securities` / `GET /api/securities/{id}` | Wertpapierliste/-detail inkl. `openQuantity` (aus `SecurityService`) |
| `GET /api/securities/{id}/aggregates` | Wertpapier-Aggregatzeitreihe |
| `GET /api/portfolio/analysis-report` | Depot-Analysebericht über den Cachepfad |
| `POST /api/portfolio/cache/reset` | Cache-Invalidierung |
| `POST /api/postings/{id}/reverse` / `GET /api/postings/{id}/validate-reversal` | Einzelstorno / Validierung |
| `GET /api/postings/account/{accountId}` u. a. | Buchungslisten je Kontext |
| `StatementDraftsController` / `StatementDraftEntriesController` | Entwurfsverwaltung inkl. `SaveEntryAll` |
