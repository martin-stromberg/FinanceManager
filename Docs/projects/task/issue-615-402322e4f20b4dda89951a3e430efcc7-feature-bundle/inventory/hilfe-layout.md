# Detail-Bestandsaufnahme: #628 – Hilfeseiten ins Anwendungslayout integrieren

Zurück zu [inventory.md](../inventory.md). Ziel: `HelpHub`/`HelpPageView` rendern im App-Layout (`MainLayout` mit Programm-Menüleiste); Hilfeinhalte (Suche, Themenliste, Detailansicht, Breadcrumb, Skip-Link) bleiben erhalten.

## 1. Beteiligte Dateien

| Datei | Rolle |
|---|---|
| `FinanceManager.Web/Components/Pages/HelpHub.razor` | `@page "/help"`, 109 Zeilen, `@layout HelpLayout` (Z. 2) |
| `FinanceManager.Web/Components/Pages/HelpPageView.razor` | `@page "/help/view/{*HelpPath}"`, 134 Zeilen, `@layout HelpLayout` (Z. 2) |
| `FinanceManager.Web/Components/Layout/HelpLayout.razor` | 7-zeiliges Standalone-Layout |
| `FinanceManager.Web/Components/Layout/MainLayout.razor` | App-Shell (314 Zeilen) |
| `FinanceManager.Web/Components/App.razor` | Root-HTML inkl. `_isHelpSurface`-Ausnahmen |
| `FinanceManager.Web/Components/Routes.razor` | `DefaultLayout="typeof(MainLayout)"` (Z. 5) |
| `FinanceManager.Web/Controllers/HelpController.cs` | `api/help`-Endpunkte (304 Zeilen) |
| `FinanceManager.Web/wwwroot/help/js/help-search.js` | Clientseitige Hilfesuche |
| `FinanceManager.Web/wwwroot/help/css/help-page.css` | Hilfe-Styles (global geladen) |
| `FinanceManager.Web/wwwroot/css/app.css` | App-Shell-Styles inkl. `.inner`-Breiten |
| `FinanceManager.Web/Infrastructure/Auth/AuthReturnUrl.cs` | Public-Path-Logik (`/help` öffentlich) |
| `FinanceManager.Tests.E2E/HelpPagePlaywrightTests.cs` | Bestehender Hilfe-E2E-Test |

## 2. Ist-Stand der Hilfeseiten

### 2.1 `HelpLayout.razor` (komplett, 7 Zeilen)

```razor
@inherits LayoutComponentBase
@inject IStringLocalizer<Pages> Localizer
<main class="help-layout">
    <a class="visually-hidden-focusable" href="help#helpSearch">@Localizer["Help_SkipToSearch"]</a>
    @Body
</main>
```

Kein Nav, kein Sidebar-Rail, keine Topbar — nur Skip-Link + Body. `href="help#helpSearch"` ist relativ (PathBase-konform).

### 2.2 `HelpHub.razor` (`/help`)

- `@layout HelpLayout` (Z. 2); injiziert `IHelpAssetIntegrityValidator`, `IWebHostEnvironment`.
- Inhalt: `.help-shell` (Z. 12) mit `.help-hero` (Z. 13–23), `.help-search-panel` (Z. 25–40) mit `#helpSearch`-Input + `#searchBtn`, `.help-topic-section` (Z. 42–77) mit `#searchResults` (d-none, aria-live) + `#featureList` → `.help-topic-grid` aus `.help-topic-card`-Links `href="help/view/{id}"` (Z. 65–73), `.help-publishing-note` (Z. 79–83).
- Texte sind inline per `lang == "en"`-Ternaries gepflegt (kein resx für diese Texte), Sprache aus `CultureInfo.CurrentUICulture` (Z. 90–93).
- `OnInitialized` (Z. 90–108): baut Dokumentliste über `HelpDocumentPathResolver.GetHelpSourcePath` + `HelpSearchIndexBuilder.Build(docsPath, language, validator.IsTrustedHelpFile)`; filtert auf `HelpContentCatalog.TryGetTopic`.
- Kein `@rendermode` → statisches SSR (auch weil `blazor.web.js` auf `/help` ohnehin nicht geladen wird).

### 2.3 `HelpPageView.razor` (`/help/view/{*HelpPath}`)

