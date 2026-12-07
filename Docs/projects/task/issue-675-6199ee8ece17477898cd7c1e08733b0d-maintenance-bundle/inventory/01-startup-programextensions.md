# Detail: `ProgramExtensions` — Start-/Pipeline-Struktur (#666)

Datei: `FinanceManager.Web/ProgramExtensions.cs` (1023 Zeilen, eine statische Klasse, Namespace `FinanceManager.Web`)
Aufrufer: `FinanceManager.Web/Program.cs` — ausschließlich 5 Aufrufe in fester Reihenfolge.

## 1. Methodeninventar

| Methode | Zeilen | Sichtbarkeit | Concern |
|---|---|---|---|
| `ConfigureLogging` | 69–82 | public | Console-Logging + optionaler `FileLogger` (Konfig `FileLogging:Enabled`) |
| `RegisterAppServices` | 89–554 | public | gesamte DI-Registrierung (~465 Zeilen) |
| `ExtractMcpHint` | 556–573 | private | Hilfsmethode RateLimit-Partitionierung MCP |
| `SetInitialConfiguration` | 575–600 | private | Hilfsmethode AutoUpdate-Konfiguration (msTools.Updater) |
| `BuildLocalizationOptions` | 613–624 | public | RequestLocalizationOptions inkl. `UserPreferenceRequestCultureProvider` |
| `ConfigureMiddleware` | 631–871 | public | gesamte Middleware-Pipeline + Endpoint-Mappings |
| `ApplyMigrationsAndSeed` | 883–917 | public | `db.Database.Migrate()` + `SchemaPatcher` + Admin-Rolle + AutoInit |
| `ApplyPersistedUpdateSettings` | 935–947 | public | persistierte Update-Einstellungen vor Host-Start anwenden |
| `EnsureAdminRole` | 956–1021 | private | Admin-Rolle + bidirektionale IsAdmin-Synchronisation |

Statischer Zustand (Z. 57–58): `CspHelpSurfaceItemKey`, `CspHeaderCallbackRegisteredItemKey` — request-übergreifende Item-Keys der CSP-Middleware; müssen bei einer Aufteilung beim CSP/SecurityHeaders-Modul verbleiben.

## 2. Concern-Blöcke innerhalb `RegisterAppServices` (Z. 89–554)

| Zeilen | Block |
|---|---|
| 91–98 | Lokalisierung (`AddLocalization`, StringLocalizer, GoldenCross/TrendReversal-Options) |
| 100–106 | Razor Components + InteractiveServer + persistent Service, Controllers, `AddInfrastructure` |
| 107–121 | HttpContextAccessor, CurrentUser, Attachments/FormOptions, Backup-/MassImport-/AuthOptions, MCP-Options |
| 122–124 | `CircuitAuthTokenStore`, MCP-Options |
| 125–159 | RateLimiter: `AuthSensitive`-Policy (per IP), `McpEndpoint`-Policy (per Token-Hint oder IP) — nutzt `ExtractMcpHint` |
| 160–166 | UpdateOptions, DataProtection (optional `PersistKeysToFileSystem`) |
| 168–183 | BackgroundTaskManager + 8 Executors + konditionaler `BackgroundTaskRunner` (`BackgroundTasks:Enabled`) |
| 185–190 | MemoryCache + Holiday-Provider |
| 192–198 | Notifications, PostingsQueryService, BudgetReportExport |
| 199–216 | LoadingBar-Optionen |
| 217–222 | HelpContentRenderer, HelpAssetIntegrityValidator, MonthlyReminder |
| 224–261 | HttpClient „Api" (BaseAddress-Auflösung über Request/PathBase; **UseCookies=false** mit Sicherheitskommentar), AuthenticatedHttpClientHandler, IApiClient, ConfirmationService, KpiLocalStorageCache |
| 263–277 | AutoUpdate (`UseAutoUpdate`, `SetInitialConfiguration` Z. 575–600), UpdateOrchestratorAdapter, SettingsStore, ReleaseMetadata |
| 279–295 | AlphaVantage (HttpClient, SecretProtector, KeyResolver, PriceProvider, konditionaler `SecurityPriceWorker`) |
| 297–305 | FX/Frankfurter |
| 307–382 | **JWT**: JwtOptions+Validator (ValidateOnStart), Authentication/JwtBearer mit `OnMessageReceived` (Cookie-Fallback nur ohne Bearer-Header) und `OnTokenValidated` (SecurityStamp-, Active-, Admin-Rollen-Prüfung — sicherheitskritisch) |
| 384–402 | **Identity**: `AddIdentity<User, IdentityRole<Guid>>` mit Lockout/Password-Options, EF-Stores, TokenProvider, custom `Pbkdf2IdentityPasswordHasher` |
| 404–423 | Application-Cookie (`FinanceManager.Identity`, SameSite=Lax), ExpireTimeSpan aus JwtOptions |
| 425–431 | Antiforgery-Cookie (`FinanceManager.Antiforgery`) |
| 433–445 | MCP-PAT-Auth-Scheme + Authorization-Policy |
| 447–553 | **MCP-Subsystem** (~105 Zeilen): AccessContext, SessionHub, RateLimiter, AnomalyTracker, Dispatcher, DownloadTickets, Hosted Services (`AiActionExecutorService`, `AiActionExpiryService`, `McpAuditRetentionService`), ~40 Tool-Descriptors als Singletons + ~40 Handler als Scoped, Registry, RecordScopeFilter |

