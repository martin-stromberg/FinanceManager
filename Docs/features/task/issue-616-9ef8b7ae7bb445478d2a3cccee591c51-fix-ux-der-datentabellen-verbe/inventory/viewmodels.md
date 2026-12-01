# Listen-ViewModels und Spaltenbreiten

Route-`Kind` → ViewModel über `ListViewModelFactory.Create` (`FinanceManager.Web/ViewModels/ListViewModelFactory.cs:72–149`, Postings über `CreatePostings` `:157–191`).

**`hasPixelWidths`-Spalte:** gibt an, ob die Tabelle heute die Klasse `fixed-layout` erhält (nur bei mindestens einer `px`-Breite; `rem`, `%`, leer/`null` zählen nicht). `fixed-layout` = `table-layout: fixed` + Ellipsis-Regeln.

## Übersichtslisten (`/list/...` via `ListPage`)

| Route | ViewModel | Datei:Zeilen | Spalten `Key: Width` (Align ≠ Left markiert) | `hasPixelWidths` |
|-------|-----------|--------------|---------------------------------------------|------------------|
| `/list/accounts` | `BankAccountListViewModel` | `ViewModels/Accounts/BankAccountListViewModels.cs:108–116` | symbol `48px`; name `18%`; type `14%`; iban `26%`; balance `12%` (Right); placeholder `""` | ja |
| `/list/contacts` | `ContactListViewModel` | `ViewModels/Contacts/ContactListViewModel.cs:88–91` | symbol `56px`; name `40%`; group `30%`; type `20%` | ja |
| `/list/contacts/categories` | `ContactGroupListViewModel` | `ViewModels/Contacts/Groups/ContactGroupListViewModel.cs:65–66` | symbol `56px`; name `""` | ja |
| `/list/savings-plans` | `SavingsPlansListViewModel` | `ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:281–287` | symbol `48px`; name `28%`; target `12%` (R); balance `12%` (R); remaining `12%` (R); date `14%`; status `12%` | ja |
| `/list/savings-plans/categories` | `SavingsPlanCategoryListViewModel` | `ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs:67–68` | symbol `56px`; name `""` | ja |
| `/list/securities` | `SecuritiesListViewModel` | `ViewModels/Securities/SecuritiesListViewModel.cs:143–148` | symbol `56px`; name `""`; identifier `""`; alphavantage `""`; category `120px`; status `120px` | ja |
| `/list/securities/categories` | `SecurityCategoriesListViewModel` | `ViewModels/Securities/Categories/SecurityCategoriesListViewModel.cs:98–99` | symbol `48px`; name `""` | ja |
| `/list/securities/prices/{id}` | `SecurityPricesListViewModel` | `ViewModels/Securities/Prices/SecurityPricesListViewModel.cs:115–116` | date `120px`; close `120px` (R) | ja |
| `/list/statement-drafts` | `StatementDraftsListViewModel` | `ViewModels/StatementDrafts/StatementDraftsListViewModel.cs:117–121` | (Key `""`) `48px`; file `""`; description `""`; status `160px`; entries `110px` (R) | ja |
| `/list/users` | `UserListViewModel` | `ViewModels/Setup/UserListViewModel.cs:96–100` | username `""`; admin `80px`; active `80px`; lockedUntil `160px`; lastLogin `160px` | ja |
| `/list/mcp-accesses` | `McpAccessListViewModel` | `ViewModels/Mcp/McpAccessListViewModel.cs:114–118` | name `null`; level `180px`; status `110px`; expires `160px`; lastUsed `160px` | ja |
| `/list/budget`, `/list/budgets`, `/list/budget/purposes` | `BudgetPurposeListViewModel` | `ViewModels/Budget/BudgetPurposeListViewModel.cs:155–161` | category `15%`; name `25%`; rules `80px` (R); budget `120px` (R); actual `120px` (R); variance `120px` (R); source `""` | ja |
| `/list/budget/categories` | `BudgetCategoryListViewModel` | `ViewModels/Budget/BudgetCategoryListViewModel.cs:72–76` | name `""`; budget `""` (R); actual `""` (R); delta `""` (R); purposeCount `""` (R) | **nein** |
| `/list/postings/account/{id}` | `AccountPostingsListViewModel` | erbt `ViewModels/Postings/Common/BasePostingsListViewModel.cs:31–41` | date `8rem`; valuta `8rem`; amount `10rem` (R); kind `9rem`; postingtype `9rem`; recipient `null`; subject `22%`; description `null`; marks `8rem`; preliminary `5rem`; storno `5rem` | **nein** (nur `rem`) |
| `/list/postings/contact/{id}` | `ContactPostingsListViewModel` | erbt `BasePostingsListViewModel` | wie oben | **nein** |
| `/list/postings/savings-plan/{id}` | `SavingsPlanPostingsListViewModel` | erbt `BasePostingsListViewModel` | wie oben | **nein** |
| `/list/postings/security/{id}` | `SecurityPostingsListViewModel` | `ViewModels/Postings/SecurityPostingsListViewModel.cs:32–41` | date `8rem`; valuta `8rem`; kind `9rem`; quantity `7rem` (R); amount `10rem` (R); subject `22%`; description `null` | **nein** |

