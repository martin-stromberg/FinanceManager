# Datenmodell — Bestandsaufnahme

## `Posting`
Datei: `FinanceManager.Domain/Postings/Posting.cs`

Zentrale Buchungsentität. Für die Anforderung relevant sind insbesondere die Security-Felder und die Storno-Felder.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Primärschlüssel |
| `Kind` | `PostingKind` | Art des Postens; `PostingKind.Security` kennzeichnet Wertpapierposten |
| `AccountId` / `ContactId` / `SavingsPlanId` / `SecurityId` | `Guid?` | Fachliche Referenz je nach `Kind`; bei Security-Postings ist `SecurityId` gesetzt |
| `BookingDate` / `ValutaDate` | `DateTime` | Buchungs- bzw. Valutadatum |
| `Amount` | `decimal` | Buchungsbetrag (Vorzeichenkonvention: Verkäufe negativ, siehe Regressionstest `ReturnAnalysisServiceTests` Zeilen 1792–1840) |
| `OriginalAmount` | `decimal?` | Originalbetrag vor Nullstellung (vorläufige Buchungen) |
| `SecuritySubType` | `SecurityPostingSubType?` | Buy/Sell/Dividend/Fee/Tax bei Security-Postings |
| `Quantity` | `decimal?` | Stückzahl bei Security-Postings |
| `GroupId` | `Guid` | Gruppiert zusammengehörige Postings einer Buchung (z. B. Bank + Security + Gebühr/Steuer) |
| `ReversedByPostingId` | `Guid?` | Verweis auf das Storno-Posting, das diesen Posten aufhebt |
| `ReversalForPostingId` | `Guid?` | Verweis auf den Originalposten, wenn dieser Posten ein Storno ist |
| `ReversedByUserId` | `Guid?` | Benutzer, der den Storno ausgelöst hat |
| `ReversedAtUtc` | `DateTime?` | Zeitpunkt des Stornos |
| `IsReversed` | `bool` | abgeleitet: `ReversedByPostingId.HasValue` (Zeile 452) |
| `IsReversal` | `bool` | abgeleitet: `ReversalForPostingId.HasValue` (Zeile 458) |
| `IsPreliminary` | `bool` | vorläufige (provisorische) Buchung (Zeile 464) |

Relevante Methoden: `SetReversedBy(Posting, Guid)` (Zeile 408, wirft bei Doppelstorno), `SetReversalFor(Posting)` (Zeile 432), `SetIsPreliminary(bool)` (Zeile 471), `ZeroAmount(decimal?)` (Zeile 495 — nullt den Betrag unter Erhalt von `OriginalAmount`; Muster bei der Ersetzung vorläufiger Buchungen in `ReversePreliminaryPostingsAsync`, `StatementDraftService.Preliminary.cs`).

Wichtig: Der produktive Storno in `PostingReversalService` erzeugt **negierte Gegenpostings** (kein `ZeroAmount`); Original und Gegenposten bleiben beide in der Datenbank und heben sich mengen-/summenmäßig nur rechnerisch auf.

## `StatementDraftEntry`
Datei: `FinanceManager.Domain/Statements/StatementDraftEntry.cs` (Security-Felder ca. Zeilen 400–420)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `SecurityId` | `Guid?` | Zugeordnetes Wertpapier der Entwurfszeile — die für die selektive Invalidierung benötigte ID |
| `SecurityTransactionType` | `SecurityTransactionType?` | Buy/Sell/Dividend (fachliche Transaktionsart der Zeile) |
| `SecurityQuantity` | `decimal?` | Stückzahl |
| `SecurityFeeAmount` | `decimal?` | Gebührenbetrag (erzeugt eigenen Fee-Posting) |
| `SecurityTaxAmount` | `decimal?` | Steuerbetrag (erzeugt eigenen Tax-Posting) |

## `SecurityTransaction`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/SecurityTransaction.cs` (Application-Schicht)

Internes Berechnungsmodell des Return-Service (kein persistiertes EF-Modell). Wird in `ReturnAnalysisService.LoadPostingsAsync` aus `Posting`s projiziert.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Date` | `DateTime` | Buchungsdatum |
| `Type` | `SecurityPostingSubType` | Buy/Sell/Dividend/Fee/Tax |
| `Quantity` | `decimal?` | Stückzahl (bei Sell per Konvention negativ gespeichert) |
| `Amount` | `decimal` | Betrag |

Auffällig: Das Modell trägt **keine** Reversal-Information (`IsReversal`/`ReversedByPostingId` fehlen), obwohl `LoadPostingsAsync` alle Postings — inklusive Stornos — ungefiltert lädt. Eine Reversal-Unterscheidung ist in der Return-Berechnung damit strukturell nicht möglich.
