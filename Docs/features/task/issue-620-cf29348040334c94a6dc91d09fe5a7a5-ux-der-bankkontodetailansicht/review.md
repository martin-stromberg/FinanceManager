# Plan-Review

## Ergebnis

**Status:** Vollständig umgesetzt

Zweiter Review-Durchlauf. Die drei offenen Aufgaben aus `review.1.md` (Tasks 44, 58, 59) sind geschlossen; alle Planelemente sind im Code vorhanden. Build aller drei Testprojekte (`FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`) fehlerfrei.

## Umgesetzte Planelemente

### Neue Klassen (alle vorhanden)

- [x] `RuleBoundAccountTypes` (statische Klasse, `FinanceManager.Shared/Dtos/Accounts/RuleBoundAccountTypes.cs`) — `All` = `{ CreditCard }`, `IsRuleBound(AccountType)`, `TypeChangeRequiresConfirmationErrorCode`-Konstante (Z. 25)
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
- [x] `SymbolInfoBox` (`CardInfoBox.cs:106`) — `SymbolAttachmentId`, `ShowView`/`AllowUpload`/`AllowStandard`, `OnViewRequested`/`OnUploadAsync`/`OnChooseStandardRequested`, `PlaceholderSymbol`; zusätzlich `OnUploadFailedAsync` (Z. 157) für Fehler vor/im Upload
- [x] `ChartDataKind` (Enum, `FinanceManager.Web/ViewModels/Common/ChartContract.cs:7`) — `SingleSeries`, `MultiSeries`
- [x] `ChartLegendItem` (Record, `ChartContract.cs:28`) — `(Title, Color)`
- [x] `ChartTotalItem` (Record, `ChartContract.cs:39`) — `(Title, IconSymbol, Value, ValueTone, InfoText)`
- [x] `CardInfoBoxes.razor` (`FinanceManager.Web/Components/Shared/`) — `Kind`-Switch, Symbol-Popover-Menü (Anzeigen/Hochladen/Standard je Flags), `InputFile` (10 MB, `image/*`), Outside-Click-Backdrop (`symbol-menu-backdrop`, Z. 56), `OnUploadFailedAsync`-Verdrahtung, Parameter `Provider`/`Localizer`
- [x] `SymbolPreviewPanel.razor` (`FinanceManager.Web/Components/Shared/`) — Overlay, `api/attachments/{id}/download` relativ, Parameter `SymbolAttachmentId`
- [x] `StandardSymbolPickerPanel.razor` (`FinanceManager.Web/Components/Shared/`) — Katalog-Raster, `OnPickAsync`-Callback (Plan: `OnSelected` — Namensabweichung, funktional gleich), `OverlayClose` via CascadingParameter, `finally`-Close auch bei Exception

### Änderungen an bestehende Klassen (alle vorhanden)

