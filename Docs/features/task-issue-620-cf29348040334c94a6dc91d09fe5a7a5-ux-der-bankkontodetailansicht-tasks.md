# Tasks: UX der Bankkontodetailansicht (Issue #620)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Datenmodell/Shared | `RuleBoundAccountTypes` in `FinanceManager.Shared/Dtos/Accounts/` anlegen (`All`, `IsRuleBound(AccountType)`, `{ CreditCard }`) | Offen | — |
| 2 | Datenmodell/Shared | `AggregateSplitPointDto` (PeriodStart, Income ≥ 0, Expense ≤ 0) in `FinanceManager.Shared/Dtos/Common/` anlegen | Offen | — |
| 3 | Datenmodell/Shared | `AggregateSplitSeriesDto` (Points, CurrentMonth*/PreviousMonth* nullable, YearToDate*, Year) anlegen | Offen | — |
| 4 | Datenmodell/Shared | `StandardSymbolCatalog` + `StandardSymbolEntry` anlegen (feste GUID↔Asset↔Titel-Key, XML-Doku zum benutzerübergreifenden Pool) | Offen | — |
| 5 | Datenmodell/Shared | `AccountUpdateRequest` um `ConfirmRuleBoundTypeChange` (bool, Default false, am Ende) erweitern | Offen | — |
| 6 | Datenmodell/Shared | `IApiClient.Accounts_GetAggregateSplitAsync` deklarieren und in `ApiClient.Accounts.cs` implementieren | Offen | — |
| 7 | Server | `IPostingTimeSeriesService.GetMonthlySplitAsync` deklarieren | Offen | — |
| 8 | Server | `PostingTimeSeriesService.GetMonthlySplitAsync` implementieren (Postings, BookingDate-Monat, Vorzeichensplit, lfd./Vormonat, YTD, Owner-Check) | Offen | — |
| 9 | Server | `PostingsController`: Endpunkt `GET api/accounts/{id}/aggregates/split` (take/maxYearsBack-Clamps, 404 bei Fremdbesitz) | Offen | — |
| 10 | Server | `IAccountService.UpdateAsync` um `type` + `confirmRuleBoundTypeChange` erweitern | Offen | — |
| 11 | Server | `AccountService.UpdateAsync`: Guard für regelgebundene Typwechsel + `Account.SetType` | Offen | — |
| 12 | Server | `AccountsController.UpdateAsync`: `req.Type`/`req.ConfirmRuleBoundTypeChange` durchreichen, `InvalidOperationException` → 400 `Err_AccountTypeChangeRequiresConfirmation` | Offen | — |
| 13 | Server | `AttachmentsController.DownloadAsync`: Katalog-GUID-Short-Circuit (statische Assets aus WebRoot, anonym möglich) | Offen | — |
| 14 | MCP | `FmAccountsManageDescriptor`: `accountType`-Text „änderbar" + neuer Parameter `confirmAccountTypeChange` im Schema | Offen | — |
| 15 | MCP | `FmAccountsManageHandler.UpdateAsync`: `accountType`/`confirmAccountTypeChange` lesen, durchreichen, Audit-Feld `AccountType` | Offen | — |
| 16 | Assets | `FinanceManager.Web/wwwroot/icons/symbols/` mit Katalog-Bilddateien anlegen | Offen | — |
| 17 | UI-Modelle | `CardRow` (1–2 `CardField`-Referenzen) in `ListRendering.cs` anlegen | Offen | — |
| 18 | UI-Modelle | `CardField` um `Icon` (Sprite-Id) und `InfoText` erweitern | Offen | — |
| 19 | UI-Modelle | `CardRecord` um optionale `Rows` erweitern | Offen | — |
| 20 | UI-Modelle | `CardInfoBoxKind`-Enum (`KeyValue`, `Symbol`) anlegen | Offen | — |
| 21 | UI-Modelle | `InfoValueTone`-Enum (`Neutral`, `Positive`, `Negative`) anlegen | Offen | — |
| 22 | UI-Modelle | `InfoBoxEntry`-Record anlegen | Offen | — |
| 23 | UI-Modelle | `CardInfoBox` (abstrakt, `Kind`, `TitleResourceKey`), `KeyValueInfoBox`, `SymbolInfoBox` (Flags + Callbacks) anlegen | Offen | — |
| 24 | UI-Modelle | `ChartDataKind`-Enum (`SingleSeries`, `MultiSeries`), `ChartLegendItem`, `ChartTotalItem` anlegen | Offen | — |
| 25 | UI-Diagramm | `AggregateBarChartViewModel`: `DataKind`, `Legend`, `Totals`, `TimeSeriesPoint.Amounts`/`ShortLabel`/`LongText`, `LoadAsync`-Multi-Pfad (Split-Response) | Offen | — |
| 26 | UI-Diagramm | `AggregateBarChart.razor`: Multi-Rendering (pos/neg-Serien), Legendenzeile, Summenwert-Zeile, `LongText`-Tooltip, `ShortLabel` | Offen | — |
| 27 | UI-Rendering | `BaseCardViewModel`: `InfoBoxes`-Property | Offen | — |
| 28 | UI-Rendering | `GenericCardPage.razor`: `Rows`-Rendering mit Icon/`InfoText`, Fallback auf `Fields`-Tabelle | Offen | — |
| 29 | UI-Rendering | `CardPage.razor`: Flex-Layout `GenericCardPage` + `CardInfoBoxes`-Seitenspalte (wrap → untereinander) | Offen | — |
| 30 | UI-Rendering | `CardInfoBoxes.razor` neu: `Kind`-Switch-Rendering, Symbol-Popover-Menü (Anzeigen/Hochladen/Standard), `InputFile` | Offen | — |
| 31 | UI-Rendering | `SymbolPreviewPanel.razor` neu (Overlay, großes Bild, relative URL) | Offen | — |
| 32 | UI-Rendering | `StandardSymbolPickerPanel.razor` neu (Katalog-Raster, `OnSelected`-Callback) | Offen | — |
| 33 | ViewModel | `BankAccountCardViewModel`: `AccountType`-Feld immer editierbar + `InfoText` bei regelgebundenem Typ | Offen | — |
| 34 | ViewModel | `BankAccountCardViewModel`: `Rows` mit Icons/Zusatztexten aufbauen; `Card_Caption_Account_Symbol`-Feld entfernen | Offen | — |
| 35 | ViewModel | `BankAccountCardViewModel`: `InfoBoxes` befüllen (Kennzahl aus Split-Daten + Saldo; Symbol-Box nur Bestandskonto, Callbacks verdrahten) | Offen | — |
| 36 | ViewModel | `BankAccountCardViewModel`: `ChartViewModel` auf `MultiSeries`, `HideIntervalSelector`, `take = 36`, Split-Endpunkt | Offen | — |
| 37 | ViewModel | `BankAccountCardViewModel.SavePendingAsync`: Typwechsel-Prüfung + `ConfirmAsync` (fallbezogene Keys) + `ConfirmRuleBoundTypeChange` im Request | Offen | — |
| 38 | Ressourcen | Neue Texte in `Pages.resx`, `Pages.de.resx`, `Pages.en.resx` (Infobox-/Menü-/Dialog-/Diagrammtitel) | Offen | — |
| 39 | Ressourcen | `AggregateBarChart`-resx um Legenden-/Summen-Texte ergänzen (falls dort gehalten) | Offen | — |
| 40 | Doku | `Docs/development.md`: Abschnitt Standard-Symbolkatalog (benutzerübergreifender Pool, AGENT.md) | Offen | — |
| 41 | Tests | `EnumCoverageTests`: `CardInfoBoxKind`, `InfoValueTone`, `ChartDataKind` ergänzen | Offen | — |
| 42 | Tests | `StubAccountService`: `UpdateAsync`-Signatur nachziehen | Offen | — |
| 43 | Tests | `AccountServiceTests`: Signatur anpassen + Typwechsel-Tests (unbound ok, regelgebunden ohne Flag → Exception, mit Flag ok) | Offen | — |
| 44 | Tests | `McpMasterDataWriteToolsTests`: Mock-Signatur + Typwechsel-Durchreichungstest | Offen | — |
| 45 | Tests | `AccountDetailViewModelTests`: Symbol-Feld-Entfernung/Type-editierbar anpassen + neue Tests (Confirmation je Richtung, Abbruch, `InfoBoxes`, `Rows`, Kennzahl-Randfälle) | Offen | — |
| 46 | Tests | `PostingTimeSeriesServiceTests`: `GetMonthlySplitAsync` (Split, lfd./Vormonat, YTD, null-Vormonat, Fremdbesitz) | Offen | — |
| 47 | Tests | Integrationstests: Split-Endpunkt (200/404) und PUT-Typwechsel (mit/ohne Flag, 400-Code) | Offen | — |
| 48 | Tests | Integrationstest/Unit: `AttachmentsController` liefert Katalog-GUID-Asset | Offen | — |
| 49 | Tests | bUnit: `GenericCardPage` Rows/Icons/`InfoText`; `CardInfoBoxes` je `Kind` + Menü-Flags; `AggregateBarChart` Multi (Legende, 2 Balken, Totals) | Offen | — |
| 50 | Tests | `RuleBoundAccountTypesTests` neu | Offen | — |
| 51 | E2E | `AccountCardUxPlaywrightTests` neu: `AccountCard_ShowsEnrichedLayout` (Panel, Infoboxen, Diagramm mit Legende/Totals) | Offen | — |
| 52 | E2E | `AccountCard_TypeChangeToCreditCard_ConfirmsAndPersists` + `_Cancel_SkipsSave` + `_TypeChangeToSavings_NoConfirmation` | Offen | — |
| 53 | E2E | `AccountCard_StandardSymbol_AssignsCatalogId` + `AccountCard_SymbolMenu_ViewAndUpload` (geometrische Assertions) | Offen | — |
| 54 | E2E | `AccountCard_New_NoInfoBoxes_SavesType` | Offen | — |
| 55 | E2E | API-Nachweis: PUT Typwechsel ohne `ConfirmRuleBoundTypeChange` → 400 `Err_AccountTypeChangeRequiresConfirmation` (oder Integrationstest) | Offen | — |
| 56 | Tests | `McpAccountsManageTypeChangeTests` neu (`FinanceManager.Tests.Integration`, `McpIntegrationTestBase`): echte `tools/call`-Aufrufe — Typwechsel mit `confirmAccountTypeChange` ok, von/zu `CreditCard` ohne Flag → `isError`/`Err_Mcp_InvalidArguments` (+ DB-Nachprüfung Typ unverändert), ungebundener Wechsel ohne Flag ok | Offen | — |
| 57 | E2E | `AccountCardUxPlaywrightTests.AccountCard_NoPostings_ShowsDefinedEmptyStates` (Konto via `CreateAccountWithBalanceAsync` ohne `SeededPosting`: Kennzahl-Box-Leerzustand + `nodata`-Chart) | Offen | — |
