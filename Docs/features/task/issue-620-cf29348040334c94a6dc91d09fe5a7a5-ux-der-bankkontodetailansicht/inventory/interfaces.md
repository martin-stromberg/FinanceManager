# Interfaces / Verträge

## `IPostingTimeSeriesService`
Datei: `FinanceManager.Application/Reports/IPostingTimeSeriesService.cs` (71 Zeilen)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetAsync` | `ownerUserId`, `kind`, `entityId`, `period`, `take`, `maxYearsBack`, `ct` | `Task<IReadOnlyList<AggregatePointDto>?>` | Aggregat-Reihe einer Entität; `null` bei Fremdbesitz |
| `GetAllAsync` | `ownerUserId`, `kind`, `period`, `take`, `maxYearsBack`, `ct` | `Task<IReadOnlyList<AggregatePointDto>>` | Aggregat-Reihe über alle eigenen Entitäten einer Art |
| `GetMonthlySplitAsync` *(neu)* | `ownerUserId`, `kind`, `entityId`, `take`, `maxYearsBack`, `ct` | `Task<AggregateSplitSeriesDto?>` | Monatliche Income/Expense-Split-Reihe + laufender/Vormonats- und YTD-Summen; `null` bei Fremdbesitz |

## `IAccountService`
Datei: `FinanceManager.Application/Accounts/IAccountService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `UpdateAsync` *(Signatur erweitert)* | `id`, `ownerUserId`, `name`, `AccountType? type`, `iban`, `bankContactId`, `expectation`, `securityProcessingEnabled`, `isCollectionAccount`, `confirmRuleBoundTypeChange`, `ct` | `Task<AccountDto?>` | Account-Update inkl. optionalem Typwechsel; wirft `InvalidOperationException` bei unbestätigtem regelgebundenem Typwechsel und `ArgumentException` bei unbekanntem Enum-Wert |

## `IApiClient` (relevante Member)
Datei: `FinanceManager.Shared/IApiClient.cs` (Implementierungen in `FinanceManager.Shared/ApiClient.*.cs`)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetAccountAsync` | `id`, `ct` | `Task<AccountDto?>` | Account laden |
| `Accounts_GetAggregateSplitAsync` *(neu)* | `accountId`, `take = 36`, `maxYearsBack = null`, `ct` | `Task<AggregateSplitSeriesDto?>` | Split-Reihe des Kontos vom neuen Endpunkt; `null` bei 404 |
| `UpdateAccountAsync` | `id`, `AccountUpdateRequest`, `ct` | `Task<AccountDto?>` | Update (Payload enthält `Type?` + `ConfirmRuleBoundTypeChange`) |
| `CreateAccountAsync` | `AccountCreateRequest`, `ct` | `Task<AccountDto?>` | Neuanlage |
| `DeleteAccountAsync` | `id`, `ct` | `Task<bool>` | Löschen |
| `SetAccountSymbolAsync` / `ClearAccountSymbolAsync` | `id`, `attachmentId` / `id`, `ct` | `Task` | Symbol setzen/entfernen |
| `Contacts_GetAsync` | `id`, `ct` | `Task<ContactDto?>` | Kontakt laden — liefert `Description`, wird aktuell nur für `Name` ausgewertet |
| `Attachments_UploadFileAsync` | `kind(short)`, `parentId`, `stream`, `fileName`, `contentType`, `categoryId`, `role(short)`, `ct` | `Task<AttachmentDto?>` | Symbol-Upload (`AttachmentRole.Symbol`) aus `BaseCardViewModel.ValidateSymbolAsync` |

## `ISymbolAssignableCard`
Datei: `FinanceManager.Web/ViewModels/Common/ISymbolAssignableCard.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ValidateSymbolAsync` | `stream`, `fileName`, `contentType` | `Task<Guid?>` | Symbol-Upload + Zuweisung (Basisimplementierung in `BaseCardViewModel`); Rückgabe neue Attachment-Id oder `null` |

## `ICardInitializable`
Datei: `FinanceManager.Web/ViewModels/Common/ICardInitializable.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `InitializeAsync` | `id` | `Task` | Karteninitialisierung (delegiert auf `LoadAsync`) |

## `IDeletableViewModel`
Datei: `FinanceManager.Web/ViewModels/Common/IDeletableViewModel.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `DeleteAsync` | – | `Task<bool>` | Löschfähigkeit der Karte |

## `BaseCardViewModel<TKeyValue>` (relevante geschützte Verträge)
Datei: `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`

| Member | Zweck |
|--------|-------|
| `InfoBoxes` (`public virtual IReadOnlyList<CardInfoBox>`, `protected set`) | **Neu:** Seitenspalten-Boxen der Karte, Default leer |
| `ChartViewModel` (`public virtual AggregateBarChartViewModel?`) | Optionales Diagramm-ViewModel, Default `null` |
| `IsSymbolUploadAllowed()` (`protected abstract`) | Upload-Freigabe |
| `GetSymbolParent()` (`protected abstract`) | Attachment-Parent (`SymbolParentRef`) |
| `AssignNewSymbolAsync(Guid?)` (`protected abstract`) | Persistierung der Symbol-Zuordnung |
| `ValidateFieldValue` / `ValidateLookupField` / `ApplyPendingValues` / `GetEffectiveFieldGuidValue` | Pending-Wert-Modell (LabelKey-basiert) |
