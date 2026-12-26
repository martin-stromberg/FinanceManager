# Bestandsaufnahme: Datenmodell

## `Posting`
Datei: `FinanceManager.Domain/Postings/Posting.cs`

Zentrale Buchungsentität (`sealed class Posting : Entity, IAggregateRoot`).

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `SourceId` | `Guid` | Quell-/Importreferenz; bei Stornos neue Guid |
| `GroupId` | `Guid` | Gruppenschlüssel zusammengehöriger Buchungen (Bank/Kontakt/Wertpapier); Storno-Gruppen erhalten eine neue gemeinsame GroupId |
| `Kind` | `PostingKind` | Bank / Contact / SavingsPlan / Security |
| `AccountId`/`ContactId`/`SavingsPlanId`/`SecurityId` | `Guid?` | Zielreferenzen; mindestens eine muss gesetzt sein (Konstruktor-Guard) |
| `BookingDate` | `DateTime` | Buchungsdatum |
| `ValutaDate` | `DateTime` | Valutadatum |
| `Amount` | `decimal` | Betrag; bei Storno-Buchungen invertiert (`-original.Amount`); bei Ersetzung vorläufiger Buchungen auf `0` genullt |
| `OriginalAmount` | `decimal?` | Ursprungsbetrag bei genullten Buchungen (`ZeroAmount`) |
| `Subject`/`RecipientName`/`Description` | `string?` | Freitexte (untrusted content) |
| `SecuritySubType` | `SecurityPostingSubType?` | Buy/Sell/Dividend/Fee/Tax |
| `SavingsPlanSubType` | `SavingsPlanPostingSubType?` | z. B. `ActualReport` (Istmeldung-Korrektur ohne Kontobewegung) |
| `PostingType` | `BankPostingType` | Inflow/Outflow/Interest/Tax/Unspecified; nur Bank |
| `Quantity` | `decimal?` | Stückzahl bei Wertpapierbuchungen; Verkäufe werden bei Neuanlage negativ gespeichert (`-Math.Abs(...)`, `StatementDraftService.cs` ~Z. 2680) |
| `ParentId` | `Guid?` | Split-/verknüpfte Buchungen |
| `LinkedPostingId` | `Guid?` | Gegenbuchung bei Selbstüberträgen |
| `ReversedByPostingId` | `Guid?` | Verweis auf die Storno-Buchung (Originalseite) |
| `ReversalForPostingId` | `Guid?` | Verweis auf das Original (Stornoseite) |
| `ReversedByUserId` | `Guid?` | Benutzer des Stornos |
| `ReversedAtUtc` | `DateTime?` | Storno-Zeitpunkt |
| `IsPreliminary` | `bool` | Vorläufige Buchung (aus vorläufigem Entwurf) |
| `IsReversed` / `IsReversal` | `bool` (abgeleitet) | `ReversedByPostingId.HasValue` / `ReversalForPostingId.HasValue` |

Methoden: `SetGroup`, `SetParent`, `SetLinkedPosting`, `SetValutaDate`, `SetReversedBy` (wirft bei Doppelstorno), `SetReversalFor`, `SetIsPreliminary`, `SetOriginalAmount`, `ZeroAmount` (setzt `Amount=0`, sichert `OriginalAmount`), `SetPostingType`, `SetSavingsPlanSubType`.

Backup: `PostingBackupDto` in derselben Datei (Z. ~470) enthält alle Storno-/Vorläufigkeitsfelder mit Defaults (`IsPreliminary = false`, `SavingsPlanSubType = null`, `PostingType = null`); `AssignBackupDto` spiegelt die Migrations-Nachklassifizierung von `PostingType` für Altdaten.

## `PostingAggregate`
Datei: `FinanceManager.Domain/Postings/PostingAggregate.cs`

