# Schritt 2 – ProgramExtensions entzerren (#666)

## Umsetzung

`FinanceManager.Web/ProgramExtensions.cs` (1023 Zeilen) wurde verhaltensneutral in benannte, fachliche
Erweiterungsmodule unter `FinanceManager.Web/Extensions/` zerlegt. Alle Module liegen weiterhin im
Namespace `FinanceManager.Web`; die öffentlichen Einstiegsmethoden (`ConfigureLogging`,
`RegisterAppServices`, `ConfigureMiddleware`, `BuildLocalizationOptions`, `ApplyMigrationsAndSeed`,
`ApplyPersistedUpdateSettings`) bleiben mit unveränderter Signatur erhalten, sodass `Program.cs`
unverändert bleibt.

Modulaufteilung:

| Datei | Inhalt |
| --- | --- |
| `ProgramExtensions.cs` (33 Zeilen) | Schlanke Fassade: `RegisterAppServices` delegiert in exakt der ursprünglichen Reihenfolge an die acht internen Registrierungsblöcke. |
| `Extensions/LoggingExtensions.cs` | `ConfigureLogging` (Konsole + optionales File-Logging). |
| `Extensions/CoreServicesExtensions.cs` | `AddCoreServices` (Lokalisierung, Razor Components, Controller, Infrastructure, Attachments/Backup-/MassImport-/Auth-/Mcp-Optionen) und `AddDomainSupportServices` (Feiertage, Notifications, Postings, LoadingBar, Hilfesystem). |
| `Extensions/RateLimitingExtensions.cs` | `AddRateLimitingAndDataProtection` (Rate-Limiter-Policies inkl. MCP-Partitionierung, DataProtection-Keys) plus Hilfsmethode `ExtractMcpHint`. |
| `Extensions/BackgroundTaskExtensions.cs` | `AddBackgroundTasks` (Task-Manager, Executors, Runner) und `AddReminderServices` (Monthly-Reminder). |
| `Extensions/HttpClientExtensions.cs` | `AddHttpClientsAndExternalProviders` (Api-HttpClient, Auto-Update-Subsystem, AlphaVantage, Frankfurter-FX) plus Hilfsmethode `SetInitialConfiguration`. |
| `Extensions/IdentityAuthExtensions.cs` | `AddIdentityAndAuthentication` (JWT-Validierung, Identity, Application-Cookie, Antiforgery). |
| `Extensions/McpServiceExtensions.cs` | `AddMcpServices` (MCP-PAT-Auth-Schema, Authorization-Policy, Session-Hub, Dispatcher, Hosted Services, kompletter Tool-Katalog). |
| `Extensions/MiddlewarePipelineExtensions.cs` | `ConfigureMiddleware` als Fassade über sechs private Segment-Methoden in exakt der ursprünglichen Pipeline-Reihenfolge (`UsePathBaseRouting` → `UseTrustedForwardedHeaders` → `UsePreAuthenticationPipeline` → `UseSecurityHeaderPolicy` → `UseAuthenticationPipeline` → `MapApplicationEndpoints`), dazu die CSP-Item-Keys und `BuildLocalizationOptions`. |
| `Extensions/StartupTaskExtensions.cs` | `ApplyMigrationsAndSeed`, `ApplyPersistedUpdateSettings`, `EnsureAdminRole`. |

Größte Einzelmethode nach der Zerlegung: `AddMcpServices` (~120 Zeilen, überwiegend einköpfige
Katalog-Registrierungen); kein Registrierungsblock über 400 und keine Middleware-Methode über 240 Zeilen mehr.

## Verhaltensneutralität

Die Verlagerung erfolgte mechanisch per skriptgestützter 1:1-Extraktion zusammenhängender Zeilenblöcke.
Anschließend wurde die Token-/Anweisungsfolge (kommentar- und whitespace-normalisiert) der neuen Module
gegen `git show HEAD:FinanceManager.Web/ProgramExtensions.cs` verglichen:

- `RegisterAppServices`: 384/384 Anweisungen identisch, gleiche Reihenfolge.
- `ConfigureMiddleware`: 149/149 Anweisungen identisch, gleiche Reihenfolge (Pipeline unverändert:
  PathBase → ForwardedHeaders → RequestLogging → IpBlock → RateLimit → MCP-Kill-Switch →
  HttpsRedirection/ExceptionHandler → Security-Headers/CSP → StaticFiles → Authentication →
  Authorization → Antiforgery → Localization → JwtRefresh → Endpoints).
- `ExtractMcpHint`, `SetInitialConfiguration`, `BuildLocalizationOptions`, `ApplyMigrationsAndSeed`,
  `ApplyPersistedUpdateSettings`, `EnsureAdminRole`: identisch.

## Verifikation

- `dotnet build FinanceManager.Web`: erfolgreich, 0 Warnungen, 0 Fehler.
- `dotnet test FinanceManager.Tests` (Filter `CspInlineArtifactGuardTests|RazorRootAbsolutePathTests|CspNonceTests`): 10/10 bestanden.
- `dotnet test FinanceManager.Tests.Integration` (Filter `SecurityHeadersTests|HelpSecurityMiddlewareTests|CspRenderTests`): 40/40 bestanden — diese Tests starten den vollständigen Host über `TestWebApplicationFactory` und decken damit die Middleware-Reihenfolge und CSP-Reexecution ab.

## Abweichungen

- `Configure<UpdateOptions>` (ehemals zwischen Rate-Limiter und DataProtection) liegt weiterhin im
  selben zusammenhängenden Block, jetzt im Modul `RateLimitingExtensions` — rein organisatorisch,
  Reihenfolge unverändert.
- `ExtractMcpHint` wurde von `private` auf `internal` angehoben (gleiche Assembly, keine API-Änderung
  nach außen); alle übrigen Hilfsmethoden blieben `private` bzw. die Modul-Blöcke `internal`.
- Keine inhaltlichen Modernisierungen, keine Options-, Logtext- oder Reihenfolgeänderungen.