- `@layout HelpLayout` (Z. 2); injiziert `IHelpContentRenderer`, `IHelpAssetIntegrityValidator`, `IWebHostEnvironment`.
- Zustände: `isLoading` (Z. 13–21, Spinner), `error` (Z. 22–31, `.help-error-panel` + Back-Link `href="help"`), Inhalt (Z. 32 ff.): `.help-breadcrumb` (Z. 35–39, Link `href="help"` + Topic-Titel), `.help-detail-layout` mit `.help-detail-nav` (Z. 41–53: Topic-Titel, Beschreibung, `.help-detail-links` bei >1 Dokument mit `active`-Markierung) und dem gerenderten Markdown.
- Alle internen Links relativ (`help`, `help/view/...`) — PathBase-konform, `RazorRootAbsolutePathTests`-kritisch.

### 2.4 `HelpController.cs`

- `[Route("api/help")]` (Z. 13); Endpunkte: `GET api/help/{language}/{featureId}.html` (Z. 46–48), `GET api/help/markdown/{language}/{**helpPath}` (Z. 89–91), `GET api/help/search-index/{language}.json` (Z. 154–156).
- `help-search.js` ruft `api/help/search-index/{lang}.json` relativ auf — funktioniert auch mit `UsePathBase`.

## 3. App.razor – `_isHelpSurface`

`FinanceManager.Web/Components/App.razor` (Z. 108–118):

- `_isHelpSurface = path == "help" || path.StartsWith("help/", OrdinalIgnoreCase)`.
- Auf der Help-Surface werden **unterdrückt** (je in `if (!_isHelpSurface)`): `<ImportMap/>` (~Z. 70), `<LoadingBar/>` (~Z. 78), `<AuthRedirect/>` (~Z. 84), `auth.js`, `scroll.js`, **`blazor.web.js`**.
- Stattdessen geladen: `help/js/help-search.js` (~Z. 92).
- `help/css/help-page.css` wird **global** in den `<head>` eingebunden (Z. 35), unabhängig vom Flag.
- Konsequenz: Die Hilfe läuft vollständig außerhalb des Blazor-Circuits (statisches SSR). Beim Umstellen auf `MainLayout` ist zu entscheiden, ob (a) die Hilfeseiten statisch bleiben (MainLayout rendert dann statisch — interaktive Islands wie `LoginStatus` mit `@rendermode InteractiveServer` würden ohne `blazor.web.js` nicht hydrieren) oder (b) `blazor.web.js` + `@rendermode InteractiveServer` auf den Hilfeseiten aktiviert wird (dann muss `_isHelpSurface` für die Script-Ausnahmen entfernt/eingeschränkt werden; `help-search.js` muss weiter geladen werden).

## 4. MainLayout.razor – was die Integration bedeutet

`FinanceManager.Web/Components/Layout/MainLayout.razor` (314 Zeilen):

- Shell-Markup (Z. 9): `<div class="app-shell dark-mode @(_isGuest ? "guest" : null)">` mit `#nav-toggle`-Checkbox, `.sidebar` (Z. 11) mit `.brand` + `NavLink`-Liste (`Nav_Home`, `Nav_Accounts`, `Nav_Contacts`, `Nav_Plans`, `Nav_Securities`, `Nav_StatementDrafts`, `Nav_Budget`, `Nav_Reports`, Admin-Block) — **nur wenn `CurrentUser.IsAuthenticated`** (Z. 16).
- `UpdateChrome(uri)` (Z. 230–303):
  - Sektionstitel-Mapping kennt `"help"` bereits → `L["Nav_Help"]` (Z. 285). `"help"` ist im Sidebar-Nav bereits ein Eintrag (Nav `Nav_Help`, resx vorhanden).
  - `_isGuest = !CurrentUser.IsAuthenticated` (Z. 291) → Guest-Modus ohne Rail/Topbar.
  - `_useFullWidth` (Z. 294–302): `statement-drafts|accounts|reports|securities|savings-plans|contacts|portfolio|list|card` — **`"help"` ist nicht enthalten** → Hilfe würde im Standard-`.inner` (max-width 1200px, `app.css:313`) statt Full-Width gerendert; `.help-shell` begrenzt zusätzlich auf `min(1120px, …)`.
  - Lifecycle: `Nav.LocationChanged`/`RegisterLocationChangingHandler` (Dispose Z. 305–313), Keepalive via `IJSRuntime` `financeManager.keepalive.register/unregister` (Z. 214–223) — in statischem SSR läuft `OnAfterRenderAsync` nicht; diese Teile sind unproblematisch, solange die Seite statisch bleibt.
