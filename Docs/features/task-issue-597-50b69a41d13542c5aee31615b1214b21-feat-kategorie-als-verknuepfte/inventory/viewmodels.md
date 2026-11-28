# Bestandsaufnahme: Card-ViewModels und Linked-/Open-Aktionen

Systematische Erfassung aller Karten-ViewModels unter `FinanceManager.Web/ViewModels/` (Erkennungsmerkmal `[CardRoute]`, Basis `BaseCardViewModel<T>`). Je ViewModel: vorhandene Linked/Open-Aktionen in der Gruppe `Ribbon_Group_Linked`, die verwendete Datenquelle (persistiertes DTO vs. effektiver Wert aus `CardField.ValueId`/`_pendingFieldValues`/Model), Editierbarkeit des referenzierten Kartenfelds und Disabled-Verhalten bei `Id == Guid.Empty`.

Bewertungslegende:
- **effektiv** — die Aktion nutzt den aktuell im Formular sichtbaren Wert inkl. ungespeicherter Änderungen.
- **persistiert (abweichend)** — die Aktion nutzt den geladenen DTO-Wert, obwohl das Referenzfeld editierbar ist; ungespeicherte Änderungen werden ignoriert.
- **persistiert (ok)** — kein nutzereditierbares Feld für die Referenz vorhanden.
- **kein Referenzfeld** — Aktion zeigt nicht auf einen per Kartenfeld änderbaren Datensatz.

## `SecurityCardViewModel` — `[CardRoute("securities")]`
Datei: `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs`

Gruppe `Ribbon_Group_Linked` (Sort 55), `GetRibbonRegisterDefinition` Zeilen 355–392:

| Aktion | Ziel / Mechanismus | Datenquelle | Referenzfeld editierbar? | Disabled bei `Id == Guid.Empty`? |
|--------|--------------------|-------------|--------------------------|----------------------------------|
| `Postings` (Z. 380) | `list/postings/security/{Id}` via `RaiseUiActionRequested("OpenPostings", url)` | eigene `Id` (kein Referenzfeld) | — | ja (`!(Id != Guid.Empty)`) |
| `Attachments` (Z. 381) | `RequestOpenAttachments(AttachmentEntityKind.Security, Id)` | eigene `Id` | — | ja |
| `Prices` (Z. 382) | `list/securities/prices/{Id}` via `RaiseUiActionRequested("OpenPrices", url)` | eigene `Id` | — | ja |

- **Kategorie-Aktion: nicht vorhanden** (Ziel der Anforderung).
- Referenzfeld `Card_Caption_Security_Category` (Z. 338): `editable: true`, `lookupType: "SecurityCategory"`, `valueId: dto?.CategoryId ?? Model.CategoryId`, kein `lookupField`, kein `allowAdd`.
- `Model.CategoryId` wird beim Laden **nicht** aus dem DTO übernommen (`LoadAsync` Z. 142–176 setzt nur `Security = dto`); es wird erst in `ApplyPendingValuesToModel()` (Z. 525–559, nur beim Speichern aufgerufen) aus `_pendingFieldValues` befüllt → als alleinige Quelle für den effektiven Wert ungeeignet.
- Effektiver Wert heute nur in `BuildRequestFromModel()` über lokale Helfer `GetFieldText`/`GetFieldGuidValue` (Z. 263–328, `GetFieldGuidValue` Z. 285–306): erst `_pendingFieldValues[key]` (`Key`-Property/`Guid`/parsebarer String), dann `CardRecord.Fields[...].ValueId`, dann Fallback.
- `SecurityCardViewModel` überschreibt `ValidateLookupField` **nicht** (nur Basis-Implementierung `BaseCardViewModel`, Z. 117–129).

## `SavingsPlanCardViewModel` — `[CardRoute("savings-plans")]` (Referenzimplementierung)
Datei: `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs`

Gruppe `Ribbon_Group_Linked` (Sort 55), Z. 858–863:

