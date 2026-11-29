# Plan-Review – Schritt 3: Hilfeseiten ins Anwendungslayout integrieren (Issue #628)

Geprüft: uncommitted Änderungen (`git status`/`git diff`) auf Branch
`task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout`
gegen `requirement.md`, `plan.md` und `plan-check.md` (dieser Ordner).

## Urteil: **Vollständig umgesetzt**

Alle Punkte des Umsetzungsplans und alle fünf (fachlich sieben) Präzisierungen aus `plan-check.md`
sind im Code umgesetzt. Die dokumentierten Abweichungen sind korrekt und konsistent begründet.
Build-/Testlauf wurde in diesem Review nicht ausgeführt — Ausführung der geplanten Testkommandos
(plan.md Z. 241–245) steht als Nachweis noch aus.

## Planpunkt → Fundstelle

| Planpunkt (plan.md) | Fundstelle | Status |
|---|---|---|
| §1 `HelpLayout` unter `MainLayout` nesten, `<main>` → `<div>`, Skip-Link erhalten | `FinanceManager.Web/Components/Layout/HelpLayout.razor:2` (`@layout MainLayout`), `:4–7` (`<div class="help-layout">`, `href="help#helpSearch"`) | umgesetzt |
| §2 `App.razor`: Bearer-Auth vor Help-Early-Return, XSRF weiter übersprungen | `FinanceManager.Web/Components/App.razor:116` (nur `HttpContext is null`-Return), `:127–128` (Kommentar erweitert), `:129–136` (Bearer-Auth), `:138–141` (`_isHelpSurface`-Return), `:143` (XSRF danach) | umgesetzt |
| §3 `LogoutNavButton`: Plain-HTML-Form `POST api/auth/logout`, `@rendermode`/Injections/`@code` entfernt | `FinanceManager.Web/Components/LogoutNavButton.razor:3–8` (`<form method="post" action="api/auth/logout" class="nav-action-form">`) | umgesetzt |
| §4 `AuthController.Logout`: `HasFormContentType` → `LocalRedirect(PathBase + "/login")`, XML-Doc ergänzt | `FinanceManager.Web/Controllers/AuthController.cs:148–152` (XML-Doc), `:167–170` (302-Zweig), `:172` (200 für fetch) | umgesetzt |
| §5.1 Shell-Klasse `guest-help` | `FinanceManager.Web/Components/Layout/MainLayout.razor:9` | umgesetzt |
| §5.2 `_isHelpSection`-Feld + Setzen in `UpdateChrome`, `"help"` nicht in `_useFullWidth` (CSP-Begründung als Kommentar) | `MainLayout.razor:152` (Feld), `:293` (`_isHelpSection = section == "help"`), `:295–297` (Kommentar), `:298–306` (`_useFullWidth` ohne `"help"`) | umgesetzt |
| §6 `app.css`: `.nav-action-form { display: contents }` + `.app-shell.guest-help .inner { max-width: 1120px }` | `FinanceManager.Web/wwwroot/css/app.css:126–131`, `:343–349` | umgesetzt |
| §7 Nicht-Änderungen eingehalten (Seiten, Script-Ausnahmen, CSP, `LoginStatus`, `AuthReturnUrl`, resx) | `HelpHub.razor`/`HelpPageView.razor` nur Kommentar-Diff; `App.razor:70–93` unverändert; `LoginStatus.razor`, `HelpSecurityPolicy`, `auth.js` im Diff nicht enthalten | umgesetzt |
| Test-Plan Integration: bestehende Theorien unverändert + `HelpUi_RendersAppShell` | `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs:84–98`; bestehende Facts unverändert | umgesetzt |
| Test-Plan Integration: `HelpUi_LogoutForm_PostsToRelativeAuthEndpoint` (authentifiziert) | `HelpSecurityMiddlewareTests.cs:107–124` (`TestJwtTokens` + Cookie + `HandleCookies=false`) | umgesetzt |
| Test-Plan Integration: `AuthLogout_FormPost_RedirectsToLogin` (302 vs. 200) | `HelpSecurityMiddlewareTests.cs:133–158` (`AllowAutoRedirect=false`, `Location == "/login"`) | umgesetzt |
| Test-Plan bUnit: `MainLayoutTests` | `FinanceManager.Tests/Components/MainLayoutTests.cs` — 4 Facts (Rail + `a[href='help']` auth., `active` auf Hilfe-Route, Guest-Chrome ohne `.nav-links`, `guest-help` toggelt) | umgesetzt |
| Test-Plan bUnit: `LogoutNavButtonTests` | `FinanceManager.Tests/Components/LogoutNavButtonTests.cs` (Form `method="post"`, `action="api/auth/logout"`, kein `onclick`) | umgesetzt |
| Test-Plan E2E: Auth-Hub (Rail sichtbar, `active`, Titel „Hilfe", Rücknavigation, Screenshot) | `FinanceManager.Tests.E2E/Tests/Help/HelpPagePlaywrightTests.cs:88–114` (`s3-help-with-menu.png`) | umgesetzt |
| Test-Plan E2E: Auth-Detailseite (Rail + Breadcrumb) | `HelpPagePlaywrightTests.cs:121–139` | umgesetzt |
| Test-Plan E2E: Guest-Chrome (`guest`/`guest-help`, 13 Karten, Login-Link, Breite > 440) | `HelpPagePlaywrightTests.cs:168–193` (`s3-help-guest-chrome.png`) | umgesetzt |
| Test-Plan E2E optional: Logout-Form-Klick → `/login` | `HelpPagePlaywrightTests.cs:146–162` (`LogoutForm_FromHelp_NavigatesToLogin`) | umgesetzt |
| Doku: `RELEASE_NOTES.md` en + de mit Issue #628 | `Docs/RELEASE_NOTES.md` („What's New" + „Neuerungen") | umgesetzt |
| Doku: `CHANGELOG.md` unter `Unreleased`/`Added` | `CHANGELOG.md:13` | umgesetzt |

## Präzisierungen aus `plan-check.md` → Umsetzung

| Nr. | Präzisierung | Fundstelle | Status |
|---|---|---|---|
| 1 | Logout-Form-Fact braucht authentifizierten Client; 302-Test braucht `AllowAutoRedirect=false` | `HelpSecurityMiddlewareTests.cs:111–117`, `:140–145` (`WebApplicationFactoryClientOptions`, `Cookie: FinanceManager.Auth`, `HandleCookies=false`) | umgesetzt |
| 2 | `margin: 8vh` unter `guest-help` bewusst behalten und entscheiden | `app.css:343–346` — expliziter Kommentar „Der zentrierende 8vh-Abstand bleibt bewusst erhalten" | umgesetzt (bewusste Entscheidung) |
| 3 | Enhanced-Nav-Pfad durch echten Logout-E2E-Klick abdecken (nicht weglassen) | `HelpPagePlaywrightTests.cs:146–162` | umgesetzt |
| 4 | `LoginStatus` behält `@rendermode InteractiveServer`, keine Änderung | `LoginStatus.razor` nicht im Diff | umgesetzt |
| 5 | `MainLayoutTests` brauchen mehr Services (`IInstalledReleaseMetadataProvider`, Localizer, `AddLoadingBar`, `JSInterop.Mode = Loose`) | `MainLayoutTests.cs:32–54` (Fake-Provider, `PagesStringLocalizer`, `LoadingBarService`, Loose-Modus `:44`) | umgesetzt |
| 6 | `fmAuthLogout`-Fallback-Verlust akzeptieren, im Issue-Kommentar erwähnen | `auth.js:26` unverändert (toter Code belassen, wie plan.md Z. 110–111 vorsieht); Issue-Kommentar steht noch aus | Code umgesetzt, Kommentar offen |
| 7 | @rendermode-Ausnahme in den Seiten greifbar machen | `HelpHub.razor:3–6`, `HelpPageView.razor:3–6` (Razor-Kommentar mit Verweis auf `HelpSecurityMiddlewareTests`, Issue #628) | umgesetzt |

## Dokumentierte Abweichungen — Bewertung

- **Strict-Locator-Kollision behoben:** Der neue Submit-Button in der Rail kollidierte mit
  `button[type=submit]`-Locatorn. Korrekt gelöst über formulierspezifische Selektoren:
  `AuthGateway.cs:110–113` (`form:has(#login-user) button[type=submit]`), `:144` (WaitFor), und
  `ChangePasswordWellKnownPlaywrightTests.cs:157–159` (`form:has(#change-password-current)`).
- **`guest-help` ohne `margin`-Reset:** bewusst beibehalten und im CSS-Kommentar (`app.css:343–346`)
  begründet — deckt sich mit plan-check Nr. 2.
- **`Docs/help/ablauf-technisch.md` aktualisiert:** plan.md Z. 258 sagte „kein Inhalts-Update nötig",
  aber das Dokument beschrieb den entfernten `fmAuthLogout`-Pfad — die Aktualisierung
  (`ablauf-technisch.md` §6: Form-POST statt JS-Logout) ist eine berechtigte Korrektur, keine Lücke.
- **`fmAuthLogout` toter Code:** `auth.js:26` bleibt bestehen; Cleanup war laut plan.md Z. 110–111
  ausdrücklich optional und nicht Teil dieses Schritts. Verweise bleiben nur in Doku/Kommentaren.
- **Razor-Kommentare in `HelpHub`/`HelpPageView`:** plan.md Z. 182 sah „keine Änderung" vor; die
  Kommentare setzen plan-check Nr. 7 um — reine Dokumentation, kein Markup-Eingriff, unkritisch.
- **AGENT.md-Ausnahmen:** `action="api/auth/logout"` relativ → konform mit
  `RazorRootAbsolutePathTests` (scannt auch `action=`); `LocalRedirect(Request.PathBase + "/login")`
  = erlaubte serverseitige PathBase-Ausnahme; `@rendermode`-Ausnahme begründet und per Kommentar
  sowie Security-Tests gepinnt.

## Offene Punkte (keine Code-Lücken, Workflow)

- `dotnet test`-Lauf (bUnit, Integration, E2E) zur Verifikation steht noch aus — geplante Filter in
  plan.md Z. 241–245.
- Status-Kommentar in Issue #628 (Variante a2, statische Surface, Abnahme-Screenshot, Hinweis auf
  `fmAuthLogout`-Fallback-Verlust) — Bundle-Regel, beim Issue-Abschluss.
- Commit-Message mit `Closes #628` (globale Regel) beim Commit verwenden.
