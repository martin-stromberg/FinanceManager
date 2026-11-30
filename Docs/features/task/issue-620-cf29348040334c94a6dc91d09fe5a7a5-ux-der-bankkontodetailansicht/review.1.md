# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

## Umgesetzte Planelemente

### Neue Klassen (alle vorhanden)

- [x] `RuleBoundAccountTypes` (statische Klasse, `FinanceManager.Shared/Dtos/Accounts/RuleBoundAccountTypes.cs`) — `All` = `{ CreditCard }`, `IsRuleBound(AccountType)`
- [x] `AggregateSplitPointDto` (Record, `FinanceManager.Shared/Dtos/Common/AggregateSplitPointDto.cs`) — `(PeriodStart, Income, Expense)`
- [x] `AggregateSplitSeriesDto` (Record, `FinanceManager.Shared/Dtos/Common/AggregateSplitSeriesDto.cs`) — `Points`, `CurrentMonthIncome/Expense`, `PreviousMonthIncome/Expense` (`decimal?`), `YearToDateIncome/Expense`, `Year`
- [x] `StandardSymbolCatalog` (statische Klasse, `FinanceManager.Shared/StandardSymbolCatalog.cs`) — 6 Einträge mit festen GUIDs, `Entries`, `TryGetEntry(Guid)`; XML-Doku zum globalen Pool
- [x] `StandardSymbolEntry` (Record, `FinanceManager.Shared/StandardSymbolEntry.cs`) — `(Id, Key, AssetPath, TitleResourceKey)`
- [x] `CardRow` (Record, `FinanceManager.Web/ViewModels/Common/ListRendering.cs:277`) — `IReadOnlyList<CardField> Fields`
- [x] `CardInfoBox` (abstrakte Basis, `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs:54`) — `Kind`, `TitleResourceKey`
- [x] `CardInfoBoxKind` (Enum, `CardInfoBox.cs:6`) — `KeyValue`, `Symbol`
- [x] `InfoValueTone` (Enum, `CardInfoBox.cs:22`) — `Neutral`, `Positive`, `Negative`
- [x] `InfoBoxEntry` (Record, `CardInfoBox.cs:47`) — `(Label, Value, Tone)`
- [x] `KeyValueInfoBox` (`CardInfoBox.cs:70`) — `MainValue`, `MainValueTone`, `InfoText`, `InfoTextTone`, `Entries`
- [x] `SymbolInfoBox` (`CardInfoBox.cs:106`) — `SymbolAttachmentId`, `ShowView`/`AllowUpload`/`AllowStandard`, `OnViewRequested`/`OnUploadAsync`/`OnChooseStandardRequested`, `PlaceholderSymbol`
- [x] `ChartDataKind` (Enum, `FinanceManager.Web/ViewModels/Common/ChartContract.cs:7`) — `SingleSeries`, `MultiSeries`
- [x] `ChartLegendItem` (Record, `ChartContract.cs:28`) — `(Title, Color)`
- [x] `ChartTotalItem` (Record, `ChartContract.cs:39`) — `(Title, IconSymbol, Value, ValueTone, InfoText)`
- [x] `CardInfoBoxes.razor` (`FinanceManager.Web/Components/Shared/`) — `Kind`-Switch, Symbol-Popover-Menü (Anzeigen/Hochladen/Standard je Flags), `InputFile` (10 MB, `image/*`), Parameter `Provider`/`Localizer`
- [x] `SymbolPreviewPanel.razor` (`FinanceManager.Web/Components/Shared/`) — Overlay, `api/attachments/{id}/download` relativ, Parameter `SymbolAttachmentId`
- [x] `StandardSymbolPickerPanel.razor` (`FinanceManager.Web/Components/Shared/`) — Katalog-Raster, `OnPickAsync`-Callback (Plan: `OnSelected` — Namensabweichung, funktional gleich), `OverlayClose` via CascadingParameter

### Änderungen an bestehende Klassen (alle vorhanden)

