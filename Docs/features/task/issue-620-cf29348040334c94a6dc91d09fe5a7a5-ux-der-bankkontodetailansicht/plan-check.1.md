# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Stammdatenpanel mit Zeilenstruktur (1/2 Attribute je Zeile), Feld-Icons, Zusatztexte | `CardRow`, `CardRecord.Rows` (opt-in neben `Fields`), `CardField.Icon`/`InfoText`; Rendering in `GenericCardPage.razor` | bUnit `GenericCardPage_RendersRows_WithIconsAndInfoText`; VM `Load_ShouldBuildRowsAndInfoBoxes`; E2E `AccountCard_ShowsEnrichedLayout` | Abgedeckt |
| Infobox „Kennzahl" (Saldo, Vormonats-Veränderung, Buchungssummen lfd./Vormonat) | `CardInfoBox`/`KeyValueInfoBox`/`InfoBoxEntry`/`InfoValueTone`, `CardInfoBoxes.razor`; Daten via `IApiClient.Accounts_GetAggregateSplitAsync` | VM `KeyValueInfoBox_ComputesMonthDelta` (inkl. `null`-/0-Randfälle), `Load_ShouldBuildRowsAndInfoBoxes`; bUnit `CardInfoBoxes_RendersKeyValueAndSymbol`; E2E `AccountCard_ShowsEnrichedLayout` | Abgedeckt |
| Infobox „Symbol" (Bild/Platzhalter + Kontextmenü „Anzeigen"/„Bild hochladen"/„Standardbild wählen") | `SymbolInfoBox` mit Callbacks + Flags, Popover-Menü, `SymbolPreviewPanel`, `StandardSymbolPickerPanel`, `StandardSymbolCatalog`, `AttachmentsController.DownloadAsync`-Katalog-Short-Circuit | bUnit `CardInfoBoxes_*_SymbolMenu_Actions`; Integration `Download_ShouldServeStandardSymbol_ForCatalogId`; E2E `..._StandardSymbol_AssignsCatalogId`, `..._SymbolMenu_ViewAndUpload` (inkl. geometrischer Assertions) | Abgedeckt |
| Erweiterter Diagrammvertrag (Mehrfachwerte, Legende, Kurz-/Langtexte, Summenwerte, feste Monatszeitleiste) | `ChartDataKind`, `ChartLegendItem`, `ChartTotalItem`, `TimeSeriesPoint.Amounts`/`ShortLabel`/`LongText`, Multi-Pfad in `AggregateBarChart*`; neuer Endpunkt `api/accounts/{id}/aggregates/split` + `GetMonthlySplitAsync` | Unit `GetMonthlySplitAsync_ShouldSplitBySign_AndComputeMonthAndYtd`, `..._ForeignOwned`; Integration `SplitEndpoint_*`; bUnit `AggregateBarChart_MultiSeries_RendersLegendAndTotals` (Legende, pos/neg, Summen, `LongText`-Tooltip); E2E `AccountCard_ShowsEnrichedLayout` | Abgedeckt |
| `AccountType` bei Bestandskonten änderbar und persistiert | `editable` immer `true`; `IAccountService.UpdateAsync` +`type` +`confirmRuleBoundTypeChange`, `Account.SetType`; `AccountsController` reicht `req.Type` durch | Unit `UpdateAsync_ShouldApplyType_WhenUnbound`/`..._WithConfirmation`; Integration `UpdateAccount_ShouldPassType_AndRejectUnconfirmedRuleBound`; E2E `..._NoConfirmation` | Abgedeckt |
| Sicherheitsabfrage bei Wechsel von/zu regelgebundenem Typ (`CreditCard`) | `RuleBoundAccountTypes` (Shared, zentral); `IConfirmationService.ConfirmAsync` (Warning, richtungsabhängige Message-Keys) in `SavePendingAsync`; Server-Guard mit `InvalidOperationException` → 400 | Unit `UpdateAsync_ShouldRejectRuleBoundTypeChange_WithoutConfirmation`, `RuleBoundAccountTypes_IsRuleBound`; VM `Save_TypeChangeToCreditCard_*`; E2E `..._ConfirmsAndPersists`, `..._Cancel_SkipsSave` | Abgedeckt |
| Serverseitige Absicherung ohne UI (REST + MCP) | DTO-Feld `ConfirmRuleBoundTypeChange`; Guard in `AccountService`; `FmAccountsManageTool` Schema + Handler (`confirmAccountTypeChange` → `Err_Mcp_InvalidArguments`) | Integration `UpdateAccount_ShouldPassType_AndRejectUnconfirmedRuleBound` (REST-PUT); **MCP nur gemockter Unit-Test `McpAccountsManage_Update_PassesTypeAndConfirm` — kein echter `tools/call`-Aufruf geplant** | Lücke |
| Rückwärtskompatibilität: übrige Card-ViewModels + `HomeKpiGrid` unverändert | Additive Modelle (Defaults unverändert), `Fields` bleibt Quellliste, Legacy-Pfad im Chart | Bestehende bUnit/E2E-Tests + „Empfohlen"-Kurz-Assertion in `AccountCardUxPlaywrightTests` | Abgedeckt |
| Fehlende Objekte: kein Symbol → Platzhalter; fehlende Monatsdaten → definierte Leerzustände; Neuanlage → keine Infoboxen | `PlaceholderSymbol`, `PreviousMonth* = null`-Semantik, `nodata`-Zustand, Box-Ausblendung bei `Id == Guid.Empty` | Unit `KeyValueInfoBox_ComputesMonthDelta`; E2E `..._New_NoInfoBoxes_SavesType`; **Szenario 7 (Bestandskonto ohne Buchungsdaten) nur als unbenannte „E2E-Kurzassertion"** | Lücke |
| Mouse-Over auf Diagrammbalken zeigt Langtext mit Einzelwerten | Tooltip aus `LongText` bzw. zusammengesetztem Serientext im Multi-Pfad | bUnit `AggregateBarChart_MultiSeries_RendersLegendAndTotals` (Tooltip-Assertion) | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] Reale MCP-Protokollabnahme fehlt: Der Plan ändert `FmAccountsManageTool` (Schema-Text + Handler), plant aber nur den gemockten Unit-Test `McpAccountsManage_Update_PassesTypeAndConfirm`. Gefordert ist ein Integrationstest über echte `tools/call`-Aufrufe (Infrastruktur vorhanden: `McpIntegrationTestBase.CallToolAsync`, Vorbild `McpSavingsPlanLinkTests`/`McpSecuritiesAnalysisTests`) gegen geseedete Daten — Szenarien: Typwechsel mit `accountType` + `confirmAccountTypeChange: true` erfolgreich; Wechsel von/zu `CreditCard` ohne Flag → `Err_Mcp_InvalidArguments`. Bezug: Akzeptanzszenario 9 / geänderte externe Werkzeugschnittstelle.
- [ ] Konkreter E2E-Test für Akzeptanzszenario 7 (Bestandskonto ohne Buchungsdaten) fehlt: Im Szenario-Nachweis steht nur „Unit-Test + E2E-Kurzassertion", die E2E-Tabelle benennt keinen Test. Der UI-sichtbare Leerzustand (Kennzahl-Box ohne Vergleichsdaten, Diagramm `nodata`) braucht einen benannten E2E-Test bzw. die explizite Zuordnung zu einem bestehenden (z. B. Assertion innerhalb `AccountCardUxPlaywrightTests` mit Konto ohne `SeededPosting`).

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Anzeige der angereicherten Kontodetailseite (Panel-Rows, Icons, Infoboxen, Multi-Chart mit Legende/Jahressummen) | `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` | Abgedeckt |
| Typwechsel Giro→CreditCard: Sicherheitsabfrage → Bestätigen → persistiert | `AccountCard_TypeChangeToCreditCard_ConfirmsAndPersists` | Abgedeckt |
| Typwechsel Giro→CreditCard: Abbrechen → kein Update | `AccountCard_TypeChangeToCreditCard_Cancel_SkipsSave` | Abgedeckt |
| Typwechsel Giro→Savings: keine Abfrage, direkte Persistenz | `AccountCard_TypeChangeToSavings_NoConfirmation` | Abgedeckt |
| Symbol-Kontextmenü: „Anzeigen" (Preview-Overlay) + „Bild hochladen" | `AccountCard_SymbolMenu_ViewAndUpload` (mit Overlay-Geometrie-Assertions) | Abgedeckt |
| Symbol-Kontextmenü: „Standardbild wählen" → Picker → Katalog-GUID | `AccountCard_StandardSymbol_AssignsCatalogId` (mit Geometrie-Assertion) | Abgedeckt |
| Neuanlage: keine Infoboxen, Speichern mit gewähltem Typ | `AccountCard_New_NoInfoBoxes_SavesType` | Abgedeckt |
| Bestandskonto ohne Buchungsdaten: definierte Leerzustände (Kennzahl-Box, `nodata`-Chart) | nur „E2E-Kurzassertion" — kein konkreter Test benannt | Lücke |
| Serverseitige Absicherung REST: PUT ohne `ConfirmRuleBoundTypeChange` → 400 | `AccountCardUxPlaywrightTests`/Integration (`UpdateAccount_ShouldPassType_AndRejectUnconfirmedRuleBound`) | Abgedeckt |
| MCP `fm_accounts_manage`: Typwechsel via `tools/call` (mit/ohne `confirmAccountTypeChange`) | kein echter Protokolltest geplant (nur gemockter Unit-Test) | Lücke |
| Regression: Kontakt-Detailseite, `HomeKpiGrid` unverändert | bestehende `CardResetPlaywrightTests`/Home-Tests + Kurz-Assertion | Abgedeckt |

