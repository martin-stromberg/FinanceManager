# Interfaces — Detaildokument

## `IAccountService`
Datei: `FinanceManager.Application/Accounts/IAccountService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CreateAsync` | `ownerUserId, name, type, iban, bankContactId, expectation, securityProcessingEnabled, isCollectionAccount, ct` | `Task<AccountDto>` | Konto anlegen |
| `UpdateAsync` | `id, ownerUserId, name, iban, bankContactId, expectation, securityProcessingEnabled, isCollectionAccount, ct` | `Task<AccountDto?>` | Konto aktualisieren — **ohne `type`-Parameter** (Z. 36) |
| `DeleteAsync` | `id, ownerUserId, ct` | `Task<bool>` | Konto + zugehörige Attachments löschen; ggf. Bankkontakt mitlöschen |
| `ListAsync` | `ownerUserId, skip, take, bankContactId, q, ct` | `Task<IReadOnlyList<AccountDto>>` | Paging-Liste |
| `GetStatisticsAsync` | `ownerUserId, q, ct` | `Task<AccountStatisticsDto>` | Salden-/YTD-/MTD-Statistik (Count, TotalBalance, YearToDate, MonthToDate, Gruppen) |
| `GetAsync` / `Get` | `id, ownerUserId[, ct]` | `Task<AccountDto?>` / `AccountDto?` | Einzelkonto mit Symbol-Fallback (Konto→Kontakt→Kategorie) |
| `SetSymbolAttachmentAsync` | `id, ownerUserId, attachmentId?, ct` | `Task` | Symbol setzen/leeren |
| `AddLinkedIbanAsync` / `RemoveLinkedIbanAsync` / `GetLinkedIbansAsync` | `accountId, ownerUserId, iban, ct` | `Task`/`Task<bool>`/`Task<IReadOnlyList<string>?>` | Unter-IBANs des Sammelkontos |
| `GetPostingRulesAsync` / `UpsertPostingRuleAsync` / `RemovePostingRuleAsync` | `accountId, ownerUserId, request/ruleId, ct` | div. | Kontierungsregeln |

## `IPostingTimeSeriesService`
Datei: `FinanceManager.Application/Reports/IPostingTimeSeriesService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetAsync` | `ownerUserId, kind, entityId, period, take, maxYearsBack, ct` | `Task<IReadOnlyList<AggregatePointDto>?>` | Zeitreihe einer Entität (`null` bei Fremdbesitz); ein `Amount` pro `PeriodStart` |
| `GetAllAsync` | `ownerUserId, kind, period, take, maxYearsBack, ct` | `Task<IReadOnlyList<AggregatePointDto>>` | Summenzeitreihe über alle Entities |

## `IConfirmationService`
Datei: `FinanceManager.Web/Services/IConfirmationService.cs`

| Methode / Event | Parameter | Rückgabewert | Zweck |
|-----------------|-----------|--------------|-------|
| `OnShow` / `OnChanged` | — | Events | Dialog anzeigen / Zustand geändert |
| `CurrentRequest` | — | `ConfirmationRequest?` | Aktuell pendente Anfrage |
| `ConfirmAsync` | `request, ct` | `Task<bool>` | `true` bei Bestätigung oder deaktivierten Dialogen |
| `SetResult` / `Cancel` | `bool` / — | `void` | Ergebnis setzen / abbrechen |
| `InvalidateCacheAsync` | — | `Task` | Nutzereinstellung neu lesen |

## `ISymbolAssignableCard`
Datei: `FinanceManager.Web/ViewModels/Common/ISymbolAssignableCard.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ValidateSymbolAsync` | `stream, fileName, contentType` | `Task<Guid?>` | Symbol-Datei validieren + speichern → Attachment-Id oder `null` |

Implementiert von `BaseCardViewModel` (Basis-Upload-Fluss); `GenericCardPage` ruft es beim `InputFile`-Change des Symbol-Feldes auf.

## `ICardInitializable`
Datei: `FinanceManager.Web/ViewModels/Common/ICardInitializable.cs`

`InitializeAsync(Guid id)`, `SetBackNavigation(string?)`, `SetInitValue(string?)` — Initialisierungsvertrag für `CardViewModelResolver`/`CardPage`.

## `IDeletableViewModel`
Datei: `FinanceManager.Web/ViewModels/Common/IDeletableViewModel.cs`

`DeleteAsync()` + `LastError` — von `CardPage.HandleDeleteAsync` genutzt; u. a. von `BankAccountCardViewModel` implementiert.

## `IRibbonProvider`
Implementiert über `BaseViewModel`: `GetRibbon(IStringLocalizer)` → `IReadOnlyList<UiRibbonRegister>?`; Definition über `GetRibbonRegisterDefinition`.

## `IApiClient` (relevante Member)
Datei: `FinanceManager.Shared/IApiClient.cs`

| Methode | Zweck |
|---------|-------|
| `GetAccountAsync(Guid)` | Einzelkonto laden |
| `CreateAccountAsync(AccountCreateRequest)` / `UpdateAccountAsync(Guid, AccountUpdateRequest)` / `DeleteAccountAsync(Guid)` | Konto-CRUD |
| `SetAccountSymbolAsync(Guid, Guid)` / `ClearAccountSymbolAsync(Guid)` | Symbol setzen/leeren (Z. 95/102) |
| `Attachments_UploadFileAsync(short, Guid, Stream, string, string, Guid?, short?, ct)` | Datei-Upload mit optionalem `role` (Z. 373) |
| `GetLinkedIbansAsync` / `AddLinkedIbanAsync` / `RemoveLinkedIbanAsync` | Unter-IBANs |
| `GetPostingRulesAsync` / `UpsertPostingRuleAsync` / `RemovePostingRuleAsync` | Kontierungsregeln |
| `EnqueuePostingTypeReevaluationAsync(Guid)` | Postenart-Neubewertung (Hintergrundtask) |
| `StatementDrafts_CreatePreliminaryAsync(request)` | Vorläufigen Auszugsentwurf anlegen |
| `LastError` / `LastErrorCode` | Fehlerkanal der API-Aufrufe |

Hinweis: Das Diagramm lädt **nicht** über `IApiClient`, sondern über rohen `HttpClient` (`AggregateBarChartViewModel`).
