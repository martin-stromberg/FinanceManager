# Interfaces und API-Verträge – MCP-Zugangskarte

## 1. HTTP-API: `McpAccessesController`

`FinanceManager.Web/Controllers/McpAccessesController.cs` ist mit `[Route("api/mcp-accesses")]` und JWT-Authentication versehen (`:20-24`). Alle Operationen sind besitzerbezogen; fremde IDs verhalten sich wie nicht vorhandene IDs.

### Verwaltungsendpunkte

| Methode/Route | Signatur im Controller | Erfolg | Fehler/NotFound | Aktueller Client |
|---|---|---:|---:|---|
| `GET api/mcp-accesses/status` | `GetStatusAsync` (`:77`) | 200 `McpStatusDto` | Error-Mapping | `Mcp_GetStatusAsync` |
| `GET api/mcp-accesses` | `ListAsync` (`:95`) | 200 Liste | Error-Mapping | `Mcp_ListAccessesAsync` |
| `GET api/mcp-accesses/{id}` | `GetAsync` (`:110`) | 200 `McpAccessDetailDto` | 404 | `Mcp_GetAccessAsync` |
| `POST api/mcp-accesses` | `CreateAsync` (`:129`) | 201 `McpAccessCreatedDto` | 400 Validation | `Mcp_CreateAccessAsync` |
| `PUT api/mcp-accesses/{id}` | `UpdateAsync` (`:153`) | 204 | 404/400 | `Mcp_UpdateAccessAsync` |
| `PUT api/mcp-accesses/{id}/scopes` | `SetScopesAsync` (`:176`) | 204 | 404/400 | `Mcp_SetScopesAsync` |
| `PUT api/mcp-accesses/{id}/approval-grants` | `SetApprovalGrantsAsync` (`:200`) | 204 | 404/400 | `Mcp_SetApprovalGrantsAsync` |
| `PUT api/mcp-accesses/{id}/filters/{scopeId}` | `SetFiltersAsync` (`:220`) | 204 | 404/400 | `Mcp_SetFiltersAsync` |
| `POST api/mcp-accesses/{id}/activate` | `ActivateAsync` (`:238`) | 204 | 404 | `Mcp_ActivateAccessAsync` |
| `POST api/mcp-accesses/{id}/deactivate` | `DeactivateAsync` (`:250`) | 204 | 404 | `Mcp_DeactivateAccessAsync` |
| `POST api/mcp-accesses/{id}/rotate-token` | `RotateTokenAsync` (`:274`) | 200 `McpAccessRotatedDto` | 404 | `Mcp_RotateTokenAsync` |
| `DELETE api/mcp-accesses/{id}` | `RevokeAsync` (`:294`) | 204 | 404 | `Mcp_RevokeAccessAsync` |
| `GET api/mcp-accesses/levels` | `GetLevelsAsync` (`:309`) | 200 `McpAccessLevelDto[]` | Error-Mapping | `Mcp_GetLevelsAsync` |
| `GET api/mcp-accesses/options` | `GetOptionsAsync` (`:321`) | 200 `McpAccessOptionsDto` | Error-Mapping | `Mcp_GetOptionsAsync` |

Die Fehlerbehandlung bildet `DomainValidationException` und `ArgumentException` als 400 mit API-Error-Payload ab; unerwartete Fehler werden als 500 protokolliert (`McpAccessesController.cs:54-66`).

### Relevanz für die Zielumstellung

Es gibt aktuell keinen kombinierten Update-Endpoint für Kartenfelder + Scopes + Filter + Grants. Die zulässigen Varianten sind daher:

1. sequenzielle Nutzung der vorhandenen Endpunkte aus dem ViewModel, oder
2. neuer kombinierter Request/Response-DTO plus Server-Endpunkt.

Bei Variante 1 bleiben `IApiClient`, Controller und Service-Verträge unverändert. Bei Variante 2 wären `IApiClient`, `McpAccessesController`, `IMcpAccessService`/Implementierung und neue DTOs zu erweitern; zusätzlich wäre die Transaktionssemantik zu definieren.

## 2. Application-Service: `IMcpAccessService`

`FinanceManager.Application/Mcp/IMcpAccessService.cs` definiert den serverseitigen Verwaltungscontract (`:11-159`).

Für diese Aufgabe zentral:

```csharp
Task<McpAccessDetailDto?> GetAsync(Guid ownerUserId, Guid id, CancellationToken ct);
Task<bool> UpdateAsync(Guid ownerUserId, Guid id, McpAccessUpdateRequest request, CancellationToken ct);
Task<bool> SetScopesAsync(Guid ownerUserId, Guid id, McpScopeSetRequest request, CancellationToken ct);
Task<bool> SetFiltersAsync(Guid ownerUserId, Guid id, Guid scopeId, McpFilterSetRequest request, CancellationToken ct);
Task<bool> SetApprovalGrantsAsync(Guid ownerUserId, Guid id, McpApprovalGrantSetRequest request, CancellationToken ct);
```

Wichtige Contract-Notizen:

