# Umsetzungsplan: „Kategorie" als verknüpfte Information in der Wertpapier-Detailansicht (Issue #597)

## Übersicht

Die Wertpapierkarte (`SecurityCardViewModel`) erhält in der Ribbon-Gruppe `Ribbon_Group_Linked` an erster Stelle eine neue kleine Aktion `Category`, die über das generische UI-Action-Event `OpenCategory` zur Karte der effektiv ausgewählten Wertpapierkategorie navigiert (`card/securities/categories/{id}`). Parallel werden alle vergleichbaren Linked-Aktionen mit editierbarem Referenzfeld auf denselben effektiven-Wert-Bezug umgestellt (`BudgetPurposeCardViewModel`, `BankAccountCardViewModel`, `StatementDraftEntryCardViewModel`, `StatementDraftCardViewModel`); dabei wird der in der Bestandsaufnahme gefundene Navigations-Bug der BudgetPurpose-Kategorie-Aktion (`"Back"` statt `"OpenCategory"`) behoben. Die Auflösung des effektiven Werts erfolgt über einen neuen, von allen fünf ViewModels gemeinsam genutzten `protected`-Helfer in `BaseCardViewModel<T>`.

## Scope-Klärung

|| Feld | Festlegung |
||------|------------|
|| Verarbeitungseinheit | Karten-ViewModels mit `Ribbon_Group_Linked`-Aktionen, die auf einen per Kartenfeld änderbaren Referenzdatensatz zeigen: `SecurityCardViewModel` (Feld `Card_Caption_Security_Category` → `SecurityCategory`), `BudgetPurposeCardViewModel` (`Card_Caption_BudgetPurpose_BudgetCategoryId` → `BudgetCategory`), `BankAccountCardViewModel` (`Card_Caption_Account_Contact` → `Contact`), `StatementDraftEntryCardViewModel` (`Card_Caption_StatementDrafts_Contact`/`_SavingsPlan`/`_Security`), `StatementDraftCardViewModel` (`Card_Caption_StatementDrafts_AssignedAccount` → `Account`). |
|| Auslösende Ereignisse | Klick auf eine Linked-Ribbon-Aktion. Mittelbar: Lookup-Auswahl im Referenzfeld (`GenericCardPage.OnSelectLookupAsync` → `ValidateLookupField` → `_pendingFieldValues` + `CardField.ValueId`) ändert Disabled-Status und Ziel-URL beim nächsten Ribbon-Aufbau. |
|| Erwartete Wirkung | `Category` an Position 0 der Linked-Gruppe der Wertpapierkarte (Label `Ribbon_Category`, Icon `icons/sprite.svg#groups`, `UiRibbonItemSize.Small`); Navigation `card/securities/categories/{CategoryId}` via `RaiseUiActionRequested("OpenCategory", url)` ohne `?back=`. Alle korrigierten Aktionen verwenden den effektiven Feldwert (inkl. ungespeicherter Änderungen) für Disabled-Status und Ziel. BudgetPurpose-`Category` navigiert korrekt via `OpenCategory` statt fehlerhaft via `Back`. |
|| Umgang mit fehlenden Objekten | Kein effektiver Referenzwert (`null`/`Guid.Empty`): Aktion vorhanden, aber `Disabled`. Neu angelegtes, ungespeichertes Objekt (`Id == Guid.Empty` bzw. `EntryId`/`DraftId == Guid.Empty` bzw. `Purpose`/`Account`-Neuanlage): Aktion `Disabled` — einheitlich für alle Linked-Aktionen, Aktivierung erst nach dem Speichern. Zielrouten existieren bereits (`card/securities/categories/{id}`, `card/budget/categories/{id}`, `card/contacts/{id}`, `card/savings-plans/{id}`, `card/accounts/{id}`) — es wird nichts neu erzeugt. |

### Scope-Ausschlüsse