| Aktion | Ziel / Mechanismus | Datenquelle | Referenzfeld editierbar? | Disabled bei `Id == Guid.Empty`? |
|--------|--------------------|-------------|--------------------------|----------------------------------|
| `Category` (Z. 860) | `card/savings-plans/categories/{Model.CategoryId}` via `RaiseUiActionRequested("OpenCategory", url)` | `Model.CategoryId` — **effektiv** (s. u.) | `Card_Caption_SavingsPlan_Category` (Z. 630–639): `editable: true`, `lookupType: "SavingsPlanCategory"`, `allowAdd: true` | `Disabled: Model.CategoryId is null` — **kein** `IsEdit`-/`Id`-Check (bei Neuanlage mit vorgewählter Kategorie aktiv) |
| `OpenPostings` (Z. 861) | `list/postings/savings-plan/{Id}` via `"OpenPostings"` | eigene `Id` | — | `!IsEdit` |
| `OpenAttachments` (Z. 862) | `RequestOpenAttachments(AttachmentEntityKind.SavingsPlan, Id)` | eigene `Id` | — | `!IsEdit` |

- Effektivitäts-Muster: `Model` (`SavingsPlanCreateRequest`-Record) wird beim Laden aus dem DTO befüllt (Z. 160) und `ValidateLookupField` (Z. 773–793) synchronisiert `Model.CategoryId` bei Auswahl im Feld `Card_Caption_SavingsPlan_Category` → `Model.CategoryId` ist der effektive Wert.
- Zusätzlich (keine Ribbon-Aktion): `OpenLinkedAccount(Guid)` (Z. 320–327) → `RaiseUiActionRequested("OpenAccountDetails", accountId)`; aufgerufen aus `Components/Shared/SavingsPlanLinkedAccountsPanel.razor:156`; verknüpfte Konten sind serverseitige Links, kein Kartenfeld.

## `BudgetPurposeCardViewModel` — `[CardRoute("budget", "purposes")]`
Datei: `FinanceManager.Web/ViewModels/Budget/BudgetPurposeCardViewModel.cs`

Gruppe `Ribbon_Group_Linked` (Sort 55), Z. 464–484:

| Aktion | Ziel / Mechanismus | Datenquelle | Referenzfeld editierbar? | Disabled bei `Id == Guid.Empty`? |
|--------|--------------------|-------------|--------------------------|----------------------------------|
| `Category` (Z. 466–483) | `RaiseUiActionRequested("Back", $"card/budget/categories/{id}")` | `Purpose?.BudgetCategoryId` — **persistiert (abweichend)** | `Card_Caption_BudgetPurpose_BudgetCategoryId` (Z. 242–251): `editable: true`, `lookupType: "BudgetCategory"`, `allowAdd: true`, `valueId: dto.BudgetCategoryId` | `Disabled: Purpose?.BudgetCategoryId == null \|\| == Guid.Empty` — bei Neuanlage `BudgetCategoryId == null` → disabled |

- Nebenbefund (Mechanismus): Der Callback löst die UI-Action `"Back"` mit Payload `card/budget/categories/{id}` aus (kein `OpenCategory`). In `CardPage.razor` (Z. 133–197) erfüllt dieser Payload weder den URL-Check (`/`-/`http`-Prefix) noch `Guid.TryParse` und enthält kein Komma → Fallunterscheidung `parts.Length == 1` → `NavigateTo($"list/{Kind}/{payload}")` = `list/budget/card/budget/categories/{id}`. Die Kategorie-Navigation des BudgetPurpose ist damit vermutlich funktional defekt — Ist-Beobachtung, bei Umsetzung zu berücksichtigen.
- Feld `Card_Caption_BudgetPurpose_SourceId` (Z. 241): `editable: true`, `lookupType` dynamisch (`Contact`/`ContactCategory`/`SavingsPlan`), `valueId: dto.SourceId` → zeigt auf einen verknüpften Datensatz, **ohne** Linked-Aktion. Bestand der Bestandsaufnahme, kein automatischer Scope.
- `BuildDto` (Z. 418–438) liest den effektiven Wert bereits korrekt aus `CardRecord.Fields[...].ValueId` (gemergt via `ApplyPendingValues`, Z. 263).

## `BankAccountCardViewModel` — `[CardRoute("accounts")]`
Datei: `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`

Gruppe `Ribbon_Group_Linked` (kein Sort → Default 0; Rendern nach Manage/Bookings, Z. 362–368), Aktionen Z. 296–317:

