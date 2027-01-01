# Inventory-Detail: Report- und Cachepfad

## Gemeinsamer Berechnungspfad

`PortfolioAnalysisReportController` ruft `IPortfolioAnalysisReportCacheService.GetPortfolioReportAsync`; dieser Service cached die serialisierte `PortfolioAnalysisReportDto` pro Benutzer und delegiert Cache-Misses an `IPortfolioAnalysisReportService.GetPortfolioAnalysisReportAsync`. Die Cacheschemaversion ist aktuell `"10"` und wird nicht geändert.

## DTO-Struktur und Projektionsregeln

- `Structure`: Gesamtmarktwert, investiertes Kapital, unrealisierter Gewinn/Verlust, Asset-/Regional-/Sektorverteilung, `TopPositions`, vollständige `AllPositions`, `InvestedCapitalBreakdown` mit FIFO-Lots.
- `Performance`: TWR/YTD nullbar, Jahres- und Monatsreihen; Monatswerte können null sein.
- `Cashflow`: Einzahlungen, Dividenden, realisierte Gewinne sowie Liquiditätswerte; `LiquidityRatio` ist nullbar.
- `Risk`: Platzhalter mit ausschließlich null-Werten; wird nicht projiziert.
- `DepotDevelopment`: Jahresreihe inklusive YTD-Flag, Start-/Endwerten, Netto-Dividenden, kumuliertem investiertem Kapital und Netflow.
- `DataQuality`: eliminierte Stornopaare und Inkonsistenzzeilen inklusive Phantompositionen.
- `FxQuality`: optional für alte Cachepayloads; im Neuberechnungspfad mit Positions- und RateUsage-Metadaten gefüllt.

## FX- und Leersemantik

- Bewertungsstichtag ist `DateTime.UtcNow.Date` zum Berechnungszeitpunkt; die Projektion leitet `valuationDate` aus `GeneratedUtc.Date` ab.
- Aktuelle Positionsbewertung: nativer Wert = gehaltene FIFO-Menge × letztem Preis in `priceCurrency`; EUR-Wert = nativer Wert ÷ `fxRate` (Fremdwährungseinheiten je EUR).
- Kein verwendbarer Kurs → `valueEur: null`, `isExcluded: true`, `missingFxRate: true`; kein stiller 1:1-Fallback.
- Älterer Kurs → `fxAsOf` vor dem Stichtag und `fxStale: true`; alte Cache-Kurse bleiben transparent, insbesondere der bekannte Orion-/C7-Bestand.
- Geschlossene Positionen erzeugen keine aktuelle FX-Positionszeile.
- Leeres Depot: numerische Summen 0, Serien/Listen leer, nicht berechenbare Renditen/Liquiditätsquote null, FX-Positionen leer. Das ist kein Fehler.

## forceRefresh/cacheHit

Der bestehende Service liefert nur das DTO. Für die Vertragsauskünfte wird ein gemeinsamer detaillierter Pfad benötigt, der intern einmalig entscheidet:

- gültiger, deserialisierbarer Cacheeintrag und `forceRefresh=false` → `cacheHit=true`;
- Cache-Miss, ungültige/expired/inkompatible Cachepayload oder `forceRefresh=true` → Neuberechnung über `IPortfolioAnalysisReportService`, anschließend Aktualisierung desselben Cacheeintrags, `cacheHit=false`.

Die vorhandene parameterlose REST-Methode bleibt unverändert und ruft denselben internen Pfad mit `forceRefresh=false` auf.
