# Querschnitt: zentrale Bestätigungsinfrastruktur

Die Anforderung betrifft eine projektweite Konvention für destruktive bzw. hochwirksame UI-Aktionen. Diese Datei listet den vorhandenen zentralen Mechanismus, alle gefundenen produktiven `ConfirmAsync`-Verwendungen in `FinanceManager.Web` sowie die Stellen, an denen die Konvention aktuell nicht bzw. noch nicht ausdrücklich vorhanden ist.

## Projektregel und direkte Storno-Ausführung

### `AGENT.md`:34–42

Aktuelle Umsetzung: Der Abschnitt „Weitere projektspezifische Regeln“ enthält Regeln zu Detailseitenaktionen, `@rendermode`, resx-Pflicht, EF-Migrationen, Enum-Tests und relativen Pfaden. Es ist **keine** allgemeine Regel vorhanden, die `IConfirmationService` für Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder andere irreversible/hochwirksame UI-Aktionen verbindlich macht.

Zugehörige Funktion: projektweite Konvention.

### `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`:198–230

Aktuelle Umsetzung: `ReverseAsync()` prüft nur `Posting == null`, setzt `Loading` und ruft danach direkt `api.Postings_ReverseAsync(Id)` auf. Es erfolgt kein Aufruf von `ConfirmationService.ConfirmAsync`; ein Browser-`confirm()` wird ebenfalls nicht verwendet. Bei Abbruch gibt es derzeit keinen Pfad, weil keine Abfrage existiert.

Zugehörige Funktion: Storno aus der Posting-Detailkarte.

### `FinanceManager.Web` – Suche nach nativem Browser-`confirm()`

Aktuelle Umsetzung: In `*.cs`, `*.razor` und `*.js` wurden keine Vorkommen von `confirm(...)`, `window.confirm` oder `InvokeAsync`-Aufrufen eines Browser-`confirm` gefunden.

Zugehörige Funktion: projektweite Dialog-Infrastruktur.

## Service-Registrierung und Bereitstellung

### `FinanceManager.Web/Extensions/HttpClientExtensions.cs`:157–158

Aktuelle Umsetzung: `IApiClient` und `IConfirmationService` werden scoped registriert (`AddScoped<IConfirmationService, ConfirmationService>()`).

Zugehörige Funktion: Dependency Injection der Web-UI.

### `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`:151–164

Aktuelle Umsetzung: Karten-ViewModels erhalten über `protected ConfirmationService` lazy Zugriff auf den zentralen Dienst; ohne Registrierung wird `NullConfirmationService.Instance` verwendet.

Zugehörige Funktion: Basisklasse der betroffenen `PostingsCardViewModel`.

### `FinanceManager.Web/ViewModels/ViewModelBase.cs`:71–79

Aktuelle Umsetzung: Ein zweiter, älterer ViewModel-Basistyp stellt denselben lazy Zugriff mit No-op-Fallback bereit.

Zugehörige Funktion: alternative ViewModel-Basisklasse.

### `FinanceManager.Web/Services/NullConfirmationService.cs`:37–39

Aktuelle Umsetzung: Der No-op-Fallback liefert bei `ConfirmAsync` immer `true`; dadurch blockieren headless Tests oder nicht vollständig ausgestattete ServiceProvider nicht auf einen Dialog.

Zugehörige Funktion: Test-/Fallback-Infrastruktur.

## Dialog-Hosting und Geometrie

### `FinanceManager.Web/Components/Pages/CardPage.razor`:41

Aktuelle Umsetzung: Jede generische Kartenseite bindet `<ConfirmationDialogHost />` ein. Damit steht der Host auch auf `/card/postings/{id}` zur Verfügung.

Zugehörige Funktion: Detailkarten einschließlich Posting-Detailkarte.

### `FinanceManager.Web/Components/Pages/ListPage.razor`:57, `Home.razor`:90, `ReportDashboard.razor`:31

