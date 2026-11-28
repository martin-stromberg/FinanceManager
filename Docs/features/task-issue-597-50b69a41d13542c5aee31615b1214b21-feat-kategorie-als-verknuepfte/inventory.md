# Inventory — Issue #597: Kategorie als verknüpfte Information (Security-Card)

Bestandsaufnahme für die Aufgabe „Kategorie als verknüpfte Information" auf der Wertpapier-Karte, erweitert um den vom Auftraggeber geforderten Audit aller vergleichbaren „Linked/Open"-Ribbon-Aktionen in sämtlichen Card-ViewModels hinsichtlich effektiver (inkl. ungespeicherter) vs. persistierter Werte.

- Branch: `task/issue-597-50b69a41d13542c5aee31615b1214b21-feat-kategorie-als-verknuepfte`
- HEAD: `a6f4a93` (2026-11-28) — unverändert während der Bestandsaufnahme (kein Produktivcode geändert)
- Anforderung: `requirement.md`; Anforderungsdetails: Punkt 5 (`UiRibbonAction("Category", …, "#groups", Small)` an Position 0 der Gruppe `Ribbon_Group_Linked` im `SecurityCardViewModel`, Disabled bei `Id == Guid.Empty || effectiveCategoryId == null`, Callback `RaiseUiActionRequested("OpenCategory", "card/securities/categories/{id}")` — relativ, kein `?back=`, kein `RequestOpenLinkedCard`).

## Detaildokumente

| Dokument | Inhalt |
|----------|--------|
| `inventory/viewmodels.md` | Vollständiger Audit aller Card-ViewModels: Linked-Aktionen, Datenquelle (persistiert vs. effektiv), Feld-Editierbarkeit, Disabled-Verhalten, Abweichungstabelle |
| `inventory/infrastructure.md` | Ribbon-Modelle und Gruppen-Sortierung, Pending-Value-Mechanismus (`_pendingFieldValues`, `CardField.ValueId`, `ApplyPendingValues`), `CardPage.razor`-Action-Handler, `CardViewModelResolver`, resx, Sprite |
| `inventory/tests.md` | Testprojekte, relevante Testklassen und Helfer, E2E-Fixtures, Baseline-Ergebnisse mit TRX-Artefakten |

## Kernbefunde

### Zielstelle `SecurityCardViewModel`

- `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs`, `[CardRoute("securities")]`.
- Gruppe `Ribbon_Group_Linked` (Sort 55) enthält heute `Postings`, `Attachments`, `Prices` (Z. 378–383) — **keine** Kategorie-Aktion; `RibbonConfigTests.SecurityCard_LinkedWithoutPerformance_AndReportsLarge` (Z. 281) assertiert diese Liste exakt und muss angepasst werden.
- Kategorie-Referenzfeld `Card_Caption_Security_Category` (Z. 338): `editable: true`, `lookupType: "SecurityCategory"`, `valueId: dto?.CategoryId ?? Model.CategoryId`.
- Effektivwert-Auflösung existiert bereits als lokale Helfer in `BuildRequestFromModel` (`GetFieldGuidValue`, Z. 285–306): `_pendingFieldValues[key]` (`LookupItem.Key`/`Guid`/String) → `CardField.ValueId` → Fallback. `Model.CategoryId` ist **keine** zuverlässige Quelle — wird beim Laden nicht aus dem DTO übernommen, nur in `ApplyPendingValuesToModel` (Z. 525–559, nur beim Speichern).
- Zielroute `card/securities/categories/{id}` existiert: `[CardRoute("securities","categories")]` → `SecurityCategoryCardViewModel`.
- `OpenCategory`-Handler in `CardPage.razor` (Z. 257–259) existiert generisch (`NavigateTo(payload)`); `Ribbon_Category` (de/en) und Icon `#groups` sind vorhanden.

### Referenzimplementierung `SavingsPlanCardViewModel`

- `Category`-Aktion (Z. 860): `card/savings-plans/categories/{Model.CategoryId}` via `"OpenCategory"`, `Disabled: Model.CategoryId is null`.
- Effektivität über `Model.CategoryId`: beim Laden aus DTO befüllt (Z. 160), bei Lookup-Auswahl via `ValidateLookupField`-Override (Z. 773–793) synchronisiert.

