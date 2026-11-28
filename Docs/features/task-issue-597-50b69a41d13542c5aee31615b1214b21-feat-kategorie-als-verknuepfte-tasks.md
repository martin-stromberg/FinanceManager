# Tasks: „Kategorie" als verknüpfte Information in der Wertpapier-Detailansicht (Issue #597)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Infrastruktur | `GetEffectiveFieldGuidValue(string labelKey, Guid? fallback = null)` als `protected`-Helfer in `BaseCardViewModel<T>` anlegen (Semantik von `GetFieldGuidValue`, `SecurityCardViewModel` Z. 285–306) | Offen | — |
| 2 | UI / Ribbon | `SecurityCardViewModel.GetRibbonRegisterDefinition`: `Category`-Aktion an Position 0 der `Ribbon_Group_Linked`-Liste (`Ribbon_Category`, `#groups`, `Small`, `Disabled = Id == Guid.Empty || effectiveCategoryId == null`, Callback `OpenCategory` mit `card/securities/categories/{id}`) | Offen | — |
| 3 | Refactoring | `SecurityCardViewModel.BuildRequestFromModel`: lokale `GetFieldGuidValue` an `GetEffectiveFieldGuidValue` delegieren | Offen | — |
| 4 | UI / Ribbon | `BudgetPurposeCardViewModel.GetRibbonRegisterDefinition`: `Category` auf effektive Quelle (`Card_Caption_BudgetPurpose_BudgetCategoryId` / `Purpose?.BudgetCategoryId`), `Disabled` bei `Id == Guid.Empty`, Event `"Back"` → `"OpenCategory"` korrigieren | Offen | — |
| 5 | UI / Ribbon | `BankAccountCardViewModel.GetRibbonRegisterDefinition`: `OpenBankContact` auf effektive Quelle (`Card_Caption_Account_Contact` / `Account?.BankContactId`), `Disabled` bei `Id == Guid.Empty` | Offen | — |
| 6 | UI / Ribbon | `StatementDraftEntryCardViewModel.GetRibbonRegisterDefinition`: `OpenContact`/`OpenSavingsPlan`/`OpenSecurity` auf effektive Quelle (`Card_Caption_StatementDrafts_*` / `Entry?.X`), `Disabled` bei `EntryId == Guid.Empty` | Offen | — |
| 7 | UI / Ribbon | `StatementDraftCardViewModel.GetRibbonRegisterDefinition`: `OpenAccountDetails` auf effektive Quelle (`Card_Caption_StatementDrafts_AssignedAccount` / `Draft?.DetectedAccountId`), `Disabled` bei `DraftId == Guid.Empty`, effektive Id als String-Payload senden | Offen | — |
| 8 | Tests | `SecurityCardViewModelTests`: `Category` Position 0 in Linked-Gruppe, `Small`, Label `Ribbon_Category` | Offen | — |
| 9 | Tests | `SecurityCardViewModelTests`: `Category` disabled ohne Kategorie und bei `Id == Guid.Empty` (auch mit vorgewählter Kategorie) | Offen | — |
| 10 | Tests | `SecurityCardViewModelTests`: `Category` feuert `OpenCategory` mit `card/securities/categories/{id}` (persistiert + ungespeicherter Pending-Wert) | Offen | — |
| 11 | Tests | `BudgetPurposeCardViewModelTests` (neu): `Category` feuert `OpenCategory` mit `card/budget/categories/{id}`, Disabled-Regeln, effektiver Pending-Wert | Offen | — |
| 12 | Tests | `AccountDetailViewModelTests`: `OpenBankContact` nutzt effektive Kontakt-Id (`contacts,{id}`-Payload), Disabled bei `Id == Guid.Empty` | Offen | — |
| 13 | Tests | `StatementDraftEntryCardViewModelTests` (neu): `OpenContact`/`OpenSavingsPlan`/`OpenSecurity` nutzen effektive Ids, Disabled-Regeln | Offen | — |
| 14 | Tests | `StatementDraftCardViewModelTests`: `OpenAccountDetails` sendet effektive Konto-Id als Payload, Disabled-Regeln | Offen | — |
| 15 | Tests | `RibbonConfigTests.SecurityCard_LinkedWithoutPerformance_AndReportsLarge`: erwartete Linked-Items auf `{Category, Postings, Attachments, Prices}` aktualisieren | Offen | — |
| 16 | E2E-Tests | `SecurityCardLinkedActionsPlaywrightTests` (neu): `#Category` navigiert zu `/card/securities/categories/{id}` ohne `back` | Offen | — |
| 17 | E2E-Tests | `SecurityCardLinkedActionsPlaywrightTests` (neu): ungespeicherte Kategorie-Änderung → `#Category` navigiert zur neuen Kategorie | Offen | — |
| 18 | E2E-Tests | `SecurityCardLinkedActionsPlaywrightTests` (neu): `#Category` disabled bei `/card/securities/new` (auch mit Vorauswahl) und ohne Kategorie | Offen | — |
| 19 | E2E-Tests | `BudgetPurposeCardLinkedActionsPlaywrightTests` (neu): `#Category` navigiert zu `/card/budget/categories/{id}` (Regression Back-Bug) | Offen | — |
| 20 | E2E-Tests | E2E-Test: `#OpenBankContact` auf Kontokarte nutzt ungespeichert geänderten Kontakt (`/card/contacts/{id}` mit `back=`) | Offen | — |
| 21 | E2E-Tests | E2E-Test: `#OpenAccountDetails` auf Kontoauszugskarte nutzt ungespeichert geändertes Konto (`/card/accounts/{id}` mit `back=`) | Offen | — |
| 22 | E2E-Tests | E2E-Test: `#OpenContact` auf Entry-Karte nutzt ungespeichert geänderten Kontakt (`/card/contacts/{id}` mit `back=`) | Offen | — |
| 23 | Verifikation | `dotnet build` + `dotnet test` (Unit, Integration, E2E) ausführen; E2E-Abnahme-Screenshots der neuen/überarbeiteten UI sichten | Offen | — |
