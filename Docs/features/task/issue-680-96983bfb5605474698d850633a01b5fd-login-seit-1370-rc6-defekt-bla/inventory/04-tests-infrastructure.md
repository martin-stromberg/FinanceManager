# Detail 04: Tests, Testlücken, Build-/Testkommandos und E2E-Infrastruktur

## Unit-Tests (`FinanceManager.Tests`)

| Datei | Abdeckung |
|---|---|
| `Infrastructure/Auth/JwtCookieAuthTokenProviderTests_Circuit.cs` | 10 Facts zum Circuit-/Handoff-Verhalten: `PersistedTokenKey_RoundTrip_PrimesCircuit` (Z. 56), `…_SingleUse_SecondConsumerGetsNoToken` (Z. 76), `…_UnknownOrExpiredKey_YieldsNoToken` (Z. 95), `…_ExpiredToken_IsRejected` (Z. 106), `GetAccessTokenAsync_ExpiringCache_PullsNewerTokenFromRegistry` (Z. 120), `…_RegistryTokenOfOtherSubject_IsIgnored` (Z. 137), `…_ExpiredCache_AdoptsRegistryToken` (Z. 153), `…_AfterInvalidation_DoesNotRestoreToken` (Z. 169) u. a. — **testet Getter/Setter direkt auf Instanzen, nicht den echten Blazor-Persisted-State-Serialisierungspfad** |
| `Infrastructure/Auth/JwtCookieAuthTokenProviderTests.cs` | 9 Facts: Cookie-Pfad mit HttpContext, Refresh, Invalidate |
| `Infrastructure/Auth/JwtRenewalTimingTests.cs` | Renewal-Fenster/Timing (Z. 58/99 Provider-Bezug) |
| `Infrastructure/Auth/JwtRefreshServiceTests.cs`, `JwtTokenServiceTests.cs`, `JwtOptionsValidatorTests.cs` | Token-Erzeugung/-Erneuerung/-Konfiguration |
| `Infrastructure/Auth/AuthenticationRedirectMiddlewareTests.cs` | Redirect-Middleware inkl. PathBase-Verhalten |
| `Infrastructure/Auth/ApiClientAuthenticationRequiredExceptionTests.cs`, `ApiClientTests_PassivePolling.cs` | 401-Event/Throw-Pfad des `ApiClient` |
| `Controllers/UserSettingsControllerTests.cs` (Z. 45/70), `Controllers/UserImportSplitSettingsControllerTests.cs` (Z. 60) | Controller nutzen `IAuthTokenProvider.InvalidateCache` nach Profil-/Sprachänderung |
| `EnumCoverageTests` | projektweite Enum-Abdeckung (AGENT.md-Vorgabe, nicht auth-spezifisch) |

## Integrations-Tests (`FinanceManager.Tests.Integration`, `…Integration.ApiClient`)

- `ApiClient/ApiClientAuthTests.cs` (u. a. Z. 195/207): API-Auth-Verhalten über `WebApplicationFactory`-artige Hosts — prüft Bearer-/Cookie-Auth gegen die echte Pipeline, **aber nicht den Blazor-Circuit-Handoff** (kein Prerender/Circuit in dieser Testart).
- 30+ weitere `ApiClient*Tests.cs` decken die API-Oberfläche ab, alle mit direkt gesetztem Auth-Cookie/Token — sie können den internen serverseitigen Api-Client-Pfad (Circuit ohne HttpContext) strukturell nicht abbilden.
- `UpdateControllerIntegrationTests.cs` (Z. 600) referenziert Tokenprovider nur am Rande.

## E2E-Tests (`FinanceManager.Tests.E2E`)

### Infrastruktur

- Fixtures (`Infrastructure/`): `PlaywrightWebAppFixture` (Hauptfixture, Kestrel-Host + Playwright-Browser, Collection `PlaywrightCollection`), `PathBaseWebAppFixture` (**existiert** — erlaubt PathBase-/Reverse-Proxy-nahe Prüfung, relevant für Produktionskonfiguration `/finance`), `LoginRateLimitingWebAppFixture`+Collection, `SessionExpiryWebAppFixture`, `RegistrationGateWebAppFixture`, `CspProductionWebAppFixture`+`CspProductionCollection` (Produktions-CSP), `BudgetDemoDataCollection`.
- Browser-Engine: `PlaywrightBrowserEngine`/`PlaywrightBrowserSession`; Helfer in `Helpers/`: `AuthGateway`, `TestUserSeeder`, `TestAuthCookieHelper`, `BrowserApiHelper`, `HomePageGateway`, `SessionExpiryProbe`, CSP-Hilfen.
- Konfiguration über `E2E:*`-Schlüssel, u. a. `E2E:DisableHttpsRedirection`, `E2E:AccountStatisticsFaultInjectionEnabled` (`MiddlewarePipelineExtensions.cs` Z. 171/189).

