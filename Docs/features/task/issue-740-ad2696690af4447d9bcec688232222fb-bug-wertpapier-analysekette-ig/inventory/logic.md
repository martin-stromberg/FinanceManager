# Logik – Wertpapier-Analysekette und Storno-Erzeugung

Nur Fakten: Dateien, Methoden, Zeilen (Stand `007cad7b`). Abschnitt „Beobachtete Wirkung" beschreibt, was sich aus dem Code ergibt; er ist nicht durch Tests belegt, sofern in [tests.md](tests.md) nicht ausdrücklich vermerkt.

---

## 1. Laden von Wertpapierbuchungen – alle Stellen

| # | Stelle | Storno-Filter | Ergebnis |
|---|--------|---------------|----------|
| A | `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs` – `LoadPositionsAsync` (L82–137) | **keiner** | Alle Postings mit `SecurityId` in eigenen Wertpapieren und `SecuritySubType != null` (L99–105, sortiert nach `BookingDate`, `Id`) → `SecurityTransaction` (L114–116) → `_fifo.Calculate` pro Position (L129). |
| B | `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs` – `LoadPostingsAsync` (L1272–1299) | `ReversedByPostingId == null && ReversalForPostingId == null` (L1287–1288) | Einziger vorhandener Storno-Filter. Entfernt **beide** Seiten jeder Storno-Verknüpfung auf Posting-Ebene, ohne Konsistenzprüfung (ein halber Rest wird ebenfalls still entfernt) und ohne Diagnose. |
| C | `PortfolioAnalysisReportService.LoadDepotCashBalanceAsync` (L139–185) | keiner | Nutzt Postings mit `GroupId` der Wertpapiergruppen → Bankposten → `Accounts.CurrentBalance`. Kein `SecurityTransaction`. |

Aufrufstellen von B (`ReturnAnalysisService.LoadPostingsAsync`) innerhalb der Klasse:
L189 (`ComputeReturnSummaryAsync`), L326 (`ComputeSparklineDataAsync`), L355 (`ComputeDetailedMetricsAsync`), L474 (`ComputePeriodicReturnsAsync`), L612 (`ComputeCashflowTimelineAsync`), L653 (`ComputePerformanceChartDataAsync`), L722 (`ComputeBenchmarkComparisonAsync`), L824 (`ComputeKpiBreakdownsAsync`).

Aufrufstellen von A: einzige Stelle `GetPortfolioAnalysisReportAsync` (L52), das wiederum aus `PortfolioAnalysisReportCacheService.GetPortfolioReportAsync` und dem Controller `FinanceManager.Web/Controllers/PortfolioAnalysisReportController.cs` erreicht wird.

Weitere Vorkommen von `new SecurityTransaction(` im Produktivcode: nur A (L116) und B (L1291). Andere Stellen (Tests) siehe [tests.md](tests.md).

Hinweis: Die Einzelwertpapier-Renditeanalyse (B) und der Portfoliobericht (A) besitzen **keine gemeinsame Ladeklasse**; die Filterlogik existiert nur in B.

---

## 2. Storno-Erzeugung (nicht Gegenstand der Änderung)

Es gibt zwei Erzeuger: den Storno-Service (dieser Abschnitt) und das automatische Ersetzen vorläufiger Buchungen (§2a).

