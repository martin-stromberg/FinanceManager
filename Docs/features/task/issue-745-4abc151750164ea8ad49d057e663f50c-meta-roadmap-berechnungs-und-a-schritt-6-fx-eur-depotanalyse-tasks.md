# Tasks: Depotanalyse positionsweise währungsrichtig in EUR bewerten

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Datenmodell | `ManualCurrencyExchangeRate`-Entität inklusive Backup-DTO anlegen | Offen | — |
| 2 | Persistenz | `ManualCurrencyExchangeRates`-DbSet und EF-Konfiguration ergänzen | Offen | — |
| 3 | Persistenz | `ClearUserDataAsync` um manuelle FX-Kurse erweitern | Offen | — |
| 4 | Persistenz | EF-Migration `AddManualCurrencyExchangeRates` erzeugen | Offen | — |
| 5 | DTOs/Clients | `ManualCurrencyExchangeRateDto` anlegen | Offen | — |
| 6 | DTOs/Clients | `ManualCurrencyExchangeRateRequest` anlegen | Offen | — |
| 7 | Services | `IManualCurrencyExchangeRateService` anlegen | Offen | — |
| 8 | Services | `ManualCurrencyExchangeRateService` mit Listen-/Upsert-Logik implementieren | Offen | — |
| 9 | Services | `IManualCurrencyExchangeRateService` in DI registrieren | Offen | — |
| 10 | API | `ManualCurrencyExchangeRatesController` mit GET/PUT und Cache-Invalidierung anlegen | Offen | — |
| 11 | DTOs/Clients | `CurrencyExchangeRates_GetManualAsync` in `IApiClient` ergänzen | Offen | — |
| 12 | DTOs/Clients | `CurrencyExchangeRates_UpsertManualAsync` in `IApiClient` ergänzen | Offen | — |
| 13 | DTOs/Clients | `ApiClient.CurrencyExchangeRates.cs` implementieren | Offen | — |
| 14 | DTOs/Clients | `PortfolioFxRateUsageDto` anlegen | Offen | — |
| 15 | DTOs/Clients | `PortfolioFxPositionQualityDto` anlegen | Offen | — |
| 16 | DTOs/Clients | `PortfolioFxQualityDto` anlegen | Offen | — |
| 17 | Services | `PortfolioFxRateResolver` mit Zwischenpufferung und Qualitätsprotokoll implementieren | Offen | — |
| 18 | Bericht | `PositionSnapshot` um `CurrencyCode` und `CurrentPriceDate` erweitern | Offen | — |
| 19 | Bericht | `PortfolioAnalysisReportService`-Konstruktor um `IFxRateService` erweitern | Offen | — |
| 20 | Bericht | Währungsabdeckung zum Berichtstag auflösen und nicht bewertbare Positionen ausschließen | Offen | — |
| 21 | Bericht | Aktuelle positionsweise EUR-Bewertung inklusive Qualitätsdaten implementieren | Offen | — |
| 22 | Bericht | `BuildStructure` auf EUR-Marktwerte umstellen | Offen | — |
| 23 | Bericht | Historische Stichtagsbewertung asynchron auf EUR umstellen | Offen | — |
| 24 | Bericht | `BuildPerformance` auf EUR-Stichtagswerte umstellen | Offen | — |
| 25 | Bericht | `BuildDepotDevelopment` auf EUR-Stichtagswerte umstellen | Offen | — |
| 26 | Bericht | `PortfolioAnalysisReportDto` um `FxQuality` erweitern | Offen | — |
| 27 | Bericht | Cache-Schemaversion auf `10` erhöhen | Offen | — |
| 28 | Backup | Manuelle FX-Kurse in `BackupService.BuildBackupDataAsync` exportieren | Offen | — |
| 29 | Backup | Manuelle FX-Kurse in `SetupImportService` optional importieren | Offen | — |
| 30 | UI | `PortfolioAnalysisReportPageViewModel` um manuelle FX-Zustände und Speichern erweitern | Offen | — |
| 31 | UI | `PortfolioFxQualityNotice` anlegen | Offen | — |
| 32 | UI | `PortfolioManualFxRatesPanel` anlegen | Offen | — |
| 33 | UI | `PortfolioAnalysisReportPage` um FX-Komponenten erweitern | Offen | — |
| 34 | UI | Styles für FX-Panel und Qualitätsanzeige ergänzen | Offen | — |
| 35 | Ressourcen | Deutsche Texte für FX-Qualität und manuelle Kurse ergänzen | Offen | — |
| 36 | Ressourcen | Englische Texte für FX-Qualität und manuelle Kurse ergänzen | Offen | — |
| 37 | Ressourcen | Neutrale Fallback-Texte ergänzen | Offen | — |
| 38 | Tests | `PortfolioFxRateResolverTests` anlegen | Offen | — |
| 39 | Tests | Fremdwährungs- und Mischportfolio-Tests in `PortfolioAnalysisReportServiceTests` ergänzen | Offen | — |
| 40 | Tests | Historische FX-Bewertung in `PortfolioAnalysisReportServiceTests_DepotDevelopment` ergänzen | Offen | — |
| 41 | Tests | `ManualCurrencyExchangeRateServiceTests` anlegen | Offen | — |
| 42 | Tests | `ManualCurrencyExchangeRateBackupRestoreTests` anlegen | Offen | — |
| 43 | Tests | Bestehende Report-Service-Testkonstruktoren mit FX-Fake anpassen | Offen | — |
| 44 | Tests | Cache-Tests auf `FxQuality` und Schemaversion `10` anpassen | Offen | — |
| 45 | Tests | ViewModel-Tests für manuelle FX-Kurse anpassen/ergänzen | Offen | — |
| 46 | E2E-Tests | `ManualFxRateScenario_ShouldSaveRateAndRefreshFxQuality` ergänzen | Offen | — |
| 47 | Dokumentation | Anwenderhilfe zu EUR-Bewertung, FX-Qualität und manuellen Kursen ergänzen | Offen | — |
| 48 | Dokumentation | Release-/Änderungsdokumentation gemäß Lifecycle ergänzen | Offen | — |
