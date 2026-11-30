# Test-Ausgangszustand und Testinventar

Dokumentiert den Stand der Projekttests vor Beginn der Korrekturrunde (Design-Update zur Bankkontodetailansicht, Issue #620) sowie alle bestehenden Testklassen und Hilfsmethoden, die den betroffenen Bereich abdecken.

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 30.11.2026, 19:08–19:40 (lokale Zeit, UTC+1; TRX-Zeitstempel in UTC: 18:08–18:40 +00:00)
- Branch und Commit-ID: `task/issue-620-cf29348040334c94a6dc91d09fe5a7a5-ux-der-bankkontodetailansicht`, HEAD `3b654277af98c6275ff252231f2059c2e41f76af` ("fix: Overlay-Titel fuer Symbol-Vorschau und Standard-Symbol-Picker")
- Uncommittete Änderungen im getesteten Stand: ausschließlich der untracked Ordner `Docs/features/task/issue-620-…/` (Anforderungs-/Inventardokumente). Keine Änderungen an Produktivcode, Tests oder Konfiguration.
- Testumgebung und Runtime-/SDK-Versionen: Windows (lokale Dev-Maschine), .NET SDK `11.0.100` (weitere installierte SDKs: `10.0.404`), Target Framework `net10.0`, xUnit v3 `4.0.3` mit `xunit.runner.visualstudio` `3.1.5`, `Microsoft.NET.Test.Sdk` `18.12.0`; E2E über `Microsoft.Playwright` `1.65.1` (Chromium, Headless) gegen eine reale `FinanceManager.Web`-Instanz mit Wegwerf-SQLite-DB (`PlaywrightWebAppFixture`).
- Ermittelte Testsuiten und Quellen der Testbefehle: drei Testprojekte in `FinanceManager.sln` — `FinanceManager.Tests` (Unit/Komponenten, bUnit), `FinanceManager.Tests.Integration` (API/Integration, `WebApplicationFactory`), `FinanceManager.Tests.E2E` (Playwright). Testbefehle folgen dem projektüblichen `dotnet test <csproj>` mit xUnit-TRX-Reporter. Hinweis: `FinanceManager.Tests.Integration.ApiClient/` ist ein verwaister Ordner ohne `.csproj` (nicht in der Solution enthalten); die eigentliche Datei liegt unter `FinanceManager.Tests.Integration/ApiClient/`.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Unit | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename test-results-unit.trx` | Repo-Root | 0 | 2792 | 0 | 0 | [test-results-unit.trx](test-results/test-results-unit.trx) |
| Integration | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename test-results-integration.trx` | Repo-Root | 0 | 202 | 0 | 0 | [test-results-integration.trx](test-results/test-results-integration.trx) |
| E2E | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e.trx` | Repo-Root | 0 | 247 | 0 | 0 | [test-results-e2e.trx](test-results/test-results-e2e.trx), [e2e-run.log](test-results/e2e-run.log) |

E2E-Lauf: gesamte Suite (79 Testdateien, reale `FinanceManager.Web`-Instanz + Chromium Headless über `PlaywrightWebAppFixture`), Dauer 24m 11s. Exit-Code 0, `E2E_EXIT=0` im Log bestätigt.

### Nachgewiesene bestehende Testfehler

Keine. Alle drei Suiten waren im Ausgangslauf vollständig grün (0 Fehlschläge in 3241 ausgeführten Tests: 2792 Unit + 202 Integration + 247 E2E).

### Testlücken und Ausführungsprobleme

- Keine Ausführungsprobleme: alle drei Suiten liefen vollständig durch (0 Fehlschläge, 0 übersprungen laut TRX-Counters). Kein Build-, Setup- oder Infrastrukturfehler (Fluent-Assertions-Lizenzhinweis im Log ist reine Warnung).
- Übersprungene Tests: keine (`notExecuted`/`skipped` = 0 in allen drei TRX-Reports).
- Es existieren keine weiteren Suiten außerhalb der Solution, die relevante Abdeckung liefern würden.

## Testklassen (betroffener Bereich)

Alle Klassen existieren auf diesem Branch; die mit * gekennzeichneten Dateien wurden in Runde 1 (PR #633) neu angelegt bzw. erweitert.

### `FinanceManager.Tests/Components/CardInfoBoxesTests.cs` *
BUnit-Komponententests für `CardInfoBoxes.razor` (generischer InfoBox-Renderer).

- `CardInfoBoxes_RendersKeyValueAndSymbol` — Rendern beider InfoBox-Arten (KeyValue mit Einträgen, Symbol mit Bild)
- `CardInfoBoxes_SymbolMenu_Actions` — Kontextmenü-Aktionen (Ansehen/Hochladen/Standardsymbol) werden ausgelöst
- `CardInfoBoxes_SymbolMenu_OmitsDisabledActions` — Deaktivierte Aktionen fehlen im Menü
- `CardInfoBoxes_SymbolMenu_ClosesOnBackdropClick` — Menü schließt bei Backdrop-Klick
- `CardInfoBoxes_SymbolMenu_AriaAndEscape` — ARIA-Attribute und Escape-Taste
- `CardInfoBoxes_Upload_MenuItemForwardsClickToHiddenInput` — Upload-Menüpunkt aktiviert verstecktes File-Input
- `CardInfoBoxes_Upload_ForwardsFileToCallback` — Datei wird an `OnUploadAsync` weitergereicht
- `SetBoxes` — Hilfsmethode zum Setzen der `InfoBoxes`-Parameter (kein Test)

### `FinanceManager.Tests/Components/GenericCardPageRowsTests.cs` *
BUnit-Tests für das Zeilen-Layout in `GenericCardPage.razor`.

- `GenericCardPage_RendersRows_WithIconsAndInfoText` — Zeilen mit Icon und `InfoText` werden gerendert
- `GenericCardPage_RendersHint_BelowRow_SpanningItsCells` — `Hint` als eigene volle Breite unter der Zeile
- `GenericCardPage_FallsBackToFlatLayout_WhenRowsAreNull` — Legacy-Flachlayout bei `Rows == null`
- `SetRecord`, `SetBoxes` — Hilfsmethoden (kein Test)

### `FinanceManager.Tests/Components/AggregateBarChartTests.cs` *
BUnit-Tests für `AggregateBarChart.razor`.

- `AggregateBarChart_MultiSeries_RendersLegendAndTotals` — MultiSeries zeigt Legende und `chart-totals`-Zeile
- `AggregateBarChart_SingleSeries_RendersNoLegendOrTotals` — SingleSeries ohne Legende/Summen

### `FinanceManager.Tests/Components/AggregateBarChartTests_MobileScroll.cs`
BUnit-Test für das horizontale Scrollen des Balken-Tracks.

- `Chart_RendersScrollableBarTrack_WhenManyBarsExist` — `bars-scroll`/`bars-track` mit Mindestbreite bei vielen Balken (wird durch die Designkorrektur betroffen: Scroll-Mechanismus soll entfallen)

### `FinanceManager.Tests/Components/StandardSymbolPickerPanelTests.cs` *
BUnit-Tests für das Standardsymbol-Auswahlpanel.

- `Renders_OneItemPerCatalogEntry` — Ein Eintrag pro `StandardSymbolCatalog`-Element
- `Pick_ForwardsCatalogId_AndClosesOverlay` — Auswahl gibt Katalog-Id weiter und schließt Overlay
- `Pick_ClosesOverlay_EvenWhenCallbackThrows` — Overlay schließt auch bei Callback-Fehler

### `FinanceManager.Tests/ViewModels/AccountDetailViewModelTests.cs` *
ViewModel-Tests für `BankAccountCardViewModel` gegen minimalen DI-Container mit gemocktem `IApiClient` (kein App-Host).

- `Save_NewAccount_CreatesAndReturnsId` — Anlage über Ribbon-Save liefert Id
- `Save_Update_CallsUpdateAndKeepsId` — Update-Pfad mit `Accounts_UpdateAsync` (inkl. Type/Confirm-Parameter)
- `DeleteAsync_Success_ReturnsTrue` — Löschfluss
- `GetRibbon_ContainsExpectedGroups` / `GetRibbonRegisters_GroupOrder_PlacesLinkedLast` — Ribbon-Gruppenstruktur und Reihenfolge
- `GetRibbon_BookingsGroup_ContainsOpenPostingRulesAction` — Buchungsregeln-Aktion in Ribbon-Gruppe
- `OpenPostingRules_Disabled_ForNewAccount` / `OpenPostingRules_Enabled_ForSavedAccount` / `OpenPostingRules_Callback_RaisesUiOverlaySpec` — Overlay-Öffnung für Buchungsregeln
- `OpenBankContact_UsesEffectiveContactId` / `OpenBankContact_Disabled_ForNewUnsavedAccount` — Navigation zum Bankkontakt
- `Load_ShouldBuildRowsAndInfoBoxes` — `CardRecord.Rows` (4 Zeilen à 2 Felder) und beide InfoBoxes werden gebaut
- `Load_NewAccount_ProducesNoInfoBoxes` — Neuer Datensatz ohne InfoBoxes
- `KeyValueInfoBox_ComputesMonthDelta` / `KeyValueInfoBox_NoPreviousMonth_ShowsNoComparison` / `KeyValueInfoBox_ZeroPreviousMonth_HidesPercent` — Delta-Berechnungen der Kennzahlen-InfoBox aus dem Split-Aggregat
- `Save_TypeChangeToCreditCard_ShowsConfirmation` / `Save_TypeChangeToCreditCard_Cancelled_SkipsUpdate` / `Save_TypeChangeToSavings_NoConfirmation` — Regel-gebundene Typänderung (`CreditCard`) erfordert Bestätigung, ungebundene nicht

Hilfsklassen/-methoden in dieser Datei: `TestCurrentUserService`, `DummyLocalizer`, `DummyLocalizerGeneric<T>`, `CreateVm(...)`, `InvokeSaveAsync(...)`, `FindRibbonAction(...)`.

### `FinanceManager.Tests/Reports/PostingTimeSeriesServiceTests.cs` *
Server-seitige Tests für `PostingTimeSeriesService` (Monatsaggregation der Buchungen).

- `GetAsync_ReturnsNull_WhenNotOwned` / `GetAsync_ReturnsOrderedAscending` / `GetAsync_RespectsTake_Defaults` / `GetAsync_ShouldReturnOnlyAggregatesOfRequestedKindAndEntity` — Bestehende `GetAsync`-Abdeckung
- `GetMonthlySplitAsync_ShouldSplitBySign_AndComputeMonthAndYtd` — Split nach Vorzeichen (Einnahmen ≥ 0, Ausgaben ≤ 0) inkl. Monats- und YTD-Summen
- `GetMonthlySplitAsync_ShouldReturnNullPreviousMonth_WhenNoData` — Vormonat `null` ohne Daten
- `GetMonthlySplitAsync_ShouldReturnNull_WhenForeignOwned` — Fremdbesitz → `null`
- `GetMonthlySplitAsync_ShouldExcludeFuturePostings_FromSummaries` — Zukünftige Buchungen fließen nicht in Summen

### `FinanceManager.Tests/Accounts/AccountServiceTests.cs` * (erweitert)
Server-seitige Tests für `AccountService`; neu in Runde 1 u. a.:

- `UpdateAsync_ShouldApplyType_WhenUnbound` — Typänderung zu ungebundenem Typ ohne Bestätigung
- `UpdateAsync_ShouldRejectRuleBoundTypeChange_WithoutConfirmation` — Änderung zu regel-gebundenem Typ (`CreditCard`) ohne `confirmRuleBoundTypeChange` → `InvalidOperationException`
- `UpdateAsync_ShouldRejectRuleBoundTypeChange_FromRuleBound_WithoutConfirmation` — Weg vom regel-gebundenen Typ ebenfalls bestätigungspflichtig
- `UpdateAsync_ShouldApplyRuleBoundTypeChange_WithConfirmation` — Mit Bestätigung wird die Änderung angewendet
- `UpdateAsync_ShouldReject_UndefinedAccountType` — Undefinierter Enum-Wert → Fehler
- `UpdateAsync_ShouldKeepType_WhenTypeIsNull` — `Type == null` lässt gespeicherten Typ unverändert

### `FinanceManager.Tests/Accounts/RuleBoundAccountTypesTests.cs` *
- `All_ShouldContainExactlyCreditCard` — `RuleBoundAccountTypes.All` enthält genau `AccountType.CreditCard`
- `IsRuleBound_ShouldMatchCatalog` — `IsRuleBound`-Hilfsmethode konsistent zum Katalog

### `FinanceManager.Tests/Controllers/AttachmentsControllerTests.cs` * (erweitert)
- `DownloadAsync_ShouldServe_CatalogSymbol_FromWebRoot` — Katalog-Symbol-Download aus `wwwroot/icons/symbols/` vor der Auth-Prüfung
- `DownloadAsync_ShouldReturn_NotFound_WhenCatalogAssetMissing` — Fehlende Asset-Datei → 404

### `FinanceManager.Tests/Mcp/McpMasterDataWriteToolsTests.cs` * (erweitert)
- `Accounts_Update_PassesTypeAndConfirm` — MCP-Update-Tool reicht Type + Confirm an `IAccountService` weiter
- `Accounts_Update_DeniesTypeChange_IntoUnscopedAccountType` — Typänderung in nicht erlaubten Typ abgelehnt

### `FinanceManager.Tests/Common/EnumCoverageTests.cs` * (erweitert)
Neue Memberlisten-Assertions für die in Runde 1 eingeführten Enums:
- `CardInfoBoxKind_Values` — `KeyValue`, `Symbol`
- `InfoValueTone_Values` — alle Töne (`Neutral`, `Positive`, `Negative`, …)
- `ChartDataKind_Values` — `SingleSeries`, `MultiSeries`

### `FinanceManager.Tests/TestHelpers/StubAccountService.cs` * (angepasst)
Signatur von `UpdateAsync` um `AccountType? type` und `bool confirmRuleBoundTypeChange` erweitert (Anpassung an das `IAccountService`-Interface).

## Integrationstests (betroffener Bereich)

### `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountAggregateSplitTests.cs` *
Endpunkt `GET api/accounts/{id}/aggregates/split` (Monats-Split je Konto).

- `Split_ReturnsMonthlySeriesAndTotals` — Monatsreihe + Summenfelder der `AggregateSplitSeriesDto`
- `Split_Unauthenticated_Returns401` — ohne Auth 401
- `Split_ForeignOwned_Returns404` — fremdbesessenes Konto → 404
- `Split_MissingAccount_Returns404` — unbekannte Id → 404

### `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountsTypeChangeTests.cs` *
`PUT api/accounts/{id}` mit nullable `Type` + `ConfirmRuleBoundTypeChange`.

- `Update_ToRuleBoundType_WithoutConfirm_Returns400` — ohne Bestätigung 400 (`Err_AccountTypeChangeRequiresConfirmation`)
- `Update_FromRuleBoundType_WithoutConfirm_Returns400` — Wechsel weg vom regel-gebundenen Typ ebenfalls 400
- `Update_ToRuleBoundType_WithConfirm_Applies` — mit Bestätigung wird angewendet
- `Update_UnboundTypeChange_NoConfirmNeeded` — ungebundene Typänderung ohne Bestätigung
- `Update_WithoutTypeField_KeepsStoredType` — fehlendes `Type`-Feld lässt Typ unverändert

### `FinanceManager.Tests.Integration/ApiClient/ApiClientAttachmentsStandardSymbolTests.cs` *
- `Download_EveryCatalogSymbol_Anonymous_ReturnsSvg` — alle 6 `StandardSymbolCatalog`-Ids anonym ladbar (SVG)
- `Download_UnknownId_Anonymous_Returns404` — unbekannte Id → 404

### `FinanceManager.Tests.Integration/McpAccountsManageTypeChangeTests.cs` *
MCP-Manage-Endpunkt für Konten.

- `Manage_UpdateType_RequiresConfirmAccountTypeChange` — Typänderung ohne Confirm → Fehler
- `Manage_UpdateType_FromRuleBound_RequiresConfirm` — Weg von regel-gebundenem Typ erfordert Confirm
- `Manage_UpdateType_Unbound_NoConfirmNeeded` — ungebundene Änderung ohne Confirm

## E2E-Tests (betroffener Bereich)

### `FinanceManager.Tests.E2E/Tests/Accounts/AccountCardUxPlaywrightTests.cs` *
Playwright-Tests ([`Collection(PlaywrightCollection.CollectionName)`], Fixture `PlaywrightWebAppFixture`, Chromium Headless) für die überarbeitete Bankkonto-Karte.

- `AccountCard_ShowsEnrichedLayout` — Attributzeilen mit Icons/InfoText, Seitenspalte mit Kennzahlen- und Symbol-InfoBox, Chart mit Legende + YTD-Summen
- `AccountCard_TypeChangeToCreditCard_ConfirmsAndPersists` — Bestätigungsdialog → Typwechsel persistiert
- `AccountCard_TypeChangeToCreditCard_Cancel_SkipsSave` — Abbruch → kein Update
- `AccountCard_TypeChangeToSavings_NoConfirmation` — ungebundene Änderung ohne Dialog
- `AccountCard_StandardSymbol_AssignsCatalogId` — Standardsymbol-Auswahl setzt Katalog-Id
- `AccountCard_SymbolMenu_ViewAndUpload` — Symbolmenü Aktionen Ansehen/Hochladen
- `AccountCard_New_NoInfoBoxes_SavesType` — Neuanlage ohne InfoBoxes, Typ wird gespeichert
- `AccountCard_NoPostings_ShowsDefinedEmptyStates` — Leere Zustände ohne Buchungen
- `OtherCards_And_HomePage_UnaffectedByCardRedesign` — Regression: andere Karten + Home-KPI unverändert

### Angepasste E2E-Dateien (kein neuer Test, Selektor-Anpassung an Zeilenlayout)
- `FinanceManager.Tests.E2E/Tests/Accounts/CollectionAccountPlaywrightTests.cs` — Selektoren von `tr`/`th` auf `td.card-row-cell` + `.card-cell-label` umgestellt (feste Zellreihenfolge 4/7 statt Zeilen 5/8)
- `FinanceManager.Tests.E2E/Tests/Navigation/LinkedActionsEffectiveValuePlaywrightTests.cs` — Label-Suche per `.card-cell-label` mit Fallback auf Legacy-`th`-Layout; wartet auf `table.card-table`

## Hilfsmethoden

### `PlaywrightWebAppFixture` (`FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs`)
- Baut und startet einmal pro Test-Collection eine echte `FinanceManager.Web`-Instanz gegen Wegwerf-SQLite-DB + lokalem Update-Quellordner, startet Chromium (Headless) und räumt danach auf.
- `CreateSessionAsync` / `PlaywrightSessionOptions` — Browser-Kontext-Overrides pro Test (Viewport, Mobile-Emulation, Locale, `ColorScheme`).
- Konstanten `AvailableUpdateVersion`/`InstalledUpdateVersion` für Update-Quell-Seed.

### `AccountsApiSeedHelper` (`FinanceManager.Tests.E2E/Helpers/AccountsApiSeedHelper.cs`)
- Legt Testdaten (Konten, Buchungen) direkt per HTTP-API an, damit E2E-Tests deterministische Ausgangsdaten haben.

### `StubAccountService` (`FinanceManager.Tests/TestHelpers/StubAccountService.cs`)
- `IAccountService`-Stub; `UpdateAsync`-Signatur in Runde 1 um `type`/`confirmRuleBoundTypeChange` erweitert. Wirft `NotSupportedException`, wenn das Szenario nicht konfiguriert ist.

### `AccountDetailViewModelTests` (interne Helfer)
- `CreateVm(Mock<IConfirmationService>?)` — DI-Container mit `TestCurrentUserService`, `Mock<IApiClient>`, optional `IConfirmationService`, `IStringLocalizer<Pages>`-Dummy; erzeugt `BankAccountCardViewModel`.
- `InvokeSaveAsync(vm)` — ruft die Ribbon-"Save"-Aktion auf (gleicher Einstieg wie UI).
- `FindRibbonAction(vm, loc, actionId)` — findet Ribbon-Aktion per Id.
- `DummyLocalizerGeneric<T>` — bildet `Card_InfoBox_ChangeVsPreviousMonth` auf `"Net bookings {0} vs. previous month"` ab, damit `string.Format`-Deltas getestet werden können.
