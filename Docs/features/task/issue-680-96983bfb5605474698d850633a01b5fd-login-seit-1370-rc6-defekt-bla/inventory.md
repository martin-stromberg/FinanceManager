# Inventur: Login seit 1.37.0-rc.6 defekt — Blazor-Circuit ohne Bearer-Token (Issue #680)

> Inventur zum Bugfix gemäß [requirement.md](requirement.md). Keine Codeänderungen. Stand: aktueller Arbeitsstand des Repos (Branch `task/issue-680-...`). Alle Zeilenangaben beziehen sich auf den aktuellen Checkout, sofern nicht anders vermerkt.

## Detaildokumente

| Dokument | Inhalt |
|---|---|
| [inventory/01-token-provider-pipeline.md](inventory/01-token-provider-pipeline.md) | Registrierung/Lebensdauer von `JwtCookieAuthTokenProvider`, `IAuthTokenProvider`, `CircuitAuthTokenStore`, `AuthenticatedHttpClientHandler`, internem `HttpClient`/`IApiClient`; `RegisterPersistentService`/Persisted-State-Mechanismus |
| [inventory/02-login-flow.md](inventory/02-login-flow.md) | Login-/Logout-/Register-Fluss (`AuthController`, `Login.razor`, `auth.js`, `AuthRedirect.razor`, `JwtRefreshMiddleware`, `AuthenticationRedirectMiddleware`), Enhanced Navigation/forceLoad/Prerender |
| [inventory/03-version-diff-rc3-rc6.md](inventory/03-version-diff-rc3-rc6.md) | Versionsvergleich v1.37.0-rc.3..rc.6 aller auth-/navigations-/CSP-relevanten Dateien; plausible Regressionskandidaten (ohne Ursachenbehauptung); Forwarded-Headers-Nebenbefund |
| [inventory/04-tests-infrastructure.md](inventory/04-tests-infrastructure.md) | Unit-/Integrations-/E2E-Tests rund um Login, Tokenprovider, CircuitAuthTokenStore, PersistentState; dokumentierte Lücken; Build-/Testkommandos und E2E-Infrastruktur |

## Querschnittsliste: Verwendungsstellen des Auth-Token-Musters (repoweit)

### Produktivcode

