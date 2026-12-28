← [Zurück zur Übersicht](index.md)

# Benutzeroberfläche — Business Rules

## Verbindliche Ribbon-Standardkonfiguration je Ansicht

**Beschreibung:** Mit Issue #590 (Schritt 2, Variante B) ist für jede Übersichts-, Detail-, Berichts- und Einstellungsansicht festgelegt, welche Ribbon-Gruppen (`UiRibbonTab`) in welcher Reihenfolge erscheinen und ob jede Aktion (`UiRibbonAction`) als großes oder kleines Symbol (`UiRibbonItemSize.Large`/`.Small`) dargestellt wird. Die Regeln wirken bei jedem Rendern des Menübands; Ansichten ohne Nennung sind bewusst nicht geregelt.

**Bedingungen:**
- Die Reihenfolge wird über `UiRibbonTab.Sort` aus einer festen Skala gesteuert: `Navigieren` = 0, `Verwalten` = 10, `Daten` = 15, `Profil` = 20, `Ansicht`/`Filter` = 30, `KI` = 35, `Analyse` = 40, `Felder` = 47, `Verknüpfte Informationen` = 55, `Berichte` = 70, `Export` = 80, `Sicherungen` = `int.MaxValue` (stets letzte Gruppe).
- Die primäre Aktion einer Ansicht trägt `UiRibbonItemSize.Large` und `MobileShortcut = true`; ergänzende Aktionen tragen `UiRibbonItemSize.Small`.
- „Suche zurücksetzen" bleibt sichtbar, ist aber deaktiviert (`Disabled`), solange kein Suchbegriff eingegeben ist.
- Bedingte Sichtbarkeit läuft über bedingte Gruppenerzeugung bzw. das `Hidden`-Flag — siehe Regel „Konditionaler Zurück-Button".
- Labels stammen aus den resx-Ressourcen (de + en), Icons aus `wwwroot/icons/sprite.svg`.
- Gruppen-/Register-Umbenennungen dieses Schritts: `Setup_Section_Update` „Aktualisierungen" → „Programmversion", `SetupBackup_Titel` „Datensicherungen" → „Sicherungen", `Ribbon_SetPassword` „Passwort zuweisen" → „Passwort zurücksetzen"; neue Gruppen-Keys `Ribbon_Group_View` („Ansicht") und `Ribbon_Group_Data` („Daten").

**Verhalten — Zielkonfiguration je Ansicht** (Reihenfolge = Gruppenreihenfolge; `groß`/`klein` = Symbolgröße):