## Fehlende oder unvollständige Planbestandteile

- [ ] Keine weiteren — die gefundenen Lücken beschränken sich auf die oben genannten Testkonkretisierungen. Umsetzungsschritte, Umsetzungsreihenfolge mit Voraussetzungen, Scope-Klärung (alle vier Felder gefüllt), Scope-Ausschlüsse (5× mit Begründung + Status `bestätigt`), Akzeptanzszenarien (vollständiger Happy Path in Szenario 1, Ausgangszustände inkl. fehlender Objekte in Szenarien 6/7), Validierungsregeln, Seiteneffekte/Risiken, betroffene bestehende Tests und Hilfsmethoden (`SeededPosting`, `AccountsApiSeedHelper`) sind vollständig.

## Hinweise

- MCP-Lücke ist ohne neue Infrastruktur schließbar: `McpIntegrationTestBase` (`FinanceManager.Tests.Integration`) stellt `CallToolAsync` für echte `tools/call`-JSON-RPC-Aufrufe bereit; `McpSavingsPlanLinkTests` ruft bereits `fm_savings_plans_manage` auf diesem Weg auf.
- Szenario-7-Lücke ist minimal schließbar: ein Konto ohne `SeededPosting` seeden (`AccountsApiSeedHelper.CreateAccountAsync`) und im angereicherten Layout auf „keine Vergleichsdaten" + `nodata` assertieren — kann als eigener `[Fact]` oder als Assertion in `AccountCardUxPlaywrightTests` umgesetzt werden.
- Technische Machbarkeit der Arbeitsannahmen stichprobenartig verifiziert: `SeededPosting` existiert (`FinanceManager.Tests.E2E/Helpers/AccountsApiSeedHelper.cs:193`), `UiOverlaySpec`/`OverlayHost` werden bereits für `PostingRulesPanel` genutzt (`BankAccountCardViewModel.cs:351`), `Account.SetType` existiert (`Account.cs:112`), `AccountBackupDto` enthält `Type`/`SymbolAttachmentId` bereits → keine Backup-Erweiterung nötig. `IAccountService.UpdateAsync`-Signaturbruch ist intern (3 Aufrufer + `StubAccountService` + Test-Mocks) und korrekt als Risiko benannt.
