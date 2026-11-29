# Logik — Detaildokument

## Generische Detailansicht (UI-Vertrag)

### `BaseCardViewModel<TKeyValue>`
Datei: `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`

Basisklasse aller Card-ViewModels; erbt `BaseViewModel`, implementiert `ISymbolAssignableCard` und `ICardInitializable`.

| Methode / Member | Sichtbarkeit | Kurzbeschreibung |
|------------------|-------------|------------------|
| `InitializeAsync(Guid id)` | public virtual | Standard: delegiert an `LoadAsync` |
| `SetInitValue(string?)` | public | Prefill-Payload für Neuanlage |
| `LoadAsync(Guid)` | public abstract | Lädt Entität, befüllt `CardRecord` |
| `SaveAsync()` / `DeleteAsync()` | public virtual | Defaults: `true`/`false` |
| `CardRecord` | public virtual property | Zu rendernde Karte |
| `EmbeddedList` | public property | Optionale eingebettete Liste |
| `ChartViewModel` | public virtual property | `AggregateBarChartViewModel?`, Standard `null` — wird von `CardPage.razor` Z. 68–73 gerendert |
| `_pendingFieldValues` / `PendingFieldValues` / `HasPendingChanges` | protected/public | Ausstehende Feldwerte nach `LabelKey` |
| `ValidateFieldValue(CardField, object?)` | public virtual | Merkt Pending-Wert, `RaiseStateChanged()` |
| `ValidateLookupField(CardField, LookupItem?)` | public virtual | Pending-Lookup setzen/löschen |
| `GetEffectiveFieldGuidValue(labelKey, fallback)` | protected | Effektiver Guid-Wert (Pending > Feld > Fallback) |
| `ApplyPendingValues(CardRecord)` | public virtual | Wendet Pending-Werte auf Record an |
| `IsSymbolUploadAllowed()` | protected abstract | Veto für Symbol-Upload |
| `GetSymbolParent()` | protected abstract | Attachment-Elternbezug (`SymbolParentRef`) |
| `AssignNewSymbolAsync(Guid?)` | protected abstract | Persistiert Symbol-Id nach Upload |
| `ValidateSymbolAsync(Stream, fileName, contentType)` | public virtual | Prüft `IsSymbolUploadAllowed`, lädt via `IApiClient.Attachments_UploadFileAsync` mit `AttachmentRole.Symbol` hoch, ruft `AssignNewSymbolAsync`; schluckt Exceptions (Z. 257–281) |
| `ReloadAsync()` | public virtual | No-op; von abgeleiteten VMs überschrieben |
| `TryGetParentLinkFromQuery()` | protected | `parentKind`/`parentId`/`parentField` aus URL |

Abonnierte Events: keine. Publizierte Events (geerbt von `BaseViewModel`): `StateChanged`, `UiActionRequested`, `AuthenticationRequired`.

**Nicht vorhanden:** Infobox-Listen, Stammdaten-Panel-Zeilenmodell, erweiterter Diagrammvertrag, generisches Kontextmenü.

### `GenericCardPage.razor`
Datei: `FinanceManager.Web/Components/Pages/GenericCardPage.razor` (759 Zeilen)

- Parameter: `Provider` (`BaseCardViewModel<TKeyValue>`), `Localizer`, `LoadingText`.
- Rendert `Provider.CardRecord.Fields` als `<table class="fm-table card card-table">`: eine `<tr>` je Feld (`<th>` = lokalisiertes Label, `<td>` = `RenderEditableField`) plus optionale Vollbreite-`Hint`-Zeile (Z. 34–46). **Keine Zwei-Spalten-Felder, keine Icons pro Feld.**
- `RenderField`: Text/Date/Symbol (`<img src="api/attachments/{SymbolId}/download" width 36px>`)/Currency/Boolean.
- `RenderEditableField`: `date`-Input, Checkbox, Enum-Select (`LookupType` `Enum:*`, Optionen aus `_enumOptions`-Cache, Label per `EnumType_{Enum}_{Member}`), Lookup-Input mit Overlay-Ergebnisliste + Add-Button (`icons/sprite.svg#plus`), Text-Input, **Symbol-Editor** (36×36-Vorschau, Platzhalter `<use href="icons/sprite.svg#image">`, `InputFile accept="image/*"` → `ISymbolAssignableCard.ValidateSymbolAsync`, 10 MB Limit), Currency-Input.
- `LocalizeInline`: ersetzt `$Key`-Tokens in Texten durch resx-Werte.
- Rendert darunter `Provider.EmbeddedList` (Generische Liste bzw. `QuickEditTable` bei aktivem Quick-Edit der Auszugsentwürfe).
- Abonniert `Provider.StateChanged` in `OnParametersSetAsync`; lädt Enum-Optionen gruppiert nach `LookupType|LookupFilter` über `Provider.QueryLookupAsync`.

