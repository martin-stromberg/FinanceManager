# Enums – betroffener Bestand

## `SecurityPostingSubType`
Datei: `FinanceManager.Shared/Dtos/Securities/SecurityPostingSubType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Buy` (0) | Kauf. Quantity positiv, Betrag negativ (Abfluss). Storno: Quantity negativ, Betrag positiv. |
| `Sell` (1) | Verkauf. Quantity im Erzeugungspfad negativ (`-abs`); Analysepfade nutzen `Math.Abs`. Storno: Quantity positiv. |
| `Dividend` (2) | Dividende. Keine Quantity. Storno: Betrag negiert. |
| `Fee` (3) | Gebühr. Vorzeichen abhängig vom Geschäftsvorfall (siehe [models.md](models.md)). |
| `Tax` (4) | Steuer. Vorzeichen abhängig vom Geschäftsvorfall. Wird mit `GroupId` an Dividenden gekoppelt. |

Kein Storno-Subtyp: Storno-Buchungen behalten den Subtyp des Originals (`PostingReversalService.CreateReversalPosting` L496).

## `SecurityTransactionType` (Erzeugung aus Statement-Entwurf)
Datei: `FinanceManager.Shared/Dtos/Securities/SecurityTransactionType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Buy` (0) | Kauf im Entwurf (Mapping auf `SecurityPostingSubType.Buy`, `StatementDraftService.cs` L2618). |
| `Sell` (1) | Verkauf im Entwurf. |
| `Dividend` (2) | Dividende im Entwurf. |

## `PostingKind`
Datei: `FinanceManager.Shared/Dtos/Postings/PostingKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `Bank` (0) | Kontobuchung (Gegenbuchung zur Wertpapiergruppe). |
| `Contact` (1) | Kontaktbuchung. |
| `SavingsPlan` (2) | Sparplanbuchung. |
| `Security` (3) | Wertpapierbuchung (`SecuritySubType` gesetzt). Filterkriterium in `PortfolioAnalysisReportService.LoadPositionsAsync` (über `SecuritySubType != null`) und `ReturnAnalysisService.LoadPostingsAsync`. |

## `ReversalValidationErrorKind`
Datei: `FinanceManager.Shared/Dtos/Postings/ReversalValidationErrorKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `NotFound` (0) | Posting nicht gefunden. |
| `OwnerNotResolvable` (1) | Owner nicht auflösbar (fehlende Referenz). |
| `InconsistentOwners` (2) | Gruppe mit widersprüchlichen Eigentümern. |
| `NotAuthorized` (3) | Fremdbesitz. |
| `AlreadyReversed` (4) | Original bereits storniert. |
| `IsReversal` (5) | Storno selbst nicht stornierbar. |
| `PartiallyReversedGroup` (6) | Gruppe teilweise storniert (All-or-nothing verletzt). |
| `NoBankDraftSource` (7) | Keine Bankbuchung mit Konto als Entwurfsbasis. |

## `ChartTimeRange`
Datei: `FinanceManager.Shared/Dtos/Securities/ReturnAnalysisDtos.cs` L135 ff.
Werte: `OneMonth`, `ThreeMonths`, `SixMonths`, `OneYear`, `ThreeYears`, `All`. Nicht storno-relevant.

## Hinweis zur Enum-Abdeckung
- `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` (Klasse `EnumCoverageTests`, L8) wurde per Grep **nicht** auf `SecurityPostingSubType` oder `SecurityTransactionType` geprüft; eine Erweiterung der Enum-Mitglieder wäre laut AGENTS.md dort nachzutragen. Die Anforderung ändert nach aktuellem Stand keine Enum-Mitglieder.
