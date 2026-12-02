# Datenmodelle und DTOs – MCP-Zugangskarte

Stand der Bestandsaufnahme: Branch `task/issue-617-e12b1270016e4b34a6c811a874ff3138-ki-zugangsansicht-persistenzve`, Commit `00a9c5e27ccbcc9071493690aadb974a93bb65ad`.

## 1. Persistente Domain-Entitäten

### 1.1 `McpAccess` (`FinanceManager.Domain/Mcp/McpAccess.cs`)

`McpAccess` ist Aggregate Root (`McpAccess.cs:14`) und besitzt folgende persistierte Kerndaten:

| Bereich | Member | Bedeutung / Regeln |
|---|---|---|
| Besitz | `OwnerUserId` (`:61`) | Pflichtbesitzer; alle Service-Abfragen filtern darauf. |
| Stammdaten | `Name` (`:66`), `Description` (`:71`) | `Name` ist nicht leer und je Besitzer eindeutig. |
| Token | `AccessKeyHint` (`:77`), `TokenHash` (`:83`) | Geheimhaltung; werden nicht im Backup exportiert. |
| Rechte-/Freigabekonfiguration | `Level` (`:88`), `ApprovalMode` (`:93`) | Enums als `short` persistiert. |
| Lebenszyklus | `Status` (`:98`), `ExpiresUtc` (`:103`), `LastUsedUtc` (`:113`), `TokenIssuedUtc` (`:118`), `RevokedUtc` (`:123`), `RevocationReason` (`:128`) | Ablauf ist berechnet, kein eigener Status. |
| Netzwerkbegrenzung | `AllowedIpRanges` (`:108`) | Optionale CSV-/CIDR-Bindung. |
| Unterentitäten | `Scopes` (`:135`), `ApprovalGrants` (`:143`) | Scope-Zeilen nur bei `Individuell` materiell; Grants bleiben auch bei Moduswechseln erhalten. |

Relevante Methoden:

- `Update(...)` (`McpAccess.cs:168-186`) ändert Name, Beschreibung, Level, Approval-Modus, Ablauf und IP-Bindung. Beim Wechsel weg von `Individuell` werden persistierte Scope-Zeilen entfernt (`:181-184`).
- `RotateToken(...)` (`:197-206`) ersetzt Tokenmaterial, aktiviert den Zugang wieder und löscht Revocationsdaten.
- `Activate()`/`Deactivate()` (`:213-235`) ändern den Status; ein revoked Zugang kann nicht reaktiviert werden.
- `Revoke(...)` (`:243-249`) ist terminal.
- `ReplaceIndividualScopes(...)` (`:282-306`) ersetzt persistierte Scopes und erzwingt Zugehörigkeit zumselben Access/Besitzer; zusätzlich wirft es bei nicht-individuellem Level.
- `ReplaceApprovalGrants(...)` (`:318-338`) ersetzt Grants mit referenzieller Zugehörigkeitsprüfung; fachliche Validierung liegt im Service.

Backup:

- `McpAccessBackupDto` (`:362-376`) enthält Konfigurationsdaten, aber kein Tokenmaterial.
- `ToBackupDto()` (`:383-398`) exportiert den Status immer als `Revoked`.
- `AssignBackupDto()` (`:407-421`) rekonstruiert den Zugang immer als revoked; Reaktivierung nur über Rotation.

### 1.2 `McpAccessScope` (`FinanceManager.Domain/Mcp/McpAccessScope.cs`)

Eine Scope-Zeile ist ein Tupel aus Datentyp, Rechteart und fünf optionalen Filterdimensionen (`McpAccessScope.cs:3-15`).

Persistierte Member:

- `McpAccessId` (`:59`), `OwnerUserId` (`:69`)
- `DataType` (`:74`), `Right` (`:79`)
- `AccountTypesCsv` (`:84`)
- `ContactCategoryIdsCsv` (`:89`)
- `SecurityCategoryIdsCsv` (`:94`)
- `SavingsPlanCategoryIdsCsv` (`:99`)
- `AttachmentCategoryIdsCsv` (`:104`)

Filtersemantik (XML-Dokumentation `:9-14`):

- `null`/leer = keine Einschränkung.
- gesetzte CSV = positive Whitelist.
- unklassifizierte Datensätze werden von Whitelists nicht getroffen.
- Dimensionen innerhalb einer Zeile sind UND-verknüpft.
- mehrere Zeilen auf demselben `(DataType, Right)` sind ODER-verknüpft.

`SetFilters(...)` (`:114-126`) ersetzt alle fünf Dimensionen und toucht die Entität. Backup ist vollständig über `McpAccessScopeBackupDto`, `ToBackupDto()` und `AssignBackupDto()` abgedeckt (`:145-196`); Besitzreferenzen werden beim Restore bewusst nicht aus dem DTO übernommen.

