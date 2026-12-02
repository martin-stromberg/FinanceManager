# Ablauf- und UI-Logik – MCP-Zugangskarte

Diese Bestandsaufnahme beschreibt ausschließlich den Ist-Zustand vor der Umsetzung von Issue #617.

## 1. Seiteneinstieg und Komponentenverkabelung

### Route und Kartenhost

- Die generische Kartenroute ist in `FinanceManager.Web/Components/Pages/CardPage.razor:1-5` definiert; relevant ist `/card/mcp-accesses/{id}`.
- Die Seite deklariert explizit `@rendermode InteractiveServer` (`CardPage.razor:6`).
- `CardPage` rendert in dieser Reihenfolge u. a. `Ribbon`, `ConfirmationDialogHost`, `GenericCardPage`, das eingebettete Panel nach der Karte und `OverlayHost` (`CardPage.razor:33-77`).
- `GetKindTitle` kennt `mcp-accesses` (`CardPage.razor:422-432`).
- Das ViewModel wird dynamisch über `CardViewModelResolver.Resolve(kind, sub)` erzeugt und mit `InitializeAsync(Id)` geladen (`CardPage.razor:434-452`). `McpAccessCardViewModel` trägt dazu `[CardRoute("mcp-accesses")]` (`McpAccessCardViewModel.cs:19`).
- UI-Aktionen werden über `UiActionRequested` behandelt; `Deleted` navigiert zurück zur Liste (`CardPage.razor:359-364`).

### Generic card rendering

`FinanceManager.Web/Components/Pages/GenericCardPage.razor` rendert editable `CardField`s je nach Typ:

- Text: `oninput` → `OnEditableTextChanged` (`GenericCardPage.razor:341-347`, Handler `:536-541`)
- Date: `onchange` → `OnEditableTextChanged` (`:225-231`)
- Boolean: `onchange` → `OnEditableBooleanChanged` (`:236-242`, Handler `:717-722`)
- Enum-select: `onchange` → `OnEnumChanged` (`:261-265`, Handler `:724-729`)
- Currency: `oninput`/`onblur` mit Validierung (`:374-383`, `:543-591`)

Alle diese Handler rufen `Provider.ValidateFieldValue(...)` auf. Dadurch entsteht sofort ein Pending-Eintrag im Karten-ViewModel. Es gibt im generischen Kartenrenderer aktuell keine sichtbare Dirty-Markierung je Feld oder Bereich; die Pending-Werte werden lediglich in das `CardRecord` übernommen.

## 2. Basispending der Karten-ViewModels

`BaseCardViewModel<TKeyValue>` verwaltet Karten-Pending in `_pendingFieldValues` (`FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs:77-81`).

Zentrale Beobachtungen:

- `PendingFieldValues` ist öffentlich lesbar (`:91-94`).
- `HasPendingChanges` ist **nicht virtuell** und prüft nur `_pendingFieldValues.Count > 0` (`:96-99`).
- `ValidateFieldValue` speichert jeden übergebenen Wert ohne Gleichheitsvergleich als pending (`:106-116`). Schon das erneute Eingeben des ursprünglichen Werts bleibt damit dirty, bis Reset/Speichern läuft.
- `ClearPendingChanges` ist protected (`:137-141`).
- `ApplyPendingValues` schreibt Pending-Werte in das gerenderte `CardRecord` (`:174-225`).

Als Muster für bereichsübergreifendes Dirty-Aggregat dient `SetupCardViewModel`: Dort versteckt `public new bool HasPendingChanges` die nicht-virtuelle Basisproperty und aggregiert mehrere Sections (`FinanceManager.Web/ViewModels/Setup/SetupCardViewModel.cs:88-108`). `SaveAllAsync` speichert nacheinander alle dirty Sections (`:264-320`), `ResetAll` ruft die Reset-Methoden der Sections (`:322-333`). Dieses Muster ist im Requirement explizit genannt, aber keine fertige Lösung für den MCP-Editorzustand.

## 3. Laden der MCP-Zugangskarte

`McpAccessCardViewModel.LoadAsync` (`FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs:85-138`) führt aus:

