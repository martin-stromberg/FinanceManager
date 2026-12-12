# Querschnitt: Autorisierungsmuster `[AllowAnonymous]`, Fallback-Policy, Token-Erzeugung/-Validierung, API-Client und Renderpfade

Die Anforderung ändert eine projektweite Auth-Konvention (welche Endpunkte anonym erreichbar sind und wie der Download-Pfad `api/attachments/{id}/download` autorisiert wird). Nachfolgend alle repoweiten Verwendungsstellen des betroffenen Musters, unabhängig davon, ob die Funktion in der Anforderung genannt wird.

## 1. Alle `[AllowAnonymous]`-Verwendungsstellen (Produktivcode)

### `FinanceManager.Web/Controllers/AttachmentsController.cs:278`

Aktuelle Umsetzung: `[AllowAnonymous]` am Download-Endpunkt `GET api/attachments/{id}/download` (Zeilen 277–332). Der Endpunkt entscheidet intern in drei Zweigen: (1) `StandardSymbolCatalog.TryGetEntry` → statische Datei aus `wwwroot` ohne jede Authentifizierung (Zeilen 287–301); (2) `_current.IsAuthenticated` → Owner-gefilterter Download über `_service.DownloadAsync` (Zeilen 304–309); (3) anonym → Token-Validierung per `_protector.Unprotect(token)` mit Attachment-ID, Owner-ID und Ablaufzeit (Zeilen 311–331). Alle Fehlerfälle enden in `NotFound()` (404).
Zugehörige Funktion: Attachment-Download (benutzerbezogen) + öffentliche Standardsymbole + anonymer Token-Download.

### `FinanceManager.Web/Controllers/WellKnownController.cs:28`

Aktuelle Umsetzung: `[AllowAnonymous]` auf `GET /.well-known/change-password` (Redirect für Passwort-Manager, RFC 8615).
Zugehörige Funktion: Well-known-URIs — nicht Teil der Anforderung, aber gleiche Konvention.

### `FinanceManager.Web/Controllers/SecurityTxtController.cs:30, 38, 46`

Aktuelle Umsetzung: `[AllowAnonymous]` auf drei security.txt-Endpunkten (`/security.txt`, `/.well-known/security.txt`, `/.well-known/security.md`, `/.well-known/security.html`; RFC 9116).
Zugehörige Funktion: Betreiber-Sicherheitskontakte — im Security-Review explizit als fachlich korrekt bewertet.

### `FinanceManager.Web/Controllers/HealthController.cs:10`

Aktuelle Umsetzung: `[AllowAnonymous]` auf Controller-Ebene (Health-Endpoint für Monitoring/Update-Subsystem).
Zugehörige Funktion: Health-Check — im Security-Review als fachlich korrekt bewertet.

### `FinanceManager.Web/Controllers/UsersController.cs:70`

Aktuelle Umsetzung: `[AllowAnonymous]` auf `GET api/users/exists` (`HasAnyUsersAsync`) — prüft, ob bereits Benutzer existieren (für Erstregistrierung/Setup).
Zugehörige Funktion: Setup/Registrierung; durch Test `UsersControllerTests_Authorization.HasAnyUsersAsync_AllowAnonymous_RemainsPubliclyReachable` abgesichert.

### Implizit anonyme Controller (kein `[Authorize]`, kein `[AllowAnonymous]`)

Aktuelle Umsetzung: Da es **keine Fallback-Policy** gibt (s. Abschnitt 2), sind Controller ohne `[Authorize]` vollständig anonym erreichbar:

- `FinanceManager.Web/Controllers/HelpController.cs:14` — **der zentrale Befund der Anforderung**: keinerlei Autorisierungsattribute; alle drei Endpunkte (`GetHelpPage`, `GetMarkdown`, `GetSearchIndex`) sind implizit anonym.
- `FinanceManager.Web/Controllers/AuthController.cs` — kein `[Authorize]` (Login/Registrierung müssen anonym sein).
- `FinanceManager.Web/Controllers/HealthController.cs` / `Controllers.cs` / `ReturnAnalysisRequests.cs` — kein `[Authorize]`-Treffer (Controllers.cs/ReturnAnalysisRequests.cs sind Hilfs-/Partial-Dateien ohne eigene Autorisierung).

Alle übrigen Controller tragen `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]` auf Klassenebene (u. a. `AccountsController`, `AdminController`, `AttachmentsController`, `BackupsController` usw.).

## 2. Fallback-Policy / Authorization-Konfiguration

