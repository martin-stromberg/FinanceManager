# Logik / Rendering / Server

## `BankAccountCardViewModel`
Datei: `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs` (955 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|--------------|------------------|
| `LoadAsync(Guid)` | `public override` | Lädt `AccountDto`; bei `Guid.Empty` Platzhalter-DTO ohne `InfoBoxes`; sonst Account + `LinkedIbans` + `LoadPostingRulesAsync` + `Accounts_GetAggregateSplitAsync` (Fehler → `split = null`) + `BuildInfoBoxes` + `BuildCardRecordsAsync` (Z. 100–144) |
| `DeleteAsync()` | `public override` | Löscht Account nach `ConfirmAsync` (Critical) (Z. 152–173) |
| `ChartViewModel` (Property) | `public override` | `api/accounts/{Id}/aggregates/split`, `take: 36`, `DataKind = MultiSeries`, `HideIntervalSelector = true`, Titel `Chart_Title_Account_Aggregates`; Farben = VM-Defaults (Z. 178–190) |
| `BuildInfoBoxes(AccountDto, AggregateSplitSeriesDto?)` | `private` | Baut `KeyValueInfoBox` (Saldo als `MainValue`, `TitleResourceKey = "Card_InfoBox_KeyFigures_Title"`, Vormonats-Delta als `InfoText`, zwei `InfoBoxEntry` „Buchungssaldo <Monat>" laufend/Vormonat aus `CurrentMonth*`/`PreviousMonth*`) und — nur Bestandskonto — `SymbolInfoBox` mit Callbacks `OnViewRequested`/`OnUploadAsync`/`OnUploadFailedAsync`/`OnChooseStandardRequested` (Z. 200–326) |
| `BuildCardRecordsAsync(AccountDto)` | `private` | Lädt Bankkontakt-Name via `Contacts_GetAsync` (nur `c.Name`, **nicht** `Description`); baut 8 `CardField`s mit Sprite-Icons (`tag`,`key`,`layers`,`chart`,`bank`,`calendar`,`security`,`groups`), `typeField` mit `InfoText` bei regelgebundenem Effektiv-Typ; `balanceField` (`Card_Caption_Account_Balance`, Currency, nicht editierbar) ist **noch enthalten** (Z. 359); 4 `CardRow`s à 2 Felder: Name+IBAN, Typ+Saldo, Kontakt+Sparplan, Flags (Z. 371–377); danach `ApplyEnumTranslations` + `ApplyPendingValues` (Z. 328–382) |
| `TryParseAccountType` | `private` | Parst Enum-Member oder lokalisierte Anzeige (`EnumType_AccountType_*`) (Z. 391–407) |
| `ValidateFieldValue` | `public override` | Pending-Wert setzen; beim Typ-Feld `InfoText` sofort nach regelgebundenem Effektiv-Typ umschalten (Z. 416–424) |
| `BuildDto` | `private` | Erzeugt `AccountDto` aus `CardRecord.Fields` + Pending-Werten (Z. 426–485) |
| `GetRibbonRegisterDefinition` | `protected override` | Ribbon-Gruppen Navigation/Manage/Bookings/Linked (Z. 492–589) |
| `LocalizedAccountTypeName` | `private` | `EnumType_AccountType_*`-Anzeigename (Z. 597) |
| `ResetPendingAsync` | `private` | Pending verwerfen, Karte neu aufbauen (Z. 600–616) |
| `SavePendingAsync` | `private` | Speichern mit Typwechsel-Sicherheitsabfrage (`RuleBoundAccountTypes` in beide Richtungen → `ConfirmationService.ConfirmAsync`, `Warning`, `MessageArgs` mit Typnamen); `AccountCreateRequest`/`AccountUpdateRequest` inkl. `ConfirmRuleBoundTypeChange` (Z. 618–734) |
| `ReloadAsync` | `public override` | `InitializeAsync(Id)` (Z. 739–742) |
| `ResolveEnumType` | `private` | Enum-Lookup über Assemblies (Z. 744–773) |
| `GetSymbolParent` | `protected override` | `(AttachmentEntityKind.Account, Id)` (Z. 780–781) |
| `IsSymbolUploadAllowed` | `protected override` | `Id != Guid.Empty` (Z. 787) |
| `AssignNewSymbolAsync` | `protected override` | `SetAccountSymbolAsync`/`ClearAccountSymbolAsync` + Reload; Fehler → `SetError("Err_Symbol_AssignFailed", …)` (Z. 794–816) |
| `AddLinkedIbanAsync`/`LoadPostingRulesAsync`/`UpsertPostingRuleAsync`/`RemovePostingRuleAsync`/`RemoveLinkedIbanAsync` | `public` | Sammelkonto-IBANs und Kontierungsregeln (unverändert aus Runde 1) |
| `EffectiveIsCollectionAccount` (Property) | `public` | Pending-Flag oder persistierter Wert (Z. 84–87) |
| `VisibleBackgroundTaskTypes` (Property) | `public override` | `[ReevaluatePostingTypes]` (Z. 78) |

Abonnierte Events: keine eigenen; `StateChanged`/`UiActionRequested` geerbt aus `BaseViewModel`.
Publizierte Events: `UiActionRequested` mit Aktionen `"Saved"`, `"Deleted"`, `"Back"`, `"OpenPostings"`, `"OpenBankContact"`, `"OpenAttachments"`, `"OpenStatementDraft"`, `"ViewSymbol"` (Payload `UiOverlaySpec` `SymbolPreviewPanel`), `"ChooseStandardSymbol"` (Payload `UiOverlaySpec` `StandardSymbolPickerPanel`), `"OpenPostingRules"` (`PostingRulesPanel`).

## `AggregateBarChartViewModel : BaseViewModel`
Datei: `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs` (302 Zeilen)

| Methode / Property | Sichtbarkeit | Kurzbeschreibung |
|--------------------|--------------|------------------|
| Konstruktor `(services, endpointBase, title?, take?, maxYearsBack?)` | `public` | Holt `HttpClient` aus DI; Defaults `PositiveColor="#2d6cdf"`, `NegativeColor="#c94"`, `AxisColor="#555"`, `HideIntervalSelector=false`, `InitialPeriod="Month"`, `AutoFit=true`, `MaxVisibleLabels=18`, `Compact=false`, `BarsHeightPx=null` (Z. 23–42) |
| `LoadAsync(string period)` | `public` | `GET {endpointBase}?period={period}[&take][&maxYearsBack]`; setzt `Legend`/`Totals` vorab auf `null`; `DataKind == MultiSeries` → `LoadMultiSeriesAsync`, sonst `List<TimeSeriesResponse>` → `TimeSeriesPoint`; `MultipleYears`-Flag; Fehler → leere Daten (Z. 178–221) |
| `LoadMultiSeriesAsync(HttpResponseMessage)` | `private` | Deserialisiert `AggregateSplitSeriesDto`; Punkt je `dto.Points` mit `Amount = Income+Expense`, `Amounts = [Income, Expense]`, `ShortLabel` = Monatskürzel (+ Jahr bei `MultipleYears`), `LongText` = „datum: Einnahmen x · Ausgaben y"; `Legend` aus `SeriesTitleResourceKeys` + `PositiveColor`/`NegativeColor`; `Totals` = zwei `ChartTotalItem` aus `TotalTitleResourceKeys` (`{0}`=Jahr), **`IconSymbol = null`, `InfoText = null`** (Z. 230–284) |
| `ResolveTitle`/`FormatYearTitle` | `private` | Resource-Key-Auflösung mit Fallback (Z. 286–298) |
| `DataKind` | Property | `ChartDataKind`, Default `SingleSeries` (Z. 110) |
| `Legend` / `Totals` | Property (`private set`) | Nur im MultiSeries-Modus befüllt (Z. 116/122) |
| `SeriesTitleResourceKeys` | Property | Default `["Chart_Legend_Income","Chart_Legend_Expense"]` (Z. 128) |
| `TotalTitleResourceKeys` | Property | Default `["Chart_Total_YearIncome","Chart_Total_YearExpense"]` (Z. 134) |
| `MultipleYears` / `Data` | Property (`private set`) | Geladene Punkte / Mehrjahres-Flag (Z. 141/146) |

**Relevant für die Korrekturrunde:** Es existiert keine Jahresfenster-Logik (12 Monate des laufenden Kalenderjahres, Januar→Vorjahr) — `take` begrenzt nur die Anzahl jüngster Datenpunkte. Auch gibt es kein `TitleIcon`/Panel-Schalter.

## `PostingTimeSeriesService : IPostingTimeSeriesService`
Datei: `FinanceManager.Infrastructure/Reports/PostingTimeSeriesService.cs` (275 Zeilen)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|--------------|------------------|
| `GetAsync` | `public` | Aggregat-Reihe einer Entität aus `PostingAggregates` (Ownership-Check, `ClampTake`, `ComputeMinDate`, `take` jüngste Punkte aufsteigend) (Z. 92–123) |
| `GetAllAsync` | `public` | Aggregat-Reihe über alle eigenen Entitäten einer `PostingKind` (Z. 136–174) |
| `GetMonthlySplitAsync` | `public` | Direkt auf `Postings`: Monatsgruppierung per `GroupByMonth` (Vorzeichensplit Income/Expense), `take` jüngste Monate aufsteigend + Summen laufender/Vormonat und YTD des laufenden Kalenderjahres (Begrenzung `BookingDate <= now`; Vormonats-Summen `null` ohne Daten); `null` bei Fremdbesitz (Z. 188–246) |
| `IsOwnedAsync` | `private` | Ownership je `PostingKind` über `OwnerUserId` (Z. 51–59) |
| `ApplyEntityFilter` | `private` | `AccountId`/`ContactId`/`SavingsPlanId`/`SecurityId`-Filter (Z. 68–76) |
| `GroupByMonth` | `private` | GroupBy `{Year, Month}` von `BookingDate`, Income = Σ positive, Expense = Σ negative (Z. 256–265) |
| `ClampTake` / `ComputeMinDate` | `private` | take-Clamp [1,200] (Default 36 Monate) / Jahres-Limit [1,10] monatsaligned (Z. 27–41) |

Hinweis: Die Summen- und Monatsbasis ist UTC (`DateTime.UtcNow`).

## `PostingsController` (relevanter Ausschnitt)
Datei: `FinanceManager.Web/Controllers/PostingsController.cs`

| Endpunkt | Kurzbeschreibung |
|----------|------------------|
| `GET api/accounts/{accountId}/aggregates` (Z. 557–559) | Bestehende `AggregatePointDto`-Reihe (`HandleEntityAsync`, `PostingKind.Bank`) |
| `GET api/accounts/{accountId}/aggregates/split` (Z. 572–582) | **Neu:** `AggregateSplitSeriesDto` via `GetMonthlySplitAsync`; `take`/`maxYearsBack` geclamped; `404` wenn `null` (Fremdbesitz/nicht vorhanden); nur Monatsperiode |
| `GET api/accounts/aggregates`, `api/contacts/{id}/aggregates`, `api/savings-plans/…` (Z. 593–638) | Unveränderte SingleSeries-Endpunkte (Home/andere Karten) |

## `AccountService` / `IAccountService`
Datei: `FinanceManager.Infrastructure/Accounts/AccountService.cs`, `FinanceManager.Application/Accounts/IAccountService.cs`

| Methode | Kurzbeschreibung |
|---------|------------------|
| `UpdateAsync(id, ownerUserId, name, AccountType? type, iban, bankContactId, expectation, securityProcessingEnabled, isCollectionAccount, confirmRuleBoundTypeChange, ct)` | Neue Signatur: `type` optional (`null` = Typ behalten); unbekannter Enum-Wert → `ArgumentException`; Typwechsel von/zu regelgebundenem Typ ohne `confirmRuleBoundTypeChange` → `InvalidOperationException("Err_AccountTypeChangeRequiresConfirmation")`; sonst `account.SetType(type)` |
| `Account.SetType(AccountType)` | `FinanceManager.Domain/Accounts/Account.cs` Z. 116 — setzt den Typ (neu in Runde 1) |

## `AccountsController` (relevanter Ausschnitt)
Datei: `FinanceManager.Web/Controllers/AccountsController.cs`

| Endpunkt | Kurzbeschreibung |
|----------|------------------|
| `PUT api/accounts/{id}` (`UpdateAsync`) | Reicht `req.Type` + `req.ConfirmRuleBoundTypeChange` durch; fängt `InvalidOperationException` mit `TypeChangeRequiresConfirmationErrorCode` → HTTP 400 `{ error: "Err_AccountTypeChangeRequiresConfirmation" }` |
| `POST api/accounts/{id}/symbol/{attachmentId}` (Z. 266) | Symbol zuweisen |
| `DELETE api/accounts/{id}/symbol` (Z. 298) | Symbol entfernen |

## `AttachmentsController` (relevanter Ausschnitt)
Datei: `FinanceManager.Web/Controllers/AttachmentsController.cs`

| Stelle | Kurzbeschreibung |
|--------|------------------|
| `DownloadAsync` (Z. 279–302) | Katalog-Short-Circuit **vor** Auth/Token-Logik: `StandardSymbolCatalog.TryGetEntry(id)` → `PhysicalFile` des statischen Assets unter `WebRootPath` mit Content-Type nach Extension; `IWebHostEnvironment` injiziert (Z. 41/56–77) |

## `ApiClient` / `IApiClient` (neue Member)
Datei: `FinanceManager.Shared/ApiClient.Accounts.cs`, `FinanceManager.Shared/IApiClient.cs`

| Methode | Kurzbeschreibung |
|---------|------------------|
| `Accounts_GetAggregateSplitAsync(accountId, take=36, maxYearsBack=null, ct)` | `GET api/accounts/{id}/aggregates/split?take=…&maxYearsBack=…`; `404` → `null`; sonst `AggregateSplitSeriesDto` |

## `FmAccountsManageTool` (MCP)
Datei: `FinanceManager.Web/Mcp/Tools/FmAccountsManageTool.cs`

| Stelle | Kurzbeschreibung |
|--------|------------------|
| `FmAccountsManageDescriptor` | Schema jetzt mit `accountType` (bei update änderbar, Regeltext) + neuem `confirmAccountTypeChange` |
| `FmAccountsManageHandler` Update-Pfad | Liest `accountType`/`confirmAccountTypeChange`; bei Ziel-Scope-Wechsel zusätzliche `RequireRecordWritableAsync`-Prüfung; Audit-Feld `AccountType`; ruft `IAccountService.UpdateAsync` mit Flag |
| `McpWriteAudit` | Bugfix: Iteration über Snapshot `staged.Changes.ToList()` (Relationship-Fixup) |

## `GenericCardPage` (Komponente)
Datei: `FinanceManager.Web/Components/Pages/GenericCardPage.razor` (802 Zeilen)

| Fragment/Methode | Kurzbeschreibung |
|------------------|------------------|
| Rows-Rendering (Z. 34–72) | `CardRecord.Rows != null`: `<tr>` je `CardRow`, `<td class="card-row-cell">` je Feld (50 %/100 %). **Ist-Stand:** `f.Icon` wird in `.card-cell-label` **vor** dem Label gerendert (Z. 43–49); Wert in `.card-cell-value` (Z. 50); `f.InfoText` in `.card-cell-info` unter dem Wert (Z. 51–54); `Hint` als eigene `<tr colspan>` (Z. 58–71) |
| Flat-Layout (Z. 74–89) | `Rows == null`: Legacy th/td-Tabelle, unverändert rückwärtskompatibel |
| `RenderField` (Z. 143–190) | Read-only-Darstellung je `CardFieldKind` |
| `RenderEditableField` (Z. 197–380) | Editoren: `date`-Input, Checkbox, Enum-Select (`Enum:`-Lookups, Cache `_enumOptions`), Lookup-Input mit Overlay und optionalem Add-Button, Text-/Currency-Input, Symbol-Editor |
| `OnParametersSetAsync` (Z. 418–449) | Enum-Options-Caching je `LookupType|LookupFilter`; `StateChanged`-Subscription |
| Lookup-/Change-Handler (Z. 465–723) | `OnLookupInputAsync`, `OnLookupFocusAsync`, `OnSelectLookupAsync`, `OnLookupChangeCommit`, `OnEditableTextChanged`, `OnEditableCurrencyChanged`/`OnEditableCurrencyBlur` (inkl. Ausdrucks-Auswertung `EvaluateNumericExpression`), `OnEditableBooleanChanged`, `OnEnumChanged` |
| `OpenCreateForLookup` (Z. 725–801) | Neuanlage-Navigation mit `?back=`/`prefill=`/Parent-Kontext |

## `CardInfoBoxes` (Komponente)
Datei: `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor` (226 Zeilen)

| Stelle | Kurzbeschreibung |
|--------|------------------|
| Box-Rendering (Z. 8–113) | `.card-infoboxes`-Spalte mit `.card-infobox`-Sektionen; **Titel `<h5>` wird immer gerendert** (Z. 14) |
| KeyValue-Zweig (Z. 17–42) | `.card-infobox-main-label` (.75 rem), `.card-infobox-main` (**1.25 rem**, Tone-Farbe), `.card-infobox-info`, `.card-infobox-entries` als `<ul>` ohne Hintergrund (Zeilen mit Label links/Wert rechts, Tone-Styling via `ToneStyle`) |
| Symbol-Zweig (Z. 43–108) | `.card-infobox-symbol` mit `width:fit-content` (nicht zentriert); 64-px-Button `.symbol-btn` (Bild via `api/attachments/{id}/download` oder Platzhalter-Sprite), `.symbol-edit-badge`; Popover `.symbol-menu` mit Backdrop, Menüpunkte View (`search`-Icon)/Upload (`upload`-Icon + versteckter `InputFile`)/Standard (`image`-Icon); Escape-/Backdrop-Handling, Fokus-Rücksprung via `financeManager.focusElementById` |
| `ToneStyle` (Z. 220–225) | `Positive` → `var(--success)`, `Negative` → `var(--danger)` |

## `AggregateBarChart` (Komponente)
Datei: `FinanceManager.Web/Components/Shared/AggregateBarChart.razor` (342 Zeilen)

| Stelle | Kurzbeschreibung |
|--------|------------------|
| Titel (Z. 6–9) | `<h4 class="chart-title">` **außerhalb** des `.chart`-Bereichs, ohne Icon |
| Intervall-Selektor (Z. 10–22) | Ausgeblendet bei `HideIntervalSelector` |
| Legende (Z. 24–32) | `.chart-legend` mit `.legend-swatch` je `Legend`-Eintrag |
| Balken-Rendering (Z. 34–129) | `.chart` (CSS-Variablen `--bar-color`/`--bar-neg`/`--axis` aus VM-Farben); Skeleton/`nodata`-Leerzustand; zwei `.bar-row`s (`.pos`/`.neg`) geteilt durch `.zero-line`; SingleSeries = ein `.bar` je Zelle (Vorzeichenfarbe), MultiSeries = mehrere `.bar`s je `.bar-cell` mit `SeriesColorStyle`; Tooltip `BuildTooltip`/`LongText`, Aria `BuildAria`/`BuildAriaSeries` |
| Scroll-Mechanik (Z. 62–64, 192–196) | `.bars-scroll` (`overflow-x:auto`) + `.bars-track` mit `min-width = max(260px, N·28px)` (`GetBarTrackMinWidth`) → **horizontales Scrollen möglich**, was der Anforderung widerspricht |
| Labels (Z. 110–112, 182–190, 225–250) | `.labels-row`, `ShouldShowLabel` (AutoFit-Ausdünnung > `MaxVisibleLabels`), `FormatLabel` kulturabhängig |
| Totals (Z. 131–150) | `.chart-totals`-Zeile: `.chart-total` inline-flex mit optionalem Icon-SVG, `.total-title`, `.total-value`, `.total-info`, `ToneClass` (`tone-pos`/`tone-neg`/`tone-neutral`) — **kein Panel-Look**, Icons/`InfoText` werden aktuell nie befüllt |
| `OnParametersSetAsync` (Z. 164–180) | Initial-Load via `ViewModel.LoadAsync(_period)` |

## `app.AggregateBarChart.css` / `theme.Dark.AggregateBarChart.css`
Dateien: `FinanceManager.Web/wwwroot/css/app.AggregateBarChart.css` (308 Zeilen), `theme.Dark.AggregateBarChart.css`

| Regel | Kurzbeschreibung |
|-------|------------------|
| `.bars-scroll` (Z. 60–67) | `overflow-x:auto`, `-webkit-overflow-scrolling:touch` — Scroll-Mechanismus, der laut Anforderung entfällt |
| `.bar-cell` (Z. 86–97) | Serien-Balken einer Periode nebeneinander (Runde-1-Zugabe) |
| `.chart-legend` / `.chart-totals` (Z. 137–191) | Legenden- und Summen-Styling, inline-flach — **kein** Panel-Look der Summen |
| `.bar`, `.bar-pos`, `.bar-neg` (theme.Dark) | `background` aus CSS-Variablen (kein Farbverlauf) |
| `.chart-title` (Z. 9–11) | Nur Margin — Titel liegt nicht in einem Panel-Header |

Karten-Styles (`.card-row-cell`, `.card-infobox`, `.card-input`) sind **inline** in den Razor-Komponenten gehalten; in `app.css` existiert nur `card-view-responsive`-Fallback (Z. 1090+).

## `CardPage` (Komponente)
Datei: `FinanceManager.Web/Components/Pages/CardPage.razor` (504 Zeilen)

| Stelle | Kurzbeschreibung |
|--------|------------------|
| Layout (Z. 45–55) | `.card-layout` flex-wrap: Hauptbereich `GenericCardPage` (`flex:2 1 28rem`), Seitenspalte `CardInfoBoxes` (`flex:1 1 16rem`) nur bei `InfoBoxes.Count > 0` |
| Diagramm-Einbettung (Z. 79–84) | `_vm.ChartViewModel != null` → `<AggregateBarChart>` in `<div style="margin-top:1.25rem;">` — **kein eigenes Panel** |
| `OnUiActionRequested` (Z. 134+) | Back-/Navigationslogik unverändert; `ViewSymbol`/`ChooseStandardSymbol` werden über `OverlayHost` abgewickelt |

## Weitere berührte Komponenten
| Datei | Änderung |
|-------|----------|
| `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor` | Neu: Raster aus `StandardSymbolCatalog.Entries` (Bild via `api/attachments/{id}/download`, Titel lokalisiert), `OnPickAsync(Guid)` + `OverlayClose`-Cascading-Parameter |
| `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor` | Neu: Vollbild-Vorschau (`SymbolAttachmentId`-Parameter) |
| `FinanceManager.Web/Components/Shared/OverlayHost.razor` | Titelauflösung für `SymbolPreviewPanel`/`StandardSymbolPickerPanel` (Z. 130–131) |
| `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` | Nachricht nutzt `Request.MessageArgs` (Z. 15) |
| `FinanceManager.Web/wwwroot/js/financeManager.js` | Neu `fm.focusElementById` (Z. 293–298) für Fokus-Rücksprung aus dem Symbol-Menü |
| `FinanceManager.Web/Components/Shared/LinkedIbansPanel.razor` | Sammelkonto-Panel (unverändert, eingebettet in `CardPage` Z. 57–63) |