1. `Mcp_GetStatusAsync` best-effort; deaktiviertes MCP blendet die Daten aus (`:98-109`).
2. `Mcp_GetAccessAsync(id)` lädt den Detail-DTO; `null` erzeugt `Err_NotFound` (`:111-120`).
3. Zusatzdaten werden einzeln best-effort geladen:
   - `Mcp_GetLevelsAsync` → `Levels` (`:122`)
   - `Mcp_GetOptionsAsync` → `Options` (`:123`)
   - `Mcp_GetAccessUsageAsync` → `Usage` (`:124`)
   - `Mcp_GetAccessMonitoringAsync` → `Monitoring` (`:125`)
4. `BuildCardRecord(Access)` erzeugt die Karte (`:127`).

`Guid.Empty` ist kein Creation-Modus; es wird als `Err_NotFound` behandelt (`:80-95`). Die Anlage erfolgt ausschließlich über den Wizard.

`BuildCardRecord` (`:672-715`) erzeugt editierbare Felder:

- `Mcp_Card_Name`
- `Mcp_Card_Description`
- `Mcp_Card_Level` (`Enum:McpAccessLevel`)
- `Mcp_Card_ApprovalMode` (`Enum:McpApprovalMode`)
- `Mcp_Card_ExpiresUtc`
- `Mcp_Card_AllowedIpRanges`

sowie read-only Status-/Zeitfelder. Bei `Status = Revoked` sind alle editierbaren Felder gesperrt (`:675`). Am Ende werden Enum-Übersetzungen und Pending-Werte erneut auf das Record angewendet (`:713-715`).

Hilfsfunktionen für Pending-Stammdaten:

- `GetPendingText` (`:140-147`)
- `ResolvePendingApprovalMode` inklusive Parsing roher oder lokalisierter Enum-Texte (`:158-198`)
- `ResolvePendingExpiresUtc` (`:200-212`)

## 4. Aktuelles zentrales Speichern der Kartenfelder

`SaveAsync(CancellationToken)` (`McpAccessCardViewModel.cs:403-487`) speichert aktuell **nur die Kartenfelder** über `Mcp_UpdateAccessAsync`.

Ablauf:

1. Pending-Level und Pending-ApprovalMode werden aufgelöst (`:408-417`).
2. Bei Level-Downgrade erscheint eine Warning-Bestätigung `Confirmation_McpLevelDowngrade_*` (`:419-427`).
3. Bei Wechsel zu `PreApproved` prüft `ResultingProfileGrantsBookOrDelete` das resultierende Profil; bei Buch-/Löschrecht erscheint die Critical-Bestätigung `Confirmation_McpPreApproved_*` (`:429-443`).
4. Beim Wechsel eines Standard-Levels nach `Individuell` wird ein Seed-Profil aus den bisher effektiven Scopes erzeugt (`:445-456`).
5. `Mcp_UpdateAccessAsync` wird aufgerufen (`:458-471`).
6. Falls ein Seed existiert, wird danach `Mcp_SetScopesAsync` aufgerufen (`:473-476`).
7. Erst danach werden Karten-Pendingwerte verworfen und die Karte neu geladen (`:478-480`).

Die Prüflogik `ResultingProfileGrantsBookOrDelete` (`:499-511`) nutzt:

- bei `Individuell` die aktuell geladenen effektiven Scopes,
- bei Standardstufen `McpLevelProfiles.GetDefaultScopes(level, IsCurrentUserAdmin)`.

Wichtig für Issue #617: Pending geänderte Matrix-/Filter-/Grant-Zustände sind hier aktuell nicht bekannt und können deshalb nicht in der `PreApproved`-Prüfung berücksichtigt werden.

### Ribbon-Anbindung

`GetRibbonRegisterDefinition` (`McpAccessCardViewModel.cs:734-788`) erzeugt:

- Gruppe Navigation, Sort 0: `Back` (`:736-742`)
- Gruppe Manage, Sort 10:
  - `Save`, groß, MobileShortcut, aktuell nur deaktiviert bei `Access is null` (`:746-748`)
  - `Reset`, klein, deaktiviert bei `Access is null || !HasPendingChanges` (`:749-750`)
  - bei nicht revoked: `RotateToken` (`:758-760`)
  - je nach Status: `Deactivate` oder `Activate` (`:762-773`)
  - `Revoke` (`:776-778`)

