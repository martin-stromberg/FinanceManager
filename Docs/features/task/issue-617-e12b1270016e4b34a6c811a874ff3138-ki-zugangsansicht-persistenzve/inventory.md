# Bestandsaufnahme – KI-Zugangsansicht: Persistenzverhalten vereinheitlichen

**Issue:** #617  
**Branch:** `task/issue-617-e12b1270016e4b34a6c811a874ff3138-ki-zugangsansicht-persistenzve`  
**Untersuchter Commit:** `00a9c5e27ccbcc9071493690aadb974a93bb65ad`  
**Zielbereich:** Kartenansicht `/card/mcp-accesses/{id}`

## 1. Detaildokumente

- [Datenmodelle und DTOs](inventory/models.md)
- [Ablauf- und UI-Logik](inventory/logic.md)
- [Enum-Bestand](inventory/enums.md)
- [Interfaces und API-Verträge](inventory/interfaces.md)
- [Testbestand und Baseline](inventory/tests.md)

## 2. Ausgangspunkt und Architekturüberblick

Die Lösung ist eine Blazor-Server-/ASP.NET-Core-Anwendung mit klarer Schichtung:

- `FinanceManager.Web`: Razor-Komponenten, ViewModels, Controller
- `FinanceManager.Shared`: DTOs und `IApiClient`/`ApiClient`
- `FinanceManager.Application`: fachliche Interfaces und MCP-Matrix-/Profilwahrheit
- `FinanceManager.Domain`: Entities und Enums
- `FinanceManager.Infrastructure`: EF-Core-Persistenz, Services, Backup, Audit, Scope-Auswertung
- `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`

Die MCP-Zugangskarte wird dynamisch über `[CardRoute("mcp-accesses")]` auf `McpAccessCardViewModel` aufgelöst. `CardPage` rendert Ribbon, generische Kartenfelder, eingebettete Panels und Overlay-/Bestätigungsdialoge. Das ViewModel bettet `McpAccessExtrasPanel` ein; dieses enthält `McpRightsEditor` für Matrix, Filter und Approval-Grants.

## 3. Zentrale Bestandsaufnahme

Der Ist-Zustand erfüllt exakt die im Requirement beschriebene Ausgangslage: Zwei Persistenzmodelle laufen parallel.

### 3.1 Kartenfelder sind bereits pending

Die Kartenfelder `Name`, `Description`, `Level`, `ApprovalMode`, `ExpiresUtc` und `AllowedIpRanges` werden von `GenericCardPage` über `ValidateFieldValue` in `_pendingFieldValues` des `BaseCardViewModel` geschrieben. `McpAccessCardViewModel.SaveAsync` baut daraus einen `McpAccessUpdateRequest` und persistiert über `PUT api/mcp-accesses/{id}`. `ResetPendingAsync` verwirft nur diese Karten-Pendingwerte und baut die Karte aus dem zuletzt geladenen `McpAccessDetailDto` neu.

### 3.2 Matrix, Filter und Grants besitzen lokale Entwürfe, persistieren aber sofort

`McpRightsEditor` hält eigene private Drafts:

- `_draft` + `_dirty` für die Scope-Matrix,
- `_filterDrafts` je persistierter Scope-ID,
- `_grantDraft` + `_grantDirty`.

Diese Entwürfe sind dem Karten-ViewModel aktuell nicht bekannt. Der Editor rendert eigene Save-/Reset-Schaltflächen. Die Provider-Methoden `SaveScopesAsync`, `SaveScopeFiltersAsync` und `SaveApprovalGrantsAsync` rufen sofort die jeweiligen PUT-Endpunkte auf und laden danach die ganze Karte neu.

### 3.3 Das zentrale Pending-Bild ist unvollständig

