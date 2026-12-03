# Bestandsaufnahme – Schritt 3: Hilfeseiten ins Anwendungslayout integrieren (Issue #628)

Grundlage: `requirement.md` (dieser Ordner). Die projektweite Detail-Bestandsaufnahme liegt unter
`Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/hilfe-layout.md`
(§3 in `inventory.md`) — dieses Dokument verdichtet den Ist-Stand, ergänzt die Auth-/CSP-Analyse
und trifft die Variantenfestlegung für den Plan.

## 1. Beteiligte Dateien

| Datei | Rolle | Schlüsselstellen |
|---|---|---|
| `FinanceManager.Web/Components/Pages/HelpHub.razor` | Hilfe-Übersicht `@page "/help"` | `@layout HelpLayout` Z. 2; kein `@rendermode` |
| `FinanceManager.Web/Components/Pages/HelpPageView.razor` | Hilfe-Detail `@page "/help/view/{*HelpPath}"` | `@layout HelpLayout` Z. 2; Breadcrumb Z. 35–39 |
| `FinanceManager.Web/Components/Layout/HelpLayout.razor` | Standalone-Layout (7 Zeilen): nur `<main class="help-layout">` + Skip-Link | komplett Z. 1–7 |
| `FinanceManager.Web/Components/Layout/MainLayout.razor` | App-Shell: Sidebar-Rail, Topbar, Mobile-Chrome | Markup Z. 9–140; Guest-Zweig Z. 111–116; `UpdateChrome` Z. 230–303 |
| `FinanceManager.Web/Components/App.razor` | Root-HTML inkl. `_isHelpSurface`-Sonderbehandlung | Flag Z. 108/113–115; Skript-Ausnahmen Z. 70–93; Bearer-Auth Z. 128–135; XSRF-Token Z. 137 |
| `FinanceManager.Web/Components/Routes.razor` | `DefaultLayout="typeof(MainLayout)"` | Z. 5 |
| `FinanceManager.Web/Components/LoginStatus.razor` | Versionsanzeige + Login-/Change-Password-Link | `@rendermode InteractiveServer` Z. 3 |
| `FinanceManager.Web/Components/LogoutNavButton.razor` | Logout-Button mit `@onclick` → `fmAuthLogout` JS | `@rendermode InteractiveServer` Z. 2; Button Z. 7–10 |
| `FinanceManager.Web/Controllers/AuthController.cs` | `POST api/auth/logout` löscht `FinanceManager.Auth`-Cookie | Z. 150–162; kein `[Authorize]` am Controller (Z. 17–18) |
| `FinanceManager.Web/Controllers/HelpController.cs` | `api/help`-Endpunkte (HTML, Markdown, Search-Index) | `[Route("api/help")]` Z. 13 |
| `FinanceManager.Web/Services/Help/HelpSecurityPolicy.cs` | Hilfe-CSP + Pfad-Klassifikation | CSP Z. 11–12; `IsHelpPath` Z. 19–23; `IsStaticHelpAssetPath` Z. 30–39 |
| `FinanceManager.Web/Services/CurrentUserService.cs` | `IsAuthenticated` aus `HttpContext.User` | Z. 46, 57 |
| `FinanceManager.Web/Infrastructure/Auth/AuthReturnUrl.cs` | Public-Path-Allowlist | `IsPublicPath` Z. 97–110 (`/help`, `/help/*`); `IsBlockedPath` Z. 155–166 |
| `FinanceManager.Web/Infrastructure/CookieCsrfProtectionMiddleware.cs` | CSRF nur bei cookie-auth POST auf autorisierte Endpunkte | `RequiresValidation` Z. 48–74 |
| `FinanceManager.Web/ProgramExtensions.cs` | Middleware-Pipeline | Hilfe-CSP Z. 740–759; Manifest-Guard Z. 761–783; `UseStaticFiles` Z. 788; `UseAuthentication`/`UseAuthorization` Z. 801–802; `MapRazorComponents<App>().AddInteractiveServerRenderMode()` Z. 821 |
| `FinanceManager.Web/wwwroot/help/js/help-search.js` | Clientseitige Hilfesuche (`HelpPageManager`) | Init Z. 155–163; fetch `api/help/search-index/{lang}.json` relativ Z. 26 |
| `FinanceManager.Web/wwwroot/help/css/help-page.css` | Hilfe-Styles (`.help-layout`, `.help-shell` `width: min(1120px, …)`), global eingebunden | `App.razor:35` |
| `FinanceManager.Web/wwwroot/css/app.css` | Shell-Styles | `.inner` max-width 1200px Z. 312–315; Guest-Block Z. 322–335 (`.inner` 440px Z. 332) |
| `FinanceManager.Web/Resources/Pages.{resx,de.resx,en.resx}` | `Nav_Help` Z. 1347, `Help_SkipToSearch` Z. 3008 | vorhanden, keine neuen Keys nötig |
| `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs` | **pinnen die statische Hilfe-Architektur** | CSP-Theorie Z. 40–52; „kein blazor.web.js/Inline-Script" Z. 64–80 |
| `FinanceManager.Tests.E2E/Tests/Help/HelpPagePlaywrightTests.cs` | Hilfe-E2E (anonyme Session!) | 13 Topic-Cards, Hub→Detail→zurück |
| `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs` | Guard gegen root-absolute URLs | alle Hilfe-Links sind bereits relativ |