Datei: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` (Interface `FinanceManager.Application/Postings/IPostingReversalService.cs`)

| Methode | Zeilen | Inhalt |
|---------|--------|--------|
| `ReversePostingAsync` | L53–248 | Ablauf: Owner-Prüfung (L76–88), `CanReverseAsync` (L91), Transaktion ReadCommitted (L116), Storno-Gruppe bilden (L136–146), Teilstorno-Schutz `anyAlreadyReversed` (L147–151), neue `GroupId` für alle Storno-Buchungen (L155), Erzeugung (L156–158), atomarer Claim der Originale (L165–168), `SaveChangesAsync` (L171), Storno-Statement-Draft (L174–179), Aggregat-Upsert (L182–187), Portfolio-Cache-Invalidierung (L198–201), Commit (L204), Return-Analysis-Cache-Invalidierung nach Commit (L233–239). |
| `CanReverseAsync` | L328–394 | Validierung: NotFound, OwnerNotResolvable, InconsistentOwners, NotAuthorized, AlreadyReversed (L368), IsReversal (L374), PartiallyReversedGroup (L380–384), NoBankDraftSource (L387). |
| `GetRelatedPostingsAsync` | L397–417 | Gruppe = Postings mit gleicher `GroupId` ohne das Original; `GroupId == Guid.Empty` → leer. |
| `GetPostingGroupAsync` | L420–437 | Gruppe inkl. Original. |
| `ClaimOriginalPostingForReversalAsync` | L450–471 | Setzt `SetReversedBy`; bei relationaler DB atomares `ExecuteUpdateAsync` mit `ReversedByPostingId == null` (Concurrency-Primitive). |
| `CreateReversalPosting` | L479–504 | Storno-Buchung: `amount: -original.Amount` (L492), `quantity: -original.Quantity` (L497), `securitySubType` unverändert (L496), `securityId` unverändert (L489), Datum unverändert, `SetGroup(newGroupId)` (L500), `SetReversalFor(original)` (L501). |
| `CreateReversalStatementDraftAsync` | L516–593 | Erzeugt Draft mit Originalbetrag der Bankbuchung; Sicherheits-Assignment aus Gruppe (Fee/Tax-Summen per `Math.Abs`, L573–579). |
| `ResolveGroupOwnersAsync` | L621–671 | Fail-closed Owner-Auflösung. |
| `ResolveReversalStatementDraftSource` | L681–689 | Bankposten der Gruppe. |

Invarianten (aus Code):
- Storno ist **gruppenweise All-or-nothing**: die komplette Gruppe inkl. Gebühren/Steuern wird storniert (L136–146, L156).
- Storno-Buchungen erhalten **eine neue `GroupId`** (L155, L500), die nicht mit der Gruppe des Originals übereinstimmt. Original ↔ Storno sind nur über `ReversedByPostingId`/`ReversalForPostingId` verknüpft.
- Eine Storno-Buchung ist selbst nicht stornierbar (`IsReversal`, L374).
- Ein Posting kann höchstens einmal storniert werden (`SetReversedBy` wirft bei Doppel-Storno, `Posting.cs` L408–423).

### 2a. Zweiter Storno-Erzeuger: Ersetzen vorläufiger Buchungen

(Ergänzt am 2026-12-22 nach der Planprüfung.)

Datei: `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs`, Methode `ReversePreliminaryPostingsAsync` (L65–115, privat). Einziger Aufrufer: `StatementDraftService.BookCoreAsync` (L2546–2549), wenn der gebuchte Entwurf nicht vorläufig ist. Der Anwender erhält vorher die Warnung `PRELIMINARY_POSTINGS_WILL_BE_REVERSED` (L2338–2342).

| Schritt | Zeilen | Inhalt |
|---------|--------|--------|
| Auswahl | L67–79 | Vorläufige, nicht stornierte Bankbuchungen des Kontos; dazu alle nicht stornierten Buchungen ihrer Gruppen, auch Wertpapier-, Gebühren- und Steuerbuchungen. |
| Cache-Vormerkung | L81–84 | Betroffene Wertpapier-Ids für die Invalidierung des Einzelanalyse-Caches. |
| Gegenbuchung | L88–105 | `amount: 0m`, `quantity: null`, `securitySubType`, `securityId` und Datum unverändert, `SetIsPreliminary(false)`, **eigene** neue `GroupId` je Buchung. |
| Original | L108 | `ZeroAmount()`: `Amount = 0`, bisheriger Betrag in `OriginalAmount` (`Posting.cs` L495–504). `Quantity` und `IsPreliminary = true` bleiben erhalten. |
| Verknüpfung | L109–110 | `SetReversedBy` und `SetReversalFor`, also gegenseitig. |

Vergleich der beiden Erzeuger:

| Merkmal | `PostingReversalService` | `ReversePreliminaryPostingsAsync` |
|---------|--------------------------|-----------------------------------|
| Auslöser | Anwender oder MCP | Buchen eines echten Auszugs |
| Betrag Original / Gegenbuchung | unverändert / negiert | 0 / 0 |
| Menge Original / Gegenbuchung | unverändert / negiert | unverändert / `null` |
| `GroupId` der Gegenbuchungen | eine gemeinsame neue | eine neue je Buchung |
| `IsPreliminary` des Originals | beliebig | `true` |

Beobachtete Wirkung (aus Code abgeleitet, nicht durch Tests belegt):
- **Portfoliobericht, vorläufiger Kauf:** Das Original erzeugt in `ProcessBuy` ein Lot mit voller Menge und Kosten 0. Die Gegenbuchung ohne Menge baut nichts ab, auch nicht in `SharesHeldOnDate`. Mit der echten Buchung zählt der Bestand doppelt.
- **Portfoliobericht, vorläufiger Verkauf:** Das Original verbraucht Lots bei Erlös 0 zusätzlich zum echten Verkauf.
- **Dividende, Gebühr, Steuer:** Betrag 0 auf beiden Seiten, daher ohne Wirkung.
- **Einzelanalyse:** Der Filter in `LoadPostingsAsync` entfernt beide Seiten.
- Eine manuell über `PostingReversalService` stornierte vorläufige Buchung hat die reguläre, negierte Form und wird später nicht erneut ersetzt (Filter L68, L78).

### 2b. Einseitige Verknüpfungen durch den Backup-Import

`FinanceManager.Infrastructure/Setup/SetupImportService.cs` L1467–1468 ordnet `ReversedByPostingId` und `ReversalForPostingId` getrennt neu zu. Ist die referenzierte Buchung nicht importiert, wird nur dieser eine Verweis `null`.

---

## 3. FIFO-Berechnung

Datei: `FinanceManager.Application/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs` (Interface `IFifoCostBasisCalculator.cs`, Methode `Calculate` L18)

| Methode | Zeilen | Verhalten |
|---------|--------|-----------|
| `Calculate` | L23–122 | Leere Eingabe → Nullresultat (L25–36). Sortierung `Date`, dann `Type`, dann `Id` (L42–46). Dispatch L60–88: `Buy`→`ProcessBuy`, `Sell`→`ProcessSell`, `Fee`→`ProcessFee`, `Dividend`/`Tax` werden ignoriert (L77–80), unbekannte Typen nur Debug-Log (L82–86). Remaining Lots: nur `Quantity > 0` (L97). `TotalCostBasis` = Lot-Kosten + `standaloneFeeTotal` (L111). |
| `ProcessBuy` | L128–155 | `quantity <= 0` → **kein Lot, keine Registrierung** (L135–141). Sonst Lot mit Kosten `abs(Amount)` (L144), Registrierung `groupIdToLot[GroupId]` (L150). |
| `ProcessSell` | L157–225 | `sellQuantity = Math.Abs(Quantity)` (L166); `Quantity <= 0` (nach Abs) → Überspringen (L168–174). Verbrauch FIFO aus `lotQueue` (L180–202). Oversell → Warnung (L204–215). `gain = Amount − costOfSold` (L217). |
| `ProcessFee` | L227–255 | `abs(Amount)` (L231). Passt `GroupId` auf registriertes Buy-Lot → Kosten zum Lot addiert (L233–243), sonst `StandaloneFeeTotal` (L244–254). |
| `MutableFifoLot` | L261–284 | Interne veränderliche Lot-Repräsentation. |

Konventionsfakt: Der Kommentar in `ProcessSell` (L164) nennt „Sell Quantity is stored as a negative value", der Code nutzt aber `Math.Abs`, damit **Vorzeichen egal** ist.

### Beobachtete Wirkung (aus Code abgeleitet, nicht durch Tests belegt)

- **Storno Kauf:** Storno-Buy hat `Quantity < 0` → `ProcessBuy` erstellt kein Lot, **das Original-Lot bleibt im Queue** (kein Gegenstück verbraucht es). Folge: stornierter Kauf bleibt als offenes Lot erhalten (Phantom).
- **Storno Verkauf:** Storno-Sell hat positive Quantity (negiert aus negativer Verkaufsmenge, siehe [models.md](models.md)). `ProcessSell` nutzt `Math.Abs` → der Storno wird wie **zusätzlicher Verkauf** verbucht (verbraucht weitere Lots, negativer Erlös).
- **Storno Gebühr:** Storno-Fee trägt die neue `GroupId` des Storno-Vorgangs; dieser Gruppe ist kein Buy-Lot zugeordnet (Storno-Buy wird nicht registriert) → Storno-Fee wird als **StandaloneFee** mit `abs` zu `TotalCostBasis` addiert.

---

## 4. Bestand (`SharesHeldOnDate`) und Bewertung

Datei: `FinanceManager.Application/Securities/ReturnAnalysis/SecurityValuationHelper.cs`

| Methode | Zeilen | Verhalten |
|---------|--------|-----------|
| `SharesHeldOnDate(IReadOnlyList<SecurityTransaction>, DateTime)` | L17–27 | Iteriert in übergebener Reihenfolge, `break` bei `Date > date` (L22). `Buy` → `shares += Quantity ?? 0` (L23). `Sell` → `shares -= Math.Abs(Quantity ?? 0)` (L24). Ergebnis `Math.Max(0, shares)` (L26). |
| `LatestPriceOnOrBefore(prices, date)` | L35–44 | Letzter Kurs ≤ Datum, sonst 0. |

Beobachtete Wirkung:
- **Storno Kauf:** Original `+q`, Storno `−q` → Summe 0 ✔ (signbasierte Neutralisierung funktioniert hier; vgl. Anforderung).
- **Storno Verkauf:** Storno-Sell mit positiver Quantity wird durch `Math.Abs` **erneut subtrahiert** → zusätzlicher Bestandsabzug (nicht neutralisiert).
- Der Clamp `Math.Max(0, …)` (L26) verdeckt negative Zwischenstände.

Verwendungsstellen (alle):
- `PortfolioAnalysisReportService.GetPortfolioValueOnDate` (L345, Wert je Stichtag)
- `PortfolioAnalysisReportService.GetSeriesYearRange` (L418, Bestand heute)
- `ReturnAnalysisService.ComputeSharesHeldOnDate` (L1640–1644, Delegat) → genutzt in `ComputePeriodicReturnsAsync` (L497), `ComputeBenchmarkComparisonAsync` (L728), `BuildTwrPeriods` (L1555, L1556, L1581), `ComputePerformanceChartDataAsync` (L683), `BuildSparklinePoints` (L1606), `BuildPortfolioValueSeries` (L1628), `GetPortfolioValueOnDate` (L1684).

Abweichung innerhalb des Portfolioberichts (Fakt): `BuildStructure` (L209) bewertet mit `Fifo.TotalSharesHeld` (FIFO-Lots), die Zeitreihe (`GetPortfolioValueOnDate`, L345) mit `SharesHeldOnDate`. Beide Bestandsdefinitionen laufen auseinander, sobald Storno-Buy-Lots (Phantom) oder Storno-Sells vorkommen.

---

## 5. Cashflow-, Dietz- und Jahresrendite

### 5a. Portfolioebene – `PortfolioAnalysisReportService.cs`

| Methode | Zeilen | Inhalt |
|---------|--------|--------|
| `BuildPerformance` | L287–330 | Jahres- und Monatsschleifen; ruft `ComputePeriodMetrics`; TWR über `_calc.CalculateTwr` (L327). |
| `GetPortfolioValueOnDate` | L340–350 | Σ Bestand (`SharesHeldOnDate`) × letzter Kurs. |
| `ExternalCashflowInPeriod` | L360–373 | **Bemerkenswert:** `Buy` und `Fee` → `+Math.Abs(Amount)` (L368); `Sell` → `−Amount` (L369). Dividende/Steuer ausgeschlossen. Keine Storno-Logik. |
| `ComputePeriodReturn` | L383–388 | Modified Dietz `(End − Start − CF) / (Start + 0.5·CF)`, `null` bei Nenner 0. |
| `ComputePeriodMetrics` | L394–402 | Start (Tag vorher), Ende, CF, Rendite. |
| `GetSeriesYearRange` | L412–424 | Erstes Jahr, letztes Jahr (heute, wenn Bestand > 0, sonst letzte Transaktion), `sharesHeldToday`. |
| `GetYearReferenceDate` | L429–434 | YTD-Kennzeichen, Referenzdatum. |
| `BuildCashflow` | L440–480 | Siehe 5b. |
| `BuildDepotDevelopment` | L491–539 | Siehe 5c. |

### 5b. Kachel „Dividenden (dieses Jahr)" und Cashflow-KPIs

`BuildCashflow` (L440–480):
- `netDeposits` (L461–462): `Buy` → `Σ|Amount|`, minus `Sell` → `ΣAmount` (nur laufendes Jahr). **Fee nicht enthalten.**
- `dividends` (L464): `Σ Dividend.Amount` (**brutto**, Steuern werden nicht abgezogen).
- `realizedGains` (L466–470): FIFO-Differenz `p.Fifo.RealizedGains − _fifo.Calculate(beforeYear).RealizedGains`.
- `liquidityRatio` über `CalculateLiquidityRatio` (L541–550).

Darstellung:
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioCashflowCard.razor` L21–26 (Label `PortfolioReport_Dividends`, Wert `Data.DividendsCurrentYear.ToString("N2")`), L69 (Chart-Punkt).
- Label: `FinanceManager.Web/Resources/Pages.de.resx` L813–814 → „Dividenden (dieses Jahr)"; en: `Pages.en.resx` L813–814 → „Dividends (this year)".
- Erklärtext: `Pages.de.resx` L891–892 → „… (brutto, vor Steuern)." Erklärtext en: nicht geprüft.

