# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Verifikation der Befunde aus review-code.1.md

Alle 11 Befunde des ersten Reviews sind behoben und verifiziert:

1. **`Enum.IsDefined`-Guard** — `AccountService.cs:128-131` wirft `ArgumentException` vor jeder weiteren Validierung; Test `UpdateAsync_ShouldReject_UndefinedAccountType` vorhanden.
2. **Geteilte Fehlercode-Konstante** — `RuleBoundAccountTypes.TypeChangeRequiresConfirmationErrorCode` (`RuleBoundAccountTypes.cs:25`), verwendet in `AccountService.cs:141` und `AccountsController.cs:219-222`.
3. **Fehlerpfad Symbol-Upload** — `CardInfoBoxes.razor:130-140` ruft `OnUploadFailedAsync`; `BankAccountCardViewModel.cs:286-303` setzt `SetError("Err_Symbol_UploadFailed", ...)`; `AssignNewSymbolAsync` (Z. 788-794) setzt `Err_Symbol_AssignFailed`. Resx-Keys in de+en vorhanden.
4. **effType-Scope-Prüfung** — `FmAccountsManageTool.cs:164-171` evaluiert den Record-Scope zusätzlich gegen den Zieltyp; Unit-Test `Accounts_Update_DeniesTypeChange_IntoUnscopedAccountType` belegt die Verweigerung.
5. **`GroupByMonth`-Deduplikation** — `PostingTimeSeriesService.cs:256-265`, gemeinsame `IQueryable`-Projektion (`MonthlySplitRow`) für Serie und Summen.
6. **YTD-Obergrenze** — `PostingTimeSeriesService.cs:227-231` filtert `BookingDate <= now`; Test `GetMonthlySplitAsync_ShouldExcludeFuturePostings_FromSummaries` belegt sowohl Ausschluss aus den Summen als auch Verbleib in der Punkteserie.
7. **`Legend`/`Totals`-Reset** — `AggregateBarChartViewModel.cs:184-187` leert beide vor jedem Lauf.
8. **Zusammengeführte `.bar-row`-Blöcke** — `AggregateBarChart.razor:68-107` rendert beide Halbzeilen über eine gemeinsame Schleife.
9. **`changedFields`-Assertionen** — `McpAccountsManageTypeChangeTests.cs:109-110,153-154` (Integration) und `Accounts_Update_PassesTypeAndConfirm` (`McpMasterDataWriteToolsTests.cs`, inkl. `staged().Changes`-Assertion).
10. **Katalog-Unit-Tests** — `AttachmentsControllerTests.cs:604-643` nutzt `env.WebRootPath` (Temp-Verzeichnis, Seeding + `Times.Never`-Verifikation des Services).
11. **Ribbon-Save statt Reflection** — `AccountDetailViewModelTests.cs` `InvokeSaveAsync` über `FindRibbonAction`; Reflection-Using entfernt.
12. **`CurrentUICulture`** — `BankAccountCardViewModel.cs:203` verwendet durchgehend `CurrentUICulture` für die Infobox-Formatierung.

## Befunde

### PostingTimeSeriesServiceTests.cs (PostingTimeSeriesServiceTests)

- **Randfälle — datumsabhängig flaky:** `GetMonthlySplitAsync_ShouldReturnNullPreviousMonth_WhenNoData` (Z. 275) seedet die Current-Month-Buchung mit `monthStart.AddDays(1)`. Läuft der Test am 1. eines Monats, ist der 2. in der Zukunft und wird durch die neue `BookingDate <= now`-Obergrenze (`PostingTimeSeriesService.cs:230`) aus den Summen ausgeschlossen — `CurrentMonthIncome` ist dann `0` statt `42` und der Test schlägt fehl. Der Geschwistertest `GetMonthlySplitAsync_ShouldSplitBySign_AndComputeMonthAndYtd` vermeidet exakt diese Falle kommentiert (Z. 197-200) und seedet mit `now`.

  Empfehlung: Die Current-Month-Buchung auf `now` datieren (analog Z. 204-206) statt `monthStart.AddDays(1)`.

### ApiClientAccountAggregateSplitTests.cs (ApiClientAccountAggregateSplitTests)

- **Randfälle — datums-/uhrzeitabhängig flaky:** `Split_ReturnsMonthlySeriesAndTotals` (Z. 85) seedet die Current-Month-Buchungen auf `new DateTime(now.Year, now.Month, Math.Min(now.Day, 15), 12, 0, 0)` — an den Tagen 1–14 vor 12:00 UTC liegt der Buchungszeitpunkt in der Zukunft, wird von der `<= now`-Obergrenze ausgeschlossen und `CurrentMonthIncome`/`CurrentMonthExpense` (Z. 100-101) schlagen fehl.

  Empfehlung: Auf `now` (oder einen Zeitpunkt ≤ `now`, z. B. `now.AddHours(-1)`) datieren.

