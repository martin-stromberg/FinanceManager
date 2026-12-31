# Bestandsaufnahme Interfaces und DTOs

## `IFxRateService`
Datei: `FinanceManager.Application/Securities/IFxRateService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetRateAsync` | `currencyCode`, `date`, `ct` | `Task<FxRate?>` | Löst einen FX-Kurs mit Konvention Fremdwährung je 1 EUR auf; EUR wird synthetisch mit Faktor 1 beantwortet. |

## `IFxRateProvider`
Datei: `FinanceManager.Application/Securities/IFxRateProvider.cs`

Provider-Abstraction für externe FX-Kurse. Implementiert durch `FrankfurterFxRateProvider`.

## `IPortfolioAnalysisReportService`
Datei: `FinanceManager.Application/Portfolio/IPortfolioAnalysisReportService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetPortfolioAnalysisReportAsync` | `ownerUserId`, `ct` | `Task<PortfolioAnalysisReportDto>` | Berechnet den vollständigen benutzerbezogenen Depotbericht. |

## `IPortfolioAnalysisReportCacheService`
Datei: `FinanceManager.Application/Portfolio/IPortfolioAnalysisReportCacheService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetPortfolioReportAsync` | `ownerUserId`, `ct` | `Task<PortfolioAnalysisReportDto>` | Liest gültigen Cache oder berechnet/speichert neu. |
| `InvalidateCacheAsync` | `ownerUserId`, `ct` | `Task` | Entfernt den benutzerbezogenen Berichtscache. |

## `PortfolioAnalysisReportDto`
Datei: `FinanceManager.Shared/Dtos/Portfolio/PortfolioAnalysisReportDto.cs`

Enthält `Structure`, `Performance`, `Cashflow`, `Risk`, `DepotDevelopment`, `GeneratedUtc`, `CacheValidUntilUtc`, `DataQuality`. Eine FX-Qualitätssektion fehlt.

## `PortfolioStructureDto` und Positions-DTOs
Datei: `FinanceManager.Shared/Dtos/Portfolio/PortfolioStructureDto.cs`

- `PortfolioTopPosition`: `SecurityId`, `Name`, `MarketValue`, `Percentage`, `UnrealizedGainLoss`; keine Währungs-, Kurs- oder FX-Metadaten.
- `PortfolioInvestedCapitalPosition` und `PortfolioInvestedCapitalLot`: FIFO-Transparenz; Beträge sind bereits EUR-Abrechnungswerte.
- `PortfolioAllocationSlice`: Label, Wert und Prozentanteil; wird derzeit aus unumgerechneten Marktwerten erzeugt.

## `PortfolioPerformanceDto`
Datei: `FinanceManager.Shared/Dtos/Portfolio/PortfolioPerformanceDto.cs`

Enthält TWR, YTD sowie Jahres- und Monatsrenditen. Die Renditen basieren derzeit auf nicht FX-konvertierten historischen Start-/Endwerten.

## `PortfolioCashflowDto`
Datei: `FinanceManager.Shared/Dtos/Portfolio/PortfolioCashflowDto.cs`

Enthält Nettoeinzahlungen, Netto-Dividenden, realisierte Gewinne, Liquiditätsquote und deren Eingangswerte. Buchungsgrößen sind bereits EUR; `LiquidityTotalMarketValue` entsteht derzeit aus nicht FX-konvertierten Marktwerten.

## `PortfolioDepotDevelopmentDto`
Datei: `FinanceManager.Shared/Dtos/Portfolio/PortfolioDepotDevelopmentDto.cs`

Enthält Jahresanfangs- und -endwerte, Netto-Dividenden, kumulatives investiertes Kapital und Netflow. Jahresendwerte entstehen derzeit ohne FX-Umrechnung.

## `PortfolioDataQualityDto`
Datei: `FinanceManager.Shared/Dtos/Portfolio/PortfolioDataQualityDto.cs`

Enthält eliminierte Storno-Paare und Inkonsistenzen aus #740. FX-Ersatzkurse, Staleness, manuelle Quellen und Unvollständigkeit sind noch nicht modelliert.

## `IApiClient` / `ApiClient.Portfolio.cs`
Dateien: `FinanceManager.Shared/IApiClient.cs`, `FinanceManager.Shared/ApiClient.Portfolio.cs`

Vorhandene Portfoliooperationen:

| Methode | Zweck |
|---------|-------|
| `Portfolio_GetAnalysisReportAsync` | Depotbericht lesen. |
| `Portfolio_GetKpiConfigurationAsync` | Kachelkonfiguration lesen. |
| `Portfolio_SaveKpiConfigurationAsync` | Kachelkonfiguration speichern. |
| `Portfolio_ResetCacheAsync` | Benutzerbezogenen Berichtscache invalidieren. |

Operationen für manuelle FX-Kurse fehlen.