|| # | Einschränkung / Ausschluss | Begründung | Status |
||---|----------------------------|------------|--------|
|| 1 | Kein `?back=`-Rücksprungparameter und kein `RequestOpenLinkedCard` für die neue `Category`-Aktion | Verbindliche Anwenderentscheidung (Konsistenz mit dem Sparplan-Muster) | bestätigt (Anwenderentscheidung im Auftrag) |
|| 2 | Keine Neuanlage von Linked-Aktionen in Karten ohne bisherige solche Aktion (`ContactCardViewModel.Card_Caption_Contact_Category`, `BudgetPurposeCardViewModel.Card_Caption_BudgetPurpose_SourceId`) | Expliziter Scope-Ausschluss der Anforderung | bestätigt (Anforderung) |
|| 3 | `?back=`-Verhalten der bestehenden korrigierten Aktionen bleibt unverändert (`OpenBankContact`, `RequestOpenLinkedCard`, `OpenAccountDetails` hängen weiterhin `?back=` an) | Der Beschluss „ohne back" gilt für die neue Kategorie-Aktion; die übrigen Aktionen behalten ihren etablierten Rücksprung-Mechanismus — nur die Datenquelle ändert sich | bestätigt (Anforderung: nur Quelle des effektiven Werts wird ausgeglichen) |
|| 4 | Linked-Aktionen ohne editierbares Referenzfeld bleiben unverändert (`PostingsCardViewModel.Open*`, `BankAccountCardViewModel.OpenPostings`/`OpenAttachments`, `StatementDraftEntryCardViewModel.OpenAssignedStatement`) | Kein nutzereditierbares Feld → keine Effektivwert-Abweichung; außerhalb des verbindlichen Scope | bestätigt (Anforderung/Bestandsaufnahme) |
|| 5 | `CardPage.razor` wird nicht geändert (`OpenCategory` generisch vorhanden; `OpenAccountDetails`-Fallback auf `Draft.DetectedAccountId` bleibt bestehen) | Expliziter Scope-Ausschluss der Anforderung | bestätigt (Anforderung) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Auflösung des effektiven Referenzwerts | Neuer `protected`-Helfer `GetEffectiveFieldGuidValue(string labelKey, Guid? fallback = null)` in `BaseCardViewModel<T>` | Fünf ViewModels benötigen identische Semantik (Pending-Wert `LookupItem.Key`/`Guid`/Guid-parsebarer String → `CardField.ValueId` ≠ `null`/`Empty` → persistierter Fallback); alle erben `BaseCardViewModel<(string,string)>`. Die Logik existiert bereits als bewährte lokale Funktion `GetFieldGuidValue` in `SecurityCardViewModel.BuildRequestFromModel` und wird 1:1 auf die Basisklasse gehoben — keine Semantik-Änderung beim Speichern. Alternativen (private Kopie je VM → 5-fache Duplikation; `ValidateLookupField`-Überschreibung mit Model-Sync je VM → invasiv, VM-spezifisch) entfallen. |
| `BudgetPurposeCardViewModel.Category` | Umstellung auf `RaiseUiActionRequested("OpenCategory", $"card/budget/categories/{id}")` | Behebt den Fund aus der Bestandsaufnahme (`"Back"` mit demselben Payload erzeugt in `CardPage` die fehlerhafte Route `list/budget/card/budget/categories/{id}`) und folgt dem Sparplan-Muster ohne `?back=`. Label `Ribbon_BudgetCategory` und Icon `#tag` bleiben unverändert. |
| `StatementDraftCardViewModel.OpenAccountDetails` | Effektive Konto-Id als String-Payload (`RaiseUiActionRequested("OpenAccountDetails", id.ToString())`) | `CardPage.razor` `case "OpenAccountDetails"` (Z. 244–256) wertet ein Guid-Payload bereits aus und baut `card/accounts/{id}?back=…`; der dortige VM-Fallback auf `Draft.DetectedAccountId` bleibt unangetastet und greift nur noch als Restpfad. Kein Eingriff in `CardPage.razor` nötig. |

## Programmabläufe

### Effektive Referenzwert-Auflösung (gemeinsamer Mechanismus)

1. `GetEffectiveFieldGuidValue(labelKey, fallback)` prüft zuerst `_pendingFieldValues[labelKey]`: `LookupItem`-artige Werte (Property `Key`), `Guid`-Werte und Guid-parsebare Strings liefern den effektiven Wert.
2. Kein verwertbarer Pending-Wert → `CardRecord.Fields[labelKey].ValueId` (ungleich `null`/`Guid.Empty`); `ValueId` ist aktuell, weil `OnSelectLookupAsync` es direkt setzt und `BuildCardRecord*` die Pending-Werte über `ApplyPendingValues` einmergt.
3. Sonst der VM-spezifische persistierte Fallback (`Security?.CategoryId`, `Purpose?.BudgetCategoryId`, `Account?.BankContactId`, `Entry?.ContactId`/`SavingsPlanId`/`SecurityId`, `Draft?.DetectedAccountId`).