### 1.3 `McpAccessApprovalGrant` (`FinanceManager.Domain/Mcp/McpAccessApprovalGrant.cs`)

Grant-Zeilen speichern `(DataType, Right)` je Access (`McpAccessApprovalGrant.cs:36-67`). Sie werden nur vom Modus `Granular` fachlich ausgewertet, bleiben aber auch bei anderen Modi persistiert.

Fachliche Grenzen:

- Grantbar sind nur `Read`, `Complete`, `Modify`, `Create` (`IsGrantableRight`, `:80-82`).
- `Suggest`, `Book`, `Delete` sind nicht grantbar (`:10-19`, `:69-82`).
- Administration-Grants sind nur für Besitzer mit Admin-Rolle zulässig; die harte Prüfung erfolgt im Service.
- Backup erfolgt über `McpAccessApprovalGrantBackupDto`, `ToBackupDto()` und `AssignBackupDto()` (`:95-125`).

## 2. EF-Core-Persistenz

`AppDbContext` enthält die DbSets:

- `McpAccesses` (`FinanceManager.Infrastructure/AppDbContext.cs:367-373`)
- `McpAccessScopes` (`:377-383`)
- `McpAccessApprovalGrants` (`:387-393`)

Mapping (`AppDbContext.cs:935-984`):

- `McpAccess`:
  - eindeutiger Index auf `AccessKeyHint`
  - eindeutiger Index auf `(OwnerUserId, Name)`
  - Index auf `(OwnerUserId, Status)` und `ExpiresUtc`
  - Enum-Konversionen als `short`
  - `Name` max. 100, `Description` max. 500, `AllowedIpRanges` max. 500
  - Cascade delete für `Scopes` und `ApprovalGrants`
- `McpAccessScope`:
  - nicht eindeutiger Index auf `(McpAccessId, DataType, Right)`; mehrere Zeilen desselben Tupels mit unterschiedlichen Filtern sind daher technisch möglich
  - Index auf `OwnerUserId`
- `McpAccessApprovalGrant`:
  - eindeutiger Index auf `(McpAccessId, DataType, Right)`

Für diese Bestandsaufnahme ist wichtig: Die Aufgabe verlangt voraussichtlich keine neue persistente Entität und keine neuen persistenten Felder. Damit sind keine EF-Migration und keine Backup-Erweiterung zu erwarten.

## 3. Backup/Restore

`BackupService.BuildBackupDataAsync` exportiert bereits:

- MCP-Zugänge (`FinanceManager.Infrastructure/Backups/BackupService.cs:733-739`)
- Scope-Zeilen (`:741-744`)
- Approval-Grants (`:746-750`)

Die Sektionen sind bewusst optionale Backup-Teile (`:823-829`), damit alte Backups ohne MCP-Daten lesbar bleiben. Die bestehende Backup-Vollständigkeit erfüllt die AGENT.md-Regel; die geplante UI-Pending-Umstellung berührt diesen Bereich nicht.

## 4. Shared DTOs (`FinanceManager.Shared/Dtos/Mcp/McpAccessDtos.cs`)

### Zentrale Transportmodelle

| DTO | Zeilen | Zweck |
|---|---:|---|
| `McpAccessListItemDto` | `:21-33` | Listenansicht |
| `McpAccessScopeDto` | `:48-56` | Scope-Tupel inklusive fünf Filter-CSVs |
| `McpAccessApprovalGrantDto` | `:68-71` | Grant-Tupel |
| `McpAccessDetailDto` | `:95-112` | Karten-Detaillierung inklusive `EffectiveScopes` und `ApprovalGrants` |
| `McpAccessCreateRequest` | `:125-132` | Anlage, inklusive optionaler Scopes |
| `McpAccessUpdateRequest` | `:144-150` | nur Stammdaten/Level/ApprovalMode/Ablauf/IP-Bindung |
| `McpAccessCreatedDto` | `:158` | Access + einmaliger Klartext-Token |
| `McpAccessRotatedDto` | `:167` | Rotation + einmaliger Klartext-Token |
| `McpScopeSetRequest` | `:174` | vollständiger Ersatz des Scope-Profils |
| `McpApprovalGrantSetRequest` | `:182` | vollständiger Ersatz des Grant-Profils |
| `McpFilterSetRequest` | `:193-198` | vollständiger Ersatz der Filter einer Scope-Zeile |
| `McpAccessRevokeRequest` | `:205` | optionaler Widerrufsgrund |
| `McpAccessLevelDto` | `:215` | serverseitige Leveldefinition + Default-Profil |
| `McpCategoryOptionDto` | `:223` | Filterauswahlwerte |
| `McpDataTypeOptionDto` | `:232` | erlaubte Rechte je Datentyp |
| `McpAccessOptionsDto` | `:248-256` | Matrix, Filterdimensionen, Kategorien, TLS-Flag |