### `CardPage.razor`
Datei: `FinanceManager.Web/Components/Pages/CardPage.razor` (493 Zeilen)

- Routen: `/card/{Kind}`, `/card/{Kind}/{Id:guid}`, `/card/{Kind}/{SubKind?}/{Id:guid}`, `.../new`; `@rendermode InteractiveServer`.
- `OnParametersSetAsync`: `CardViewModelResolver.Resolve(kind, sub)` → `ActivatorUtilities.CreateInstance` → `SetBackNavigation`/`SetInitValue` → `InitializeAsync(Id)`. Fallback: Redirect zur Liste.
- Aufbau: `Ribbon`, `BackgroundTaskStatusPanel`, `ConfirmationDialogHost`, `EmbeddedPanelHost` (AfterRibbon/AfterCard), `GenericCardPage`, entitätsspezifische Sonderfälle:
  - `BankAccountCardViewModel` + `EffectiveIsCollectionAccount` → `LinkedIbansPanel` (Z. 46–52)
  - `SavingsPlanCardViewModel.IsEdit` → `SavingsPlanLinkedAccountsPanel` (Z. 54–57)
  - `Kind == "securities"` → `ReturnSummaryWidget`, `GoldenCrossWidget`, `TrendReversalWidget` (Z. 61–66)
  - `_vm.ChartViewModel != null` → `<AggregateBarChart ViewModel=...>` mit `margin-top:1.25rem` (Z. 68–73)
  - `OverlayHost` am Ende
- `OnUiActionRequested`: großer Switch über UiActions (`Back`, `OpenPostings`, `OpenStatementDraft`, `Prev`/`Next`, `NavigateToPosting`, `OpenPrices`, `OpenPerformance`, `OpenBankContact`, `OpenAccountDetails`, `OpenCategory`, `DownloadOriginal`, `ExportCsv`/`ExportXlsx`, `ViewOriginal`, `Delete`, `Deleted`, `Saved`, `NewRule` u. a.) — enthält `BankAccountCardViewModel`-/Statement-Draft-spezifische Casts.
- `HandleDeleteAsync`: `IDeletableViewModel.DeleteAsync()` (VM zeigt selbst die Bestätigung).

### `CardViewModelResolver` / `CardRouteAttribute`
Dateien: `FinanceManager.Web/ViewModels/Common/CardViewModelResolver.cs`, `CardRouteAttribute.cs`

Reflection-Scan nach nicht-abstrakten `ICardInitializable`-Typen mit `CardRouteAttribute` (`Kind`, optional `SubKind`), gecacht. 18 Card-ViewModels sind registriert (u. a. `accounts` → `BankAccountCardViewModel`).