Beteiligte Klassen/Komponenten: `BaseCardViewModel<T>` (`_pendingFieldValues`, `CardRecord`), `CardField.ValueId`, `LookupItem`.

### Kategorie-Aufruf aus der Wertpapierkarte

1. `Ribbon.razor` ruft bei jedem Render `GetRibbonRegisters` auf → `SecurityCardViewModel.GetRibbonRegisterDefinition` berechnet `effectiveCategoryId` über `GetEffectiveFieldGuidValue("Card_Caption_Security_Category", Security?.CategoryId)`.
2. Die `UiRibbonAction("Category", …)` steht an Position 0 der `UiRibbonTab`-Liste `Ribbon_Group_Linked` (Sort 55, vor `Postings`, `Attachments`, `Prices`): `Disabled = Id == Guid.Empty || effectiveCategoryId == null`.
3. Nutzer wählt im Feld `Card_Caption_Security_Category` eine andere Kategorie → `GenericCardPage.OnSelectLookupAsync` setzt `f.ValueId`/`f.Text`, `ValidateLookupField` schreibt `_pendingFieldValues`, `ReloadAsync` baut `CardRecord` neu → das nächste Ribbon-Rendern spiegelt den ungespeicherten Wert in Disabled/Ziel-URL.
4. Klick → `RaiseUiActionRequested("OpenCategory", $"card/securities/categories/{effectiveCategoryId}")` → `CardPage.razor` `case "OpenCategory"` → `NavigationManager.NavigateTo(payload)` → `SecurityCategoryCardViewModel`-Karte.

Beteiligte Klassen/Komponenten: `SecurityCardViewModel`, `UiRibbonAction`, `Ribbon.razor`, `GenericCardPage.OnSelectLookupAsync`, `CardPage.razor`, `CardViewModelResolver`.

### Korrigierte Linked-Aufrufe (Ausgleich effektiver Wert)

1. `BudgetPurposeCardViewModel`: `effectiveCategoryId = GetEffectiveFieldGuidValue("Card_Caption_BudgetPurpose_BudgetCategoryId", Purpose?.BudgetCategoryId)`; `Disabled = Id == Guid.Empty || effectiveCategoryId == null || == Guid.Empty`; Callback `RaiseUiActionRequested("OpenCategory", $"card/budget/categories/{effectiveCategoryId}")`.
2. `BankAccountCardViewModel`: `effectiveContactId = GetEffectiveFieldGuidValue("Card_Caption_Account_Contact", Account?.BankContactId)`; `Disabled = Id == Guid.Empty || effectiveContactId == null || == Guid.Empty`; Callback unverändert `RaiseUiActionRequested("OpenBankContact", $"contacts,{effectiveContactId}")` (CardPage baut `card/contacts/{id}?back=…`).
3. `StatementDraftEntryCardViewModel`: je Aktion `GetEffectiveFieldGuidValue("Card_Caption_StatementDrafts_Contact"|"_SavingsPlan"|"_Security", Entry?.X)`; `Disabled = EntryId == Guid.Empty || effektiveId == null` (deckt `Entry == null` mit ab, da dann der Fallback `null` liefert); Callback unverändert `RequestOpenLinkedCard(route, effektiveId)` (mit `?back=`).
4. `StatementDraftCardViewModel`: `effectiveAccountId = GetEffectiveFieldGuidValue("Card_Caption_StatementDrafts_AssignedAccount", Draft?.DetectedAccountId)`; `Disabled = DraftId == Guid.Empty || effectiveAccountId == null`; Callback `RaiseUiActionRequested("OpenAccountDetails", effectiveAccountId.Value.ToString())`.

Beteiligte Klassen/Komponenten: die vier ViewModels, `BaseViewModel.RequestOpenLinkedCard`, `CardPage.razor` (`OpenCategory`, `OpenBankContact`, `OpenAccountDetails`).

## Neue Klassen

Keine neuen Produktivklassen. Neue Testklassen sind unter „Tests" aufgeführt.

## Änderungen an bestehenden Klassen

### `BaseCardViewModel<T>` (`FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`)