| Aktion | Ziel / Mechanismus | Datenquelle | Referenzfeld editierbar? | Disabled bei `Id == Guid.Empty`? |
|--------|--------------------|-------------|--------------------------|----------------------------------|
| `OpenPostings` (Z. 298–303) | `list/postings/account/{Id}` via `"OpenPostings"` | eigene `Id` | — | `Account == null` (bei Neuanlage ist `Account.Id == Guid.Empty`, `Account != null` → **nicht** disabled) |
| `OpenBankContact` (Z. 304–311) | `RaiseUiActionRequested("OpenBankContact", $"contacts,{Account.BankContactId}")` → `CardPage` navigiert `card/contacts/{id}?back=…` | `Account.BankContactId` — **persistiert (abweichend)** | `Card_Caption_Account_Contact` (Z. 200): `editable: true`, `lookupType: "Contact"`, `lookupFilter: "Type=Bank"`, `valueId: a.BankContactId` | `Account == null \|\| Account.BankContactId == Guid.Empty` — bei Neuanlage `BankContactId == Guid.Empty` → disabled |
| `OpenAttachments` (Z. 312–316) | `RequestOpenAttachments(AttachmentEntityKind.Account, Id)` | eigene `Id` | — | `Account == null` (s. o.) |

- Bestehender Effektivwert-Präzedenzfall im selben VM: `EffectiveIsCollectionAccount` (Z. 84–87) liest zuerst `_pendingFieldValues`, dann `Account?.IsCollectionAccount`.

## `StatementDraftEntryCardViewModel` — `[CardRoute("statement-drafts", "entries")]`
Datei: `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs`

Gruppe `Ribbon_Group_Linked` (kein Sort → Default 0), Z. 1013–1028:

| Aktion | Ziel / Mechanismus | Datenquelle | Referenzfeld editierbar? | Disabled? |
|--------|--------------------|-------------|--------------------------|-----------|
| `OpenContact` (Z. 1015–1018) | `RequestOpenLinkedCard("contacts", Entry?.ContactId)` | `Entry?.ContactId` — **persistiert (abweichend)** | `Card_Caption_StatementDrafts_Contact` (Z. 104): `editable: !isLocked` (auch außerhalb `_isEditMode` editierbar), `valueId: entry.ContactId`, `allowAdd: true` | `Entry == null \|\| Entry.ContactId == null` |
| `OpenSavingsPlan` (Z. 1019–1022) | `RequestOpenLinkedCard("savings-plans", Entry?.SavingsPlanId)` | `Entry?.SavingsPlanId` — **persistiert (abweichend)** | `Card_Caption_StatementDrafts_SavingsPlan` (Z. 125): `editable: true` (nur angezeigt bei `_contactIsSelf && _accountAllowsSavings` bzw. Alt-Zuordnung), `valueId: entry.SavingsPlanId` | `Entry == null \|\| Entry.SavingsPlanId == null` |
| `OpenSecurity` (Z. 1023–1026) | `RequestOpenLinkedCard("securities", Entry?.SecurityId)` | `Entry?.SecurityId` — **persistiert (abweichend)** | `Card_Caption_StatementDrafts_Security` (Z. 138): `editable: securityEditable` (`_accountAllowsSecurity && !isLocked && contactIsBankContact`), `valueId: entry.SecurityId` | `Entry == null \|\| Entry.SecurityId == null` |
| `OpenAssignedStatement` (Z. 1040–1045, konditional) | `card/statement-drafts/{Entry.SplitDraftId}` via `"OpenPostings"` | `Entry?.SplitDraftId` — kein nutzereditierbares Feld → persistiert (ok) | nein | `false` (nur eingeblendet wenn `SplitDraftId` gesetzt) |

- Pending-Verarbeitung: `SaveAsync` (Z. 415 ff.) liest `PendingFieldValues` für Contact/SavingsPlan/Security (Z. 703–783) → `StatementDrafts_SaveEntryAllAsync`; `Entry` wird erst danach refresht. Bis zum Speichern laufen die Linked-Aktionen dem effektiven Feldwert hinterher.
- `RequestOpenLinkedCard` hängt `?back=<aktuelle Uri>` an (`BaseViewModel.cs` Z. 356–379).

## `StatementDraftCardViewModel` — `[CardRoute("statement-drafts")]`
Datei: `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs`