Auffällig im Ist-Zustand: `Save` ist nicht an `HasPendingChanges` gekoppelt, obwohl das E2E-Verhalten anderer Karten dies erwartet. Das kann bewusst oder ein bestehender Sonderfall sein; für die Zielregel „Enabled-Zustand bildet Gesamt-Pending ab“ muss er ohnehin neu bewertet werden.

## 5. Aktuelles Zurücksetzen

`ResetPendingAsync` (`McpAccessCardViewModel.cs:790-812`):

- ruft nur `ClearPendingChanges()`,
- baut `CardRecord` aus dem bereits geladenen `Access` neu,
- lädt nichts erneut,
- berührt keine Scope-, Filter- oder Grant-Endpunkte,
- löst `RaiseStateChanged()` aus.

Der XML-Kommentar (`:790-795`) dokumentiert explizit den bisherigen Sonderfall: Scopes, Filter und Grants persistieren sofort über eigene Endpunkte und bleiben vom Reset unberührt. Genau diese Semantik wird durch Issue #617 geändert.

## 6. Sofort wirksame Einzelaktionen außerhalb des Pending-Modells

Diese Aktionen bleiben laut Requirement auch zukünftig sofort wirksam:

- `RotateTokenAsync` (`McpAccessCardViewModel.cs:529-561`): Critical-Bestätigung, `Mcp_RotateTokenAsync`, Klartext-Token einmalig im Overlay `McpTokenDisplayPanel`.
- `ActivateAsync` (`:568-577`): Default-Bestätigung, dann `Mcp_ActivateAccessAsync`.
- `DeactivateAsync` (`:584-593`): Critical-Bestätigung, dann `Mcp_DeactivateAccessAsync`.
- `RevokeAsync` (`:623-646`): Critical-Bestätigung, `Mcp_RevokeAccessAsync`, danach UI-Aktion `Deleted`.

`McpAccessExtrasPanel` ruft dieselben Methoden zusätzlich über Sektionsbuttons auf (`FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor:226-229`). Das Panel zeigt außerdem Token-, Rechte-, Status-, Usage- und Monitoring-Sektionen (`:26-198`) und bettet `McpRightsEditor` in der Rechte-Sektion ein (`:53-63`).

## 7. `McpRightsEditor` – lokale Entwürfe und Sofortpersistenz

`FinanceManager.Web/Components/Shared/McpRightsEditor.razor` ist zugleich Eingabe- und bisheriger Persistenzort der Unterbereiche.

### 7.1 Matrix-Entwurf

Interner State (`McpRightsEditor.razor:283-287`):

- `_draft`: HashSet `(DataType, Right)` für ausgewählte Matrixzellen
- `_dirty`: Dirty-Flag
- `_seededKey`: `(Access.Id, Access.ModifiedUtc)` zum Reseeding
- `_effectiveCells`: persistierter/effektiver Vergleichsstand

Beim Rendern gilt `editable = Provider.IsIndividualLevel && !revoked` (`:13-18`). Bei Standardstufen ist die Matrix read-only und es erscheint „Von Vorlage anpassen“ (`:153-160`).

`ReseedIfChanged` (`:331-363`) seedet Matrix, Filter und Grants, sobald sich `(Id, ModifiedUtc)` ändert. Ein dirty Matrixentwurf überlebt damit StateChanged-Signale, bis der serverseitige Modified-Zeitstempel sich ändert.

`ToggleCell` (`:380-402`):

- arbeitet nur bei `IsIndividualLevel`,
- Entfernen von `Read` löscht alle anderen Rechte desselben Datentyps,
- Setzen eines Nicht-Read-Rechts ergänzt automatisch `Read`,
- `_dirty` entsteht durch Set-Vergleich mit `_effectiveCells`.

`BuildScopeRows` (`:413-434`) erzeugt vollständig neue `McpAccessScopeDto`s mit `Guid.Empty` als ID. Für bereits vorhandene Tupel werden die Filter-CSVs übernommen, damit ein Matrix-Speichern Filter nicht versehentlich verändert.

Die Matrix besitzt aktuell eigene Buttons (`:161-170`):

