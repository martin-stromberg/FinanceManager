# Plan-Review — Schritt 6 (FX-/EUR-Depotanalyse, Issue #741)

Datum: 2026-12-31
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-6-fx-eur-depotanalyse`
Prüfer: lifecycle-interner Review in-process nach dem freigegebenen Schritt-5-Vorgehen. Geprüft wurden `requirement.md`, `plan.md`, die Tasks-Datei, die Produktivimplementierung, Testdateien und die abgelegten Testartefakte.

## Ergebnis

**Status:** Vollständig umgesetzt

## Umgesetzte Planelemente

- [x] `ManualCurrencyExchangeRate` (Entity) — angelegt in `FinanceManager.Domain/Securities/ManualCurrencyExchangeRate.cs`; Backup-DTO, `ToBackupDto` und `AssignBackupDto` vorhanden.
- [x] `ManualCurrencyExchangeRates` (DbSet/Konfiguration) — vorhanden in `AppDbContext.cs:220,805-812`; eindeutiger Index `(OwnerUserId, CurrencyCode, Date)`, Längen- und Precision-Regeln umgesetzt.
- [x] `ClearUserDataAsync`-Erweiterung — vorhanden in `AppDbContext.cs:1295-1298`.
- [x] Migration `AddManualCurrencyExchangeRates` — per EF erzeugt in `FinanceManager.Infrastructure/Migrations/20261231171354_AddManualCurrencyExchangeRates.cs` inklusive Designer und aktualisiertem ModelSnapshot.
- [x] `ManualCurrencyExchangeRateDto` und `ManualCurrencyExchangeRateRequest` (Shared-DTOs) — vorhanden unter `FinanceManager.Shared/Dtos/Securities/`.
- [x] `IManualCurrencyExchangeRateService` — vorhanden in `FinanceManager.Application/Securities/`.
- [x] `ManualCurrencyExchangeRateService` — benutzerbezogene Listen- und Upsert-Logik, Normalisierung und Validierung vorhanden in `FinanceManager.Infrastructure/Securities/ManualCurrencyExchangeRateService.cs`.
- [x] DI-Registrierung — vorhanden in `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs:138`.
- [x] `ManualCurrencyExchangeRatesController` — GET/PUT, serverseitige UserId und Cache-Invalidierung vorhanden in `FinanceManager.Web/Controllers/ManualCurrencyExchangeRatesController.cs:48-72`.
- [x] `CurrencyExchangeRates_GetManualAsync` und `CurrencyExchangeRates_UpsertManualAsync` — in `IApiClient.cs:1770-1779` deklariert und in `ApiClient.CurrencyExchangeRates.cs` mit relativen API-Pfaden implementiert.
- [x] `PortfolioFxQualityDto`, `PortfolioFxPositionQualityDto`, `PortfolioFxRateUsageDto` — vorhanden unter `FinanceManager.Shared/Dtos/Portfolio/` und in `PortfolioAnalysisReportDto` eingebunden.
- [x] `PortfolioFxRateResolver` — berechnungslokale Zwischenpufferung, Stichtagsregel, Ablehnung zukünftiger objektiver Fallbacks, Manual-Fallback und dedupliziertes Usage-Protokoll vorhanden in `FinanceManager.Infrastructure/Portfolio/PortfolioFxRateResolver.cs`.
- [x] `PositionSnapshot`-Erweiterung — `CurrencyCode` und `CurrentPriceDate` vorhanden in `PortfolioAnalysisReportService.cs:48-61`.
- [x] `PortfolioAnalysisReportService`-Konstruktor — `IFxRateService` zusätzlich vorhanden (`PortfolioAnalysisReportService.cs:30-41`).
- [x] Aktuelle positionsweise EUR-Bewertung — umgesetzt in `EvaluateCurrentPositionsAsync` (`PortfolioAnalysisReportService.cs:123-160`).
- [x] Historische positionsweise EUR-Stichtagsbewertung — umgesetzt in `GetPortfolioValueOnDateAsync` (`PortfolioAnalysisReportService.cs:517-543`); fehlende Kurse werden nicht 1:1 bewertet, sondern ausgelassen und als Verwendungsfehlstelle protokolliert.
- [x] `BuildStructure` — aggregiert vorberechnete EUR-Marktwerte (`PortfolioAnalysisReportService.cs:363` ff.).
- [x] `BuildPerformanceAsync` und `ComputePeriodMetricsAsync` — asynchron und auf EUR-Stichtagswerten arbeitend vorhanden.
- [x] `BuildDepotDevelopmentAsync` — asynchron und auf EUR-Stichtagswerten arbeitend vorhanden (`PortfolioAnalysisReportService.cs:682` ff.).
- [x] `BuildFxQuality` — positionsbezogene Qualitätsdaten plus deduplizierte FX-Verwendungen vorhanden (`PortfolioAnalysisReportService.cs:168-195`).
- [x] `FxQuality` am Berichts-DTO — vorhanden und serialisierbar.
- [x] Cache-Schemaversion `10` — vorhanden in `PortfolioAnalysisReportCacheService.cs:25`; exakter Versionsvergleich verhindert alte Cachestände.
- [x] Backup-Export — optionale benutzerbezogene `ManualCurrencyExchangeRates`-Sektion in `BackupService.cs:865-870,946`.
- [x] Backup-Import — optionaler `TryGetProperty`-Guard, Validierung, Normalisierung, Duplikatbehandlung und Merge-Update in `SetupImportService.cs:1756-1804`; alte Backups bleiben lesbar.
- [x] `PortfolioAnalysisReportPageViewModel`-Erweiterung — `ManualFxRates`, Eingabezustände, Laden der manuellen Kurse und `SaveManualFxRateAsync` vorhanden (`PortfolioAnalysisReportPageViewModel.cs:33-50,244-286`).
- [x] `PortfolioFxQualityNotice` — sichtbare Qualitätsübersicht, Positionsdetails und FX-Verwendungstabelle inklusive Staleness vorhanden.
- [x] `PortfolioManualFxRatesPanel` — Eingabeformular und persistierte Kursliste vorhanden.
- [x] `PortfolioAnalysisReportPage`-Integration — beide Komponenten oberhalb der Kacheln eingebunden (`PortfolioAnalysisReportPage.razor:57-61`).
- [x] Styles — FX-Qualitäts-/Verwendungstabellen, manuelles Panel und mobile Umbruchregeln in `app.PortfolioReport.css`; Dark-Theme-Erweiterung in `theme.Dark.PortfolioReport.css`.
- [x] Ressourcen — 32 FX-spezifische Schlüssel je `Pages.resx`, `Pages.de.resx`, `Pages.en.resx` mit identischer Schlüsselmenge.
- [x] Neue Unit-/Integrationstests — alle im Plan genannten Testmethoden und Testklassen sind vorhanden; zusätzlich wurden Duplikat-/Invalid-Import- und Replace-Restore-Fälle ergänzt.
- [x] Betroffene bestehende Tests — Konstruktoren und Cache-/ViewModel-/Reversaltests angepasst.
- [x] E2E-Happy-Path — `ManualFxRateScenario_ShouldSaveRateAndRefreshFxQuality` vorhanden und im Fokuslauf grün (`inventory/test-results/e2e-focus/manual-fx-fixed.trx`, 1/1).
- [x] Dokumentation und Hilfe — Anwender-, Technik-, API-, Beschreibungs-, Business-Rules- und Datenmodell-Dokumentation sowie Release Notes/changes.log/README ergänzt.

## Offene Aufgaben

Keine.

## Hinweise

- Während der Implementierung wurde die geplante Ausschlussregel fachlich präzisiert: Nicht alle Positionen einer Währung werden bei fehlendem aktuellem Kurs entfernt, sondern nur Positionen mit aktuell offenem Bestand. Vollständig geschlossene Positionen benötigen keinen aktuellen FX-Kurs und bleiben für historische Stichtagswerte wirksam; fehlende historische Kurse werden als FX-Verwendungsfehlstelle ausgewiesen. Diese Präzisierung steht inzwischen ausdrücklich im Plan (`plan.md:16,27`) und verhindert sowohl stille 1:1-Bewertung als auch unnötigen Verlust historischer Werte.
- Die Tasks-Datei ist vollständig auf `Erledigt`; die zentralen Testnachweise sind dort eingetragen.
- Die vollständige E2E-Suite ist inzwischen abgeschlossen und in `test-results.md` eingeordnet (368/370; beide Fehler nur überholter HelpHub-Zähler, nach reiner Testkorrektur fokussiert 5/5 grün). Sie war kein offenes Planelement, weil der geforderte fachliche E2E-Happy-Path bereits vorhanden und auf dem finalen Build fokussiert grün ist.
