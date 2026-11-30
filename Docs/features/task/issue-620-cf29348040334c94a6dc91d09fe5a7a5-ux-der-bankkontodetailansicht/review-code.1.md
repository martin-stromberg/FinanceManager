# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### AccountService.cs (AccountService)

- **Fehlerbehandlung — fehlende Validierung von Eingaben:** `UpdateAsync` (Z. 124–165) wendet `type` jetzt über `account.SetType(type)` an, prüft aber nicht `Enum.IsDefined(type)`. `AccountType` hat keinen `JsonConverter` und `ProgramExtensions` registriert keinen `JsonStringEnumConverter`, daher deserialisiert `PUT /api/accounts/{id}` numerische Nicht-Member (z. B. `"type": 42`) fehlerfrei. Bisher war der Typ im Update-Pfad unveränderbar — die neue Eingabefläche erlaubt, undefinierte `AccountType`-Werte persistent zu speichern (MCP-Validierung via `McpToolArguments.OptionalEnum` prüft `Enum.IsDefined`, REST nicht).

  Empfehlung: `Enum.IsDefined`-Guard in `AccountService.UpdateAsync` (oder in der Domain-Methode `Account.SetType`) ergänzen und als `ArgumentException` zurückgeben.

- **Kopplung — hardcodierter Wert über Schichtgrenze:** Der Fehlercode `"Err_AccountTypeChangeRequiresConfirmation"` ist als Stringliteral sowohl im `throw` in `AccountService.cs:137` als auch im `catch`-Filter `ex.Message == "..."` in `AccountsController.cs:219` kodiert. Eine Änderung der Message im Service macht den Filter still wirkungslos — der Fehler landet dann im generischen `catch` und wird HTTP 500 statt 400.

  Empfehlung: Geteilte Konstante (z. B. an `RuleBoundAccountTypes` oder einem Error-Codes-Typ in `FinanceManager.Shared`) oder eine dedizierte Exception verwenden, statt per Message-String zu filtern.

### CardInfoBoxes.razor / BankAccountCardViewModel.cs

- **Fehlerbehandlung — still geschluckte Exceptions:** `CardInfoBoxes.razor` `OnSymbolFileAsync` (Z. 116–130) fängt `catch (Exception)` und schreibt nur `Debug.WriteLine` — z. B. schlägt `file.OpenReadStream(maxAllowedSize: 10MB)` bei Dateien > 10 MB fehl, ohne dass die Anwenderin eine Rückmeldung sieht. Ebenso verwirft der `OnUploadAsync`-Callback im ViewModel (`BankAccountCardViewModel.cs:284–287`) den `Guid?`-Rückgabewert von `ValidateSymbolAsync`, das intern ebenfalls alle Fehler schluckt und `null` liefert. Upload-Ablehnungen (Größe, MIME-Policy, Serverfehler) sind damit in der UI unsichtbar.

  Empfehlung: Fehler im Upload-Pfad an die Oberfläche melden (z. B. `SetError` auf dem ViewModel oder Fehler-Overlay), statt sie in `catch`-Blöcken zu verschlucken.

### FmAccountsManageTool.cs (FmAccountsManageHandler)