- `UpdateAsync` (`:46-54`) umfasst nur Stammdaten, Level, ApprovalMode, Ablauf und IP-Bindung.
- `SetScopesAsync` (`:56-68`) ersetzt das gesamte individuelle Scope-Profil und validiert gegen F3.
- `SetFiltersAsync` (`:70-79`) ersetzt die Filter **einer bereits persistierten Scope-Zeile**.
- `SetApprovalGrantsAsync` (`:81-99`) ersetzt das gesamte Grant-Profil; entfernte Grants ziehen offene vorab genehmigte Requests zurück.
- `GetLevelsAsync`/`GetOptionsAsync` (`:139-158`) liefern die serverseitige Rechte-Wahrheit für die UI.

Nebenwirkungen der Implementierung sind in `logic.md` dokumentiert: Audit-Deltas, sofortige Wirksamkeit und Withdrawal nicht mehr abgedeckter Approval-Requests.

## 3. Client-Interface: `IApiClient`

`FinanceManager.Shared/IApiClient.cs:1728-1818` und `:1937-1941` enthalten die MCP-Access-Methoden.

Zentrale Signaturen:

```csharp
Task<McpStatusDto> Mcp_GetStatusAsync(CancellationToken ct = default);
Task<McpAccessDetailDto?> Mcp_GetAccessAsync(Guid id, CancellationToken ct = default);
Task<bool> Mcp_UpdateAccessAsync(Guid id, McpAccessUpdateRequest request, CancellationToken ct = default);
Task<bool> Mcp_SetScopesAsync(Guid id, McpScopeSetRequest request, CancellationToken ct = default);
Task<bool> Mcp_SetFiltersAsync(Guid id, Guid scopeId, McpFilterSetRequest request, CancellationToken ct = default);
Task<bool> Mcp_SetApprovalGrantsAsync(Guid id, McpApprovalGrantSetRequest request, CancellationToken ct = default);
Task<bool> Mcp_ActivateAccessAsync(Guid id, CancellationToken ct = default);
Task<bool> Mcp_DeactivateAccessAsync(Guid id, CancellationToken ct = default);
Task<McpAccessRotatedDto?> Mcp_RotateTokenAsync(Guid id, CancellationToken ct = default);
Task<bool> Mcp_RevokeAccessAsync(Guid id, string? reason = null, CancellationToken ct = default);
Task<IReadOnlyList<McpAccessLevelDto>> Mcp_GetLevelsAsync(CancellationToken ct = default);
Task<McpAccessOptionsDto?> Mcp_GetOptionsAsync(CancellationToken ct = default);
Task<McpAccessUsageDto?> Mcp_GetAccessUsageAsync(Guid accessId, int recent = 10, CancellationToken ct = default);
Task<McpAccessMonitoringDto?> Mcp_GetAccessMonitoringAsync(Guid accessId, CancellationToken ct = default);
```

Implementierung (`FinanceManager.Shared/ApiClient.Mcp.cs`):

- `Mcp_UpdateAccessAsync` (`:72-78`), `Mcp_SetScopesAsync` (`:87-93`), `Mcp_SetApprovalGrantsAsync` (`:103-109`) und `Mcp_SetFiltersAsync` (`:119-125`) geben bei HTTP 404 `false` zurück.
- Andere Fehler gehen über `EnsureSuccessOrSetErrorAsync` und setzen `LastErrorCode`/`LastError`.
- Die Methoden liefern bei erfolgreichem 204 einfach `true`; es gibt keine Detailinformation, welcher Teil einer späteren Gesamtspeicherung bereits erfolgt ist.

Das ist für die Teilerfolgfrage relevant: Bei sequenzieller Ausführung kann das ViewModel nur anhand des Schritts wissen, welcher Aufruf fehlgeschlagen ist; bereits erfolgreiche vorherige Schritte sind dann serverseitig persistiert.

## 4. Rechte-Laufzeitinterface: `IMcpScopeEvaluator`

`FinanceManager.Application/Mcp/IMcpScopeEvaluator.cs:76-110`:

```csharp
Task<IReadOnlyList<McpAccessScope>> GetEffectiveScopesAsync(McpAccess access, CancellationToken ct);
Task<bool> IsAllowedAsync(McpAccess access, McpDataType dataType, McpRightKind right, CancellationToken ct);
Task<McpAccessVerdict> CheckRecordAccessAsync(McpAccess access, McpDataType dataType, McpRightKind right, McpRecordContext record, CancellationToken ct);
```

Für die Kartenansicht ist vor allem `GetEffectiveScopesAsync` relevant, weil `McpAccessService.GetAsync` damit `EffectiveScopes` erzeugt (`McpAccessService.cs:78-89`). Die UI soll keine eigene Berechtigungslogik duplizieren; sie kann aber lokale Entwürfe als reine Anzeige-/Transportdaten halten.

## 5. UI-Basisschnittstellen

### 5.1 `BaseCardViewModel<TKeyValue>`

Relevante Member (`FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`):

- `CardRecord` (`:66-69`)
- `_pendingFieldValues` / `PendingFieldValues` (`:77-94`)
- `HasPendingChanges` (`:96-99`)
- `ValidateFieldValue(CardField, object?)` (`:106-116`)
- `ValidateLookupField(CardField, LookupItem?)` (`:118-135`)
- `ClearPendingChanges()` (`:137-141`)
- `ApplyPendingValues(CardRecord)` (`:174-225`)
- `SaveAsync()` parameterlose Basismethode (`:50-56`)