Vorberechnete Periodensummen (`sealed class PostingAggregate : Entity, IAggregateRoot`).

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Kind` | `PostingKind` | Buchungsart der Gruppierung |
| `AccountId`/`ContactId`/`SavingsPlanId`/`SecurityId` | `Guid?` | Dimensionsschlüssel (je nach Kind genau einer belegt) |
| `SecuritySubType` | `SecurityPostingSubType?` | Zusatzgliederung bei Wertpapieren |
| `DateKind` | `AggregateDateKind` | Booking oder Valuta — es existieren getrennte Aggregatzeilen je Datumskind |
| `PeriodStart` | `DateTime` | Periodenbeginn (Monat/Quartal/Halbjahr/Jahr) |
| `Period` | `AggregatePeriod` | Granularität |
| `Amount` | `decimal` | Summe; einzige Mutationsmethode ist `Add(delta)` (additiv, ohne Null-Deltas) |

Es gibt keinen Count und keine Vorläufigkeits-/Storno-Markierung im Aggregat — nur die additive Rohsumme.

## `Account`
Datei: `FinanceManager.Domain/Accounts/Account.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` | Besitzer (Konstruktor-Guard) |
| `Type` | `AccountType` | Kontotyp |
| `Name` / `Iban` | `string` / `string?` | Bezeichnung/IBAN |
| `CurrentBalance` | `decimal` | Fortgeschriebener Saldo; einzige Mutation über `AdjustBalance(delta)` bzw. Backup-Restore |
| `BankContactId` | `Guid` | Bankverbindung (Kontakt) |
| `SymbolAttachmentId` | `Guid?` | Symbol |
| `SavingsPlanExpectation` | `SavingsPlanExpectation` | Sparplan-Erwartungshaltung |
| `SecurityProcessingEnabled` | `bool` | Wertpapierverbuchung aktiv (Default `true`) |
| `IsCollectionAccount` | `bool` | Sammelkonto |

Backup: `AccountBackupDto` mit Defaults für `SecurityProcessingEnabled`/`IsCollectionAccount` (altbackup-kompatibel).

## `CurrencyExchangeRate`
Datei: `FinanceManager.Domain/Securities/CurrencyExchangeRate.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `CurrencyCode` | `string` | ISO-Code, normalisiert Großbuchstaben |
| `Date` | `DateTime` | Kursdatum (`.Date`) |
| `RatePerEur` | `decimal` | Fremdwährungseinheiten je 1 EUR; muss positiv sein (Konstruktor-Guard) |
| `Source` | `string` | Quelle (z. B. `Frankfurter`, `Fixed`) |

Keine `OwnerUserId` — globaler, benutzerübergreifender Referenzdatenpool (Import-Kommentar in `SetupImportService.cs` ~Z. 1649). Backup: `CurrencyExchangeRateBackupDto`; Export in `BackupService.cs` ~Z. 793, Import mit `TryGetProperty`-Guard in `SetupImportService.cs` ~Z. 1654. Für EUR wird kein Datensatz benötigt — `FxRateService` liefert hart `1m` mit Source `Fixed`.

## `Security`
Datei: `FinanceManager.Domain/Securities/Security.cs` (auszugsweise, soweit für die Berechnungsarchitektur relevant)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `OwnerUserId` | `Guid` | Besitzer |
| `CurrencyCode` | `string` | Währung des Wertpapierkurses — wird im Depot-Analysebericht aktuell **nicht** geladen (siehe querschnitt.md) |
| `CategoryId`/`Region`/`Sector` | `Guid?`/`string?` | Klassifikation für Struktur/Allokation |
| `IsActive`/`ArchivedUtc` | `bool`/`DateTime?` | Archivstatus |
| `HasPriceError`/`PriceErrorMessage`/`PriceErrorSinceUtc` | div. | Provider-Fehlerzustand der Kursdaten |

`OpenQuantity` ist **kein** persistiertes Feld — es wird bei jedem DTO-Mapping neu aus den Buchungen berechnet (`SecurityService`).

