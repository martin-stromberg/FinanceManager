# Interfaces – betroffener Bestand

## `IFifoCostBasisCalculator`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/IFifoCostBasisCalculator.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Calculate` | `IReadOnlyList<SecurityTransaction> transactions` (L18) | `FifoCostBasisResult` | FIFO-Lots, Kostenbasis, realisierte Gewinne, Standalone-Gebühren. Implementiert in `FifoCostBasisCalculator`. |

Aufrufer: `PortfolioAnalysisReportService` (L129, L469, L528), `ReturnAnalysisService` (L196, L358, L827), `PostingReversalService` nicht.

## `IReturnCalculationService`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/IReturnCalculationService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CalculateTotalReturn` | `investedCapital`, `currentMarketValue`, `netDividends` | `decimal?` | Gesamtrendite (L18). |
| `CalculateTwr` | `IReadOnlyList<TwrPeriodInput> periods` | `decimal?` | Zeitgewichtete Rendite (Kettung der Perioden) (L29). Aufrufer: Portfolio L327, Einzel `ComputeDetailedMetricsAsync`. |
| `CalculateIrr` | `IReadOnlyList<CashflowPoint> cashflows`, `int maxIterations = 100` | `decimal?` | IRR (L41). |
| `CalculateCagr` | `startValue`, `endValue`, `double years` | `decimal?` | CAGR (L52). |
| `CalculateVolatility` | `IReadOnlyList<decimal> dailyPrices` | `decimal?` | Volatilität (L60). |
| `CalculateMaxDrawdown` | `IReadOnlyList<decimal> portfolioValues` | `decimal?` | Max. Drawdown (L70). |
| `CalculateSharpeRatio` | `annualisedReturn`, `riskFreeRate`, `volatility` | `decimal?` | Sharpe (L81). |
| `CalculateDividendYield` | `totalDividends`, `investedCapital` | `decimal?` | Dividendenrendite (L91). |
| `CalculateTaxRate` | `totalTaxes`, `grossReturn` | `decimal?` | Steuerquote (L101). |

Implementierung: `FinanceManager.Application/Securities/ReturnAnalysis/ReturnCalculationService.cs`. Keine Storno-Logik.

## `IPortfolioAnalysisReportService`
Datei: `FinanceManager.Application/Portfolio/IPortfolioAnalysisReportService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetPortfolioAnalysisReportAsync` | `Guid ownerUserId`, `CancellationToken ct` (L16) | `Task<PortfolioAnalysisReportDto>` | Berechnet den Portfoliobericht (ungecacht). Implementiert in `PortfolioAnalysisReportService`. |

## `IPortfolioAnalysisReportCacheService`
Datei: `FinanceManager.Application/Portfolio/IPortfolioAnalysisReportCacheService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetPortfolioReportAsync` | `Guid ownerUserId`, `CancellationToken ct` | `Task<PortfolioAnalysisReportDto>` | Liefert gecachten oder neu berechneten Bericht (Monatsgültigkeit). |
| `InvalidateCacheAsync` | `Guid ownerUserId`, `CancellationToken ct` | `Task` | Löscht den Cache-Eintrag des Nutzers. |

Implementierung: `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs`. Registrierung: `ServiceCollectionExtensions.cs` L177 (Scoped).

## `IReturnAnalysisService`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisService.cs`

Methoden (aus Implementierung `ReturnAnalysisService.cs` L53–173 übernommen; Interface-Datei nicht zeilenweise geprüft):

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetReturnSummaryAsync` | `securityId`, `ownerUserId`, `ct` | `ReturnSummaryDto?` | KPI-Zusammenfassung (gecacht). |
| `GetSparklineDataAsync` | wie oben | `SparklineDataDto?` | Sparkline. |
| `GetDetailedMetricsAsync` | wie oben | `DetailedReturnMetricsDto?` | Detailmetriken inkl. Dividendenrendite. |
| `GetPeriodicReturnsAsync` | wie oben | `PeriodicReturnsDto?` | Jahres-/Monatsrenditen, Jahresdividenden. |
| `GetCashflowTimelineAsync` | wie oben | `CashflowTimelineDto?` | Cashflow-Zeitachse. |
| `GetPerformanceChartDataAsync` | `securityId`, `ownerUserId`, `ChartTimeRange timeRange`, `ct` | `PerformanceChartDataDto?` | Chartdaten. |
| `GetBenchmarkComparisonAsync` | wie oben | `BenchmarkComparisonDto?` | Benchmark-Vergleich. |
| `GetKpiBreakdownsAsync` | wie oben | `IReadOnlyList<KpiBreakdownDto>?` | Formel-Aufschlüsselung je KPI. |
| `GetUserSettingsAsync` | `ownerUserId`, `ct` | `ReturnAnalysisSettingsDto?` | Benutzereinstellungen. |
| `UpdateUserSettingsAsync` | `ownerUserId`, `benchmarkSecurityId`, `showSharpeRatio`, `riskFreeRate`, `ct` | `Task` | Einstellungen speichern. |
| `InvalidateCacheAsync` | `securityId`, `ownerUserId` | `Task` | Cache eines Wertpapiers invalidieren. |
| `InvalidateAllUserCachesAsync` | `ownerUserId` | `Task` | Alle Caches eines Nutzers invalidieren. |

Aufrufer der Invalidierung: `PostingReversalService` L233–239 (nach Commit).

## `IReturnAnalysisCache`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisCache.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetOrCreateAsync<T>` | `string cacheKey`, `Func<Task<T?>> factory`, `TimeSpan ttl` (L17) | `Task<T?>` (T: class) | Cache-Zugriff mit Fabrik. |
| `InvalidateAsync` | `string cacheKeyPrefix` (L26) | `Task` | Präfix-Invalidierung. |

Implementierung: `FinanceManager.Infrastructure/Securities/ReturnAnalysis/MemoryReturnAnalysisCache.cs` (Speicher im Prozess).

## `IPostingReversalService`
Datei: `FinanceManager.Application/Postings/IPostingReversalService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ReversePostingAsync` | `postingId`, `userId`, `ct` (L37) | `Task<ReversalResultDto>` | Storno der gesamten Gruppe (All-or-nothing). |
| `CanReverseAsync` | `postingId`, `userId`, `ct` (L49) | `Task<ReversalValidationDto>` | Vorprüfung. |
| `GetRelatedPostingsAsync` | `postingId`, `ct` (L58) | `Task<IReadOnlyList<Posting>>` | Gruppenmitglieder ohne Original. |
| `GetPostingGroupAsync` | `postingId`, `ct` (L68) | `Task<IReadOnlyList<Posting>>` | Gruppe inkl. Original. |

Implementierung: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs`.

## Nicht als Interface vorhanden
- `SecurityValuationHelper` ist eine statische Klasse ohne Interface (`FinanceManager.Application/Securities/ReturnAnalysis/SecurityValuationHelper.cs`).
- `PortfolioAnalysisReportService` und `ReturnAnalysisService` haben privat ihre Lade-Methoden; es gibt kein gemeinsames Lade-/Filter-Interface (Fakt).
