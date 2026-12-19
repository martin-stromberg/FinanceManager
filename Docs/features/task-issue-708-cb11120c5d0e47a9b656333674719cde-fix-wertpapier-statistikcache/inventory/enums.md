# Enums — Bestandsaufnahme

## `PostingKind`
Datei: `FinanceManager.Domain/Postings/PostingKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `Bank` | Bankposten (Kontobuchung) |
| `Contact` | Kontaktposten |
| `SavingsPlan` | Sparplanposten |
| `Security` | Wertpapierposten — das Trigger-Kriterium für die Cache-Invalidierung |

## `SecurityPostingSubType`
Datei: `FinanceManager.Domain/Postings/SecurityPostingSubType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Buy` | Kauf |
| `Sell` | Verkauf (Menge per Konvention negativ gespeichert) |
| `Dividend` | Dividende |
| `Fee` | Gebühr |
| `Tax` | Steuer |

## `SecurityTransactionType`
Datei: `FinanceManager.Domain/Statements/SecurityTransactionType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Buy` | Kauf-Transaktion in der Entwurfszeile |
| `Sell` | Verkaufs-Transaktion |
| `Dividend` | Dividenden-Transaktion |

Hinweis: Das ist das Enum der Entwurfsebene (`StatementDraftEntry.SecurityTransactionType`); es wird beim Buchen auf `SecurityPostingSubType` abgebildet. Es existiert **kein** `Fee`/`Tax`-Wert auf Entwurfsebene — Gebühren/Steuern entstehen als separate Postings aus `SecurityFeeAmount`/`SecurityTaxAmount`.

## `ChartTimeRange`
Datei: `FinanceManager.Application/Securities/ReturnAnalysis/ChartTimeRange.cs`

| Wert | Bedeutung |
|------|-----------|
| `OneMonth` | 1 Monat |
| `ThreeMonths` | 3 Monate |
| `SixMonths` | 6 Monate |
| `OneYear` | 1 Jahr |
| `ThreeYears` | 3 Jahre |
| `FiveYears` | 5 Jahre |
| `All` | Gesamter Zeitraum (Default beim Chart-Endpunkt) |

Nur indirekt relevant: `GetPerformanceChartDataAsync` ist einer der gecachten Return-Endpunkte, deren Einträge von `InvalidateCacheAsync` präfixbasiert mit erfasst werden.

Hinweis zur Enum-Vollständigkeit: Neue Enum-Mitglieder müssten gemäß Projektregel in `EnumCoverageTests` ergänzt werden — für diesen Bugfix ist jedoch keine Enum-Erweiterung vorgesehen.