- **Neue Methoden:** `GetEffectiveFieldGuidValue(string labelKey, Guid? fallback = null)` (`protected`) — löst den effektiven Guid-Wert eines Kartenfelds auf: `_pendingFieldValues` (`Key`-Property/`Guid`/Guid-parsebarer String) → `CardRecord.Fields[labelKey].ValueId` (≠ `null`/`Guid.Empty`) → `fallback`. Übernimmt exakt die Semantik der bisherigen lokalen Funktion `GetFieldGuidValue` in `SecurityCardViewModel.BuildRequestFromModel` (Z. 285–306).

### `SecurityCardViewModel` (`FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs`)

- **Geänderte Methoden:**
  - `GetRibbonRegisterDefinition(IStringLocalizer)` — neue `UiRibbonAction("Category", localizer["Ribbon_Category"].Value, "<svg><use href='icons/sprite.svg#groups'/></svg>", UiRibbonItemSize.Small, disabled, null, callback)` an Position 0 der Liste des Tabs `Ribbon_Group_Linked` (vor `Postings`); `Disabled = Id == Guid.Empty || effectiveCategoryId == null`; Callback `RaiseUiActionRequested("OpenCategory", $"card/securities/categories/{effectiveCategoryId}")`.
  - `BuildRequestFromModel()` — die lokale Funktion `GetFieldGuidValue` delegiert an `GetEffectiveFieldGuidValue` (kein Verhaltensunterschied beim Speichern).

### `BudgetPurposeCardViewModel` (`FinanceManager.Web/ViewModels/Budget/BudgetPurposeCardViewModel.cs`)

- **Geänderte Methoden:** `GetRibbonRegisterDefinition(IStringLocalizer)` — Aktion `Category` (Z. 466–483): Disabled- und Callback-Quelle von `Purpose?.BudgetCategoryId` auf `GetEffectiveFieldGuidValue("Card_Caption_BudgetPurpose_BudgetCategoryId", Purpose?.BudgetCategoryId)` umstellen; `Disabled` zusätzlich bei `Id == Guid.Empty`; Callback-Event von `"Back"` auf `"OpenCategory"` korrigieren (Bugfix).

### `BankAccountCardViewModel` (`FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`)

- **Geänderte Methoden:** `GetRibbonRegisterDefinition(IStringLocalizer)` — Aktion `OpenBankContact` (Z. 304–311): Quelle `Account.BankContactId` → `GetEffectiveFieldGuidValue("Card_Caption_Account_Contact", Account?.BankContactId)`; `Disabled = Id == Guid.Empty || effectiveContactId == null || == Guid.Empty`; Payload-Format `contacts,{id}` unverändert.

### `StatementDraftEntryCardViewModel` (`FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs`)

- **Geänderte Methoden:** `GetRibbonRegisterDefinition(IStringLocalizer)` — Aktionen `OpenContact`, `OpenSavingsPlan`, `OpenSecurity` (Z. 1015–1026): Quellen `Entry?.ContactId`/`SavingsPlanId`/`SecurityId` → `GetEffectiveFieldGuidValue` mit den Label-Keys `Card_Caption_StatementDrafts_Contact`/`_SavingsPlan`/`_Security` und Fallback `Entry?.X`; `Disabled = EntryId == Guid.Empty || effektiveId == null`; `RequestOpenLinkedCard(route, effektiveId)` unverändert.

### `StatementDraftCardViewModel` (`FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs`)

- **Geänderte Methoden:** `GetRibbonRegisterDefinition(IStringLocalizer)` — Aktion `OpenAccountDetails` (Z. 419): Quelle `Draft.DetectedAccountId` → `GetEffectiveFieldGuidValue("Card_Caption_StatementDrafts_AssignedAccount", Draft?.DetectedAccountId)`; `Disabled = DraftId == Guid.Empty || effectiveAccountId == null`; Callback sendet die effektive Id als String-Payload statt payloadlos.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine — es werden keine neuen oder geänderten Eingaben verarbeitet; die Auflösung des effektiven Werts nutzt bereits validierte Feldinhalte (`LookupItem`, `Guid`).

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **`RibbonConfigTests.SecurityCard_LinkedWithoutPerformance_AndReportsLarge`:** schlägt fehl (assertiert Linked-Items exakt `{Postings, Attachments, Prices}`) — Anpassung auf `{Category, Postings, Attachments, Prices}` ist eingeplant.
- **DOM-Reihenfolge der Linked-Gruppe der Wertpapierkarte:** `#Category` erscheint vor `#Postings`; kein vorhandener Unit-/E2E-Test assertiert die Item-Reihenfolge in dieser Gruppe (`RibbonGroupOrderPlaywrightTests` prüft nur Gruppen-Reihenfolge).
- **Save-Verhalten `SecurityCardViewModel`:** `BuildRequestFromModel` bleibt über die delegierende lokale Funktion semantisch identisch — zu verifizieren über bestehende Save-Tests.
- **`CardPage.razor`-Fallback `OpenAccountDetails` → `Draft.DetectedAccountId`:** bleibt bestehen, wird bei gesetztem Payload nicht mehr erreicht; bewusst kein Umbau (Scope-Ausschluss).
- **Lookup-Löschen per Freitext (leerer Text):** Pending-Wert `""` ist nicht Guid-parsebar → Helfer fällt auf `CardField.ValueId` zurück — identisch zur bestehenden Save-Semantik (`BuildRequestFromModel`), kein neues Verhalten.
- **`OnSelectLookupAsync` → `ReloadAsync`:** baut `CardRecord` nach Lookup-Auswahl neu auf; Ribbon und Feldwerte bleiben synchron — keine zusätzliche Invalidierung nötig.

