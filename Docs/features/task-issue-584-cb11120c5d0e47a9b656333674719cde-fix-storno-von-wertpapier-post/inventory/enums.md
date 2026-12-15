# Enums – Bestandsaufnahme

## `PostingKind`
Datei: `FinanceManager.Shared/Dtos/Postings/PostingKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `Bank = 0` | Buchung auf einem Bankkonto (trägt in der Praxis immer `AccountId`) |
| `Contact = 1` | Buchung mit Kontakt-Bezug (wird produktiv mit `accountId: null` angelegt) |
| `SavingsPlan = 2` | Buchung mit Sparplan-Bezug (wird produktiv mit `accountId: null` angelegt) |
| `Security = 3` | Buchung mit Wertpapier-Bezug (wird produktiv mit `accountId: null` angelegt) |

## `SecurityPostingSubType`
Datei: `FinanceManager.Shared/Dtos/Securities/SecurityPostingSubType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Buy = 0` | Kauf |
| `Sell = 1` | Verkauf |
| `Dividend = 2` | Dividende |
| `Fee = 3` | Gebühr |
| `Tax = 4` | Steuer |

Relevant für `CreateReversalStatementDraftAsync`: Nur Buy/Sell/Dividend liefern die Draft-Security-Zuordnung; Fee/Tax werden summiert als Gebühren-/Steuerbetrag übernommen.

## `SavingsPlanPostingSubType`
Datei: `FinanceManager.Shared/Dtos/SavingsPlans/SavingsPlanPostingSubType.cs`

| Wert | Bedeutung |
|------|-----------|
| `ActualReport = 0` | Istmeldung — manuelle Korrekturbuchung ohne Kontobewegung; entsteht ungroupiert und ohne `AccountId` (siehe `SavingsPlanService.ReportActualBalanceAsync`) |

## `BankPostingType`
Datei: `FinanceManager.Shared/Dtos/Postings/BankPostingType.cs`

Werte: `Unspecified`, `Inflow`, `Outflow`, `Interest`, `Tax` (laut `EnumCoverageTests`, Zeile 198–204). Nur kontextuell relevant; bleibt bei Reversals unberührt (`CreateReversalPosting` kopiert ihn nicht — neues Posting startet mit `Unspecified`).

## Hinweis zu `EnumCoverageTests`
Datei: `FinanceManager.Tests/Common/EnumCoverageTests.cs`

`PostingKind`, `SecurityPostingSubType` und `SavingsPlanPostingSubType` sind dort **nicht** mit eigenen Asserts vertreten (nur `BankPostingType` u. a.). Da die Anforderung keine neuen Enum-Mitglieder einführt, ist hier kein Handlungsbedarf — als Faktum festgehalten.
