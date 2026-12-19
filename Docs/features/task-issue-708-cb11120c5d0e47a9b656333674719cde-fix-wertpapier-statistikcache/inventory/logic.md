# Logik — Bestandsaufnahme

## `StatementDraftService`
Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` (+ Partial `StatementDraftService.Preliminary.cs`)

Konstruktor (Zeilen 109–144): injiziert u. a. `IPortfolioAnalysisReportCacheService? portfolioAnalysisReportCacheService` als letzten **optionalen** Parameter (Feld Zeile 41, Zuweisung Zeile 129). **Keine Abhängigkeit auf `IReturnAnalysisService` vorhanden.**

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `BookAsync(Guid draftId, Guid? entryId, Guid ownerUserId, bool forceWarnings, CancellationToken)` | public | Einstieg für vollständiges und partielles Buchen (Zeile 2339); kapselt `BookCoreAsync` (Zeile 2449) in einer Transaktion |
| `BookCoreAsync(...)` | private | Kernlogik; Unterscheidung partiell/vollständig über `entryId != null` (Zeile 2693) |
| `InvalidatePortfolioAnalysisReportCacheAfterBookingAsync(Guid ownerUserId, Account account, bool createdSecurityPostings, CancellationToken)` | private | Zeilen 161–178: No-Op wenn `_portfolioAnalysisReportCacheService == null` **oder** `!createdSecurityPostings && !account.SecurityProcessingEnabled`; invalidiert sonst den Portfolio-Cache benutzerweit (Zeile 177) |
| `CreateSecurityAsync` (lokale Funktion) | local | Zeile 2908 in `BookSplitDraftGroupAsync`: erzeugt Security-Postings inkl. Fee/Tax aus den `Security*`‑Feldern der Entwurfszeile |
| `ReversePreliminaryPostingsAsync` | private | in `StatementDraftService.Preliminary.cs`: ersetzt vorläufige Buchungen per `ZeroAmount()` + Reversal-Markierung (anderes Muster als der produktive Storno) |

Aufrufstellen der Portfolio-Cache-Invalidierung: Zeile 2717 (partieller Pfad) und Zeile 2760 (vollständiger Pfad) — jeweils am Ende von `BookCoreAsync`. An beiden Stellen ist bekannt, ob und für welche Wertpapiere Security-Postings erzeugt wurden; die konkreten `SecurityId`s ergeben sich aus den gebuchten Entwurfszeilen (`StatementDraftEntry.SecurityId`).

Events: keine domänenspezifischen Events publiziert/abonniert (kein EventBus im Buchungspfad).

## `PostingReversalService`
Datei: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs`

Konstruktor (Zeilen 35–45): einzige Cache-Abhängigkeit ist `IPortfolioAnalysisReportCacheService? portfolioCache` (optional, Feld Zeile 23). **Keine Abhängigkeit auf `IReturnAnalysisService`.**

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ReversePostingAsync(Guid postingId, Guid userId, CancellationToken)` | public | Storniert einen Posten bzw. die gesamte `GroupId`-Gruppe: erzeugt negierte Gegenpostings, markiert Originale via `SetReversedBy`/`SetReversalFor` |
| `CanReverseAsync(Guid postingId, Guid userId, CancellationToken)` | public | Validierung (Besitz, bereits storniert, selbst Storno, Gruppe teilweise storniert) |
| `GetRelatedPostingsAsync(Guid postingId, CancellationToken)` | public | Liefert gruppierte Postings |

Cache-Invalidierung: Zeilen 115–117 — wenn `_portfolioCache != null` und irgendein Posting der Gruppe `Kind == PostingKind.Security` hat, wird `InvalidateCacheAsync(userId)` (Portfolio-Cache) aufgerufen. Die `SecurityId`s der Gruppe liegen an dieser Stelle in `allPostings` vor, werden aber nicht weiter verwendet.

## `ReturnAnalysisService`
Datei: `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetReturnSummaryAsync` / `GetSparklineDataAsync` / `GetDetailedMetricsAsync` / `GetPeriodicReturnsAsync` / `GetCashflowTimelineAsync` / `GetPerformanceChartDataAsync` / `GetBenchmarkComparisonAsync` / `GetKpiBreakdownsAsync` | public | Gecachte Return-Berechnungen (TTL 1 Stunde lt. Interface-Doku), jeweils `(securityId, ownerUserId, ...)`-schlüsselbasiert über `IReturnAnalysisCache` |
| `InvalidateCacheAsync(Guid securityId, Guid ownerUserId)` | public | Zeile 165: entfernt alle Cache-Einträge des Wertpapiers für den Benutzer (Präfix-basiert) — **der Zielvertrag der Anforderung** |
| `InvalidateAllUserCachesAsync(Guid ownerUserId)` | public | Zeile 172: benutzerweiter Global-Reset (für manuellen Reset in den Einstellungen) |
| `GetUserSettingsAsync` / `UpdateUserSettingsAsync` | public | Benchmark-/Sharpe-Einstellungen |
| `LoadPostingsAsync` | private | Zeile 1272: lädt **alle** Security-Postings des Wertpapiers ohne Reversed-Filterung; Storno-Paare heben sich nur rechnerisch auf |
| `ComputeSharesHeldOnDate` | private static | Zeile 1638: delegiert an `SecurityValuationHelper.SharesHeldOnDate` |

DI-Registrierung (`ServiceCollectionExtensions`): `MemoryCache` + scoped `ReturnAnalysisService` + **Singleton** `IReturnAnalysisCache` (`MemoryReturnAnalysisCache`, Zeilen 169–173); scoped `StatementDraftService` (Zeile 99), scoped `PostingReversalService` (Zeile 122), scoped `PortfolioAnalysisReportCacheService` (Zeile 177). Die Singleton-Cache/Scoped-Service-Kombination ist lebenszeitkompatibel (wie die bestehende Portfolio-Cache-Nutzung zeigt).

## `MemoryReturnAnalysisCache` / `IReturnAnalysisCache`
Dateien: `FinanceManager.Infrastructure/Securities/ReturnAnalysis/MemoryReturnAnalysisCache.cs`, `FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisCache.cs`

Präfix-basierter `IMemoryCache`-Wrapper: `GetOrCreateAsync` cached Factory-Ergebnisse (null wird nicht gecacht), `InvalidateAsync` entfernt Einträge per Schlüsselpräfix — dadurch erfasst `InvalidateCacheAsync(securityId, ownerUserId)` alle KPI-Arten (Summary, Sparkline, Metrics, Periodic, Cashflows, Chart, Benchmark, KPI-Breakdowns) desselben Wertpapiers in einem Aufruf. Verhalten durch `ReturnAnalysisCacheTests` abgesichert.

## `SecurityValuationHelper`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/SecurityValuationHelper.cs`

