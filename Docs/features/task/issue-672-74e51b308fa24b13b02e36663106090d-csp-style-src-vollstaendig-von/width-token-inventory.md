# Inventar: `ListColumn.Width`- und `OverlayMaxWidth`-Aufruferwerte (Paket 0, Aufgabe 7)

Erstellt im Rahmen von Paket 0 des Umsetzungsplans (`plan.md`, Abschnitt 10). Grundlage: vollstaendiger Scan aller
`new ListColumn(...)`-Aufrufe (91 Aufrufe) und aller `OverlayMaxWidth`-Parameter in `FinanceManager.Web` auf dem
Feature-Branch. Das Inventar ist die verbindliche Grundlage fuer das Width-Token-Mapping in `FmWidthTokens` und `app.css`.

## 1. `ListColumn.Width`-Werte

Signatur: `ListColumn(string Key, string Title, string? Width = null, ListColumnAlign Align = ...)` (`ViewModels/Common/ListRendering.cs`).
Die Breite wird positional (3. Argument) oder benannt (`Width: ...`) uebergeben; beide Schreibweisen sind erfasst.

| Wert | Anzahl | Token-Klasse |
|---|---:|---|
| `2.5%` | 1 | `.fm-w-pct-2-5` |
| `5%` | 2 | `.fm-w-pct-5` |
| `7%` | 1 | `.fm-w-pct-7` |
| `8%` | 7 | `.fm-w-pct-8` |
| `9%` | 4 | `.fm-w-pct-9` |
| `10%` | 3 | `.fm-w-pct-10` |
| `12%` | 7 | `.fm-w-pct-12` |
| `14%` | 2 | `.fm-w-pct-14` |
| `15%` | 3 | `.fm-w-pct-15` |
| `18%` | 1 | `.fm-w-pct-18` |
| `20%` | 3 | `.fm-w-pct-20` |
| `22%` | 2 | `.fm-w-pct-22` |
| `25%` | 1 | `.fm-w-pct-25` |
| `26%` | 1 | `.fm-w-pct-26` |
| `28%` | 1 | `.fm-w-pct-28` |
| `30%` | 2 | `.fm-w-pct-30` |
| `40%` | 1 | `.fm-w-pct-40` |
| `48px` | 4 | `.fm-w-px-48` |
| `56px` | 4 | `.fm-w-px-56` |
| `80px` | 3 | `.fm-w-px-80` |
| `110px` | 2 | `.fm-w-px-110` |
| `120px` | 7 | `.fm-w-px-120` |
| `160px` | 5 | `.fm-w-px-160` |
| `180px` | 1 | `.fm-w-px-180` |

Zusätzlich:

- **leerer String `""`** (18x): bewusste Füll-/Platzhalterspalten ohne feste Breite — erhalten keine Klasse und behalten ihre natürliche Breite.
- **`null` bzw. kein Width-Argument** (5x): Spalten ohne Breitenangabe — unverändert natürliche Breite.

**Ergebnis:** endliche Tokenmenge von 24 Klassen (17 Prozent-, 7 Pixelwerte). Kein realer Aufrufer verwendet einen nicht tokenisierbaren Wert; das dokumentierte Fallback-Verhalten (kein Token → keine Klasse → natürliche Breite, niemals Inline-Style) greift daher produktiv nicht.

## 2. Aufrufer je Wert

### `2.5%`

- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:592`

### `5%`

- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:40`
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:41`

### `7%`

- `FinanceManager.Web/ViewModels/Postings/SecurityPostingsListViewModel.cs:37`

### `8%`

- `FinanceManager.Web/ViewModels/Postings/SecurityPostingsListViewModel.cs:34`
- `FinanceManager.Web/ViewModels/Postings/SecurityPostingsListViewModel.cs:35`
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:31`
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:32`
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:39`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:593`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:600`

### `9%`

- `FinanceManager.Web/ViewModels/Postings/SecurityPostingsListViewModel.cs:36`
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:34`
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:35`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:599`

### `10%`

- `FinanceManager.Web/ViewModels/Postings/SecurityPostingsListViewModel.cs:38`
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:33`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:594`

### `12%`

- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs:114`
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:283`
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:284`
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:285`
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:287`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:597`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:598`

### `14%`

- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs:112`
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:286`

### `15%`

- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeListViewModel.cs:155`
- `FinanceManager.Web/ViewModels/Budget/BudgetRuleListViewModel.cs:131`
- `FinanceManager.Web/ViewModels/Budget/BudgetRuleListViewModel.cs:132`

### `18%`

- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs:111`

### `20%`

- `FinanceManager.Web/ViewModels/Budget/BudgetRuleListViewModel.cs:128`
- `FinanceManager.Web/ViewModels/Budget/BudgetRuleListViewModel.cs:129`
- `FinanceManager.Web/ViewModels/Contacts/ContactListViewModel.cs:91`

### `22%`

- `FinanceManager.Web/ViewModels/Postings/SecurityPostingsListViewModel.cs:39`
- `FinanceManager.Web/ViewModels/Postings/Common/BasePostingsListViewModel.cs:37`

### `25%`

- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeListViewModel.cs:156`

### `26%`

- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs:113`

### `28%`

- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:282`

### `30%`

- `FinanceManager.Web/ViewModels/Budget/BudgetRuleListViewModel.cs:130`
- `FinanceManager.Web/ViewModels/Contacts/ContactListViewModel.cs:90`

### `40%`

- `FinanceManager.Web/ViewModels/Contacts/ContactListViewModel.cs:89`

### `48px`

- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs:110`
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:281`
- `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoriesListViewModel.cs:98`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs:117`

### `56px`

- `FinanceManager.Web/ViewModels/Contacts/ContactListViewModel.cs:88`
- `FinanceManager.Web/ViewModels/Contacts/Groups/ContactGroupListViewModel.cs:65`
- `FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs:67`
- `FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs:143`

### `80px`

- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeListViewModel.cs:157`
- `FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs:97`
- `FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs:98`

### `110px`

- `FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs:116`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs:121`

### `120px`

- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeListViewModel.cs:158`
- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeListViewModel.cs:159`
- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeListViewModel.cs:160`
- `FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs:147`
- `FinanceManager.Web/ViewModels/Securities/SecuritiesListViewModel.cs:148`
- `FinanceManager.Web/ViewModels/Securities/Prices/SecurityPricesListViewModel.cs:115`
- `FinanceManager.Web/ViewModels/Securities/Prices/SecurityPricesListViewModel.cs:116`

### `160px`

- `FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs:117`
- `FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs:118`
- `FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs:99`
- `FinanceManager.Web/ViewModels/Setup/UserListViewModel.cs:100`
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs:120`

### `180px`

- `FinanceManager.Web/ViewModels/Mcp/McpAccessListViewModel.cs:115`

## 3. `OverlayMaxWidth`-Aufruferwerte

| Wert | Aufrufer | Token-Klasse |
|---|---|---|
| `min(60rem, 95vw)` | `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs:640` | `.fm-overlay-xl` |
| *(nicht gesetzt)* | alle übrigen Overlays | `.fm-overlay-default` (bisheriger Fallback `90vH`) |

Der bisherige Fallback `90vH` (sic — Einheit `vh` in gemischter Schreibweise, CSS-Einheiten sind
case-insensitiv) wird exakt als `max-width: 90vh` in `.fm-overlay-default` reproduziert; das sichtbare Verhalten
bleibt dadurch unverändert. Unbekannte zukünftige Werte fallen auf `.fm-overlay-default` zurück (dokumentiertes
Fallback-Verhalten) statt einen Inline-Style zu erzeugen.
