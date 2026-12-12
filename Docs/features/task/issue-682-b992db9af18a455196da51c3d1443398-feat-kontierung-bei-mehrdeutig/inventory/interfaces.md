# Interfaces und API-Verträge – Kontakt-Mehrdeutigkeit

Die Anforderung berührt keine bestehende öffentliche Schnittstelle zwingend in ihrer Signatur, wenn Kandidaten als rückwärtskompatibles Zusatzfeld im Detail-DTO transportiert werden. Persistenz oder ein separater Endpunkt hätten dagegen weitere Vertragsauswirkungen.

## Application-Interfaces

### `IStatementDraftService`
Datei: `FinanceManager.Application/Statements/IStatementDraftService.cs`

Relevante vorhandene Methoden:

| Methode | Zeile | Vertrag / Bedeutung |
|---------|-------|---------------------|
| `GetDraftEntryAsync(Guid draftId, Guid entryId, CancellationToken ct)` | 67 | Liefert einen einzelnen Entry als `StatementDraftEntryDto`; enthält keine Kandidaten. |
| `ClassifyAsync(Guid? draftId, Guid? entryId, Guid ownerUserId, CancellationToken ct)` | 135 | Zentrale Reklassifikation für alle/einen Entwurf/einen Entry. |
| `SetEntryContactAsync(Guid draftId, Guid entryId, Guid? contactId, Guid ownerUserId, CancellationToken ct)` | 175 | Manuelle Kontaktzuordnung bzw. Löschung. |
| `SaveEntryAllAsync(..., StatementDraftSaveEntryAllRequest request, ...)` | 294 | Atomare Detailkarten-Speicherung inklusive Kontakt. |

Das Interface kapselt die mutierende Pipeline. Es existiert keine read-only Methode wie `GetContactCandidatesAsync(...)` oder ein gemeinsames Matcher-Interface. Wird die Neuberechnung serverseitig im Detail-Endpunkt gewählt, kann die Logik entweder controller-/serviceintern bleiben oder sollte als neue Application-Abstraktion eingeführt werden; eine direkte Wiederverwendung von `ClassifyAsync` ist wegen ihrer Schreibwirkung ausgeschlossen.

### `IKnownContactCatalog`
Datei: `FinanceManager.Application/Contacts/IKnownContactCatalog.cs` (Zeilen 6-24)

`Task<KnownContactMatch?> FindMatchAsync(IEnumerable<string?> searchTexts, CancellationToken ct);`

Der XML-Vertrag ist bereits eindeutigkeitsbasiert: Rückgabe eines Treffers nur bei eindeutigem Match, `null` bei keinem oder mehreren Matches. `KnownContactMatch` enthält `Name`, `Type`, `Aliases`, aber keine Katalog-Kandidatenliste.

### `IContactService`
Datei: `FinanceManager.Application/Contacts/IContactService.cs`

| Methode | Zeile | Bedeutung |
|---------|-------|-----------|
| `ListAsync(Guid ownerUserId, int skip, int take, ContactType? type, string? nameFilter, CancellationToken ct)` | 54 | Generische Kontaktliste für Lookup und Contacts-API. Keine eintragsbezogenen Kandidaten. |
| `GetAsync(Guid id, Guid ownerUserId, CancellationToken ct)` | 63 | Kontaktauflösung für Anzeigename/Detaildaten. |

## Shared API-Client-Vertrag

### `IApiClient`
Datei: `FinanceManager.Shared/IApiClient.cs`

Relevante Methoden:

| Methode | Zeile | Bedeutung |
|---------|-------|-----------|
| `Contacts_ListAsync(int skip = 0, int take = 50, ContactType? type = null, bool all = false, string? nameFilter = null, ...)` | 614 | Generische Kontaktsuche des Lookup-Systems. |
| `StatementDrafts_GetEntryAsync(Guid draftId, Guid entryId, ...)` | 1264 | Lädt `StatementDraftEntryDetailDto`; der naheliegende Transportweg für Kandidaten. |
| `StatementDrafts_ClassifyAsync(Guid draftId, ...)` | 1284 | Entwurfsklassifikation. |
| `StatementDrafts_SetEntryContactAsync(..., StatementDraftSetContactRequest req, ...)` | 1303 | Einzelnes manuelles Setzen eines Kontakts. |
| `StatementDrafts_ClassifyEntryAsync(Guid draftId, Guid entryId, ...)` | 1380 | Einzelklassifikation. |

Die Implementierung liegt in `FinanceManager.Shared/ApiClient.StatementDrafts.cs` (u. a. `GetEntryAsync` Zeile 159, `ClassifyAsync` Zeile 310, `SetEntryContactAsync` Zeile 387, `ClassifyEntryAsync` Zeile 587). Bei einer reinen DTO-Erweiterung mit Default-/init-only Feld sind keine neuen Clientmethoden erforderlich; bei separatem Endpunkt wären Interface und Implementierung zu erweitern.

