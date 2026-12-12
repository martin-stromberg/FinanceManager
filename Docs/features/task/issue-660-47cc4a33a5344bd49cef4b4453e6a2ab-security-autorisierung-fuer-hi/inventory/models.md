# Datenmodell: betroffene DTOs und Werttypen

## `AttachmentDownloadTokenDto`

Datei: `FinanceManager.Shared/Dtos/Attachments/AttachmentDownloadTokenDto.cs`

`public sealed record AttachmentDownloadTokenDto(string Token);` (Zeile 8)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Token` | `string` | Data-Protection-geschütztes Token (Klartext: `"{attachmentId}|{ownerUserId}|{expires.Ticks}"`) — **DTO soll vollständig entfernt werden** |

Verwendet nur in: `AttachmentsController.CreateDownloadTokenAsync`, `IApiClient`/`ApiClient.Attachments.cs`. Keine weiteren Verwender.

## `StandardSymbolEntry`

Datei: `FinanceManager.Shared/StandardSymbolEntry.cs` (bzw. in `StandardSymbolCatalog.cs` referenziert)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `Guid` | fest kodierte Katalog-GUID, wird als `SymbolAttachmentId` an Entitäten gespeichert |
| `Key` | `string` | technischer Schlüssel (z. B. `bank`) |
| `AssetPath` | `string` | relativer Pfad unter `wwwroot` (z. B. `icons/symbols/bank.svg`) |
| `TitleResourceKey` | `string` | Lokalisierungsschlüssel (Record `StandardSymbolEntry(Guid Id, string Key, string AssetPath, string TitleResourceKey)`, `StandardSymbolEntry.cs:12`) |

## Token-Payload (kein eigenes Modell)

Das Download-Token besitzt keine eigene Klasse — der Klartext wird als Pipe-getrennter String in `CreateDownloadTokenAsync` (Z. 258) zusammengesetzt und in `DownloadAsync` (Z. 315–322) per `Split('|')` geparst. Keine Serialisierung, kein Widerruf, keine Persistenz (zustandslos).
