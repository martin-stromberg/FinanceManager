# Detail 02: Login-/Logout-/Register-Fluss, Enhanced Navigation und Prerender-Verhalten

## Akteure und Fluss

```
Login.razor (Circuit) ──JS──> auth.js fmAuthLogin ──fetch──> POST /api/auth/login
                                                                │ AuthController.LoginAsync
                                                                │  ├─ Cookie FinanceManager.Auth (HttpOnly, SameSite=Lax, Path=/)
                                                                │  └─ PrimeTokenCache → PrimeCache auf Request-Scope-Instanz
                                                                │      (+ Registry-Eintrag SetCurrent(userId))
Login.razor <──ok──┘
   │ Nav.NavigateTo(returnUrl ?? "", forceLoad: true)     ← Z. 90
   ▼
vollständiger Dokumentenreload (erwartet) → Prerender von /
   │ App.razor: explizite Bearer-Authentifizierung (Z. 149–164)
   │ Datenladende Komponenten → IApiClient → AuthenticatedHttpClientHandler
   │   → GetAccessTokenAsync: HttpContext vorhanden → Cookie gelesen → Cache gefüllt
   │ PersistedState-Serialisierung: PersistedTokenKey-Getter → Handoff-Key in die Seite
   ▼
interaktiver Circuit startet (SignalR /_blazor)
   │ PersistentState-Deserialisierung: Setter löst Key via CircuitAuthTokenStore auf
   │   → _cachedToken im Circuit → alle internen Api-Aufrufe mit Bearer-Token
   ▼
Dashboard lädt /api/notifications, /api/user/settings/profile, /api/home-kpis, ...
```

## Einzelbefunde pro Komponente

### `AuthController` — `FinanceManager.Web/Controllers/AuthController.cs`

- `LoginAsync` (Z. 56–87): bei Erfolg Cookie mit `Secure = Request.IsHttps` (Z. 78) — **hinter TLS-terminierendem Proxy ohne verarbeitete `X-Forwarded-Proto`-Header ist `Request.IsHttps == false`** → Cookie ohne `Secure`-Flag. Funktional kein Blocker (eher Sicherheitsaspekt), aber ein Indikator, dass der Forwarded-Headers-Nebenbefund den Auth-Pfad berührt. Seit rc.6 zusätzlich `[EnableRateLimiting(RateLimitPolicies.AuthLogin)]` (Z. 54) — Partitionierung per IP; ohne Forwarded-Headers alle externen Benutzer gemeinsam über `::1` (siehe Detail 03).
- `PrimeTokenCache` (Z. 179–185) primed die **Request-Scope-Instanz** — für den späteren Circuit wertlos, außer über die Registry (`SetCurrent`), die wiederum die UserId voraussetzt (Henne-Ei, Detail 01).
- `RegisterAsync` (Z. 101–148) analog; `Logout` (Z. 157–177) löscht das Cookie, bei Form-Post 302 nach `{PathBase}/login` (Z. 173), bei fetch 200.

### `Login.razor` — `FinanceManager.Web/Components/Pages/Login.razor`

- `@rendermode InteractiveServer` (Z. 2) — das Formular läuft also selbst in einem (unauthentifizierten) Circuit; der Login POST geht **nicht** über den internen Api-Client, sondern per JS-Interop an `fmAuthLogin` (Z. 76). Das Cookie wird ausschließlich browserseitig gesetzt; der Login-Circuit selbst erhält nie ein Token.
- Z. 90: `Nav.NavigateTo(AuthReturnUrl.Validate(ReturnUrl) ?? "", forceLoad: true)` — `forceLoad: true` erzwingt einen vollständigen Dokumentenreload und **umgeht Enhanced Navigation**. `""` als Ziel navigiert zur Basis-URL. Offen (requirement.md Z. 64): ob `NavigateTo("", forceLoad: true)` produktiv hinter `PathBase=/finance` die erwartete URL erzeugt.
- Z. 49–50: `returnUrl` kommt als Query-Parameter; Validierung in `FinanceManager.Web/Infrastructure/Auth/AuthReturnUrl.cs` (`Validate`, `BuildLoginUrl`, `FromNavigationUri`, `IsPublicPath`).

### `auth.js` — `FinanceManager.Web/wwwroot/auth.js`

- `fmAuthLogin` (Z. 1–29): relativer Pfad `api/auth/login` (kein root-absoluter Pfad — konform zur AGENT.md-Regel), `credentials: 'same-origin'` — Set-Cookie wird akzeptiert. Liefert `{ ok, status, code, error }` (status/code seit rc.6 für 429-Handling).
- `fmAuthLogout` (Z. 31–41), `fmAuthIsAuthenticated` (Z. 43–53) — letzteres prüft browserseitig `api/user/settings/profile` (Cookie-gestützt, nicht Bearer) und wird von `AuthRedirect.razor` als Fallback genutzt.

### `AuthRedirect.razor` — `FinanceManager.Web/Components/AuthRedirect.razor`

