# Bestandsaufnahme: Service-Schnittstellen

Untersuchte Dateien:

- `FinanceManager.Application/Aggregates/IPostingAggregateService.cs`
- `FinanceManager.Application/Postings/IPostingReversalService.cs`

Ergänzend werden die direkt in den Rückgabetypen verwendeten DTOs `ReversalResultDto` und `ReversalValidationDto` dokumentiert.

## `IPostingAggregateService`

Quelle: `FinanceManager.Application/Aggregates/IPostingAggregateService.cs:8-24`

Zweck laut Interface-Kommentar: Pflege von Posting-Aggregaten für Reporting und Analyse (`IPostingAggregateService.cs:5-8`). Die Schnittstelle deklariert im aktuellen Stand genau zwei Methoden.

### `UpsertForPostingAsync`

Signatur (`IPostingAggregateService.cs:15`):

```csharp
Task UpsertForPostingAsync(Posting posting, CancellationToken ct);
```

| Element | Ist-Vertrag |
|---|---|
| Parameter `posting` | `Posting`-Instanz, für die Aggregate upserted werden sollen (`IPostingAggregateService.cs:13`). |
| Parameter `ct` | Cancellation Token (`IPostingAggregateService.cs:14`). |
| Rückgabe | `Task` ohne Ergebniswert. |
| Zweck laut XML | Implementierungen sollen die notwendigen `PostingAggregate`-Datensätze aktualisieren oder erzeugen (`IPostingAggregateService.cs:10-12`). |
| Dokumentierte Ausnahmen | Keine im Interface-Kommentar benannt. |

### `RebuildForUserAsync`

Signatur (`IPostingAggregateService.cs:23`):

```csharp
Task RebuildForUserAsync(Guid userId, Action<int, int> progressCallback, CancellationToken ct);
```

| Element | Ist-Vertrag |
|---|---|
| Parameter `userId` | Benutzer-ID, deren Aggregate neu aufgebaut werden sollen (`IPostingAggregateService.cs:20`). |
| Parameter `progressCallback` | Fortschritts-Callback; erhält verarbeitete Anzahl und Gesamtanzahl (`IPostingAggregateService.cs:21`). |
| Parameter `ct` | Cancellation Token (`IPostingAggregateService.cs:22`). |
| Rückgabe | `Task` ohne Ergebniswert. |
| Zweck laut XML | Baut alle Posting-Aggregate des angegebenen Benutzers neu auf und ruft währenddessen den Fortschritts-Callback auf (`IPostingAggregateService.cs:17-19`). |
| Dokumentierte Ausnahmen | Keine im Interface-Kommentar benannt. |

## `IPostingReversalService`

Quelle: `FinanceManager.Application/Postings/IPostingReversalService.cs:10-69`

Zweck laut Interface-Kommentar: Stornooperationen für Postings einschließlich Validierung, Erzeugung von Stornopostings und Aktualisierung zugehöriger Aggregate (`IPostingReversalService.cs:6-10`). Die Schnittstelle deklariert im aktuellen Stand vier Methoden.

### `ReversePostingAsync`

Signatur (`IPostingReversalService.cs:37`):

```csharp
Task<ReversalResultDto> ReversePostingAsync(Guid postingId, Guid userId, CancellationToken ct = default);
```

| Element | Ist-Vertrag |
|---|---|
| Parameter `postingId` | ID des zu stornierenden Postings (`IPostingReversalService.cs:16`). |
| Parameter `userId` | ID des Benutzers, der die Stornierung auslöst (`IPostingReversalService.cs:17`). |
| Parameter `ct` | Cancellation Token; besitzt Default `default` (`IPostingReversalService.cs:18`, `IPostingReversalService.cs:37`). |
| Rückgabe | `Task<ReversalResultDto>`; das Ergebnis enthält laut XML die stornierten und erzeugten Posting-IDs sowie die Statement-Import-ID (`IPostingReversalService.cs:19`). |
| Zweck laut XML | Storniert ein Posting, indem ein Stornoposting mit negiertem Betrag erzeugt wird und alle zugehörigen Postings in der Gruppe aktualisiert werden. Alle Operationen werden laut Kommentar in einer Datenbanktransaktion ausgeführt (`IPostingReversalService.cs:12-15`). |

Dokumentierte Ausnahmen von `ReversePostingAsync`:

| Ausnahme | Dokumentierte Bedingung |
|---|---|
| `InvalidOperationException` | Das Posting kann nicht storniert werden, z. B. weil es selbst eine Stornobuchung ist oder die Gruppe teilweise storniert ist (`IPostingReversalService.cs:20-22`). |
| `PostingAlreadyReversedException` | Das Posting wurde bereits storniert, einschließlich eines verlorenen Parallelitätsrennens gegen eine konkurrierende Stornierung. Die Ausnahme leitet von `InvalidOperationException` ab und erlaubt typsichere Klassifikation ohne Textvergleich (`IPostingReversalService.cs:23-27`). |
| `PostingReversalTargetNotVerifiableException` | Existenz oder Besitz des Postings können für den Aufrufer nicht verifiziert werden: nicht vorhanden, nachweislich fremd oder Besitz der Postinggruppe nicht vollständig auflösbar. Diese Fälle sind für den Aufrufer bewusst nicht unterscheidbar; öffentliche Schnittstellen normalisieren sie zu 404-Semantik bzw. MCP `Err_TargetGone`. Die Ausnahme leitet von `InvalidOperationException` ab (`IPostingReversalService.cs:28-36`). |

### `CanReverseAsync`

Signatur (`IPostingReversalService.cs:49`):

