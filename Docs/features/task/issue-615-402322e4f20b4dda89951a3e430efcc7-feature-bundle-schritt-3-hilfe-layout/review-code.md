# Code-Review: Issue #628 – Hilfe-Layout-Integration

## Ergebnis

**Keine Befunde.**

## Geprüfte Änderungen (git diff, Arbeitsbaum)

- `FinanceManager.Web/Components/Layout/HelpLayout.razor` – `@layout MainLayout`, `<main>`→`<div>` (verhindert verschachtelte `<main>`-Elemente; `<main class="content">` liefert MainLayout)
- `FinanceManager.Web/Components/Layout/MainLayout.razor` – `_isHelpSection`, `guest-help`-Modifier, begründeter Ausschluss von `help` aus `_useFullWidth` (Zeile 295–297)
- `FinanceManager.Web/Components/App.razor` – Bearer-Authentifizierung vor `_isHelpSurface`-Early-Return (Zeilen 129–141); XSRF-Token, ImportMap, LoadingBar/AuthRedirect, `blazor.web.js`/`auth.js`/`scroll.js` bleiben auf Hilfe übersprungen
- `FinanceManager.Web/Components/LogoutNavButton.razor` – natives Formular `method="post" action="api/auth/logout"` (relativ, `<base href>`-konform), kein `@rendermode`/JS mehr nötig
- `FinanceManager.Web/Controllers/AuthController.cs` – 302 `LocalRedirect(Request.PathBase + "/login")` nur bei `HasFormContentType` (Zeilen 167–170); Cookie-Löschung vor der Verzweigung; fetch/JSON-Caller unverändert 200
- `FinanceManager.Web/wwwroot/css/app.css` – `.nav-action-form { display: contents }`, `.app-shell.guest-help .inner { max-width: 1120px }` (nach `.guest`-Regel, gleiche Spezifität → greift)
- Tests: `HelpSecurityMiddlewareTests` (+3 Facts), `MainLayoutTests` (4 Facts), `LogoutNavButtonTests` (1 Fact), E2E-Scoping `form:has(#login-user)` / `form:has(#change-password-current)` (Anker-IDs in Login.razor:25 / ChangePassword.razor:27 verifiziert)

## Prüfpunkte einzeln

- **Security-Pinning:** intakt. `help` ist bewusst aus `_useFullWidth` ausgenommen → kein `style`-Attribut (null-Werte werden nicht emittiert); HelpLayout/MainLayout emittieren keine Inline-Skripte/Styles; `blazor.web.js`, ImportMap und XSRF-Meta bleiben auf Hilferouten weg. `LoginStatus` (`@rendermode InteractiveServer`) erzeugt nur einen inerten Hydratations-Marker (`<!--Blazor:…-->`-Kommentar) – ohne `blazor.web.js` harmlos.
- **App.razor-Reihenfolge:** korrekt – `_isHelpSurface`-Ermittlung → `HttpContext`-Null-Check → Bearer-`AuthenticateAsync` → Hilfe-Early-Return → XSRF. Bearer läuft jetzt auf allen Oberflächen (inkl. Hilfe), damit `CurrentUser.IsAuthenticated` im MainLayout stimmt.
- **AuthController.Logout:** korrekt. `LocalRedirect` ist PathBase-sicher (lokale URL); `fmAuthLogout`-fetch (ohne Content-Type) → `HasFormContentType=false` → 200. Form-POST ist CSRF-seitig unbedenklich: `api/auth/logout` trägt kein `IAuthorizeData` (Controller ohne `[Authorize]`, `MapControllers()` ohne `RequireAuthorization`) → `CookieCsrfProtectionMiddleware` greift nicht; SameSite=Lax blockt Cross-Site-Posts zusätzlich.
- **MainLayout unter statischem SSR:** sicher. `RegisterLocationChangingHandler`, `LocationChanged`, `LoadingBarService` und `IJSRuntime` (Aufrufe try/catch-geschützt) funktionieren im Prerender – belegt durch `HelpUi_RendersAppShell` (HTTP 200 mit vollständigem Shell-Markup).
- **Anonyme Hilfe:** `AuthReturnUrl.IsPublicPath` enthält `/help`+`/help/*` (AuthReturnUrl.cs:106–107); Guest-Chrome (`.guest .sidebar { display:none }`, `guest-help`→1120px) greift nur bei `!IsAuthenticated` – authentifizierte Nutzer bekommen die volle Rail.
- **Nebenwirkungen:** `LogoutNavButton` hat genau einen Verwendungsort (MainLayout.razor:97); Logout auf interaktiven Seiten läuft über dasselbe Formular → 302 → `/login` (Enhanced Navigation folgt dem Redirect). `fmAuthLogout` bleibt in auth.js erhalten. `IsBlockedPath`/`IsPublicPath` unverändert konsistent.
- **Test-Qualität:** neue Facts assertieren die Kernbehauptungen – Shell-Markup + kein `blazor.web.js` (`HelpUi_RendersAppShell`), relatives Form-Posting (`HelpUi_LogoutForm_PostsToRelativeAuthEndpoint`), 302-vs-200-Vertrag (`AuthLogout_FormPost_RedirectsToLogin`), `active`-Klasse + `guest-help`-Tracking (`MainLayoutTests`), Form-Markup ohne `onclick` (`LogoutNavButtonTests`), Rücknavigation über Rail + Breadcrumb (E2E).
- **Projektregeln:** keine root-absoluten Pfade (`action="api/auth/logout"` relativ; Guard-Regex deckt `action=` ab – Test grün), keine neuen UI-Strings nötig (`Nav_Logout` wiederverwendet), XmlDoc auf neuen Tests/Methoden vorhanden, kein U+FFFD im Diff, CHANGELOG/RELEASE_NOTES zweisprachig gepflegt.

## Hinweise (keine Befunde)

- HelpHub.razor:5–8 / HelpPageView.razor:5–8 verzichten bewusst auf `@rendermode InteractiveServer` (AGENT.md-Ausnahme, im Code begründet und durch Tests gepinnt).
- `help-page.css` `.help-layout { min-height: 100vh }` wirkt jetzt innerhalb `.inner` – rein kosmetisch.
- `@_useFullWidth ? "max-width:none" : null` auf `.inner` kann auf anderen Seiten weiterhin `style="max-width:none"` emittieren – dort greift die weniger strikte Standard-CSP (unsafe-inline), nur auf `/help` nicht.

## Testläufe

- `dotnet test FinanceManager.Tests.Integration --filter "FullyQualifiedName~Help|FullyQualifiedName~Csrf"` → **26/26 bestanden** (11,4 s)
- `dotnet test FinanceManager.Tests --filter "FullyQualifiedName~MainLayout|FullyQualifiedName~LogoutNavButton"` → **5/5 bestanden** (1,3 s)
- E2E-Tests (Playwright) nicht ausgeführt.
