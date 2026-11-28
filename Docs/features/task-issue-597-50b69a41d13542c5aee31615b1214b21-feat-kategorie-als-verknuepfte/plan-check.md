# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. Wertpapierkarte zeigt in `Ribbon_Group_Linked` an erster Stelle eine kleine Aktion `Category` mit Label `Ribbon_Category` und Icon `#groups` | `SecurityCardViewModel.GetRibbonRegisterDefinition`: `UiRibbonAction("Category", localizer["Ribbon_Category"].Value, "<svg><use href='icons/sprite.svg#groups'/></svg>", UiRibbonItemSize.Small, …)` an Position 0 der Linked-Liste vor `Postings` (Plan §Übersicht, §Änderungen, Umsetzungsschritt 2) | Unit `Category_ExistsAtFirstPositionInLinkedGroup` (Position, `Small`, Label); E2E Pflicht-Szenario „`#Category` klicken → `/card/securities/categories/{catId}`" (DOM-Id `#Category`) | Abgedeckt |
| 2. Bei effektiver Kategorie Navigation zu `card/securities/categories/{CategoryId}` — auch bei ungespeicherter Auswahl; deaktiviert ohne Kategorie bzw. bei `Id == Guid.Empty` | Effektive Auflösung über neuen Basis-Helfer `GetEffectiveFieldGuidValue("Card_Caption_Security_Category", Security?.CategoryId)` (`_pendingFieldValues` → `CardField.ValueId` → Fallback); `Disabled = Id == Guid.Empty || effectiveCategoryId == null`; Callback `RaiseUiActionRequested("OpenCategory", "card/securities/categories/{id}")` ohne `?back=` (Plan §Programmabläufe 1–2, Umsetzungsschritte 1–2) | Unit `Category_RaisesOpenCategory_WithPersistedId`, `Category_RaisesOpenCategory_WithUnsavedPendingId`, `Category_Disabled_WhenNoCategoryAssigned`, `Category_Disabled_WhenNewUnsavedSecurity` (inkl. Disabled trotz Lookup-Vorauswahl); E2E Pflicht-Szenarien 1–3 (Happy Path, ungespeicherte Änderung, Disabled bei Neuanlage/ohne Kategorie) | Abgedeckt |
| 3. Alle vergleichbaren Linked-Card-Aktionen mit editierbarem Referenzfeld (mind. `BudgetPurposeCardViewModel`/`Category`, `BankAccountCardViewModel`/`OpenBankContact`, `StatementDraftEntryCardViewModel`/`OpenContact`/`OpenSavingsPlan`/`OpenSecurity`) verwenden den effektiven Feldwert | Alle vier abweichenden ViewModels umgestellt — zusätzlich der in der Bestandsaufnahme gefundene, nicht erwartete Fall `StatementDraftCardViewModel`/`OpenAccountDetails`; BudgetPurpose-`Category` gleichzeitig von fehlerhaftem `"Back"`-Event auf `"OpenCategory"` korrigiert (Plan §Programmabläufe 3, §Änderungen, Umsetzungsschritte 3–6). `SavingsPlanCardViewModel` als bereits effektive Referenz unverändert; `PostingsCardViewModel` o. ä. ohne editierbares Referenzfeld bewusst unverändert (Scope-Ausschluss 4) | Unit `Category_RaisesOpenCategory_ForBudgetPurpose` (Regression `"OpenCategory"` statt `"Back"` + effektiver Pending-Wert + Disabled), `OpenBankContact_UsesEffectiveContactId`, `OpenContact/OpenSavingsPlan/OpenSecurity_UseEffectiveIds`, `OpenAccountDetails_SendsEffectiveAccountId`; E2E Pflicht für BudgetPurpose, BankAccount und StatementDraftCard, E2E „Empfohlen" für StatementDraftEntry/`OpenContact` (s. Hinweise) | Abgedeckt |
| 4. Labels aus vorhandenen resx-Ressourcen (de/en); keine hartcodierten UI-Texte; relative URLs ohne führenden Slash | `localizer["Ribbon_Category"].Value`; Vorhandensein von `Ribbon_Category`/`Ribbon_BudgetCategory` de/en und `#groups` im Sprite in der Bestandsaufnahme verifiziert; Payloads `card/securities/categories/{id}` bzw. `card/budget/categories/{id}` relativ (Plan §Änderungen, Scope-Ausschluss „keine neuen resx/Icons" via Anforderung) | Unit-Tests assertieren Label (`Ribbon_Category` via Passthrough-Localizer) und Payload-Strings ohne führenden Slash | Abgedeckt |
| 5. Unit-Test in `SecurityCardViewModelTests` belegt Vorhandensein, Disabled-Zustand und Ziel-URL | Fünf neue Tests in `SecurityCardViewModelTests` unter Nutzung der vorhandenen Helfer `GetActions`/`GetAction`/`UiActionRequested`-Capture plus `CreateVm`-Erweiterung (Plan §Tests, Umsetzungsschritt 7) | `Category_ExistsAtFirstPositionInLinkedGroup`, `Category_Disabled_WhenNoCategoryAssigned`, `Category_Disabled_WhenNewUnsavedSecurity`, `Category_RaisesOpenCategory_WithPersistedId`, `Category_RaisesOpenCategory_WithUnsavedPendingId` | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine (Status: Plan vollständig).

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Wertpapierkarte: `#Category` sichtbar/aktiviert, Klick → `/card/securities/categories/{catId}` ohne `back` (Happy Path, AK 1+2) | `SecurityCardLinkedActionsPlaywrightTests` (neu, `Tests/Navigation/` o. `Tests/Securities/`), Pflicht | Abgedeckt |
| Wertpapierkarte: ungespeicherte Kategorie-Umwahl → `#Category` navigiert zur neuen Kategorie (effektiver Wert, AK 2) | `SecurityCardLinkedActionsPlaywrightTests`, Pflicht (Lookup-Interaktion `input.card-input` + `.lookup-item`) | Abgedeckt |
| Wertpapierkarte: `/card/securities/new` bzw. ohne Kategorie → `#Category` disabled, auch nach Formular-Vorauswahl (AK 2) | `SecurityCardLinkedActionsPlaywrightTests`, Pflicht | Abgedeckt |
| BudgetPurpose-Karte: `#Category` → `/card/budget/categories/{catId}` (Bugfix `"Back"` → `"OpenCategory"` + effektive Quelle, AK 3) | `BudgetPurposeCardLinkedActionsPlaywrightTests` (neu), Pflicht; Seed via `POST /api/budget/categories` + `POST /api/budget/purposes` | Abgedeckt |
| Kontokarte: ungespeicherte Kontakt-Umwahl → `#OpenBankContact` → `/card/contacts/{kontaktB}?back=…` (AK 3) | Erweiterung/Neuanlage E2E (z. B. `AccountsBackNavigationPlaywrightTests`), Pflicht | Abgedeckt |
| Kontoauszugskarte: ungespeicherte `AssignedAccount`-Umwahl → `#OpenAccountDetails` → `/card/accounts/{kontoB}?back=…` (AK 3, Bestandsaufnahme-Zusatzfund) | Neuer E2E-Test (`Tests/StatementDrafts/`), Pflicht; Seed via `POST /api/statement-drafts/preliminary` | Abgedeckt |
| StatementDraft-Entry-Karte: ungespeicherte Kontakt-Umwahl → `#OpenContact` → `/card/contacts/{kontaktB}?back=…` (AK 3) | Neuer E2E-Test (`Tests/StatementDrafts/`), **Empfohlen**; `OpenSavingsPlan`/`OpenSecurity` nur per Unit-Test (Begründung: identischer Mechanismus, komplexe Sichtbarkeitsbedingungen) | Abgedeckt — konkret geplant, aber nur „Empfohlen" priorisiert; siehe Hinweise |
| Geometrische Assertions (Dialoge/Overlays/Panels) | Begründet nicht erforderlich — nur Ribbon-Buttons und Navigationen geändert | Nicht erforderlich mit Begründung |
| Anpassung bestehender E2E-Tests | Keine nötig (begründet: Baseline-Tests betreffen unveränderte Karten bzw. nur Gruppen-Reihenfolge) | Nicht erforderlich mit Begründung |

## Fehlende oder unvollständige Planbestandteile

Keine (Status: Plan vollständig).

## Hinweise

- Das E2E-Szenario für `StatementDraftEntryCardViewModel`/`OpenContact` ist als „Empfohlen" klassifiziert. Da `OpenSavingsPlan`/`OpenSecurity` wegen ihrer Sichtbarkeitsbedingungen (`_contactIsSelf`, `_accountAllowsSavings`, `contactIsBankContact`) ausschließlich per Unit-Test abgesichert werden, sollte das empfohlene Szenario in der Umsetzung nicht gestrichen werden — andernfalls fehlt für dieses verbindlich einbezogene ViewModel jeglicher E2E-Nachweis (Unit-Tests kompensieren keine fehlende E2E-Abdeckung eines Benutzerflusses).
- Verortung der Testklassen gegen den Bestand verifiziert: `FinanceManager.Tests/ViewModels/AccountDetailViewModelTests.cs` existiert und enthält den `FindRibbonAction`-Helfer für `BankAccountCardViewModel` (Z. 15, 324); `CreateLoadedEntryCardAsync` existiert in `FinanceManager.Tests/ViewModels/StatementDraftCardViewModelTests.cs` (Z. 138) und kann als Muster für die neue `StatementDraftEntryCardViewModelTests` dienen.
- Die Referenzaktion `SavingsPlanCardViewModel.Category` besitzt keinen `Id == Guid.Empty`-Disabled-Check (bei Neuanlage mit vorgewählter Kategorie aktiv) — bewusst außerhalb des Scope, da die Anforderung nur den Datenquellen-Bezug (effektiver Wert) angleicht; das unterschiedliche Neuanlage-Verhalten ist in der Bestandsaufnahme dokumentiert.
- `EnumCoverageTests` ist nicht betroffen (keine neuen Enum-Member geplant) — konsistent mit der Bestandsaufnahme.