```csharp
Task<ReversalValidationDto> CanReverseAsync(Guid postingId, Guid userId, CancellationToken ct = default);
```

| Element | Ist-Vertrag |
|---|---|
| Parameter `postingId` | ID des zu validierenden Postings (`IPostingReversalService.cs:45`). |
| Parameter `userId` | ID des anfragenden Benutzers (`IPostingReversalService.cs:46`). |
| Parameter `ct` | Cancellation Token; besitzt Default `default` (`IPostingReversalService.cs:47`, `IPostingReversalService.cs:49`). |
| Rückgabe | `Task<ReversalValidationDto>`; das Ergebnis gibt an, ob die Stornierung zulässig ist, und enthält Validierungsfehler (`IPostingReversalService.cs:48`). |
| Zweck laut XML | Validiert, ob ein Posting durch den angegebenen Benutzer storniert werden kann. Domänenfehler — einschließlich nicht auflösbarem Besitzer oder einer Gruppe ohne Bankposting als Grundlage für den Storno-Entwurf — werden als `ReversalValidationDto` mit `IsValid = false` zurückgegeben, nicht als Ausnahmen (`IPostingReversalService.cs:39-44`). |
| Dokumentierte Ausnahmen | Keine im Methodenkommentar benannt. |

### `GetRelatedPostingsAsync`

Signatur (`IPostingReversalService.cs:58`):

```csharp
Task<IReadOnlyList<Posting>> GetRelatedPostingsAsync(Guid postingId, CancellationToken ct = default);
```

| Element | Ist-Vertrag |
|---|---|
| Parameter `postingId` | ID des Postings, zu dem verwandte Postings ermittelt werden (`IPostingReversalService.cs:55`). |
| Parameter `ct` | Cancellation Token; besitzt Default `default` (`IPostingReversalService.cs:56`, `IPostingReversalService.cs:58`). |
| Rückgabe | `Task<IReadOnlyList<Posting>>` mit verwandten Postings; das ursprüngliche Posting selbst ist ausgeschlossen (`IPostingReversalService.cs:57`). |
| Zweck laut XML | Ermittelt alle Postings, die bei einer Stornierung des angegebenen Postings betroffen wären. Verwandte Postings werden über dieselbe `GroupId` identifiziert (`IPostingReversalService.cs:51-54`). |
| Dokumentierte Ausnahmen | Keine im Methodenkommentar benannt. |

### `GetPostingGroupAsync`

Signatur (`IPostingReversalService.cs:68`):

```csharp
Task<IReadOnlyList<Posting>> GetPostingGroupAsync(Guid postingId, CancellationToken ct = default);
```

| Element | Ist-Vertrag |
|---|---|
| Parameter `postingId` | ID des Postings, dessen Gruppe angefragt wird (`IPostingReversalService.cs:65`). |
| Parameter `ct` | Cancellation Token; besitzt Default `default` (`IPostingReversalService.cs:66`, `IPostingReversalService.cs:68`). |
| Rückgabe | `Task<IReadOnlyList<Posting>>` mit dem Posting und allen Gruppenmitgliedern; bei nicht vorhandenem Posting eine leere Liste (`IPostingReversalService.cs:67`). |
| Zweck laut XML | Liefert die vollständige Postinggruppe einschließlich des angegebenen Postings. Ein Posting mit `GroupId == Guid.Empty` bildet eine einelementige Gruppe. Die vollständige Gruppe ist erforderlich, weil eine Stornierung laut Kommentar immer alle Mitglieder betrifft — all-or-nothing (`IPostingReversalService.cs:60-64`). |
| Dokumentierte Ausnahmen | Keine im Methodenkommentar benannt. |

## Rückgabe-DTOs der Storno-Schnittstelle

### `ReversalResultDto`

Quelle: `FinanceManager.Shared/Dtos/Postings/ReversalResultDto.cs:10-13`

```csharp
public sealed record ReversalResultDto(
    IReadOnlyList<Guid> ReversedPostingIds,
    IReadOnlyList<Guid> CreatedReversalIds,
    Guid StatementDraftId);
```

| Member | Bedeutung laut XML-Dokumentation |
|---|---|
| `ReversedPostingIds` | Liste der IDs der stornierten Originalpostings (`ReversalResultDto.cs:6`). |
| `CreatedReversalIds` | Liste der IDs der neu erzeugten Stornopostings (`ReversalResultDto.cs:7`). |
| `StatementDraftId` | ID des für Abstimmungszwecke erzeugten Statement Drafts (`ReversalResultDto.cs:8`). |

### `ReversalValidationDto`

Quelle: `FinanceManager.Shared/Dtos/Postings/ReversalValidationDto.cs:9-18`

```csharp
public sealed record ReversalValidationDto(
    bool IsValid,
    IReadOnlyList<string> Errors)
{
    public IReadOnlyList<ReversalValidationErrorKind> ErrorKinds { get; init; } = [];
}
```

| Member | Bedeutung laut XML-Dokumentation |
|---|---|
| `IsValid` | Gibt an, ob die Stornierung fortgesetzt werden kann (`ReversalValidationDto.cs:6`). |
| `Errors` | Liste der Validierungsfehler, wenn die Stornierung nicht fortgesetzt werden kann (`ReversalValidationDto.cs:7`). |
| `ErrorKinds` | Maschinenlesbare Fehlerarten, index-ausgerichtet zu `Errors`. Ältere Payloads ohne diese Eigenschaft deserialisieren zu einer leeren Liste; fehlende oder leere Listen sind laut Kommentar als „unclassified" und nicht als spezifische Art zu behandeln (`ReversalValidationDto.cs:13-18`). |
