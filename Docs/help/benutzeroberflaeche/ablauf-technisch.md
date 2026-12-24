← [Zurück zur Übersicht](index.md)

# Benutzeroberfläche — Technischer Ablauf

## Übersicht

Die responsive Darstellung wird in der Web-Schicht über Layout-Markup und CSS-Media-Queries umgesetzt.  
Listen-, Karten- und Berichtskomponenten behalten ihre bestehende Fachlogik, erhalten aber mobile Container- und Umbruchregeln.  
Die mobile Funktionsfähigkeit wird durch zusätzliche Playwright-E2E-Szenarien mit expliziten Mobile-Session-Optionen abgesichert.  
Bestätigungsdialoge rendern auf einer eigenen Schicht oberhalb aller Overlay-Container, damit sie unabhängig von der DOM-Reihenfolge der Hosts sichtbar und bedienbar bleiben.

## Ablauf

### 1. Einstieg und Layout-Umschaltung

`MainLayout` rendert neben der Symbol-Leiste (`nav.sidebar`, Icon-Rail) und dem Content eine Topbar mit dem Titel des aktuellen Bereichs (`_sectionTitle` aus der Route) sowie eine mobile Topbar und ein Overlay für die Navigation auf kleinen Viewports.

Beteiligte Komponenten:
- `MainLayout.UpdateChrome(string uri)` — setzt Abschnittstitel, Gast-Modus und Full-Width-Verhalten abhängig von der Route.
- `MainLayout.HandleLocationChanged(...)` — aktualisiert Layout-Zustand bei Navigation.
- `FinanceManager.Web/wwwroot/css/app.css` — aktiviert mobile Layoutregeln über `@media (max-width: 900px)`.

### 2. Responsives Rendering von Listen und Karten

Listen- und Kartenkomponenten verwenden responsive Wrapper für Tabellen, Eingaben und eingebettete Inhalte.

Beteiligte Komponenten:
- `GenericListPage<TItem>` — rendert Liste in `.table-responsive.generic-list-table-wrap`. Die Tabelle nutzt in der Desktop-Ansicht ein festes Spaltenlayout (`table-layout: fixed` per `.generic-list-table-wrap .fm-table.wide` in `app.css`, Spezifität (0,3,0) — überschreibt gezielt die globale Mindestbreite aus `app.StatementDraftDetail.css` nur für diesen Renderer): Spalten mit `px`-Breite bleiben fix, `%`- und breitenlose Spalten teilen die Restbreite proportional, Zellinhalte werden einzeilig per `text-overflow: ellipsis` gekürzt und tragen den Volltext im nativen `title`-Tooltip (`GetCellTitle` je `ListCellKind`; `AllowHtml`-Zellen und leere Texte ohne Tooltip; Symbol-Zellen über die `cell-symbol`-Klasse flex-kompatibel). Eingabetabellen (`QuickEditTable`) und die Anhangs-Tabellen behalten die globale Mindestbreite mit Scroll-Fallback.
- `GenericCardPage<TKeyValue>.RenderEditableField(CardField)` — rendert bearbeitbare Felder mit mobilem Kartenlayout.
- `ListPage` / `CardPage` — hosten Ribbon, Status/Overlay und die generischen Komponenten.

### 3. Mobile Ribbon-Shortcuts

`Ribbon` rendert geschlossene mobile Gruppen mit separatem Toggle-Button und optionalen Shortcut-Buttons im Header. Ein Shortcut entsteht entweder aus `UiRibbonAction.MobileShortcut` oder automatisch, wenn eine Gruppe genau eine sichtbare und aktivierte Aktion enthält. Versteckte oder deaktivierte Aktionen werden nicht als Header-Shortcuts berücksichtigt.

Die Shortcut-Buttons nutzen den bestehenden Aktionspfad des Ribbon-Eintrags und stoppen die Klick-Weitergabe, damit der Gruppentoggle nicht ausgelöst wird. Geöffnete mobile Gruppen rendern keine Header-Shortcuts; Dateiaktionen mit `FileCallback` behalten ihr Upload-Overlay auch im kompakten Shortcut.

Beteiligte Komponenten:
- `FinanceManager.Web/ViewModels/Common/RibbonModels.cs` — transportiert die Shortcut-Markierung über `UiRibbonAction.MobileShortcut`.
- `FinanceManager.Web/Components/Shared/Ribbon.razor` — filtert sichtbare Aktionen, wendet die Ein-Aktions-Regel an und rendert die mobilen Header-Shortcuts.
- `FinanceManager.Web/wwwroot/css/ribbon.css` — begrenzt und positioniert Titel, Toggle und Icon-Shortcuts im mobilen Header.