### Alle Card-ViewModels (Route → Datei)
| Route | ViewModel | ChartViewModel | Symbol-Upload (`IsSymbolUploadAllowed`) |
|-------|-----------|----------------|------------------------------------------|
| `accounts` | `BankAccountCardViewModel` | ja (immer, auch Neuanlage) | `Id != Guid.Empty` |
| `contacts` | `ContactCardViewModel` | ja (Edit) | `true` |
| `contacts/categories` | `ContactGroupCardViewModel` | nein | `true` |
| `savings-plans` | `SavingsPlanCardViewModel` | ja (Edit) | `Id != Guid.Empty` |
| `savings-plans/categories` | `SavingsPlanCategoryCardViewModel` | nein | `true` |
| `securities` | `SecurityCardViewModel` | ja (Edit) | `Id != Guid.Empty` |
| `securities/categories` | `SecurityCategoryCardViewModel` | nein | `true` (eigene `ValidateSymbolAsync`) |
| `statement-drafts` | `StatementDraftCardViewModel` | nein | `false` |
| `statement-drafts/entries` | `StatementDraftEntryCardViewModel` | nein | `true` |
| `budget/categories` | `BudgetCategoryCardViewModel` | nein | `false` |
| `budget/purposes` | `BudgetPurposeCardViewModel` | nein | `false` |
| `budget/rules` | `BudgetRuleCardViewModel` | nein | `false` |
| `mcp-accesses`, `mcp-approvals`, `mcp-audit`, `mcp-security` | `McpAccessCardViewModel`, `McpApprovalCenterViewModel`, `McpAuditViewModel`, `McpSecurityOverviewViewModel` | nein | `false` |
| `setup` | `SetupCardViewModel` | nein | `false` |
| `users` | `UserCardViewModel` | nein | `false` |

### `BankAccountCardViewModel`
Datei: `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs` (701 Zeilen)

- `LoadAsync`: `Id == Guid.Empty` → neues `AccountDto` (Type `Giro`); sonst `api.GetAccountAsync` + `LinkedIbans` + `LoadPostingRulesAsync`.
- `BuildCardRecordsAsync` (Z. 175–209): 9 `CardField`s — Name, IBAN, **Type (`editable: a.Id == Guid.Empty`, Lookup `Enum:AccountType`)**, Balance (Currency, nicht editierbar), Symbol (`editable: a.Id != Guid.Empty`), Bankkontakt (Lookup `Contact`, `LookupFilter=Type=Bank`), `SavingsPlanExpectation` (`Enum:`), `SecurityProcessingEnabled`, `IsCollectionAccount`. Danach `ApplyEnumTranslations` + `ApplyPendingValues`.
- `BuildDto` (Z. 211–270): parst `Type` aus dem Feldtext (`Enum.TryParse`, Case-insensitive) — der Client liefert den Typ bereits, nur der Server verwirft ihn.
- `SavePendingAsync` (Z. 394–483): Neuanlage → `AccountCreateRequest` inkl. `Type`; Update → `AccountUpdateRequest` inkl. `newDto.Type` → `api.UpdateAccountAsync`.
- `ChartViewModel` (Z. 165–173): `new AggregateBarChartViewModel(sp, "api/accounts/{Id}/aggregates", title)` — immer, keine `take`-Begrenzung, Intervall-Selektor sichtbar.
- Ribbon (`GetRibbonRegisterDefinition`, Z. 277–374): Gruppen Navigation (Back, `MobileShortcut`), Verwalten (Save/Reset/Delete), Buchungen (CreatePreliminaryDraft `MobileShortcut`, ReevaluatePostingTypes, OpenPostingRules als `UiOverlaySpec` → `PostingRulesPanel`), Verknüpft (OpenPostings, OpenBankContact, OpenAttachments).
- `DeleteAsync` nutzt `ConfirmationService.ConfirmAsync` mit `ConfirmationSeverity.Critical` — Muster für die Typwechsel-Abfrage.
- `EffectiveIsCollectionAccount` liest Pending-Wert — Muster für „effektiven“ Feldzustand.
- Symbol: `GetSymbolParent` → `(AttachmentEntityKind.Account, Id)`; `IsSymbolUploadAllowed` → `Id != Guid.Empty`; `AssignNewSymbolAsync` → `api.SetAccountSymbolAsync`/`ClearAccountSymbolAsync` + `InitializeAsync`.
- Weitere Member: `LinkedIbans`/`NewLinkedIban`/`AddLinkedIbanAsync`/`RemoveLinkedIbanAsync`, `PostingRules`/`UpsertPostingRuleAsync`/`RemovePostingRuleAsync`, `VisibleBackgroundTaskTypes = [ReevaluatePostingTypes]`, `ResolveEnumType`-Helfer.