| Ansicht (ViewModel) | Gruppen und Aktionen |
|---|---|
| Kontenübersicht (`BankAccountListViewModel`) | `Navigieren` (nur mit `?back=`-Kontext): Zurück — groß · `Verwalten`: Neu — groß · `Filter`: Suche zurücksetzen — groß, nur aktiv bei Suchbegriff |
| Kontodetail (`BankAccountCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein, Löschen — klein · `Buchungen`: Vorläufige Buchung erfassen — groß, Postenarten neu bewerten — klein, Kontierungsregeln — klein · `Verknüpfte Informationen`: Buchungen — klein, Bankkontakt — klein, Anhänge — klein |
| Kontaktübersicht (`ContactListViewModel`) | `Verwalten`: Neu — groß, Gruppen — groß · `Ansicht`: Neu laden — groß, Suche zurücksetzen — klein |
| Kontaktdetail (`ContactCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein, Löschen — klein, Zusammenführen — klein · `Verknüpfte Informationen`: Buchungen — klein, Anhänge — klein |
| Sparplanübersicht (`SavingsPlansListViewModel`) | `Verwalten`: Neu — groß, Kategorien — groß · `Ansicht`: Neu laden — groß, Suche zurücksetzen — klein, Nur aktive/Archiviert — klein |
| Sparplandetail (`SavingsPlanCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein, Löschen — klein, Archivieren — klein · `Analyse`: Neu berechnen — groß · `Buchungen`: Istmeldung — groß · `Verknüpfte Informationen`: Kategorie, Buchungen, Anhänge — klein |
| Sparplankategorieübersicht (`SavingsPlanCategoryListViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Neu — groß |
| Sparplankategoriedetail (`SavingsPlanCategoryCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein, Löschen — klein |
| Wertpapierübersicht (`SecuritiesListViewModel`) | `Verwalten`: Neu — groß, Kategorien — groß · `Ansicht`: Neu laden — groß, Suche zurücksetzen — klein, Nur aktive/Archiviert — klein · `Berichte`: Depot-Bericht — groß |
| Wertpapierdetail (`SecurityCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein, Löschen — klein, Archivieren — klein · `Verknüpfte Informationen`: Kategorie, Buchungen, Anhänge, Kurse — klein · `Berichte`: Detaillierte Analyse — groß |
| Wertpapierkategorieübersicht (`SecurityCategoriesListViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Neu — groß |
| Wertpapierkategoriedetail (`SecurityCategoryCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein, Löschen — klein |
| Budgetübersicht (`BudgetPurposeListViewModel`) | `Verwalten`: Neu — groß, Kategorien — groß · `Ansicht`: Neu laden — groß, Suche zurücksetzen — klein · `Analyse`: Vormonat, Aktueller Monat, Nächster Monat, Vorjahr, Nächstes Jahr, Aktuelles Jahr — klein · `Berichte`: Bericht — groß |
| Budgetzweckdetail (`BudgetPurposeCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein, Löschen — klein · `Verknüpfte Informationen`: Kategorie — klein |
| Budgetzweckregeldetail (`BudgetRuleCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein, Löschen — klein · `Felder`: Zweckmuster leeren — klein |
| Budgetbericht (`BudgetReportViewModel`) | `Navigieren` (nur mit `?back=`-Kontext): Zurück — groß · `Verwalten`: Einstellungen — groß · `Analyse`: Vormonat, Aktueller Monat, Nächster Monat, Vorjahr, Nächstes Jahr — klein · `Export`: Excel exportieren — klein |
| Benutzerübersicht (`UserListViewModel`) | `Verwalten`: Neu — groß |
| Benutzerdetail (`UserCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Löschen — klein, Passwort zurücksetzen — klein, Deaktivieren bzw. Aktivieren — klein (statusabhängig), Entsperren — klein (nur bei gesperrtem Benutzer) |
| KI-Zugänge-Übersicht (`McpAccessListViewModel`) | `Verwalten`: Neu — groß · `Ansicht`: Neu laden — groß · `Verknüpfte Informationen`: Genehmigungen, Protokoll, KI-Sicherheit — klein |
| KI-Zugang-Detail (`McpAccessCardViewModel`) | `Navigieren`: Zurück — groß · `Verwalten`: Speichern — groß, Zurücksetzen — klein (gemeinsam für Kartenfelder und Rechteentwürfe, siehe eigene Regel), Token rotieren — klein, Deaktivieren bzw. Aktivieren — klein (statusabhängig), Zugang widerrufen — klein |
| Einstellungen (`SetupCardViewModel`, `SetupProfileViewModel`, `SetupMcpViewModel`, `SetupUpdateViewModel`, `SetupBackupsViewModel`) | `Verwalten`: Speichern — groß, Zurücksetzen — klein · `Daten`: Aggregatposten neu berechnen, Cache zurücksetzen — klein · `Profil`: Zeitzone ermitteln — klein · `KI`: Genehmigungen, Protokoll, KI-Sicherheit — klein (`KI-Sicherheit` nur für Administratoren sichtbar) · `Programmversion`: Jetzt prüfen, Update installieren, Update-Lock zurücksetzen — klein · `Sicherungen`: Backup erstellen, Backup einlesen — klein |

**Umsetzung:** `GetRibbonRegisters(...)`/`GetRibbonRegisterDefinition(...)` der jeweiligen ViewModels baut die `UiRibbonTab`-Liste mit den `Sort`-Werten der Skala; `Ribbon.BuildTabsToRender()` merged registerübergreifend nach Gruppentitel und sortiert stabil nach `Sort` — dadurch kann die Setup-Ansicht ihr Ribbon aus den Registern mehrerer ViewModels zusammensetzen.

> **Offene Ergänzungen:** In der Zielkonfiguration vorgesehene, heute noch nicht implementierte Aktionen (u. a. „Neu laden"/„Suche zurücksetzen" auf den Übersichten Sparplankategorie, Benutzer und KI-Zugänge, „Regeln → Neu" im Budgetzweck) werden nicht gestubbt; sie sind als GitHub-Issues #594–#609 erfasst und ergänzen das Menü, sobald sie implementiert sind. Die Aktion „Kategorie" im Wertpapierdetail ist seit Issue #597 umgesetzt.

## Deaktivierte Ribbon-Aktionen erklären ihren Grund sichtbar

**Beschreibung:** Ein deaktivierter Ribbon-Eintrag mit erklärendem Tooltip soll den Grund nicht nur bei Mouse-Over verstecken, sondern in Desktop- und mobiler Darstellung direkt am Eintrag zeigen.

**Bedingungen:**
- Der Eintrag ist deaktiviert und besitzt einen nicht leeren Tooltip.
- Der Tooltip bleibt zugleich der zusammenfassende Titel des Elements.

**Verhalten:**
- Die Begründung steht als kleinerer zweiter Text unter der Aktionsbeschriftung und ist über `aria-describedby` mit der Schaltfläche verknüpft.
- Die Deaktivierungs-Abschwächung wirkt auf Symbol und Aktionsbeschriftung, nicht auf die Begründung; der Grund bleibt lesbar.
- Bei der platzbedingten Ribbon-Verdichtung kann die sichtbare Begründung zusammen mit den kompakten Beschriftungen ausgeblendet werden; der Tooltip bleibt erhalten.
- Laufende Aktionen können ein rotierendes Ladesymbol verwenden; bei reduzierter Bewegung entfällt die Drehanimation.

**Umsetzung:** `Ribbon.razor` (`fm-ribbon-disabled-reason`) und `wwwroot/css/ribbon.css`; fachliche Gründe werden weiterhin von den jeweiligen ViewModels als Tooltip geliefert.

## Listenladefehler sind explizit und wiederholbar

**Beschreibung:** Generische Listen dürfen einen fehlgeschlagenen ersten oder weiteren Ladevorgang nicht als leere Liste beziehungsweise als Listenende darstellen.

**Bedingungen:**
- Die Liste lädt die erste Seite oder einen Folgeabschnitt über `BaseListViewModel`.
- Es kann gleichzeitig ein neuer Ladevorgang durch Suche, Filterwechsel oder vollständiges Neuladen starten.

**Verhalten:**
- Fehlschläge der ersten Seite setzen den Ladefehlerzustand und zeigen im Listenfuß „Die Liste konnte nicht geladen werden." mit „Erneut laden".
- Fehlschläge beim Nachladen lassen bereits geladene Einträge unverändert und zeigen denselben wiederholbaren Fehler am Listenfuß; der Folgeabschnitt gilt nicht als nicht vorhanden und die Liste nicht als beendet.
- Jeder neue vollständige Ladevorgang erhält eine neue Ladegeneration. Ergebnisse und Fehler eines überholten Vorgangs werden nicht mehr auf die sichtbare Liste angewendet; paralleles Nachladen ist gesperrt.
- „Erneut laden" startet je nach fehlgeschlagenem Schritt die erste Seite beziehungsweise den noch fehlenden Folgeabschnitt erneut. Nach einem erfolgreichen Ladevorgang verschwindet der Fehlerzustand.

**Umsetzung:** `BaseListViewModel` (`HasLoadError`, `HasLoadMoreError`, Ladegenerationen), `GenericListPage` und `fmInfinite.disconnect`/`observe` in `wwwroot/js/scroll.js`.

## „Zurücksetzen" auf Karten-Detailansichten verwirft ungespeicherte Änderungen

**Beschreibung:** Mit Issue #593 erhielten die Karten-Detailansichten Kontakt, Sparplan, Sparplankategorie, Wertpapier, Wertpapierkategorie, Budgetzweck, Budgetzweckregel und KI-Zugang die Ribbon-Aktion „Zurücksetzen" in der Gruppe „Verwalten" direkt hinter „Speichern" (kleines Symbol, Undo-Icon); auf der Kontokarte existierte die Aktion bereits. Sie verwirft alle noch nicht gespeicherten Feldänderungen und stellt den zuletzt geladenen bzw. zuletzt erfolgreich gespeicherten Zustand wieder her — ohne den Datensatz erneut vom Server zu laden.

**Bedingungen:**
- Die Aktion ist nur aktiviert, solange ungespeicherte Änderungen vorliegen (`HasPendingChanges`); beim KI-Zugang zusätzlich nur bei geladenem Zugang.
- „Zurücksetzen" trägt keinen `MobileShortcut` — als primäre Aktion bleibt „Speichern" der mobile Shortcut der Gruppe „Verwalten".

**Verhalten:**
- Nach dem Zurücksetzen zeigen alle Felder wieder den persistierten Stand; „Speichern" und „Zurücksetzen" sind anschließend deaktiviert, bis erneut eine Änderung vorgenommen wird.
- Auf einer Neuanlage-Karte stellt die Aktion den initialen Zustand wieder her (leer bzw. mit Vorbelegung); es wird weder ein Datensatz angelegt noch gelöscht, und es findet kein Server-Aufruf statt.
- Schlägt ein Speichern fehl, stellt „Zurücksetzen" ebenfalls den zuletzt persistierten Stand her — nicht die zuletzt eingegebenen Werte.
- **KI-Zugang mit vier Entwurfsbereichen (seit Issue #617):** Auf der KI-Zugangskarte bilden die Kartenfelder (Name, Beschreibung, Stufe, Genehmigungsmodus, Ablaufdatum, IP-Bindung), das Rechteprofil (Scope-Matrix), die Filter und die vorab erteilten Freigaben einen gemeinsamen Bearbeitungsstand: Alle vier Bereiche werden ausschließlich über das zentrale Ribbon-„Speichern" persistiert; die früheren Sektions-Schaltflächen zum Speichern/Zurücksetzen in Matrix, Filter und Freigaben entfallen. Bereiche mit offenen Entwürfen kennzeichnet ein Badge „Ungespeicherte Änderungen"; `HasPendingChanges` aggregiert alle vier Bereiche, sodass „Speichern" und „Zurücksetzen" nur aktiviert sind, solange irgendein Bereich offene Entwürfe enthält. „Zurücksetzen" verwirft alle ausstehenden Entwürfe gemeinsam — ohne Server-Aufruf — und stellt den zuletzt geladenen/persistierten Stand in allen Bereichen wieder her. Davon unberührt bleiben die sofort wirksamen Einzelaktionen Token rotieren, Aktivieren/Deaktivieren und Zugang widerrufen sowie der Übergang „Von Vorlage anpassen" auf die Stufe Individuell (sofort persistierender Sonderfall, übernimmt offene Kartenfeld-Entwürfe und erhält fachlich weiterhin gültige Freigabe-Entwürfe).

**Umsetzung:** `ResetPendingAsync` je Card-ViewModel — `ClearPendingChanges()` leert die ausstehenden Feldwerte, danach wird das `CardRecord` aus dem im ViewModel gehaltenen DTO (zuletzt geladener/gespeicherter Stand) neu aufgebaut und `RaiseStateChanged()` aktualisiert Ribbon und Karte; Referenzimplementierung `BankAccountCardViewModel`.

## Konditionaler Zurück-Button auf Übersichts- und Berichtsansichten

**Beschreibung:** Auf der Kontenübersicht und dem Budgetbericht darf die Gruppe „Navigieren" mit der Zurück-Aktion nur erscheinen, wenn die Ansicht aus einem Kontext geöffnet wurde, der eine Rückkehr vorsieht — ein leerer oder funktionsloser Zurück-Button in der regulären Ansicht gilt als Fehlverhalten.

**Bedingungen:**
- Der Navigationskontext wird über den `?back=`-Query-Parameter übergeben und im ViewModel als `InitBack` hinterlegt (`BaseViewModel.SetBackNavigation`).
- Vor der Verwendung wird das Ziel gegen die Anwendungsherkunft geprüft (`NavigationManagerExtensions.IsSameOriginUri`): Nur relative Pfade und absolute URIs auf derselben Herkunft (Scheme + Authority) werden akzeptiert — fremde Origins, scheme-relative URIs, Nicht-http(s)-Schemes sowie Eingaben mit Kontroll-/Whitespace-Zeichen oder Scheme-Präfixen ohne `//` (auch Prozent-kodiert) werden verworfen.

**Verhalten:**
- Ohne `InitBack` wird die Gruppe `Ribbon_Group_Navigation` nicht erzeugt (bedingte Gruppenerzeugung statt verstecktem Eintrag — es entsteht kein leerer Gruppenrahmen).
- Mit gültigem `InitBack` erscheint die Gruppe an Position `Sort: 0` mit der Zurück-Aktion als großem Symbol.
- Wird ein `back`-Ziel abgelehnt, greifen die bisherigen Fallback-Routen (z. B. Liste der jeweiligen Entität).

**Umsetzung:** `BankAccountListViewModel` und `BudgetReportViewModel` (bedingte Gruppenerzeugung), `ListPage`/`CardPage` (Parameter-Bindung, Validierung, `SetBackNavigation`), `NavigationManagerExtensions.IsSameOriginUri` (Open-Redirect-Abwehr).

## Effektiver Feldwert in Aktionen der Gruppe „Verknüpfte Informationen"

**Beschreibung:** Mit Issue #597 folgen alle Linked-Aktionen, deren Zielverknüpfung auf der Karte als Auswahlfeld (Lookup) editierbar ist, dem effektiven Feldwert — also der aktuell im Formular eingestellten Auswahl inklusive noch nicht gespeicherter Änderungen — statt dem zuletzt persistierten Wert. Ziel-URL und `Disabled`-Status spiegeln damit immer das, was der Anwender gerade sieht.

**Bedingungen:**
- Ein „effektiver Wert" liegt nur vor, wenn die Referenz per Kartenfeld änderbar ist. Aktionen ohne editierbares Referenzfeld (z. B. die `Open*`-Aktionen des `PostingsCardViewModel`, `OpenPostings`/`OpenAttachments`) verwenden weiterhin den persistierten Wert des geladenen Datensatzes.
- Betroffene Zuordnungen: `SecurityCardViewModel.Category` (Feld `Card_Caption_Security_Category`), `SavingsPlanCardViewModel.Category` (Referenzimplementierung über `ValidateLookupField`-Model-Sync), `BudgetPurposeCardViewModel.Category` (`Card_Caption_BudgetPurpose_BudgetCategoryId`), `BankAccountCardViewModel.OpenBankContact` (`Card_Caption_Account_Contact`), `StatementDraftCardViewModel.OpenAccountDetails` (`Card_Caption_StatementDrafts_AssignedAccount`) sowie `StatementDraftEntryCardViewModel.OpenContact`/`OpenSavingsPlan`/`OpenSecurity` (`Card_Caption_StatementDrafts_Contact`/`_SavingsPlan`/`_Security`).

**Verhalten:**
- Wenn eine ungespeicherte Lookup-Auswahl vorliegt: Aktion navigiert auf den neu gewählten Datensatz; `Disabled` richtet sich nach diesem Wert.
- Wenn keine Auswahl vorliegt bzw. das Feld leer ist: Aktion ist vorhanden, aber deaktiviert.
- Wenn der Datensatz neu und ungespeichert ist (`Id`/`EntryId`/`DraftId == Guid.Empty`): Aktion deaktiviert — Aktivierung erst nach dem Speichern, auch bei bereits vorgewählter Verknüpfung.
- `Guid.Empty` gilt überall als „kein Wert" und wird wie `null` behandelt.

**Umsetzung:** `BaseCardViewModel<T>.GetEffectiveFieldGuidValue(string labelKey, Guid? fallback)` löst den Wert einheitlich auf: `_pendingFieldValues[labelKey]` (`LookupItem.Key`/`Guid`/Guid-parsebarer String) → `CardRecord.Fields[labelKey].ValueId` → persistierter Fallback; aufgelöstes `Guid.Empty` wird zu `null` normalisiert. Ein explizit auf `null` gesetzter Pending-Eintrag bedeutet kein „Geleert" (das Pending-Modell kann „geleert" nicht ausdrücken) und fällt wie ein fehlender Eintrag auf `ValueId`/Fallback zurück — identisch zur Speichersemantik in `BuildRequestFromModel`.