### 4. Gruppenreihenfolge und Standardkonfiguration im Ribbon

Jedes `IRibbonProvider`-ViewModel liefert über `GetRibbonRegisters(...)` Register mit geordneten `UiRibbonTab`-Listen; jeder Tab wird zu einer sichtbaren Ribbon-Gruppe. `Ribbon.BuildTabsToRender()` merged Gruppen registerübergreifend nach Titel (`groupMap`) und hält die First-Seen-Reihenfolge in `groupOrder` fest. Die Darstellung sortiert per `Groups.OrderBy(g => g.Sort)` stabil.

Mit der Menüband-Standardkonfiguration (Issue #590, Schritt 2) tragen die Tabs auf rund 19 Ansichten jetzt explizite `Sort`-Werte aus einer festen Skala, sodass die Gruppenreihenfolge unabhängig von der Register-Reihenfolge reproduzierbar ist — relevant insbesondere für die Setup-Ansicht, deren Ribbon aus den Registern mehrerer ViewModels (`SetupCardViewModel`, `SetupProfileViewModel`, `SetupMcpViewModel`, `SetupUpdateViewModel`, `SetupBackupsViewModel`) zusammengesetzt wird. Die Skala: `Navigieren` = 0, `Verwalten` = 10, `Daten` = 15, `Profil` = 20, `Ansicht`/`Filter` = 30, `KI` = 35, `Analyse` = 40, `Felder` = 47, `Verknüpfte Informationen` = 55, `Berichte` = 70, `Export` = 80, `Sicherungen` = `int.MaxValue` (stets letzte Gruppe). Die verbindliche Zuordnung von Gruppen, Aktionen und Symbolgrößen je Ansicht ist in [Business Rules](business-rules.md) dokumentiert.

Jede `UiRibbonAction` trägt außerdem eine vorgegebene `UiRibbonItemSize` (`Large` für die primären Aktionen einer Ansicht, `Small` für ergänzende). Neue resx-Gruppen-Keys sind `Ribbon_Group_View` („Ansicht") und `Ribbon_Group_Data` („Daten"); umbenannt wurden `Setup_Section_Update` („Aktualisierungen" → „Programmversion", zugleich Titel des Setup-Abschnitts und der Ribbon-Gruppe), `SetupBackup_Titel` („Datensicherungen" → „Sicherungen") und `Ribbon_SetPassword` („Passwort zuweisen" → „Passwort zurücksetzen"). Der bislang unübersetzte Tooltip der Aktion `RebuildAggregates` liegt jetzt als `Hint_RebuildAggregates` vor (de + en).

Die Einhaltung der Zielkonfiguration wird durch die neuen `RibbonConfigTests` (Gruppentitel, `Sort`-Werte, `UiRibbonItemSize` je Aktion, bedingte `Navigieren`-Gruppe), bestehende ViewModel-Tests, den bUnit-Test `RibbonTests` sowie den Playwright-Test `RibbonGroupOrderPlaywrightTests` abgesichert. Ergänzend entfernt `Ribbon.BuildTabsToRender()` jetzt Gruppen, deren sämtliche Aktionen als `Hidden` ausgefiltert wurden — ein leerer Gruppenrahmen wird nicht mehr gerendert.

Beteiligte Komponenten:
- `FinanceManager.Web/ViewModels/Common/RibbonModels.cs` — `UiRibbonTab` mit `Sort`-Eigenschaft, `UiRibbonAction` mit `Size` (`UiRibbonItemSize`), `Hidden`, `Disabled` und `MobileShortcut`.
- `FinanceManager.Web/Components/Shared/Ribbon.razor` — `BuildTabsToRender()` merged Gruppen nach Titel, rendert sie in stabiler Sort-/First-Seen-Reihenfolge und verwirft Gruppen ohne sichtbare Aktionen.
- `AGENTS.md` — dokumentiert die fachliche Gruppenkonvention (Navigation an Position 0, dann Entitätsaktionen, weiterführende Aktionen, `Linked` zuletzt).
- `FinanceManager.Tests/ViewModels/RibbonConfigTests.cs` — pinnt die Standardkonfiguration repräsentativer ViewModels.

### 5. Aktionsverdrahtung der Gruppe `Ribbon_Group_Linked`

Die Aktionen der `Linked`-Gruppe folgen zwei festen Verdrahtungsmustern, die mit Issue #502 zentral in `BaseViewModel` verankert wurden:

- **Navigation zur Karte eines verknüpften Datensatzes:** `BaseViewModel.RequestOpenLinkedCard(string route, Guid? linkedId)` baut die Ziel-URL `/card/{route}/{linkedId}` und hängt — sofern ein `NavigationManager` über `ServiceProvider` auflösbar ist — die aktuelle URI URL-kodiert als `?back=`-Rücksprungziel an. Anschließend feuert die Methode `RaiseUiActionRequested("OpenPostings", url)`; der generische `case "OpenPostings"` in `CardPage.razor` navigiert per `NavigationManager.NavigateTo(payload)` zur Zielkarte, deren `Back`-Aktion über den `back`-Parameter zur Ausgangskarte zurückführt. Ist `linkedId` `null` (Guard), wird keine Aktion ausgelöst; die zugehörige `UiRibbonAction` ist in diesem Fall ohnehin deaktiviert (`Disabled`-Flag auf die jeweilige Verknüpfungs-Id). Kann kein `NavigationManager` aufgelöst werden (z. B. Unit-Tests), wird die URL ohne `?back=` gefeuert.
- **Anhangs-Overlay:** `BaseViewModel.RequestOpenAttachments(AttachmentEntityKind parentKind, Guid parentId)` erzeugt ein `UiOverlaySpec` für `AttachmentsPanel` mit den Parametern `ParentKind`/`ParentId` und feuert `RaiseUiActionRequested("OpenAttachments", spec)`. `OverlayHost` rendert die Spec als Overlay; `case "OpenAttachments"` in `CardPage.razor` ist bewusst eine No-Op.

Mit Issue #502 nutzt `PostingsCardViewModel` diese Basismethoden für alle fünf `Linked`-Aktionen (`OpenAccount` → `accounts`, `OpenContact` → `contacts`, `OpenSavingsPlan` → `savings-plans`, `OpenSecurity` → `securities`, `OpenAttachments` → `AttachmentEntityKind.Posting`); zuvor feuerten die Callbacks nutzlose Action-Ids ohne Handler. `StatementDraftEntryCardViewModel` wurde auf `RequestOpenLinkedCard` umgestellt und ersetzt damit dreifach duplizierten URL-Aufbau. Das `Disabled`-Flag von `OpenAttachments` folgt dem Geschwistermuster „Entität nicht geladen → deaktiviert" (`Posting == null`), damit kein Overlay mit leerer `ParentId` geöffnet wird.

Beteiligte Komponenten:
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` — `RequestOpenLinkedCard` (URL-Payload inkl. `?back=`) und `RequestOpenAttachments` (`UiOverlaySpec`).
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` — `Linked`-Tab in `GetRibbonRegisterDefinition` mit den fünf verdrahteten Aktionen.
- `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs` — `Linked`-Aktionen über dieselbe Basismethode.
- `FinanceManager.Web/Components/Pages/CardPage.razor` — generischer `case "OpenPostings"` (URL-Navigation) und bewusster No-Op-`case "OpenAttachments"`.
- `FinanceManager.Web/Components/Shared/OverlayHost.razor` — rendert `UiOverlaySpec`-Payloads (`AttachmentsPanel`).
- Tests: `PostingsCardViewModelLinkedTests` (Action-Ids, Payloads, `Disabled`-Konstellationen), `PostingsCardLinkedActionsPlaywrightTests` (Klick-Navigation inkl. `?back=`-Rückweg, Overlay, deaktivierte Buttons).

### 5a. Effektiver Feldwert und „Kategorie"-Aufrufe in der `Linked`-Gruppe (Issue #597)

Linked-Aktionen, deren Zielverknüpfung auf der Karte als Lookup-Feld editierbar ist, ermitteln Ziel-Id und `Disabled`-Status seit Issue #597 aus dem **effektiven Feldwert** — inklusive ungespeicherter Auswahl. Dafür stellt `BaseCardViewModel<T>` den `protected`-Helfer `GetEffectiveFieldGuidValue(string labelKey, Guid? fallback = null)` bereit, der die Semantik der bisherigen lokalen Funktion `GetFieldGuidValue` aus `SecurityCardViewModel.BuildRequestFromModel` verallgemeinert:

1. `_pendingFieldValues[labelKey]` auswerten — Werte mit `Key`-Property (`LookupItem.Key` als `Guid` oder Guid-parsebarer String), direkte `Guid`-Werte oder Guid-parsebare Strings liefern den effektiven Wert; ein explizit `null`-gesetzter Pending-Eintrag gilt nicht als „geleert" und fällt wie ein fehlender Eintrag zurück.
2. `CardRecord.Fields[labelKey].ValueId` (ungleich `null`/`Guid.Empty`) — `ValueId` ist aktuell, da `OnSelectLookupAsync` es direkt setzt und die `BuildCardRecord*`-Pfade Pending-Werte über `ApplyPendingValues` einmergen.
3. VM-spezifischer persistierter Fallback (`Security?.CategoryId`, `Purpose?.BudgetCategoryId`, `Account?.BankContactId`, `Entry?.ContactId`/`SavingsPlanId`/`SecurityId`, `Draft?.DetectedAccountId`).
4. Ein aufgelöstes `Guid.Empty` wird einheitlich zu `null` („kein Wert") normalisiert; `Disabled` prüft zusätzlich `Id`/`EntryId`/`DraftId == Guid.Empty` (ungespeicherte Neuanlage → Aktion erst nach dem Speichern aktiv).

Die konkreten Anbindungen:

- `SecurityCardViewModel` — neue `UiRibbonAction("Category", …)` an Position 0 des `Ribbon_Group_Linked`-Tabs (vor `Postings`, `Attachments`, `Prices`), Label `Ribbon_Category`, Icon `#groups`, `UiRibbonItemSize.Small`; Callback feuert `RaiseUiActionRequested("OpenCategory", $"card/securities/categories/{id}")` (relativ, ohne `?back=`); `CardPage.razor` `case "OpenCategory"` navigiert das Payload direkt. Die lokale `GetFieldGuidValue` in `BuildRequestFromModel` delegiert jetzt an den Basis-Helfer — die Speichersemantik bleibt unverändert.
- `BudgetPurposeCardViewModel` — `Category` nutzt `GetEffectiveFieldGuidValue("Card_Caption_BudgetPurpose_BudgetCategoryId", Purpose?.BudgetCategoryId)`; Bugfix: Das Callback-Event wurde von `"Back"` (erzeugte in `CardPage` die defekte Route `list/budget/card/budget/categories/{id}`) auf `"OpenCategory"` korrigiert — Ziel `card/budget/categories/{id}` ohne `?back=`, analog zum Sparplan-Muster.
- `BankAccountCardViewModel` — `OpenBankContact` nutzt `GetEffectiveFieldGuidValue("Card_Caption_Account_Contact", Account?.BankContactId)`; Payload-Format `contacts,{id}` unverändert (`CardPage` baut `card/contacts/{id}?back=…`).
- `StatementDraftCardViewModel` — `OpenAccountDetails` nutzt `GetEffectiveFieldGuidValue("Card_Caption_StatementDrafts_AssignedAccount", Draft?.DetectedAccountId)` und sendet die effektive Konto-Id als String-Payload; `CardPage.razor` `case "OpenAccountDetails"` wertet ein Guid-Payload aus und baut `card/accounts/{id}?back=…` (der dortige VM-Fallback auf `Draft.DetectedAccountId` bleibt als Restpfad bestehen).
- `StatementDraftEntryCardViewModel` — `OpenContact`/`OpenSavingsPlan`/`OpenSecurity` nutzen je `GetEffectiveFieldGuidValue` mit den Label-Keys `Card_Caption_StatementDrafts_Contact`/`_SavingsPlan`/`_Security` und Fallback `Entry?.X`; `RequestOpenLinkedCard(route, effektiveId)` inkl. `?back=` unverändert.
- Unverändert bleiben Aktionen ohne editierbares Referenzfeld: `PostingsCardViewModel.Open*`, `BankAccountCardViewModel.OpenPostings`/`OpenAttachments`, `StatementDraftEntryCardViewModel.OpenAssignedStatement`.

Beteiligte Komponenten:
- `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs` — `GetEffectiveFieldGuidValue` (Pending → `ValueId` → Fallback).
- `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs` — neue `Category`-Aktion, Delegation der lokalen `GetFieldGuidValue`.
- `FinanceManager.Web/ViewModels/Budget/BudgetPurposeCardViewModel.cs`, `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`, `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs`, `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs` — Effektivwert-Umstellung der Linked-Aktionen.
- `FinanceManager.Web/Components/Pages/CardPage.razor` — generische `case`-Behandlung für `OpenCategory`, `OpenBankContact`, `OpenAccountDetails` (Guid-Payload).
- Tests: `SecurityCardViewModelTests`, `BudgetPurposeCardViewModelTests`, `StatementDraftEntryCardViewModelTests`, Ergänzungen in `AccountDetailViewModelTests`/`StatementDraftCardViewModelTests`/`RibbonConfigTests` sowie die Playwright-Suites `SecurityCardLinkedActionsPlaywrightTests`, `BudgetPurposeCardLinkedActionsPlaywrightTests`, `LinkedActionsEffectiveValuePlaywrightTests`.

### 6. Seitenbezogene Mobile-Regeln

Seiten mit komplexen Inhalten erhalten ergänzende Styles für Mobile-Breakpoints.

Beteiligte Komponenten:
- `Home`, `ReportDashboard`, `ReportsHome`, `BudgetReport`, `SetupSections`, `SecurityPerformancePage`.
- CSS-Dateien wie `app.Home.css`, `app.ReportDashboard.css`, `app.ReportsHome.css`, `app.BudgetReport.css`, `app.Setup.css`, `app.ReturnAnalysis.css`.
- Dark-Theme-Pendants: `theme.Dark.*.css`.

### 7. Mobile E2E-Ausführung

Tests erzeugen mobile Browserkontexte und führen bestehende End-to-End-Flows unter Mobile-Bedingungen aus.

Beteiligte Komponenten:
- `PlaywrightWebAppFixture.PlaywrightSessionOptions` — enthält `ViewportSize`, `IsMobile`, `HasTouch`.
- `PlaywrightWebAppFixture.CreateMobileSessionAsync()` — startet Sessions mit `390x844`, Touch und Mobile-Flag.
- Testmethoden mit Suffix `_OnMobileViewport` in `AuthenticationFlowPlaywrightTests`, `ListNavigationPlaywrightTests`, `ReportingFlowPlaywrightTests`, `HomeMassImportPlaywrightTests`.

### 8. Globale Ladeleiste

Die globale Ladeleiste wird als lokale CSP-kompatible Blazor-Komponente im Dokumentrahmen gerendert. FinanceManager konfiguriert Element-ID, Farbpalette und die unterstützte Geometrie zentral über `AddLoadingBar(...)`; Höhe, Z-Index und mobile Positionierung stehen in `app.LoadingBar.css` statt in Inline-Styles. Native Klick- und Submit-Listener in `financeManager.js` erkennen relevante interne Navigationen und Formularvorgänge frühzeitig; die JavaScript-Schicht liest die Farbpalette aus der gerenderten Komponente und definiert keine projektspezifischen Farben mehr. `MainLayout` startet die Leiste zusätzlich über `RegisterLocationChangingHandler` und beendet sie über `LocationChanged`; Validierungs- und Abschlussfälle stoppen sie ebenfalls über die JavaScript-Schnittstelle. Länger laufende Blazor-Aktionen werden über `LoadingBarService.RunAsync(...)` zentral umschlossen, damit auch komponenteninterne Ladevorgänge wie der Budgetbericht dieselbe globale Anzeige nutzen.

Beteiligte Komponenten:
- `FinanceManager.Web/Components/Shared/LoadingBar.razor` — rendert die eindeutige Ladeleisten-Instanz als lokale Komponente.
- `FinanceManager.Web/Services/LoadingBarService.cs` — kapselt Start/Stop für Blazor-seitige async-Aktionen.
- `FinanceManager.Web/Services/LoadingBarOptions.cs` — definiert hostseitige Darstellungseinstellungen wie Farben sowie das validierte Geometrieprofil.
- `FinanceManager.Web/wwwroot/css/app.LoadingBar.css` — enthält Höhe, Positionierung, z-index, Sweep-Gradient und Animation ohne Inline-Styles.
- `FinanceManager.Web/Components/App.razor` — bindet die Komponente, das Stylesheet und das globale Skript ein.
- `FinanceManager.Web/Components/Layout/MainLayout.razor` — startet und beendet die Leiste beim Blazor-Navigationszyklus.
- `FinanceManager.Web/Components/Shared/Ribbon.razor` — führt Ribbon-Aktionen über die zentrale Ladeleisten-Abstraktion aus.
- `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` — registriert `AddLoadingBar(...)` mit der FinanceManager-Farbpalette.
- `FinanceManager.Web/wwwroot/js/financeManager.js` — stellt `financeManager.loadingBar.start`, `restart` und `stop` bereit, erkennt globale Browserereignisse und verhindert doppelte Listener.

### 9. Bestätigungsdialog oberhalb von Overlays

Overlay-Container (z. B. `OverlayHost`, das Listen-Overlay in `ListPage`, die `.modal-overlay`-/`.modal-backdrop`-Dialoge) und der Bestätigungsdialog teilen die Grundklasse `.split-center` mit `z-index: 1000`. Damit die Bestätigung unabhängig von der DOM-Reihenfolge der Hosts immer im Vordergrund liegt, trägt der äußere Container von `ConfirmDialog` zusätzlich die Klasse `confirm-dialog-layer` mit `z-index: 1100`. Die Schichtung gilt seitenübergreifend (`CardPage`, `ListPage`, `Home`, `ReportDashboard`), ohne dass die Host-Reihenfolge pro Seite gepflegt werden muss.

Ablauf am Beispiel „Anhang im geöffneten Anhangs-Overlay löschen":

1. `AttachmentsPanel.DeleteAsync` ruft `IConfirmationService.ConfirmAsync` mit `ConfirmationSeverity.Critical` auf.
2. `ConfirmationService.GetShowConfirmationsAsync` liest die Benutzereinstellung `ShowConfirmations` über `Api.UserSettings_GetProfileAsync` (pro Scope gecacht, Standard `true`). Ist sie deaktiviert, kehrt `ConfirmAsync` sofort mit `true` zurück und es wird kein Dialog gerendert. `SetupProfileViewModel.SaveAsync` ruft `ConfirmationService.InvalidateCacheAsync`, sobald die Einstellung geändert wurde.
3. Bei aktivierten Bestätigungen setzt der Service `CurrentRequest` und löst `OnChanged` aus; `ConfirmationDialogHost` rendert daraufhin `ConfirmDialog`.
4. Der Dialog-Backdrop `.split-center.confirm-dialog-layer` (`z-index: 1100`) liegt über allen Overlay-Schichten (`.split-center`, `.modal-overlay`, `.modal-backdrop` = 1000; `.rsw-backdrop`/Panel = 900/901; Sticky-Header = 500) und deckt den gesamten Viewport ab.
5. `ConfirmDialog.OnConfirm` → `ConfirmationService.SetResult(true)` → `ConfirmAsync` kehrt mit `true` zurück → `AttachmentsPanel.DeleteAsync` ruft `Api.Attachments_DeleteAsync` auf und lädt die Liste neu; das Overlay bleibt geöffnet.
6. `OnCancel` (Abbrechen-/Schließen-Schaltfläche) oder `OnBackdropClick` → `ConfirmationService.Cancel()` bricht nur die Bestätigung ab. Da die `confirm-dialog-layer` den kompletten Viewport abdeckt, erreicht der Klick den Overlay-Backdrop nicht — ein versehentliches Schließen des Overlays ist ausgeschlossen.

Beteiligte Komponenten:
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` — rendert den Backdrop `.split-center.confirm-dialog-layer` mit `@onclick="OnBackdropClick"` und den Dialog `.split-dialog.confirm-dialog` mit `@onclick:stopPropagation`.
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor` — blendet `ConfirmDialog` ein, solange `ConfirmationService.CurrentRequest != null`.
- `FinanceManager.Web/Services/ConfirmationService.cs` — `ConfirmAsync`, `SetResult`, `Cancel`, `CurrentRequest`, `OnChanged`, `InvalidateCacheAsync`.
- `FinanceManager.Web/Components/Shared/OverlayHost.razor` und `FinanceManager.Web/Components/Pages/ListPage.razor` — rendern die Overlay-Container auf der Basisebene (`z-index: 1000`).
- `FinanceManager.Web/wwwroot/css/app.css` — `.split-center` (`z-index: 1000`) sowie `.split-center.confirm-dialog-layer` (`z-index: 1100`).
- `FinanceManager.Web/wwwroot/css/theme.Dark.css` — definiert nur die Backdrop-Farbe für `.split-center`, keinen eigenen `z-index`; die Schichtung gilt daher auch im dunklen Theme.

> **Hinweis für neue Dialog- oder Overlay-Ebenen:** Künftige Overlay-Container müssen unterhalb von `z-index: 1100` bleiben. Eine weitere Ebene oberhalb der Bestätigung sollte nur eingeführt werden, wenn ein zweiter Dialogtyp dies fachlich erfordert.

### 10. Bedingte „Navigieren"-Gruppe und `?back=`-Navigationskontext

Auf Übersichts- und Berichtsansichten kann die Zurück-Aktion davon abhängen, aus welchem Kontext die Ansicht geöffnet wurde. Dafür wurde `SetBackNavigation(string? backUrl)` von `BaseCardViewModel` nach `BaseViewModel` gehoben; die geerbte Eigenschaft `InitBack` steht damit auch Listen- und Berichts-ViewModels zur Verfügung. `ListPage.razor` bindet den `?back=`-Query-Parameter (`[SupplyParameterFromQuery(Name = "back")]`), validiert ihn und ruft `provider.SetBackNavigation(...)` — `CardPage.razor` tut dies bereits beim Erzeugen des ViewModels.

- `BankAccountListViewModel` erzeugt die Gruppe `Ribbon_Group_Navigation` nur, wenn `InitBack` gesetzt ist — im regulären Aufruf über die Hauptnavigation entsteht gar kein Gruppenrahmen (bedingte Gruppenerzeugung statt `Hidden`-Flag, damit kein leerer Gruppen-Frame sichtbar wird). Mit Kontext enthält die Gruppe eine große `Back`-Aktion (`UiRibbonItemSize.Large`, `Sort: 0`).
- `BudgetReportViewModel` folgt demselben Muster; die Budgetübersicht öffnet den Bericht in `ListPage` per `case "OpenBudgetReport"` mit `reports/budget?back=<aktuelle URI>` als Rücksprungziel.
- `BudgetRuleCardViewModel` nutzt `InitBack` für den Rücksprung auf die aufrufende Karte (Fallback: `card/budget/purposes/{BudgetPurposeId}`).

Alle `back`-Ziele werden über die Erweiterung `NavigationManagerExtensions.IsSameOriginUri(...)` validiert, bevor sie dem ViewModel angeboten oder per `NavigateTo` aufgerufen werden — in `ListPage` (Back-Aktion), `CardPage` (Payload-URL, `Back`-Parameter, `Deleted`- und `Saved`-Fälle) und bei der Übergabe an `SetBackNavigation`. Die Prüfung akzeptiert relative Pfade und absolute URIs auf derselben Herkunft (Scheme + Authority der `NavigationManager.BaseUri`) und lehnt fremde Origins, scheme-relative URIs (`//host/...`), Nicht-http(s)-Schemes sowie Eingaben ab, die der WHATWG-URL-Parser des Browsers anders auflöst als `ToAbsoluteUri` — Kontroll-/Whitespace-Zeichen und Scheme-Präfixe ohne `//` werden sowohl im rohen als auch im Prozent-dekodierten Kandidaten zurückgewiesen. Abgelehnte Ziele fallen auf die bisherigen Fallback-Routen zurück.

Beteiligte Komponenten:
- `FinanceManager.Web/Extensions/NavigationManagerExtensions.cs` — `IsSameOriginUri` inkl. `IsSafeNavigationCandidate`/`SchemePrefixRegex`.
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` — `SetBackNavigation` und `InitBack` (aus `BaseCardViewModel` hochgezogen).
- `FinanceManager.Web/Components/Pages/ListPage.razor` — `Back`-Query-Parameter, `SetBackNavigation`-Aufruf, `OpenBudgetReport` mit `?back=`, validierte Back-Navigation.
- `FinanceManager.Web/Components/Pages/CardPage.razor` — `IsSameOriginUri`-Prüfung aller Back-Pfade.
- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs`, `FinanceManager.Web/ViewModels/Budget/BudgetReportViewModel.cs`, `FinanceManager.Web/ViewModels/Budget/BudgetRuleCardViewModel.cs` — bedingte `Navigieren`-Gruppe bzw. `InitBack`-Verwendung.
- Tests: `NavigationManagerExtensionsTests` (Same-Origin-Akzeptanz und Ablehnungsfälle inkl. Smuggling), `AccountsBackNavigationPlaywrightTests`, `BudgetReportBackNavigationPlaywrightTests`, `RibbonConfigTests` (bedingte Gruppenerzeugung).

### 11. Inhaltspanel auf Übersichtsseiten

`ListPage.razor` umschließt Ribbon, Seitentitel, Upload-Status, Filter, `GenericListPage` und `EmbeddedPanelHost` wieder mit `<div class="card-page-content">` — demselben Content-Wrapper wie die Kartenansichten. Dadurch stehen Übersicht und Detailansicht an identischer Position mit identischen Abständen; der frühere Layout-Sprung beim Wechsel entfällt. `ConfirmationDialogHost` und die Overlay-Container rendern bewusst **außerhalb** des Panels: Das Panel nutzt `backdrop-filter`, womit es zum Containing Block für `position: fixed`-Nachfahren wird — ein viewport-weiter Abdunkler innerhalb des Panels würde auf die Panel-Grenzen beschnitten und Klicks außerhalb des Panels könnten Overlays nicht mehr schließen.

Beteiligte Komponenten:
- `FinanceManager.Web/Components/Pages/ListPage.razor` — `.card-page-content`-Wrapper; Overlay-/Dialog-Hosts außerhalb.
- `FinanceManager.Tests.E2E/Tests/Navigation/ListPageContentPanelPlaywrightTests.cs` — E2E-Absicherung des Inhaltspanels.

### 12. Lesbarkeit der Gefahren-Icon-Buttons in der Sicherungs-Tabelle

`button.icon-btn.danger` (Löschen-Aktion in `SetupBackupTab.razor`) trägt einen roten Button-Hintergrund (`button.danger`) und erbt gleichzeitig die rote Textfarbe von `.icon-btn.danger` — die Kombination war unleserlich. In `theme.Dark.css` erhält die Schaltfläche jetzt explizit `color: #000` im Normalzustand; der Hover-Selektor `button.icon-btn.danger:hover:not(:disabled)` behält den roten Hintergrund und schaltet die Symbolfarbe auf dasselbe Dunkelrot (`#2a0606`) wie `button.danger`.

Beteiligte Komponenten:
- `FinanceManager.Web/wwwroot/css/theme.Dark.css` — neue Regeln für `button.icon-btn.danger` und deren Hover.
- `FinanceManager.Web/Components/Pages/Setup/SetupBackupTab.razor` — Tabelle der Sicherungen mit der Löschen-Aktion.
- `FinanceManager.Tests.E2E/Tests/Setup/SetupBackupTabPlaywrightTests.cs` — E2E-Absicherung der Kontrastfarben.

### 13. Favicon

Das Programmsymbol wurde für die Design-Variante B neu gestaltet: `wwwroot/icons/finance_manager.svg` (F-Monogramm mit Chart-Trendlinie, Teal→Violett-Verlauf auf dunkler Kachel) wird in `Components/App.razor` als primäres `<link rel="icon" type="image/svg+xml">` eingebunden; `icons/finance_manager-64x64.ico` bleibt als `<link rel="shortcut icon">`-Fallback und wurde zusammen mit `icons/finance_manager.png` im neuen Design regeneriert (`scripts/icons/`). `wwwroot/manifest.json` trägt die dunklen `background_color`/`theme_color`-Werte `#080a0f`.

Beteiligte Komponenten:
- `FinanceManager.Web/wwwroot/icons/finance_manager.svg`, `finance_manager-64x64.ico`, `finance_manager.png` — Icon-Assets.
- `FinanceManager.Web/Components/App.razor` — Icon-Einbindung (SVG primär, ICO als Fallback).
- `FinanceManager.Web/wwwroot/manifest.json` — Theme-Farben der installierbaren App.
- `scripts/icons/` — Generierungsskripte der Icon-Assets.

## Fehlerbehandlung

- Schlägt ein geschützter API-Aufruf mit `401 Unauthorized` fehl, veröffentlicht `ApiClient` ein zentrales Authentifizierungssignal. `AuthRedirect` behandelt dieses Signal unabhängig vom aufrufenden Seitenbaustein und leitet einmalig auf `/login` weiter.
- Zusätzlich wirft `ApiClient` bei Authentifizierungsfehlern eine `ApiAuthenticationRequiredException` (Spezialisierung von `HttpRequestException`). Tritt sie während des serverseitigen Vorrenderns (Prerendering) auf – etwa bei einem vollständigen Seitenaufruf oder Browser-Neustart mit abgelaufenem Token – wandelt die `AuthenticationRedirectMiddleware` die Ausnahme in einen `302`-Redirect auf `/login?returnUrl=<aktuelle Route>` um, statt die generische Fehlerseite zu zeigen. API- und Blazor-Framework-Pfade, öffentliche Routen sowie Nicht-GET-Anfragen werden dabei nicht umgeleitet, sondern an die reguläre Fehlerbehandlung weitergereicht.
- Vor der Weiterleitung wird aus der aktuellen Navigation ein relatives internes Ziel mit Pfad, Querystring und Fragment gebildet und als URL-kodierter `returnUrl` an die Login-Seite übergeben. Öffentliche Routen, API-Routen, absolute oder externe Ziele sowie `/login`, `/register` und `/error` werden nicht als Rückkehrziel verwendet.
- Nach erfolgreicher Anmeldung validiert `Login` den optionalen `returnUrl` und navigiert genau einmal zu diesem Ziel. Fehlt das Ziel oder wird es abgelehnt, erfolgt die Navigation zu `/`. Die Validierung verhindert damit auch eine externe Weiterleitung. Die Navigation erfolgt zwingend als vollständiger Dokumentenreload (`forceLoad: true`): Er erzeugt einen neuen authentifizierten Prerender-Request, der den Token-Handoff (`PersistedTokenKey`) in einen frischen interaktiven Circuit serialisiert. Dieser Reload-/Prerender-Handoff ist der unterstützte Post-Login-Pfad; Enhanced Navigation nach dem Login ist nicht Teil dieses Vertrags, weil dabei der unauthentifizierte Circuit-Scope erhalten bliebe.
- `403 Forbidden` führt nur bei einem ausdrücklich als Authentifizierungsfehler gekennzeichneten API-Signal zur Login-Weiterleitung. Gewöhnliche Fach- oder Berechtigungsfehler bleiben im normalen Fehlerpfad.
- Bei nicht initialisiertem Browserkontext wirft `PlaywrightWebAppFixture.CreateSessionAsync(...)` eine `InvalidOperationException`.
- In UI-Komponenten bleiben bestehende Fallbacks aktiv (z. B. Laden/Leerzustände und defensive `try/catch`-Abschnitte bei JS-Interop).
- Für die responsive Darstellung wurden keine neuen fachlichen Fehlercodes eingeführt; der Authentifizierungsfehlerpfad wird zentral für geschützte API-Aufrufe verwendet.

