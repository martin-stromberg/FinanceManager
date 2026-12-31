← [Zurück zur Übersicht](index.md)

# Wertpapiermanagement — API

## Übersicht

Die API wird über `SecuritiesController` und `SecurityCategoriesController` bereitgestellt.

## Endpunkte / Methoden

### `GET /api/securities`

**Beschreibung:** Liefert Wertpapierliste. Jedes `SecurityDto` trägt
`openQuantity` als aktuelle Positionsmenge aus der kanonischen,
stornoaufgelösten Buchungsbasis: Vollständige Storno-Paare sind eliminiert,
unvollständige oder widersprüchliche Reste bleiben wirksam, Käufe zählen mit
gespeichertem Vorzeichen und Verkäufe betragsmäßig als Abgang. Negative Werte
werden nicht geklemmt; eine Phantomposition wird als `0` ausgewiesen.

### `POST /api/securities`

**Beschreibung:** Legt Wertpapier an.

### `POST /api/securities/{id}/prices/import`

**Beschreibung:** Importiert Kurse für ein Wertpapier.

### `POST /api/securities/backfill`

**Beschreibung:** Startet Kurs-Nachbefüllung.

### `GET /api/securities/{id}/return-summary`

**Beschreibung:** Liefert aggregierte Renditeübersicht.

### `GET /api/securities/{id}/return-metrics`

**Beschreibung:** Liefert Kennzahlen zur Rendite.

### `GET /api/securities/{id}/return-chart`

**Beschreibung:** Liefert Zeitreihendaten für Diagramme.

### `GET /api/securities/{id}/return-benchmark`

**Beschreibung:** Liefert Benchmarkvergleich.

### `GET /api/securities/{id}/golden-cross`

