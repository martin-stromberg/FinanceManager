# Detail: Statisches Rendering, `_isHelpSurface` und Enhanced Navigation

## `App.razor` (`FinanceManager.Web/Components/App.razor`)

- Z. 2: `<html lang="en" data-culture="@CultureInfo.CurrentUICulture.Name">` — `data-culture` ist die Sprachquelle für `help-search.js` (`detectLanguage`). UICulture kommt aus `UserPreferenceRequestCultureProvider` (JWT-Claim `pref_lang`), siehe `ProgramExtensions.BuildLocalizationOptions` (Z. 608-619).
- Z. 7: `<base href="@((HttpContext?.Request.PathBase.Value ?? string.Empty) + "/")">` — dynamische Basis; alle internen Referenzen sind relativ (Projektregel).
- Z. 10: `<script src="js/financeManager.js">` — **immer** geladen (auch auf Hilfe-Seiten); enthält u. a. `fm.nav` (Rail-Collapse) und Keepalive-Helfer (auf `/help*` bewusst deaktiviert, `financeManager.js:149-160`).
- Z. 70-73: `<ImportMap />` nur wenn `!_isHelpSurface`.
- Z. 78-82: `LoadingBar`/`AuthRedirect` nur wenn `!_isHelpSurface`.
- Z. 84-93: Skripte — `auth.js`, `scroll.js`, `_framework/blazor.web.js` nur wenn `!_isHelpSurface`; **im Else-Zweig** `<script src="help/js/help-search.js">`.
- Z. 111-115 (`OnInitializedAsync`): `_isHelpSurface = currentPath.Equals("help", …) || currentPath.StartsWith("help/", …)` — ermittelt aus `Navigation.ToBaseRelativePath(Navigation.Uri)` zum Renderzeitpunkt serverseitig.
- Z. 116-136: Bearer-Authentifizierung läuft **auch** auf der Hilfe-Oberfläche, damit `MainLayout` die Rail für angemeldete Nutzer zeigt; XSRF-Token nur für Nicht-Hilfe-Seiten (Z. 138-143).

## Seiten und Layout