`BaseCardViewModel.HasPendingChanges` ist nicht virtuell und zählt nur `_pendingFieldValues`. Dadurch sehen zentrales Save/Reset und die Ribbon-Enabled-Zustände Unterbereichsentwürfe nicht. `SetupCardViewModel` zeigt mit `public new bool HasPendingChanges` und `SaveAllAsync`/`ResetAll` ein vorhandenes Projekt-Muster für bereichsübergreifende Aggregation, aber keine direkt wiederverwendbare Draft-Infrastruktur.

### 3.4 Serverseitige Wahrheit ist bereits sauber getrennt

Die serverseitigen Services validieren F3-Matrix, Read-Implikation, grantbare Rechte, Duplikate, Besitz und Administration-Restriktionen. Sie erzeugen Audit-Deltas und ziehen nicht mehr abgedeckte Approval-Requests zurück. Diese fachliche Wahrheit muss nicht neu erfunden werden. Die UI-Umstellung betrifft primär Entwurfsverwaltung, Orchestrierung und Darstellung.

## 4. Wichtige technische Erkenntnisse für die Planung

### 4.1 Matrix- und Filterpersistenz sind strukturell gekoppelt

`PUT /{id}/scopes` ersetzt das gesamte Scope-Profil und legt Zeilen neu an; persistierte Scope-IDs können sich dadurch ändern. Gleichzeitig trägt `McpAccessScopeDto` die fünf Filter-CSVs bereits. Die separate Filter-API benötigt dagegen eine persistierte Scope-ID. Der aktuelle Editor umgeht Konflikte, indem Filter bei offener Matrix gesperrt werden. In einem gemeinsamen Pending-Zyklus muss diese Sperre oder eine ID-/Transportstrategie neu entschieden werden. Das konkretisiert die offenen Fragen 2, 4 und 7.

### 4.2 Sicherheitsbestätigungen sind bereits vorhanden, aber verteilt

Vorhandene Bestätigungen:

- Scope-Erweiterung: Warning in `SaveScopesAsync`
- Write-Grant: Warning in `SaveApprovalGrantsAsync`
- Administration-Write-Grant: Critical in `SaveApprovalGrantsAsync`
- Level-Downgrade: Warning in zentralem `SaveAsync`
- Wechsel nach `PreApproved` bei Book/Delete im resultierenden Profil: Critical in zentralem `SaveAsync`

Die `PreApproved`-Prüfung berücksichtigt aktuell Leveländerungen und das bisher geladene effektive Profil, aber keine pending Matrixentwürfe. Für die Zielarchitektur müssen alle Bestätigungen auf den resultierenden Gesamtentwurf angewendet und zentral orchestriert werden.

### 4.3 Sichtbarkeit/Editierbarkeit nutzt nur den persistierten Zustand

- Matrix editierbar nur bei `Provider.IsIndividualLevel` aus dem geladenen Access.
- Grantbereich sichtbar nur bei geladenem `access.ApprovalMode == Granular`.
- Pending-Level- oder ApprovalMode-Änderungen wirken deshalb vor dem Speichern nicht auf Unterbereiche.

Ob das so bleiben soll oder der Entwurfszustand die Editierbarkeit vorab verändert, ist offene Frage 5.

### 4.4 `StartIndividualEditAsync` ist ein bewusst inkonsistenter, aber geforderter Sonderfall

Der Button „Von Vorlage anpassen“ persistiert sofort den Levelwechsel nach `Individuell`, übernimmt offene Kartenfeld-Pendingwerte in denselben Update-Request, seedet das Profil und löscht danach die Karten-Pendingwerte. Das Requirement behält genau diesen Sonderfall bei. Offen ist nur der Umgang mit gleichzeitig offenen Matrix-/Filter-/Grant-Entwürfen.

### 4.5 Es gibt kein generisches Dirty-Badge-System

Derzeit existieren nur einfache Text-Hinweise im Rechte-Editor (`Mcp_Matrix_Dirty`, `Mcp_Filters_PendingMatrix`). Eine wiederverwendbare Badge-Komponente oder ein kartentypübergreifender Dirty-Indikator wurde nicht gefunden. Bereichsbadges für Karte, Matrix, Filter und Grants müssen daher neu gestaltet und lokalisiert werden.