Gruppe `Ribbon_Group_Linked` (kein Sort → Default 0), Z. 417–421:

| Aktion | Ziel / Mechanismus | Datenquelle | Referenzfeld editierbar? | Disabled? |
|--------|--------------------|-------------|--------------------------|-----------|
| `OpenAccountDetails` (Z. 419) | `RaiseUiActionRequested("OpenAccountDetails")` ohne Payload → `CardPage` Fallback `Draft.DetectedAccountId` | `Draft.DetectedAccountId` — **persistiert (abweichend)** | `Card_Caption_StatementDrafts_AssignedAccount` (Z. 227–240): `editable: true`, `lookupType: "bankaccount"`, `valueId: Draft.DetectedAccountId`, `allowAdd: true` | `Draft == null \|\| Draft.DetectedAccountId == null` |

- **Abweichung von der Anforderungs-Annahme:** Die Anforderung beschreibt `DetectedAccountId` als „kein nutzereditierbares Feld". Verifiziert: Das Feld `Card_Caption_StatementDrafts_AssignedAccount` ist auf der Karte editierbar und wird über `StatementDrafts_SetAccountAsync` persistiert (`SaveAsync` Z. 646–726). Ungespeicherte Konto-Neuwahl wird von `OpenAccountDetails` ignoriert → Abweichung, Ausgleichskandidat.
- `CardPage.razor` `case "OpenAccountDetails"` (Z. 244–256) hat zudem einen VM-spezifischen Fallback auf `StatementDraftCardViewModel.Draft.DetectedAccountId` — bei Umstellung auf Payload-Übergabe zu beachten.

## `PostingsCardViewModel` — `[CardRoute("postings")]`
Datei: `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`

Gruppe `Ribbon_Group_Linked` (kein Sort → Default 0), Z. 137–144:

| Aktion | Ziel / Mechanismus | Datenquelle | Referenzfeld editierbar? | Disabled? |
|--------|--------------------|-------------|--------------------------|-----------|
| `OpenAccount` (Z. 139) | `RequestOpenLinkedCard("accounts", Posting?.AccountId)` | `Posting?.AccountId` — persistiert (ok) | nein (Karte hat **keine** editierbaren Felder, Z. 90–111) | `Posting?.AccountId == null` |
| `OpenContact` (Z. 140) | `RequestOpenLinkedCard("contacts", Posting?.ContactId)` | `Posting?.ContactId` — persistiert (ok) | nein | `Posting?.ContactId == null` |
| `OpenSavingsPlan` (Z. 141) | `RequestOpenLinkedCard("savings-plans", Posting?.SavingsPlanId)` | `Posting?.SavingsPlanId` — persistiert (ok) | nein | `Posting?.SavingsPlanId == null` |
| `OpenSecurity` (Z. 142) | `RequestOpenLinkedCard("securities", Posting?.SecurityId)` | `Posting?.SecurityId` — persistiert (ok) | nein | `Posting?.SecurityId == null` |
| `OpenAttachments` (Z. 143) | `RequestOpenAttachments(AttachmentEntityKind.Posting, Id)` | eigene `Id` | — | `Posting == null` |

## `ContactCardViewModel` — `[CardRoute("contacts")]`
Datei: `FinanceManager.Web/ViewModels/Contacts/ContactCardViewModel.cs`

Gruppe `Ribbon_Group_Linked` (Sort 55), Z. 297–304:

| Aktion | Ziel / Mechanismus | Datenquelle | Referenzfeld editierbar? | Disabled? |
|--------|--------------------|-------------|--------------------------|-----------|
| `OpenPostings` (Z. 299) | `list/postings/contact/{Id}` via `"OpenPostings"` | eigene `Id` | — | `Contact == null` |
| `Attachments` (Z. 300–303) | `RequestOpenAttachments(AttachmentEntityKind.Contact, Id)` | eigene `Id` | — | `Contact == null` |

- Editierbares Referenzfeld ohne Linked-Aktion: `Card_Caption_Contact_Category` (Z. 158): `editable: true`, `lookupType: "ContactCategory"`, `valueId: c.CategoryId` → **kein** Kategorie-Aufruf vorhanden (per Anforderung nur Bestand der Bestandsaufnahme, keine Neuanlage).

