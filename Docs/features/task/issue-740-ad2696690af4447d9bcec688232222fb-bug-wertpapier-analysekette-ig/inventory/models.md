# Datenmodell – Storno und Wertpapier-Analyse

Stand: Ausgangszustand des Branches `task/issue-740-…` (Commit `007cad7b`). Nur Fakten aus dem Code.

## `Posting` (Storno-Felder und Wertpapier-Felder)
Datei: `FinanceManager.Domain/Postings/Posting.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `ReversedByPostingId` | `Guid?` (L318) | Gesetzt auf dem Original, wenn es durch eine Storno-Buchung storniert wurde. |
| `ReversalForPostingId` | `Guid?` (L325) | Gesetzt auf der Storno-Buchung; verweist auf das stornierte Original. |
| `ReversedByUserId` | `Guid?` (L332) | Benutzer, der die Storno-Ausführung angestoßen hat (nur auf Originalen). |
| `ReversedAtUtc` | `DateTime?` (L339) | Zeitpunkt der Storno-Erzeugung (nur auf Originalen). |
| `GroupId` | `Guid` (L177) | Gruppenschlüssel des Geschäftsvorfalls (Buy/Fee/Tax/Dividend/Bank-Posting teilen ihn). |
| `SecurityId` | `Guid?` (L211) | Bezug zum Wertpapier. |
| `BookingDate` | `DateTime` (L216) | Buchungsdatum (wird in Analysen als Datum verwendet). |
| `Amount` | `decimal` (L226) | Betrag. Vorzeichen je Subtyp siehe unten. |
| `SecuritySubType` | `SecurityPostingSubType?` (L250) | Typ der Wertpapierbuchung (`Buy`, `Sell`, `Dividend`, `Fee`, `Tax`). |
| `Quantity` | `decimal?` (L296) | Stückzahl. Bei Verkäufen im Erzeugungspfad negativ (siehe Vorzeichen). |
| `IsPreliminary` / `OriginalAmount` | `bool` / `decimal?` | Kennzeichen einer vorläufigen Buchung; Betrag vor dem Nullsetzen durch `ZeroAmount`. Bleiben nach dem Ersetzen durch einen echten Auszug erhalten (siehe [logic.md §2a](logic.md)). Beide sind im `PostingBackupDto` enthalten. |
| `ParentId` / `LinkedPostingId` | `Guid?` (L303 / L310) | Weitere Verknüpfungen; in den Storno-Analysen nicht verwendet. |

Setter (Storno-Markierung):
- `Posting.SetReversedBy(Posting reversalPosting, Guid userId)` – `Posting.cs` L408–423. Wirft `InvalidOperationException`, wenn bereits storniert; setzt `ReversedByPostingId`, `ReversedByUserId`, `ReversedAtUtc`, ruft `Touch()`.
- `Posting.SetReversalFor(Posting originalPosting)` – `Posting.cs` L432–445. Wirft, wenn bereits Storno; setzt `ReversalForPostingId`.

Konstruktor-Argumente bei Storno-Erzeugung: `PostingReversalService.CreateReversalPosting` (siehe [logic.md](logic.md)).

## `SecurityTransaction` (Analyse-Vertrag, enthält KEINE Storno-Information)
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/ReturnAnalysisInputTypes.cs` L32

```
public sealed record SecurityTransaction(Guid Id, DateTime Date, SecurityPostingSubType Type, decimal Amount, decimal? Quantity, Guid GroupId);
```

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `Id` | `Guid` | Posting-Id; Tiebreaker bei gleichem Datum. |
| `Date` | `DateTime` | Buchungsdatum. |
| `Type` | `SecurityPostingSubType` | Subtyp. |
| `Amount` | `decimal` | Betrag (Vorzeichen wie in der Buchung). |
| `Quantity` | `decimal?` | Stückzahl. |
| `GroupId` | `Guid` | Gruppenbezug für Gebühr/Steuer-Zuordnung. |

Hinweis: Felder `ReversedByPostingId`/`ReversalForPostingId` fehlen vollständig → nachgelagerte Berechnungen können Storno-Paare nicht erkennen (bestätigt die Problembeschreibung in `requirement.md`).

Erzeugungsstellen in Produktivcode:
- `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs` L116 (ohne Storno-Filter)
- `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs` L1291 (mit Storno-Filter, siehe logic.md)
- Weitere Vorkommen nur in Tests (`FinanceManager.Tests/Securities/FifoCostBasisCalculatorTests.cs`).

## `FifoCostBasisResult` / `FifoLot`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/ReturnAnalysisDtos.cs` L27 ff., L42

| Typ / Eigenschaft | Typ | Beschreibung |
|-------------------|-----|--------------|
| `FifoCostBasisResult.TotalCostBasis` | `decimal` | Summe Lot-Kosten + `StandaloneFeeTotal`. |
| `FifoCostBasisResult.RealizedGains` | `decimal` | Realisierte Gewinne. |
| `FifoCostBasisResult.RemainingLots` | `IReadOnlyList<FifoLot>` | Offene Lots (nur `Quantity > 0`). |
| `FifoCostBasisResult.TotalSharesHeld` | `decimal` | Summe offener Lot-Mengen. |
| `FifoCostBasisResult.HasOversellWarning` / `OversellWarningMessage` | `bool` / `string?` | Oversell-Diagnose. |
| `FifoCostBasisResult.StandaloneFeeTotal` | `decimal` | Gebühren ohne passendes Buy-Lot. |
| `FifoLot` | `record (DateTime PurchaseDate, decimal Quantity, decimal CostPerUnit)` | Offener Lot. |