## Eingebettete Listen (via `GenericCardPage` bzw. `SetupMcpTab`)

| Kontext | ViewModel | Datei:Zeilen | Spalten `Key: Width` | `hasPixelWidths` |
|---------|-----------|--------------|----------------------|------------------|
| Budgetdetail `/card/budget(s)/{id}` und Budgetkategorie `/card/budget/categories/{id}` | `BudgetRuleListViewModel` | `ViewModels/Budget/BudgetRuleListViewModel.cs:128–132` | interval `20%`; amount `20%` (R); purpose `30%`; start `15%`; end `15%` | **nein** (nur `%`) |
| Kontoauszug-Detail `/card/statement-drafts/{id}` (normal, nicht Quick-Edit) | `StatementDraftEntriesListViewModel` | `ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:581–590` | symbol `2.5rem`; date `8rem`; amount `10rem` (R); recipient `""`; subject `""`; savingsplan `12rem`; security `12rem`; postingtype `9rem`; status `8rem` | **nein** (nur `rem`) |
| Setup-Register „KI" (`SetupMcpTab`) | `McpAccessListViewModel` | s. o. (`SetupMcpViewModel.Accesses`, `SetupMcpViewModel.cs:36,63`) | s. o. | ja |
| Kontoauszug-Detail im Quick-Edit-Modus | `QuickEditTable` (eigener Renderer, kein `GenericListPage`) | `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:324–351` | eigener `hasPixelWidths`-Check gegen `vm.Columns` (rem → false); Header teils Inline (`width:6rem` Aktionsspalte) | — |

`StatementDraftEntriesListViewModel` liefert zusätzlich `ListRecord.MobileRows` mit spezialisierten Kartenzeilen (`statement-draft-entry-symbol`, `statement-draft-entry-date-amount`, `statement-draft-entry-contact`, `statement-draft-entry-recipient`, `StatementDraftEntriesListViewModel.cs:640,647,702,710`) — bUnit-abgesichert in `GenericListPageTests_MobileFilters`.

## Befunde zur Breiten-Semantik

- `Width` ist ein freier String ohne Validierung; drei Stilfamilien gemischt: `px` (Symbol-/Status-Spalten), `rem` (Posten-/Eintrags-Tabellen), `%` (flexible Spalten), dazu leer/`null`.
- `hasPixelWidths` unterscheidet heute faktisch „px vorhanden" vs. „kein px" — bei rein `rem`-/`%`-/leeren Spaltensets (Budgetkategorien, Budgetregeln, alle Postings, Kontoauszug-Einträge) greifen weder `table-layout: fixed` noch die Ellipsis-Regeln.
- Breiten werden als Inline-`style="…width:{col.Width}"` auf `th` **und** `td` jeder Zeile gesetzt; kein `colgroup`, keine `min-width`/`max-width` pro Spalte.
- `BankAccountListViewModel` nutzt eine leere Abschlussspalte `placeholder` (Key `"placeholder"`, Titel `""`, Width `""`) als Füllspalte — in der mobilen Karte gezielt ausgeblendet.
- In der Anforderung genannte Ansicht „Budgetdetail-Regeltabelle" = `BudgetRuleListViewModel` als `EmbeddedList` (Bestätigung der Einbettung).