- **Fehlerbehandlung — Validierung gegen alten statt effektiven Zustand:** In `UpdateAsync` (Z. 152–154) wird `RequireRecordWritableAsync` mit `AccountTypeValue = (short)existing.Type` geprüft, bevor `effType` (Z. 159–162) ausgewertet wird. Bei einem record-level Scope, der die Kontotyp-Dimension bindet (z. B. „nur Giro"), kann ein Token mit Giro-Scope den Typ auf CreditCard/Savings ändern und den Datensatz damit aus seinem erlaubten Scope heraus verschieben — die Zieltyp-Berechtigung wird nie geprüft.

  Empfehlung: Bei `effType != existing.Type` den Record-Scope zusätzlich gegen `effType` evaluieren.

### PostingTimeSeriesService.cs (PostingTimeSeriesService)

- **Doppelter Code — identische Aggregationsprojektion:** Der `GroupBy`/`Select`-Block (Jahr/Monat, `Income = Sum(Amount>0)`, `Expense = Sum(Amount<0)`) ist in `GetMonthlySplitAsync` zweimal nahezu identisch ausprogrammiert (Z. 209–221 für die Serie, Z. 235–245 für die Summengruppen).

  Empfehlung: Die Monats-Aggregationsprojektion in eine gemeinsame private Methode auslagern (z. B. auf ein internes Record projizieren), damit die Split-Semantik nur einmal definiert ist.

- **Randfälle — fehlende Obergrenze gegen Doku-Vertrag:** Die Summenabfrage filtert nur `BookingDate >= summaryMin` (Z. 236) ohne Obergrenze. `AggregateSplitSeriesDto.YearToDate*` ist dokumentiert als „up to and including today" (`AggregateSplitSeriesDto.cs:12–13`), zukünftig datierte Buchungen des laufenden Kalenderjahres fließen aber in YTD (und aktuellen Monat) ein.

  Empfehlung: Entweder die Buchungen auf `<= now` begrenzen oder die DTO-/Interface-Doku an die tatsächliche Semantik (ganzes Kalenderjahr inkl. Zukunft) anpassen.

### AggregateBarChartViewModel.cs (AggregateBarChartViewModel)

- **Fehlerbehandlung — inkonsistenter Zustand im Fehlerpfad:** `LoadAsync` (Z. 204–212) und `LoadMultiSeriesAsync` (Z. 229–234) setzen im Fehler-/Leerfall nur `Data` und `MultipleYears` zurück; `Legend` und `Totals` behalten die Werte der letzten erfolgreichen Ladung. Ein fehlgeschlagener Reload rendert dann „No data"-Balkenbereich mit veralteter Legende und veralteten Summenwerten.

  Empfehlung: `Legend`/`Totals` auf denselben Pfaden wie `Data` zurücksetzen (oder nur bei erfolgreichem Multi-Load neu setzen und im Fehlerfall leeren).

### AggregateBarChart.razor

- **Doppelter Code — nahezu identisches Cell-Markup:** Die `.bar-cell`-Blöcke in `.bar-row pos` (Z. 69–95) und `.bar-row neg` (Z. 102–128) unterscheiden sich nur in Vorzeichenprüfung (`v > 0`/`v < 0`), Höhenformel (`v * scale`/`-v * scale`) und CSS-Klasse (`bar-pos`/`bar-neg`) — ca. 30 Zeilen dupliziertes Markup für Single- und Multi-Pfad.

  Empfehlung: Das Cell-Rendering in ein `RenderFragment` oder eine Hilfsmethode auslagern (Parameter: Vorzeichenrichtung/Klasse).

### McpAccountsManageTypeChangeTests.cs / McpMasterDataWriteToolsTests.cs

- **Testqualität — fehlende Assertion des Audit-Feldes:** Die neuen Integrations-Tests (`McpAccountsManageTypeChangeTests`, Z. 98–152) assertieren `structuredContent.applied` und `account.accountType`, aber nicht `structuredContent.changedFields` — ein fehlender `AccountType`-Eintrag in der `McpAuditFieldChange`-Liste (`FmAccountsManageTool.cs:187`) würde unbemerkt bleiben. Ebenso fehlt ein Mock-basierter Unit-Test, der die Durchreichung von `accountType` + `confirmAccountTypeChange` an `IAccountService.UpdateAsync` assertiert (die bestehenden Update-Tests fixieren lediglich die neue Mock-Signatur).

  Empfehlung: `changedFields` in den Integrations-Tests auf Enthaltensein von `"AccountType"` prüfen und/oder einen `McpMasterDataWriteToolsTests`-Fall ergänzen, der `UpdateAsync` mit dem neuen Typ und `confirmRuleBoundTypeChange: true` verifiziert sowie `staged().Changes` auf das `AccountType`-Feld assertiert.

### AttachmentsControllerTests.cs

- **Testqualität — ungenutzte Test-Infrastruktur:** `TestWebHostEnvironment` (Z. 53–62) wurde angelegt und als `env` aus `Create()` zurückgegeben (Z. 96–104), aber kein Unit-Test verwendet `env` — sämtliche Aufrufe destrukturieren es weg (`_, _, _, _, _`). Der Katalog-Short-Circuit in `AttachmentsController.DownloadAsync` ist damit nur integration-getestet; der Mock-Pfad (Datei existiert → `PhysicalFile`, Datei fehlt → `NotFound`, Content-Type-Mapping) hat keine Unit-Abdeckung.

  Empfehlung: Entweder einen Unit-Test ergänzen, der `env.WebRootPath` auf ein Temp-Verzeichnis mit geseedeter Katalog-Datei zeigt und die Short-Circuit-Auflösung prüft, oder die ungenutzte `env`-Rückgabe entfernen.

### AccountDetailViewModelTests.cs

- **Testqualität — Test gegen Implementierungsdetail:** `InvokeSavePendingAsync` (Z. 62–67) ruft die private Methode `SavePendingAsync` per Reflection auf. Umbenennung/Umstrukturierung bricht den Test, obwohl das fachliche Verhalten über die öffentliche Oberfläche (Ribbon-Aktion `Save` in `GetRibbonRegisterDefinition`, für die die Datei bereits den `FindRibbonAction`-Helper besitzt) erreichbar ist.

  Empfehlung: Den Speicherpfad über die Ribbon-Aktion `Save` aufrufen statt per Reflection.

### BankAccountCardViewModel.cs (BankAccountCardViewModel)

- **Namenskonventionen/Einheitlichkeit — Kultur-Inkonsistenz:** `BuildInfoBoxes` (Z. 203–255) formatiert Monatsnamen, Währungsbeträge und Prozente mit `CultureInfo.CurrentCulture`, während die resx-Texte über den Localizer der `CurrentUICulture` folgen und `AggregateBarChartViewModel.LoadMultiSeriesAsync` durchgehend `CurrentUICulture` verwendet. Bei abweichenden Kulturen entsteht gemischtsprachige Ausgabe (z. B. deutscher Label-Text mit englischem Monatsnamen).

  Empfehlung: Einheitlich `CultureInfo.CurrentUICulture` für die Infobox-Formatierung verwenden.

## Geprüfte Dateien

Liste aller geprüften Dateien:
- `FinanceManager.Application/Accounts/IAccountService.cs`
- `FinanceManager.Application/Reports/IPostingTimeSeriesService.cs`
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
- `FinanceManager.Tests/Controllers/AttachmentsControllerTests.cs`
- `FinanceManager.Tests/Mcp/McpMasterDataWriteToolsTests.cs`
- `FinanceManager.Tests/Reports/PostingTimeSeriesServiceTests.cs`
- `FinanceManager.Tests/TestHelpers/StubAccountService.cs`
- `FinanceManager.Tests/ViewModels/AccountDetailViewModelTests.cs`
- `FinanceManager.Tests.E2E/Tests/Accounts/AccountCardUxPlaywrightTests.cs`
- `FinanceManager.Tests.E2E/Tests/Accounts/CollectionAccountPlaywrightTests.cs`
- `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountAggregateSplitTests.cs`
- `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountsTypeChangeTests.cs`
- `FinanceManager.Tests.Integration/ApiClient/ApiClientAttachmentsStandardSymbolTests.cs`
- `FinanceManager.Tests.Integration/McpAccountsManageTypeChangeTests.cs`