Aktuelle Umsetzung: Listen-, Home- und Report-Dashboard-Seiten binden denselben Host ein.

Zugehörige Funktion: übrige Seiten mit bestätigten Aktionen.

### `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`:5–24

Aktuelle Umsetzung: Der Host rendert `ConfirmDialog` bei vorhandener `CurrentRequest` und aktualisiert sich über `OnChanged`.

Zugehörige Funktion: zentrale Dialoganzeige.

### `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`:5–21, 44–50

Aktuelle Umsetzung: Der Dialog nutzt Resource-Keys, besitzt die Rollen `dialog`/`aria-modal`, fokussiert initial Abbrechen, bestätigt über `SetResult(true)` und bricht über Abbrechen, Schließen oder Backdrop-Klick ab.

Zugehörige Funktion: zentrale Dialoganzeige.

### `FinanceManager.Web/wwwroot/css/app.css`:799–822 und 1211–1218

Aktuelle Umsetzung: `.split-center` ist eine fixed, vollflächige zentrierte Schicht mit `z-index: 1000`; `.confirm-dialog-layer` liegt mit `z-index: 1100` über anderen Overlays. `.confirm-dialog` ist maximal `28rem` breit. Auf kleinen Viewports werden Padding reduziert und Höhe/Scrollen angepasst.

Zugehörige Funktion: E2E-relevante Dialog-Geometrie und Overlay-Schichtung.

## Ressourcen-Infrastruktur

### `FinanceManager.Web/Resources/Pages.de.resx`:3055–3068 und 3544–3546

Aktuelle Umsetzung: Deutsche Ressourcen enthalten die Benutzeroption (`Settings_ShowConfirmations_*`), generische Keys (`Confirmation_Delete_*`, `Confirmation_Finalize_*`, `Confirmation_Merge_*`, `Confirmation_Archive_*`, `Confirmation_Book_*`, `Confirmation_RemoveAccountLink_*`) sowie spezifische Kontotypwechsel-Texte (`Confirmation_AccountTypeChange_*`).

Zugehörige Funktion: deutsche Dialogtexte.

### `FinanceManager.Web/Resources/Pages.en.resx`:3055–3068 und 3544–3546

Aktuelle Umsetzung: Dieselben Keys existieren in englischer Übersetzung.

Zugehörige Funktion: englische Dialogtexte.

### `FinanceManager.Web/Resources/Pages.resx`:3055–3068 und 3548–3550

Aktuelle Umsetzung: Die neutrale Ressource enthält diese Keys ebenfalls; die vorhandenen neutralen Texte sind an mehreren Stellen deutsch bzw. uneinheitlich. Es gibt keinen Key `Confirmation_ReversePosting_*` oder vergleichbaren Storno-spezifischen Bestätigungstext.

Zugehörige Funktion: Fallback-Lokalisierung.

### `FinanceManager.Web/Resources/Pages.de.resx`:2247–2249, `Pages.en.resx`:2247–2249, `Pages.resx`:2247–2249

Aktuelle Umsetzung: `Ribbon_Reverse` existiert bereits als Ribbon-Label: deutsch „Stornieren“, englisch/neutral „Reverse“.

Zugehörige Funktion: Storno-Ribbon-Aktion.

### `FinanceManager.Web/Components/Shared/Ribbon.razor`:70–76 und 100–128

Aktuelle Umsetzung: Desktop-Ribbon-Aktionen werden als `<button id="@item.Id">` gerendert; die Storno-Aktion ist daher in E2E-Tests als `#Reverse` adressierbar. Mobile Varianten erhalten die IDs `{item.Id}-mobile-shortcut` bzw. `{item.Id}-mobile`.

Zugehörige Funktion: E2E-Geometrie der Ribbon-Aktion.

### `FinanceManager.Web/wwwroot/icons/sprite.svg`:41

Aktuelle Umsetzung: Das von der Aktion referenzierte Symbol `undo` ist im Sprite vorhanden.