- [x] `CardField.Icon` + `CardField.InfoText` (`ListRendering.cs:223/229`, Ctor-Parameter `icon`/`infoText`)
- [x] `CardRecord.Rows` (`ListRendering.cs:286`, optionaler Ctor-Parameter)
- [x] `BaseCardViewModel.InfoBoxes` (`BaseCardViewModel.cs:75`, `protected set`, Default leer)
- [x] `AggregateBarChartViewModel`: `DataKind` (Z. 110), `Legend` (Z. 116), `Totals` (Z. 122), `TimeSeriesPoint.Amounts`/`ShortLabel`/`LongText` (Z. 160–170), `LoadAsync`-Multi-Pfad via `LoadMultiSeriesAsync` (Z. 226–280) inkl. `SeriesTitleResourceKeys`/`TotalTitleResourceKeys` (Plan: `TotalDefinitions` — Namensabweichung)
- [x] `AggregateBarChart.razor`: Multi-Pfad mit gegenläufigen pos/neg-Balken je `Amounts`-Wert (`bar-cell`, `SeriesColorStyle` mit Legenden-Farben + Fallback), Legendenzeile (Z. 24–32), Summenwert-Zeile (Z. 154–173), `LongText`-Tooltip/`BuildTooltip`, `ShortLabel`-Achsenlabel (Z. 134); Legacy-Pfad (`Amounts == null`) unverändert; CSS in `app.AggregateBarChart.css` ergänzt
- [x] `GenericCardPage.razor`: `Rows`-Rendering (Z. 34–72) mit `td.card-row-cell`, Icon-`<use href="icons/sprite.svg#…">`, `InfoText`, Hint-Unterzeile je Zeile; Fallback auf `Fields`-Tabelle bei `Rows == null`
- [x] `CardPage.razor`: Flex-Container `.card-layout` (`flex-wrap`, Hauptspalte + Seitenspalte nur bei `InfoBoxes.Count > 0`, Z. 45–55); bestehende Sonderfälle (`LinkedIbansPanel`, Securities-Widgets) unverändert
- [x] `BankAccountCardViewModel`: `AccountType` immer editierbar mit `InfoText` bei regelgebundenem effektivem Typ (Z. 335–336), Symbol-Feld aus `Fields` entfernt mit `BuildDto`-Fallback `Account?.SymbolAttachmentId` (Z. 423), `Rows` 4×2 mit Icons (Z. 349–355), `LoadAsync` lädt `Accounts_GetAggregateSplitAsync` + `BuildInfoBoxes` (Z. 125–134), Kennzahl-Box (Saldo, Vormonats-Delta mit %-Regel inkl. `null`-/0-Randfällen, Monatssummen-Labels), `SymbolInfoBox` nur `Id != Guid.Empty` mit verdrahteten Callbacks (`ValidateSymbolAsync`, `UiOverlaySpec` Preview/Picker), `ChartViewModel` `DataKind=MultiSeries`, `HideIntervalSelector`, `take=36`, Split-Endpunkt (Z. 178–190), `SavePendingAsync` mit `ConfirmAsync` (Warning, richtungsabhängige Message-Keys) und `ConfirmRuleBoundTypeChange` im `AccountUpdateRequest` (Z. 589–605, 641–652)
- [x] `AccountUpdateRequest.ConfirmRuleBoundTypeChange` (`AccountUpdateRequest.cs:31`, Default `false`, am Ende)
- [x] `IAccountService.UpdateAsync` + `AccountService.UpdateAsync`: Signatur mit `type` + `confirmRuleBoundTypeChange` (`IAccountService.cs:39`, `AccountService.cs:124`), Guard `InvalidOperationException("Err_AccountTypeChangeRequiresConfirmation")` (Z. 133–138), `account.SetType(type)` (Z. 158)
- [x] `AccountsController.UpdateAsync`: reicht `req.Type`/`req.ConfirmRuleBoundTypeChange` durch (Z. 205), `InvalidOperationException` → 400 `{ error = "Err_AccountTypeChangeRequiresConfirmation" }` (Z. 219–222)
- [x] `IPostingTimeSeriesService.GetMonthlySplitAsync` (`IPostingTimeSeriesService.cs:64`) + Implementierung `PostingTimeSeriesService.cs:188–260` (Postings-Gruppierung `BookingDate`-Monat, Vorzeichensplit, Owner-Check → `null`, `ClampTake`/`ComputeMinDate`, Vormonat `null` ohne Daten, YTD laufendes Kalenderjahr)
- [x] `PostingsController.GetAccountAggregateSplit` (`PostingsController.cs:572–582`): `GET ~/api/accounts/{accountId:guid}/aggregates/split`, `take` Default 36 mit Clamp, `maxYearsBack` Clamp, 404 bei Fremdbesitz
- [x] `AttachmentsController.DownloadAsync`: Katalog-Short-Circuit vor Auth/Token (`AttachmentsController.cs:287–301`), `PhysicalFile` aus `IWebHostEnvironment.WebRootPath`, Content-Type aus Dateiendung, `IWebHostEnvironment` injiziert (Z. 41/79)
- [x] `FmAccountsManageTool`: Descriptor `accountType` „änderbar" + `confirmAccountTypeChange` im Schema (Z. 26), Handler `UpdateAsync` liest `accountType` (optional, Default `existing.Type`) + `confirmAccountTypeChange` (Z. 159–163), Audit-Feld `AccountType` (Z. 187), `InvalidOperationException` → `Err_Mcp_InvalidArguments` (Z. 206–210)
- [x] `IApiClient.Accounts_GetAggregateSplitAsync` (`IApiClient.cs:73`) + Implementierung `ApiClient.Accounts.cs:72–80` (`EnsureSuccessOrSetErrorAsync`, 404 → `null`)
- [x] `StubAccountService.UpdateAsync`-Signatur (`StubAccountService.cs:19`)

