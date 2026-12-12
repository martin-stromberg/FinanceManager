# Logik: betroffene Klassen

## `AttachmentsController`

Datei: `FinanceManager.Web/Controllers/AttachmentsController.cs`

Controller-Attribute: `[ApiController]`, `[Route("api/attachments")]`, `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]` (Zeilen 25–28).

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ListAsync` (Z. 100) | public | `GET {entityKind}/{entityId}` — paged Liste, Owner-gefiltert über `_current.UserId` |
| `UploadAsync` (Z. 136) | public | `POST {entityKind}/{entityId}` — Upload/URL-Anlage mit Größen-/MIME-/Content-Policy-Prüfung |
| `CreateDownloadTokenAsync` (Z. 251) | public | `POST {id}/download-token` — **zu entfernen**; erzeugt Data-Protection-Token (10–3600 s, Standard 60) |
| `DownloadAsync` (Z. 280) | public | `GET {id}/download` mit `[AllowAnonymous]` — drei Zweige: `StandardSymbolCatalog` (Z. 287–301) → `IsAuthenticated` (Z. 304–309) → Token-Validierung (Z. 311–331); private Hilfsmethode `DownloadFile` für FileResult mit Content-Type-/nosniff-Logik |
| `DeleteAsync` (Z. 345) | public | `DELETE {id}` — Owner-gefiltert, 204/404 |
| `UpdateAsync` (Z. 363) | public | `PUT {id}` — Dateiname/Kategorie, 204/404 |
| `UpdateCategoryAsync` (Z. 381) | public | `PUT {id}/category` |
| `ListCategoriesAsync` (Z. 396) | public | `GET categories` |
| `CreateCategoryAsync` (Z. ~410) | public | `POST categories` |
| `UpdateCategoryNameAsync` | public | `PUT categories/{id}` |
| `DeleteCategoryAsync` | public | `DELETE categories/{id}` |

Felder/Abhängigkeiten: `_service` (`IAttachmentService`), `_cats` (`IAttachmentCategoryService`), `_current` (`ICurrentUserService`), `_logger`, `_options` (`AttachmentUploadOptions`), `_contentPolicy` (`IAttachmentContentPolicy`), `_localizer`, `_protector` (`IDataProtector`, nur für Download-Token), `_env` (`IWebHostEnvironment`, für Katalog-Auflösung unter `wwwroot`), Konstante `ProtectorPurpose = "AttachmentDownloadToken"` (Z. 46).

Abonnierte Events: keine. Publizierte Events: keine.

## `HelpController`

Datei: `FinanceManager.Web/Controllers/HelpController.cs`

Controller-Attribute: `[ApiController]`, `[Route("api/help")]` — **kein** `[Authorize]`, **kein** `[AllowAnonymous]` (Zeilen 12–14).

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetHelpPage` (Z. 48) | public | `GET {language}/{featureId}.html` — Legacy-HTML-Hilfe aus `wwwroot/help`, Integritätsprüfung (`IHelpAssetIntegrityValidator`) + Sanitizing; 400/404/500 |
| `GetMarkdown` (Z. 91) | public | `GET markdown/{language}/{**helpPath}` — Markdown-Rendering zu HTML über `IHelpContentRenderer`; technische Dokumente (z. B. `api.md`) werden über `HelpContentCatalog.TryResolveDocument` nicht ausgeliefert; 404 bei manipulierten/fehlenden Dateien |
| `GetSearchIndex` (Z. 156) | public | `GET search-index/{language}.json` — parst und filtert den Suchindex (unsichere/unvollständige Einträge werden verworfen) |
| `ParseSearchIndex` / `TryReadSearchDocument` / `TryGetSafeString` / `IsSafeText` (Z. 195–277) | private static | Validierung des Suchindex-JSON (Längen-, Steuerzeichen-, `<`/`>`-Prüfung) |
| `TryNormalizeLanguage` / `TryNormalizeFeatureId` (Z. 279–299) | private | Pfadnormalisierung mit Regex-Whitelist |

Abhängigkeiten: `IWebHostEnvironment`, `ILogger`, `IHelpContentRenderer`, `IHelpAssetIntegrityValidator`. Keine Events.

## `AttachmentService` (Infrastructure)

Datei: `FinanceManager.Infrastructure/Attachments/AttachmentService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `DownloadAsync` (Z. 205) | public | Lädt Attachment strikt Owner-gefiltert: `x.Id == attachmentId && x.OwnerUserId == ownerUserId` (`DownloadInternalAsync`, Z. 218 ff.); Referenz-Attachments werden auf das Master-Attachment desselben Owners aufgelöst; `null` bei Nichtbesitz/Nichtvorhandensein |

Die Owner-Filterung ist bereits vollständig vorhanden — Fremdzugriffe liefern `null` → Controller antwortet 404. Bleibt laut Anforderung unverändert.

## `ApiClient` (partial, Attachments-Teil)

Datei: `FinanceManager.Shared/ApiClient.Attachments.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Attachments_ListAsync` (Z. 24) | public | GET-Liste |
| `Attachments_CreateDownloadTokenAsync` (Z. 187) | public | **zu entfernen** — POST `api/attachments/{id}/download-token?validSeconds=…`; 404 → `null` |
| (weitere Attachment-Methoden) | public | Upload/Update/Delete/Kategorien — unverändert |

## `StandardSymbolCatalog`

Datei: `FinanceManager.Shared/StandardSymbolCatalog.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `TryGetEntry` (Z. 35) | public static | Löst feste Katalog-GUID auf `StandardSymbolEntry` (Id, Key, AssetPath unter `icons/symbols/`, Ressourcen-Key) auf |

Statische Klasse, 6 fest kodierte Einträge (`bank`, `creditcard`, `piggybank`, `wallet`, `coins`, `safe`). XML-Dokumentation beschreibt den Katalog explizit als einzigen globalen, benutzerübergreifenden Datenpool mit Verweis auf `Docs/development.md`.

## `CookieCsrfProtectionMiddleware`

Datei: `FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs`

Relevante Logik (Z. 60–74): CSRF-Pflicht nur bei unsafe Methoden ohne Bearer-Header, wenn Endpunkt `IAuthorizeData` trägt und nicht `IAllowAnonymous` — koppelt den CSRF-Schutz an das Autorisierungsmuster.

## `HelpSecurityPolicy`

Datei: `FinanceManager.Web/Services/Help/HelpSecurityPolicy.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `IsHelpPath` (Z. 19) | public static | erkennt `/help` und `/api/help` für die Security-Header-Sonderbehandlung |
| `IsStaticHelpAssetPath` (Z. 31) | public static | erkennt statische Hilfe-Assets für die Manifest-Prüfung |
| `ContentSecurityPolicy` (Konstante) | public | eigene CSP für die Hilfe-Oberfläche |

Wird in der Security-Headers-Middleware in `ProgramExtensions.cs:746-763` verwendet.
