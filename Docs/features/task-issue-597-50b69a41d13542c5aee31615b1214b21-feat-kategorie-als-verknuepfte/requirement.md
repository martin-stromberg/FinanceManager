# Anforderung: „Kategorie" als verknüpfte Information in der Wertpapier-Detailansicht (Issue #597)

## Fachliche Zusammenfassung

Die Ribbon-Gruppe `Ribbon_Group_Linked` („Verknüpfte Informationen") des `SecurityCardViewModel` erhält eine neue kleine Aktion `Category`, die zur Karte der dem Wertpapier zugeordneten Wertpapierkategorie navigiert (`card/securities/categories/{CategoryId}`). Vorbild ist die gleichnamige Aktion im `SavingsPlanCardViewModel`; die Navigation erfolgt über das bereits generisch in `CardPage.razor` behandelte UI-Action-Event `OpenCategory`. Als Ziel-Kategorie gilt der effektive, d. h. im Kartenfeld `Card_Caption_Security_Category` aktuell ausgewählte Wert inklusive noch nicht gespeicherter Änderungen. Zusätzlich ist per Anwender-Vorgabe eine Bestandsaufnahme aller vergleichbaren Linked-Card-Aktionen (Kategorie-/Gruppenaufrufe) in den übrigen Karten-ViewModels durchzuführen und sicherzustellen, dass diese ebenfalls den effektiven Feldwert statt des persistierten DTO-Werts verwenden; festgestellte Abweichungen werden im Rahmen dieser Aufgabe ausgeglichen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Die Wertpapierkarte (`SecurityCardViewModel`, `[CardRoute("securities")]`) mit ihrem `CardRecord`; die Zuordnung Wertpapier → `SecurityCategory` über das Kartenfeld `Card_Caption_Security_Category` (`ValueId`). Erweitert um die Bestandsaufnahme aller Karten-ViewModels mit Linked-Aktionen, die auf einen per Kartenfeld änderbaren Referenzdatensatz (Kategorie, Bankkontakt, verknüpfte Entität) zeigen.
- **Auslösende Ereignisse:** Nutzeraktion — Klick auf die Ribbon-Aktion „Kategorie" in der Gruppe `Ribbon_Group_Linked` der Wertpapierkarte. Ergänzend: Klick auf die entsprechenden Linked-Aktionen in den anderen betroffenen Karten (Bestandsaufnahme/Ausgleich).
- **Erwartete Wirkung:**
  - Die Wertpapierkarte zeigt an erster Position der Gruppe `Ribbon_Group_Linked` die Aktion `Category` (Label `Ribbon_Category`, Icon `icons/sprite.svg#groups`, `UiRibbonItemSize.Small`).
  - Bei gesetztem effektivem Kategoriewert navigiert die Aktion zu `card/securities/categories/{CategoryId}` — ohne `?back=`-Parameter, via `RaiseUiActionRequested("OpenCategory", url)` (generisch behandelt in `CardPage.razor`, `case "OpenCategory"` → `NavigationManager.NavigateTo(payload)`).
  - Ohne effektiven Kategoriewert sowie bei neu angelegtem, ungespeichertem Wertpapier (`Id == Guid.Empty`) ist die Aktion deaktiviert — einheitlich mit den übrigen Linked-Aktionen, die erst nach dem Speichern aktiv werden.
  - Die im Formular neu gewählte, noch nicht gespeicherte Kategorie wird als Navigationsziel verwendet (effektiver Wert, Empfehlung des Anwenders angenommen).
  - Alle anderen vergleichbaren Linked-Card-Aktionen mit editierbarem Referenzfeld verwenden denselben effektiven Wert (inkl. ungespeicherter Formularänderungen) — Abweichungen werden ausgeglichen.
- **Umgang mit fehlenden Objekten:**
  - Keine Kategorie zugeordnet (effektiver Wert `null`): Aktion vorhanden, aber `Disabled`.
  - Neu angelegtes, ungespeichertes Wertpapier (`Id == Guid.Empty`): Aktion `Disabled` — einheitliches Vorgehen mit den übrigen Linked-Aktionen; Aktivierung erst nach dem Speichern.
  - Zielroute `card/securities/categories/{id}` existiert bereits (`SecurityCategoryCardViewModel`, `[CardRoute("securities", "categories")]`); Label `Ribbon_Category` (de/en) und Icon `#groups` im Sprite sind vorhanden — es wird nichts neu erzeugt.
- **Scope-Ausschlüsse:**
  - Kein `?back=`-Rücksprungparameter und kein `RequestOpenLinkedCard` — Konsistenz mit dem Sparplan-Muster (verbindliche Anwenderentscheidung).
  - Keine Änderung an `CardPage.razor` erforderlich (`OpenCategory` wird bereits generisch behandelt).
  - Keine neuen resx-Ressourcen oder Sprite-Icons.
  - Die Kategorie-Aktion wird nicht aktiv, bevor das Wertpapier gespeichert wurde — auch dann nicht, wenn bereits eine Kategorie im Formular vorgewählt ist.
  - Keine Neuanlage von Linked-Aktionen in Karten, die bisher keine solche Aktion besitzen (z. B. `ContactCardViewModel` hat ein editierbares Kategoriefeld `Card_Caption_Contact_Category`, aber keine verknüpfte Kategorie-Aktion — das ist Bestand der Bestandsaufnahme, nicht automatisch Scope).

## Betroffene Klassen und Komponenten

- `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs`
  - `GetRibbonRegisterDefinition(IStringLocalizer)`: neue `UiRibbonAction` mit `Id: "Category"` an erster Stelle der `UiRibbonAction`-Liste des Tabs `Ribbon_Group_Linked` (Sort 55), vor `Postings`, `Attachments`, `Prices`.
  - Ermittlung des effektiven Kategoriewerts: `Model.CategoryId` wird beim Laden **nicht** aus dem DTO übernommen; als Quelle dienen `_pendingFieldValues["Card_Caption_Security_Category"]` (LookupItem/Guid/parsebarer String) bzw. `CardRecord.Fields[...].ValueId` des Felds `Card_Caption_Security_Category` — analog zur Hilfslogik `GetFieldGuidValue` in `BuildRequestFromModel()` (Zeilen ~285–313). Ggf. wird `Model.CategoryId` über eine `ValidateLookupField`-Überschreibung synchron gehalten (Muster `SavingsPlanCardViewModel`, Zeilen 773–786).
- Bestandsaufnahme/Ausgleich „effektiver Wert" in vergleichbaren Linked-Card-Aktionen (Ist-Stand aus dem Code):
  - `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs` (Zeile 860): `Category`-Aktion nutzt `Model.CategoryId`, das in `ValidateLookupField` bei `Card_Caption_SavingsPlan_Category` bereits mit dem ausgewählten `LookupItem` synchronisiert wird → bereits effektiv, Referenzimplementierung.
  - `FinanceManager.Web/ViewModels/Budget/BudgetPurposeCardViewModel.cs` (Zeilen 464–484): `Category`-Aktion nutzt persistiertes `Purpose?.BudgetCategoryId`, obwohl das Feld `Card_Caption_BudgetPurpose_BudgetCategoryId` (editierbar, `ValueId`) den effektiven Wert trägt → **abweichend, auszugleichen**.
  - `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs` (Zeilen 304–311): `OpenBankContact` nutzt persistiertes `Account.BankContactId`, obwohl das Feld `Card_Caption_Account_Contact` (editierbar, `lookupType: "Contact"`, `ValueId`) den effektiven Wert trägt → **abweichend, auszugleichen**.
  - `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs` (Zeilen 1013–1027): `OpenContact`/`OpenSavingsPlan`/`OpenSecurity` nutzen persistierte `Entry?.ContactId`/`SavingsPlanId`/`SecurityId`, obwohl die Felder `Card_Caption_StatementDrafts_Contact`/`_SavingsPlan`/`_Security` editierbar sind (`ValueId`) → **abweichend, auszugleichen** (Prüfung im Detail: Zeilen 104, 125, 138).
  - `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` (Zeilen 137–144): `OpenAccount`/`OpenContact`/`OpenSavingsPlan`/`OpenSecurity` lesen aus `Posting?.X`; die Posting-Karte besitzt keine editierbaren Referenzfelder → keine Abweichung.
  - `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs` (Zeile 419): `OpenAccountDetails` nutzt `Draft.DetectedAccountId` — kein nutzereditierbares Feld → keine Abweichung.
- `FinanceManager.Tests/Web/ViewModels/Securities/SecurityCardViewModelTests.cs`
  - Neuer Unit-Test unter Nutzung der vorhandenen Helfer `GetActions`/`GetAction`: Aktion `Category` existiert, ist ohne Kategorie `Disabled`, ist bei `Id == Guid.Empty` `Disabled` und navigiert bei gesetzter (auch ungespeichert neu gewählter) Kategorie auf `card/securities/categories/{CategoryId}`.
- Nicht betroffen: `CardPage.razor` (generische `OpenCategory`-Behandlung vorhanden), Ressourcen (`Ribbon_Category` de/en vorhanden), Sprite (`#groups` vorhanden), Datenmodell/EF (kein neues persistiertes Feld → keine Backup-/Migrationsfolgen).

## Implementierungsansatz

- Erweiterung der bestehenden Methode `GetRibbonRegisterDefinition` im `SecurityCardViewModel` — keine neue Klasse, kein neues Interface.
- Neue `UiRibbonAction` in der `Ribbon_Group_Linked`-Liste an Position 0:
  - `Id`: `"Category"`, `Label`: `localizer["Ribbon_Category"].Value`, `IconSvg`: `"<svg><use href='icons/sprite.svg#groups'/></svg>"`, `Size`: `UiRibbonItemSize.Small`.
  - `Disabled`: `Id == Guid.Empty || effektiveKategorieId == null` (Einheitlichkeit mit den übrigen Linked-Aktionen, die `!(Id != Guid.Empty)` prüfen).
  - `Callback`: `RaiseUiActionRequested("OpenCategory", $"card/securities/categories/{effektiveKategorieId}")` — relatives URL-Fragment ohne führenden Slash (Regel: keine root-absoluten internen Links; `OpenCategory` navigiert das Payload direkt).
- Effektiver Kategoriewert: zuerst `_pendingFieldValues["Card_Caption_Security_Category"]` auswerten (`LookupItem.Key`, `Guid`, Guid-parsebarer String — Muster `GetFieldGuidValue`), sonst `ValueId` des Felds `Card_Caption_Security_Category` im `CardRecord` (enthält bereits über `ApplyPendingValues` gemergte Werte und `dto?.CategoryId`), Fallback `Security?.CategoryId`. Alternativ/zusätzlich kann `Model.CategoryId` über `ValidateLookupField` synchronisiert werden (Sparplan-Muster). Die konkrete Variante ist im Umsetzungsschritt zu wählen; Verhalten muss dem effektiven Wert entsprechen.
- `UiRibbonAction` in der Gruppe `Ribbon_Group_Linked` der übrigen ViewModels auf denselben effektiven-Wert-Bezug umstellen, soweit das referenzierte Feld auf der Karte editierbar ist (siehe Bestandsaufnahme oben); Aktionen ohne editierbares Referenzfeld bleiben unverändert.
- Abhängigkeiten: `UiRibbonAction`, `UiRibbonTab`, `UiRibbonItemSize`, `UiRibbonRegister` (bestehende Ribbon-Modelle); `BaseCardViewModel`-Mitglieder `CardRecord`, `_pendingFieldValues`, `ApplyPendingValues`, `RaiseUiActionRequested`; `CardPage.razor` `case "OpenCategory"`.

## Konfiguration

Keine Konfiguration erforderlich.

## Offene Fragen

Alle offenen Punkte wurden vom Anwender verbindlich beantwortet:

1. Persistierter vs. effektiver Kategoriewert → **effektiver Wert** (im Formular neu gewählt, noch nicht gespeichert); zugleich verbindliche Bestandsaufnahme/Ausgleich der Kategorie-/Gruppenaufrufe in allen anderen Bereichen (Kontakte, Konten etc.).
2. Neu angelegtes, ungespeichertes Wertpapier (`Id == Guid.Empty`) → Aktion erst nach dem Speichern aktiv (einheitlich mit den übrigen Linked-Aktionen).
3. Rücksprungziel → Navigation **ohne** `?back=`-Parameter, kein `RequestOpenLinkedCard` (Konsistenz mit Sparplan-Muster).
4. Position in der Gruppe → **an erster Stelle**, vor den vorhandenen Aktionen.

Zu präzisieren im Umsetzungsschritt (keine Rückfrage nötig): die konkrete technische Quelle des effektiven Werts je ViewModel (`_pendingFieldValues` + `CardRecord`-`ValueId` vs. Synchronisation des jeweiligen Models in `ValidateLookupField`).

## Akzeptanzkriterien

- Die Wertpapierkarte zeigt in der Ribbon-Gruppe `Ribbon_Group_Linked` an erster Stelle eine kleine Aktion `Category` mit Label `Ribbon_Category` und Icon `#groups`.
- Bei zugeordneter effektiver Kategorie navigiert die Aktion zu `card/securities/categories/{CategoryId}` — auch bei im Formular neu gewählter, noch nicht gespeicherter Kategorie; ohne Kategorie bzw. bei `Id == Guid.Empty` ist sie deaktiviert.
- Alle vergleichbaren Linked-Card-Aktionen mit editierbarem Referenzfeld (mindestens `BudgetPurposeCardViewModel`/`Category`, `BankAccountCardViewModel`/`OpenBankContact`, `StatementDraftEntryCardViewModel`/`OpenContact`/`OpenSavingsPlan`/`OpenSecurity`) verwenden ebenfalls den effektiven Feldwert.
- Labels stammen aus den vorhandenen resx-Ressourcen (de/en); keine hartcodierten UI-Texte; relative URLs ohne führenden Slash.
- Ein Unit-Test in `SecurityCardViewModelTests` belegt Vorhandensein, Disabled-Zustand (ohne Kategorie / ungespeichertes Wertpapier) und Ziel-URL der Aktion.

Ref #590