- `SaveScopesAsync` (`:444-450`) ruft `Provider.SaveScopesAsync(BuildScopeRows())`
- `ResetDraft` (`:404-411`) verwirft nur den Matrixentwurf
- Dirty-Text `Mcp_Matrix_Dirty`

### 7.2 Scope-Persistenz im ViewModel

`McpAccessCardViewModel.SaveScopesAsync` (`McpAccessCardViewModel.cs:276-309`) persistiert sofort:

1. Vergleicht neue `(DataType, Right)`-Tupel mit den geladenen effektiven Scopes.
2. Bei Erweiterung erscheint Warning-Bestätigung `Confirmation_McpScopeExpand_*` (`:280-291`).
3. Ruft `Mcp_SetScopesAsync` (`:295`).
4. Lädt die gesamte Karte neu (`:301`).

Wichtig: Der Vergleich arbeitet auf Tupeln, nicht auf Filterzeilen. Er kann nicht unterscheiden, ob ein Tupel erhalten bleibt, aber eine zusätzliche Filterzeile entsteht oder entfernt wird.

### 7.3 Filter-Entwürfe

Interner State (`McpRightsEditor.razor:289-291`):

- `_filterDrafts`: `scopeId → dimension → SortedSet<string>`
- `_filterSeededKey`

`SeedFilterDrafts` (`:534-548`) seedet nur Zeilen mit `Id != Guid.Empty` aus `EffectiveScopes` und benutzt die festen Dimensionen:

- `AccountTypes`
- `ContactCategories`
- `SecurityCategories`
- `SavingsPlanCategories`
- `AttachmentCategories`

`ToggleFilter` (`:563-575`) mutiert den lokalen Entwurf, aber nur wenn keine Matrix-Änderung offen ist und das Level individuell ist.

`IsFilterDirty` (`:577-586`) vergleicht alle fünf Dimensionen mit den persistierten CSVs der jeweiligen Scope-Zeile.

Im UI (`:217-272`):

- Filterbereiche werden für `persistedRows = EffectiveScopes.Where(s => s.Id != Guid.Empty)` angezeigt.
- Bei offener Matrix steht der Hinweis `Mcp_Filters_PendingMatrix` und Filtercheckboxen sind disabled (`:226-229`, `:249-252`).
- Jede Scope-Zeile hat eine eigene Save-Schaltfläche, wenn `IsFilterDirty(scope.Id)` gilt (`:260-267`).
- Es gibt keine eigene Reset-Schaltfläche für Filter.

`SaveFiltersAsync` (`:588-602`) baut ein `McpFilterSetRequest` aus allen fünf Entwurfsdimensionen und ruft sofort `Provider.SaveScopeFiltersAsync`.

### 7.4 Filter-Persistenz im ViewModel

`McpAccessCardViewModel.SaveScopeFiltersAsync` (`McpAccessCardViewModel.cs:320-339`):

- ruft `Mcp_SetFiltersAsync(Access.Id, scopeId, request)`,
- lädt danach die ganze Karte neu,
- besitzt keine Sicherheitsbestätigung.

### 7.5 Grant-Entwurf

Interner State (`McpRightsEditor.razor:293-305`):

- `GrantableRights`: nur `Read`, `Complete`, `Modify`, `Create`
- `_grantDraft`: ausgewählte Grantzellen
- `_grantDirty`, `_grantBusy`
- `_grantSeededKey`

Der Block erscheint nur, wenn der **persistierte geladene** ApprovalMode `Granular` ist (`:31-33`). Pending-Wechsel des Kartenfelds `ApprovalMode` ändern die Sichtbarkeit aktuell nicht vor dem Speichern.

`ToggleGrantCell` (`:485-494`) pflegt den lokalen Entwurf und vergleicht ihn mit `Access.ApprovalGrants`.

Aktuelle Buttons (`:84-98`):

- `SaveGrantsAsync` (`:505-518`) wandelt den Entwurf in `McpAccessApprovalGrantDto`s um und ruft sofort `Provider.SaveApprovalGrantsAsync`.
- `ResetGrantDraft` (`:496-503`) verwirft nur den Grantentwurf.

### 7.6 Grant-Persistenz im ViewModel

`McpAccessCardViewModel.SaveApprovalGrantsAsync` (`McpAccessCardViewModel.cs:351-394`) persistiert sofort:

