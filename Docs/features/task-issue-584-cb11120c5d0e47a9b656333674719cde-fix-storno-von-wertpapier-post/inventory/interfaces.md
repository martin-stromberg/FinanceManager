# Interfaces – Bestandsaufnahme

## `IPostingReversalService`
Datei: `FinanceManager.Application/Postings/IPostingReversalService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ReversePostingAsync` | `Guid postingId`, `Guid userId`, `CancellationToken ct` | `Task<ReversalResultDto>` | Storniert ein Posting samt Gruppe in einer Transaktion. XML-Doc deklariert `UnauthorizedAccessException` für Nicht-Besitzer — **die Implementierung wirft diese Exception tatsächlich nie** (Fremd-Besitz wird als Validierungsfehler in `InvalidOperationException` verpackt); das ist die Ursache für das 400-statt-403-Mapping im Controller. |
| `CanReverseAsync` | `Guid postingId`, `Guid userId`, `CancellationToken ct` | `Task<ReversalValidationDto>` | Validierung, ob Storno möglich. Kein dokumentiertes Exception-Verhalten; Implementierung wirft bei kontolosen Postings. |
| `GetRelatedPostingsAsync` | `Guid postingId`, `CancellationToken ct` | `Task<IReadOnlyList<Posting>>` | Gruppenmitglieder (gleiche `GroupId`, ohne das Posting selbst). |

Einzige Implementierung: `PostingReversalService`. Konsumenten: `PostingsController`, `FmPostingReverseHandler`, diverse Tests.

## DTO-Verträge
Dateien: `FinanceManager.Shared/Dtos/Postings/ReversalResultDto.cs`, `ReversalValidationDto.cs`

- `ReversalResultDto(IReadOnlyList<Guid> ReversedPostingIds, IReadOnlyList<Guid> CreatedReversalIds, Guid StatementDraftId)` — `StatementDraftId` ist **nicht nullable**; falls ein Reversal-StatementDraft entfallen soll (offener Punkt der Anforderung bei Gruppen ohne Bank-Posting), wäre das eine Vertragsänderung.
- `ReversalValidationDto(bool IsValid, IReadOnlyList<string> Errors)` — Fehler sind reine Strings, der MCP-Handler klassifiziert sie per Substring-Matching (`"not found"`, `"not authorized"`, `"already"` + `"revers"`).

## Beteiligte Neben-Interfaces (unverändert, nur Kontext)
- `IPostingAggregateService.UpsertForPostingAsync(Posting, CancellationToken)` (`FinanceManager.Application/Aggregates`) — Aggregat-Aktualisierung pro Reversal-Posting.
- `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync(Guid userId, CancellationToken)` (`FinanceManager.Application/Portfolio`) — optionale Cache-Invalidierung bei Security-Postings (Nullable-Konstruktorparameter).
- `IMcpEnqueueValidator` / `IMcpToolHandler` (`FinanceManager.Application.Mcp`) — MCP-Contracts des `fm_posting_reverse`-Handlers.