## Diagramm-Stack

### `AggregateBarChartViewModel`
Datei: `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs` (165 Zeilen), `sealed`

| Member | Typ | Beschreibung |
|--------|-----|--------------|
| Ctor `(IServiceProvider, endpointBase, title?, take?, maxYearsBack?)` | — | Benötigt `HttpClient` aus DI |
| `PositiveColor`/`NegativeColor`/`AxisColor` | `string` | Defaults `#2d6cdf`/`#c94`/`#555` |
| `Take`, `MaxYearsBack` | `int?` | Aus Ctor |
| `HideIntervalSelector` | `bool` | Blendet Intervall-Select aus |
| `InitialPeriod` | `string?` | Default `"Month"` |
| `AutoFit`, `MaxVisibleLabels` (18), `Compact`, `BarsHeightPx` | div. | Rendering-Optionen |
| `Data` | `IReadOnlyList<TimeSeriesPoint>` | `(PeriodStart, Amount)` — Einzelwert |
| `MultipleYears` | `bool` | Steuert Jahresanzeige in Labels |
| `LoadAsync(string period)` | Task | GET `{endpoint}?period=…[&take][&maxYearsBack]`; deserialisiert `List<TimeSeriesResponse>` (`PeriodStart`, `Amount`); Fehler → leere Liste |

Publizierte Events: `StateChanged` (geerbt).

### `AggregateBarChart.razor`
Datei: `FinanceManager.Web/Components/Shared/AggregateBarChart.razor` (227 Zeilen)

- Einziger Parameter: `ViewModel`.
- Intervall-Selektor (`Month`/`Quarter`/`HalfYear`/`Year`/`AllHistory`), ausblendbar via `HideIntervalSelector`.
- Rendering: pos./neg. Balkenreihen getrennt ober-/unterhalb einer Nulllinie, Skala auf `maxAbs`, scrollbare `bars-track` (min. `260px`, `28px`/Punkt), Skeleton beim ersten Laden, `nodata`-Leerzustand.
- `BuildTooltip`/`BuildAria`: periodenabhängiger Hover-Text `"{Datum} ({Betrag N2})"` — **keine Mehrfachwerte/Legende**.
- `OnParametersSetAsync` lädt via `ViewModel.LoadAsync(_period)`, wenn Daten leer.
- Lokalisierung über eigene `AggregateBarChart`-resx (`IStringLocalizer<AggregateBarChart>`).

### `HomeKpiGrid.razor`
Datei: `FinanceManager.Web/Components/Shared/HomeKpiGrid.razor` (710 Zeilen)

- Instanziiert `AggregateBarChartViewModel` direkt (Z. 409, 421, 435): `api/accounts/aggregates` (`take=7`, Month), `api/savings-plans/aggregates` (`take=7`, Month, andere Farben), `api/securities/dividends` (kein `take`, Quarter). Alle: `HideIntervalSelector=true`, `Compact=true`, `BarsHeightPx=110`.
- KPI-Kacheln aus `HomeKpiDto` (vordefiniert + Report-Favoriten), Add/Move/Delete/Title-Edit, `MonthlyBudgetKpi`-Sonderfall, `IKpiLocalStorageCache`.
- Nutzt `IConfirmationService.ConfirmAsync` für KPI-Löschen.

## Serverpfad `AccountType`

### `IAccountService` / `AccountService`
Dateien: `FinanceManager.Application/Accounts/IAccountService.cs`, `FinanceManager.Infrastructure/Accounts/AccountService.cs` (655 Zeilen)