**Beschreibung:** Liefert die Goldenes-Kreuz-Analyse eines Wertpapiers
(`GoldenCrossDto`): `Phase` (`InsufficientData`, `Far`, `Approaching`,
`Crossed`), `ShortWindow`/`LongWindow`, `ShortAverage`/`LongAverage`,
`DistancePercent`, `CrossDate`, `AsOfDate`, `CurrencyCode`, `LastClose`,
`DaysSinceCross` sowie – nur bei innerhalb der geladenen Kurshistorie
erkanntem Kreuzungsdatum – `EntryWindows` (früh/durchschnittlich/spät),
`Retest` und `Trend`. Wertpapiere anderer Benutzer liefern `404`.
Siehe [Statistikfeld „Goldenes Kreuz"](goldenes-kreuz.md).

## Depot-Analysebericht

Die folgenden Endpunkte werden über `PortfolioAnalysisReportController`
bereitgestellt und sind auf den authentifizierten Benutzer
(`ICurrentUserService.UserId`) beschränkt.

### `GET /api/portfolio/analysis-report`

**Beschreibung:** Liefert den depotweiten Analysebericht
(`PortfolioAnalysisReportDto`) für den aktuellen Benutzer. Nutzt den
monatlichen Cache; bei Cache-Miss wird der Bericht neu berechnet.

**Rückgabe:**

| Typ | Beschreibung |
|-----|--------------|
| `PortfolioAnalysisReportDto` | Enthält `Structure`, `Performance`, `Cashflow`, `Risk`, `DepotDevelopment`, `GeneratedUtc`, `CacheValidUntilUtc`, `DataQuality`. |

**DTO-Struktur `PortfolioCashflowDto` (in `PortfolioAnalysisReportDto.Cashflow`):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `NetDepositsCurrentYear` | `decimal` | Netto-Einzahlungen des laufenden Jahres |
| `NetDividendsCurrentYear` | `decimal` | Netto-Dividenden des laufenden Jahres (Dividenden abzüglich aller im laufenden Jahr gebuchten Steuern, auch der Steuern auf Verkäufe); bis Issue #740 hieß das Feld `DividendsCurrentYear` und war brutto |
| `RealizedGainsCurrentYear` | `decimal` | FIFO-realisierte Gewinne/Verluste des laufenden Jahres |
| `LiquidityRatio` | `decimal?` | Aktueller Saldo der aus Wertpapierbuchungen abgeleiteten Verrechnungskonten geteilt durch Marktwert plus Cash-Bestand; `null`, wenn wegen negativem Cash-Bestand, fehlendem Marktwert oder nicht positivem Nenner keine belastbare Berechnung möglich ist |
| `LiquidityCashBalance` | `decimal` | Aktueller Cash-Bestand der fuer die Liquiditaetsquote abgeleiteten Verrechnungskonten |
| `LiquidityTotalMarketValue` | `decimal` | Aktueller Depot-Marktwert, der als Marktwert-Anteil in die Liquiditaetsquote eingeht |

**DTO-Struktur `PortfolioStructureDto` (in `PortfolioAnalysisReportDto.Structure`):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `TotalMarketValue` | `decimal` | Gesamtmarktwert aller Positionen |
| `InvestedCapital` | `decimal` | Gesamtinvestitionen (Summe aller FIFO-Kosten) |
| `UnrealizedGainLoss` | `decimal` | Unrealisierter Gewinn/Verlust |
| `TopPositions` | `List<PositionDto>` | Die 10 größten Positionen nach Marktwert (absteigend sortiert) |
| `AllPositions` | `List<PositionDto>` | Alle Positionen mit Marktwert, absteigend sortiert; gedeckelt auf 200 Einträge mit „und N weitere"-Hinweis bei Überschreitung |
| `CategoryAllocation` | `List<CategoryAllocationDto>` | Asset Allocation nach Kategorie |
| `RegionalDistribution` | `List<RegionalDistributionDto>` | Regionale Verteilung |
| `SectorDistribution` | `List<SectorDistributionDto>` | Sektorverteilung |
| `InvestedCapitalBreakdown` | `List<InvestedCapitalBreakdownDto>` | Pro Wertpapier die verbleibenden FIFO-Kauf-Lots (Kaufdatum, Menge, Kosten/Einheit, Gesamtkosten); gedeckelt auf 200 Einträge mit „und N weitere"-Hinweis bei Überschreitung |

**DTO-Struktur `InvestedCapitalBreakdownDto` (in `PortfolioStructureDto.InvestedCapitalBreakdown`):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `SecurityName` | `string` | Name des Wertpapiers |
| `TotalInvestedCapital` | `decimal` | Gesamtinvestitionen für dieses Wertpapier |
| `FifoLots` | `List<FifoLotDto>` | Liste der verbleibenden FIFO-Lots |

**DTO-Struktur `FifoLotDto` (in `InvestedCapitalBreakdownDto.FifoLots`):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `PurchaseDate` | `DateTime` | Kaufdatum |
| `Quantity` | `decimal` | Menge |
| `CostPerUnit` | `decimal` | Kosten pro Einheit |
| `TotalCost` | `decimal` | Gesamtkosten für diesen Lot |

**DTO-Struktur `PortfolioDepotDevelopmentDto` (in `PortfolioAnalysisReportDto.DepotDevelopment`):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `Years` | `IReadOnlyList<PortfolioDepotDevelopmentYear>` | Jahreszeilen in aufsteigender Reihenfolge; leer, wenn keine Wertpapierbuchungen vorliegen |

**DTO-Struktur `PortfolioDepotDevelopmentYear` (in `PortfolioDepotDevelopmentDto.Years`):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `Year` | `int` | Kalenderjahr der Zeile |
| `IsYtd` | `bool` | `true` für das laufende, noch nicht abgeschlossene Jahr (Werte bis zum Tagesdatum) |
| `YearStartValue` | `decimal` | Depot-Marktwert zum Jahresanfang (= `YearEndValue` des Vorjahres); im ersten Jahr der Serie das kumulierte eingezahlte Kapital dieses Jahres |
| `YearEndValue` | `decimal` | Depot-Marktwert zum 31.12. des Jahres (im YTD-Jahr zum Tagesdatum) |
| `NetDividends` | `decimal` | Netto-Dividenden des Jahres (Dividenden- minus Steuerbuchungen) |
| `CumulativeInvestedCapital` | `decimal` | Kumuliertes eingezahltes Kapital zum Stichtag: FIFO-Anschaffungskostenbasis der gehaltenen Positionen abzüglich Standalone-Gebühren |
| `NetFlow` | `decimal` | Netto-Ein-/Auszahlungen des Jahres: Summe der `Buy`-Buchungsbeträge (absolut) minus Summe der `Sell`-Buchungsbeträge |

**DTO-Struktur `PortfolioDataQualityDto` (in `PortfolioAnalysisReportDto.DataQuality`, Issue #740):**

Vor jeder Berechnung werden vollständige, isolierte und bidirektional
verknüpfte Storno-Paare eliminiert — auch anomale Paare, die zusätzlich als
Inkonsistenz gemeldet werden. Unvollständige oder widersprüchliche
Storno-Reste bleiben dagegen wirksam und werden hier gemeldet; sie werden
nicht geraten, gekürzt oder ausgeschlossen. Siehe [Business Rules](business-rules.md)
und [Technischer Ablauf](ablauf-technisch.md).

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `EliminatedPairs` | `List<PortfolioEliminatedReversalCountDto>` | Anzahl eliminierter vollständiger Storno-Paare je Buchungsart, einschließlich anomaler Paare |
| `Inconsistencies` | `List<PortfolioDataInconsistencyDto>` | Diagnostizierte Dateninkonsistenzen (anomale eliminierte Paare, wirksame unvollständige/widersprüchliche Reste, Gruppenbefunde, Phantompositionen), eine Zeile je Wertpapier, Art und Wirksamkeitszustand |

**DTO-Struktur `PortfolioEliminatedReversalCountDto` (in `PortfolioDataQualityDto.EliminatedPairs`):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `Type` | `SecurityPostingSubType` | Buchungsart (`Buy`, `Sell`, `Dividend`, `Fee`, `Tax`) |
| `PairCount` | `int` | Anzahl eliminierter Paare dieser Art |

**DTO-Struktur `PortfolioDataInconsistencyDto` (in `PortfolioDataQualityDto.Inconsistencies`):**

| Feld | Typ | Beschreibung |
|------|-----|--------------|
| `SecurityId` | `Guid` | Id des betroffenen Wertpapiers |
| `SecurityName` | `string` | Name des betroffenen Wertpapiers |
| `Kind` | `SecurityDataInconsistencyKind` | Art der Inkonsistenz |
| `PostingCount` | `int` | Anzahl der gezählten Buchungen (siehe Business Rules für die genaue Zählweise je Art) |
| `FirstDate` | `DateTime` | Frühestes Buchungsdatum der gezählten Buchungen |
| `LastDate` | `DateTime` | Spätestes Buchungsdatum der gezählten Buchungen |
| `RemainsEffective` | `bool` | `true`, wenn die gezählten Buchungen wirksam in der Berechnung bleiben; `false` bei eliminierten anomalen Paaren und gruppeninaktiven Gebühren/Steuern. Bei `PhantomPosition` beschreibt die Zeile eine positionsbezogene Schutzregel; die wirksamen Buchungen zählen weiter in Rendite-/Cashflow-Größen. |

**Enum `SecurityDataInconsistencyKind`:**

| Wert | Bedeutung |
|------|-----------|
| `CounterpartMissing` | Die Buchung verweist auf einen Storno bzw. ein Original, das für dieses Wertpapier nicht existiert; sie bleibt wirksam. |
| `CounterpartNotLinkedBack` | Das referenzierte Gegenstück existiert, verweist aber nicht auf diese Buchung zurück; beide Seiten bleiben wirksam. |
| `CounterpartMismatch` | Ein vollständiges Paar hat widersprüchliche Werte und wird eliminiert, oder ein verknüpfter Cluster ist nicht eindeutig und bleibt wirksam. |
| `GroupPartiallyReversed` | Gebühr/Steuer ist nicht wirksam, weil jede Hauptbuchung (Kauf, Verkauf, Dividende) ihrer Gruppe durch vollständige Paare eliminiert wurde. |
| `UnlinkedReversal` | Kauf mit negativer Menge ohne Storno-Verknüpfung; er bleibt mit negativem Mengenvorzeichen wirksam und wird nicht zugeordnet oder gekürzt. |
| `PhantomPosition` | Offene FIFO-Lots bestehen, obwohl die vorzeichenrichtige Nettomenge null oder negativ ist; keine Position wird dargestellt. |

### `GET /api/portfolio/kpi-configuration`

**Beschreibung:** Liefert die gespeicherte Kachel-Konfiguration
(`PortfolioKpiConfigurationDto`) des aktuellen Benutzers, oder eine
Default-Konfiguration (`Structure`, `Performance`, `Cashflow`,
`DepotDevelopment` aktiv; `Risk` inaktiv), wenn noch keine gespeichert
wurde. Vor der Auslieferung werden `PortfolioTileId`-Werte, die in der
`TileOrder` fehlen (z. B. nachträglich eingeführte Kacheln), ans Ende
angefügt; fehlende Werte der Default-Aktiv-Menge werden zusätzlich in
`ActiveTileIds` ergänzt. Dieses Merge-Ergebnis wird nicht persistiert —
es greift erst mit dem nächsten `POST` dauerhaft.

### `POST /api/portfolio/kpi-configuration`

**Beschreibung:** Speichert die Kachel-Sichtbarkeit und -Reihenfolge des
aktuellen Benutzers und invalidiert anschließend den Berichts-Cache.

**Parameter:**

| Name | Typ | Pflicht | Beschreibung |
|------|-----|---------|--------------|
| `ActiveTileIds` | `List<PortfolioTileId>` | Ja | Sichtbare Kacheln; mindestens ein Eintrag. |
| `TileOrder` | `List<PortfolioTileId>` | Ja | Anzeigereihenfolge; muss exakt die aktiven Kachel-IDs ohne Duplikate enthalten. |

**Rückgabe:**

| Typ | Beschreibung |
|-----|--------------|
| `PortfolioKpiConfigurationDto` | Die persistierte Konfiguration inkl. `UpdatedUtc`. |

**Fehler:**

| Code / Exception | Ursache |
|-------------------|---------|
| `400 Bad Request` | Keine aktive Kachel, oder `TileOrder` enthält nicht exakt die aktiven Kachel-IDs ohne Duplikate. |

### `POST /api/portfolio/cache/reset`

**Beschreibung:** Löscht den Berichts-Cache des aktuellen Benutzers manuell
(Ribbon-Button "Aktualisieren"); der nächste Aufruf von
`GET /api/portfolio/analysis-report` berechnet den Bericht neu.

**Rückgabe:** `204 No Content`.