- [x] `CardField.Icon` + `CardField.InfoText` (`ListRendering.cs:223/229`, Ctor-Parameter `icon`/`infoText`)
- [x] `CardRecord.Rows` (`ListRendering.cs:286`, optionaler Ctor-Parameter)
- [x] `BaseCardViewModel.InfoBoxes` (`BaseCardViewModel.cs:75`, `protected set`, Default leer)
- [x] `AggregateBarChartViewModel`: `DataKind` (Z. 110), `Legend` (Z. 116), `Totals` (Z. 122), `TimeSeriesPoint.Amounts`/`ShortLabel`/`LongText` (Z. 160–170), `LoadAsync`-Multi-Pfad via `LoadMultiSeriesAsync` (Z. 230–284) inkl. `SeriesTitleResourceKeys`/`TotalTitleResourceKeys` (Plan: `TotalDefinitions` — Namensabweichung); `Legend`/`Totals`-Reset zu Beginn von `LoadAsync` (Z. 186–187)
- [x] `AggregateBarChart.razor`: Multi-Pfad mit gegenläufigen pos/neg-Balken je `Amounts`-Wert in einem zusammengeführten `bar-row`-Renderloop (Z. 66–107, `upper`-Iteration), `SeriesColorStyle` mit Legenden-Farben + `PositiveColor`/`NegativeColor`-Fallback (Z. 298–311), Legendenzeile (Z. 24–32), Summenwert-Zeile (Z. 131–150), `LongText`-Tooltip/`BuildTooltip` (Z. 252–288), `ShortLabel`-Achsenlabel (Z. 111); Legacy-Pfad (`Amounts == null`) unverändert
- [x] `GenericCardPage.razor`: `Rows`-Rendering (Z. 34–72) mit `td.card-row-cell`, Icon-`<use href="icons/sprite.svg#…">`, `InfoText`, Hint-Unterzeile je Zeile; Fallback auf `Fields`-Tabelle bei `Rows == null`
- [x] `CardPage.razor`: Flex-Container `.card-layout` (`flex-wrap`, Hauptspalte + Seitenspalte nur bei `InfoBoxes.Count > 0`, Z. 45–55); bestehende Sonderfälle (`LinkedIbansPanel`, SavingsPlan-Panel) unverändert
- [x] `BankAccountCardViewModel`: `AccountType` immer editierbar mit dynamischem `InfoText` bei regelgebundenem effektivem Typ (Z. 351–352 + `ValidateFieldValue`-Override Z. 410–418, aktualisiert den Hinweis direkt bei Auswahländerung), Symbol-Feld aus `Fields` entfernt mit `BuildDto`-Fallback `Account?.SymbolAttachmentId` (Z. 456), `Rows` 4×2 mit Icons (Z. 365–371), `LoadAsync` lädt `Accounts_GetAggregateSplitAsync` + `BuildInfoBoxes` (Z. 125–134), Kennzahl-Box (Saldo, Vormonats-Delta mit %-Regel inkl. `null`-/0-Randfällen, Monatssummen-Labels, `Card_InfoBox_ChangeVsPreviousMonth`-Kontextpräfix), `SymbolInfoBox` nur `Id != Guid.Empty` mit verdrahteten Callbacks (`ValidateSymbolAsync`, `UiOverlaySpec` Preview/Picker), Upload-/Zuweisungsfehler über `SetError` mit `Err_Symbol_UploadFailed`/`Err_Symbol_AssignFailed` (Z. 293, 300, 791), `ChartViewModel` `DataKind=MultiSeries`, `HideIntervalSelector`, `take=36`, Split-Endpunkt (Z. 178–190), `SavePendingAsync` mit `ConfirmAsync` (Warning, richtungsabhängige Message-Keys) und `ConfirmRuleBoundTypeChange` im `AccountUpdateRequest` (Z. 619–638, 674–685)
- [x] `AccountUpdateRequest.ConfirmRuleBoundTypeChange` (`AccountUpdateRequest.cs:31`, Default `false`, am Ende)
- [x] `IAccountService.UpdateAsync` + `AccountService.UpdateAsync`: Signatur mit `type` + `confirmRuleBoundTypeChange` (`IAccountService.cs:39`, `AccountService.cs:124`), `Enum.IsDefined`-Guard (Z. 128), Regel-Guard `InvalidOperationException(RuleBoundAccountTypes.TypeChangeRequiresConfirmationErrorCode)` (Z. 137–142), `account.SetType(type)` (Z. 160–163)
- [x] `AccountsController.UpdateAsync`: reicht `req.Type`/`req.ConfirmRuleBoundTypeChange` durch (Z. 205), gefilterter Catch `InvalidOperationException` mit Code-Vergleich → 400 `{ error = "Err_AccountTypeChangeRequiresConfirmation" }` (Z. 219–222)
- [x] `IPostingTimeSeriesService.GetMonthlySplitAsync` (`IPostingTimeSeriesService.cs:64`) + Implementierung `PostingTimeSeriesService.cs:188–246` (Postings-Gruppierung `BookingDate`-Monat, Vorzeichensplit, Owner-Check → `null`, `ClampTake`/`ComputeMinDate`, Vormonat `null` ohne Daten, YTD laufendes Kalenderjahr mit Obergrenze `BookingDate <= now` Z. 230, deduplizierter `GroupByMonth`-Helper für Serie und Summaries Z. 256–265)
- [x] `PostingsController.GetAccountAggregateSplit` (`PostingsController.cs:572–582`): `GET ~/api/accounts/{accountId:guid}/aggregates/split`, `take` Default 36 mit Clamp, `maxYearsBack` Clamp, 404 bei Fremdbesitz
- [x] `AttachmentsController.DownloadAsync`: Katalog-Short-Circuit vor Auth/Token (`AttachmentsController.cs:287–301`), `PhysicalFile` aus `IWebHostEnvironment.WebRootPath`, Content-Type aus Dateiendung
- [x] `FmAccountsManageTool`: Descriptor `accountType` „änderbar" + `confirmAccountTypeChange` im Schema (Z. 26), Handler `UpdateAsync` liest `accountType` (optional, Default `existing.Type`, `OptionalEnum`) + `confirmAccountTypeChange` (Z. 159–163), effType-Scope-Prüfung `RequireRecordWritableAsync` auf den Zieltyp (Z. 164–171), Audit-Feld `AccountType` (Z. 195), `InvalidOperationException` → `Err_Mcp_InvalidArguments` mit `DiscardStaged` (Z. 214–218)
- [x] `IApiClient.Accounts_GetAggregateSplitAsync` (`IApiClient.cs:73`) + Implementierung `ApiClient.Accounts.cs:72–80` (`EnsureSuccessOrSetErrorAsync`, 404 → `null`)
- [x] `StubAccountService.UpdateAsync`-Signatur (`StubAccountService.cs:19`)