### AccountUpdateRequest.cs / AccountsController.cs (UpdateAsync)

- **Fehlerbehandlung — geänderte Semantik bei fehlendem `type`-Feld (niedrig):** `AccountUpdateRequest.Type` ist nicht-nullable; ein REST-Client, der `type` im PUT-Body weglässt, deserialisiert zu `Giro`. Bisher wurde `req.Type` serverseitig ignoriert — jetzt wird es angewendet, sodass ein veralteter/unvollständiger Client einen `Savings`-Datensatz still auf `Giro` zurücksetzt (ungebundene Richtung, keine Bestätigung nötig). Für rule-bound Fälle greift der Guard, für ungebundene nicht.

  Empfehlung: Entweder als akzeptierte Full-PUT-Semantik in der XML-Doku des Request-Records/`UpdateAsync` festhalten (derzeit implizit), oder den Dienst nur bei explizit gesendetem `type` anwenden lassen (z. B. `AccountType?` im Request).

## Geprüfte Dateien

Liste aller geprüften Dateien:
- `FinanceManager.Application/Accounts/IAccountService.cs`
- `FinanceManager.Application/Reports/IPostingTimeSeriesService.cs`
- `FinanceManager.Domain/Accounts/Account.cs`
- `FinanceManager.Infrastructure/Accounts/AccountService.cs`
- `FinanceManager.Infrastructure/Reports/PostingTimeSeriesService.cs`
- `FinanceManager.Shared/ApiClient.Accounts.cs`
- `FinanceManager.Shared/Dtos/Accounts/AccountUpdateRequest.cs`
- `FinanceManager.Shared/Dtos/Accounts/RuleBoundAccountTypes.cs`
- `FinanceManager.Shared/Dtos/Common/AggregateSplitPointDto.cs`
- `FinanceManager.Shared/Dtos/Common/AggregateSplitSeriesDto.cs`
- `FinanceManager.Shared/IApiClient.cs`
- `FinanceManager.Shared/StandardSymbolCatalog.cs`
- `FinanceManager.Shared/StandardSymbolEntry.cs`
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor`
- `FinanceManager.Web/Components/Shared/AggregateBarChart.razor`
- `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor`
- `FinanceManager.Web/Components/Shared/OverlayHost.razor` (Kontextprüfung)
- `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor`
- `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor`
- `FinanceManager.Web/Controllers/AccountsController.cs`
- `FinanceManager.Web/Controllers/AttachmentsController.cs`
- `FinanceManager.Web/Controllers/PostingsController.cs`
- `FinanceManager.Web/FinanceManager.Web.csproj`
- `FinanceManager.Web/Mcp/McpWriteAudit.cs`
- `FinanceManager.Web/Mcp/Tools/FmAccountsManageTool.cs`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`
- `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs`
- `FinanceManager.Web/ViewModels/Common/ChartContract.cs`
- `FinanceManager.Web/ViewModels/Common/ListRendering.cs`
- `FinanceManager.Web/wwwroot/css/app.AggregateBarChart.css`
- `FinanceManager.Web/wwwroot/icons/symbols/*.svg` (6 Assets)
- `FinanceManager.Tests/Accounts/AccountServiceTests.cs`
- `FinanceManager.Tests/Accounts/AccountServiceTests_CollectionAccount.cs`
- `FinanceManager.Tests/Accounts/RuleBoundAccountTypesTests.cs`
- `FinanceManager.Tests/Common/EnumCoverageTests.cs`
- `FinanceManager.Tests/Components/AggregateBarChartTests.cs`
- `FinanceManager.Tests/Components/CardInfoBoxesTests.cs`
- `FinanceManager.Tests/Components/GenericCardPageRowsTests.cs`
- `FinanceManager.Tests/Components/StandardSymbolPickerPanelTests.cs`
- `FinanceManager.Tests/Controllers/AttachmentsControllerTests.cs`
- `FinanceManager.Tests/Mcp/McpMasterDataWriteToolsTests.cs`
- `FinanceManager.Tests/Reports/PostingTimeSeriesServiceTests.cs`
- `FinanceManager.Tests/TestHelpers/StubAccountService.cs`
- `FinanceManager.Tests/ViewModels/AccountDetailViewModelTests.cs`
- `FinanceManager.Tests.E2E/Tests/Accounts/AccountCardUxPlaywrightTests.cs`
- `FinanceManager.Tests.E2E/Tests/Accounts/CollectionAccountPlaywrightTests.cs`
- `FinanceManager.Tests.E2E/Tests/Navigation/LinkedActionsEffectiveValuePlaywrightTests.cs`
- `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountAggregateSplitTests.cs`
- `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountsTypeChangeTests.cs`
- `FinanceManager.Tests.Integration/ApiClient/ApiClientAttachmentsStandardSymbolTests.cs`
- `FinanceManager.Tests.Integration/McpAccountsManageTypeChangeTests.cs`
- `Docs/development.md`
