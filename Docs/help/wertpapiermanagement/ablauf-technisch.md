← [Zurück zur Übersicht](index.md)

# Wertpapiermanagement — Technischer Ablauf: Depot-Analysebericht

## Übersicht

Der Depot-Analysebericht aggregiert Kennzahlen über alle Wertpapiere eines
Benutzers hinweg (analog zur Einzelwertpapier-Rendite-Analyse in
`ReturnAnalysisService`, aber depotweit) und cacht das Ergebnis pro Benutzer
bis Monatsende. Beteiligt sind `PortfolioAnalysisReportService` (Berechnung),
`PortfolioAnalysisReportCacheService` (Cache), `IPortfolioKpiConfigurationRepository`
(Kachel-Konfiguration), `PortfolioAnalysisReportController` (API) und
`PortfolioAnalysisReportPageViewModel` / `PortfolioAnalysisReportPage.razor` (UI).

## Ablauf

### 1. Bericht laden (View-Mode)

`PortfolioAnalysisReportPage.razor` erstellt beim Initialisieren ein
`PortfolioAnalysisReportPageViewModel` und ruft `LoadReportAsync()` auf. Diese
Methode ruft drei Endpunkte nacheinander ab:

- `GET /api/portfolio/analysis-report` (`PortfolioAnalysisReportController.GetAnalysisReportAsync`)
- `GET /api/portfolio/kpi-configuration` (`PortfolioAnalysisReportController.GetKpiConfigurationAsync`)
- `GET /api/currency-exchange-rates/manual` (`ManualCurrencyExchangeRatesController.ListAsync`)

Beteiligte Komponenten:
- `PortfolioAnalysisReportPageViewModel.LoadReportAsync` — orchestriert den Ladevorgang, setzt `PortfolioReportData` und `CurrentConfiguration`
- `PortfolioAnalysisReportController.GetAnalysisReportAsync` — liefert den (ggf. gecachten) Bericht für `ICurrentUserService.UserId`
- `PortfolioAnalysisReportController.GetKpiConfigurationAsync` — liefert die gespeicherte Kachel-Konfiguration, oder eine Default-Konfiguration (`Structure`, `Performance`, `Cashflow`, `DepotDevelopment` aktiv, `Risk` inaktiv), wenn noch keine existiert. In beiden Fällen läuft das Ergebnis durch `MergeMissingTiles`: `PortfolioTileId`-Werte, die in der geladenen `TileOrder` fehlen (z. B. nachträglich eingeführte Kacheln), werden ans Ende angehängt und — sofern Mitglied der Default-Aktiv-Menge — zusätzlich in `ActiveTileIds` ergänzt. Das gemergte DTO wird nur zurückgegeben, nicht persistiert.

### 2. Cache-Lookup und Berechnung

`PortfolioAnalysisReportCacheService.GetPortfolioReportAsync` sucht einen
`ReportCacheEntry` mit dem Schlüssel `portfolio-analysis-report-{OwnerUserId:N}`.