### Assets, Ressourcen, Doku

- [x] `FinanceManager.Web/wwwroot/icons/symbols/` — 6 SVG-Assets passend zum Katalog (`bank`, `creditcard`, `piggybank`, `wallet`, `coins`, `safe`); `csproj`-`Content Update` damit Assets im gebauten Webroot liegen
- [x] Ressourcen: alle 24 geplanten Keys (Infobox, Symbolmenü, Picker/Preview, Confirmation, `Card_FieldInfo_AccountType_RuleBound`, `Chart_Legend_*`, `Chart_Total_*`, `StandardSymbol_*`) in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` vorhanden
- [x] `Docs/development.md`: Abschnitt „Standardsymbole (globaler Datenpool)" (Z. 164 ff.)
- [x] Mobile-Verhalten: `flex-wrap` + `min-width` lässt die Seitenspalte unter das Panel umbrechen (kein separates Mobile-Markup, wie geplant)
- [x] Relative Pfade in allen neuen Razor-Markups (`api/attachments/…`, `icons/sprite.svg#…`) — konform zu `RazorRootAbsolutePathTests`
- [x] Enum-Icons verwendet (`bank`, `key`, `layers`, `chart`, `groups`, `tag`, `security`, `calendar`, `image`, `upload`, `search`) existieren alle in `icons/sprite.svg`

### Tests (alle geplanten vorhanden)

- [x] `AccountServiceTests.UpdateAsync_ShouldApplyType_WhenUnbound` (Z. 545), `UpdateAsync_ShouldRejectRuleBoundTypeChange_WithoutConfirmation` (Z. 564) + `..._FromRuleBound_WithoutConfirmation` (Z. 582), `UpdateAsync_ShouldApplyRuleBoundTypeChange_WithConfirmation` (Z. 602); `AccountServiceTests_CollectionAccount` Signatur nachgezogen
- [x] `RuleBoundAccountTypesTests` neu (`FinanceManager.Tests/Accounts/`) — `All_ShouldContainExactlyCreditCard`, `IsRuleBound_ShouldMatchCatalog`
- [x] `PostingTimeSeriesServiceTests.GetMonthlySplitAsync_ShouldSplitBySign_AndComputeMonthAndYtd` (Z. 190), `..._ShouldReturnNullPreviousMonth_WhenNoData` (Z. 262), `..._ShouldReturnNull_WhenForeignOwned` (Z. 290)
- [x] Integration `ApiClientAccountAggregateSplitTests` (Split 200/404/401), `ApiClientAccountsTypeChangeTests` (4 Tests: beide Richtungen ohne Flag → 400 mit Errorcode, mit Flag → 200, ungebunden ohne Flag → 200), `ApiClientAttachmentsStandardSymbolTests` (Katalog anonym SVG + unbekannte Id → 404), `McpAccountsManageTypeChangeTests` (3 echte `tools/call`-Tests inkl. `isError` und DB-Nachprüfung)
- [x] `AccountDetailViewModelTests`: `Load_ShouldBuildRowsAndInfoBoxes` (Z. 407), `Load_NewAccount_ProducesNoInfoBoxes` (Z. 446), `KeyValueInfoBox_ComputesMonthDelta` (Z. 461), `..._NoPreviousMonth_ShowsNoComparison` (Z. 495), `..._ZeroPreviousMonth_HidesPercent` (Z. 525), `Save_TypeChangeToCreditCard_ShowsConfirmation` (Z. 556), `..._Cancelled_SkipsUpdate` (Z. 591), `..._ToSavings_NoConfirmation` (Z. 618)
- [x] `EnumCoverageTests`: `CardInfoBoxKind_Values`, `InfoValueTone_Values`, `ChartDataKind_Values` (Z. 121–143)
- [x] bUnit: `GenericCardPageRowsTests` (3 Tests: Rows/Icons/InfoText, Hint-Zeile, Fallback), `CardInfoBoxesTests` (4 Tests: Kind-Rendering, Menü-Aktionen, deaktivierte Aktionen, Upload-Callback), `AggregateBarChartTests` (2 Tests: MultiSeries Legende/Totals, SingleSeries ohne)
- [x] E2E `AccountCardUxPlaywrightTests` (neu): alle 8 geplanten Pflicht-Tests (`AccountCard_ShowsEnrichedLayout`, `..._TypeChangeToCreditCard_ConfirmsAndPersists`, `..._Cancel_SkipsSave`, `..._TypeChangeToSavings_NoConfirmation`, `..._StandardSymbol_AssignsCatalogId` inkl. geometrischer Assertion, `..._SymbolMenu_ViewAndUpload` inkl. Overlay-Geometrie + Upload, `..._New_NoInfoBoxes_SavesType`, `..._NoPostings_ShowsDefinedEmptyStates`)
- [x] `CollectionAccountPlaywrightTests` an das neue Zeilenmarkup angepasst (`td.card-row-cell`-Selektoren)
- [x] Build: `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E` kompilieren alle fehlerfrei (nur vorhandene NU1510-Warnungen)