Hinweis: `McpAccessCardViewModel` definiert zusätzlich `SaveAsync(CancellationToken)`. Die Ribbon-Aktion ruft diese overload direkt (`McpAccessCardViewModel.cs:746-748`).

### 5.2 `BaseViewModel` / Ribbon / Events

`BaseViewModel` stellt bereit:

- `StateChanged` und `RaiseStateChanged` (`FinanceManager.Web/ViewModels/Common/BaseViewModel.cs:192`, `:275-278`)
- `ConfirmationService` Lazy-Resolution (`:155-164`)
- `GetRibbonRegisters` inklusive Aggregation aktiver Child-ViewModels (`:688-704`)
- `GetEmbeddedPanelSpecs` als virtuelle Panel-Schnittstelle (`:317` im grep-Kontext)

`McpAccessCardViewModel` nutzt `GetEmbeddedPanelSpecs`, um `McpAccessExtrasPanel` nach der Karte einzubetten (`McpAccessCardViewModel.cs:653-665`).

### 5.3 Ribbon-Modelle

`UiRibbonAction` trägt u. a. `Id`, `Label`, `IconSvg`, `Size`, `Disabled`, `Tooltip`, `Callback` und `MobileShortcut`. Die konkrete MCP-Karte definiert ihre Ribbon-Gruppen in `McpAccessCardViewModel.cs:734-788` und folgt der AGENT.md-Gruppierung: Navigation Sort 0, Manage Sort 10.

### 5.4 Confirmation-Service

`FinanceManager.Web/Services/IConfirmationService.cs`:

```csharp
event EventHandler<ConfirmationRequest>? OnShow;
event EventHandler? OnChanged;
ConfirmationRequest? CurrentRequest { get; }
Task<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken ct = default);
void SetResult(bool confirmed);
void Cancel();
Task InvalidateCacheAsync();
```

`ConfirmationRequest` (`FinanceManager.Web/Services/ConfirmationRequest.cs`) enthält:

- `TitleResourceKey`
- `MessageResourceKey`
- optional `ContextId`
- `Severity` (`Default`, `Warning`, `Critical`)
- optionalen Confirm-Button-Key
- optionale `MessageArgs`

Die aktuelle Implementierung wird von allen sicherheitsrelevanten MCP-Aktionen verwendet. Für die Zielarchitektur ist keine neue Interface-Art nötig; neu ist nur die zentrale Orchestrierung mehrerer potenzieller Dialoge in einem Speichervorgang.

## 6. Komponentenverträge im MCP-UI

### `McpAccessExtrasPanel.razor`

Parameter:

```csharp
[Parameter] public McpAccessCardViewModel? Provider { get; set; }
```

Das Panel abonniert `Provider.StateChanged` (`McpAccessExtrasPanel.razor:208-224`) und ruft direkt die Provider-Methoden für Rotate/Activate/Deactivate/Revoke (`:226-229`).

### `McpRightsEditor.razor`

Parameter:

```csharp
[Parameter] public McpAccessCardViewModel? Provider { get; set; }
```

Der Editor abonniert `Provider.StateChanged` und reseedet bei Access-Änderungen (`McpRightsEditor.razor:307-329`). Es gibt aktuell **kein eigenes Interface** zwischen Editor und ViewModel für Draft-/Dirty-Zustand. Die Komponente liest `Provider.Access`, `Provider.Options` und `Provider.IsIndividualLevel` direkt und ruft öffentliche Save-Methoden des Providers auf.

Für die Umstellung ist das die zentrale Integrationsstelle: Entweder werden Entwürfe in das ViewModel verlagert oder der Editor erhält eine explizite Schnittstelle, über die das ViewModel Dirty-Status, Entwürfe, Reset und Save-Orchestrierung steuert.

## 7. API-DTO-Transport der vier editierbaren Bereiche

| Bereich | Aktueller Transport | Vollständiger Ersatz? |
|---|---|---|
| Kartenfelder | `McpAccessUpdateRequest` via `PUT /{id}` | ja, alle Stammdaten werden immer gesendet |
| Scope-Matrix | `McpScopeSetRequest` via `PUT /{id}/scopes` | ja, gesamtes Profil |
| Filter | `McpFilterSetRequest` via `PUT /{id}/filters/{scopeId}` | ja, alle 5 Dimensionen einer Zeile |
| Approval-Grants | `McpApprovalGrantSetRequest` via `PUT /{id}/approval-grants` | ja, gesamtes Profil |

Wichtig: Die Matrix-Speicherung überträgt Filter-CSVs bereits innerhalb der `McpAccessScopeDto`-Zeilen. `BuildScopeRows` erhält deshalb Filter bestehender Tupel (`McpRightsEditor.razor:413-434`). Die separate Filter-API existiert trotzdem pro persistierter Scope-ID. Offene Frage 7 des Requirements betrifft genau diesen doppelten Transportweg.