## HTTP-Verträge

Datei: `FinanceManager.Web/Controllers/StatementDraftsController.cs`

| Vertrag | Zeilen | Bedeutung / Auswirkung |
|---------|--------|------------------------|
| `GET api/statement-drafts/{draftId}/entries/{entryId}` → `StatementDraftEntryDetailDto` | 436-470 | Detailkartenvertrag; Kandidaten könnten hier rückwärtskompatibel ergänzt werden. |
| `POST api/statement-drafts/{draftId}/classify` → `StatementDraftDetailDto` | 502-516 | Reklassifikation; unverändert kompatibel, auch wenn intern Mehrdeutigkeit erkannt wird. |
| `POST api/statement-drafts/{draftId}/entries/{entryId}/classify-entry` → `StatementDraftDetailDto` | 1104-1121 | Einzelreklassifikation. |
| `POST api/statement-drafts/{draftId}/entries/{entryId}/contact` mit `StatementDraftSetContactRequest` → `StatementDraftEntryDto` | 585-594 | Manuelle Auswahl; bestehender Auflösungsmechanismus. |
| `POST api/statement-drafts/{draftId}/entries/{entryId}/save-all` mit `StatementDraftSaveEntryAllRequest` | 999 ff. | Tatsächlicher Speicherpfad der Detailkarte. |
| `GET api/contacts` → `IReadOnlyList<ContactDto>` | `ContactsController.cs:67-90` | Generisches Lookup; soll laut Anforderung nur im Empty-Query-Fall kandidatenbasiert ersetzt werden, nicht in der getippten Freitextsuche. |

## UI-Interner Lookup-Vertrag

### `BaseViewModel.QueryLookupAsync`
Datei: `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` (Zeilen 426-456)

```csharp
public virtual async Task<IReadOnlyList<LookupItem>> QueryLookupAsync(
    CardField field, string? q, int skip, int take)
```

- Der Aufrufer ist die generische `GenericCardPage`; kein separates Interface nötig.
- `QueryLookupAsync` ist `virtual` und damit die sauberste Erweiterungsstelle im `StatementDraftEntryCardViewModel`.
- `QueryContactLookupAsync` ist `private` (Zeilen 458-472); die Standardlogik kann daher nicht selektiv überschrieben, sondern muss bei Override entweder nachgebaut oder über `base.QueryLookupAsync` für den nicht-leeren Fall delegiert werden.

### `LookupItem`
Datei: `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` (Zeile 275)

```csharp
public sealed record LookupItem(Guid Key, string Name, string? RawValue = null);
```

Kandidaten müssen auf dieses UI-Modell abgebildet werden. Zusätzliche Match-Metadaten haben derzeit keinen typisierten Platz.

## MCP-Verträge

`McpSuggestionMatching` (`FinanceManager.Web/Mcp/McpSuggestionMatching.cs`) ist `internal static`, also kein öffentlicher API-Vertrag, aber faktisch eine zweite Verhaltensimplementierung. Seine zentrale Methode:

```csharp
public static Guid? MatchContactId(
    IReadOnlyList<(Guid Id, string Name)> contacts,
    IReadOnlyDictionary<Guid, IReadOnlyList<string>> aliasLookup,
    string searchText)
```

Diese Signatur kann strukturell nur **eine** Kontakt-Id liefern und ist daher für Kandidatenerkennung ungeeignet. Eine Angleichung erfordert entweder eine neue Rückgabestruktur (z. B. Kandidatenliste plus Entscheidung) oder ein gemeinsames Matching-Result. Nutzer dieser Replik sind mindestens:

- `FmStatementDraftAnalyzeTool` (`FmStatementDraftAnalyzeTool.cs:263-271`),
- `FmContactsSuggestTool` (`FmContactsSuggestTool.cs:167-177`).

## Vertragsentscheidungen mit Rückwirkung auf die Schnittstellen

| Entscheidung | Schnittstellenfolge |
|--------------|---------------------|
| Kandidaten als zusätzliches Feld im `StatementDraftEntryDetailDto` | Kein neuer Endpunkt; Client und ViewModel können nach dem vorhandenen `GetEntryAsync` darauf zugreifen. Positional-record-Kompatibilität beachten. |
| Separater Kandidaten-Endpunkt | `IStatementDraftService` oder Controller-interne Logik plus `IApiClient`-Erweiterung; Entry-Card müsste lazy nachladen. |
| Persistierte Kandidaten | Backup-/Restore-Vertrag und EF-Schema werden Teil der Schnittstelle; neue Daten müssen altbackup-tolerant sein. |
| Gemeinsamer Matcher | Neue interne Application-/Domain-Abstraktion; MCP und Pipeline können denselben Vertrag nutzen. Das ist die einzige langfristig divergenzfreie Variante bei on-the-fly-Neuberechnung. |
