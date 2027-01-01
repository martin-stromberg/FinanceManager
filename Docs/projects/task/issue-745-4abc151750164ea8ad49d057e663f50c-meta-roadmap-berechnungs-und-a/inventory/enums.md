# Bestandsaufnahme: Enums

## `PostingKind`
Datei: `FinanceManager.Shared/Dtos/Postings/PostingKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `Bank = 0` | Bankbuchung (kontowirksam) |
| `Contact = 1` | Kontaktbuchung |
| `SavingsPlan = 2` | Sparplanbuchung |
| `Security = 3` | Wertpapierbuchung |

## `SecurityPostingSubType`
Datei: `FinanceManager.Shared/Dtos/Securities/SecurityPostingSubType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Buy = 0` | Kauf |
| `Sell = 1` | Verkauf |
| `Dividend = 2` | Dividende |
| `Fee = 3` | Gebühr |
| `Tax = 4` | Steuer |

## `SecurityTransactionType`
Datei: `FinanceManager.Shared/Dtos/Securities/SecurityTransactionType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Buy = 0` | Kauf (Entwurfsebene) |
| `Sell = 1` | Verkauf |
| `Dividend = 2` | Dividende |

## `SecurityDataInconsistencyKind` (#740)
Datei: `FinanceManager.Shared/Dtos/Securities/SecurityDataInconsistencyKind.cs`

| Wert | Bedeutung |
|------|-----------|
| `CounterpartMissing = 0` | Verlinktes Gegenstück nicht vorhanden |
| `CounterpartNotLinkedBack = 1` | Gegenstück verweist nicht zurück (einseitige Verlinkung) |
| `CounterpartMismatch = 2` | Bidirektional verlinkt, aber widersprüchliche Werte |
| `GroupPartiallyReversed = 3` | Gruppe nur teilweise storniert |
| `UnlinkedReversal = 4` | Negative Kauf-Menge ohne Storno-Verlinkung |
| `PhantomPosition = 5` | Verbliebene FIFO-Lots bei netto geschlossener Position |

## `BankPostingType`
Datei: `FinanceManager.Shared/Dtos/Postings/BankPostingType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Unspecified = 0` | Nicht klassifiziert (Default, alle Nicht-Bank-Buchungen) |
| `Inflow = 1` | Zufluss |
| `Outflow = 2` | Abfluss |
| `Interest = 3` | Zinsen |
| `Tax = 4` | Steuern |

## `AggregatePeriod` / `AggregateDateKind`
Datei: `FinanceManager.Domain/Postings/PostingAggregate.cs`

| Enum | Werte | Bedeutung |
|------|-------|-----------|
| `AggregatePeriod` | `Month = 0`, `Quarter = 1`, `HalfYear = 2`, `Year = 3` | Aggregationsgranularität — **`day` ist nicht vorhanden** |
| `AggregateDateKind` | `Booking = 0`, `Valuta = 1` | Datumskind der Aggregatzeile |

## `StatementDraftStatus` / `StatementDraftEntryStatus` / `StatementEntryStatus`
Dateien: `FinanceManager.Shared/Dtos/Statements/StatementDraftStatus.cs`, `FinanceManager.Domain/Statements/` bzw. `FinanceManager.Domain/Enums.cs`

| Enum | Werte |
|------|-------|
| `StatementDraftStatus` | `Draft = 0`, `Committed = 1`, `Expired = 2` |
| `StatementEntryStatus` | `Pending = 0`, `Booked = 1`, `IgnoredDuplicate = 2` |

## `SavingsPlanPostingSubType`
Datei: `FinanceManager.Shared/Dtos/SavingsPlans/SavingsPlanPostingSubType.cs`

Markierung von Sparplan-Sonderbuchungen, u. a. `ActualReport` (Istmeldung-Korrektur ohne Kontobewegung).

## `McpDataType` / `McpRightKind` / `McpToolSecurityClass`
Dateien: `FinanceManager.Domain/Mcp/`

Scope-Grundtypen der MCP-Berechtigung (u. a. `Postings`, `Accounts`, `Securities`, `SecurityCategories`, `StatementDrafts`, `Reports`); Rechte `Read`/`Modify`/`Create` u. a.; Sicherheitsklassen `Lesend`, `Schreibvorbereitend` u. a. (vollständige Liste in `FinanceManager.Domain/Mcp/McpToolSecurityClass.cs` bzw. den Scope-Matrix-Dateien).

## `ReversalValidationErrorKind`
Datei: `FinanceManager.Application/Postings/` (bei `IPostingReversalService`)

Maschinenlesbare Validierungsfehler: u. a. `NotFound`, `NotAuthorized`, `OwnerNotResolvable`, `InconsistentOwners`, `AlreadyReversed` (vollständige Aufzählung in der Vertragsdatei; die Zuordnung ist der stabile Klassifizierungsvertrag des Storno-Pfads).
