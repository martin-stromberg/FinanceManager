# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Verifikation der Befunde aus review-code.2.md

Alle 3 Befunde des zweiten Reviews sind behoben und verifiziert:

1. **`PostingTimeSeriesServiceTests` Flaky-Seed** — `GetMonthlySplitAsync_ShouldReturnNullPreviousMonth_WhenNoData` seedet die Current-Month-Buchung jetzt mit `now` statt `monthStart.AddDays(1)` (`PostingTimeSeriesServiceTests.cs:277`, inkl. erklärendem Kommentar Z. 275-276). Der Geschwistertest verwendet ebenfalls `now` (Z. 216-218).
2. **`ApiClientAccountAggregateSplitTests` Flaky-Seed** — `Split_ReturnsMonthlySeriesAndTotals` seedet Current-Month-Buchungen mit `now` statt `Math.Min(now.Day, 15)` zur festen Uhrzeit (`ApiClientAccountAggregateSplitTests.cs:84-91`, inkl. Kommentar); die YTD-Erwartung berücksichtigt den Januar-Grenzfall korrekt (Z. 108-111).
3. **`AccountUpdateRequest.Type` → `AccountType?`** — konsistent durchgezogen: DTO (`AccountUpdateRequest.cs:22`), `IAccountService.UpdateAsync`/`AccountService.UpdateAsync` (`IAccountService.cs:39`, `AccountService.cs:124`), `AccountsController` reicht `req.Type` direkt durch (`AccountsController.cs:205`), `FmAccountsManageTool` merged `effType` aus `existing.Type` (`FmAccountsManageTool.cs:159-162,212`), `StubAccountService`-Signatur nachgezogen, `Enum.IsDefined`-Guard nur bei `HasValue` (`AccountService.cs:128`). Abgedeckt durch `UpdateAsync_ShouldKeepType_WhenTypeIsNull` (Unit) und `Update_WithoutTypeField_KeepsStoredType` (Integration).

## Stichproben-Verifikation der 11 Befunde aus review-code.1.md

Sämtliche in Runde 2 als behoben markierten Punkte wurden erneut gegengeprüft und sind weiterhin korrekt: `Enum.IsDefined`-Guard, `RuleBoundAccountTypes.TypeChangeRequiresConfirmationErrorCode` geteilt (Service `AccountService.cs:141` ↔ Controller `AccountsController.cs:219-222`), Upload-Fehlerpfad (`OnUploadFailedAsync` + `SetError("Err_Symbol_UploadFailed"/"Err_Symbol_AssignFailed")` inkl. resx de+en), effType-Scope-Prüfung (`FmAccountsManageTool.cs:164-171` + Test `Accounts_Update_DeniesTypeChange_IntoUnscopedAccountType`), deduplizierte `GroupByMonth`-Projektion (`PostingTimeSeriesService.cs:256-265`), `BookingDate <= now`-Obergrenze (Z. 230), `Legend`/`Totals`-Reset (`AggregateBarChartViewModel.cs:186-187`), zusammengeführte `.bar-row`-Schleife (`AggregateBarChart.razor:68-107`), `changedFields`-Assertionen, Katalog-Unit-Tests mit `TestWebHostEnvironment`, Ribbon-Save statt Reflection (`AccountDetailViewModelTests.InvokeSaveAsync`), `CurrentUICulture` in `BuildInfoBoxes` (Z. 203).

## Zusätzlich geprüfte Punkte des Abschluss-Reviews

- **`ConfirmationRequest.MessageArgs` + `ConfirmDialog.razor`** — `Localizer[key, args]`-Formatierung sicher: Args sind bereits lokalisierte Typnamen (kein Markup, Razor-HTML-Encoding), Platzhalter `{0}`/`{1}` in de + en (+ neutral) identisch, `MessageArgs` optional mit Default → rückwärtskompatibel.
- **`KeyValueInfoBox.MainValueLabel` / `decimal?`-Leerzustände** — Label wird gerendert (`CardInfoBoxes.razor:17-19`); `currentNet`/`previousNet` als `decimal?` liefern definierte „–“-Leerzustände (`BankAccountCardViewModel.cs:200-263`); `split == null` erzeugt „keine Angabe“ statt „0,00 €".
- **Upload-Button-Pattern** — Button + transparenter `InputFile`-Overlay identisch zum Ribbon-Muster (`CardInfoBoxes.razor:76-80`, `FileOverlayInputStyle` Z. 104).
- **Test-Seeds** — keine zukunftsdatierten Buchungen mehr (`AccountCardUxPlaywrightTests.cs:41-43` verwendet `now`).
- **Sicherheit/Regeln** — Owner-Filter serverseitig (`IsOwnedAsync`, `_current.UserId`), Katalog-Short-Circuit auf fixe Allowlist-GUIDs (kein Path-Traversal möglich, `AssetPath` hartkodiert), resx-Parität de/en/neutral verifiziert (27 Keys), keine root-absoluten Pfade in geänderten razor-Dateien, `EnumCoverageTests` deckt `CardInfoBoxKind`/`InfoValueTone`/`ChartDataKind`, Rückwärtskompatibilität (`CardRecord.Rows` optional → Legacy-Layout, `InfoBoxes` Default leer, Regressionstest `OtherCards_And_HomePage_UnaffectedByCardRedesign`).
- **Build** — `FinanceManager.Web` und `FinanceManager.Tests` kompilieren fehlerfrei (nur präexistierende NU1510-Warnungen).

## Befunde

### test-results.md

- **Testqualität/Doku — veraltete Aussage:** Der Abschnitt „Fehlende Tests" behauptet, für `StandardSymbolPickerPanel.razor` existiere kein dedizierter bUnit-Test (Coverage-Tabelle: „0 % (nur E2E-abgedeckt)", Z. 102/111). Im Working Tree liegt jedoch `FinanceManager.Tests/Components/StandardSymbolPickerPanelTests.cs` mit drei bUnit-Tests vor — die Aussage und ggf. die Coverage-Zahlen sind veraltet.

  Empfehlung: Coverage-Abschnitt gegen den aktuellen Testbestand aktualisieren (bUnit-Abdeckung vermerken bzw. Metrik neu erheben).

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
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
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
- `FinanceManager.Web/Services/ConfirmationRequest.cs`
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
- `Docs/features/task/issue-620-cf29348040334c94a6dc91d09fe5a7a5-ux-der-bankkontodetailansicht/test-results.md`