Zugehörige Funktion: Storno-Ribbon-Aktion.

## Produktive `ConfirmAsync`-Verwendungen

Der Scan von `*.cs` und `*.razor` unter `FinanceManager.Web` nach `ConfirmAsync(` ergab 44 produktive Verwendungen (Interfaces, `ConfirmationService` und `NullConfirmationService` ausgenommen). Jede Zeile beschreibt eine gefundene Verwendung:

### `FinanceManager.Web/Components/Pages/ContactDetail.razor`:140

Aktuelle Umsetzung: `DeleteAliasAsync` bestätigt Alias-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Kontakt-Alias löschen.

### `FinanceManager.Web/Components/Pages/ReportDashboard.razor`:1458

Aktuelle Umsetzung: `DeleteFavoriteAsync` bestätigt Favoriten-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Report-Favorit löschen.

### `FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor`:149

Aktuelle Umsetzung: `ConfirmInstallAsync` bestätigt die Update-Installation mit `Confirmation_Finalize_Title`, `Msg_Update_ConfirmDowntime` und `Warning`.

Zugehörige Funktion: Anwendungsupdate installieren.

### `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor`:403

Aktuelle Umsetzung: `DeleteAsync` bestätigt Anhang-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Anhang löschen.

### `FinanceManager.Web/Components/Shared/ContactMergePanel.razor`:108

Aktuelle Umsetzung: `ConfirmMergeAsync` bestätigt Kontakt-Merge mit Merge-Text und `Warning`.

Zugehörige Funktion: Kontakte zusammenführen.

### `FinanceManager.Web/Components/Shared/HomeKpiGrid.razor`:272

Aktuelle Umsetzung: `DeleteKpiAsync` bestätigt KPI-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Home-KPI löschen.

### `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`:163

Aktuelle Umsetzung: `DeleteAsync` bestätigt Konto-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Konto löschen.

### `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`:713

Aktuelle Umsetzung: `SavePendingAsync` bestätigt Kontotypwechsel von/zu regelgebundenen Typen mit kontotyp-spezifischen Texten, lokalisierten Typnamen als `MessageArgs` und `Warning`; bei Abbruch wird nicht gespeichert.

Zugehörige Funktion: Kontotypwechsel; expliziter Präzedenzfall der Anforderung.

### `FinanceManager.Web/ViewModels/Budget/BudgetCategoryCardViewModel.cs`:199

Aktuelle Umsetzung: `DeleteAsync` bestätigt Budgetkategorie-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Budgetkategorie löschen.

### `FinanceManager.Web/ViewModels/Budget/BudgetPurposeCardViewModel.cs`:648

Aktuelle Umsetzung: `DeleteAsync` bestätigt Budgetzweck-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Budgetzweck löschen.

### `FinanceManager.Web/ViewModels/Budget/BudgetRuleCardViewModel.cs`:305

Aktuelle Umsetzung: `DeleteAsync` bestätigt Budgetregel-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Budgetregel löschen.

### `FinanceManager.Web/ViewModels/Contacts/ContactCardViewModel.cs`:228

Aktuelle Umsetzung: `DeleteAsync` bestätigt Kontakt-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Kontakt löschen.

### `FinanceManager.Web/ViewModels/Contacts/Groups/ContactGroupCardViewModel.cs`:165

Aktuelle Umsetzung: `DeleteAsync` bestätigt Kontaktgruppen-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Kontaktgruppe löschen.

### `FinanceManager.Web/ViewModels/Home/HomeViewModel.cs`:125

Aktuelle Umsetzung: `ConfirmMassImportAsync` bestätigt die endgültige Massenimport-Verarbeitung mit Finalize-Text und `Warning`, sofern importierbare Dateien vorhanden sind.

Zugehörige Funktion: Massenimport abschließen.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:692

Aktuelle Umsetzung: `ConfirmSaveAsync` bestätigt Herabstufung des MCP-Zugriffslevels mit `Warning`.