### Audit-Ergebnis: Abweichungen (persistiert statt effektiv bei editierbarem Feld)

Vier Card-ViewModels öffnen verknüpfte Karten aus dem geladenen DTO, obwohl das Referenzfeld editierbar ist — ungespeicherte Änderungen werden ignoriert:

1. **`BudgetPurposeCardViewModel`** — `Category` nutzt `Purpose?.BudgetCategoryId`; Feld `Card_Caption_BudgetPurpose_BudgetCategoryId` editierbar. Zusatzfund: Callback feuert `"Back"` statt `"OpenCategory"` und erzeugt in `CardPage` mutmaßlich die falsche Route `list/budget/card/budget/categories/{id}`.
2. **`BankAccountCardViewModel`** — `OpenBankContact` nutzt `Account.BankContactId`; Feld `Card_Caption_Account_Contact` editierbar.
3. **`StatementDraftEntryCardViewModel`** — `OpenContact`/`OpenSavingsPlan`/`OpenSecurity` nutzen `Entry?.ContactId/SavingsPlanId/SecurityId`; alle drei Felder editierbar (je nach Kontext/Lock).
4. **`StatementDraftCardViewModel`** — `OpenAccountDetails` nutzt `Draft.DetectedAccountId`; Feld `Card_Caption_StatementDrafts_AssignedAccount` **ist** editierbar (Abweichung von der Annahme in der Anforderung, die das Feld als nicht editierbar beschrieb). `CardPage` enthält zusätzlich einen VM-spezifischen Fallback auf `Draft.DetectedAccountId` (Z. 244–256).

### Unverändert zu lassen (kein editierbares Referenzfeld)

- `PostingsCardViewModel` — `OpenAccount`/`OpenContact`/`OpenSavingsPlan`/`OpenSecurity`: Karte besitzt keine editierbaren Felder.
- `ContactCardViewModel` — editierbares Feld `Card_Caption_Contact_Category` ohne Linked-Aktion (kein Scope für Neuanlage).
- `BudgetPurposeCardViewModel.SourceId`, `BudgetRuleCardViewModel` (Back über `BudgetPurposeId`), alle Kategorie-/Setup-/User-/MCP-Karten: keine kartenfeldbezogenen Linked-Aktionen.
- `SavingsPlanCardViewModel.OpenLinkedAccount` (Panel-Callback, keine Ribbon-Aktion, keine Feldreferenz).

### Mechanische Spielregeln (aus AGENT.md verifiziert)

- Linked-Gruppe kommt in sortierten Karten nach Manage/Bookings (Sort 55), `UiRibbonItemSize.Small`, Label aus resx, Icons aus `icons/sprite.svg`.
- Interne URLs relativ (kein `href="/…"`, kein `NavigateTo("/…")`) — `?back=`-Anhang nur bei `RequestOpenLinkedCard`-Muster; die neue Category-Aktion folgt dem SavingsPlan-Muster **ohne** Back-Parameter.
- Ribbon wird pro Render neu aufgebaut → `Disabled` spiegelt Pending-Werte bereits, sobald `GetRibbonRegisterDefinition` sie liest.

## Betroffene Arbeitspakete für die Umsetzung

1. `SecurityCardViewModel`: neue `Category`-Aktion an Position 0 der Linked-Gruppe mit effektiver Kategorie-Auflösung (Muster `GetFieldGuidValue` auf Instanzebene heben oder gleichwertig).
2. Abweichungs-Ausgleich: `BudgetPurposeCardViewModel.Category`, `BankAccountCardViewModel.OpenBankContact`, `StatementDraftEntryCardViewModel.Open*`, `StatementDraftCardViewModel.OpenAccountDetails` auf effektive Quelle umstellen.
3. Tests: `SecurityCardViewModelTests` (Category vorhanden/Disabled/URL), `RibbonConfigTests.SecurityCard_LinkedWithoutPerformance_AndReportsLarge` anpassen; ggf. ergänzende Tests je behobener Abweichung.
4. Baseline: Unit 2558/2558 und Integration 180/180 grün; E2E 190/193 mit 3 präexistierenden `UpdateSetupPlaywrightTests`-Timeouts (`.setup-update-tab`, setup-bedingt, unabhängig von dieser Änderung) — Details in `inventory/tests.md`.