### 4.6 Beobachtete Inkonsistenz bei synthetischen Scope-IDs

`McpAccessScopeDto.Id` dokumentiert `Guid.Empty` für abgeleitete Standard-Level-Scopes. Die Runtime erzeugt synthetische Standard-Scopes jedoch als neue Entities; `Entity.Id` ist standardmäßig bereits `Guid.NewGuid()`. Dadurch kann die Unterscheidung persistiert/nicht persistiert über `Id != Guid.Empty` gefährdet sein. Das ist nicht Kern des Requirements, aber wegen der filterbaren Zeilen und der geplanten Pending-Umstellung als Prüfpunkt zu berücksichtigen.

### 4.7 Save-Enabled ist bei MCP aktuell nicht pending-gekoppelt

Die MCP-Ribbon-Save-Aktion ist nur bei fehlendem Access disabled, nicht bei fehlenden Pending-Änderungen. Reset dagegen ist an `HasPendingChanges` gekoppelt. Das Requirement verlangt ausdrücklich, dass Enabled-Zustände von Save und Reset den Gesamt-Pending-Stand abbilden; diese Stelle ist daher sicher Teil der Umstellung.

## 5. Daten- und API-Verträge in Kürze

Vier separate Schreibverträge existieren:

| Bereich | API | Payload | Ersetzungssemantik |
|---|---|---|---|
| Kartenfelder | `PUT api/mcp-accesses/{id}` | `McpAccessUpdateRequest` | alle Stammdaten/Level/ApprovalMode/Ablauf/IP |
| Matrix | `PUT api/mcp-accesses/{id}/scopes` | `McpScopeSetRequest` | gesamtes Scope-Profil |
| Filter | `PUT api/mcp-accesses/{id}/filters/{scopeId}` | `McpFilterSetRequest` | alle 5 Dimensionen einer Scope-Zeile |
| Grants | `PUT api/mcp-accesses/{id}/approval-grants` | `McpApprovalGrantSetRequest` | gesamtes Grant-Profil |

Es gibt keine kombinierte Server-API. Ob sequenzielle Orchestrierung oder ein neuer transaktionaler Endpoint gewählt wird, ist weiterhin offen.

## 6. Persistenz, Backup und Migrationen

Die persistenten Entitäten sind `McpAccess`, `McpAccessScope` und `McpAccessApprovalGrant`. EF-Core-Mapping und Backup-Export/-Import sind bereits vorhanden. Das Requirement sieht voraussichtlich keine neuen persistenten Felder oder Entitäten vor; damit sind keine Migration und keine Backup-Erweiterung zu erwarten. Falls eine kombinierte API ergänzt wird, wäre das ebenfalls nur ein Transport-/Service-Concern, solange keine neuen persistenten Daten entstehen.

## 7. Baseline-Testzustand

Die vollständigen Details stehen in [inventory/tests.md](inventory/tests.md); Rohlogs und TRX-Dateien liegen unter `inventory/test-results/`.

| Suite | Ergebnis vor Implementierung |
|---|---|
| Build/Restore | Restore Exit 0, Builds Exit 0; nur bestehende Warnungen NU1510 und eine xUnit2029-Warnung |
| `FinanceManager.Tests` | **2818/2818 erfolgreich**, 0 fehlgeschlagen, 0 übersprungen, Exit 0 |
| `FinanceManager.Tests.Integration` | **203/203 erfolgreich**, 0 fehlgeschlagen, 0 übersprungen, Exit 0 |
| `FinanceManager.Tests.E2E` | **252/252 erfolgreich**, 0 fehlgeschlagen, 0 übersprungen, Exit 0, Dauer ca. 24 min 50 s |

## 8. Relevanter Testbestand und notwendige Anpassungen

Besonders relevante vorhandene Tests:

- `McpAccessCardViewModelTests`: Bestätigungen, Seeding beim Wechsel nach Individuell, Ribbon-Reset, bisheriges Reset-Verhalten.
- `CardResetRibbonConsistencyTests`: einheitliche Platzierung/Form der Reset-Aktion inklusive MCP.
- `McpAccessServiceTests`: serverseitige Validierung, Audit, Owner-Isolation, Admin-Regeln, Grants, Withdrawal-Nebenwirkungen.
- `CardResetPlaywrightTests.McpAccessCard_Reset_KeepsScopes`: dokumentiert den alten Sofortpersistenz-Sonderfall.

Mindestens zwei vorhandene Tests dokumentieren ausdrücklich das alte Verhalten und müssen fachlich angepasst oder ersetzt werden:

1. `Reset_DoesNotTouchScopesFiltersOrGrants` in `McpAccessCardViewModelTests`.
2. `McpAccessCard_Reset_KeepsScopes` in `CardResetPlaywrightTests` (zumindest Kommentar/Erwartung und Erweiterung um lokale Entwürfe).

Neu abzusichern sind insbesondere:

- Gesamt-`HasPendingChanges` über Karte, Matrix, Filter und Grants,
- zentrales Reset aller ungespeicherten Entwürfe,
- Save-Orchestrierung und API-Reihenfolge oder kombinierte API,
- Teilerfolg-/Fehlerzustände,
- Bestätigungsreihenfolge und Abbruchverhalten,
- PreApproved-Prüfung gegen pending Matrixdaten,
- Sichtbarkeit/Editierbarkeit bei pending Level-/ApprovalMode-Änderungen,
- Entfernen der Sektions-Speichern/Zurücksetzen-Buttons,
- Dirty-Badges je Bereich,
- unverändertes Sonderverhalten von `StartIndividualEditAsync`.

## 9. Offene Entscheidungen aus dem Requirement

Die Bestandsaufnahme bestätigt, dass alle sieben offenen Fragen weiterhin implementierungsrelevant sind:

1. Sequenzielle Nutzung bestehender Endpunkte oder neue kombinierte Server-API; ggf. Transaktionalität.
2. Verbindliche Teilerfolg-Semantik, Reihenfolge, Reload- und Fehlerdarstellung.
3. Reihenfolge/Bündelung mehrerer Bestätigungsdialoge und Abbruchsemantik.
4. Filterbearbeitung für neu ausgewählte, noch nicht persistierte Scope-Zeilen.
5. Wirkung pending Level-/ApprovalMode-Änderungen auf Editierbarkeit und Sichtbarkeit der Unterbereiche.
6. Umgang von `StartIndividualEditAsync` mit offenen Matrix-/Filter-/Grant-Entwürfen.
7. Filtertransport über separate `Mcp_SetFiltersAsync`-Aufrufe, `Mcp_SetScopesAsync`-Zeilen oder eine kombinierte API.

Zusätzlich sollte die oben beschriebene ID-Problematik synthetischer Standard-Scopes als technischer Prüfpunkt in die Planung aufgenommen werden.

## 10. Dateien mit höchstem Änderungsrisiko

Voraussichtlich zentrale Implementierungsdateien:

- `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`
- `FinanceManager.Web/Components/Shared/McpRightsEditor.razor`
- `FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Tests/ViewModels/McpAccessCardViewModelTests.cs`
- `FinanceManager.Tests.E2E/Tests/Cards/CardResetPlaywrightTests.cs`

Nur bei Entscheidung für eine kombinierte API zusätzlich:

- `FinanceManager.Shared/Dtos/Mcp/McpAccessDtos.cs` oder neue DTO-Datei
- `FinanceManager.Shared/IApiClient.cs`
- `FinanceManager.Shared/ApiClient.Mcp.cs`
- `FinanceManager.Web/Controllers/McpAccessesController.cs`
- `FinanceManager.Application/Mcp/IMcpAccessService.cs`
- `FinanceManager.Infrastructure/Mcp/McpAccessService.cs`
- entsprechende Server-/Integrationstests
