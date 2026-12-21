# Logik und Verträge

## Kandidaten / UI

`FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs:1057`, Aktion `AssignStatement`: lädt `StatementDrafts_ListOpenAsync(skip: 0, take: 200)`, filtert `DraftId != DraftId && DetectedAccountId == null`, erstellt `LookupItem` und Overlay-Spezifikation. `AssignStatementOverlay.razor` übernimmt `Candidates`/`CurrentCandidates`; Speichern ruft `StatementDrafts_SetEntrySplitDraftAsync` auf. Kein eigener Kandidatenendpunkt vorhanden (Suche nach `ListOpen` und `SplitDraft` in Contracts/Controller).

`FinanceManager.Web/Controllers/StatementDraftsController.cs:GetOpenAsync` clampiert take auf 1..3. `FinanceManager.Shared/ApiClient.StatementDrafts.cs:StatementDrafts_ListOpenAsync` nutzt relativen Pfad `api/statement-drafts`. `GetOpenDraftsAsync` im Infrastructure-Service filtert Owner und Draft-Status, sortiert CreatedUtc/Description/Id; paginierter Service clampiert zusätzlich 1..50. DTO-Mapping ergänzt Parent-/Splitinformationen.

## Assign/Speichern

`FinanceManager.Infrastructure/Statements/StatementDraftService.cs:SetEntrySplitDraftAsync` (1769): lädt Parent und Child besitzergefiltert; benötigt Zahlungspartnerkontakt (`IsPaymentIntermediary`), offenen Parent, vorhandene Zeile. Bei Child-Konto lädt es das besitzereigene Konto und erlaubt ausschließlich CreditCard; sonst `InvalidOperationException`. Bereits verknüpfte Drafts werden durch `inUse` weiterhin beim Assign abgelehnt; gleiche Uploadgruppe wird ebenfalls abgelehnt. Kein expliziter Self-ID-Guard in diesem Methodenabschnitt vorhanden.

`SetAccountAsync` (1652) verbietet nachträgliche Nicht-CreditCard-Kontozuordnung bei bereits verknüpftem Draft. Der POST `.../entries/.../split` mappt `InvalidOperationException` auf HTTP 409 `ApiErrorDto`, fehlenden Parent/Zeile auf 404. Der alternative Entry-Update-Pfad im selben Controller (1005) und MCP-Complete (593) delegieren an `SetEntrySplitDraftAsync`.

## Prüfen/Buchen

`ValidateAsync` delegiert zu `ValidateCoreAsync` (1959). `ValidateSplitBranchAsync` (2038) lädt die Child-Uploadgruppe, vergleicht Summen und prüft Konten der Gruppe: Nicht-CreditCard-Konto erzeugt `SPLIT_DRAFT_HAS_ACCOUNT` Error. Accountabfrage dieser Prüfung enthält aktuell keinen Ownerfilter. Split-Prüfung wird im Hauptloop (2177) und rekursiv für Kinder nur bei `IsPaymentIntermediary` ausgeführt. Vorherige `continue` bei fehlendem Kontakt/Open-Status erzeugen andere Fehler. Eine historische Splitreferenz mit regulärem Kontakt erreicht diese Kontotypprüfung nicht.

`BookAsync` verwendet Buchungsguard und Transaktion. `BookCoreAsync` (2490) führt `ValidateCoreAsync(includeBudgetImpact: false)` vor Postingerzeugung aus und bricht bei Errors auch mit `forceWarnings` ab. `ValidateAsync` nutzt `includeBudgetImpact: true`. Standalone-CreditCard wird durch `CARD_REQUIRES_PARENT` abgelehnt; direkte Child-Buchung ebenfalls verboten.

## Verträge

`FinanceManager.Application/Statements/IStatementDraftService.cs`: `GetOpenDraftsAsync` (mit/ohne Pagination), `SetEntrySplitDraftAsync`, `SetAccountAsync`, `ValidateAsync`, `BookAsync`, alle mit Owner/CT.

`FinanceManager.Shared/IApiClient.cs` und `ApiClient.StatementDrafts.cs`: `StatementDrafts_ListOpenAsync`, `StatementDrafts_SetEntrySplitDraftAsync`, Validate-/Book-Operationen. HTTP-Controller liest Owner ausschließlich aus `ICurrentUserService.UserId`; Klasse ist JWT-autorisiert.
