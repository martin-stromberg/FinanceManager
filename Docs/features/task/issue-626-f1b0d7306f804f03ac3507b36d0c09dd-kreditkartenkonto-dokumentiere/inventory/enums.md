# Enums — Bestandsaufnahme

## `AccountType`
Datei: `FinanceManager.Shared/Dtos/Accounts/AccountType.cs`

| Wert | Bedeutung |
|------|-----------|
| `Giro = 0` | Giro-/Kontokorrentkonto (XML-Doc: „Checking/current account.") |
| `Savings = 1` | Sparkonto (XML-Doc: „Savings account.") |
| `CreditCard = 2` | Kreditkarten-Abrechnungskonto (XML-Doc Zeilen 12–14: „Credit card settlement account. Statement drafts of this account type may only be booked indirectly as a split of a parent statement entry (the debiting giro statement line) — never standalone.") |

### Verwendung / referenzierende Stellen

- `FinanceManager.Domain/Accounts/Account.cs:17,36` — `Account.Type` wird im Konstruktor gesetzt (`Guards`-Pflichtfeld), zusätzlich `SetType(AccountType)` (Zeile 112); Teil von `Account.AccountBackupDto` (Zeile 198).
- `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs:197` — Kartenfeld `Card_Caption_Account_Type` mit `lookupType: "Enum:AccountType"`, `editable: (a.Id == Guid.Empty)` → der Kontotyp ist in der Oberfläche nur bei Neuanlage änderbar.
- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs:121` — Listendarstellung über lokalisierte Schlüssel `EnumType_AccountType_{Wert}`.
- `FinanceManager.Web/Resources/Pages.de.resx:150-156` / `Pages.en.resx:150-156` — lokalisierte Anzeigenamen `EnumType_AccountType_Giro`/`_Savings`/`_CreditCard` in beiden Sprachen vorhanden.
- `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` — `CreditCard`-Sonderregeln in `CommitAsync` (Zeile 1436), `SetAccountAsync` (Zeile 1539), `ValidateCoreAsync` (Zeile 1870, 1935), `SetEntrySplitDraftAsync` (Zeile 1680).
- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs:234` — `LinkableAccounts` filtert auf `AccountType.Savings` → `CreditCard`-Konten sind von der Sparplan-Verknüpfung ausgeschlossen (serverseitig gespiegelt in `SavingsPlanAccountLinkService`).
- MCP: `FmStatementDraftValidateTool.cs:232`, `FmStatementDraftPrepareBookingTool.cs:160`, `FmStatementDraftBookTool.cs:148,157`, `FmStatementDraftAnalyzeTool.cs:482`, `FmStatementDraftCompleteTool.cs:468`, `FmAccountsManageTool.cs:105` (schreibt `accountType` mit allen drei Werten), `McpRightsEditor.razor:629` (Rechtefilter „Kontotypen" listet alle Werte).
- `Docs/help/mcp-server/datenmodell.md:37` — dokumentiert alle drei Werte bereits inkl. `CreditCard`-Bedeutung.
