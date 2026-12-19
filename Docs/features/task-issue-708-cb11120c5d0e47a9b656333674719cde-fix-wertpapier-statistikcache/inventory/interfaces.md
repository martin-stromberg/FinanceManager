# Interfaces — Bestandsaufnahme

## `IReturnAnalysisService`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisService.cs`

Implementierung: `ReturnAnalysisService` (Infrastructure, scoped). Wird bereits in `SecuritiesController` injiziert (Zeile 82) — der Vertrag ist also etabliert und konsumiert.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetReturnSummaryAsync` | `securityId, ownerUserId, ct` | `Task<ReturnSummaryDto?>` | Kompakte Return-Zusammenfassung fürs Widget (gecacht, 1 h) |
| `GetSparklineDataAsync` | `securityId, ownerUserId, ct` | `Task<SparklineDataDto?>` | Sparkline-Daten (separat gecacht) |
| `GetDetailedMetricsAsync` | `securityId, ownerUserId, ct` | `Task<DetailedReturnMetricsDto?>` | Detailkennzahlen (Kennzahlen-Tab) |
| `GetPeriodicReturnsAsync` | `securityId, ownerUserId, ct` | `Task<PeriodicReturnsDto?>` | Periodische Returns (jährlich/monatlich + Dividenden) |
| `GetCashflowTimelineAsync` | `securityId, ownerUserId, ct` | `Task<CashflowTimelineDto?>` | Cashflow-Zeitleiste |
| `GetPerformanceChartDataAsync` | `securityId, ownerUserId, timeRange, ct` | `Task<PerformanceChartDataDto?>` | Performance-Chartdaten |
| `GetBenchmarkComparisonAsync` | `securityId, ownerUserId, ct` | `Task<BenchmarkComparisonDto?>` | Benchmark-Vergleich |
| `GetKpiBreakdownsAsync` | `securityId, ownerUserId, ct` | `Task<IReadOnlyList<KpiBreakdownDto>?>` | KPI-Formel-/Cashflow-Breakdowns |
| `GetUserSettingsAsync` / `UpdateUserSettingsAsync` | `ownerUserId, ...` | Settings-DTO / `Task` | Benchmark-/Sharpe-Einstellungen |
| **`InvalidateCacheAsync`** | **`securityId, ownerUserId`** | `Task` | **Zeile 118: selektive Invalidierung aller Return-Cache-Einträge eines Wertpapiers für einen Benutzer — der Zielvertrag der Anforderung** |
| `InvalidateAllUserCachesAsync` | `ownerUserId` | `Task` | Zeile 126: benutzerweiter Global-Reset (manueller Reset; laut Anforderung nicht das Normalverhalten) |

HTTP-Konsumenten (`SecuritiesController`): GET-Endpunkte `return-sparkline` (575), `return-metrics` (593), `return-periodic` (611), `return-cashflows` (629), `return-chart` (648), `return-benchmark` (666), `return-kpi-breakdowns` (759); DELETE `{id}/return-cache` (728) und DELETE `return-cache` (742) für manuelle Invalidierung.

## `IReturnAnalysisCache`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisCache.cs`

Implementierung: `MemoryReturnAnalysisCache` (Singleton). Interner Infrastrukturvertrag des Return-Service.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetOrCreateAsync` | Schlüssel, Factory, Ablauf | gecachter/frischer Wert | Präfix-fähiges Caching; `null`-Ergebnisse werden nicht gecacht |
| `InvalidateAsync` | Schlüsselpräfix | `Task` | Entfernt alle Einträge mit passendem Präfix (Grundlage der selektiven Invalidierung pro `securityId`/`ownerUserId`) |

## `IStatementDraftService` (buchungsrelevante Auszüge)
Datei: `FinanceManager.Application/Statements/IStatementDraftService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `BookAsync` | `draftId, entryId, ownerUserId, forceWarnings, ct` | `Task<BookingResult>` | Zeile 294: einziger Buchungseinstieg — `entryId == null` = vollständig, `entryId != null` = partiell. Alle Auslöser (Controller, Executor, MCP) laufen hierüber |

Implementierung: `StatementDraftService` (scoped), Konstruktor **ohne** `IReturnAnalysisService`.

## `IPostingReversalService`
Datei: `FinanceManager.Application/Postings/IPostingReversalService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ReversePostingAsync` | `postingId, userId, ct` | `Task<ReversalResultDto>` | Zeile 24: Storno eines Postens samt Gruppe — einziger produktiver Storno-Einstieg |
| `CanReverseAsync` | `postingId, userId, ct` | `Task<ReversalValidationDto>` | Zeile 33: Vorabvalidierung |
| `GetRelatedPostingsAsync` | `postingId, ct` | `Task<IReadOnlyList<Posting>>` | Zeile 42: gruppierte Postings |

Implementierung: `PostingReversalService` (scoped), Konstruktor **ohne** `IReturnAnalysisService`.

## `IPortfolioAnalysisReportCacheService`
Datei: `FinanceManager.Application/Portfolio/IPortfolioAnalysisReportCacheService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetPortfolioReportAsync` | `ownerUserId, ct` | `Task<PortfolioAnalysisReportDto>` | Gecachter Portfolio-Report |
| `InvalidateCacheAsync` | `ownerUserId, ct` | `Task` | Zeile 26: **benutzerweite** Invalidierung des Portfolio-Report-Caches |

Wichtig: Dieser Cache ist ein **separater** Cache (Portfolio-Gesamtreport), nicht der wertpapierbezogene Return-Cache. Seine bestehende Invalidierung in `StatementDraftService` und `PostingReversalService` bleibt laut Anforderung unverändert zusätzlich bestehen; er ist nicht selektiv pro Wertpapier.

## `ISecurityPriceService` (nur Querschnittskontext)
Datei: `FinanceManager.Application/Securities/ISecurityPriceService.cs`

`UpsertDailyPricesAsync` (Zeile 74) u. a. — ändern Kursdaten, die in die Return-Berechnung einfließen; die Implementierung invalidiert derzeit nur den Portfolio-Cache. Kein Teil der Anforderung, als Befund dokumentiert.
