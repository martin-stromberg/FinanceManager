# Bestandsaufnahme Datenmodell

## `Security`
Datei: `FinanceManager.Domain/Securities/Security.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` | Besitzer des Wertpapiers. |
| `Name` | `string` | Anzeigename. |
| `CurrencyCode` | `string` | ISO-Währung der Wertpapierkurse; wird im Konstruktor normalisiert und ist bereits persistent. |
| `CategoryId` | `Guid?` | Optionale Wertpapierkategorie. |
| `Region` | `string?` | Optionale Regionsangabe für die Portfolioverteilung. |
| `Sector` | `string?` | Optionale Sektorangabe für die Portfolioverteilung. |

Der Portfoliobericht übernimmt `CurrencyCode` derzeit nicht in `PositionSnapshot`.

## `SecurityPrice`
Datei: `FinanceManager.Domain/Securities/SecurityPrice.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `SecurityId` | `Guid` | Zugehöriges Wertpapier. |
| `Date` | `DateTime` | Kursdatum; zusammen mit `SecurityId` eindeutig. |
| `Close` | `decimal` | Schlusskurs in der Heimatwährung des Wertpapiers. |

`PortfolioAnalysisReportService` lädt alle Kurse aufsteigend sortiert, nutzt aber aktuell nur den letzten Schlusskurs ohne dessen Datum im Snapshot.

## `CurrencyExchangeRate`
Datei: `FinanceManager.Domain/Securities/CurrencyExchangeRate.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `CurrencyCode` | `string` | Fremdwährungscode, uppercase normalisiert. |
| `Date` | `DateTime` | Datum des Referenzkurses. |
| `RatePerEur` | `decimal` | Fremdwährungseinheiten je 1 EUR; positive Zahl. |
| `Source` | `string` | Quelle, z. B. `Frankfurter`. |

Die Entität ist bewusst ein globaler, benutzerübergreifender Referenzdatenpool ohne `OwnerUserId`. Eindeutigkeit besteht je `(CurrencyCode, Date, Source)`. Die Entität besitzt bereits `CurrencyExchangeRateBackupDto`, `ToBackupDto()` und `AssignBackupDto()`. Dieser Pool darf für benutzerbezogene manuelle Kurse nicht direkt erweitert werden, weil sonst subjektive Werte global wirken würden.

## `Posting` / `SecurityTransaction`
Dateien: `FinanceManager.Domain/Postings/Posting.cs`, `FinanceManager.Shared/Dtos/Securities/SecurityTransaction.cs` beziehungsweise effektive Transaktionspipeline

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Amount` | `decimal` | Abrechnungs-/Kontobetrag; für Wertpapierbuchungen empirisch als EUR bestätigt. |
| `Quantity` | `decimal?` | Stückzahl bei Käufen/Verkäufen. |
| `Type`/`SubType` | `SecurityPostingSubType` | Fachlicher Buchungstyp. |
| `GroupId` | `Guid` | Gruppenzusammenhang zu Abrechnungskonto/Gebühren/Steuern. |

Die Analyse nutzt die aus #740 stammende effektive Transaktionsbasis, in der vollständig konsistente Storno-Paare bereits eliminiert sind.

## `ReportCacheEntry`
Datei: `FinanceManager.Domain/Reports/ReportCacheEntry.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` | Besitzer des Cacheeintrags. |
| `CacheKey` | `string` | Cache-Schlüssel; für den Depotbericht nutzerspezifisch. |
| `CacheValue` | `string` | Serialisierter Bericht. |
| `Parameter` | `string?` | Wird vom Depotberichtscache als Schemaversion verwendet. |
| `NeedsRefresh` | `bool` | Invalidierungsmerkmal. |
| `CacheValidUntilUtc` | `DateTime?` | Monatsende-Gültigkeit des Depotberichts. |

## `PortfolioKpiConfiguration`
Datei: `FinanceManager.Domain/Portfolio/PortfolioKpiConfiguration.cs`

Benutzerbezogene Konfiguration der Berichtskacheln. Sie ist bereits backupfähig und für die FX-Berechnung selbst nicht relevant, beeinflusst aber die sichtbaren Berichtsbereiche.