1. Vergleicht neue Grant-Tupel mit `Access.ApprovalGrants`.
2. Bei neuem Administration-Modify/Create erscheint Critical-Bestätigung `Confirmation_McpGrantAdminWrite_*` (`:359-367`).
3. Sonst bei neuem Complete/Modify/Create erscheint Warning-Bestätigung `Confirmation_McpGrantWrite_*` (`:368-376`).
4. Ruft `Mcp_SetApprovalGrantsAsync` (`:380`).
5. Lädt die gesamte Karte neu (`:386`).

## 8. `StartIndividualEditAsync` – bewusster Sofort-Sonderfall

`McpAccessCardViewModel.StartIndividualEditAsync` (`McpAccessCardViewModel.cs:223-264`) wird über den Matrix-Button „Von Vorlage anpassen“ gestartet.

Ist-Verhalten:

1. Nur möglich, wenn ein Access geladen ist und noch nicht individuell ist (`:225-226`).
2. Baut ein `McpAccessUpdateRequest` mit `Level = Individuell` und **übernimmt offene Pending-Kartenfeldwerte** für Name, Description, ApprovalMode, ExpiresUtc, AllowedIpRanges (`:229-235`).
3. Ruft sofort `Mcp_UpdateAccessAsync` (`:236`).
4. Seedet die persistierten Scopes aus den bisher effektiven Scopes (`:242-249`).
5. Ruft `ClearPendingChanges` und lädt neu (`:251-252`).

Bei einem Fehler nach erfolgreichem Levelwechsel kann der Zugang individuell ohne Scopes sein; der Catch lädt deshalb erneut und zeigt den Fehler (`:255-263`).

Für Issue #617 bleibt dieser Sonderfall erhalten. Offen ist laut Requirement nur, wie er mit bereits offenen Matrix-/Filter-/Grant-Entwürfen umgeht.

## 9. Serverseitige Endpunkte und Nebenwirkungen

`FinanceManager.Web/Controllers/McpAccessesController.cs` stellt unter `api/mcp-accesses` bereit:

| Endpoint | Controller-Zeilen | Service | Semantik |
|---|---:|---|---|
| `GET /status` | `:75-84` | Settings | Featurestatus |
| `GET /{id}` | `:107-118` | `GetAsync` | Detail oder 404 |
| `PUT /{id}` | `:150-164` | `UpdateAsync` | Stammdaten/Level/ApprovalMode/Ablauf/IP |
| `PUT /{id}/scopes` | `:173-183` | `SetScopesAsync` | vollständiger Scope-Ersatz |
| `PUT /{id}/approval-grants` | `:197-207` | `SetApprovalGrantsAsync` | vollständiger Grant-Ersatz |
| `PUT /{id}/filters/{scopeId}` | `:217-227` | `SetFiltersAsync` | vollständiger Filter-Ersatz einer persistierten Zeile |
| `POST /{id}/activate` | `:235-239` | `ActivateAsync` | sofort |
| `POST /{id}/deactivate` | `:247-251` | `DeactivateAsync` | sofort |
| `POST /{id}/rotate-token` | `:271-282` | `RotateTokenAsync` | sofort, Klartext einmalig |
| `DELETE /{id}` | `:291-301` | `RevokeAsync` | terminal |
| `GET /levels` | `:307-313` | `GetLevelsAsync` | serverseitige Levelprofile |
| `GET /options` | `:319-325` | `GetOptionsAsync` | Matrix/Kategorien/TLS |

`IMcpAccessService` dokumentiert dieselben Contracts in `FinanceManager.Application/Mcp/IMcpAccessService.cs:11-159`.

### Service-Details

`McpAccessService.UpdateAsync` (`FinanceManager.Infrastructure/Mcp/McpAccessService.cs:146-173`):

- prüft Besitz und eindeutigen Namen,
- validiert Enum-Werte,
- ruft Domain-`Update`,
- staged Audit-Delta `AccessUpdated`,
- speichert,
- zieht offene Approval-Requests zurück, deren Scope nach dem Update nicht mehr abgedeckt ist.

`SetScopesAsync` (`:176-206`):