- Ist ein Eintrag vorhanden, `NeedsRefresh == false`,
  `CacheValidUntilUtc >= DateTime.UtcNow` und
  `entry.Parameter == CacheSchemaVersion` (aktuell `"11"`, zuletzt angehoben
  mit dem expliziten `ValuationDate` aus Issue #742), wird der gecachte, als JSON
  gespeicherte `PortfolioAnalysisReportDto` deserialisiert und zurückgegeben.
  Ein abweichender `Parameter`-Wert gilt als Cache-Miss — so werden Einträge
  verworfen, die unter einer älteren DTO-Form oder einem älteren
  Berechnungsstand serialisiert wurden.
- Intern delegiert `GetPortfolioReportAsync` seit Issue #742 auf
  `GetPortfolioReportDetailedAsync(ownerUserId, forceRefresh: false, ct)`. Die
  detaillierte Variante liefert zusätzlich `CacheHit`/`RefreshForced` und kann
  mit `forceRefresh: true` denselben Benutzer-Cacheeintrag umgehen, neu berechnen
  und anschließend überschreiben. Diese Variante ist derzeit nur für den vorbereiteten,
  noch nicht aktivierten MCP-Vertrag vorgesehen; der öffentliche REST-Endpunkt ruft
  weiterhin ausschließlich den unerzwungenen Pfad auf.
- Andernfalls berechnet `PortfolioAnalysisReportService.GetPortfolioAnalysisReportAsync`
  den Bericht neu:
  - `LoadPositionsAsync` lädt alle `Security`-Datensätze des Benutzers samt
    `CurrencyCode`, `Region`, `Sector`, `CategoryId` sowie alle
    `SecurityPrice`-Datensätze. Die Wertpapierbuchungen selbst bezieht es nicht
    mehr direkt, sondern über `IEffectiveSecurityTransactionService.LoadAsync`,
    das je Wertpapier `SecurityReversalResolver.Resolve` anwendet (siehe
    Abschnitt „Storno-Elimination und Datenqualitätshinweis" unten) und eine
    bereits um vollständige Storno-Paare bereinigte Buchungsbasis liefert. Pro
    Wertpapier wird `IFifoCostBasisCalculator.Calculate` auf dieser Basis
    aufgerufen; zusätzlich bestimmt der Snapshot den letzten Wertpapierkurs am
    oder vor dem Berichtstag samt `CurrentPriceDate`.
  - Der Service lädt die `ManualCurrencyExchangeRates` des Benutzers einmal und
    erzeugt einen berechnungslokalen `PortfolioFxRateResolver`. Dieser löst
    `RatePerEur` je Währung/Stichtag über `IFxRateService` auf, akzeptiert nur
    Kurse am oder vor dem Stichtag, nutzt manuelle Kurse nur als Fallback,
    puffert wiederholte `(Währung, Datum)`-Auflösungen und protokolliert jede
    Verwendung als `PortfolioFxRateUsageDto`.
  - `EvaluateCurrentPositionsAsync` bestimmt je Position den nativen Marktwert
    (`TotalSharesHeld * CurrentPrice`) und rechnet ihn per Division durch den
    aufgelösten `RatePerEur` positionsweise nach EUR um. Positionen ohne
    verwendbaren aktuellen FX-Kurs werden nicht mit 1:1 bewertet, sondern aus
    allen Berichtspositionen ausgeschlossen und später in `FxQuality` als
    ausgenommen geführt.
  - `BuildStructure` summiert ausschließlich diese vorberechneten
    EUR-Marktwerte und das unveränderte, bereits EUR-abgerechnete investierte
    Kapital (`TotalCostBasis - StandaloneFeeTotal`) je Position, gruppiert nach
    Kategorie/Region/Sektor (fehlende Werte werden als "Ohne Kategorie" bzw.
    "Unbekannt" gruppiert) und bildet zwei Listen: `TopPositions` (Top 10) und
    `AllPositions` (vollständig und unpaginiert im DTO). Zusätzlich wird pro
    Wertpapier der `InvestedCapitalBreakdown` mit allen verbleibenden FIFO-Lots
    berechnet. Die Begrenzung auf 200 dargestellte Einträge mit „und N weitere"
    ist ausschließlich eine Render-Begrenzung der Blazor-Erklärungslisten in
    `PortfolioStructureCard`; der API-/Cache-Vertrag enthält die vollständigen Listen.
  - `BuildPerformanceAsync` berechnet je Kalenderjahr und je Kalendermonat eine
    Modified-Dietz-Periodenrendite (`ComputePeriodMetricsAsync`) und verkettet
    die Jahreswerte über `IReturnCalculationService.CalculateTwr` zur
    Gesamtrendite seit Beginn. Start- und Endwerte kommen aus
    `GetPortfolioValueOnDateAsync` und werden positionsweise mit dem jeweiligen
    Stichtags-FX-Kurs nach EUR umgerechnet, bevor sie summiert werden.
  - `BuildCashflow` summiert Käufe/Verkäufe des laufenden Jahres sowie
    Netto-Dividenden (`SecurityCashflowHelper.NetDividends`: Dividenden
    abzüglich aller Steuern des Jahres, seit Issue #740 statt brutto) sowie
    realisierte Gewinne (Differenz der FIFO-Ergebnisse mit/ohne
    Transaktionen vor Jahresbeginn).
  - `BuildDepotDevelopmentAsync` erzeugt je Kalenderjahr vom ersten
    Transaktionsjahr bis zum letzten Serienjahr eine
    `PortfolioDepotDevelopmentYear`-Zeile. Die Seriengrenzen liefert
    `GetSeriesYearRange` (letztes Jahr = laufendes Jahr, solange heute
    Bestände gehalten werden, sonst Jahr der jüngsten Transaktion);
    `GetYearReferenceDate` bestimmt `IsYtd` und den Stichtag (Tagesdatum
    im laufenden Jahr, sonst der 31.12.). `YearEndValue` kommt aus
    `GetPortfolioValueOnDateAsync` zum Stichtag in EUR, `NetDividends` als Summe der
    `Dividend`-Buchungen minus Summe der `|Amount|` der `Tax`-Buchungen
    des Jahres, `NetFlow` als Summe der `|Amount|` der `Buy`-Buchungen
    minus Summe der `Sell`-Buchungsbeträge des Jahres und
    `CumulativeInvestedCapital` als je Position auf die
    Transaktionen `<= Stichtag` berechnete FIFO-Basis
    (`TotalCostBasis - StandaloneFeeTotal`). `YearStartValue` ist der
    `YearEndValue` des Vorjahres; im ersten Jahr der Serie dient das
    eigene `CumulativeInvestedCapital` als Startwert.
  - `Risk` wird als `PortfolioRiskDto` mit ausschließlich `null`-Werten
    zurückgegeben (Platzhalter für Phase 2).
  - `BuildFxQuality` erzeugt aus den aktuellen Positionsbewertungen und den
    deduplizierten Resolver-Verwendungen das maschinell lesbare
    `PortfolioFxQualityDto`. Es enthält Vollständigkeit, Anzahl ausgeschlossener
    Positionen, positionsbezogene Wertpapierkurs-/FX-/EUR-Metadaten und die
    FX-Verwendungen inklusive Ersatzkurs-Alter und manueller Quelle.
  - `CacheValidUntilUtc` wird auf das Monatsende (`EndOfMonthUtc`) gesetzt.
- Das Ergebnis wird als JSON in einem neuen oder bestehenden
  `ReportCacheEntry` gespeichert (`entry.Update` bzw. `new ReportCacheEntry(...)`).

Beteiligte Komponenten:
- `PortfolioAnalysisReportCacheService.GetPortfolioReportAsync`, `GetPortfolioReportDetailedAsync`
- `PortfolioAnalysisReportService.GetPortfolioAnalysisReportAsync`, `LoadPositionsAsync`, `EvaluateCurrentPositionsAsync`, `BuildStructure`, `BuildPerformanceAsync`, `BuildCashflow`, `BuildDepotDevelopmentAsync`, `GetSeriesYearRange`, `GetYearReferenceDate`, `GetPortfolioValueOnDateAsync`, `BuildFxQuality`
- `PortfolioFxRateResolver.ResolveAsync`, `GetUsages`
- `IEffectiveSecurityTransactionService.LoadAsync`, `SecurityReversalResolver.Resolve`
- `IFifoCostBasisCalculator.Calculate`, `IReturnCalculationService.CalculateTwr`
- `SecurityValuationHelper.SharesHeldOnDate`, `SecurityValuationHelper.LatestPriceOnOrBefore`
- `SecurityCashflowHelper.NetDividends` (Kachel „Netto-Dividenden")

### 2a. Storno-Auflösung und Datenqualitätshinweis (Issue #740/#734)

`EffectiveSecurityTransactionService.LoadAsync` lädt für einen Benutzer
(optional eingeschränkt auf ein Wertpapier) alle Postings mit gesetztem
`SecuritySubType` über den Join auf `Securities`, gefiltert auf
`OwnerUserId`, lesend mit `AsNoTracking`. Je Wertpapier übergibt der Dienst
die Buchungen als `SecurityPostingSnapshot`-Liste (inklusive beider
Storno-Verweise und `IsPreliminary`) an `SecurityReversalResolver.Resolve`,
eine reine, datenbankfreie Regel:

1. Vollständige Paare werden allein über die isolierte, bidirektionale
   Verknüpfungsstruktur erkannt und als Ganzes eliminiert. Das gilt auch für
   anomale Paare; ihre Werte entscheiden nur über die zusätzliche Diagnose.
2. Ein Paar ist wertkonsistent, wenn Subtyp, exakt negierter Betrag und exakt
   negierte Menge zusammenpassen oder der enge Sonderfall einer ersetzten
   vorläufigen Buchung vorliegt. Abweichungen erzeugen
   `CounterpartMismatch`, ohne die Elimination zu verhindern.
3. Jeder verknüpfte Nicht-Paar-Rest (fehlendes Gegenstück, fehlende
   Rückverweisung, Kette, Mehrfachverweis oder Cluster) bleibt wirksam und
   wird diagnostiziert. Es gibt keine transitive Auflösung und kein Matching
   über Menge, Betrag oder Datum.
4. Ein unverknüpfter Kauf mit negativer Menge bleibt ebenfalls wirksam,
   behält sein Vorzeichen und wird als `UnlinkedReversal` diagnostiziert.
   Käufe werden weder gekürzt noch ausgeschlossen.
5. Gebühren und Steuern einer Gruppe sind nur dann nicht wirksam
   (`GroupPartiallyReversed`), wenn alle vorhandenen Hauptbuchungen der
   Gruppe durch vollständige Paare eliminiert sind. Wirksame Reste halten sie
   wirksam.

Das Ergebnis (`EffectiveSecurityTransactions`) enthält die wirksamen
Buchungen mit unveränderten gespeicherten Mengen und Beträgen, die Anzahl
eliminierter Paare je Subtyp und die diagnostizierten Inkonsistenzen
(`SecurityPostingInconsistency`, `SecurityDataInconsistencyKind`).
`PortfolioAnalysisReportService` sammelt diese je Wertpapier in
`DataQualityAccumulator.Add`, ergänzt dabei
`SecurityDataInconsistencyKind.PhantomPosition` aus
`FifoCostBasisResult.DiscardedLots`, und verdichtet alles in
`DataQualityAccumulator.ToDto` zu `PortfolioDataQualityDto`
(`PortfolioEliminatedReversalCountDto`, `PortfolioDataInconsistencyDto`) im
Antwort-DTO.

Beteiligte Komponenten:
- `EffectiveSecurityTransactionService.LoadAsync`, `SecurityReversalResolver.Resolve`
- `PortfolioAnalysisReportService.DataQualityAccumulator.Add`, `ToDto`
- `FifoCostBasisCalculator.Calculate` (`DiscardedLots`, `HasPhantomLots`)

Dieselbe Basis bezieht `ReturnAnalysisService.LoadPostingsAsync` für die
Einzelwertpapier-Renditeanalyse; die Diagnose wird dort jedoch nicht
angezeigt (sie ist dem Depot-Analysebericht vorbehalten). `SecurityService`
verwendet denselben Lade- und Positionspfad für `SecurityDto.OpenQuantity`
und damit auch für die öffentliche API und das MCP-Wertpapier-Tool.

### 3. Kacheln rendern

Oberhalb des Kachelrasters rendert `PortfolioAnalysisReportPage.razor` zuerst
`PortfolioDataQualityNotice` mit `PortfolioAnalysisReportDto.DataQuality`, danach
`PortfolioFxQualityNotice` mit `PortfolioAnalysisReportDto.FxQuality` und anschließend
`PortfolioManualFxRatesPanel`.

`PortfolioFxQualityNotice` zeigt bei vorhandenen FX-Metadaten immer eine
Zusammenfassung (vollständig oder unvollständig), weil auch Ersatzkurse und
Wertpapierkursdaten transparent bleiben sollen. In aufklappbaren
`<details>`-Bereichen rendert die Komponente eine Positionsbewertungstabelle
(Wertpapier, Währung, Wertpapierkursdatum, nativer Wert, FX-Kurs, EUR-Wert,
Status) sowie eine begrenzte Tabelle der deduplizierten FX-Verwendungen
(Stichtag, Kursdatum, Kurs, Quelle, Alter/Status). Manuelle, stichtagsgenaue,
Ersatz- und fehlende Kurse werden über die Statuswerte unterschieden.

`PortfolioManualFxRatesPanel` bindet Währung, Datum und `RatePerEur` an das
ViewModel und ruft `SaveManualFxRateAsync` auf. Das ViewModel validiert
minimale Eingaben, sendet `PUT /api/currency-exchange-rates/manual` über
`IApiClient.CurrencyExchangeRates_UpsertManualAsync`, lädt danach manuelle
Kurse und Bericht neu und zeigt Fehler lokalisiert an. Vorhandene manuelle
Kurse werden darunter tabellarisch mit Währung, Datum, Kurs und optionaler
Änderungszeit angezeigt.

Sind bei `PortfolioDataQualityNotice` sowohl `EliminatedPairs` als auch
`Inconsistencies` leer, rendert diese Komponente nichts. Sonst zeigt sie bei
vorhandenen `EliminatedPairs` eine neutrale Infozeile mit Anzahl je Buchungsart
und bei vorhandenen `Inconsistencies` zusätzlich eine Warnung mit einer
Tabellenzeile je Wertpapier, Inkonsistenzart und Wirksamkeitszustand (Spalten
Wertpapier, Art, Anzahl Buchungen, Wirkung, Zeitraum); der Wertpapiername
verlinkt relativ auf `card/securities/{id}`.
Ein `KpiInfoButton` zeigt die zu den vorhandenen Arten passenden
Erläuterungstexte.

`PortfolioAnalysisReportPage.razor` iteriert anschließend
`CurrentConfiguration.TileOrder`, gefiltert auf `ActiveTileIds`, und rendert
je `PortfolioTileId` die passende Kachel-Komponente: `PortfolioStructureCard`,
`PortfolioPerformanceCard`, `PortfolioCashflowCard`,
`PortfolioDepotDevelopmentCard` bzw. `PortfolioRiskCard`. Jede Kachel bettet
ihren Inhalt in die generische `PortfolioKpiCard` (Titel + Body) ein.

Für die visuelle Darstellung nutzen die Kacheln drei generische
Diagramm-Komponenten aus `FinanceManager.Web/Components/Shared/`:
- `DonutChart` (Ringdiagramm mit Legende und Zentrumswert) — Asset Allocation
  in `PortfolioStructureCard`.
- `MiniBarChart` (kompaktes Balkendiagramm) — jährliche Renditen in
  `PortfolioPerformanceCard` sowie Netto-Einzahlungen/Netto-Dividenden/realisierte
  Gewinne in `PortfolioCashflowCard`.
- `PortfolioBarLineChart` (kombiniertes SVG-Linien-/Balkendiagramm mit
  getrennt skalierten Serien — die Linie nutzt die volle Zeichenhöhe, die
  Balken die untere Hälfte —, Legende und `<title>`-Tooltips je
  Datenpunkt) — Jahresserie in `PortfolioDepotDevelopmentCard` im Modus
  „Jahresanfangswert".
- `PortfolioGroupedBarChart` (SVG-Gruppenbalkendiagramm mit zwei Balken
  je Datenpunkt auf gemeinsamer Skala, Basislinie bei 0, Legende und
  `<title>`-Tooltips) — Ein-/Auszahlungen und Netto-Dividenden je Jahr in
  `PortfolioDepotDevelopmentCard` im Modus „Eingezahltes Kapital".

`PortfolioDepotDevelopmentCard` erhält die Jahresserie als Parameter
`Data` (`PortfolioDepotDevelopmentDto`) und hält die beiden
Auswahlwerte als komponenteninternen Zustand (private Enums
`DepotDevelopmentPeriodFilter` und `DepotDevelopmentYieldBasis`). Der
Zeitraum-Filter begrenzt die Anzeige clientseitig auf die letzten 5
bzw. 10 Jahre — verankert am letzten Jahr der Serie, damit auch eine in
der Vergangenheit endende Depot-Historie ihre Abschlussjahre zeigt.

Im Modus „Jahresanfangswert" zeigt die Jahrestabelle Depotwert,
Veränderung (absolut/prozentual), Netto-Dividende und Rendite
(`NetDividends / YearStartValue`; `—` bei Basis 0). Der
Tabellen-Wrapper `.portfolio-dev-table-wrap` ist ein CSS-Container
(`container-type: inline-size`): unter ~560 px Kachelbreite blendet
eine Container-Query die Spalten „Veränderung %" und „Netto-Dividende"
aus und fasst ihre Werte als zweiten Wert in den Zellen
„Dividende/Depotwert" bzw. „Veränderung €/%" zusammen — vier Spalten,
gesteuert durch die zur Verfügung stehende Kachelbreite statt der
Viewport-Breite (zusätzlich greift bei schmalem Viewport eine
Media-Query als Fallback). Die Tabelle arbeitet mit
`table-layout: fixed` und `overflow-x: hidden`, sodass horizontales
Scrollen in keinem Fall entsteht.

Im Modus „Eingezahltes Kapital (Yield on Cost)" wechselt die Kachel auf
`PortfolioGroupedBarChart` (Balken `NetFlow` und `NetDividends` je Jahr)
und eine Vier-Spalten-Tabelle: Jahr, Summe der Ein-/Auszahlungen
(kumulierter `NetFlow` über die gesamte Historie bis zur jeweiligen
Zeile, clientseitig berechnet), Netto-Dividende und Rendite
(`NetDividends / kumulierter NetFlow`; `—` bei Basis 0). Der Wechsel der
Rendite-Basis erfolgt ohne Server-Roundtrip; die Fußnote unter der
Tabelle wechselt auf den modusspezifischen Text.

Beide Auswahlwerte werden bei Änderung über `IJSRuntime` in den
`localStorage` des Browsers geschrieben (Schlüssel
`fm.portfolio.dev.yieldBasis` und `fm.portfolio.dev.period`) und in
`OnAfterRenderAsync(firstRender)` wieder eingelesen, sodass die letzte
Auswahl beim nächsten Seitenaufruf wiederhergestellt wird. Der Zugriff
ist try/catch-geschützt und prerender-sicher; der Speicher-Mechanismus
ist unabhängig vom optionalen KPI-Cache und wird im Impressum
(Rechtliches-Seite) dokumentiert.

Kennzahlen mit einer sinnvollen Herleitung (z. B. Gesamtmarktwert, investiertes
Kapital, unrealisierter Gewinn/Verlust, TWR, YTD-Rendite, Netto-Einzahlungen,
Dividenden) binden zusätzlich `KpiInfoButton` ein: Ein Info-Button öffnet ein
Overlay-Panel (`role="dialog"`) mit der Erklärung als Text, Formel oder
Tabelle. Die Erklärungen zum Gesamtmarktwert und zum unrealisierten
Gewinn/Verlust nutzen beide das DTO-Feld `AllPositions` und die gemeinsame
Komponente `PositionsExplanationTable` (Positionsliste mit Marktwert bzw.
Gewinn/Verlust je Position, optional farblich hervorgehoben über
`ColorizePositiveNegative`) in einem scrollbaren Container
(`.kpi-explanation-scroll`), bei Überschreitung von 200 Einträgen mit „und N
weitere"-Hinweis. Die Top-Positionen-Tabelle in der Kachel selbst zeigt nur
noch Name, Marktwert und Anteil — die unrealisierten Gewinne/Verluste sind
ausschließlich in der Erklärung verfügbar. Die Erklärung zum investierten
Kapital nutzt `InvestedCapitalBreakdown` und zeigt je Wertpapier ein
Akkordeon-Element (`<details>/<summary>`) mit den zugehörigen FIFO-Lots,
ebenfalls gedeckelt auf 200 Einträge.

### 4. Konfiguration bearbeiten (Edit-Mode)

1. Klick auf den Ribbon-Button "Bearbeiten" ruft
   `PortfolioAnalysisReportPageViewModel.EnterEditModeAsync()` auf, das die
   aktuelle Konfiguration neu lädt und `IsEditMode = true` setzt.
2. Die Seite kopiert `TileOrder`/`ActiveTileIds` in lokale Bearbeitungslisten
   (`_editOrder`, `_editActive`) und zeigt je Kachel eine Checkbox
   (Sichtbarkeit) sowie Auf-/Ab-Buttons (Reihenfolge über `MoveTile`, das zwei
   benachbarte Listeneinträge vertauscht).
3. Klick auf "Speichern" (`SaveAsync`) baut aus den lokalen Listen ein
   `PortfolioKpiConfigurationRequest` (`ActiveTileIds` = markierte Kacheln in
   `_editOrder`-Reihenfolge, `TileOrder` = vollständige `_editOrder`-Liste) und
   ruft `PortfolioAnalysisReportPageViewModel.SaveConfigurationAsync` auf.
4. `SaveConfigurationAsync` sendet `POST /api/portfolio/kpi-configuration`.
   `PortfolioAnalysisReportController.SaveKpiConfigurationAsync` validiert
   (mindestens eine aktive Kachel; `TileOrder` enthält alle aktiven Kacheln
   ohne Duplikate), persistiert über
   `IPortfolioKpiConfigurationRepository.UpsertAsync` und ruft anschließend
   `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync` auf.
5. Das ViewModel setzt `IsEditMode = false` und lädt den Bericht per
   `GET /api/portfolio/analysis-report` neu — durch die vorangegangene
   Invalidierung wird er dabei frisch berechnet.

Beteiligte Komponenten: `PortfolioAnalysisReportPage.razor`,
`PortfolioAnalysisReportPageViewModel.EnterEditModeAsync` /
`SaveConfigurationAsync` / `CancelEditMode`,
`PortfolioAnalysisReportController.SaveKpiConfigurationAsync`,
`IPortfolioKpiConfigurationRepository.UpsertAsync`,
`IPortfolioAnalysisReportCacheService.InvalidateCacheAsync`

### 5. Cache-Invalidierung durch andere Vorgänge

Zusätzlich zur expliziten Invalidierung beim Speichern der Konfiguration wird
der Cache an mehreren Stellen automatisch verworfen:

- `SecurityPriceService.CreateAsync` und `SecurityPriceService.UpsertDailyPricesAsync`
  rufen nach dem Speichern neuer/geänderter Kurse
  `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync` auf (nur wenn
  tatsächlich Einträge eingefügt oder aktualisiert wurden).
- `PostingReversalService.ReversePostingAsync` ruft nach erfolgreichem
  Commit der Stornobuchungen `InvalidateCacheAsync` auf, wenn mindestens eine
  der betroffenen Buchungen `Kind == PostingKind.Security` ist.
- `ManualCurrencyExchangeRatesController.UpsertAsync` invalidiert nach dem
  erfolgreichen benutzerbezogenen Upsert den Berichts-Cache desselben
  Benutzers, damit der neue manuelle Fallback-Kurs bei der nächsten Anzeige
  wirksam wird.

Der Ribbon-Button "Aktualisieren" auf der Berichtsseite
(`PortfolioAnalysisReportPageViewModel.RefreshReportAsync`) ruft
`POST /api/portfolio/cache/reset` auf und lädt danach neu — das erzwingt eine
Neuberechnung unabhängig vom Auslöser.

`IPortfolioAnalysisReportCacheService` wird beiden Services als optionale
Abhängigkeit injiziert (`= null` Default), damit bestehende Tests/Aufrufer
ohne Portfolio-Cache-Registrierung weiter funktionieren.

## Diagramm

```mermaid
flowchart TD
    A[GET /api/portfolio/analysis-report] --> B{Cache-Eintrag gueltig?}
    B -- Ja --> C[Gecachten Report zurueckgeben]
    B -- Nein --> D[PortfolioAnalysisReportService berechnet Report]
    D --> E[Report als JSON in ReportCacheEntry speichern]
    E --> C

    F[Preis-Import/-Eingabe] --> G[InvalidateCacheAsync]
    H[Buchungsstorno mit Security-Buchung] --> G
    I[KPI-Konfiguration speichern] --> G
    M[Manuellen FX-Kurs speichern] --> G
    J[Ribbon 'Aktualisieren'] --> G
    G --> K[ReportCacheEntry geloescht]
    K --> A
```

## Fehlerbehandlung

- Schlägt `LoadReportAsync`, `EnterEditModeAsync`, `SaveConfigurationAsync`
  oder `RefreshReportAsync` fehl, fängt das ViewModel die Exception ab und
  setzt den Fehlerzustand über `SetError(ApiClient.LastErrorCode, ApiClient.LastError)`;
  die Seite bleibt im vorherigen Zustand.
- `SaveKpiConfigurationAsync` liefert `400 Bad Request` (`ValidationProblem`),
  wenn keine Kachel aktiv ist oder `TileOrder` nicht exakt die aktiven Kacheln
  ohne Duplikate enthält.
- Kann der gecachte JSON-Wert nicht deserialisiert werden (`null` nach
  `JsonSerializer.Deserialize`), wird der Bericht wie bei einem Cache-Miss neu
  berechnet.
- `ManualCurrencyExchangeRatesController.UpsertAsync` liefert
  `400 Bad Request` (`ValidationProblem`) bei ungültiger Währung, `EUR`,
  zukünftigem Datum oder nicht positivem Kurs. Der globale Referenzpool bleibt
  in jedem Fall unverändert.
- Fehlen FX-Kurse, wirft der Bericht keine Ausnahme. Er rechnet die übrigen
  Positionen weiter und markiert die fehlende Bewertung in `FxQuality`; ein
  stiller 1:1-Fallback ist ausdrücklich nicht vorgesehen.

## Goldenes Kreuz

```mermaid
flowchart TD
    A[GoldenCrossWidget auf /card/securities/{id}] --> B[GET /api/securities/{id}/golden-cross]
    B --> C[GoldenCrossService.GetAsync]
    C --> D[Bis zu LongWindow*3 Schlusskurse laden]
    D --> E[GoldenCrossAnalyzer.Analyze]
    E --> F[GoldenCrossDto: Phase, SMA50/200, Kreuzungsdatum, Einstiegsfenster, Retest, Trend]
    G[ISecurityPriceUpdateService nach Kursabruf] --> H[GoldenCrossService.EvaluateAndNotifyAsync]
    H --> E
    H --> I{Phase > GoldenCrossNotifiedPhase?}
    I -- ja --> J[Notification HomePage, Trigger security:golden-cross:{id}]
    I -- nein --> K[keine Aktion]
```

- Das Widget rendert nur bei `Approaching`/`Crossed`; bei `Far`/`InsufficientData`
  bleibt die Karte ohne Goldenes-Kreuz-Box.
- Fenster und Annäherungsschwelle sind über den Abschnitt `GoldenCross` in
  `appsettings.json` konfigurierbar (`GoldenCrossOptions`):

```json
"GoldenCross": {
  "ShortWindow": 50,
  "LongWindow": 200,
  "ApproachThresholdPercent": 3
}
```

Fachliche Details: [Statistikfeld „Goldenes Kreuz"](goldenes-kreuz.md),
[Business Rules](business-rules.md).
