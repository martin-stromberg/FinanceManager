# Enums

Alle neuen Enum-Mitglieder aus Runde 1 sind bereits in `EnumCoverageTests` abgesichert (`FinanceManager.Tests/Common/EnumCoverageTests.cs` Zeilen 121–143).

## `CardFieldKind`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs` (Zeilen 116–142)

| Wert | Bedeutung |
|------|-----------|
| `Text` | Einfaches Textfeld |
| `Date` | Datumsfeld |
| `Boolean` | Checkbox |
| `Symbol` | Symbolfeld per Attachment-Id |
| `Currency` | Währungsfeld |

## `CardInfoBoxKind` *(neu)*
Datei: `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs` (Zeilen 6–17)

| Wert | Bedeutung |
|------|-----------|
| `KeyValue` | Kennzahl-Box (`KeyValueInfoBox`) |
| `Symbol` | Symbol-Box (`SymbolInfoBox`) |

## `InfoValueTone` *(neu)*
Datei: `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs` (Zeilen 22–38)

| Wert | Bedeutung |
|------|-----------|
| `Neutral` | Standard-Styling |
| `Positive` | Positives Styling (Einnahme/positives Delta) |
| `Negative` | Negatives Styling (Ausgabe/negatives Delta) |

## `ChartDataKind` *(neu)*
Datei: `FinanceManager.Web/ViewModels/Common/ChartContract.cs` (Zeilen 7–19)

| Wert | Bedeutung |
|------|-----------|
| `SingleSeries` | Ein Wert je Zeitpunkt (`TimeSeriesPoint.Amount`) — bisheriges Verhalten, Default |
| `MultiSeries` | Mehrere Werte je Zeitpunkt (`TimeSeriesPoint.Amounts`) als gegenläufige Balken plus Legende und Summen |

## `AccountType`
Datei: `FinanceManager.Shared/Dtos/Accounts/AccountType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Giro = 0` | Girokonto |
| `Savings = 1` | Sparkonto |
| `CreditCard = 2` | Kreditkarten-Abrechnungskonto — einziges Mitglied von `RuleBoundAccountTypes.All`; Auszugsentwürfe nur als Split eines Giro-Elterneintrags buchbar |

## `AggregatePeriod`
Datei: `FinanceManager.Domain/Postings/PostingAggregate.cs`

| Wert | Bedeutung |
|------|-----------|
| `Month = 0` | Monatsaggregation (einzige vom Split-Endpunkt genutzte Periode) |
| `Quarter = 1` | Quartalsaggregation |
| `HalfYear = 2` | Halbjahresaggregation |
| `Year = 3` | Jahresaggregation |

## `PostingKind`
Datei: `FinanceManager.Shared/Dtos/Postings/PostingKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `Bank` | Bankbuchungen (Split-Endpunkt des Kontos) |
| `Contact` | Kontakt-Buchungen |
| `SavingsPlan` | Sparplan-Buchungen |
| `Security` | Wertpapier-Buchungen |

## `SavingsPlanExpectation`
Datei: `FinanceManager.Shared/Dtos/Accounts/SavingsPlanExpectation.cs`

| Wert | Bedeutung |
|------|-----------|
| `None` | Keine Sparplanausführung erwartet |
| `Optional` | Optional |
| `Required` | Erforderlich (Enum-Lookup-Feld `Card_Caption_Account_SavingsPlanExpectation`) |