## 3. Middleware-Reihenfolge in `ConfigureMiddleware` (Z. 631–871) — sicherheitsrelevant, exakt so zu erhalten

1. **Z. 639–650** `UsePathBase` + explizites `UseRouting` (nur wenn `PathBase` konfiguriert; Kommentar belegt aspnetcore#48370 — SignalR-Endpoint-Matching)
2. **Z. 660–694** `UseForwardedHeaders` — Trust-Boundary: `ForwardLimit=1`, KnownProxies/KnownNetworks ausschließlich aus `ReverseProxy:*`-Konfiguration, leere Listen als Default (Schutz gegen X-Forwarded-For-Spoofing, #456)
3. **Z. 695** `RequestLoggingMiddleware`
4. **Z. 696** `IpBlockMiddleware`
5. **Z. 697** `UseRateLimiter`
6. **Z. 701–702** MCP-Kill-Switch via `UseWhen` auf `/mcp` (`McpDisabledMiddleware`, 503 vor jeder Auth) — dokumentierte Reihenfolge im Kommentar
7. **Z. 707** Fail-fast `IMcpToolRegistry`-Auflösung (Startup-Abbruch bei ungültigem Tool)
8. **Z. 709–712** `UseHttpsRedirection` (ausgenommen Development+E2E-Flag)
9. **Z. 714–725** Production: `UseExceptionHandler("/Error", createScopeForErrors: true)` + `UseHsts`; Development: `UseDeveloperExceptionPage`
10. **Z. 727–743** E2E-Fault-Injection (nur Development + Config-Flag)
11. **Z. 745–784** Security-Headers/CSP als Inline-Middleware mit `OnStarting`-Callback — komplexe Reexecution-Logik für den Exception-Handler-Zweitdurchlauf (Items-Keys Z. 57–58); CSP-Nonce; `HelpSecurityPolicy` für `/help`-Pfade
12. **Z. 790–793** `CspReexecutionProbeMiddleware` (nur `Testing:CspReexecutionProbeEnabled`; muss hinter den Security-Headers sitzen — Kommentar)
13. **Z. 795–817** Help-Asset-Integritätsprüfung (blockiert nicht vertrauenswürdige statische Help-Dateien mit 404)
14. **Z. 822–833** `UseStaticFiles` mit `/.well-known`-Ausnahme (404, damit SecurityTxtController greift)
15. **Z. 835–837** `UseAuthentication` → `UseAuthorization` → `UseAntiforgery`
16. **Z. 838** `CookieCsrfProtectionMiddleware`
17. **Z. 842** `UseRequestLocalization` — **muss nach Authentication stehen** (JWT-Claim `pref_lang`; Kommentar Z. 840–841 und Methodendoku Z. 602–610)
18. **Z. 844** `JwtRefreshMiddleware`
19. **Z. 849** `AuthenticationRedirectMiddleware` (302-Redirect bei `ApiAuthenticationRequiredException` im Prerendering)
20. **Z. 852–870** Endpoints: `MapStaticAssets`, `MapRazorComponents<App>().AddInteractiveServerRenderMode()`, `MapGet("/api/antiforgery")` mit RequireAuthorization, `MapControllers`, `MapMcpEndpoints`

## 4. Usings/Abhängigkeiten (Z. 1–45)

Breite Kopplung: Application (Security/Securities/Notifications/WellKnown/Mcp), Infrastructure (Auth/Backups/Notifications/Setup/Security/WellKnown), Shared (ApiClient), Web-intern (Components/Mcp/Infrastructure/Services), externe Pakete `msTools.Web.Blazor` + `msTools.Updater`, ASP.NET Core (DataProtection, JwtBearer, Cookies, HttpOverrides, Identity, Localization, Antiforgery), EF Core, `System.IdentityModel.Tokens.Jwt`, RateLimiting. Bei der Entzerrung verteilen sich diese usings auf die Moduldateien — die zentrale Klasse wird dadurch nicht kleiner, sondern zerfällt in thematische partials oder separate Extension-Klassen.

## 5. `ApplyMigrationsAndSeed` (Z. 883–917) — Schnittstelle zu #661

- Ablauf: Scope → `db.Database.Migrate()` → `SchemaPatcher.RunPostMigrationPatches` (Fehler nur geloggt, nicht fatal) → `EnsureAdminRole` → zweiter Scope mit optionalem `IAutoInitializationService`.
- `catch` auf `SqliteException` mit `SqliteErrorCode == 1` (Z. 902–906): Log-Verweis „likely existing database created via EnsureCreated()" und **Rethrow — die Anwendung startet nicht**. Das ist der heutige (nicht vorhandene) Umgang mit nicht migrierbaren Datenbanken, den #661 durch Erkennen/Umbenennen/Neuanlegen/Datenübernahme ersetzen soll.

## 6. Vorhandene Tests mit Pipeline-/Startup-Bezug

Alle integration-seitig über `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs` (`WebApplicationFactory<Program>`, isolierte In-Memory-SQLite je Factory, `InitializationGate` serialisiert Schema-Erzeugung, Bootstrap-Admin `bootstrap.admin`, isolierter Webroot, `ConfigurationOverrides`, `HostEnvironment` umschaltbar):

- `SecurityHeadersTests`, `CspRenderTests` — CSP/Security-Headers inkl. Blazor-frame-ancestors-Verhalten
- `HelpSecurityMiddlewareTests` — Help-CSP/Integrität
- `CookieCsrfProtectionTests` — CSRF-Middleware
- `AuthRateLimitingTests` — RateLimit-Policy
- `E2ESwitchesProductionTests` — HttpsRedirection/Exception-Verhalten je Environment
- `McpEndpointTests` u. a. MCP-Integrationstests — Kill-Switch/Auth-Ordnung
- `TestWebApplicationFactoryConcurrencyTests` — parallele Factory-Erzeugung
- `UpdateControllerIntegrationTests`, `WellKnownEndpointIntegrationTests` — Endpoint-Erreichbarkeit in der Pipeline

**Lücke:** kein Test assertiert die Middleware-Reihenfolge selbst; Verhaltensneutralität von #666 ist über die Verhaltenstests abzusichern (ausreichend für die kommentierten kritischen Punkte, sofern alle grün bleiben).