Gegenstück Netto (bereits vorhanden, Depotentwicklung):
- `BuildDepotDevelopment` L514–519: `netDividends = Σ Dividend.Amount − Σ|Tax.Amount|` je Jahr.
- Darstellung `FinanceManager.Web/Components/Pages/Portfolio/PortfolioDepotDevelopmentCard.razor` (L40–99, `NetDividends`).

Einzelwertpapier-Ebene (netto/brutto):
- `ReturnAnalysisService.ComputeReturnSummaryAsync` L210–217: `netDividends = Σ Dividend − Σ|Tax|` (alle Tax-Buchungen des Wertpapiers, ohne Gruppen-/Zeitraumzuordnung).
- `ComputeDetailedMetricsAsync` L368–377: analog; `DividendYieldCurrentYear` L442–447 auf **Brutto**.
- `ComputeKpiBreakdownsAsync` L851–853 (Netto) und Positionsliste `netDividendItems` L943–961 (Tax über `GroupId` an Dividende gekoppelt, sonst am Ende nach Datum).
- `BuildIrrTimelineItems` L1446–1454 (Netto über `GroupId`).
- `BuildAnnualDividends` L1695–1718 (Brutto/Steuern/Netto je Jahr, Steuer per Jahr ohne GroupId-Bezug).
- `ComputeCashflowTimelineAsync` L603–642: Rohsummen je Typ (keine Netto-Bildung).