- `LoginStatus.razor` (in Topbar eingebunden) hat `@rendermode InteractiveServer` → benötigt `blazor.web.js` zum Hydrieren.
- `AuthenticationRedirectMiddleware` leitet nicht-authentifizierte Requests auf nicht-public Pfade zum Login — `/help` ist public (s. u.), keine Redirect-Gefahr.

## 5. Public/Auth-Status der Hilfe

`FinanceManager.Web/Infrastructure/Auth/AuthReturnUrl.cs`:

- `IsPublicPath` (Z. 97–110): `/help` und `/help/*` sind explizit public (Z. 106–107) — Hilfe ist für **nicht-authentifizierte** Nutzer erreichbar (Bewusste Entscheidung; z. B. Hilfe vom Login-Screen).
- `IsBlockedPath` (Z. 155–166): `/help` darf nicht als Return-URL genutzt werden (Z. 161–162).
- Konsequenz für MainLayout: Bei anonymen Besuchern greift `_isGuest` → `.app-shell.guest` ohne Sidebar; `.app-shell.guest .inner` ist auf 440px begrenzt (`app.css:332`) — für Hilfeinhalte zu schmal. Designentscheidung nötig (Guest-Shell-Breite für help, oder Hilfe bleibt für Gäste standalone, oder Gast sieht Nav ohne Auth-Einträge).

## 6. Hilfe-CSS und JS

- `wwwroot/help/css/help-page.css`: `.help-layout` (Wrapper des Standalone-Layouts), `.help-shell` (`width: min(1120px, …)`), `.help-hero`, `.help-search-panel/-control`, `.help-topic-grid/-card`, `.help-detail-*`, `.help-breadcrumb`, `.help-error-panel`, `.help-state`. Kein separates Dark-Theme-File; `app-shell.dark-mode` liegt im MainLayout-Scope.
- `wwwroot/help/js/help-search.js`: `HelpPageManager` — `detectLanguage()` via `data-culture`/`html[lang]`/navigator; `loadSearchIndex()` fetcht `api/help/search-index/{lang}.json` relativ; `setupSearch()` bindet `#helpSearch`/`#searchBtn` (Enter + Klick + 200ms-Debounce auf `input`); schreibt Ergebnisse in `#searchResults`. Funktioniert unabhängig vom Blazor-Circuit — bei Integration muss das Script weiter geladen werden (entweder über `_isHelpSurface`-Zweig oder dauerhaft).

## 7. Tests

- `FinanceManager.Tests.E2E/HelpPagePlaywrightTests.cs`: `HelpHub_ShouldShowDocumentationContent` (~Z. 30) u. a. — erwartet 13 `.help-topic-card`-Elemente, navigiert `/help` → `/help/view/konten-und-buchungen` → zurück über den „Hilfeuebersicht"-Link. Bei Layout-Integration anzupassen/erweitern (z. B. Assert auf `.sidebar`/`.app-shell`, Topbar, `Nav_Help`-NavLink-Aktivzustand, Guest-Fall).
- `RazorRootAbsolutePathTests` (FinanceManager.Tests): verbietet root-absolute `href`/`src`/`NavigateTo`/`fetch`/`url()`/window.location in `*.razor`/`*.cs`/`*.js` — die Hilfeseiten halten das heute schon ein (alle Links relativ); bei Markup-Umbauten beibehalten.
- `ImportMap`/`blazor.web.js`-Pfad: `Routes.razor` (`DefaultLayout="typeof(MainLayout)"`, Z. 5) — Entfernen von `@layout HelpLayout` auf den Seiten würde automatisch `MainLayout` greifen lassen; explizites `@layout MainLayout` ist gleichwertig und selbstdokumentierender.

## 8. Delta zum Zielbild (aus requirement.md)

- `@layout HelpLayout` auf `HelpHub`/`HelpPageView` → `MainLayout` (oder `HelpLayout` auf `MainLayout` aufsetzen, falls ein Hilfe-Wrapper nötig bleibt, z. B. für den Skip-Link/die `.help-layout`-Klasse).
- Sektionstitel `Nav_Help` funktioniert bereits (`UpdateChrome` Z. 285); ggf. `_useFullWidth`-Liste um `"help"` erweitern (Designentscheidung).
- `_isHelpSurface` in `App.razor` prüfen: für statisches MainLayout-Szenario muss `blazor.web.js` nicht zwingend geladen werden (kein Circuit nötig, wenn keine interaktiven Islands); wird `InteractiveServer` gewünscht, Scripte freigeben.
- Guest-Fall klären (440px-Begrenzung in `.app-shell.guest .inner`).
- Skip-Link `help#helpSearch` und Hilfe-Styles beibehalten.