- `FinanceManager.Web/Components/Pages/HelpHub.razor`: `@page "/help"`, `@layout HelpLayout`; explizit **kein** `@rendermode InteractiveServer` — begründete Ausnahme von der AGENT.md-Regel (Kommentar Z. 3-6, Issue #628, gepinnt durch `HelpSecurityMiddlewareTests`).
- `FinanceManager.Web/Components/Pages/HelpPageView.razor`: `@page "/help/view/{*HelpPath}"`, gleiche Ausnahme; rendert Markdown serverseitig via `HelpContentCatalog`/`HelpDocumentPathResolver`/`HelpAssetIntegrityValidator`/`HelpContentRenderer`.
- `FinanceManager.Web/Components/Layout/HelpLayout.razor`: nestet unter `MainLayout` (`@layout MainLayout`, Z. 2); Skip-Link `href="help#helpSearch"` (relativ, resx `Help_SkipToSearch`).
- `FinanceManager.Web/Components/Layout/MainLayout.razor`:
  - Z. 91: `<NavLink href="help" title="@L["Nav_Help"]">` — **einziger App-interner Einstiegspunkt nach `/help`** (Repo-weite Suche: keine weiteren `NavigateTo("help")`/Links von interaktiven Seiten).
  - Z. 111-116: Gäste erhalten keine `.nav-links` (nur `LoginStatus`) → anonyme Besucher erreichen `/help` nur per Vollladung.
  - `UpdateChrome` (Z. 231-307): `_isHelpSection = section == "help"` → `guest-help`-Modifier, Topbar-Titel `Nav_Help`.
- `FinanceManager.Web/Components/Routes.razor`: Standard-`Router`/`RouteView` mit `MainLayout`.

## Enhanced Navigation — der Auslösepunkt

- `AddInteractiveServerRenderMode` (`ProgramExtensions.cs:821`) aktiviert Blazor Enhanced Navigation: Klicks auf interne Links werden abgefangen, der Server rendert die Zielseite, `blazor.web.js` patched den DOM — **neu eingefügte `<script>`-Elemente werden nicht ausgeführt** (Microsoft-Dokumentation empfiehlt `data-enhance-nav="false"` am Link/Element oder `Blazor.addEventListener('enhancedload', …)` bzw. `afterWebStarted`-Initializer).
- Konsequenz für `/help`: Der gerenderte Body enthält `help-search.js`, aber das Tag läuft nie → `window.helpPageManager` fehlt → keine Listener → Suche tot. Kein Konsolen-Fehler (das Tag ist korrekt eingefügt), kein Netzwerk-Eintrag (kein `fetch` ohne Skriptlauf). Deckt sich 1:1 mit der Browser-Diagnose aus dem Issue.
- **Repo-Befund:** `data-enhance-nav`, `enhancedload`, `afterWebStarted` kommen im gesamten Quellcode **nicht vor** — der Effekt ist unbehandelt.
- Rückwärts (Hilfe → App) unproblematisch: Auf Hilfe-Seiten ist `blazor.web.js` nicht geladen → alle Links sind normale Vollladungen (E2E `HelpHub_ShowsAppShellWithMenu` navigiert per Rail-Klick zurück nach `list/accounts`).
- Direktaufruf/F5: Vollladung → Skript läuft → Suche funktioniert (sofern Manifest/Index vorhanden). Das ist der diagnostische Trenntest.

### Lösungsräume (nur Bewertung, keine Entscheidung)

- **`data-enhance-nav="false"` am Hilfe-`NavLink`**: `NavLink` reicht unbekannte Attribute an `<a>` durch; Attribut am Link/Ancestor deaktiviert Enhanced Nav → Vollladung → Skript läuft. Minimalinvasiv; betrifft genau den einen Einstiegspunkt. E2E-prüfbar (Rail-Klick → Suche funktioniert).
- **Skript immer einbinden:** `help-search.js` wird auf jeder Seite geladen → `init()` würde den Index auf **jeder** Seite fetchen (Element-Check in `setupSearch` kommt erst nach dem Fetch); zusätzlich müsste nach Enhanced Nav re-initialisiert werden (alte DOM-Bindings weg). Höherer Eingriff.
- **`enhancedload`-Listener in `financeManager.js`** (auf allen Seiten geladen): könnte `help-search.js` bei Hilfe-Routen per `document.createElement('script')` dynamisch laden (dynamisch erzeugte Script-Elemente werden ausgeführt). CSP `script-src 'self'` erlaubt externe Skripte — ok. Ebenfalls tragfähig, komplexer.
- CSP verlangt `script-src 'self'` (keine Inline-Skripte, keine `unsafe-inline`) auf `/help*` — siehe unten; alle Varianten müssen externe Dateien nutzen.

## Sicherheits-Middleware (`ProgramExtensions.ConfigureMiddleware`)

- Z. 740-759: CSP-Überschreibung für `HelpSecurityPolicy.IsHelpPath` (`/help`, `/api/help`) — `HelpSecurityPolicy.ContentSecurityPolicy` (`Services/Help/HelpSecurityPolicy.cs:11-12`): `script-src 'self'`, `style-src 'self'`, `object-src 'none'`, kein `unsafe-inline` → **Inline-Skripte und Inline-Styles sind auf Hilfe-Seiten gesperrt** (auch `style="…"`-Attribute — beachtet in `MainLayout`: Full-Width-Inline-Style bleibt auf `help` bewusst aus).
- Z. 761-783: `IsStaticHelpAssetPath` = `/help/**` mit Dateiendung → `IHelpAssetIntegrityValidator.IsTrustedHelpFile`, sonst 404 + Log `"Blocked untrusted static help asset"`. Betrifft `help-search.js`, `help-page.css`, evtl. `*.html`, `search-index.json` (als statische Datei; die API-Route läuft zusätzlich über `HelpController`). Route `/help` (ohne Extension) ist davon nicht betroffen.
- Pipeline-Reihenfolge: PathBase → ForwardedHeaders → RequestLogging → IpBlock → RateLimit → MCP-KillSwitch → HttpsRedirection → ExceptionHandler → CSP/Integritäts-Middleware → `UseStaticFiles` → Auth → Antiforgery → Localization → JwtRefresh → AuthRedirect → `MapStaticAssets` → `MapRazorComponents` → `MapControllers`.

## Historie (Regressionseinordnung)

- `_isHelpSurface`-Bedingung + bedingte Skript-Einbindung existieren mindestens seit `ab2d40be` („Help-Seite redaktionell und visuell ueberarbeiten"); Rail-`NavLink href="help"` existierte bereits vor `1bbe104f` (Issue #628 integrierte die Hilfe ins App-Layout: `HelpLayout` unter `MainLayout`, `guest-help`, Logout-Form).
- `git log` der relevanten Dateien: `1bbe104f` (Issue #628), `ecee7798` (Issue #590 Redesign), `23898593`/`02c14a6a`/`0890dd16` (PathBase-Fixes), `ab2d40be` (Help-Redesign), `b6c0fad7`/`8b4decde` (Help-Security).