- verlangt `Level = Individuell`,
- validiert Matrix und Read-Implikation,
- lehnt Administration für Nicht-Admins hart ab,
- ersetzt alle Scope-Zeilen,
- staged Audit `ScopesChanged`,
- zieht nicht mehr abgedeckte offene Requests zurück.

`SetApprovalGrantsAsync` (`:209-244`):

- validiert grantbare Rechte, F3-Kombinationen und Duplikate,
- Administration-Grants nur für Admins,
- ersetzt alle Grant-Zeilen,
- staged Audit `ApprovalGrantsChanged`,
- entzieht offene Grant-preapproved Requests beim Wegfall der Grants.

`SetFiltersAsync` (`:247-269`):

- sucht eine persistierte Zeile anhand `(scopeId, accessId, ownerUserId)`,
- ersetzt ihre fünf Filterwerte,
- staged Audit `FiltersChanged`,
- besitzt keine zusätzliche Matrixvalidierung, weil die Scope-Zeile bereits existiert.

### Validierung im Detail

`ValidateScopes` (`McpAccessService.cs:643-678`):

- definierte Enum-Werte,
- gültige F3-Kombination,
- jedes Nicht-Read-Recht benötigt `Read` auf demselben Datentyp im selben Profil.

`ValidateGrants` (`:680-711`):

- definierte Enum-Werte,
- nur grantbare Rechte,
- gültige F3-Kombination,
- keine Duplikate.

`RejectAdministrationScopeForNonAdminAsync` (`:713-732`) lehnt explizite Administration-Scopes für Nicht-Admins mit `Err_Mcp_AdminRequired` ab.

`GetLevelsAsync` (`:357-369`) und `GetOptionsAsync` (`:372-416`) liefern die serverseitige Matrix/Profile. Die Administration-Zeile erscheint in Options nur für Admins (`:374-383`).

## 10. Abhängigkeit zwischen Matrix- und Filterpersistenz

Die technische Kopplung von Matrix- und Filteränderungen ist eine der wichtigsten Bestandsaufnahmen für die spätere Planung:

- `Mcp_SetScopesAsync` ersetzt serverseitig das vollständige Scope-Profil. Dabei werden die Scope-Zeilen neu angelegt; ihre persistierten IDs können sich daher bei jedem Matrix-Speichern ändern (`McpAccessService.cs:176-206`).
- `McpAccessScopeDto` trägt die fünf Filter-CSVs bereits mit (`McpAccessDtos.cs:48-56`). Die Matrix-Speicherung kann Filter also prinzipiell transportieren, ohne die separate Filter-API zu nutzen.
- Die separate Filter-API benötigt dagegen eine bereits persistierte `scopeId` (`McpFilterSetRequest` bzw. `PUT /{id}/filters/{scopeId}`).
- Der aktuelle Editor verhindert diese Konfliktlage dadurch, dass Filter bei offener Matrix komplett gesperrt sind (`McpRightsEditor.razor:226-229`, `:249-252`, `:563-575`).

Für einen gemeinsamen Pending-Zyklus ist das nicht mehr ausreichend: Wenn Matrix- und Filteränderungen gleichzeitig offen sind, muss entschieden werden, ob Filter über die Zeilen der Matrix-API mitgespeichert werden oder ob die Matrix zuerst gespeichert und danach neue Scope-IDs aufgelöst werden. Bei einer sequenziellen Lösung mit alter scopeId ist ein 404/Teilerfolg vorprogrammiert. Diese Beobachtung konkretisiert die offenen Fragen 2, 4 und 7 des Requirements.

## 11. Bestätigungsdialoge

`IConfirmationService` (`FinanceManager.Web/Services/IConfirmationService.cs`) bietet `ConfirmAsync(ConfirmationRequest, ct)`. `ConfirmationRequest` trägt Resource-Keys, Severity und optionale MessageArgs (`FinanceManager.Web/Services/ConfirmationRequest.cs`). Severities sind `Default`, `Warning`, `Critical` (`FinanceManager.Web/Services/ConfirmationSeverity.cs`).

Aktuell verteilen sich die Speicherbestätigungen auf mehrere Methoden:

