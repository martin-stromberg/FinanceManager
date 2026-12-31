# Bestandsaufnahme: Depotanalyse positionsweise währungsrichtig in EUR bewerten

Analysiert wurden der Depotbericht, die vorhandene FX-Infrastruktur, die Cache- und Backup-Mechanismen sowie die Portfolio-Benutzeroberfläche bezogen auf die Anforderung aus `requirement.md`.

## Zusammenfassung

- `PortfolioAnalysisReportService` lädt Wertpapiere derzeit ohne `CurrencyCode` in seine internen `PositionSnapshot`-Records. Der aktuelle Kurs wird nur als `decimal CurrentPrice` ohne Kursdatum gespeichert.
- Aktuelle Marktwerte werden in `BuildStructure` als `Fifo.TotalSharesHeld * CurrentPrice` gebildet und unmittelbar über Kategorien, Regionen, Sektoren und Positionen summiert.
- Historische Stichtagswerte werden in `GetPortfolioValueOnDate` als `SharesHeldOnDate × LatestPriceOnOrBefore` gebildet und unmittelbar summiert. Diese Werte speisen Performance und Depotentwicklung.
- Buchungsbeträge werden bereits unverändert über `SecurityCashflowHelper` und FIFO verwendet; dort besteht keine FX-Umrechnung. Das entspricht der bestätigten EUR-Abrechnungssemantik und darf so bleiben.
- Die FX-Infrastruktur existiert bereits: `IFxRateService`/`FxRateService`, `CurrencyExchangeRate` und `FrankfurterFxRateProvider` verwenden die Konvention Fremdwährung je 1 EUR. EUR wird mit Faktor 1 beantwortet. Der Service löst lazy auf und persistiert Providerkurse global.
- `FxRateService` kann als letzte Rückfallebene auch einen frühesten gespeicherten Kurs nach dem angefragten Datum liefern. Für die geforderte Berichtssemantik ist nur ein Kurs mit `RateDate <= RequestedDate` verwendbar; ein solcher Zukunftskurs muss im Berichtskontext als unbrauchbar behandelt werden.
- Es existiert noch keine benutzerbezogene manuelle FX-Kursentität, kein CRUD-/Upsert-Service, keine API und keine UI. Der globale `CurrencyExchangeRates`-Pool ist bereits backupfähig, darf aber für manuelle benutzerbezogene Korrekturen nicht verwendet werden.
- `PortfolioAnalysisReportCacheService` besitzt bereits die Schemaversion `9` in `ReportCacheEntry.Parameter`; diese kann für die geänderte Berechnung erhöht werden.
- Der Bericht besitzt bereits `PortfolioDataQualityDto` und die UI-Komponente `PortfolioDataQualityNotice` für Storno-/Datenqualitätsdiagnosen. FX-Qualität ist darin noch nicht enthalten.
- Die Portfolioberichtsseite besitzt ein ViewModel mit Lade-, Refresh- und Konfigurationslogik sowie einen manuellen Cache-Reset über die API. Manuelle FX-Kurse sind dort noch nicht eingebunden.
- Bestehende Tests decken Struktur, Cashflow, Depotentwicklung, Stornos, Cacheverhalten, FX-Service und Backup/Restore der globalen Kurse ab. Es fehlen Tests für währungsbewusste Portfolioaggregation, FX-Qualitätsmetadaten, manuelle Kurse und deren Backup/Restore.

## Details

- [Datenmodell](inventory/models.md)
- [Logik](inventory/logic.md)
- [Interfaces und DTOs](inventory/interfaces.md)
- [Tests](inventory/tests.md)