### Wichtige DTO-Semantik für die Pending-Umstellung

- `McpAccessDetailDto.EffectiveScopes` ist bereits das effektive Profil: bei Standardstufen serverseitig abgeleitet, bei `Individuell` persistiert (`McpAccessService.cs:78-89`, `McpScopeEvaluator.cs:31-58`).
- `McpAccessScopeDto.Id` soll laut Kommentar für abgeleitete, nicht persistierte Tupel `Guid.Empty` sein (`McpAccessDtos.cs:35-40`). Die UI nutzt genau diese Unterscheidung, um filterbare persistierte Zeilen zu erkennen (`McpRightsEditor.razor:218`, `:537`).
- `McpAccessUpdateRequest` hat keine Scope-, Filter- oder Grant-Daten. Ein gemeinsames Speichern muss daher entweder sequenziell mehrere Endpunkte nutzen oder ein neues kombiniertes DTO/API einführen.

### Beobachtete Inkonsistenz bei abgeleiteten Scope-IDs

`McpScopeEvaluator.GetEffectiveScopesAsync` erzeugt Standard-Level-Scopes als neue `McpAccessScope`-Entities (`McpScopeEvaluator.cs:34-43`). `Entity.Id` ist standardmäßig bereits mit `Guid.NewGuid()` vorbelegt (`FinanceManager.Domain/Entity.cs:14`). Dadurch erhalten abgeleitete Standard-Scopes entgegen der DTO-Dokumentation keine `Guid.Empty`-ID. `ToDetail` bildet die IDs unverändert ab (`McpAccessService.cs:752-761`).

Das ist für die Bestandsaufnahme relevant, weil `McpRightsEditor` filterbare Zeilen an `Id != Guid.Empty` erkennt. Ob dieser Ist-Zustand in der Praxis sichtbare falsche Filterbereiche für Standardstufen erzeugt, sollte bei der Umsetzung geprüft werden; er ist aber keine vom Requirement geforderte Neuerung.

## 5. Serverseitige Rechte-Wahrheit

`McpScopeMatrix` und `McpLevelProfiles` liegen gemeinsam in `FinanceManager.Application/Mcp/McpScopeMatrix.cs`.

### `McpScopeMatrix`

- `McpScopeMatrix.IsValidCombination` (`:40-63`) definiert die normative F3-Matrix.
- `Read` und `Suggest` existieren für alle Datentypen.
- `Complete`/`Modify`/`Create` gelten nicht für `Postings`, `AccountTypes`, `StatementImports`.
- `Book` existiert nur auf `StatementDrafts`.
- `Delete` gilt für alle Typen außer `AccountTypes` und `StatementImports`.
- `Administration` erlaubt nur `Read`, `Modify`, `Create`.
- `RightsFor` (`:70-71`) liefert die Spalten der UI-Matrix; `AllValidTuples` (`:77-80`) materialisiert die Matrix.

### `McpLevelProfiles`

`McpLevelProfiles.GetDefaultScopes` (`:113-153`) definiert die Standardprofile:

- `Analyse`: `Read` auf allen Datentypen.
- `Assistent`: `Read` + `Suggest` auf allen Datentypen.
- `Sachbearbeiter`: wie Assistent plus `Complete`/`Modify`/`Create` für `StatementDrafts`, `Contacts`, `ContactCategories`.
- `Buchhalter`: alle validen F3-Tupel.
- `Individuell`: kein Defaultprofil; persistierte Scopes werden verwendet.
- Administration-Tupel werden für Nicht-Admins entfernt (`:148-151`).

Die UI lädt diese Regeln über `levels`/`options` und soll sie nicht duplizieren (`McpScopeMatrix.cs:13-18`).

## 6. Effektives Profil und Filterevaluierung

`IMcpScopeEvaluator` beschreibt die fachliche Laufzeitwahrheit (`FinanceManager.Application/Mcp/IMcpScopeEvaluator.cs:68-110`):

- `GetEffectiveScopesAsync` löst Standardprofile oder persistierte individuelle Zeilen auf.
- `IsAllowedAsync` prüft nur das Tupel.
- `CheckRecordAccessAsync` berücksichtigt Eigentümerableitung, Shares, Tupel und Filter.

Die EF-Implementierung (`FinanceManager.Infrastructure/Mcp/McpScopeEvaluator.cs:31-58`) gibt bei Standardstufen filterlose synthetische Zeilen zurück und lädt bei `Individuell` die persistierten Zeilen. Persistierte Administration-Zeilen werden nach einem Admin-Verlust zusätzlich zur Laufzeit aus dem effektiven Profil entfernt (`:50-56`).
