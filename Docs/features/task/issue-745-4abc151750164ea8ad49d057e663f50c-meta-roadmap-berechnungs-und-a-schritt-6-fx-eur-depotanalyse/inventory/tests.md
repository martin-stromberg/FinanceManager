# Bestandsaufnahme Tests

## Testklassen

### `PortfolioAnalysisReportServiceTests`
Datei: `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs`

- `GetPortfolioReport_SingleSecurity_ReturnsCorrectStructure` — Baseline für Marktwert, investiertes Kapital und unrealisierten Gewinn einer EUR-Position.
- `GetPortfolioReport_MultipleCategoriesRegionsSectors_GroupsCorrectly` — Gruppierung nach Kategorie, Region und Sektor.
- `GetPortfolioReport_WithDividends_CashflowCalculatedCorrectly` — Netto-Dividenden im laufenden Jahr.
- `GetPortfolioReport_WithDepotCashPostingGroup_CalculatesLiquidityRatio` und weitere Liquidity-Tests — Depot-Cash-Ermittlung, Deduplikation, Benutzerisolierung und Sonderfälle.
- `GetPortfolioReport_MultipleUsers_OnlyReturnsOwnData` — Benutzerbezug.
- `GetPortfolioReport_AllPositions_ContainsAllNonZeroPositionsSortedByMarketValueDescending` und Top-Position-Tests — Sortierung und Kappung.
- Invested-Capital-Tests — FIFO-Lot-Transparenz und Ausschluss vollständig verkaufter Positionen.

Die Tests instanziieren den Service direkt mit `AppDbContext`, `FifoCostBasisCalculator`, `ReturnCalculationService` und `EffectiveSecurityTransactionService`; ein FX-Service ist noch nicht Teil der Signatur.

### `PortfolioAnalysisReportServiceTests_DepotDevelopment`
Datei: `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests_DepotDevelopment.cs`

- Jahresreihen, Jahresanfangsübernahme, erstes Jahr aus investiertem Kapital.
- Netto-Dividenden nach Steuerabzug, FIFO-kumuliertes Kapital und Netflow.
- YTD-Markierung, stale/missing security prices und Ende der Serie nach vollständigem Verkauf.

### `PortfolioAnalysisReportServiceTests_Reversals`
Datei: `FinanceManager.Tests/Infrastructure/Portfolio/PortfolioAnalysisReportServiceTests_Reversals.cs`

Umfangreiche Regressionstests zur kanonischen Storno-Semantik aus #740: Berichtsäquivalenz, FIFO-Konsum, Dividenden-/Steuer-Stornos, Dateninkonsistenzen, Phantompositionen und produktionsnahe Korrekturketten. Diese Semantik ist Baseline und darf durch FX nicht verändert werden.

### `PortfolioAnalysisReportCacheServiceTests`
Datei: `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportCacheServiceTests.cs`

- `CacheHit_WithinMonth_ReturnsCachedData` — gültiger Cache wird ausgeliefert.
- `CacheMiss_EndOfMonth_RecalculatesReport` — Monatsende invalidiert fachlich.
- `GetPortfolioReportAsync_ShouldRecalculate_WhenEntryHasPreviousCalculationVersion` — Schema-/Versionswechsel führt zu Neuberechnung.
- `CacheHit_EntryFromOlderDtoSchema_TreatedAsMissAndRecalculated` — alte DTO-Form gilt als Miss.
- `InvalidateCache_AfterPostingUpdate_DeletesCacheEntry` — explizite Invalidierung.

### `FxRateServiceTests`
Datei: `FinanceManager.Tests/Infrastructure/FxRateServiceTests.cs`

- EUR-Faktor 1 ohne Provideraufruf.
- gespeicherte Kurse vor Providernutzung.
- Lazy-Fill und Persistenz bei fehlendem Kurs.
- Fallback auf frühestens gespeicherten Kurs bei Providerfehler.
- `null`, wenn weder Provider noch Speicher einen Kurs liefern.

### `CurrencyExchangeRateBackupRestoreTests`
Datei: `FinanceManager.Tests/Infrastructure/CurrencyExchangeRateBackupRestoreTests.cs`

- Export enthält `CurrencyExchangeRates`.
- Import stellt globale Kurse dedupliziert wieder her.
- alte Backups ohne diese optionale Sektion bleiben importierbar.

### `PortfolioAnalysisReportPageViewModelTests`
Datei: `FinanceManager.Tests/Web/ViewModels/Portfolio/PortfolioAnalysisReportPageViewModelTests.cs`

Testet das Berichts-ViewModel und dessen Lade-/Konfigurationsverhalten. Manuelle FX-Eingaben sind noch nicht enthalten.

### `PortfolioAnalysisReportE2ETests` und `PortfolioReversalReportPlaywrightTests`
Dateien: `FinanceManager.Tests.E2E/Tests/Portfolio/`

Bestehende browserbasierte Portfolioberichtstests. FX-Qualität und manuelle Kurseingabe sind noch nicht abgedeckt.

## Hilfsmethoden

### `PortfolioAnalysisReportServiceTests` und DepotDevelopment-Tests

- `CreateUser`, `CreateSecurity`, `CreateAccountAsync` — benutzerbezogene Stammdaten.
- `AddBuyPosting`, `AddSellPosting`, `AddDividendPosting`, `AddBankPosting` — effektive Buchungsgrundlagen.
- `AddPrice` — Wertpapierkurs in Heimatwährung; Testhelfer legen derzeit überwiegend EUR-Wertpapiere an.

### `FxRateServiceTests`

Enthält einen kontrollierbaren Test-Provider beziehungsweise Mock für `IFxRateProvider`, mit dem Lazy-Fill, Fehler und Persistenzverhalten geprüft werden. Dieser Ansatz kann für einen kontrollierten `IFxRateService`-Fake im Portfoliobericht wiederverwendet werden.