### `FinanceManager.Web/ProgramExtensions.cs:433-441`

Aktuelle Umsetzung: `builder.Services.AddAuthorization(...)` konfiguriert **ausschließlich** die MCP-Policy (`McpAuthenticationDefaults.Policy` mit `RequireAuthenticatedUser()` + MCP-Scheme, Zeilen 435–440). Es existiert **keine** `options.FallbackPolicy`-Zuweisung und kein `RequireAuthenticatedUser` für die allgemeinen Endpunkte — repoweit einziger `RequireAuthenticatedUser`-Treffer. `app.MapControllers()` (Zeile 833) erfolgt **ohne** `.RequireAuthorization()`. Einziger Endpunkt mit `.RequireAuthorization()` ist `GET /api/antiforgery` (Zeilen 824–831). Konsequenz: Jeder Controller ohne `[Authorize]` ist anonym — die Anonymität des `HelpController` ist derzeit implizit und undokumentiert (Befund B-6).
Zugehörige Funktion: globale Auth-Konfiguration.

## 3. Token-Erzeugung/-Validierung (Download-Token, Data Protection)

### `FinanceManager.Web/Controllers/AttachmentsController.cs:248-267` — Token-Erzeugung

Aktuelle Umsetzung: `POST api/attachments/{id}/download-token` (`CreateDownloadTokenAsync`): prüft per `_service.DownloadAsync(_current.UserId, id, ...)`, ob das Attachment dem aktuellen Benutzer gehört (sonst 404), klemmt `validSeconds` auf 10–3600 (Standard 60), baut Klartext `"{id}|{userId}|{expires.Ticks}"` und schützt ihn mit `_protector.Protect(plain)`. Rückgabe `AttachmentDownloadTokenDto`. Der Endpunkt selbst erbt `[Authorize]` vom Controller.

### `FinanceManager.Web/Controllers/AttachmentsController.cs:311-331` — Token-Validierung

Aktuelle Umsetzung: anonymer Zweig in `DownloadAsync`: ohne `token`-Query-Parameter → 404; `_protector.Unprotect(token)`, Split in 3 Teile, Vergleich Attachment-ID und Ablaufzeit, danach Download über die **im Token eingebettete** `ownerUserId` (nicht die des Aufrufers). Jeder Fehler (Format, Manipulation, Ablauf, fehlendes Attachment) → 404.

### `FinanceManager.Web/Controllers/AttachmentsController.cs:40, 46, 68, 78` — Protector-Infrastruktur

Aktuelle Umsetzung: Feld `_protector` (`IDataProtector`), Konstante `ProtectorPurpose = "AttachmentDownloadToken"`, Konstruktorparameter `IDataProtectionProvider dp`, Erzeugung `_protector = dp.CreateProtector(ProtectorPurpose)`. Der Protector wird **ausschließlich** für den Download-Token verwendet — nach dessen Entfernung ist die Abhängigkeit ungenutzt.

### Weitere DataProtection-Verwender (nicht Teil der Anforderung, gleiche Infrastruktur)

- `FinanceManager.Web/Services/IAlphaVantageSecretProtector.cs:51-67` — `DataProtectionAlphaVantageSecretProtector` (Schutz des Alpha-Vantage-API-Keys), eigener Purpose.
- `FinanceManager.Web/Mcp/McpDownloadTicketService.cs:32-36` — DataProtection-signierte Download-Tickets für MCP-Backups (`/mcp/download/{token}`), eigener Purpose, zustandslos — **funktional verwandtes Muster** (stateless signierte Download-Berechtigung), bleibt aber unverändert.
- `FinanceManager.Web/ProgramExtensions.cs:156-157` — `builder.Services.AddDataProtection()` mit optionalem `DataProtection:KeysPath` aus der Konfiguration.

## 4. API-Client-Methode und DTO

### `FinanceManager.Shared/IApiClient.cs:436`

Aktuelle Umsetzung: Interface-Deklaration `Task<AttachmentDownloadTokenDto?> Attachments_CreateDownloadTokenAsync(Guid id, int validSeconds = 60, CancellationToken ct = default);` (Dokumentationszeilen 432–435).

### `FinanceManager.Shared/ApiClient.Attachments.cs:187-193`

Aktuelle Umsetzung: Implementierung — POST an `api/attachments/{id}/download-token?validSeconds={validSeconds}` ohne Body; 404 → `null`, sonst Deserialisierung des DTO.