### Auth-Testdateien (`Tests/Auth/`)

| Datei | Inhalt |
|---|---|
| `AuthenticationFlowPlaywrightTests.cs` | Register/Login/Logout über UI (auch mobile Viewport), Expired-Session-Redirect mit returnUrl-Rückkehr, Keepalive-/Session-Refresh-Verhalten |
| `LoginRateLimitingPlaywrightTests.cs` | 429-Verhalten des Login-Endpunkts |
| `SessionExpiryPlaywrightTests.cs` | Sessionablauf/Security-Stamp-Invalidierung |
| `RegistrationGatePlaywrightTests.cs` | Self-Registration-Gate |
| `ChangePasswordWellKnownPlaywrightTests.cs` | change-password-Well-known |

### Dokumentierte Testlücke (Kerndetail des Issues)

`FinanceManager.Tests.E2E/Helpers/AuthGateway.cs`:

- **`LoginAsync`** (ab Z. 49): navigiert nach `/login`, füllt die Felder — sendet den Login dann aber über `BrowserApiHelper.PostJsonAsync` **direkt per Fetch** und navigiert anschließend explizit `GotoAsync("/")` + `WaitForLoadStateAsync(NetworkIdle)`. Dieser explizite Dokumentenrequest erzeugt garantiert einen frischen Prerender-Pfad — er **überdeckt strukturell** den Handoff-Fehler, weil er nicht das produktive Nach-Login-Navigationsverhalten (`NavigateTo("", forceLoad: true)` aus dem laufenden Login-Circuit) abbildet.
- **`LoginThroughUiAsync`** (Z. 69+): echter UI-Submit über `form:has(#login-user) button[type=submit]` nach Interaktivitätsprobe (`WaitForLoginInteractivityAsync` wartet auf Validierungs-Roundtrips als Circuit-Nachweis). Verifiziert aber nur `WaitForURLAsync` (weg von `/login`) + `NetworkIdle` — **keine** inhaltliche Assertion, dass Dashboard-Daten tatsächlich über den serverseitigen Api-Client geladen wurden, und **keine** 401-Überwachung interner `/api/*`-Aufrufe.
- Genau hier setzt Akzeptanzszenario 3/4 an: E2E-Test mit echtem UI-Login + Warten auf echten Backend-Wert bzw. Response-Überwachung auf interne 401.

## Build-/Testkommandos

Aus `Docs/development.md` und Repo-Struktur:

| Zweck | Kommando |
|---|---|
| Build | `dotnet build FinanceManager.sln` (development.md Z. 32) |
| Tests gesamt | `dotnet test FinanceManager.sln` (development.md Z. 200) — Microsoft.Testing.Platform-Runner (`global.json` `test.runner`) |
| Unit | `dotnet test FinanceManager.Tests` |
| Integration | `dotnet test FinanceManager.Tests.Integration` (ApiClient-Hosts fahren echte Pipeline) |
| E2E | `dotnet test FinanceManager.Tests.E2E` — erfordert Playwright-Browser (`Microsoft.Playwright`, development.md Z. 195; ggf. `pwsh bin/.../playwright.ps1 install` bzw. CI-Workflow beachten; rc.6 enthielt CI-Fix `33738a87` „Playwright-Browserversion") |
| Node-seitige JS-Tests | `scripts/*.test.mjs` (u. a. `fm-reconnect-modal.test.mjs` — Reconnect-Modal ist separat node-getestet) |
| EF-Migrationen | `dotnet ef migrations add <Name>` (nur so, AGENT.md) |

SDK: `global.json` pinnt `10.0.100` (`rollForward: latestFeature`), TFM `net10.0`. CI/CD-Beschreibung in `CI-CD.md`; Release-Automation `release.config.js`.

## Bewertung der Abdeckung gegen die Akzeptanzszenarien

- Der **Persisted-State-Handoff ist nur komponentennah unit-getestet** (Getter/Setter), nicht über die echte Blazor-Serialisierung (`<persisted-component-state>` im HTML → Circuit-Start). Kein Test erzeugt einen echten Prerender+Circuit-Zyklus.
- Kein Test prüft, **welche Provider-Instanz** der Persisted-State-Mechanismus im Verhältnis zum Prerender-Request-Scope verwendet (Hypothese 3).
- Kein Test fährt die Produktionskonfiguration (Linux + Reverse Proxy + `PathBase`); `PathBaseWebAppFixture` ist der nächstliegende vorhandene Baustein — ob er Forwarded-Headers/Caddy-Verhalten abbildet, ist zu prüfen.
- Es existiert **keine serverseitige Diagnose-Instrumentierung** für die im Issue geforderten Beobachtungen (PersistedTokenKey gesetzt? Setter aufgerufen? `_cachedToken` vorhanden? Registry-Eintrag? Cookie beim Dashboard-Prerender gesehen?) — weder im Produktivcode noch als Testhook.