- `UpdateAsync(Guid id, Guid ownerUserId, string name, string? iban, Guid bankContactId, SavingsPlanExpectation expectation, bool securityProcessingEnabled, bool isCollectionAccount, CancellationToken ct)` — **kein `type`-Parameter**; ruft `Rename`/`SetIban`/`SetBankContact`/`SetSavingsPlanExpectation`/`SetSecurityProcessingEnabled`/`SetIsCollectionAccount`, **nicht** `SetType` (Z. 121–164).
- `CreateAsync` nimmt `type` entgegen (Konstruktorparameter).
- `SetSymbolAttachmentAsync` (Z. 415–421): wirft `ArgumentException` bei unbekanntem Konto.
- `GetAsync`/`Get`: Symbol-Fallback Konto → Bankkontakt → Kontaktkategorie (Z. 340–342).
- `GetStatisticsAsync`: `YearToDate`/`MonthToDate` aus `_db.Postings` (`PostingKind.Bank`, BookingDate-Fenster via `IAccountStatisticsPeriodProvider`), Gruppen nach Typ/Kontakt — mögliche Datenquelle für Kennzahl-Werte.
- `Account.SetType` existiert (`Account.cs` Z. 112), wird von `AssignBackupDto` genutzt.

### `AccountsController`
Datei: `FinanceManager.Web/Controllers/AccountsController.cs` (574 Zeilen)

- `UpdateAsync` (Z. 196–224): löst Bankkontakt, ruft `_accounts.UpdateAsync` **ohne** `req.Type`; `req.SymbolAttachmentId` wird nachträglich via `SetSymbolAttachmentAsync` gesetzt; `req.Archived` ungenutzt.
- `SetSymbolAsync` (`POST api/accounts/{id}/symbol/{attachmentId}`) / `ClearSymbolAsync` (`DELETE api/accounts/{id}/symbol`).
- Weiter: `linked-ibans`-Endpunkte, `posting-rules`, `posting-types/reevaluate`, `statement-drafts/preliminary` (hinterer Teil der Datei, nicht vollständig dokumentiert).
- Fehlerbild: `ArgumentException` → `BadRequest` mit `Err_Invalid_{ParamName}`.

### `PostingsController` (Aggregates)
Datei: `FinanceManager.Web/Controllers/PostingsController.cs` (Z. 557–634)

- `GET api/accounts/{accountId}/aggregates` → `HandleEntityAsync(PostingKind.Bank, …)`; `period` (Default `Month`), `take` (Default 36; Perioden-Defaults 36/16/12/10, Clamp 1–200), `maxYearsBack` (Clamp 1–10). Antwort: `List<AggregatePointDto>` **aufsteigend**, ein `Amount` pro `PeriodStart`. Ebenso `api/accounts/aggregates` (alle Konten), `api/contacts/{id}/aggregates`, `api/savings-plans[/{id}]/aggregates`.

### `PostingTimeSeriesService`
Datei: `FinanceManager.Infrastructure/Reports/PostingTimeSeriesService.cs` (160 Zeilen)

- `GetAsync`: Owner-Check je `PostingKind`, liest `_db.PostingAggregates` gefiltert auf `Kind`, `Period`, `minDate`, Entity-Id → `take` jüngste Punkte aufsteigend. `GetAllAsync`: gruppiert/summiert über alle eigenen Entities. **Liefert nur einen Betrag pro Periode** — Einnahmen/Ausgaben getrennt oder Jahressummen müssten neu gebildet werden.