`SharesHeldOnDate` (Zeilen 17–27): summiert Buy-Mengen, subtrahiert `Math.Abs(quantity)` bei Sell, clamped auf ≥ 0. **Keine Reversal-Behandlung** — anders als `ReportProjectionEventLoader.LoadSecurityHoldingTransactionsAsync` (`FinanceManager.Infrastructure`, Zeile 298) und `ReportAggregationService.HasPositiveHolding` (Zeile 1441), die `IsReversal` explizit berücksichtigen. Asymmetrie im Ist-Stand, relevant für das Fehlerbild.

## Auslöser / Aufrufer der Buchung

| Aufrufer | Datei / Zeile | Pfad |
|----------|---------------|------|
| `StatementDraftsController` `POST /api/statement-drafts/{draftId}/book` | `FinanceManager.Web/Controllers/StatementDraftsController.cs` Zeile 921 | vollständig, via `_drafts.BookAsync` |
| `StatementDraftsController` `POST /api/statement-drafts/{draftId}/entries/{entryId}/book` | ebenda Zeile 948 | partiell, via `_drafts.BookAsync` |
| `BookingTaskExecutor` | `FinanceManager.Infrastructure/Statements/BookingTaskExecutor.cs` Zeile 90 (pro Eintrag) / Zeile 139 (pro Entwurf) | Massenbuchung im Hintergrund |
| `FmStatementDraftBookTool` | `FinanceManager.Web/Mcp/Tools/FmStatementDraftBookTool.cs` Zeile 184 | MCP-Tool |

## Auslöser / Aufrufer des Stornos

| Aufrufer | Datei / Zeile | Pfad |
|----------|---------------|------|
| `PostingsController` `POST /api/postings/{id}/reverse` | `FinanceManager.Web/Controllers/PostingsController.cs` Zeile 182 | via `_reversalService.ReversePostingAsync` |
| `PostingsCardViewModel` | `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` Zeile 205 | UI-Aufruf (mit zentraler Bestätigung gemäß Projektregel) |
| `FmPostingReverseTool` | `FinanceManager.Web/Mcp/Tools/FmPostingReverseTool.cs` Zeile 126 | MCP-Tool |

Da alle Buchungsauslöser über `IStatementDraftService.BookAsync` und alle Stornoauslöser über `IPostingReversalService.ReversePostingAsync` laufen, sind diese beiden Services die einzigen fachlich relevanten Integrationspunkte.

## `SecurityPriceService` (Querschnittsbeobachtung)
Datei: `FinanceManager.Infrastructure/Securities/SecurityPriceService.cs`

Invalidiert nach Kurs-Upserts/Änderungen ebenfalls nur den Portfolio-Analysis-Report-Cache, nicht den Return-Cache — obwohl Kursdaten direkt in die Return-Berechnung einfließen. Bestehendes Verhalten durch `SecurityPriceServiceUpsertTests` (Zeilen 207/236/288) festgezurrt. **Nicht Teil dieser Anforderung**, aber gleiches Lückenmuster; für die Planung als Kontext dokumentiert.