### `FinanceManager.Shared/Dtos/Attachments/AttachmentDownloadTokenDto.cs:8`

Aktuelle Umsetzung: `public sealed record AttachmentDownloadTokenDto(string Token);` — einziges Mitglied der Datei.

### Aufrufer der Client-Methode

Aktuelle Umsetzung: **Keine.** Repoweite Suche in `FinanceManager.Web`, `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E` (`.cs`/`.razor`) ergibt keinen einzigen Aufruf von `Attachments_CreateDownloadTokenAsync` — nur die Interface-Deklaration und die Implementierung selbst. Auch keine direkten Aufrufe der URL `download-token` aus Razor/JS. (Deckt sich mit der Feststellung im Issue.)

## 5. Renderpfade des Download-Endpunkts (alle Aufrufer von `api/attachments/{id}/download`)

Alle folgenden Stellen rendern `<img>`/`<a>` mit relativer URL `api/attachments/{id}/download` — im Browser-Kontext der authentifizierten Blazor-Session (Auth-Cookie). Sie funktionieren heute für authentifizierte Benutzer; der `token`-Parameter wird **nirgendwo** in der UI verwendet:

- `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor:6` — Symbol-Vorschau (`<img>`).
- `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor:13` — Katalog-Auswahl (`<img>` je `StandardSymbolEntry`).
- `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor:59` — Symbol in Info-Boxen.
- `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor:113` — Download-Link je Attachment (`<a href>`).
- `FinanceManager.Web/Components/Pages/ReportDashboard.razor:379, 430, 472` — Symbole in Berichtshierarchie.
- `FinanceManager.Web/Components/Pages/GenericListPage.razor:88, 169, 216, 265` — Symbolzellen in Listen.
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor:187, 366` — Symbolbilder auf Karten (RenderTreeBuilder).
- `FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor:8` — Symbol in Budgetreport-Zelle.
- `FinanceManager.Web/ViewModels/Common/CardInfoBox.cs:121` — XML-Doku-Verweis auf den gemeinsamen Download-Pfad.

## 6. CSRF-/Auth-Nebenbedingungen des Musters

### `FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs:60-74`

Aktuelle Umsetzung: Bei unsafe Methoden ohne Bearer-Header wird ein Antiforgery-Header nur verlangt, wenn der Endpunkt `IAuthorizeData` trägt **und nicht** `IAllowAnonymous` (Zeilen 66–72). Endpunkte mit `[AllowAnonymous]` unter `[Authorize]`-Controller sind damit auch vom CSRF-Check ausgenommen. Bei Entfernung von `[AllowAnonymous]` am Download-Endpunkt ändert sich für GET (safe method) nichts; relevant ist die Kopplung für das Muster insgesamt.

### `FinanceManager.Web/ProgramExtensions.cs:312-377` — JWT-Authentifizierung

Aktuelle Umsetzung: `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)`; `OnMessageReceived` fällt bei fehlendem Bearer-Header auf das Cookie `FinanceManager.Auth` zurück (Zeilen 317–335) — deshalb funktionieren `<img>`-Downloads im Browser ohne expliziten Bearer-Token. `OnTokenValidated` validiert Security-Stamp, `user.Active` und Admin-Rollenkonsistenz gegen die Datenbank (Zeilen 336-371). Ungültige Benutzerzustände führen zu `ctx.Fail(...)` → 401.

### `FinanceManager.Web/Services/Help/HelpSecurityPolicy.cs`

Aktuelle Umsetzung: statische Hilfsklasse — CSP für die Hilfe-Oberfläche, `IsHelpPath` erkennt `/help` und `/api/help` (Zeile 22). Verwendung in `ProgramExtensions.cs:746-763` (Security-Headers-Middleware): Hilfe-Pfade erhalten eigene CSP; statische Hilfe-Assets unterliegen der Manifest-Prüfung. Kein Autorisierungsbezug, aber sicherheitsrelevante Sonderbehandlung der Hilfe-Pfade.

## 7. Anonyme Hilfe-Aufrufe (Client-Seite)

- `FinanceManager.Web/wwwroot/help/js/help-search.js:73` — `fetch("api/help/search-index/{language}.json")` aus dem statischen Hilfe-JS heraus (relativ).
- `FinanceManager.Web/Controllers/HelpController.cs` — die drei Endpunkte `GetHelpPage` (Zeile 48), `GetMarkdown` (Zeile 91), `GetSearchIndex` (Zeile 156), jeweils ohne Autorisierungsattribute.
