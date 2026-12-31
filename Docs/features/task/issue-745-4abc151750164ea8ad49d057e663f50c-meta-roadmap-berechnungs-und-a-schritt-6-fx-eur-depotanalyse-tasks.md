# Tasks: Depotanalyse positionsweise währungsrichtig in EUR bewerten

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Datenmodell | `ManualCurrencyExchangeRate`-Entität inklusive Backup-DTO anlegen | Erledigt | Build + Backup-/Service-Tests grün |
| 2 | Persistenz | `ManualCurrencyExchangeRates`-DbSet und EF-Konfiguration ergänzen | Erledigt | Build + Backup-/Service-Tests grün |
| 3 | Persistenz | `ClearUserDataAsync` um manuelle FX-Kurse erweitern | Erledigt | Build + Backup-/Service-Tests grün |
| 4 | Persistenz | EF-Migration `AddManualCurrencyExchangeRates` erzeugen | Erledigt | Build + Backup-/Service-Tests grün |
| 5 | DTOs/Clients | `ManualCurrencyExchangeRateDto` anlegen | Erledigt | Build + ViewModel-/Reporttests grün |
| 6 | DTOs/Clients | `ManualCurrencyExchangeRateRequest` anlegen | Erledigt | Build + ViewModel-/Reporttests grün |
| 7 | Services | `IManualCurrencyExchangeRateService` anlegen | Erledigt | Resolver-/Service-Unit-Tests grün; Full-Unit-TRX |
| 8 | Services | `ManualCurrencyExchangeRateService` mit Listen-/Upsert-Logik implementieren | Erledigt | Resolver-/Service-Unit-Tests grün; Full-Unit-TRX |
| 9 | Services | `IManualCurrencyExchangeRateService` in DI registrieren | Erledigt | Resolver-/Service-Unit-Tests grün; Full-Unit-TRX |
| 10 | API | `ManualCurrencyExchangeRatesController` mit GET/PUT und Cache-Invalidierung anlegen | Erledigt | E2E-Fokus `ManualFxRateScenario` grün |
| 11 | DTOs/Clients | `CurrencyExchangeRates_GetManualAsync` in `IApiClient` ergänzen | Erledigt | Build + ViewModel-/Reporttests grün |
| 12 | DTOs/Clients | `CurrencyExchangeRates_UpsertManualAsync` in `IApiClient` ergänzen | Erledigt | Build + ViewModel-/Reporttests grün |
| 13 | DTOs/Clients | `ApiClient.CurrencyExchangeRates.cs` implementieren | Erledigt | Build + ViewModel-/Reporttests grün |
| 14 | DTOs/Clients | `PortfolioFxRateUsageDto` anlegen | Erledigt | Build + ViewModel-/Reporttests grün |
| 15 | DTOs/Clients | `PortfolioFxPositionQualityDto` anlegen | Erledigt | Build + ViewModel-/Reporttests grün |
| 16 | DTOs/Clients | `PortfolioFxQualityDto` anlegen | Erledigt | Build + ViewModel-/Reporttests grün |
| 17 | Services | `PortfolioFxRateResolver` mit Zwischenpufferung und Qualitätsprotokoll implementieren | Erledigt | Resolver-/Service-Unit-Tests grün; Full-Unit-TRX |
| 18 | Bericht | `PositionSnapshot` um `CurrencyCode` und `CurrentPriceDate` erweitern | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 19 | Bericht | `PortfolioAnalysisReportService`-Konstruktor um `IFxRateService` erweitern | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 20 | Bericht | Währungsabdeckung zum Berichtstag auflösen und nicht bewertbare Positionen ausschließen | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 21 | Bericht | Aktuelle positionsweise EUR-Bewertung inklusive Qualitätsdaten implementieren | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 22 | Bericht | `BuildStructure` auf EUR-Marktwerte umstellen | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 23 | Bericht | Historische Stichtagsbewertung asynchron auf EUR umstellen | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 24 | Bericht | `BuildPerformance` auf EUR-Stichtagswerte umstellen | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 25 | Bericht | `BuildDepotDevelopment` auf EUR-Stichtagswerte umstellen | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 26 | Bericht | `PortfolioAnalysisReportDto` um `FxQuality` erweitern | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 27 | Bericht | Cache-Schemaversion auf `10` erhöhen | Erledigt | `PortfolioAnalysisReportServiceTests*` grün; Full-Unit-TRX |
| 28 | Backup | Manuelle FX-Kurse in `BackupService.BuildBackupDataAsync` exportieren | Erledigt | `ManualCurrencyExchangeRateBackupRestoreTests` grün (5/5) |
| 29 | Backup | Manuelle FX-Kurse in `SetupImportService` optional importieren | Erledigt | `ManualCurrencyExchangeRateBackupRestoreTests` grün (5/5) |
| 30 | UI | `PortfolioAnalysisReportPageViewModel` um manuelle FX-Zustände und Speichern erweitern | Erledigt | Build + Resx-/Razor-Scan; E2E-Fokus grün |
| 31 | UI | `PortfolioFxQualityNotice` anlegen | Erledigt | Build + Resx-/Razor-Scan; E2E-Fokus grün |
| 32 | UI | `PortfolioManualFxRatesPanel` anlegen | Erledigt | Build + Resx-/Razor-Scan; E2E-Fokus grün |
| 33 | UI | `PortfolioAnalysisReportPage` um FX-Komponenten erweitern | Erledigt | Build + Resx-/Razor-Scan; E2E-Fokus grün |
| 34 | UI | Styles für FX-Panel und Qualitätsanzeige ergänzen | Erledigt | Build + Resx-/Razor-Scan; E2E-Fokus grün |
| 35 | Ressourcen | Deutsche Texte für FX-Qualität und manuelle Kurse ergänzen | Erledigt | Build + Resx-/Razor-Scan; E2E-Fokus grün |
| 36 | Ressourcen | Englische Texte für FX-Qualität und manuelle Kurse ergänzen | Erledigt | Build + Resx-/Razor-Scan; E2E-Fokus grün |
| 37 | Ressourcen | Neutrale Fallback-Texte ergänzen | Erledigt | Build + Resx-/Razor-Scan; E2E-Fokus grün |
| 38 | Tests | `PortfolioFxRateResolverTests` anlegen | Erledigt | Unit-/Integrations-Fokustests grün; Artefakte unter `inventory/test-results/` |
| 39 | Tests | Fremdwährungs- und Mischportfolio-Tests in `PortfolioAnalysisReportServiceTests` ergänzen | Erledigt | Unit-/Integrations-Fokustests grün; Artefakte unter `inventory/test-results/` |
| 40 | Tests | Historische FX-Bewertung in `PortfolioAnalysisReportServiceTests_DepotDevelopment` ergänzen | Erledigt | Unit-/Integrations-Fokustests grün; Artefakte unter `inventory/test-results/` |
| 41 | Tests | `ManualCurrencyExchangeRateServiceTests` anlegen | Erledigt | Unit-/Integrations-Fokustests grün; Artefakte unter `inventory/test-results/` |
| 42 | Tests | `ManualCurrencyExchangeRateBackupRestoreTests` anlegen | Erledigt | Unit-/Integrations-Fokustests grün; Artefakte unter `inventory/test-results/` |
| 43 | Tests | Bestehende Report-Service-Testkonstruktoren mit FX-Fake anpassen | Erledigt | Unit-/Integrations-Fokustests grün; Artefakte unter `inventory/test-results/` |
| 44 | Tests | Cache-Tests auf `FxQuality` und Schemaversion `10` anpassen | Erledigt | Unit-/Integrations-Fokustests grün; Artefakte unter `inventory/test-results/` |
| 45 | Tests | ViewModel-Tests für manuelle FX-Kurse anpassen/ergänzen | Erledigt | Unit-/Integrations-Fokustests grün; Artefakte unter `inventory/test-results/` |
| 46 | E2E-Tests | `ManualFxRateScenario_ShouldSaveRateAndRefreshFxQuality` ergänzen | Erledigt | Fokus-E2E finaler Build `manualfx-finalbinary.trx` grün (1/1); Panel-Geometrie `manualfx-geometry.trx` grün (1/1) |
| 47 | Dokumentation | Anwenderhilfe zu EUR-Bewertung, FX-Qualität und manuellen Kursen ergänzen | Erledigt | Dokumentationsreview/Sichtprüfung; kein automatisierter Test |
| 48 | Dokumentation | Release-/Änderungsdokumentation gemäß Lifecycle ergänzen | Erledigt | Dokumentationsreview/Sichtprüfung; kein automatisierter Test |
| 49 | E2E-Tests | Reversal-Report-Selektoren gegen Strict-Mode-Konflikt mit FX-Qualitätsnotice absichern | Erledigt | Fokus-E2E `reversal-focused.trx` grün (2/2) |
| 50 | E2E-Tests | HelpHub-Themenzähler an das vorhandene Kontenintegritäts-Hilfethema angleichen | Erledigt | Fokus-E2E `help-focused.trx` grün (5/5) nach finalem Rebuild |
