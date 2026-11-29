# Umsetzungsplan – Schritt 3: Hilfeseiten ins Anwendungslayout integrieren (Issue #628)

Branch: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout`
(Basis: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle`)

Grundlage: `requirement.md` und `inventory.md` (dieser Ordner), Projekt-Bestandsaufnahme
`Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/hilfe-layout.md`.

## Zielbild und Umsetzungsvariante

Hilfeseiten (`/help`, `/help/view/…`) rendern im regulären App-Chrome: Sidebar-Rail mit allen
Menüeinträgen (angemeldet) bzw. Brand + Login-Link (anonym), Topbar mit Sektionstitel „Hilfe",
Mobile-Hamburger. Die Hilfe bleibt **statisch gerendert ohne Blazor-Circuit** — die gepinnte
Sicherheitsgrenze (`HelpSecurityMiddlewareTests`: keine `blazor.web.js`, keine Inline-Skripte,
restriktive CSP ohne `unsafe-inline`) bleibt unverändert.

**Festlegung: Variante (a2) — `HelpLayout` als verschachteltes Layout unter `MainLayout`, statisches SSR.**
Begründung siehe `inventory.md` §5; Kurzfassung:

- (a1) Voll interaktiv würde `blazor.web.js` + `unsafe-inline` in der Hilfe-CSP erfordern — bricht
  zwei gepinnte Security-Tests und erodiert die Defense-in-Depth-Grenze für sanitisiertes Markdown.