- Im Circuit: abonniert `Nav.LocationChanged` und `ApiClient.AuthenticationRequired` (Z. 18–19). Bei nicht-authentifiziertem Zustand auf geschützten Pfaden → `NavigateTo(loginUrl, forceLoad: true)` (Z. 126). `IsAuthenticatedAsync` (Z. 129–144) prüft zuerst `CurrentUser.IsAuthenticated`, dann JS-Fallback `fmAuthIsAuthenticated` (Cookie-Pfad!). **Auffällig:** Ein Circuit kann damit als „authentifiziert" gelten (Cookie ok), während der interne Api-Client weiterhin 401 erhält (kein Bearer) — der Redirect entsteht dann nicht durch `CheckRedirectAsync`, sondern durch das 401-Event der einzelnen Datenaufrufe.
- Wird nur auf nicht-Help-Surfaces gerendert (`App.razor` Z. 92–96).

### `JwtRefreshMiddleware` — `FinanceManager.Web/Infrastructure/Auth/JwtRefreshMiddleware.cs`

- Läuft **nach** Authentication/Authorization/Antiforgery/Localization in der Pipeline (`MiddlewarePipelineExtensions.cs` Z. 316).
- Bei **jedem** authentifizierten Request (Bearer-Header oder Cookie, Z. 152–168) wird der Provider des Request-Scopes geprimed (Z. 68–69) — inklusive Registry-Publikation via `PrimeCache`. Das heißt: jeder browserdirekte API-Aufruf mit Cookie hält die Registry aktuell.
- Erneuerung nur über `GET /api/auth/keepalive` (Z. 88–107) — passive Hintergrund-Polls verlängern die Session nicht (gewollt).

### Enhanced Navigation / forceLoad / Prerender

- Repoweite forceLoad-Verwendungen (Auszug): `AuthRedirect.razor` Z. 72/118/126, `Login.razor` Z. 64/90, `Register.razor` Z. 143, `CardPage.razor` Z. 348/496/501, `ListPage.razor` Z. 284/286, `BudgetReport.razor` Z. 97. Hilfsfunktion `IsHelpSurfaceUri` steuert forceLoad bei Help-Links (`NavigationManagerExtensions.cs`).
- Explizites Enhanced-Nav-Opt-out nur an einer Stelle: `MainLayout.razor` Z. 91 `data-enhance-nav="false"` (Help-Link).
- `blazor.web.js` wird in `App.razor` Z. 104 eingebunden; **kein** globales Abschalten von Enhanced Navigation erkennbar. Enhanced Navigation ist in Blazor standardmäßig für `<a>`-Navigation aktiv — für den Login-Pfad aber unerheblich, weil `NavigateTo(..., forceLoad: true)` einen echten Browser-Reload auslösen **sollte**. Ob das in der beobachteten Produktionskonstellation tatsächlich geschieht, ist eine offene Diagnosefrage (Hypothese 2); der `blazor-enhanced-nav: allow`-Response-Header belegt lediglich, dass Enhanced Navigation generell verfügbar ist.
- Prerender: `MapRazorComponents<App>().AddInteractiveServerRenderMode()` (`MiddlewarePipelineExtensions.cs` Z. 332) ohne erkennbare Prerender-Deaktivierung → klassischer Prerender+Circuit-Lebenszyklus, auf dem der gesamte `PersistedTokenKey`-Handoff aufbaut.
- `ReconnectModal`/`fm-reconnect-modal.js` (neu seit rc.4–rc.6, PR #679): Circuit-Reconnect-UI; Timing-/Lifecycle-Eingriff in den Circuit-Start — im Diff als Kontext zu Hypothese 5 vermerkt (kein Beleg).

### Pipeline-Reihenfolge (auth-relevant, aktuell)

`MiddlewarePipelineExtensions.cs` `ConfigureMiddleware` (Z. 64–72):

1. `UsePathBaseRouting` (Z. 76–96) — inkl. explizitem `UseRouting()`-Fix für `/_blazor` unter PathBase (Z. 94, Verweis auf dotnet/aspnetcore#48370)
2. `UseTrustedForwardedHeaders` (Z. 100–151)
3. Pre-Auth: RequestLogging → IpBlock → RateLimiter → MCP-KillSwitch → HttpsRedirection → ExceptionHandler/HSTS bzw. DeveloperExceptionPage (Z. 155–206)
4. Security-Headers/CSP via `OnStarting` (Z. 210–301) + StaticFiles
5. `UseAuthentication` → `UseAuthorization` → `UseAntiforgery` → `CookieCsrfProtectionMiddleware` → Localization → `JwtRefreshMiddleware` → `AuthenticationRedirectMiddleware` (Z. 305–322)
6. Endpoints: `MapStaticAssets`, `MapRazorComponents<App>().AddInteractiveServerRenderMode()`, `/api/antiforgery`, `MapControllers`, MCP (Z. 326–348)

Die Reihenfolge ist in rc.3 (`ProgramExtensions.cs` Z. 639–855) **identisch** — siehe Detail 03.