### 5c. Einzelwertpapier-Dietz

`ReturnAnalysisService.ComputeModifiedDietz` L557–601 (privat, statisch): `Buy`/`Fee` → `+|Amount|`, `Sell` → `−Amount` (L585–587), gewichtet nach Tagesanteil (L590–594). Gleiche Semantik wie `ExternalCashflowInPeriod`, aber separate Implementierung (Duplikat). `BuildTwrPeriods` L1512–1590 nutzt nur Buy/Sell (Dividenden keine Cashflows). `BuildIrrCashflows` L1375–1397 nutzt alle Buchungen inkl. Storno-Beträge.

### 5d. Gemeinsame Berechnungsdienste (Application)

Datei: `FinanceManager.Application/Securities/ReturnAnalysis/ReturnCalculationService.cs` (Interface `IReturnCalculationService.cs`): `CalculateTotalReturn` (L18), `CalculateTwr` (L29), `CalculateIrr` (L41), `CalculateCagr` (L52), `CalculateVolatility` (L60), `CalculateMaxDrawdown` (L70), `CalculateSharpeRatio` (L81), `CalculateDividendYield` (L91), `CalculateTaxRate` (L101). Keine Storno-Logik.

---

## 6. Depotentwicklung (Jahresreihe)

`PortfolioAnalysisReportService.BuildDepotDevelopment` L491–539:
- Je Jahr: Endwert (`GetPortfolioValueOnDate`), `netDividends` (L514–519), `netFlow` (Buy `Σ|Amount|` − Sell `ΣAmount`, L521–526), kumulierte FIFO-Kostenbasis je Position bis Referenzdatum (`_fifo.Calculate(p.Transactions.Where(Date <= ref))`, L528–529), Startwert des ersten Jahres = kumuliertes investiertes Kapital (L532).
- Hinweis: FIFO wird pro Position und pro Jahr neu auf Teilmengen berechnet.