## 2. Routing-/Layout-Mechanik (Ist)

- `Routes.razor:5` setzt `DefaultLayout = MainLayout`; `HelpHub`/`HelpPageView` übersteuern das mit `@layout HelpLayout` (jeweils Z. 2).
- `HelpLayout.razor` rendert ausschließlich `<main class="help-layout">` + Skip-Link `href="help#helpSearch"` (relativ, PathBase-konform) — keine Sidebar, keine Topbar. Genau das ist der Issue-Befund.
- Beide Hilfe-Seiten haben **kein** `@rendermode` → statisches SSR. `App.razor` erzwingt das zusätzlich: Für `help`/`help/*` (`_isHelpSurface`, Z. 113–115) werden `<ImportMap/>` (Z. 70–73), `<LoadingBar/>`/`<AuthRedirect/>` (Z. 78–82), `auth.js`, `scroll.js` und `blazor.web.js` (Z. 84–89) **nicht** ausgeliefert; stattdessen `help/js/help-search.js` (Z. 90–93). Es existiert also bewusst kein Blazor-Circuit auf der Hilfe.
- `MainLayout.razor`:
  - `UpdateChrome` (Z. 230–303) kennt `"help"` bereits als Sektionstitel → `L["Nav_Help"]` (Z. 285); der Hilfe-Eintrag in der Rail existiert (`NavLink href="help"` Z. 90–95).
  - Nav-Links nur bei `CurrentUser.IsAuthenticated` (Z. 16); sonst nur Brand + `LoginStatus` (Z. 111–116).
  - `_isGuest = !CurrentUser.IsAuthenticated` (Z. 291) → CSS `.app-shell.guest` blendet `.sidebar`/`.topbar` aus und begrenzt `.inner` auf 440px (`app.css:322–335`).
  - `_useFullWidth` (Z. 294–302) enthält `"help"` **nicht** → Inline-Attribut `style="max-width:none"` (Z. 135) wird auf Hilfe nicht emittiert — korrekt, denn die Hilfe-CSP (`style-src 'self'` ohne `unsafe-inline`) blockt Style-Attribute.
  - Keepalive/JS-Interop läuft nur in `OnAfterRenderAsync` (Z. 181–200) — wird bei statischem SSR nie aufgerufen; `Nav.RegisterLocationChangingHandler` (Z. 161) ist unter Prerender harmlos (gleiche Codepfade wie beim heutigen Prerender aller Seiten — unter `AddInteractiveServerRenderMode` ist der SSR-`NavigationManager` ohnehin `RemoteNavigationManager`, dotnet/aspnetcore#50260).

## 3. Authentifizierungskontext

- `/help` und `/help/*` sind explizit öffentlich (`AuthReturnUrl.IsPublicPath` Z. 106–107) und als Return-URL gesperrt (`IsBlockedPath` Z. 161–162). Der bestehende E2E-Test ruft `/help` anonym auf — öffentliche Erreichbarkeit bleibt.
- Default-Auth-Scheme ist `Identity.Application` (Cookie `FinanceManager.Identity` via `AddIdentity`, `ProgramExtensions.cs:383–394`); das eigentliche Login-Token ist ein JWT im Cookie `FinanceManager.Auth`, das über das **Bearer**-Scheme validiert wird (`AddJwtBearer` Z. 311–371, inkl. `OnTokenValidated` mit `UserManager`-Checks).
- Folge: `HttpContext.User` ist nach `UseAuthentication` **anonym**, bis `App.razor:128–135` explizit `HttpContext.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme)` ausführt. Genau dieser Schritt wird heute für die Hilfe übersprungen (`_isHelpSurface`-Early-Return Z. 116–119).
- **Konsequenz für die Integration:** `CurrentUserService.IsAuthenticated` (`CurrentUserService.cs:46,57`) liest `HttpContext.User` — ohne Bearer-Authenticate würde `MainLayout` auf Hilfeseiten auch für angemeldete Nutzer den Guest-Zweig rendern. Die Bearer-Authentifizierung muss daher für Hilfe-Pfade mitlaufen (das user-gebundene `_xsrfToken` ist dagegen weiterhin entbehrlich — keine Circuit-POSTs).
- `CookieCsrfProtectionMiddleware` verlangt `RequestVerificationToken` nur für unsafe Methoden auf Endpunkten mit `IAuthorizeData` (Z. 65–73); `api/auth/logout` trägt keins → ein Plain-Form-POST ist zulässig.

## 4. Gepinnte Sicherheitsarchitektur (verbindlich!)

`FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs` sichert den Security-Hardening-Stand (Commit `c40d2ff5`, Findings #450–#461) testseitig ab:

- `HelpRoutes_IncludeRestrictiveContentSecurityPolicy` (Z. 40–52): jede Hilfe-Route (`/help`, `/help/view/…`, Assets, `api/help`) muss die restriktive CSP liefern — `script-src 'self'`, **`DoesNotContain("'unsafe-inline'")`**.
- `HelpUi_RendersWithoutInlineScriptsUnderRestrictiveCsp` (Z. 64–80): das gerenderte Hilfe-HTML darf **kein** `_framework/blazor.web.js`, kein `<script type="importmap"` und keine Inline-`<script>`s enthalten.
- Statische Hilfe-Assets sind über `help-assets.sha256` integritätsgeschützt (`ProgramExtensions.cs:761–783`, `HelpSecurityPolicy.IsStaticHelpAssetPath` — nur Pfade **mit** Extension; Hilfe-Routen sind extensionslos, `TryNormalizeHelpPath`-Segmente enthalten keine Punkte, `HelpDocumentPathResolver.cs:33–64`).

Jede Lösung, die `blazor.web.js` oder Inline-Skripte/-Styles auf der Hilfe-Surface erfordert, kollidiert mit diesen Tests **und** mit der bewusst errichteten Sicherheitsgrenze (sanitisiertes Markdown-Inhalt + strikte CSP als Defense-in-Depth).

## 5. Lösungsoptionen und Empfehlung

### (a1) Hilfe-Seiten voll interaktiv unter MainLayout

`@rendermode InteractiveServer` + `blazor.web.js`/`auth.js`/`scroll.js`/`ImportMap`/`LoadingBar`/`AuthRedirect` auf Hilfe freigeben.

- Verletzt `HelpSecurityMiddlewareTests` (blazor.web.js-Verbot, `'unsafe-inline'`-Verbot: `ImportMap` emittiert Inline-Importmap, `style`-Attribute in `MainLayout.razor:135`).
- Erfordert Aufweichung von `HelpSecurityPolicy.ContentSecurityPolicy` auf (nahezu) die globale CSP → Aufgabe der Defense-in-Depth-Grenze für gerenderte Hilfeinhalte.
- Anonyme Besucher öffnen Circuits + erhalten XSRF-Token — größere Angriffs-/Ressourcenfläche ohne fachlichen Nutzen (Hilfeinhalte sind statisch).
- **Verworfen.**

### (a2) Hilfe-Seiten unter MainLayout, statisches SSR beibehalten — **Empfehlung**

`HelpLayout` wird zum **verschachtelten Layout** (`@layout MainLayout`) — Blazor unterstützt Layout-Nesting; die Seiten bleiben unverändert (`@layout HelpLayout` bleibt) und statisch.

- MainLayout rendert unter statischem SSR problemlos: DI-Injektionen (`ICurrentUserService`, `NavigationManager`, `LoadingBarService`, `IJSRuntime`) resolve normal; `OnAfterRenderAsync`/JS-Interop wird nicht ausgelöst; der Pfad ist derselbe wie beim heutigen Prerender aller Seiten.
- `NavLink`s, Hamburger (`#nav-toggle`-Checkbox, rein CSS) und `nav-collapse-toggle` (`financeManager.nav` in global geladenem `financeManager.js`) funktionieren ohne Circuit.
- Bedingung: Bearer-Authenticate in `App.razor` auch auf Hilfe-Pfaden ausführen (sonst Guest-Chrome trotz Login).
- Offener Punkt (einzige echte Lücke): `LogoutNavButton` (`@onclick` → `fmAuthLogout`) wäre ohne Circuit **toter Button**. Lösung: Umbau auf Plain-`<form method="post" action="api/auth/logout">` + `LocalRedirect` nach Login im `AuthController.Logout` — funktioniert statisch **und** interaktiv identisch (heute ohnehin `NavigateTo("login", forceLoad: true)` = Voll-Reload). `LoginStatus` ist statisch funktionsfähig (Version + Links).
- Guest-Fall (anonyme Hilfe-Nutzung, explizit public): `.app-shell.guest` zeigt nur Brand + Login-Link und `.inner` 440px — zu schmal für Hilfeinhalte → kleine Erweiterung (`guest-help`-Modifier + CSS-Regel).
- Hält alle Sicherheitstests grün: kein `blazor.web.js`, kein Inline-Script/Style, CSP unverändert, `help-search.js` lädt weiter im `_isHelpSurface`-Zweig.

### (b) HelpLayout um eigene Menüleiste erweitern

- Dupliziert das Rail-/Chrome-Markup aus `MainLayout` → Drift-Risiko (exakt die Fehlerklasse, die zweimal PathBase-Brüche verursachte: Fixes `0890dd16`/`23898593`/`0ba3b200`, Redesign-Rückfall PR #591).
- Dieselben Auth-/Logout-Probleme wie (a2), aber ohne Pflegegewinn.
- **Verworfen.**

**Festlegung: Variante (a2)** — `HelpLayout` als verschachteltes Layout unter `MainLayout`; Bearer-Auth auf Hilfe freigeben; `LogoutNavButton` auf Form-POST umstellen; Guest-Breite für Hilfe ausdehnen. Kein Circuit, keine CSP-Änderung, alle gepinnten Tests bleiben gültig.

## 6. Risiken / zu verifizierende Punkte

- `<form>`-Logout ändert `AuthController.Logout`-Antwort für Form-Posts (302 statt 200); `fetch`-Aufrufer (`auth.js fmAuthLogout`, `AuthGateway`) folgen Redirects transparent — abzusichern über bestehende Auth-E2E.
- `MainLayout` injiziert `LoadingBarService` (msTools.Web.Blazor) — im SSR vorhanden; `StartAsync`/`StopAsync` werden ohne `LocationChanging`-Events nicht getriggert.
- Verschachteltes Layout: `<main>` im `HelpLayout` muss zu `<div>` werden (MainLayout liefert bereits `<main class="content">`; doppelte Landmarken wären invalid).
- Kein Inline-`style`-Attribut auf der Hilfe-Surface erzeugen (CSP `style-src 'self'`): `"help"` **nicht** in `_useFullWidth` aufnehmen — `.help-shell` begrenzt die Breite selbst (1120px ≪ `.inner` 1200px).
- `RazorRootAbsolutePathTests`: alle neuen Attribute relativ halten (`action="api/auth/logout"`, `href="help…"`).
- Mobiles Verhalten: `.mobile-topbar`/Hamburger funktionieren ohne JS (Checkbox-Hack); Sidebar-`nav-collapse-toggle` via `financeManager.js` (wird global geladen, `App.razor:10`).
