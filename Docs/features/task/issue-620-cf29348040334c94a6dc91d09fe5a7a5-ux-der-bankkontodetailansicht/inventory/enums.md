# Enums — Detaildokument

In `FinanceManager.Tests/Common/EnumCoverageTests.cs` assertierte Enums sind markiert (✓). Neue Enum-Mitglieder müssen dort ergänzt werden (AGENT.md).

## `AccountType`
Datei: `FinanceManager.Shared/Dtos/Accounts/AccountType.cs` — **nicht** in `EnumCoverageTests` abgedeckt.

| Wert | Bedeutung |
|------|-----------|
| `Giro = 0` | Girokonto |
| `Savings = 1` | Sparkonto |
| `CreditCard = 2` | Kreditkarten-Abrechnungskonto; Auszugsentwürfe nur indirekt als Split eines Giro-Elterneintrags buchbar (XML-Doku Z. 12–14) |

## `CardFieldKind`
Datei: `FinanceManager.Web/ViewModels/Common/ListRendering.cs` (Z. 116) — ✓ `CardFieldKind_Values`

`Text`, `Date`, `Boolean`, `Symbol`, `Currency`

## `ListCellKind`
Datei: `ListRendering.cs` (Z. 6) — ✓ `ListCellKind_Values`

`Text`, `Symbol`, `Currency`

## `ListColumnAlign`
Datei: `ListRendering.cs` (Z. 27) — ✓ `ListColumnAlign_Values`

`Left`, `Center`, `Right`

## `ListMobileRowKind`
Datei: `ListRendering.cs` (Z. 72)

`Single`, `TwoColumn` — zwei Spalten gibt es im **Listen**-Mobil-Layout bereits als Konzept.

## `AggregatePeriod`
Datei: `FinanceManager.Domain/Postings/PostingAggregate.cs` (Z. 8)

`Month = 0`, `Quarter = 1`, `HalfYear = 2`, `Year = 3` (UI bietet zusätzlich den Filter-String `"AllHistory"`, der serverseitig auf `Month` zurückfällt, da `Enum.TryParse` fehlschlägt → `ParsePeriod` in `PostingsController` Z. 618).

## `AggregateDateKind`
Datei: `PostingAggregate.cs` (Z. 34)

`Booking = 0`, `Valuta = 1`

## `PostingKind`
Datei: `FinanceManager.Shared/Dtos/Postings/PostingKind.cs`

`Bank = 0`, `Contact = 1`, `SavingsPlan = 2`, `Security = 3`

## `AttachmentRole`
Datei: `FinanceManager.Domain/Attachments/Attachment.cs` (Z. 6) — ✓ `AttachmentRole_Values`

`Regular = 0`, `Symbol = 1`

## `AttachmentEntityKind`
Datei: `FinanceManager.Domain/Attachments/AttachmentEntityKind.cs` (`short`)

`None = -1`, `StatementDraftEntry = 0`, `StatementEntry = 1`, `Contact = 2`, `SavingsPlan = 3`, `Security = 4`, `Account = 5`, `StatementImport = 6`, `Posting = 7`, `StatementDraft = 8`, `ContactCategory = 9`, `SavingsPlanCategory = 10`, `SecurityCategory = 11`

## `ConfirmationSeverity`
Datei: `FinanceManager.Web/Services/ConfirmationSeverity.cs`

`Default`, `Warning`, `Critical`

## `SavingsPlanExpectation`
Datei: `FinanceManager.Shared/Dtos/Accounts/SavingsPlanExpectation.cs` (`short`)

`None = 0`, `Optional = 1`, `Required = 2`

## `UiRibbonItemSize` / `UiRibbonRegisterKind`
Datei: `FinanceManager.Web/ViewModels/Common/RibbonModels.cs` (Z. 6/17)

Ribbon-Größen/Register-Arten — Details siehe Datei.

## `BooleanSelection` / `EmbeddedPanelPosition`
Datei: `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` (Z. 17/33) — ✓ `BooleanSelection_Values`, `EmbeddedPanelPosition_Values`

`EmbeddedPanelPosition`: Positionen für `EmbeddedPanelHost` (u. a. `AfterRibbon`, `AfterCard` — in `CardPage.razor` verwendet).