| Fall | Auslöser | Severity | Aktueller Zeitpunkt |
|---|---|---|---|
| Scope-Erweiterung | `SaveScopesAsync` | Warning | beim sofortigen Matrix-Speichern |
| Write-Grant hinzugefügt | `SaveApprovalGrantsAsync` | Warning | beim sofortigen Grant-Speichern |
| Admin-Write-Grant hinzugefügt | `SaveApprovalGrantsAsync` | Critical | beim sofortigen Grant-Speichern |
| Level-Downgrade | `SaveAsync` | Warning | beim zentralen Karten-Speichern |
| Wechsel zu PreApproved mit Book/Delete im resultierenden Profil | `SaveAsync` | Critical | beim zentralen Karten-Speichern |

Für das Zielmodell müssen diese Prüfungen auf den resultierenden Gesamtentwurf angewendet und zentral orchestriert werden. Die konkrete Reihenfolge bei mehreren gleichzeitig relevanten Dialogen ist noch offen.

## 12. Aktuelle Abweichungen vom Zielbild

Die wichtigste Bestandsaufnahme ist die Koexistenz zweier Persistenzmodelle:

1. **Kartenfelder pending**: Eingaben landen in `_pendingFieldValues`, zentrales Ribbon-Save persistiert sie.
2. **Matrix/Filter/Grants teilpending + sofort persistierend**: Es gibt lokale Drafts und Dirty-Flags im Editor, aber jede Section speichert über eigene Buttons sofort und lädt anschließend die Karte neu.

Konkrete Lücken zum Ziel:

- `McpRightsEditor` besitzt eigene Save/Reset-Buttons (`McpRightsEditor.razor:84-98`, `:161-170`, `:260-267`).
- Das ViewModel kennt `_draft`, `_filterDrafts` und `_grantDraft` nicht.
- `HasPendingChanges` berücksichtigt nur Kartenfelder (`BaseCardViewModel.cs:96-99`).
- `ResetPendingAsync` verwirft nur Kartenfelder (`McpAccessCardViewModel.cs:790-812`).
- Die Sichtbarkeit des Grant-Bereichs nutzt den persistierten `access.ApprovalMode`, nicht einen pending Wert (`McpRightsEditor.razor:31-33`).
- Matrix-Editierbarkeit nutzt `Provider.IsIndividualLevel` vom persistierten Access (`:17`, `:376-383`), nicht pending Leveländerungen.
- Filter sind nur an serverseitige Scope-IDs gebunden; neue nicht persistierte Matrixzeilen haben in `BuildScopeRows` bewusst `Guid.Empty` und können daher aktuell keine Filter tragen (`:413-434`, `:217-223`).
- Zentrales Speichern kann `PreApproved` nicht gegen pending Matrixänderungen prüfen, weil es diese nicht kennt.
- Für Teilerfolge existiert aktuell kein Konzept, weil jede Section unabhängig sofort speichert; bei einer sequenziellen Gesamtspeicherung ist diese Semantik neu zu definieren.
- Es gibt kein etabliertes generisches Dirty-Badge-UI für Kartenbereiche; die bisherigen Hinweise sind einfache muted Textspans im Editor.

## 13. Lokalisierungsbestand

Folgende für das aktuelle Verhalten verwendeten Keys existieren bereits in `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx` und `Pages.en.resx` (Auszug, Zeilen im Bereich `Pages.de.resx:3207-3219` bzw. analog):

- `Ribbon_Save`, `Ribbon_Reset`, `Btn_Save`
- `Mcp_Matrix_Dirty`, `Mcp_Matrix_Reset`, `Mcp_Filters_PendingMatrix`
- `Confirmation_McpScopeExpand_Title/Message`
- `Confirmation_McpGrantWrite_Title/Message`
- `Confirmation_McpGrantAdminWrite_Title/Message`
- `Confirmation_McpLevelDowngrade_Title/Message`
- `Confirmation_McpPreApproved_Title/Message`
- `Mcp_Matrix_Customize`, `Mcp_Matrix_ReadOnly`, `Mcp_Filters_NeedsIndividual`, `Mcp_Grants_Title`

Für bereichsbezogene Dirty-Badges der Karte/Matrix/Filter/Grants sind voraussichtlich neue oder umgewidmete Texte erforderlich; hartkodierte Strings sind nicht zulässig.
