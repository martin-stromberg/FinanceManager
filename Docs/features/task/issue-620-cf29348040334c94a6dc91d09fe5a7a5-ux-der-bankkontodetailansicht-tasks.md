# Tasks: UX der Bankkontodetailansicht — Designabnahme-Korrektur (Issue #620, Runde 2)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Datenvertrag | `ChartDataKind.SingleSeriesFromSplit`-Enum-Mitglied in `ChartContract.cs` ergänzen | Offen | — |
| 2 | Datenvertrag | `CardField.Icon`-XML-Doku in `ListRendering.cs` auf „Leading-Icon in der Feld-Box" präzisieren | Offen | — |
| 3 | Datenvertrag | `CardInfoBox.TitleResourceKey`-XML-Doku in `CardInfoBox.cs` präzisieren (leer = kein Titel) | Offen | — |
| 4 | Logik | `AggregateBarChartViewModel`: Properties `TitleIcon`, `RenderAsPanel`, `ThinBarsOnNarrow`, `TotalIconSymbols`, `TotalInfoResourceKey`, `UtcNowProvider` (Zeit-Seam, Default `() => DateTime.UtcNow`) ergänzen | Offen | — |
| 5 | Logik | `AggregateBarChartViewModel.LoadSingleSeriesFromSplitAsync` implementieren (Referenzdatum via `UtcNowProvider()`, Referenzjahr inkl. Januar→Vorjahr, 12-Monats-Auffüllung, `ShortLabel`/`LongText`, `Legend = null`) | Offen | — |
| 6 | Logik | `AggregateBarChartViewModel`: `Totals` aus Fenstersummen (Σ Income/Σ Expense) mit Referenzjahr-Titel, Icon, Tone und Vorjahres-`InfoText` befüllen (`null` bei fehlenden Vorjahrespunkten oder Vorjahressumme `0`) | Offen | — |
| 7 | Logik | `AggregateBarChartViewModel.LoadAsync`: Zweig `SingleSeriesFromSplit` einbauen; `LoadMultiSeriesAsync` befüllt `IconSymbol` aus `TotalIconSymbols` | Offen | — |
| 8 | Logik | `BankAccountCardViewModel.ChartViewModel` auf `SingleSeriesFromSplit`, `RenderAsPanel`, `TitleIcon = "chart"`, `ThinBarsOnNarrow`, `TotalIconSymbols = ["download","upload"]`, Grün/Rot-Farben umstellen | Offen | — |
| 9 | Logik | `BankAccountCardViewModel.BuildInfoBoxes`: `TitleResourceKey` der Kennzahl-Box leeren | Offen | — |
| 10 | Logik | `BankAccountCardViewModel.BuildCardRecordsAsync`: `ContactDto.Description` als `infoText` des Kontaktfelds lesen; `balanceField` entfernen; 7 Felder in 5 Rows ([Name+Typ], [IBAN], [Kontakt], [Sparplan], [Flags]) aufbauen | Offen | — |
| 11 | Logik | `BankAccountCardViewModel.ValidateFieldValue`: Kontakt-`InfoText` bei Feldänderung auf `null` setzen | Offen | — |
| 12 | UI | `GenericCardPage.razor`: Icon aus `.card-cell-label` entfernen; `.card-cell-value` mit `.card-field-wrap` (Icon + `.card-field-control` um `RenderEditableField`) umbauen | Offen | — |
| 13 | UI | `CardInfoBoxes.razor`: `<h5>`-Titel-Guard bei leerem `TitleResourceKey`; `MainValue`-Schriftgröße 1,6 rem; `.card-infobox-entries` dunkel hinterlegen; `.card-infobox-symbol` zentrieren | Offen | — |
| 14 | UI | `AggregateBarChart.razor`: `panel`/`thin-bars`-Wrapper-Klassen; `.chart-panel` mit `.chart-panel-header` (Icon + größerer Titel); `.bars-scroll`/`GetBarTrackMinWidth` entfernen; `.chart-total` als Panel-Markup (Icon + `.total-body`) | Offen | — |
| 15 | UI | `app.css`: `.card-field-wrap`/`.card-field-control`-Regeln inkl. Descendant-Reset der enthaltenen `input`/`select`/Checkbox (Rahmen/Hintergrund, `:focus-within`-Fokus-Ring) | Offen | — |
| 16 | UI | `app.AggregateBarChart.css`: `.chart-panel`/`.chart-panel-header`-Styles; `.chart-totals .chart-total`-Kartenoptik; `.bars-scroll`-Regeln entfernen; `.thin-bars`-Container-Queries | Offen | — |
| 17 | UI | `theme.Dark.AggregateBarChart.css`: optionaler Farbverlauf auf `.bar-pos`/`.bar-neg` | Offen | — |
| 18 | UI | `HomeKpiGrid.razor`: `ThinBarsOnNarrow = true` auf den drei Chart-ViewModels setzen | Offen | — |
| 19 | Ressourcen | `Chart_Total_Info_VsPriorYear` in `Pages.resx`, `Pages.de.resx`, `Pages.en.resx` ergänzen | Offen | — |
| 20 | Ressourcen | `Card_InfoBox_KeyFigures_Title` aus allen drei `Pages*.resx` entfernen (nach VM-Referenzentfernung) | Offen | — |
| 21 | Tests | `EnumCoverageTests.ChartDataKind_Values` um `SingleSeriesFromSplit` erweitern | Offen | — |
| 22 | Tests | `AggregateBarChartTests`: neue Tests für `SingleSeriesFromSplit` (12-Monats-Fenster, Totals mit Icon/InfoText, Panel-Header, kein Legend) | Offen | — |
| 23 | Tests | `AggregateBarChartTests.AggregateBarChart_SingleSeriesFromSplit_JanuaryShowsPreviousYear`: `UtcNowProvider` auf Januar-Datum → zwölf Vorjahres-Balken + Vorjahres-Summentitel (verbindlicher Januar→Vorjahr-Nachweis) | Offen | — |
| 24 | Tests | `AggregateBarChartTests.AggregateBarChart_SingleSeriesFromSplit_ZeroPriorYearSum_HidesInfoText`: Vorjahressumme `0` → kein `.total-info` am betreffenden Total | Offen | — |
| 25 | Tests | `AggregateBarChartTests_MobileScroll`: Scroll-Test zu No-Scroll-/Thinning-Test umbauen | Offen | — |
| 26 | Tests | `AggregateBarChartTests.AggregateBarChart_MultiSeries_RendersLegendAndTotals`: Selektor-Kompatibilität zum `.total-body`-Wrapper prüfen/anpassen | Offen | — |
| 27 | Tests | `CardInfoBoxesTests`: Test „kein Titel bei leerem `TitleResourceKey`" ergänzen | Offen | — |
| 28 | Tests | `GenericCardPageRowsTests`: Icon-Position in `.card-field-wrap` assertieren (statt Label) | Offen | — |
| 29 | Tests | `AccountDetailViewModelTests`: Balance-Feld-Freiheit, 5-Zeilen-Struktur, Kontakt-`InfoText` (inkl. Reset bei Pending-Wechsel), `ChartViewModel`-Konfiguration, titellose Kennzahl-Box | Offen | — |
| 30 | E2E-Tests | `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout`: 7 Zellen, Icon in Feld-Box, keine Legende, Summen-Panels, Mobile ohne Scrollbalken mit gedünnten Monaten, BoundingBox-Containment-Assertions (`.bars-track`⊆`.chart-panel`, `.chart-total`⊆`.aggregate-chart-wrapper`, `.card-field-wrap`⊆`td.card-row-cell`) | Offen | — |
| 31 | E2E-Tests | `AccountCardUxPlaywrightTests.AccountCard_New_NoInfoBoxes_SavesType` + drei Typwechsel-Tests: Zellzahl/`Nth`-Indizes anpassen | Offen | — |
| 32 | E2E-Tests | `AccountCardUxPlaywrightTests.AccountCard_NoPostings_ShowsDefinedEmptyStates`: zwölf Null-Balken statt `.nodata` assertieren | Offen | — |
| 33 | E2E-Tests | `AccountCardUxPlaywrightTests.OtherCards_And_HomePage_UnaffectedByCardRedesign`: Home-Block um `scrollWidth <= clientWidth` je KPI-Chart erweitern (dokumentierte `ThinBarsOnNarrow`-Änderung) | Offen | — |
| 34 | E2E-Tests | `LinkedActionsEffectiveValuePlaywrightTests`: Label-Suche via `.card-cell-label` nach Icon-Umzug verifizieren (voraussichtlich unbetroffen) | Offen | — |
| 35 | E2E-Tests | `CollectionAccountPlaywrightTests`: `Nth`-Indizes Kontakt (3) und Sammelkonto-Checkbox (6) anpassen | Offen | — |