| Symbol / Muster | Datei | Zeilen | Rolle |
|---|---|---|---|
| `JwtCookieAuthTokenProvider` (scoped, `[PersistentState] PersistedTokenKey`) | `FinanceManager.Web/Infrastructure/Auth/JwtCookieAuthTokenProvider.cs` | 14–309 | Zentraler Tokenprovider; Cookie-Lesen (Z. 98–158), `PrimeCache` (Z. 228–242), Handoff-Property (Z. 33–61) |
| `IAuthTokenProvider` | `FinanceManager.Web/Infrastructure/Auth/IAuthTokenProvider.cs` | 5–25 | Schnittstelle (`GetAccessTokenAsync`, `InvalidateCache`) — beachte: **ohne Namespace** (global) |
| `NoOpAuthTokenProvider` | `FinanceManager.Web/Infrastructure/Auth/NoOpAuthTokenProvider.cs` | 6 | Ersatzimplementierung (z. B. Tests/Design-Time) |
| `CircuitAuthTokenStore` (Singleton) | `FinanceManager.Web/Infrastructure/Auth/CircuitAuthTokenStore.cs` | 11–117 | Single-use-Handoff (60 s TTL, Z. 15) + Per-User-Registry (`SetCurrent`/`TryGetCurrent`) |
| `AuthenticatedHttpClientHandler` (transient) | `FinanceManager.Web/Infrastructure/Auth/AuthenticatedHttpClientHandler.cs` | 9–72 | DelegatingHandler, hängt Bearer-Token an; Tokenabruf mit `CancellationToken.None` (Z. 45); Fehler beim Tokenabruf werden **still verschluckt** (Z. 47–50) → Request geht ohne Auth-Header raus → 401 |
| DI-Registrierung Provider + `"Api"`-HttpClient | `FinanceManager.Web/Extensions/HttpClientExtensions.cs` | 60–94 | `AddScoped<JwtCookieAuthTokenProvider>` (Z. 61), `IAuthTokenProvider`-Alias (Z. 62), `"Api"`-Client mit `UseCookies = false` (Z. 77–86), scoped `HttpClient` mit manuell verkettetem Handler (Z. 87–93), `IApiClient` scoped (Z. 94) |
| `RegisterPersistentService<JwtCookieAuthTokenProvider>(InteractiveServer)` | `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` | 70–72 | Persisted-State-Registrierung am Razor-Components-Builder |
| `CircuitAuthTokenStore` Singleton-Registrierung | `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` | 92 | `AddSingleton<CircuitAuthTokenStore>()` |
| `AddMemoryCache()` (shared IMemoryCache) | `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` | 104 | Standard-`AddMemoryCache()` **ohne SizeLimit** — der Kommentar in `CircuitAuthTokenStore` Z. 43 („configured with a SizeLimit") ist damit faktisch unzutreffend; funktional unproblematisch (Size-Angabe ohne Limit ist legal), aber dokumentationswidrig |
| `AuthController` Login/Register/Logout + `PrimeTokenCache` | `FinanceManager.Web/Controllers/AuthController.cs` | 56–87, 101–148, 157–177, 179–185 | `PrimeCache` läuft auf der **Request-Scope-Instanz**, nicht auf der Circuit-Instanz (Henne-Ei, siehe requirement.md) |
| `JwtRefreshMiddleware` | `FinanceManager.Web/Infrastructure/Auth/JwtRefreshMiddleware.cs` | 45–145 | PrimeCache bei jedem authentifizierten Request (Z. 68–69); Erneuerung **nur** über `GET /api/auth/keepalive` (Z. 88–107) |
| `AuthenticationRedirectMiddleware` | `FinanceManager.Web/Infrastructure/Auth/AuthenticationRedirectMiddleware.cs` | 13–60+ | Übersetzt `ApiAuthenticationRequiredException` im Prerender in 302 nach `/login` — **symptomatisch relevant**: interne 401 beim Prerender äußern sich als erneutes Login-Formular |
| Pipeline-Reihenfolge | `FinanceManager.Web/Extensions/MiddlewarePipelineExtensions.cs` | 64–72, 305–322 | `UsePathBase` → ForwardedHeaders → Pre-Auth → SecurityHeaders/StaticFiles → Auth → Antiforgery → Localization → `JwtRefreshMiddleware` (Z. 316) → `AuthenticationRedirectMiddleware` (Z. 321) |
| `App.razor` Bearer-Authentifizierung im Prerender | `FinanceManager.Web/Components/App.razor` | 149–164 | Explizites `AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme)`, weil Bearer nicht Default-Scheme ist — relevant dafür, ob der Prerender überhaupt authentifiziert läuft und der Handoff-Getter feuert |
| `ApiClient` 401-Verhalten | `FinanceManager.Shared/ApiClient.cs` | 28, 55, 138, 146 | Event `AuthenticationRequired` bei 401; `ApiAuthenticationRequiredException` im Prerender-Pfad |
| `AuthRedirect.razor` konsumiert 401-Event | `FinanceManager.Web/Components/AuthRedirect.razor` | 19, 27–30, 102–127 | Leitet bei 401 im Circuit per `NavigateTo(..., forceLoad: true)` zum Login → erklärt das Symptom „Login-Formular erscheint erneut" |
| `Login.razor` Post-Login-Navigation | `FinanceManager.Web/Components/Pages/Login.razor` | 90 | `Nav.NavigateTo(AuthReturnUrl.Validate(ReturnUrl) ?? "", forceLoad: true)` |
| `auth.js` browserseitiger Login | `FinanceManager.Web/wwwroot/auth.js` | 1–53 | `fmAuthLogin` per `fetch('api/auth/login', credentials: 'same-origin')` — Cookie wird browserseitig gesetzt; Token gelangt **nicht** in den laufenden Circuit |

### Repoweite Nutzung des internen `Api`-HttpClients / `IApiClient`

- `IApiClient` wird scoped in fast alle Blazor-Komponenten injiziert (`AuthRedirect.razor` Z. 4, praktisch alle `Components/Pages/*.razor` und `Components/Shared/*.razor` — dutzende Verwendungsstellen). Alle serverseitigen Datenabrufe des Dashboards (`/api/notifications`, `/api/user/settings/profile`, `/api/home-kpis`, `/api/background-tasks/active`) laufen über denselben scoped `HttpClient` mit `AuthenticatedHttpClientHandler`.
- Der Handler hängt **nur dann** ein Bearer-Token an, wenn `IAuthTokenProvider.GetAccessTokenAsync()` eines liefert; im Circuit ohne `HttpContext` und ohne `_cachedToken` ist das Ergebnis `null` → Request ohne Authorization-Header → serverseitig `Bearer was not authenticated` → 401. Das deckt sich exakt mit dem Produktionslog-Befund.
- 401-Antworten triggern `ApiClient.AuthenticationRequired` (`FinanceManager.Shared/ApiClient.cs` Z. 138/146) → `AuthRedirect` → Login-Redirect-Schleife.

### Tests (Übersicht, Details in 04)

| Bereich | Dateien |
|---|---|
| Tokenprovider/Circuit-Handoff (Unit) | `FinanceManager.Tests/Infrastructure/Auth/JwtCookieAuthTokenProviderTests_Circuit.cs` (10 Facts, u. a. `PersistedTokenKey_RoundTrip_PrimesCircuit`), `JwtCookieAuthTokenProviderTests.cs` (9 Facts), `JwtRenewalTimingTests.cs`, `JwtRefreshServiceTests.cs` |
| Redirect-Middleware/ApiClient (Unit) | `AuthenticationRedirectMiddlewareTests.cs`, `ApiClientAuthenticationRequiredExceptionTests.cs`, `ApiClientTests_PassivePolling.cs` |
| Integration | `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs` (u. a. Z. 195/207 Tokenprovider-Bezug) |
| E2E | `FinanceManager.Tests.E2E/Tests/Auth/AuthenticationFlowPlaywrightTests.cs`, `LoginRateLimitingPlaywrightTests.cs`, `SessionExpiryPlaywrightTests.cs`, `RegistrationGatePlaywrightTests.cs`; Hilfsschicht `FinanceManager.Tests.E2E/Helpers/AuthGateway.cs` |
| **Lücke** | `AuthGateway.LoginAsync` umgeht den UI-Pfad strukturell (`GotoAsync("/")` erzeugt eigenen Dokumentenrequest); `LoginThroughUiAsync` assertiert nur URL-Wechsel/NetworkIdle, **kein** inhaltlicher Backend-Nachweis und keine 401-Überwachung der internen Api-Aufrufe |

## Zentrale strukturelle Befunde (Inventur, keine Ursachenbehauptung)

1. **Der Handoff-Pfad hat drei notwendige Bedingungen, die alle erfüllt sein müssen:** (a) der Prerender-Request muss authentifiziert sein, damit `GetAccessTokenAsync`/Cookie-Pfad den Cache füllt; (b) dieselbe scoped Provider-Instanz muss beim Serialisieren des Persistent State den `PersistedTokenKey`-Getter ausführen; (c) der interaktive Circuit muss den Setter mit demselben Key innerhalb von 60 s aufrufen. Ein Versagen an jeder Stelle führt zum beobachteten Bild — und zwar **still**, weil `AuthenticatedHttpClientHandler` Tokenfehler verschluckt und keine Diagnoselogs existieren.
2. **Der Reifeprozess zwischen rc.3 und rc.6 betrifft genau die Infrastruktur, nicht den Tokenprovider selbst** (`JwtCookieAuthTokenProvider.cs`, `CircuitAuthTokenStore.cs`, `JwtRefreshMiddleware.cs`, `AuthRedirect.razor` sind unverändert). Geändert wurden dagegen: komplette Umstrukturierung von `ProgramExtensions.cs` in Erweiterungsmodule (rc.4, Commit `29e9af14`, PR #677 „maintenance bundle"), CSP-`style-src`-Härtung inkl. Reconnect-Modal-Umbau (PR #679), Login-Rate-Limiting (#678), `Microsoft.IdentityModel.Tokens` 8.23.0 → 8.25.0, SDK-Pinning auf 10.0.100 — Details und Kandidatenbewertung in [inventory/03-version-diff-rc3-rc6.md](inventory/03-version-diff-rc3-rc6.md).
3. **Die Pipeline-/DI-Reihenfolge ist nach dem Refactoring oberflächlich identisch** (Stichprobenvergleich der Reihenfolgen in 03); das Refactoring ist aber flächig genug (375 + 142 + 170 neue Zeilen in drei zentralen Dateien), dass subtile Abweichungen (z. B. Registrierungsreihenfolge scoped Services relativ zu `AddRazorComponents`) nicht per Stichprobe ausgeschlossen werden können — ein vollständiger semantischer Diff von rc.3 `ProgramExtensions.cs` gegen die drei neuen Module ist Teil der Diagnose.
4. **Forwarded-Headers-/Reverse-Proxy-Befund** (leere `ReverseProxy:KnownProxies`/`KnownNetworks` in `appsettings.json` Z. ~157–164 → seit rc.6 `ForwardedHeaders.None`): separater Nebenbefund, in [inventory/03-version-diff-rc3-rc6.md](inventory/03-version-diff-rc3-rc6.md) dokumentiert, nicht Hauptscope.

## Verwandte Vorarbeiten im Repo

- `Docs/features/fix-security-450-461/inventory/` (`token-handling.md`, `auth-registration.md`, `tests.md`) — ältere Inventur desselben Mechanismus (Issues #450/#461), nützlich als Vergleichsstand.
- `Docs/features/task/issue-440-...-anmeldetoken-wird-waehrend-der-tasks.md` — früheres Token-Lifecycle-Problem.
- `Docs/projects/task/issue-675-...-maintenance-bundle/inventory/01-startup-programextensions.md` — Inventur des rc.4-Refactorings selbst.
- `Docs/help/systemverwaltung-und-setup/ablauf-technisch.md` (Z. 34–45, 426–435) — dokumentierter Soll-Ablauf des Login-/Tokenmechanismus.