## Karten ohne `Ribbon_Group_Linked`-Gruppe

| ViewModel | `[CardRoute]` | Anmerkung |
|-----------|---------------|-----------|
| `BudgetCategoryCardViewModel` | `("budget","categories")` | nur Navigation + Manage (Z. 118–131); kein editierbares Referenzfeld |
| `ContactGroupCardViewModel` | `("contacts","categories")` | nur Navigation + Manage (Z. 204–218); kein Referenzfeld |
| `SavingsPlanCategoryCardViewModel` | `("savings-plans","categories")` | nur Navigation + Manage (Z. 184–197); kein Referenzfeld |
| `SecurityCategoryCardViewModel` | `("securities","categories")` | nur Navigation + Manage (Z. 198–212); kein Referenzfeld — **Zielroute `card/securities/categories/{id}` existiert** |
| `BudgetRuleCardViewModel` | `("budget","rules")` | Navigation + Manage + `Ribbon_Group_Fields` (Z. 362–411); `Back` nutzt `InitBack`/`BudgetPurposeId` (persistiert, kein Kartenfeld); kein Referenzfeld mit Linked-Aktion |
| `UserCardViewModel` | `("users")` | Navigation + Manage (Z. 362–412); kein Referenzfeld |
| `McpAccessCardViewModel` | `("mcp-accesses")` | Navigation + Manage (Z. 734–783); nur Enum-Lookups, kein Referenzfeld |
| `McpApprovalCenterViewModel` | `("mcp-approvals")` | Navigation + Manage (Z. 397–415) |
| `McpAuditViewModel` | `("mcp-audit")` | Navigation + Manage (Z. 325–343) |
| `McpSecurityOverviewViewModel` | `("mcp-security")` | Navigation + Manage (Z. 144–162) |
| `SetupCardViewModel` | `("setup")` | eigene Gruppen (Z. 463 ff.); kein Linked-Konzept |

## Listen-ViewModels mit `Ribbon_Group_Linked`-Tab (Kontext, nicht Karten-Scope)

- `McpAccessListViewModel` (Z. ~252): `Ribbon_Group_Linked` (Sort 55) mit Navigation zu `card/mcp-security` — Listen-Aktion, kein Kartenfeld-Bezug.
- `ContactListViewModel` (Z. 115) / `SavingsPlansListViewModel` (Z. 298) / `SecuritiesListViewModel` (Z. 176): `OpenCategories`-Aktionen (Gruppen-/Kategorien-Verwaltungsliste) — keine kartenbezogenen Linked-Aktionen.

## Zusammenfassung der Abweichungen (verifiziert)

| ViewModel | Aktion(en) | Persistierte Quelle | Effektive Quelle (vorhanden) |
|-----------|-----------|---------------------|------------------------------|
| `BudgetPurposeCardViewModel` | `Category` | `Purpose?.BudgetCategoryId` | `_pendingFieldValues["Card_Caption_BudgetPurpose_BudgetCategoryId"]` / `CardField.ValueId` |
| `BankAccountCardViewModel` | `OpenBankContact` | `Account.BankContactId` | `_pendingFieldValues["Card_Caption_Account_Contact"]` / `CardField.ValueId` |
| `StatementDraftEntryCardViewModel` | `OpenContact`, `OpenSavingsPlan`, `OpenSecurity` | `Entry?.ContactId`/`SavingsPlanId`/`SecurityId` | `_pendingFieldValues` der jeweiligen `Card_Caption_StatementDrafts_*`-Felder / `CardField.ValueId` |
| `StatementDraftCardViewModel` | `OpenAccountDetails` | `Draft.DetectedAccountId` | `_pendingFieldValues["Card_Caption_StatementDrafts_AssignedAccount"]` / `CardField.ValueId` — **zusätzlicher, in der Anforderung nicht erwarteter Fund** |
| `SecurityCardViewModel` | `Category` (neu anzulegen) | — | `_pendingFieldValues["Card_Caption_Security_Category"]` / `CardField.ValueId` / `Security?.CategoryId` |

Referenz (bereits effektiv): `SavingsPlanCardViewModel.Category` über `Model.CategoryId` + `ValidateLookupField`-Synchronisation.