## `CreditCard`-Regel (`StatementDraftService` + MCP)

Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` (3112 Zeilen)

| Stelle | Regel |
|--------|-------|
| `CommitAsync` Z. 1436–1442 | Commit in ein `CreditCard`-Konto → `InvalidOperationException` („…must be booked via a parent entry split, not committed standalone.“) |
| `SetAccountAsync` Z. 1539–1547 | Draft mit Split-Kind-Verknüpfung darf nur `CreditCard`-Konto zugewiesen bekommen |
| `SetEntrySplitDraftAsync` Z. 1674–1683 | Split-Kind darf `DetectedAccountId` nur behalten, wenn `CreditCard` |
| `Validate` Z. 1864–1874 | `CARD_REQUIRES_PARENT` (Error), wenn Draft mit CreditCard-Konto nicht als Split-Kind verknüpft ist |
| `ValidateSplitBranchAsync` Z. 1933–1941 | `SPLIT_DRAFT_HAS_ACCOUNT` nur bei Nicht-CreditCard-Konto in Split-Gruppe |

MCP-Referenzimplementierung: `FmStatementDraftBookTool` Z. 141–162 (`CardRequiresParentCode`-Fehler), `FmStatementDraftValidateTool` Z. 225–232, `FmStatementDraftPrepareBookingTool` Z. 160, `FmStatementDraftAnalyzeTool` Z. 478–482, `FmStatementDraftCompleteTool` Z. 464–468. Wortlaute siehe dort — Quelle für den Sicherheitsabfrage-Text.

**Es gibt keine zentrale „regelgebundene Typen“-Definition** — Vergleiche sind hart `== AccountType.CreditCard`.

## `FmAccountsManageTool`
Datei: `FinanceManager.Web/Mcp/Tools/FmAccountsManageTool.cs` (330 Zeilen)

- `FmAccountsManageDescriptor`: JSON-Schema deklariert `accountType` als „required for create; the type cannot be changed afterwards“ inkl. CreditCard-Erklärung (Z. 26); Scopes Create/Modify/Complete auf `McpDataType.Accounts`; `delete` genehmigungspflichtig.
- `FmAccountsManageHandler.UpdateAsync` (Z. 141–220): merge-Semantik über `GetAsync`; `accountType` wird **nicht** gelesen — Kommentar Z. 50–53: „the account type is immutable after creation — the service contract has no type parameter“; Audit über `McpWriteAudit.StageDataChangeAsync` mit `McpAuditFieldChange`-Liste.

## Anhangsinfrastruktur
Datei: `FinanceManager.Web/Controllers/AttachmentsController.cs`

- `POST api/attachments/{entityKind}/{entityId}` (Z. 127): `IFormFile` oder `url`, optional `categoryId`, Query `role`; bei `role=Symbol` wird automatisch die Systemkategorie **„Symbole“** gesucht/angelegt (Z. 182–203); Content-Policy-Validierung (`_contentPolicy`), `[AttachmentUploadSizeLimit]`.
- `GET api/attachments/{id}/download` (Z. 273): `[AllowAnonymous]` mit optionalem `token` (download-token `POST .../download-token`), authentifiziert direkt. In der Card wird die URL relativ (`api/attachments/{id}/download`) verwendet — PathBase-Regel konform.
- `IApiClient`: `Attachments_UploadFileAsync(short entityKind, Guid entityId, Stream, fileName, contentType, Guid? categoryId, short? role)` (Z. 373), `SetAccountSymbolAsync` (Z. 95), `ClearAccountSymbolAsync` (Z. 102).
- **Kein Standardsymbol-Katalog** — „Standardbild wählen“ hat keine vorhandene Datengrundlage außer dem Sprite (`icons/sprite.svg`) und der „Symbole“-Kategorie.

## Bestätigungsdienst
Dateien: `FinanceManager.Web/Services/IConfirmationService.cs`, `ConfirmationRequest.cs`, `ConfirmationSeverity.cs`, `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`

`ConfirmAsync(ConfirmationRequest)` → `Task<bool>`; liefert sofort `true`, wenn der Nutzer Bestätigungen deaktiviert hat. `ConfirmationDialogHost` ist in `CardPage.razor` Z. 41 gehostet und reagiert auf `OnShow`/`OnChanged`. Bereits verwendet für Konto-Löschen (Critical) und KPI-Löschen.

## Sonstiges

- `BaseViewModel.QueryLookupAsync` (`BaseViewModel.cs` Z. 423–453): `Enum:*` wird clientseitig per `ResolveEnumType`/`QueryEnumLookup` aufgelöst (kein Server-Call); `Contact`, `ContactCategory`, `SavingsPlan`, `Security`, `Account`/`bankaccount`, `BudgetCategory` via `IApiClient`.
- `BaseViewModel.ApplyEnumTranslations` (Z. 617 ff.): übersetzt Enum-Textwerte über `EnumType_{Enum}_{Member}`-resx-Keys — betrifft u. a. das `AccountType`-Feld.
- `RibbonModels.cs`: `UiRibbonTab`, `UiRibbonAction` (mit `MobileShortcut`, `Hidden`, `FileCallback`), `UiRibbonRegister`, `UiRibbonItemSize`, `UiRibbonRegisterKind`.