## Umsetzungsreihenfolge

1. **`BaseCardViewModel<T>`: `GetEffectiveFieldGuidValue` hinzufügen**
   - Voraussetzungen: im Repo vorhanden (`_pendingFieldValues`, `CardRecord`, `CardField.ValueId`, `LookupItem`).
   - Beschreibung: `protected`-Helfer mit der Semantik von `GetFieldGuidValue` (Z. 285–306 `SecurityCardViewModel`) anlegen; XML-Doku ergänzen.

2. **`SecurityCardViewModel`: `Category`-Aktion + Delegation**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: `Category`-Aktion an Position 0 der Linked-Liste einfügen; lokale `GetFieldGuidValue` an den Basis-Helfer delegieren.

3. **`BudgetPurposeCardViewModel`: `Category` korrigieren**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: effektive Quelle, `Id == Guid.Empty`-Disabled, `OpenCategory`-Event.

4. **`BankAccountCardViewModel`: `OpenBankContact` auf effektiven Wert**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: effektive Quelle, `Id == Guid.Empty`-Disabled.

5. **`StatementDraftEntryCardViewModel`: `OpenContact`/`OpenSavingsPlan`/`OpenSecurity` auf effektiven Wert**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: effektive Quelle je Aktion, `EntryId == Guid.Empty`-Disabled.

6. **`StatementDraftCardViewModel`: `OpenAccountDetails` mit effektivem Payload**
   - Voraussetzungen: Schritt 1.
   - Beschreibung: effektive Quelle, `DraftId == Guid.Empty`-Disabled, String-Payload.

7. **Unit-Tests schreiben/anpassen**
   - Voraussetzungen: Schritte 1–6.
   - Beschreibung: neue Tests in `SecurityCardViewModelTests`, `BudgetPurposeCardViewModelTests` (neu), `StatementDraftEntryCardViewModelTests` (neu), Ergänzungen in `AccountDetailViewModelTests` und `StatementDraftCardViewModelTests`; Anpassung `RibbonConfigTests.SecurityCard_LinkedWithoutPerformance_AndReportsLarge`.

8. **E2E-Tests schreiben**
   - Voraussetzungen: Schritte 1–6.
   - Beschreibung: neue Datei `FinanceManager.Tests.E2E/Tests/Navigation/SecurityCardLinkedActionsPlaywrightTests.cs` (oder `Tests/Securities/`) mit den Szenarien aus dem E2E-Abschnitt; Szenarien für die korrigierten ViewModels.