## Portfolio-DTOs (Ausgabe)
Verzeichnis: `FinanceManager.Shared/Dtos/Portfolio/`

| Typ | Datei | Relevante Felder |
|-----|-------|------------------|
| `PortfolioAnalysisReportDto` | `PortfolioAnalysisReportDto.cs` | `Structure`, `Performance`, `Cashflow`, `Risk`, `DepotDevelopment`, `GeneratedUtc`, `CacheValidUntilUtc`. Kommentar: Cache-Gültigkeit = Monatsende. |
| `PortfolioCashflowDto` | `PortfolioCashflowDto.cs` L14–20 | `NetDepositsCurrentYear`, `DividendsCurrentYear`, `RealizedGainsCurrentYear`, `LiquidityRatio`, `LiquidityCashBalance`, `LiquidityTotalMarketValue`. |
| `PortfolioDepotDevelopmentYear` | `PortfolioDepotDevelopmentDto.cs` L32 | Jahreszeile u. a. `NetDividends`, `NetFlow`, `CumulativeInvestedCapital`. |
| `PortfolioInvestedCapitalPosition` / `…Lot` | `PortfolioStructureDto.cs` L43 | Investiertes Kapital je Wertpapier mit Lots. |
| `PortfolioPerformanceDto`, `PortfolioStructureDto`, `PortfolioRiskDto` | `PortfolioPerformanceDto.cs`, `PortfolioStructureDto.cs`, `PortfolioRiskDto.cs` | Strukturdaten; `PortfolioRiskDto` ist Platzhalter (alle `null`, `PortfolioAnalysisReportService.cs` L58). |

## Cache-Entität `ReportCacheEntry`
Datei: `FinanceManager.Domain/Reports/ReportCacheEntry.cs`

| Eigenschaft | Typ | Beschreibung |
|-------------|-----|--------------|
| `OwnerUserId` | `Guid` (L35) | Besitzer. |
| `CacheKey` | `string` (L40) | Bei Portfolio: `portfolio-analysis-report-{userId:N}`. |
| `CacheValue` | `string` (L45) | JSON-serialisiertes `PortfolioAnalysisReportDto`. |
| `NeedsRefresh` | `bool` (L50) | Explizites Invalidierungs-Flag (vom Portfolio-Cache aktuell mit `false` geschrieben). |
| `Parameter` | `string` (L55) | Bei Portfolio: Schema-Version (`"7"`). |
| `CacheValidUntilUtc` | `DateTime?` (L61) | Gültigkeit (Monatsende). |

Konstruktor L22; `Update(...)` L70; `MarkForRefresh()` L82.

## Vorzeichen- und Betragskonventionen (aus Erzeugungscode abgeleitet)
Quelle: `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` L2616–2629 (Erzeugung aus Entwurf), Storno: `PostingReversalService.cs` L479–504.

Die Spalte „Storno-Buchung" gilt für `PostingReversalService`. Beim Ersetzen vorläufiger Buchungen hat die Gegenbuchung stets Betrag 0 und Menge `null` ([logic.md §2a](logic.md)).

| Subtyp | Erzeugung (Entwurf) | Storno-Buchung |
|--------|---------------------|----------------|
| `Buy` | `factor = 1`; `Quantity = +abs(qty)` (L2619); Betrag `e.Amount - fee - tax` (L2617) | `Amount = -Amount` (Vorzeichen gedreht), `Quantity = -Quantity` (negativ), `SecuritySubType` unverändert |
| `Sell` | `factor = -1`; `Quantity = -abs(qty)` (L2619); Betrag `e.Amount + fee + tax` (L2617) | Betrag negiert, `Quantity` wird positiv |
| `Dividend` | `factor = -1`; `Quantity = null`; Betrag `e.Amount + fee + tax` (L2617) | Betrag negiert, keine Quantity |
| `Fee` | `factor * fee` (L2624, L2968) – Vorzeichen hängt von `factor` (Buy=+1, Sell/Dividend=−1) ab | Betrag negiert |
| `Tax` | `factor * tax` (L2629, L2973) – gleiche Abhängigkeit | Betrag negiert |

Beobachtung (Fakt): Die Vorzeichen von Fee/Tax sind nicht einheitlich; die Rechenpfade verwenden dafür teils `Math.Abs` (FIFO, Cashflow), teils Summen mit Vorzeichen (Dividenden-Zeitreihe, Storno-Gruppen). Eine Auswertung dieser Konventionen erfolgt in [logic.md](logic.md).

Gruppenbezug bei Storno (Fakt): `PostingReversalService.ReversePostingAsync` L155 erzeugt **eine neue** `GroupId` für alle Storno-Buchungen (`newGroupId`); sie ist nicht identisch mit der `GroupId` des Originals. Original und Storno sind daher ausschließlich über `ReversedByPostingId`/`ReversalForPostingId` verknüpft, nicht über `GroupId`.

Verweise: [enums.md](enums.md), [interfaces.md](interfaces.md), [logic.md](logic.md).