## Offene Aufgaben

- [ ] Task 44 — `McpMasterDataWriteToolsTests`: Typwechsel-Durchreichungstest `McpAccountsManage_Update_PassesTypeAndConfirm` fehlt — die `IAccountService.UpdateAsync`-Mock-Signatur ist nachgezogen, aber kein Mock-basierter Test assertiert, dass `accountType` + `confirmAccountTypeChange` an `UpdateAsync` durchgereicht werden und `AccountType` in der `McpAuditFieldChange`-Liste landet. Teilabdeckung: `McpAccountsManageTypeChangeTests` prüft das Verhalten e2e (`structuredContent.applied`, `account.accountType`), assertiert dort aber ebenfalls nicht `changedFields` = `AccountType`.
- [ ] Task 58 — XML-Doku an `Account.SymbolAttachmentId` fehlt: die Property-Dokumentation (`FinanceManager.Domain/Accounts/Account.cs:58–61`) nennt die Katalog-GUID-Semantik nicht; der Plan verlangte XML-Doku an `StandardSymbolCatalog` **und** `Account.SymbolAttachmentId` (Katalog-Seite selbst ist dokumentiert).
- [ ] Task 59 — „Empfohlen"-Regression (Plan-E2E-Tabelle): keine Kurz-Assertion in `AccountCardUxPlaywrightTests`, die Kontakt-Detailseite/`HomeKpiGrid` unverändert verifiziert. Bestehende Suites (`CardResetPlaywrightTests`, Home-Tests) laufen unverändert mit — Rückwärtskompatibilität bleibt indirekt abgesichert.

## Hinweise

- **Namensabweichungen (funktional gleichwertig):** `StandardSymbolPickerPanel.OnPickAsync` statt `OnSelected` (und kein `Entries`-Parameter — das Panel iteriert direkt `StandardSymbolCatalog.Entries`); `AggregateBarChartViewModel.TotalTitleResourceKeys` statt `TotalDefinitions`; MCP-Testnamen `Manage_UpdateType_*` statt `Update_RuleBoundTypeChange_*`/`Update_UnboundTypeChange_*` (alle drei Szenarien abgedeckt, der „with/without confirm"-Fall ist in einem Test kombiniert).
- **Planannahme revidiert:** Der Plan ging davon aus, dass keine bestehenden E2E-Tests angepasst werden müssen — `CollectionAccountPlaywrightTests` benötigte doch eine Anpassung, weil das Zeilenmarkup `th`/`tr`-Selektoren durch `td.card-row-cell` ersetzt (erledigt).
- **`McpWriteAudit.DiscardStaged`:** wurde um ein `.ToList()`-Snapshot ergänzt (Detaching invalidierte die Enumeration) — nicht im Plan, aber notwendige Folgekorrektur des Audit-Pfads.
- **`HomeKpiGrid`** ist unverändert (`AggregateBarChartViewModel`-Defaults bleiben `SingleSeries`); die anderen 17 Card-ViewModels nutzen weiterhin das flache `Fields`-Rendering.
- **Keine Migration/Backup-Änderung nötig:** `AccountBackupDto` enthält `Type`/`SymbolAttachmentId` bereits; Katalog-GUIDs nutzen das bestehende Feld.