9. **Build + alle Test-Suites + Abnahme-Screenshots**
   - Voraussetzungen: Schritte 1–8.
   - Beschreibung: `dotnet build`, `dotnet test FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E` (Referenz-Baselines: 2558/180/190+3 präexistierende `UpdateSetupPlaywrightTests`-Timeouts); E2E-Screenshots der `PlaywrightBrowserSession`-Artefakte sichten (Abnahme der UI-Änderung).

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `Category_ExistsAtFirstPositionInLinkedGroup` | `SecurityCardViewModelTests` (`FinanceManager.Tests/Web/ViewModels/Securities/`) | `Category` ist erstes Item des Tabs `Ribbon_Group_Linked`, `Small`, Label `Ribbon_Category` |
| `Category_Disabled_WhenNoCategoryAssigned` | `SecurityCardViewModelTests` | geladenes Wertpapier ohne Kategorie → `Disabled` |
| `Category_Disabled_WhenNewUnsavedSecurity` | `SecurityCardViewModelTests` | `Id == Guid.Empty` → `Disabled`, auch nach `ValidateLookupField`-Vorauswahl einer Kategorie |
| `Category_RaisesOpenCategory_WithPersistedId` | `SecurityCardViewModelTests` | Callback feuert `UiActionRequested` mit Action `"OpenCategory"` und Payload `card/securities/categories/{id}` |
| `Category_RaisesOpenCategory_WithUnsavedPendingId` | `SecurityCardViewModelTests` | nach `vm.ValidateLookupField(categoryField, new LookupItem(newCatId, …))` navigiert die Aktion auf `card/securities/categories/{newCatId}` |
| `CreateVm`-Erweiterung um geladenes Wertpapier mit Kategorie | `SecurityCardViewModelTests` | `apiMock`-Setup `Securities_GetAsync` mit `CategoryId`, `SecurityCategories_ListAsync` (Muster vorhandener Tests) |
| `Category_RaisesOpenCategory_ForBudgetPurpose` | `BudgetPurposeCardViewModelTests` (neu, `FinanceManager.Tests/ViewModels/` oder `Web/ViewModels/Budget/`) | Regression: Action `"OpenCategory"` (nicht `"Back"`), Payload `card/budget/categories/{id}`; Disabled bei `Id == Guid.Empty` und ohne Kategorie; effektiver Pending-Wert gewinnt |
| `OpenBankContact_UsesEffectiveContactId` | `AccountDetailViewModelTests` (bestehend, Helfer `FindRibbonAction` vorhanden) | nach `ValidateLookupField` auf `Card_Caption_Account_Contact` enthält das `"OpenBankContact"`-Payload `contacts,{neueKontaktId}`; Disabled bei `Id == Guid.Empty` |
| `OpenContact/OpenSavingsPlan/OpenSecurity_UseEffectiveIds` | `StatementDraftEntryCardViewModelTests` (neu; Create-Helper analog `CreateLoadedEntryCardAsync` aus `StatementDraftCardViewModelTests`) | Pending-Lookup auf dem jeweiligen Feld → `RequestOpenLinkedCard`-Payload enthält die neue Id (`card/{route}/{neueId}` ohne `back`, da in Tests kein `NavigationManager` registriert); Disabled ohne effektiven Wert |
| `OpenAccountDetails_SendsEffectiveAccountId` | `StatementDraftCardViewModelTests` (bestehend) | nach `ValidateLookupField` auf `Card_Caption_StatementDrafts_AssignedAccount` feuert `OpenAccountDetails` mit der neuen Konto-Id als String-Payload; Disabled ohne effektiven Wert |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `RibbonConfigTests.SecurityCard_LinkedWithoutPerformance_AndReportsLarge` (`FinanceManager.Tests/ViewModels/RibbonConfigTests.cs`, Z. 269–289) | assertiert Linked-Items exakt `{Postings, Attachments, Prices}` → Erwartung auf `{Category, Postings, Attachments, Prices}` erweitern |

Keine weiteren bestehenden Tests betroffen (kein Test assertiert bisher das payloadlose `OpenAccountDetails` des `StatementDraftCardViewModel`, das `"Back"`-Event des `BudgetPurposeCardViewModel` oder die `BankContactId`-Quelle).

### E2E-Tests (primärer Funktionsnachweis)