- (b) Duplizierte Menüleiste im `HelpLayout` erzeugt Drift-Risiko (bekannte Fehlerklasse,
  PathBase-Rückfälle `0890dd16`/`23898593`, PR #591).
- (a2) nutzt `MainLayout` unverändert; die Seiten (`HelpHub`, `HelpPageView`) brauchen **keine**
  Änderung — sie behalten `@layout HelpLayout`, das Nesting erledigt die Integration.

## Konkrete Änderungen

### 1. `FinanceManager.Web/Components/Layout/HelpLayout.razor` (Z. 1–7, komplett)

Verschachtelung unter `MainLayout`; `<main>` → `<div>` (MainLayout rendert bereits
`<main class="content">`, verschachtelte `<main>`-Landmarken sind invalid):

```razor
@inherits LayoutComponentBase
@layout MainLayout
@inject Microsoft.Extensions.Localization.IStringLocalizer<FinanceManager.Web.Pages> Localizer

<div class="help-layout">
    <a class="visually-hidden-focusable" href="help#helpSearch">@Localizer["Help_SkipToSearch"]</a>
    @Body
</div>
```

`.help-layout`-Klasse und Skip-Link bleiben erhalten (`help-page.css:2–13`, resx `Help_SkipToSearch`).
`MainLayout` ist über `_Imports.razor:14` (`@using FinanceManager.Web.Components.Layout`) auflösbar.

### 2. `FinanceManager.Web/Components/App.razor` — `OnInitializedAsync` (Z. 111–138)

Bearer-Authentifizierung auch für die Hilfe-Surface ausführen, damit `CurrentUser.IsAuthenticated`
(`CurrentUserService.cs:46`) beim Prerender den JWT-Cookie-Benutzer sieht und `MainLayout` die Rail
mit Nav-Links rendert. Das user-gebundene Antiforgery-Token bleibt auf der Hilfe übersprungen
(keine Circuit-POSTs):

```csharp
protected override async Task OnInitializedAsync()
{
    var currentPath = Navigation.ToBaseRelativePath(Navigation.Uri);
    _isHelpSurface = currentPath.Equals("help", StringComparison.OrdinalIgnoreCase)
        || currentPath.StartsWith("help/", StringComparison.OrdinalIgnoreCase);
    if (HttpContext is null)
    {
        return;
    }

    // … bestehender Kommentar Z. 121–127 über Bearer-Scheme anpassen:
    // gilt jetzt auch für die statische Hilfe, damit MainLayout den Auth-Status kennt.
    if (HttpContext.User?.Identity?.IsAuthenticated != true)
    {
        var bearerResult = await HttpContext.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
        if (bearerResult.Succeeded && bearerResult.Principal is not null)
        {
            HttpContext.User = bearerResult.Principal;
        }
    }

    if (_isHelpSurface)
    {
        return;
    }

    _xsrfToken = Antiforgery.GetAndStoreTokens(HttpContext).RequestToken;
}
```

Die Script-/Komponenten-Ausnahmen (Z. 70–93: kein `ImportMap`, `LoadingBar`, `AuthRedirect`,
`auth.js`, `scroll.js`, `blazor.web.js`; dafür `help-search.js`) bleiben **unverändert**.

### 3. `FinanceManager.Web/Components/LogoutNavButton.razor` (Z. 1–20, komplett)

Der `@onclick`-Handler wäre ohne Circuit ein toter Button. Umbau auf Plain-HTML-Formular —
funktional identisch (heute `POST` + `NavigateTo(forceLoad: true)` = Voll-Reload) und auch auf
normalen Seiten unverändert:

```razor
@inject Microsoft.Extensions.Localization.IStringLocalizer<FinanceManager.Web.Pages> L

<form method="post" action="api/auth/logout" class="nav-action-form">
    <button type="submit" class="nav-action" title="@L["Nav_Logout"]" aria-label="@L["Nav_Logout"]">
        <svg aria-hidden="true"><use href="icons/sprite.svg#unlock" /></svg>
        <span class="nav-label">@L["Nav_Logout"]</span>
    </button>
</form>
```

- `@rendermode InteractiveServer`, `NavigationManager`-/`IJSRuntime`-Injections und der `@code`-Block entfallen
  (reines Markup — auf interaktiven Seiten prerendered/hydriert sich nichts, die Form funktioniert nativ).
- `action="api/auth/logout"` relativ → löst gegen `<base href="{PathBase}/">` auf; CSRF-Middleware
  lässt den POST durch (`api/auth/logout` hat kein `IAuthorizeData`, `CookieCsrfProtectionMiddleware.cs:65–73`).
- `auth.js`/`fmAuthLogout` bleibt für evtl. andere Aufrufer bestehen (keine bekannten — Aufräumen
  optional, nicht Teil dieses Schritts).

### 4. `FinanceManager.Web/Controllers/AuthController.cs` — `Logout` (Z. 150–162)

Nach dem Cookie-Löschen für Formular-POSTs auf die Login-Seite weiterleiten (fetch-Aufrufer
erhalten weiterhin 200); XML-Doc um den Form-Fall ergänzen:

```csharp
if (Request.Cookies.ContainsKey(AuthCookieName))
{
    Response.Cookies.Delete(AuthCookieName, new CookieOptions
    {
        Path = "/",
        Secure = Request.IsHttps,
        HttpOnly = true,
        SameSite = SameSiteMode.Lax
    });
}

// Plain-HTML-Form-Posts (statisch gerenderte Logout-Schaltfläche, u. a. auf den
// Hilfeseiten ohne Blazor-Circuit) landen direkt auf der Login-Seite; fetch-Aufrufer
// (fmAuthLogout) erhalten weiterhin 200 und navigieren clientseitig.
if (Request.HasFormContentType)
{
    return LocalRedirect(Request.PathBase + "/login");
}

return Ok();
```

`LocalRedirect` verlangt eine lokale URL mit führendem `/` — `Request.PathBase + "/login"` erfüllt
das und ist PathBase-konform (serverseitig erzeugte URL, erlaubte Ausnahme der
Root-Absolut-Regel, vgl. `AuthenticationRedirectMiddleware.cs:57–58`).

### 5. `FinanceManager.Web/Components/Layout/MainLayout.razor`

#### 5.1 Shell-Klasse für öffentliche Hilfe (Z. 9)

```razor
<div class="app-shell dark-mode @(_isGuest ? "guest" : null) @(_isGuest && _isHelpSection ? "guest-help" : null)">
```

#### 5.2 `UpdateChrome` (Z. 230–303)

Neues Feld `private bool _isHelpSection;`, in `UpdateChrome` nach der `section`-Berechnung (Z. 254)
setzen: `_isHelpSection = section == "help";`.

- `"help"` bewusst **nicht** in `_useFullWidth` (Z. 294–302) aufnehmen: Das Inline-Attribut
  `style="max-width:none"` (Z. 135) würde unter der Hilfe-CSP (`style-src 'self'`, kein
  `unsafe-inline`) geblockt; `.help-shell` begrenzt die Breite ohnehin selbst (`min(1120px,…)`).
- Sektionstitel, Gast-Logik und Rail-Markup bleiben unverändert — `"help"` → `Nav_Help` ist
  bereits gemappt (Z. 285), der Rail-Eintrag existiert (Z. 90–95).

### 6. `FinanceManager.Web/wwwroot/css/app.css`

- Nach `.nav-links .nav-action`-Block (~Z. 109): `.nav-action-form { display: contents; }`
  (Form-Wrapper bleibt layout-transparent; `.nav-links .nav-action`-Selektoren greifen als
  Descendant-Selektoren weiter).
- Im Guest-Block (nach Z. 332–335):

```css
/* Öffentliche Hilfe im Guest-Shell: Inhalte brauchen die Hilfeshell-Breite statt 440px. */
.app-shell.guest-help .inner {
    max-width: 1120px;
}
```

### 7. Was bewusst NICHT geändert wird

| Element | Grund |
|---|---|
| `HelpHub.razor`, `HelpPageView.razor` | `@layout HelpLayout` bleibt — das verschachtelte `HelpLayout` klinkt sich unter `MainLayout`; Inhalte/Suche/Breadcrumb unangetastet (Nicht-Ziel). |
| `@rendermode` auf Hilfeseiten | Statisches SSR ist gepinnte Architektur (`HelpSecurityMiddlewareTests`); die AGENT.md-Render-Mode-Regel wird hier bewusst dokumentiert ausgesetzt — die Seiten dürfen keinen Circuit aufbauen. |
| `_isHelpSurface`-Script-Ausnahmen (`App.razor:70–93`) | `blazor.web.js`/ImportMap-Verbot ist testgepinnt. `help-search.js` lädt weiter im `else`-Zweig. |
| `HelpSecurityPolicy` (CSP) | `script-src 'self'`/`style-src 'self'` ohne `unsafe-inline` bleibt unverändert — alle auf der Hilfe renderbaren Elemente sind CSP-konform (externe Skripte/CSS, keine Inline-Styles: `"help"` nicht in `_useFullWidth`). |
| `LoginStatus.razor` | Prerendered statisch korrekt (Version + Links sind Plain-Anchor). |
| `AuthReturnUrl.cs`, `AuthenticationRedirectMiddleware` | `/help` bleibt public; kein Redirect-Bedarf. |
| `help-search.js`, `help-page.css`, `HelpController` | Funktionieren layout-unabhängig weiter (relative Fetches). |
| resx | Keine neuen UI-Texte (`Nav_Help`, `Help_SkipToSearch` vorhanden; `Nav_Logout` existiert). |

## Test-Plan

### Integration — `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs`

- **Bestehende Theorien müssen unverändert grün bleiben** (`HelpRoutes_IncludeRestrictiveContentSecurityPolicy`,
  `HelpUi_RendersWithoutInlineScriptsUnderRestrictiveCsp` u. a.) — dienen als Regression-Nachweis,
  dass die Hilfe-Surface weiterhin ohne `blazor.web.js`/Inline-Skripte ausgeliefert wird.
- Neuer Fact `HelpUi_RendersAppShell` (anonymer Client, `_factory.CreateClient()`):
  `GET /help` → HTML enthält `class="app-shell` bzw. `app-shell guest` und `class="sidebar"`
  (Shell-Markup ist auch anonym vorhanden), enthält `id="nav-toggle"`; weiterhin **kein**
  `_framework/blazor.web.js`. Damit ist der Layout-Wechsel auf Integrationsebene gepinnt.
- Neuer Fact `HelpUi_LogoutForm_PostsToRelativeAuthEndpoint` (optional, günstig):
  HTML enthält `action="api/auth/logout"` (relativ) und `method="post"`.
- Neuer Fact `AuthLogout_FormPost_RedirectsToLogin` (optional): `POST /api/auth/logout` mit
  `FormUrlEncodedContent` → 302 `Location: /login`; JSON-/fetch-Aufruf ohne Form-Body → 200.

### bUnit — `FinanceManager.Tests/Components/`

- `MainLayoutTests` (neu, Muster `LoginStatusTests.cs` / `LoadingBarComponentTests.cs`,
  `BunitContext` + `Services.AddLoadingBar()` + `FakeCurrentUserService`):
  1. Authentifiziert (`IsAuthenticated = true`) → `nav.sidebar` enthält `.nav-links` mit
     `a[href="help"]`; anonym → `.app-shell` trägt `guest`, keine `.nav-links`.
  2. `FakeNavigationManager.NavigateTo("…/help")` (feuert `LocationChanged` → `UpdateChrome`)
     + anonym → Root trägt `guest-help`; navigieren zu `list/accounts` → Klasse verschwindet.
- `LogoutNavButtonTests` (neu): Markup enthält `<form method="post" action="api/auth/logout">`
  und `button[type=submit].nav-action` — kein `onclick`-Attribut.

### E2E — `FinanceManager.Tests.E2E/Tests/Help/HelpPagePlaywrightTests.cs` erweitern

- `HelpHub_ShowsAppShellWithMenu_WhenAuthenticated` (neu):
  `TestUserSeeder.EnsureUserAsync` + `AuthGateway.LoginAsync` (Muster
  `PathBaseSmokePlaywrightTests.LoginAdminAsync` Z. 213–218) → `page.GotoAsync("/help")` →
  `Expect(page.Locator("nav.sidebar .nav-links")).ToBeVisibleAsync()`;
  `a[href='help']` trägt Klasse `active`; `.topbar-title` = „Hilfe" (Locale `de-DE`);
  Klick auf `nav.sidebar a[href='list/accounts']` → `WaitForURLAsync("**/list/accounts")`
  (Nachweis „direkte Rücknavigation über die Menüleiste"). Screenshot:
  `Path.Combine(AppContext.BaseDirectory, "acceptance-shots")` +
  `page.ScreenshotAsync("s3-help-with-menu.png")` (Konvention wie
  `ListViewRibbonPlaywrightTests.cs:175`).
- `HelpView_ShowsAppShellWithMenu_WhenAuthenticated` (kombinierbar): `/help/view/konten-und-buchungen`
  → `.nav-links` sichtbar, Breadcrumb `a[href='help']` funktioniert weiter.
- `HelpHub_GuestShowsGuestChrome` (neu, anonym — `CreateSessionAsync` ohne Login):
  `.app-shell.guest` sichtbar, `.help-topic-card`-Zählung bleibt 13, `.login-status a[href='login']`
  vorhanden, `.help-shell` nicht auf 440px gequetscht (BoundingBox-Breite > 440).
- Optional: Logout-Form E2E — `nav.sidebar form[action='api/auth/logout'] button` klicken →
  `**/login` (deckt den Form-Pfad end-to-end ab).
- Bestehender `HelpHub_ShouldShowDocumentationContent` (anonym) bleibt unverändert gültig.

### Test-Ausführung

- `dotnet test FinanceManager.Tests --filter "FullyQualifiedName~MainLayoutTests|FullyQualifiedName~LogoutNavButtonTests|FullyQualifiedName~RazorRootAbsolutePathTests"`
- `dotnet test FinanceManager.Tests.Integration --filter "FullyQualifiedName~HelpSecurityMiddlewareTests"`
- Vollsuite `FinanceManager.Tests` + `FinanceManager.Tests.Integration` zur Regression.
- E2E: `dotnet test FinanceManager.Tests.E2E --filter "FullyQualifiedName~HelpPagePlaywrightTests"`;
  zusätzlich `AuthenticationFlowPlaywrightTests` (Logout-Pfad).

## Dokumentationspunkte

- `Docs/RELEASE_NOTES.md`: Eintrag mit Issue-Bezug **#628** in beiden Sektionen — en unter
  „What's New": „UI: the help pages are now integrated into the application layout — the navigation
  rail and section title are available on the help hub and help articles, so you can navigate back
  to the application directly from help (issue #628)"; de unter „Neuerungen": „UI: die Hilfeseiten
  sind jetzt in das Anwendungslayout integriert — Menüleiste und Bereichstitel stehen auch auf
  Hilfe-Übersicht und Hilfeartikeln zur Verfügung, die Rücknavigation in die Anwendung erfolgt
  direkt über die Menüleiste (Issue #628)".
- `CHANGELOG.md`: Eintrag unter `## [Unreleased]` `### Added` — „Hilfeseiten ins Anwendungslayout
  integriert (Issue #628)".
- `Docs/help/*`: kein Inhalts-Update nötig (reine Layout-Integration, Nicht-Ziel).
- Issue #628: Status-Kommentar mit gewählter Variante (a2), Hinweis auf die bewusst beibehaltene
  statische Hilfe-Surface und Abnahmenachweis (Screenshot) — Bundle-Regel.
- Commit-Message: Closing-Keyword `Closes #628` (globale Regel).

## Abweichungen und Risiken

- **Bewusste Abweichung von AGENT.md:** Hilfeseiten erhalten weiterhin kein `@rendermode
  InteractiveServer` — der Circuit-Verzicht ist bewusste Security-Architektur (gepinnt durch
  `HelpSecurityMiddlewareTests`); die Regel wird hier fachlich begründet ausgesetzt.
- **Logout-Form statt JS-Handler:** `AuthController.Logout` beantwortet Form-POSTs mit 302 statt
  200 — fetch-Aufrufer folgen Redirects transparent (E2E-Abdeckung über `AuthenticationFlowPlaywrightTests`).
- **Guest-Darstellung:** Anonyme Hilfe zeigt Brand + Login-Link statt Nav-Links — gewollt
  (`_isGuest`-Semantik); Breite wird per `guest-help`-Klasse auf 1120px gehoben.
- **Bearer-Auth auf Hilfe:** `OnTokenValidated` macht `UserManager`-DB-Aufrufe pro Hilfe-Request
  für Cookie-Inhaber — akzeptabler Overhead; für anonyme Aufrufer entsteht kein Zusatzaufwand
  (kein Cookie → kein Token → früher Fail).
- **Kein Inline-Style auf der Hilfe:** `"help"` bleibt aus `_useFullWidth` draußen; falls später
  Full-Width gewünscht wird, per CSS-Klasse statt Inline-Attribut lösen (CSP).
- **Verifizieren bei Umsetzung:** `MainLayout.OnInitialized` (`Nav.RegisterLocationChangingHandler`,
  `LoadingBar`) im statischen SSR — erwartet problemlos (identische Pfade wie heutiges Prerender);
  E2E-Test deckt Fehler ab (500er-Seite wäre sichtbar).