Zugehörige Funktion: MCP-Zugriff verwalten.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:702

Aktuelle Umsetzung: `ConfirmSaveAsync` bestätigt Erweiterung von MCP-Rechten mit `Warning`.

Zugehörige Funktion: MCP-Zugriff verwalten.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:715

Aktuelle Umsetzung: `ConfirmSaveAsync` bestätigt administrative Schreibfreigaben mit `Critical`.

Zugehörige Funktion: MCP-Zugriff verwalten.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:724

Aktuelle Umsetzung: `ConfirmSaveAsync` bestätigt Schreibfreigaben mit `Warning`.

Zugehörige Funktion: MCP-Zugriff verwalten.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:769

Aktuelle Umsetzung: `ConfirmPreApprovedSwitchAsync` bestätigt dauerhafte Vorabgenehmigung mit `Critical`.

Zugehörige Funktion: MCP-Zugriff verwalten.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:1144

Aktuelle Umsetzung: `RotateTokenAsync` bestätigt Token-Rotation mit `Critical`.

Zugehörige Funktion: MCP-Token rotieren.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:1189

Aktuelle Umsetzung: `ActivateAsync` bestätigt Aktivierung mit `Default`.

Zugehörige Funktion: MCP-Zugriff aktivieren.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:1208

Aktuelle Umsetzung: `DeactivateAsync` bestätigt Deaktivierung mit `Critical`.

Zugehörige Funktion: MCP-Zugriff deaktivieren.

### `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:1252

Aktuelle Umsetzung: `RevokeAsync` bestätigt endgültiges Widerrufen mit `Critical`.

Zugehörige Funktion: MCP-Zugriff widerrufen.

### `FinanceManager.Web/ViewModels/Mcp/McpApprovalCenterViewModel.cs`:258

Aktuelle Umsetzung: `ApproveExpandedAsync` bestätigt die Genehmigung einer einzelnen MCP-Aktion; für destructive Effekte werden destructive Titel/Texte und `Critical` verwendet, sonst allgemeine Approval-Texte.

Zugehörige Funktion: MCP-Approval-Center.

### `FinanceManager.Web/ViewModels/Mcp/McpApprovalCenterViewModel.cs`:308

Aktuelle Umsetzung: `ApproveSelectedAsync` bestätigt Batch-Genehmigung ausgewählter MCP-Anfragen mit `Critical`.

Zugehörige Funktion: MCP-Approval-Center.

### `FinanceManager.Web/ViewModels/Mcp/McpSecurityOverviewViewModel.cs`:106

Aktuelle Umsetzung: `SaveSettingsAsync` bestätigt Aktivierung von MCP-Schreibzugriff mit `Warning`.

Zugehörige Funktion: MCP-Sicherheitseinstellungen.

### `FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryCardViewModel.cs`:167

Aktuelle Umsetzung: `DeleteAsync` bestätigt Sparplankategorie-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Sparplankategorie löschen.

### `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs`:292

Aktuelle Umsetzung: `RemoveAccountLinkAsync` bestätigt das Lösen der Kontoverknüpfung mit eigenem Text, `ContextId` und `Warning`; bei Abbruch wird die API nicht aufgerufen.

Zugehörige Funktion: Sparplan-Kontoverknüpfung entfernen; Testmuster-Präzedenzfall.

### `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs`:549

Aktuelle Umsetzung: `DeleteAsync` bestätigt Sparplan-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Sparplan löschen.

### `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs`:944

Aktuelle Umsetzung: `ArchiveAsync` bestätigt Sparplan-Archivierung mit Archive-Text und `Warning`.

Zugehörige Funktion: Sparplan archivieren.

### `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs`:213

Aktuelle Umsetzung: `DeleteAsync` bestätigt Wertpapierkategorie-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Wertpapierkategorie löschen.

### `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs`:434