---

## 7. Cache-Mechanismus Portfoliobericht

Datei: `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs` (Interface `FinanceManager.Application/Portfolio/IPortfolioAnalysisReportCacheService.cs`)

- Klasse: `PortfolioAnalysisReportCacheService` (datenbankbasiert, über `AppDbContext.ReportCacheEntries`).
- Konstanten: `CacheKeyPrefix = "portfolio-analysis-report"`; `CacheSchemaVersion = "7"` (Kommentar: Version des DTO-Formats, bei Änderung hochzählen; alte Einträge werden als Cache-Miss behandelt).
- `GetPortfolioReportAsync`: Treffer nur wenn `!NeedsRefresh`, `CacheValidUntilUtc >= now` und `Parameter == "7"` (Cache-Hit → Deserialisierung). Sonst Neuberechnung über `IPortfolioAnalysisReportService`, Speicherung (`Update` bzw. neuer Eintrag), `SaveChangesAsync`.
- `InvalidateCacheAsync`: löscht Eintrag, `SaveChangesAsync`.
- Schlüssel: `BuildCacheKey` → `portfolio-analysis-report-{userId:N}`.

Versionierungs-Mechanismus **bereits vorhanden** (`CacheSchemaVersion`); eine Änderung der Berechnung ohne Anheben der Version würde alte Einträge weiter ausliefern.

