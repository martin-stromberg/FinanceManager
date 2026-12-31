# Bestandsaufnahme Logik

## `PortfolioAnalysisReportService`
Datei: `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetPortfolioAnalysisReportAsync` | public | Lädt Positionen und Datenqualität, bestimmt Depot-Cash, erzeugt Struktur, Performance, Cashflow, Risiko-Platzhalter und Depotentwicklung und gibt den Report-DTO zurück. |
| `EndOfMonthUtc` | public static | Berechnet die Monatsende-Gültigkeit des Berichtscaches. |
| `LoadPositionsAsync` | private | Lädt Wertpapiere, Kategorien, effektive Transaktionen und Kurse; bildet `PositionSnapshot` und Storno-/Phantomdiagnose. Übernimmt derzeit nicht `CurrencyCode` und kein aktuelles Kursdatum. |
| `LoadDepotCashBalanceAsync` | private | Bestimmt über Buchungsgruppen verknüpfte Bankkonten und summiert deren aktuelle Salden benutzerbezogen. |
| `BuildStructure` | private static | Berechnet aktuellen Marktwert je Position als `Fifo.TotalSharesHeld * CurrentPrice`, invested capital aus FIFO und aggregiert ohne FX-Umrechnung. |
| `BuildInvestedCapitalBreakdown` | private static | Erzeugt FIFO-Lot-Transparenz je Position. Beträge sind bereits EUR-Abrechnungswerte. |
| `BuildPerformance` | private | Iteriert Jahre und Monate, ruft `ComputePeriodMetrics` und berechnet TWR über `IReturnCalculationService`. |
| `GetPortfolioValueOnDate` | private static | Summiert je Position `SharesHeldOnDate × LatestPriceOnOrBefore` ohne FX-Umrechnung. |
| `ExternalCashflowInPeriod` | private static | Summiert externe Cashflows aus bereits EUR-abgerechneten Transaktionsbeträgen. |
| `ComputePeriodMetrics` | private static | Kombiniert historische Start-/Endwerte, Cashflow und Modified-Dietz-Rendite. |
| `GetSeriesYearRange` | private static | Bestimmt die Jahre des Berichts aus Transaktionen und aktuell offenen Positionen. |
| `GetYearReferenceDate` | private static | Bestimmt Stichtag und YTD-Flag je Jahr. |
| `BuildCashflow` | private | Berechnet Nettoeinzahlungen, Netto-Dividenden, realisierte Gewinne und Liquiditätsquote. Buchungs-/FIFO-Beträge sind bereits EUR. |
| `BuildDepotDevelopment` | private | Berechnet Jahreswerte, Netto-Dividenden, Netflow und kumulatives investiertes Kapital. Jahresendwerte nutzen `GetPortfolioValueOnDate` ohne FX-Umrechnung. |
| `CalculateLiquidityRatio` | private static | Berechnet Cashquote aus Depot-Cash und Gesamtmarktwert. |

Interner Record `PositionSnapshot` enthält aktuell: `SecurityId`, `Name`, `CategoryId`, `CategoryName`, `Region`, `Sector`, `Transactions`, `Prices`, `Fifo`, `CurrentPrice`.

## `FxRateService`
Datei: `FinanceManager.Infrastructure/Securities/FxRateService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetRateAsync` | public | Liefert zu Währung/Datum einen `FxRate`: EUR-Faktor 1, gespeicherter Kurs auf oder vor dem Datum, Provider-Lazy-Fill oder letzter gespeicherter Fallback. Kann `null` liefern. |
| `LatestStoredAsync` | private | Liefert den jüngsten gespeicherten globalen Kurs mit `Date <= requested`. |
| `Map` | private static | Bildet eine Entität auf `FxRate` ab. |

Wichtig: Die Rückfallebene „frühestens gespeicherter Kurs“ kann fachlich nach dem angefragten Datum liegen. Der generische Service dokumentiert das so; der Depotbericht darf für die geforderte ältere-Ersatzkurs-Semantik nur Kurse mit `Date <= RequestedDate` akzeptieren.

## `FrankfurterFxRateProvider`
Datei: `FinanceManager.Web/Services/FrankfurterFxRateProvider.cs`

Provider-Gateway für EZB-Referenzkurse über die Frankfurter-API. Wird bereits über `HttpClientExtensions.cs` registriert und von `FxRateService` genutzt.

## `SecurityValuationHelper`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/SecurityValuationHelper.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SharesHeldOnDate` | public static | Berechnet Bestand zum Stichtag aus effektiven Transaktionen inklusive Phantomkorrektur. |
| `PositionQuantity` | public static | Berechnet aktuellen Bestand mit derselben Semantik. |
| `LatestPriceOnOrBefore` | public static | Liefert letzten Kurs auf oder vor einem Stichtag aus aufsteigend sortierten Kursen, ohne dessen Datum zurückzugeben. |

## `FifoCostBasisCalculator`
Datei: `FinanceManager.Infrastructure/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs`

Berechnet FIFO-Lots, Cost-Basis, realisierte Gewinne und Phantomlot-Diagnose aus effektiven Transaktionen. Die Beträge beruhen auf `Posting.Amount` und sind bereits EUR-Abrechnungsbeträge; sie dürfen nicht erneut FX-umgerechnet werden.

## `PortfolioAnalysisReportCacheService`
Datei: `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetPortfolioReportAsync` | public | Liest einen gültigen benutzerbezogenen Cacheeintrag nur bei passender `CacheSchemaVersion` und nicht überschrittenem Gültigkeitsdatum; sonst berechnet und speichert er neu. Aktuelle Schemaversion: `9`. |
| `InvalidateCacheAsync` | public | Entfernt den benutzerbezogenen Berichtscache. |

## `BackupService`
Datei: `FinanceManager.Infrastructure/Backups/BackupService.cs`

`BuildBackupDataAsync` exportiert bereits `CurrencyExchangeRates` vollständig als optionalen globalen Referenzdatenpool. Benutzerbezogene Daten werden jeweils über `OwnerUserId` gefiltert. Eine manuelle FX-Collection existiert noch nicht.

## `SetupImportService`
Datei: `FinanceManager.Infrastructure/Setup/SetupImportService.cs`

Importiert `CurrencyExchangeRates` optional mit `TryGetProperty`-Guard und dedupliziert global nach `(CurrencyCode, Date, Source)`. Benutzerbezogene Collections werden anderweitig importiert und zuvor über die Restore-Löschlogik bereinigt. Eine manuelle FX-Collection existiert noch nicht.

## `PortfolioAnalysisReportController`
Datei: `FinanceManager.Web/Controllers/PortfolioAnalysisReportController.cs`

Stellt `GET api/portfolio/analysis-report`, KPI-Konfiguration und `POST api/portfolio/cache/reset` bereit. Es existiert noch kein FX-Endpunkt.

## `PortfolioAnalysisReportPageViewModel`
Datei: `FinanceManager.Web/ViewModels/Portfolio/PortfolioAnalysisReportPageViewModel.cs`

Lädt Bericht und Kachelkonfiguration über `IApiClient`, verwaltet Edit-Modus und erzwingt Cache-Reset/Neuladen. Enthält noch keine manuellen FX-Eingaben.

## `PortfolioDataQualityNotice`
Datei: `FinanceManager.Web/Components/Pages/Portfolio/PortfolioDataQualityNotice.razor`

Rendert die bestehende Storno-/Inkonsistenzdiagnose mit Warn- und Info-Bereichen. FX-Qualität wird noch nicht angezeigt.