### Assets, Ressourcen, Doku

- [x] `FinanceManager.Web/wwwroot/icons/symbols/` — 6 SVG-Assets passend zum Katalog (`bank`, `creditcard`, `piggybank`, `wallet`, `coins`, `safe`); `csproj`-`Content Update` damit Assets im gebauten Webroot liegen
- [x] Ressourcen: alle geplanten Keys (Infobox, Symbolmenü, Picker/Preview, Confirmation, `Card_FieldInfo_AccountType_RuleBound`, `Chart_Legend_*`, `Chart_Total_*`, `StandardSymbol_*`, `Card_InfoBox_ChangeVsPreviousMonth`, `Err_Symbol_UploadFailed`, `Err_Symbol_AssignFailed`) in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` vorhanden
- [x] `Docs/development.md`: Abschnitt „Standardsymbole (globaler Datenpool)" (Z. 164 ff.)
- [x] XML-Doku `Account.SymbolAttachmentId` (`Account.cs:58–64`) nennt die Katalog-GUID-Semantik und verweist auf `StandardSymbolCatalog` + `Docs/development.md` — Task 58 geschlossen
- [x] Mobile-Verhalten: `flex-wrap` + `min-width` lässt die Seitenspalte unter das Panel umbrechen (e2e-verifiziert via 480-px-Viewport-Assertion)
- [x] Relative Pfade in allen neuen Razor-Markups (`api/attachments/…`, `icons/sprite.svg#…`) — konform zu `RazorRootAbsolutePathTests`

### Tests (alle geplanten vorhanden)

- [x] `AccountServiceTests.UpdateAsync_ShouldApplyType_WhenUnbound` (Z. 545), `UpdateAsync_ShouldRejectRuleBoundTypeChange_WithoutConfirmation` (Z. 564) + `..._FromRuleBound_WithoutConfirmation` (Z. 582), `UpdateAsync_ShouldApplyRuleBoundTypeChange_WithConfirmation` (Z. 602), `UpdateAsync_ShouldReject_UndefinedAccountType` (Z. 621, `Enum.IsDefined`-Guard); `AccountServiceTests_CollectionAccount` Signatur nachgezogen
- [x] `RuleBoundAccountTypesTests` neu (`FinanceManager.Tests/Accounts/`) — `All_ShouldContainExactlyCreditCard`, `IsRuleBound_ShouldMatchCatalog`
- [x] `PostingTimeSeriesServiceTests.GetMonthlySplitAsync_ShouldSplitBySign_AndComputeMonthAndYtd` (Z. 190), `..._ShouldReturnNullPreviousMonth_WhenNoData` (Z. 264), `..._ShouldReturnNull_WhenForeignOwned` (Z. 292), `..._ShouldExcludeFuturePostings_FromSummaries` (Z. 314, YTD-Obergrenze)
- [x] Integration `ApiClientAccountAggregateSplitTests` (Split 200/404/401/404-missing), `ApiClientAccountsTypeChangeTests` (4 Tests: beide Richtungen ohne Flag → 400 mit Errorcode, mit Flag → 200, ungebunden ohne Flag → 200), `ApiClientAttachmentsStandardSymbolTests` (Katalog anonym SVG + unbekannte Id → 404), `McpAccountsManageTypeChangeTests` (3 echte `tools/call`-Tests inkl. `isError`, `changedFields`-Assertion und DB-Nachprüfung)
- [x] `McpMasterDataWriteToolsTests.Accounts_Update_PassesTypeAndConfirm` (Z. 651) — Mock-Durchreichungstest: verifiziert `UpdateAsync`-Aufruf mit `AccountType.CreditCard` + `confirmRuleBoundTypeChange: true`, `changedFields` enthält `AccountType`, Audit-Field-Change — Task 44 geschlossen; zusätzlich `Accounts_Update_DeniesTypeChange_IntoUnscopedAccountType` (Z. 684, effType-Scope-Prüfung)
- [x] `AccountDetailViewModelTests`: `Load_ShouldBuildRowsAndInfoBoxes` (Z. 406), `Load_NewAccount_ProducesNoInfoBoxes` (Z. 445), `KeyValueInfoBox_ComputesMonthDelta` (Z. 460), `..._NoPreviousMonth_ShowsNoComparison` (Z. 494), `..._ZeroPreviousMonth_HidesPercent` (Z. 524), `Save_TypeChangeToCreditCard_ShowsConfirmation` (Z. 555), `..._Cancelled_SkipsUpdate` (Z. 590), `..._ToSavings_NoConfirmation` (Z. 617)
- [x] `EnumCoverageTests`: `CardInfoBoxKind_Values`, `InfoValueTone_Values`, `ChartDataKind_Values` (Z. 121–143)
- [x] bUnit: `GenericCardPageRowsTests` (3 Tests: Rows/Icons/InfoText, Hint-Zeile, Fallback), `CardInfoBoxesTests` (5 Tests: Kind-Rendering, Menü-Aktionen, deaktivierte Aktionen, Backdrop-Click-Close `..._SymbolMenu_ClosesOnBackdropClick`, Upload-Callback), `AggregateBarChartTests` (2 Tests: MultiSeries Legende/Totals, SingleSeries ohne), `StandardSymbolPickerPanelTests` (3 Tests: Katalog-Raster, Pick→`OnPickAsync`+Overlay-Close, Close bei Exception)
- [x] `AttachmentsControllerTests.DownloadAsync_ShouldServe_CatalogSymbol_FromWebRoot` (Z. 604, `PhysicalFileResult` + Service-non-Touch-Verifizierung) + `..._ShouldReturn_NotFound_WhenCatalogAssetMissing` (Z. 632)
- [x] E2E `AccountCardUxPlaywrightTests` (neu): alle 8 geplanten Pflicht-Tests (`AccountCard_ShowsEnrichedLayout` inkl. Mobile-Wrap-Assertion, `..._TypeChangeToCreditCard_ConfirmsAndPersists`, `..._Cancel_SkipsSave`, `..._TypeChangeToSavings_NoConfirmation`, `..._StandardSymbol_AssignsCatalogId` inkl. geometrischer Assertion, `..._SymbolMenu_ViewAndUpload` inkl. Overlay-Geometrie + Upload, `..._New_NoInfoBoxes_SavesType`, `..._NoPostings_ShowsDefinedEmptyStates`) + Regressionstest `OtherCards_And_HomePage_UnaffectedByCardRedesign` (Z. 410: Kontaktkarte ohne `card-row-cell`/`card-infobox`, `.kpi-grid` auf Home) — Task 59 geschlossen
- [x] `CollectionAccountPlaywrightTests` und `LinkedActionsEffectiveValuePlaywrightTests` an das neue Zeilenmarkup angepasst (`td.card-row-cell`-Selektoren, Flat-Layout-Fallback)
- [x] Build: `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E` kompilieren fehlerfrei (nur vorhandene NU1510-Warnungen)

