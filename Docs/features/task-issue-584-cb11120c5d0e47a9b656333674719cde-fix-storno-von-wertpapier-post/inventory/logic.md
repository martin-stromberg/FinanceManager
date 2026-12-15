# Logik – Bestandsaufnahme

## `PostingReversalService`
Datei: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` (355 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ReversePostingAsync(Guid postingId, Guid userId, CancellationToken)` | public | Hauptpfad: validiert über `CanReverseAsync` (wirft `InvalidOperationException` bei invalid), öffnet Transaktion (`IsolationLevel.ReadCommitted`), lädt Posting + Gruppe, erzeugt je Gruppenmitglied ein Reversal-Posting mit negiertem Betrag in neuer gemeinsamer `GroupId`, markiert Originale via `SetReversedBy`, ruft **`CreateReversalStatementDraftAsync(original, ...)` mit dem angefragten Posting** (Zeile 102), aktualisiert Aggregate, committet; bei Exception Rollback. Invalidiert optional den Portfolio-Cache bei Security-Postings. |
| `CanReverseAsync(Guid postingId, Guid userId, CancellationToken)` | public | Validierung ohne Transaktion: not-found → `ReversalValidationDto(false,…)`; **Owner-Prüfung über `GetPostingOwnerUserIdAsync` (Zeile 153) — diese wirft bei Postings ohne `AccountId` eine `InvalidOperationException` statt ein Validierungsergebnis zu liefern**; bereits storniert / selbst Storno / teilstornierte Gruppe → invalid. Bei Erfolg `ReversalValidationDto(true, [])`. |
| `GetRelatedPostingsAsync(Guid postingId, CancellationToken)` | public | Liefert alle Postings mit gleicher `GroupId` (ohne das angefragte); bei `GroupId == Guid.Empty` leere Liste (Zeile 197–200). |
| `CreateReversalPosting(Posting original, Guid newGroupId)` | private | Erzeugt Gegenbuchung: gleiche Referenzen (inkl. `accountId: original.AccountId` — bleibt also `null` für kontolose Postings), negierter Betrag, negierte Quantity, Subject-Präfix `REVERSAL:`. |
| `CreateReversalStatementDraftAsync(Posting original, IReadOnlyList<Posting> allPostings, Guid userId, CancellationToken)` | private | **Wirft `InvalidOperationException("Cannot create statement draft for posting without account")`, wenn `original.AccountId` null ist (Zeile 255–258)** — mitten in der Transaktion, löst Rollback aus. Draft spiegelt das Bank-Posting und leitet Contact-/SavingsPlan-/Security-Zuordnung (inkl. Fee/Tax-Summen) aus den Gruppenpostings ab. |
| `GetPostingOwnerUserIdAsync(Posting posting, CancellationToken)` | private | **Einzige Owner-Quelle ist `AccountId` → `Account.OwnerUserId` (Zeile 338–354).** Für Contact gibt es nur einen Kommentar-Fallback ohne Implementierung; endet sonst in `throw new InvalidOperationException($"Cannot determine owner for posting {posting.Id}: no account reference found")` — **exakt die im Issue gemeldete Fehlermeldung**. |

Aufrufer:
- `PostingsController.ReversePosting` / `ValidateReversal` (`FinanceManager.Web/Controllers/PostingsController.cs`)
- `FmPostingReverseHandler` (MCP, `FinanceManager.Web/Mcp/Tools/FmPostingReverseTool.cs`)
- Tests: `PostingReversalServiceTests`, `ApiClientPostingsReversalTests`, MCP-Tests

Abonnierte/publizierte Events: keine (kein Eventing; Nebenwirkung über `IPostingAggregateService.UpsertForPostingAsync` und optional `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync`).

## `PostingsController` (Storno-relevante Endpunkte)
Datei: `FinanceManager.Web/Controllers/PostingsController.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ReversePosting(Guid id, CancellationToken)` — `POST api/postings/{id}/reverse` | public (Zeile 178) | Ruft `ReversePostingAsync`. **Statusmapping:** `UnauthorizedAccessException` → 403; `InvalidOperationException` mit "already reversed" → 409; **alle anderen `InvalidOperationException` → 400** (Zeile 193–196). Da `GetPostingOwnerUserIdAsync` für Fremd-Besitz keine `UnauthorizedAccessException` wirft, sondern die fehlgeschlagene Owner-Validierung als `InvalidOperationException` durchgereicht wird, **liefert fehlende Berechtigung faktisch 400 statt des dokumentierten 403** (XML-Doc Zeile 170–171 nennt 403). Nicht gefangene Exceptions (z. B. Owner-Ermittlung in `CanReverseAsync` innerhalb von `ValidateReversal`) laufen in einen unbehandelten Fehler → **500**. |
| `ValidateReversal(Guid id, CancellationToken)` — `GET api/postings/{id}/validate-reversal` | public (Zeile 208) | Ruft `CanReverseAsync` **ohne try/catch** — die Owner-Exception bei kontolosen Postings erzeugt HTTP 500 statt `ReversalValidationDto`. |
| `GetById` | public (Zeile 61) | Referenzimplementierung für mehrstufige Ownership-Prüfung: prüft nacheinander `AccountId` → Account, `ContactId` → Contact, `SavingsPlanId` → SavingsPlan, `SecurityId` → Security gegen `OwnerUserId` (Zeile 66–71). Ebenso `GetGroupLinksAsync` (Zeile 358–364) mit gruppenbasierter Ownership-Prüfung über alle vier Entitätstypen. |

## `FmPostingReverseHandler` / `FmPostingReverseDescriptor` (MCP-Tool `fm_posting_reverse`)
Datei: `FinanceManager.Web/Mcp/Tools/FmPostingReverseTool.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ValidateRequestAsync` | public | Enqueue-Vorprüfung über `CanReverseAsync`; Fehler werden via `ThrowClassified` klassifiziert (`Err_TargetGone`/`Err_AlreadyReversed`/`Err_ValidationFailed`). Bei kontolosen Postings schlägt bereits `CanReverseAsync` mit Exception fehl — nicht klassifiziert. |
| `InvokeAsync` | public | Genehmigungsgebunden (`McpToolSecurityClass.Genehmigungspflichtig`, Scope `(Postings, Delete)`); ruft erneut `CanReverseAsync`, dann `ReversePostingAsync`; fängt `ArgumentException`/`InvalidOperationException` → `Err_ValidationFailed`. Profitiert indirekt vom Service-Fix, keine eigene Owner-Logik. |

## UI-Aufrufpfad: `PostingsCardViewModel`
Datei: `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`

- Ribbon-Aktion `Reverse` (Zeile 146–151, Icon `undo`, deaktiviert wenn `IsReversed`/`IsReversal`) ruft private `ReverseAsync()` (Zeile 198), die `api.Postings_ReverseAsync(Id)` aufruft und bei Erfolg zum Storno-Posting navigiert.
- API-Client: `FinanceManager.Shared/ApiClient.Postings.cs` — `Postings_ReverseAsync` (Zeile 136, POST, bei Fehlerstatus `null` + Error-State), `Postings_ValidateReversalAsync` (Zeile 153, GET).

## Weitere Storno-Logik (Parallelimplementierung, nicht betroffen)
`StatementDraftService.Preliminary.cs` — `ReversePreliminaryPostingsAsync` (Zeile 62): eigene Reversal-Implementierung für vorläufige Buchungen (ZeroAmount + Marker-Reversal), benutzt `PostingReversalService` nicht.
