## `StatementDraftEntryItem`
Datei: `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryItem.cs` (intern, sealed; implementiert `IListItemNavigation`)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | Eintrags-ID. |
| `DraftId` | `Guid` | ID des zugehörigen Kontoauszug-Entwurfs. |
| `BookingDate` | `DateTime` | Buchungsdatum (Desktop-Spalte „Datum“). |
| `ValutaDate` | `DateTime?` | Valutadatum. |
| `Amount` | `decimal` | Betrag. |
| `RecipientName` | `string?` | Empfänger. |
| `Subject` | `string?` | Verwendungszweck. |
| `BookingDescription` | `string?` | Buchungstext. |
| `Status` | `StatementDraftEntryStatus` | Status des Eintrags; Quelle der Status-Spalte (siehe [Enums](enums.md)). |
| `IsAnnounced` | `bool` | Eintrag ist angekündigt (wird in `IsRowEditable` geprüft). |
| `ContactId` | `Guid?` | Zugeordneter Kontakt. |
| `SavingsPlanId` | `Guid?` | Zugeordneter Sparplan. |
| `SecurityId` | `Guid?` | Zugeordnetes Wertpapier. |
| `SecurityTransactionType` | `SecurityTransactionType?` | Wertpapier-Transaktionsart. |
| `PostingType` | `BankPostingType` | Postenart; Quelle der Postenart-Spalte. |
| `IsPostingTypeManual` | `bool` | Postenart wurde manuell gesetzt. |
| `BudgetImpact` | `BudgetImpactEvaluationDto?` | Budgetwirkung. |
| `IsNew` | `bool` | Neuer, noch nicht persistierter Eintrag. |
| `IsPlaceholder` | `bool` | Platzhalterzeile. |
| `CanDelete` | `bool` | Löschbarkeit. |

Methoden: `GetNavigateUrl()` (Zeile 31) liefert `card/statement-drafts/entries/{Id}?draftId={DraftId}`; durch `StatementDraftEntriesListViewModelTests.EntryItem_NavigateUrl_PointsToEntryCard` abgedeckt.