Aktuelle Umsetzung: `ArchiveAsync` bestätigt Wertpapier-Archivierung mit Archive-Text und `Warning`.

Zugehörige Funktion: Wertpapier archivieren.

### `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs`:463

Aktuelle Umsetzung: `DeleteAsync` bestätigt Wertpapier-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Wertpapier löschen.

### `FinanceManager.Web/ViewModels/Setup/SetupAttachmentCategoriesViewModel.cs`:198

Aktuelle Umsetzung: `DeleteAsync` bestätigt Löschung einer Anhangskategorie mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Anhangskategorie löschen.

### `FinanceManager.Web/ViewModels/Setup/SetupBackupsViewModel.cs`:160

Aktuelle Umsetzung: `DeleteAsync` bestätigt Backup-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Backup löschen.

### `FinanceManager.Web/ViewModels/Setup/SetupMcpViewModel.cs`:169

Aktuelle Umsetzung: `SaveSettingsAsync` bestätigt Aktivierung von MCP-Schreibzugriff mit `Warning`.

Zugehörige Funktion: MCP-Einstellungen.

### `FinanceManager.Web/ViewModels/Setup/SetupSecurityViewModel.cs`:187

Aktuelle Umsetzung: `ResetCountersAsync` bestätigt Zurücksetzen von Sicherheitszählern mit Finalize-Text und `Warning`.

Zugehörige Funktion: Sicherheitszähler zurücksetzen.

### `FinanceManager.Web/ViewModels/Setup/SetupSecurityViewModel.cs`:208

Aktuelle Umsetzung: `DeleteAsync` bestätigt Löschung eines IP-Blocks mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: IP-Block löschen.

### `FinanceManager.Web/ViewModels/Setup/UserCardViewModel.cs`:196

Aktuelle Umsetzung: `DeleteAsync` bestätigt Benutzer-Löschung mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Benutzer löschen.

### `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs`:299

Aktuelle Umsetzung: `DeleteAsync` bestätigt Löschung eines Auszugsentwurfs mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Auszugsentwurf löschen.

### `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs`:1346

Aktuelle Umsetzung: `DeleteEntryAsync` bestätigt Löschung eines Auszugsentwurf-Eintrags mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Auszugsentwurf-Eintrag löschen.

### `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:374

Aktuelle Umsetzung: `DeleteAllAsync` bestätigt Massenlöschung von Auszugsentwürfen mit generischem Delete-Text und `Critical`.

Zugehörige Funktion: Massenverarbeitung Auszugsentwürfe.

### `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:459

Aktuelle Umsetzung: `StartBookAllAsync` bestätigt Verbuchen aller Einträge mit Book-Text und `Warning`.

Zugehörige Funktion: Massenverbuchung.

### `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:576

Aktuelle Umsetzung: `CancelBookingAsync` bestätigt den Abbruch einer laufenden Verbuchung mit Finalize-Text und `Warning`.

Zugehörige Funktion: Verbuchungslauf abbrechen.

## Ausgenommene, nicht UI-bestätigte Storno-Einstiegspunkte

### `FinanceManager.Web/Controllers/PostingsController.cs`:173–200

Aktuelle Umsetzung: Der HTTP-Endpunkt besitzt kein Confirm-Flag und führt die serverseitige Stornierung nach Authentifizierung/Autorisierung direkt über `IPostingReversalService` aus.

Zugehörige Funktion: API-Endpunkt; laut Anforderung ausdrücklich außerhalb des UI-Bestätigungsumfangs.

### `FinanceManager.Web/Mcp/Tools/FmPostingReverseTool.cs`:9–17

Aktuelle Umsetzung: `fm_posting_reverse` ist ein approval-pflichtiges MCP-Tool und läuft nicht synchron über die UI; es nutzt den persistenten Approval-Queue-Mechanismus.

Zugehörige Funktion: MCP-Storno; laut Anforderung ausdrücklich außerhalb des UI-Bestätigungsumfangs.