Invalidierungsstellen:
- `PostingReversalService.ReversePostingAsync` L198–201 (vor Commit, nur wenn Gruppe Wertpapierbuchungen enthält).
- `StatementDraftService.InvalidatePortfolioAnalysisReportCacheAfterBookingAsync` (Definition L185; Aufrufe L2763, L2806). Bricht ab, wenn die Buchung keine Wertpapierposten erzeugt hat **und** das Konto `SecurityProcessingEnabled` nicht gesetzt hat (L196). Das Ersetzen vorläufiger Wertpapierbuchungen allein löst die Invalidierung in diesem Fall nicht aus; der Einzelanalyse-Cache wird über die Vormerkung aus §2a trotzdem invalidiert.
- `SecurityPriceService` hält optional `IPortfolioAnalysisReportCacheService` (Konstruktor L34); Verwendung nicht im Detail geprüft.

Konsument: `FinanceManager.Web/Controllers/PortfolioAnalysisReportController.cs` (Feld `_cache`, L22; Konstruktor L33).

### Return-Analysis-Cache (Einzelwertpapier)

- `ReturnAnalysisService.CacheTtl = 1 Stunde` (L15); Schlüssel über `ReturnAnalysisCacheKeys` (`FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisCacheKeys.cs`); Speicher über `IReturnAnalysisCache` (Interface `FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisCache.cs`, `GetOrCreateAsync` L17, `InvalidateAsync` L26) – laut Kommentar memory-backed.
- Invalidierung: `InvalidateCacheAsync(securityId, userId)` L165–169; `InvalidateAllUserCachesAsync` L172–173; ausgelöst aus `PostingReversalService` L231–239 nach Commit.
- Kein Versionsfeld; Schlüssel enthält keine Berechnungsversion.

---

## 8. Netto-/Brutto- und Zuordnungsregeln (Zusammenfassung)

| Ort | Dividende | Steuer | Zuordnung |
|-----|-----------|--------|-----------|
| Portfolio-Kachel „Dividenden (dieses Jahr)" (`BuildCashflow` L464) | brutto | – | Jahr |
| Portfolio-Depotentwicklung (L514–519) | Σ | Σ\|Abs\| | Jahr |
| Einzel: `ComputeReturnSummaryAsync` (L210–217) | Σ | Σ\|Abs\| | gesamtes Wertpapier |
| Einzel: `ComputeKpiBreakdownsAsync` (L943–961) | Σ | über GroupId, Rest am Ende | GroupId |
| Einzel: `BuildAnnualDividends` (L1695–1718) | Σ | Σ\|Abs\| | Jahr |

Relevante Stellen sind Fundstellen für die offenen Fragen 2 (Netto-Zuordnung) und 6 (Umfang der Netto-Umstellung) in `requirement.md`.

---

## 9. Controller/Wrapper

- `FinanceManager.Web/Controllers/PortfolioAnalysisReportController.cs` (Cache-Service als Abhängigkeit, Konsument).
- `FinanceManager.Infrastructure/ServiceCollectionExtensions.cs` L177: `AddScoped<IPortfolioAnalysisReportCacheService, PortfolioAnalysisReportCacheService>`.
- Einzel-Renditeanalyse: Interface `IReturnAnalysisService` (`FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisService.cs`), Konsument `FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs` u. a. (Aufrufe nicht im Detail geprüft).

Verweise: [models.md](models.md), [enums.md](enums.md), [interfaces.md](interfaces.md), [tests.md](tests.md).
