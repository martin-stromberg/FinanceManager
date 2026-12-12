# Interfaces: betroffene Contracts

## `IApiClient` (Attachments-Ausschnitt)

Datei: `FinanceManager.Shared/IApiClient.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `Attachments_CreateDownloadTokenAsync` (Z. 436) | `Guid id`, `int validSeconds = 60`, `CancellationToken ct` | `Task<AttachmentDownloadTokenDto?>` | **zu entfernen** — Client für den Token-Endpunkt; `null` bei 404 |
| `Attachments_ListAsync` | entityKind, entityId, skip, take, categoryId, isUrl, q, ct | `Task<PageResult<AttachmentDto>>` | unverändert |
| `Attachments_UpdateCategoryNameAsync` / `Attachments_DeleteCategoryAsync` | … | … | unverändert, unmittelbar benachbart im Interface |

Implementiert von `FinanceManager.Shared.ApiClient` (partial). Keine weiteren Implementierungen im Repository (keine Mocks/Fakes außerhalb von Tests nötig — keine Testimplementierung von `IApiClient` als Ganzes gefunden).

## `ICurrentUserService`

Datei: `FinanceManager.Application/ICurrentUserService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `UserId` (Property) | — | `Guid` | Id des aktuellen Benutzers |
| `PreferredLanguage` (Property) | — | `string?` | Sprachpräferenz |
| `IsAuthenticated` (Property, Z. 23) | — | `bool` | **zentrale Prüfung** im Download-Endpunkt (Zweig authentifiziert vs. anonym) |
| `IsAdmin` (Property) | — | `bool` | Admin-Flag |

## `IAttachmentService` (Download-Ausschnitt)

Datei: `FinanceManager.Application/Attachments/IAttachmentService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `DownloadAsync` (Z. 97) | `Guid ownerUserId`, `Guid attachmentId`, `CancellationToken ct` | `Task<(Stream Content, string FileName, string ContentType)?>` | Owner-gefilterter Binärdownload; `null` bei Nichtbesitz/Nichtvorhandensein — wird im Token-Zweig mit der **token-eingebetteten** Owner-Id aufgerufen |

Implementiert von `FinanceManager.Infrastructure.Attachments.AttachmentService`. Bleibt laut Anforderung unverändert.

## `IHelpContentRenderer` / `IHelpAssetIntegrityValidator`

Dateien: `FinanceManager.Web/Services/Help/IHelpContentRenderer.cs`, `IHelpAssetIntegrityValidator.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `IHelpContentRenderer.RenderMarkdownToHtml` | content, relativeDocumentPath | `string` (HTML) | Markdown-Rendering mit Sanitizing |
| `IHelpContentRenderer.SanitizeHtml` | html | `string` | HTML-Sanitizing der Legacy-Hilfe |
| `IHelpAssetIntegrityValidator.IsTrustedHelpFile` | fullPath | `bool` | Manifest-basierte Integritätsprüfung (SHA-256) |

Beide bleiben unverändert; sie sind Teil der bestehenden Absicherung der anonym ausgelieferten Hilfeinhalte.