Geometrische Assertions (BoundingBox-Prüfung) sind nicht erforderlich — es werden keine Dialoge/Overlays/Panels geändert, sondern Ribbon-Buttons und Navigationen.

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Wertpapierkarte mit Kategorie: `#Category` klicken → `/card/securities/categories/{catId}`, ohne `back`-Parameter | `SecurityCardLinkedActionsPlaywrightTests` (neu, `Tests/Navigation/` oder `Tests/Securities/`) | Happy Path: Aktion sichtbar, aktiviert, navigiert korrekt | Nachweis des vollständigen Klick-zu-Route-Flusses inkl. `CardPage`-`OpenCategory`-Handling; DOM-Id `#Category` |
| Pflicht | Ungespeicherte Kategorie-Änderung: Lookup-Feld auf zweite Kategorie umstellen, ohne zu speichern → `#Category` navigiert zur neuen Kategorie | `SecurityCardLinkedActionsPlaywrightTests` | Effektiver Wert inkl. Pending | Kernanforderung „effektiver Wert" — nur per UI-Interaktion (`input.card-input` + `.lookup-item`, Muster `CollectionAccountPlaywrightTests` Z. 64–69) prüfbar |
| Pflicht | Neu angelegtes Wertpapier (`/card/securities/new`): `#Category` disabled — auch nach Kategorie-Vorauswahl im Formular; Wertpapier ohne Kategorie: `#Category` disabled | `SecurityCardLinkedActionsPlaywrightTests` | `Id == Guid.Empty` → Disabled; kein effektiver Wert → Disabled | Disabled-Verhalten ist nur im gerenderten Ribbon verifizierbar |
| Pflicht | BudgetPurpose-Karte mit Budgetkategorie: `#Category` klicken → `/card/budget/categories/{catId}` (Regression: vorher fehlerhafte Route `list/budget/card/budget/categories/…`) | `BudgetPurposeCardLinkedActionsPlaywrightTests` (neu, `Tests/Navigation/` oder `Tests/Budget/`) | Bugfix `"Back"` → `"OpenCategory"` + effektive Quelle | Der defekte Navigationspfad ist nur über den echten `CardPage`-Handler nachweisbar; Seed via `POST /api/budget/categories` + `POST /api/budget/purposes` (`BudgetPurposeCreateRequest`) |
| Pflicht | Kontokarte mit Bankkontakt: Kontakt-Lookup ungespeichert auf zweiten Kontakt ändern → `#OpenBankContact` navigiert zu `/card/contacts/{kontakt2Id}` mit `back=` | Erweiterung z. B. in `AccountsBackNavigationPlaywrightTests` oder neuer Test | Effektiver Wert für `OpenBankContact` | Ungespeicherte Lookup-Änderung ist nur UI-seitig auslösbar |
| Pflicht | Kontoauszugskarte mit zugewiesenem Konto: `Card_Caption_StatementDrafts_AssignedAccount`-Lookup ungespeichert auf zweites Konto ändern → `#OpenAccountDetails` navigiert zu `/card/accounts/{konto2Id}` mit `back=` | neuer E2E-Test (z. B. `Tests/StatementDrafts/`); Draft via `POST /api/statement-drafts/preliminary` mit `CreatePreliminaryStatementDraftRequest(accountId)` | Effektiver Wert für `OpenAccountDetails` | verbindlich einbezogenes VM („Konten") |
| Empfohlen | StatementDraft-Entry-Karte: Kontakt-Lookup ungespeichert ändern → `#OpenContact` navigiert zu `/card/contacts/{kontakt2Id}` mit `back=` | neuer E2E-Test (`Tests/StatementDrafts/`); Entry mit `ContactId` via `POST /api/statement-drafts/{draftId}/entries/batch-update` befüllen | Effektiver Wert für `OpenContact` (stellvertretend für die drei Aktionen, Mechanismus identisch) | Ungespeicherte Lookup-Änderung; `OpenSavingsPlan`/`OpenSecurity` sind wegen komplexer Sichtbarkeitsbedingungen (`_contactIsSelf`, `_accountAllowsSavings`, `contactIsBankContact`) primär per Unit-Test abgesichert |

Welche bestehenden E2E-Tests müssen angepasst werden? — Keine. Die relevanten Baseline-Tests (`PostingsCardLinkedActionsPlaywrightTests`, `RibbonGroupOrderPlaywrightTests`) betreffen unveränderte Karten bzw. nur die Gruppen-Reihenfolge.

## Akzeptanzszenarien

|| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|||---|----------|----------|------------------|----------|-------------------|----------|
|| 1 | Happy Path: Kategorie-Aufruf aus Wertpapierkarte | Nutzerklick `#Category` | gespeichertes Wertpapier mit zugeordneter Kategorie | `/card/securities/{id}` öffnen → Ribbon zeigt `Category` an Position 0 der Linked-Gruppe, aktiviert → Klick | Browser zeigt `/card/securities/categories/{catId}` (Wertpapierkategorie-Karte), ohne `back`-Parameter | E2E `SecurityCard_Category_NavigatesToCategoryCard`; Unit `Category_RaisesOpenCategory_WithPersistedId` |
|| 2 | Ungespeicherte Kategorie-Änderung | Nutzer wählt andere Kategorie im Kartenfeld, ohne zu speichern | gespeichertes Wertpapier mit Kategorie A; Kategorie B existiert | `/card/securities/{id}` → Kategorie-Feld auf B ändern (Lookup-Auswahl, kein Speichern) → `#Category` klicken | Browser zeigt `/card/securities/categories/{katB}` — der ungespeicherte Wert ist das Ziel | E2E `SecurityCard_Category_UsesUnsavedSelection`; Unit `Category_RaisesOpenCategory_WithUnsavedPendingId` |
|| 3 | Neu angelegtes Wertpapier | `/card/securities/new` öffnen | kein persistiertes Wertpapier (`Id == Guid.Empty`) | Karte öffnen → `#Category` ist disabled; Kategorie im Formular vorwählen → `#Category` bleibt disabled | Aktion nicht klickbar; keine Navigation — Aktivierung erst nach dem Speichern | E2E `SecurityCard_Category_DisabledOnNewAndWithoutCategory`; Unit `Category_Disabled_WhenNewUnsavedSecurity` |
|| 4 | Wertpapier ohne Kategorie | `/card/securities/{id}` ohne `CategoryId` | gespeichertes Wertpapier, Kategoriefeld leer | Karte öffnen → `#Category` disabled | Aktion nicht klickbar | Unit `Category_Disabled_WhenNoCategoryAssigned`; E2E (Szenario 3, zweiter Fall) |
|| 5 | BudgetPurpose-Kategorie-Aufruf (Bugfix) | Nutzerklick `#Category` | gespeicherter `BudgetPurpose` mit `BudgetCategoryId` | `/card/budget/purposes/{id}` → `#Category` klicken | Browser zeigt `/card/budget/categories/{catId}` (vorher: kaputte Route `list/budget/card/budget/categories/{id}`) | E2E `BudgetPurposeCard_Category_NavigatesToBudgetCategory`; Unit `Category_RaisesOpenCategory_ForBudgetPurpose` |
|| 6 | Ungespeicherter Bankkontakt auf Kontokarte | Lookup-Änderung ohne Speichern | gespeichertes Konto mit Bankkontakt A; Kontakt B existiert | `/card/accounts/{id}` → Kontaktfeld auf B ändern → `#OpenBankContact` klicken | Browser zeigt `/card/contacts/{kontaktB}?back=…` | E2E `BankAccountCard_OpenBankContact_UsesUnsavedContact`; Unit `OpenBankContact_UsesEffectiveContactId` |
|| 7 | Ungespeichertes Konto auf Kontoauszugskarte | Lookup-Änderung `AssignedAccount` ohne Speichern | Statement-Draft mit `DetectedAccountId` = Konto A; Konto B existiert | `/card/statement-drafts/{draftId}` → Konto-Feld auf B ändern → `#OpenAccountDetails` klicken | Browser zeigt `/card/accounts/{kontoB}?back=…` | E2E `StatementDraftCard_OpenAccountDetails_UsesUnsavedAccount`; Unit `OpenAccountDetails_SendsEffectiveAccountId` |
|| 8 | Ungespeicherter Kontakt auf Entry-Karte | Lookup-Änderung ohne Speichern | Draft-Entry mit `ContactId` = Kontakt A; Kontakt B existiert | `/card/statement-drafts/entries/{entryId}?draftId={draftId}` → Kontaktfeld auf B ändern → `#OpenContact` klicken | Browser zeigt `/card/contacts/{kontaktB}?back=…` | E2E `StatementDraftEntryCard_OpenContact_UsesUnsavedContact`; Unit `OpenContact_UseEffectiveIds` |

Kein Szenario enthält Warte-/Asynchronzustände oder externe Abhängigkeiten; alle Navigationen sind synchrone Nutzerklicks mit sofortigem URL-Wechsel.

## Offene Punkte

Keine — alle vorab gestellten Fragen wurden vom Anwender verbindlich beantwortet (effektiver Wert für neue und bestehende Linked-Aktionen inkl. `OpenAccountDetails`, `Id == Guid.Empty` → deaktiviert, kein `?back=` für die neue Aktion, Position an erster Stelle). Die in der Anforderung zur Präzisierung freigestellte technische Quelle des effektiven Werts wurde in diesem Plan festgelegt (gemeinsamer Helfer `GetEffectiveFieldGuidValue` in `BaseCardViewModel<T>`).