## `StatementDraftEntry`
Datei: `FinanceManager.Domain/Statements/StatementDraft.cs` (ab Z. 266)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `DraftId`/`EntryNumber` | `Guid`/`int` | Zugehörigkeit/Reihenfolge |
| `BookingDate`/`ValutaDate` | `DateTime`/`DateTime?` | Kernfelder |
| `Amount` | `decimal` | Kernfeld |
| `Subject`/`RecipientName`/`CurrencyCode`/`BookingDescription` | `string`/`string?` | Kernfelder (`CurrencyCode` Default `"EUR"`) |
| `IsAnnounced` | `bool` | Vorgemerkte Buchung |
| `Status` | `StatementDraftEntryStatus` | u. a. `AlreadyBooked` (Duplikat) |
| `ContactId`/`SavingsPlanId`/`SecurityId` | `Guid?` | Zuordnungsfelder (Klassifikation) |
| `SecurityTransactionType`/`SecurityQuantity`/`SecurityFeeAmount`/`SecurityTaxAmount` | div. | Wertpapier-Details |
| `IsCostNeutral` | `bool` | Budget-Neutralität |
| `SplitDraftId` | `Guid?` | Split-Verknüpfung (Zahlungsintermediär) |
| `ArchiveSavingsPlanOnBooking` | `bool` | Archivierungsflag |

## `StatementEntry` (gebuchte Kontoauszugszeile)
Datei: `FinanceManager.Domain/Statements/StatementEntry.cs`

Persistierte Importzeile nach dem Buchen mit `BookingDate`, `ValutaDate`, `Amount`, `Subject`, `RawHash` (Duplikatserkennung), `RecipientName`, `CurrencyCode`, `BookingDescription`, `IsAnnounced`, `IsCostNeutral`, `ContactId`, `SavingsPlanId`, `SecurityTransactionId`, `Status` (`Pending`/`Booked`/`IgnoredDuplicate`).

## `SecurityTransaction` / `SecurityPostingSnapshot` / `SecurityPostingInconsistency`
Dateien: `FinanceManager.Application/Securities/ReturnAnalysis/` (`SecurityTransaction` in `ReturnAnalysisInputTypes.cs`)

`SecurityPostingSnapshot` (Record): `Id`, `Date`, `Type`, `Amount`, `Quantity`, `GroupId`, `ReversedByPostingId`, `ReversalForPostingId`, `IsPreliminary` — die Eingabemenge des `SecurityReversalResolver`.
`SecurityPostingInconsistency` (Record): `PostingId`, `Type`, `Date`, `Kind` (`SecurityDataInconsistencyKind`).
`EffectiveSecurityTransactions` (Record): `ActiveTransactions`, `EliminatedPairCounts` (je `SecurityPostingSubType`), `Inconsistencies`.

## `PortfolioAnalysisReportDto` und Teil-DTOs
Dateien: `FinanceManager.Shared/Dtos/Portfolio/`

- `PortfolioAnalysisReportDto(Structure, Performance, Cashflow, Risk, DepotDevelopment, GeneratedUtc, CacheValidUntilUtc, DataQuality)` — `Risk` wird aktuell unbefüllt als `new PortfolioRiskDto(null, null, null, null, null)` erzeugt (`PortfolioAnalysisReportService` ~Z. 51).
- `PortfolioStructureDto(TotalMarketValue, InvestedCapital, UnrealizedGainLoss, AssetAllocation, RegionalDistribution, SectorDistribution, TopPositions, AllPositions, InvestedCapitalBreakdown)` — sämtliche Werte `decimal` **ohne Währungsangabe**; es existieren weder `Currency`- noch FX-Metadatenfelder (`priceCurrency`, `priceAsOf`, `fxRate`, `fxAsOf`, `fxStale`, `valueEur` fehlen vollständig).
- `PortfolioTopPosition(SecurityId, Name, MarketValue, Percentage, UnrealizedGainLoss)`
- `PortfolioInvestedCapitalPosition(SecurityId, Name, InvestedCapital, Lots)` mit `PortfolioInvestedCapitalLot(PurchaseDate, Quantity, CostPerUnit, TotalCost)` — vollständige FIFO-Lot-Aufschlüsselung bereits im DTO.
- `PortfolioDataQualityDto(EliminatedPairs, Inconsistencies)` mit `PortfolioEliminatedReversalCountDto(Type, Count)` und `PortfolioDataInconsistencyDto` — die mit #740 eingeführte Datenqualitätsdiagnose ist bereits Teil des Berichts.
- `PortfolioCashflowDto` (NetDeposits/NetDividends/RealizedGains/LiquidityRatio/DepotCashBalance/TotalMarketValue — Felder gemäß Erzeugung in `BuildCashflow`).