## Hinweise

- **Namensabweichungen (funktional gleichwertig):** `StandardSymbolPickerPanel.OnPickAsync` statt `OnSelected` (und kein `Entries`-Parameter — das Panel iteriert direkt `StandardSymbolCatalog.Entries`); `AggregateBarChartViewModel.TotalTitleResourceKeys` statt `TotalDefinitions`; MCP-Testnamen `Manage_UpdateType_*`/`Accounts_Update_PassesTypeAndConfirm` statt `Update_RuleBoundTypeChange_*`/`McpAccountsManage_Update_PassesTypeAndConfirm` (alle Szenarien abgedeckt).
- **`Err_AccountTypeChangeRequiresConfirmation` ohne resx-Key:** Der Code ist ein reiner Wire-Vertrag (Server→API/MCP); `SetError` fällt bei fehlendem resx-Eintrag auf die Server-Meldung zurück. Über die UI unerreichbar (Bestätigungsdialog sendet das Flag immer) — nur für direkte API-/MCP-Aufrufer relevant; vom Plan nicht als resx-Key gefordert.
- **`test-results.md` inkrementell veraltet:** Zeile 111 behauptet noch „kein dedizierter bUnit-Test" für `StandardSymbolPickerPanel.razor` — `StandardSymbolPickerPanelTests` (3 Tests) wurde in Iteration 2 ergänzt; ebenso ist die `AttachmentsController`-Coverage durch die neuen Katalogtests höher als dokumentiert. Nur Dokumentationsstand, keine Implementierungslücke.
- **`McpWriteAudit.DiscardStaged`:** `.ToList()`-Snapshot (Z. 80) — nicht im Plan, aber notwendige Folgekorrektur des Audit-Pfads (aus review.1 übernommen).
- **`HomeKpiGrid`** ist unverändert (`AggregateBarChartViewModel`-Defaults bleiben `SingleSeries`); die übrigen Card-ViewModels nutzen weiterhin das flache `Fields`-Rendering — durch `OtherCards_And_HomePage_UnaffectedByCardRedesign` zusätzlich e2e-abgesichert.
- **Keine Migration/Backup-Änderung nötig:** `AccountBackupDto` enthält `Type`/`SymbolAttachmentId` bereits; Katalog-GUIDs nutzen das bestehende Feld.
