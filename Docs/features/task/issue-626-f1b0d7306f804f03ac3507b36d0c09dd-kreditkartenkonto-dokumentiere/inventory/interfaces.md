# Interfaces — Bestandsaufnahme

## `IStatementDraftService`
Datei: `FinanceManager.Application/Statements/IStatementDraftService.cs`

Relevante Contracts (nur die für Kontotyp/Split betroffenen Methoden):

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CommitAsync` (Zeile 116) | `draftId`, `ownerUserId`, `accountId`, `format`, `ct` | `Task<CommitResult?>` | Entwurf committen; lehnt `CreditCard`-Zielkonto mit `InvalidOperationException` ab |
| `SetAccountAsync` (Zeile 145) | `draftId`, `ownerUserId`, `accountId`, `ct` | `Task<StatementDraftDto?>` | Kontozuordnung setzen; auf Split-Kind-Entwürfen nur `CreditCard`-Konten erlaubt |
| `SetEntrySplitDraftAsync` (Zeile 208) | `draftId`, `entryId`, `splitDraftId`, `ownerUserId`, `ct` | `Task<StatementDraftDto?>` | Split-Verknüpfung einer Zeile setzen (`splitDraftId` != `null`) bzw. lösen (`null`) |
| `ValidateAsync` (Zeile 272) | `draftId`, `entryId`, `ownerUserId`, `ct` | `Task<DraftValidationResultDto>` | Validierung inkl. `CARD_REQUIRES_PARENT`, `SPLIT_CYCLE_DETECTED`, `SPLIT_DRAFT_HAS_ACCOUNT`, `SPLIT_AMOUNT_MISMATCH`, `INTERMEDIARY_NO_SPLIT` |
| `BookAsync` (Zeile 283) | `draftId`, `entryId`, `ownerUserId`, `forceWarnings`, `ct` | `Task<BookingResult>` | Buchung; Split-Kind-Entwürfe sind nicht direkt buchbar, Split-Gruppen werden über die Eltern-Zeile gebucht |
| `GetSplitGroupSumAsync` (Zeile 332) | `splitDraftId`, `ownerUserId`, `ct` | `Task<decimal?>` | Summe der Zeilen der `UploadGroupId`-Split-Gruppe |
| `GetUploadGroupNeighborsAsync` (Zeile 341) | `draftId`, `ownerUserId`, `ct` | `Task<(Guid? prevId, Guid? nextId)>` | Navigation zwischen Entwürfen derselben `UploadGroupId` (mehrteilige Uploads, z. B. Kartenabrechnung in Teildateien) |

## `IApiClient` (Client-Vertrag)
Datei: `FinanceManager.Shared/IApiClient.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `StatementDrafts_SetEntrySplitDraftAsync` (Zeile 1425) | `draftId`, `entryId`, `StatementDraftSetSplitDraftRequest`, `ct` | `Task<StatementDraftSetEntrySplitDraftResultDto?>` | Split-Zuordnung aus UI/Overlay; liefert `Entry` + `SplitSum`/`Difference` |

## REST-Endpunkte (`StatementDraftsController`)

| Route | Request/Response | Zweck |
|-------|------------------|-------|
| `PUT api/statement-drafts/{draftId}/entries/{entryId}/split-draft` (`SetEntrySplitDraftAsync`, Zeile 658) | `StatementDraftSetSplitDraftRequest` → `StatementDraftSetEntrySplitDraftResultDto` | Split-Zuordnung setzen/lösen |
| `PUT …/entries/{entryId}/all` (`SaveEntryAllAsync`, Zeilen 1004–1018) | `StatementDraftSaveEntryAllRequest` (Felder `SplitDraftId`, `ClearSplit`) | Sammelpfad; delegiert intern an `SetEntrySplitDraftAsync` |
| `GET` Entry-Detail (Zeile ~456) | `StatementDraftEntryDetailDto` mit `SplitSum`, `Difference` | Detaildaten inkl. Split-Summe |

## MCP-Tool-Oberflächen

| Tool | Relevante Felder/Codes |
|------|------------------------|
| `fm_statement_draft_validate` | Findings `MCP_CARD_REQUIRES_PARENT`, `MCP_SPLIT_SUM_MISMATCH`, `MCP_SPLIT_UNRESOLVED` |
| `fm_statement_draft_prepare_booking` | Blocker `cardRequiresParent` |
| `fm_statement_draft_book` | Fehlercode `Err_StatementDraft_CardRequiresParent` |
| `fm_statement_draft_analyze` | `requiresParentEntry`, `parentEntryHint` |
| `fm_statement_draft_complete` | Fill-Feld `SplitDraftId` mit servergleicher Validierung |
| `fm_statement_draft_edit` | `assignAccount` (Split-Kind-Regel), `splitDraftId` in Entry-Ergebnis |
| `fm_accounts_manage` | `accountType`-Enum inkl. `CreditCard` |
