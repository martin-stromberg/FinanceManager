# Planprüfung – Schritt 3: Hilfeseiten ins Anwendungslayout integrieren (Issue #628)

Geprüft: `requirement.md`, `inventory.md`, `plan.md` (dieser Ordner) gegen den Code-Stand auf
Branch `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout`.

## Urteil: **Plan vollständig**

Variante (a2) — `HelpLayout` als verschachteltes Layout unter `MainLayout` bei statischem SSR —
ist gegen den echten Code verifiziert und funktioniert. Alle Akzeptanzkriterien der
`requirement.md` sind abgedeckt; die gepinnte Sicherheitsarchitektur bleibt unverletzt. Die unten
genannten Punkte sind Präzisierungen, keine Blocker.

## Verifizierte Behauptungen (Stichproben, alle zutreffend)

- **Security-Pinning:** `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs:40–52`
  (CSP-Theorie, `DoesNotContain("'unsafe-inline'")` Z. 51) und Z. 64–80 (kein `blazor.web.js`,
  keine Importmap, keine Inline-`<script>`) pinnen exakt die beschriebene Grenze.
  `HelpSecurityPolicy.ContentSecurityPolicy` (`HelpSecurityPolicy.cs:11–12`) enthält
  `script-src 'self'`, `style-src 'self'` — **und `form-action 'self'`**: der geplante
  Form-POST auf `api/auth/logout` ist same-origin und damit CSP-konform.
- **Statische Hilfe-Realität:** `App.razor:113–119` (`_isHelpSurface`-Early-Return),
  Skript-/Komponenten-Ausnahmen Z. 70–93, Bearer-Authenticate Z. 128–135, XSRF Z. 137 —
  exakt wie im Plan verschoben beschrieben.
- **Auth-Mechanik:** `AddAuthentication(JwtBearer)` (`ProgramExtensions.cs:312`) wird durch das
  spätere `AddIdentity` (Z. ~380) auf `Identity.Application` als Default-Scheme zurückgesetzt
  (Cookie `FinanceManager.Identity`, Z. 401) — `HttpContext.User` ist daher beim Prerender
  anonym, bis `App.razor` explizit Bearer authentifiziert (Kommentar Z. 121–127 bestätigt das).
  Die Plan-Begründung, Bearer-Auth auf Hilfe freizugeben, ist korrekt und notwendig:
  `CurrentUserService.IsAuthenticated` liest `HttpContext.User` (`CurrentUserService.cs:46,57`).
- **Anonymous-Help-Regel:** `AuthReturnUrl.IsPublicPath` Z. 106–107 (`/help`, `/help/*`) und
  `IsBlockedPath` Z. 161–162 — öffentliche Erreichbarkeit bleibt gewahrt.
- **SSR-Tauglichkeit von `MainLayout` — stärkerer Beleg als im Inventory genannt:** `Legal.razor`
  und `Error.razor` haben **weder** `@rendermode` **noch** `@layout` → sie rendern `MainLayout`
  (DefaultLayout, `Routes.razor:5`) bereits heute unter reinem statischem SSR. Damit sind
  `RegisterLocationChangingHandler` (`MainLayout.razor:161`), `LocationChanged +=` (Z. 162),
  `OnAfterRenderAsync`-Keepalive-Guard (Z. 183–186) und `Dispose` (Z. 305–313, JS-Call hinter
  `_keepaliveRegistered`-Guard) unter SSR bereits produktiv bewährt. Die Inventory-Begründung
  („gleiche Pfade wie Prerender") stimmt; das `/legal`-Präzedenz ist sogar ein direkterer Beweis.
- **Guest-440px:** `app.css` `.inner` max-width 1200px (Z. ~311–315), Guest-Block
  `.app-shell.guest .inner { max-width: 440px; margin: 8vh auto 0 }` (Z. 331–335) — der
  `guest-help`-Modifier (1120px) ist nötig und richtig gedacht.
- **fmAuthLogout/forceLoad-Realität:** `auth.js:26–34` (fetch POST `api/auth/logout`,
  `resp.ok`), einziger Aufrufer ist `LogoutNavButton.razor:15` + `NavigateTo("login",
  forceLoad: true)` Z. 18. Nach dem Umbau wird `fmAuthLogout` toter Code (Plan benennt das
  korrekt, Cleanup optional).
- **CSRF-/Antiforgery-Freigabe des Form-POSTs:** `MapControllers()` ohne
  `RequireAuthorization` (`ProgramExtensions.cs:833`), `AuthController` ohne `[Authorize]`
  → `CookieCsrfProtectionMiddleware.RequiresValidation` (Z. 65–73) liefert `false`;
  `UseAntiforgery` (Z. 803) greift ohne Antiforgery-Metadaten am Endpoint ebenfalls nicht.
  Belegt durch `CookieCsrfProtectionTests.cs:91` (POST `api/auth/logout` ohne Token → 200;
  bleibt mit `HasFormContentType`-Verzweigung grün, da `null`-Body kein Form-Content-Type ist).
- **CSS-Selektoren:** `.nav-links .nav-action` sind Descendant-Selektoren
  (`app.css:108–131`) — ein `<form class="nav-action-form">` mit `display: contents` bleibt
  layout-transparent. `RazorRootAbsolutePathTests` scannt auch `action=`-Attribute —
  `action="api/auth/logout"` (relativ) ist konform.
- **`UpdateChrome`:** `"help"` → `Nav_Help` bereits gemappt (`MainLayout.razor:285`), Rail-Eintrag
  Z. 90–95, `"help"` nicht in `_useFullWidth` (Z. 294–302) → kein Inline-`style` auf der Hilfe
  (Null-Attribut wird von Blazor weggelassen) — CSP-konform.
- **Hilfe-Breite:** `.help-shell { width: min(1120px, calc(100% - 32px)) }`
  (`help-page.css:10–12`) — passt in `.inner` 1200px.
- **Test-Infrastruktur vorhanden:** `TestJwtTokens.Create` + `Cookie: FinanceManager.Auth=…`
  (Muster `CookieCsrfProtectionTests.cs:29–35`), `TestUserSeeder.EnsureUserAsync`,
  `AuthGateway.LoginAsync`, `PlaywrightWebAppFixture.CreateSessionAsync`,
  `acceptance-shots`-Screenshot-Konvention, bUnit `BunitContext`/`AddLoadingBar`/
  `PagesStringLocalizer`/`FakeCurrentUserService`-Muster — alles im Repo vorhanden.

## Kleinere Präzisierungen (keine Blocker, bei Umsetzung beachten)

1. **`HelpUi_LogoutForm_PostsToRelativeAuthEndpoint` (plan.md Z. 202–203):** Ein anonymer
   `GET /help` rendert **keine** Logout-Form — `LogoutNavButton` wird nur unter
   `CurrentUser.IsAuthenticated` ausgegeben (`MainLayout.razor:16`, `97`). Der Fact braucht
   einen authentifizierten Client (`TestJwtTokens.Create` + `Cookie`-Header +
   `HandleCookies=false`, Muster `CookieCsrfProtectionTests.cs:29–35`). Für
   `AuthLogout_FormPost_RedirectsToLogin` (plan.md Z. 204–205) zudem
   `WebApplicationFactoryClientOptions { AllowAutoRedirect = false }` setzen, sonst wird der
   302 transparent verfolgt statt assertiert.
2. **Guest-Hilfe-Optik:** `.app-shell.guest .inner` behält unter `guest-help` weiterhin
   `margin: 8vh auto 0` (`app.css:333`) — der Plan hebt nur die Breite. Vermutlich gewollt
   (zentrierte Help-Optik), sollte aber bewusst entschieden und ggf. im E2E-Screenshot
   verifiziert werden.
3. **Enhanced Navigation:** Auf interaktiven Seiten fängt `blazor.web.js` den Form-POST ab
   (Enhanced Nav); der 302 wird verfolgt und `/login` gerendert — funktional gleichwertig.
   Der optionale Logout-E2E-Klick (plan.md Z. 235–236) deckt genau diesen Pfad ab — empfehlen,
   ihn nicht wegzulassen, da `AuthGateway.LogoutAsync` (Cookie-Clear, `AuthGateway.cs:137–141`)
   den echten Button-Pfad **nicht** abdeckt.
4. **`LoginStatus` behält `@rendermode InteractiveServer`** (`LoginStatus.razor:3`): Auf
   `/help` prerendert es korrekt (Plain-Links), emittiert aber inerte
   `<!--Blazor:{…}-->`-Hydration-Marker — für CSP und die Inline-Script-Asserts harmlos
   (Kommentare, kein `<script>`). Bewusst so lassen; kein Handlungsbedarf.
5. **bUnit `MainLayoutTests` brauchen mehr Services als im Plan genannt:** verschachteltes
   `LoginStatus` zieht `IInstalledReleaseMetadataProvider` nach sich
   (`ProgramExtensions.cs:270`; Fake-Muster in `LoginStatusTests.cs:30–41`), dazu
   `Services.AddLoadingBar()` und Localizer. `JSInterop.Mode = Loose` empfohlen —
   `OnAfterRenderAsync`/`LocationChanged` feuern `financeManager.keepalive.*`/
   `financeManager.loadingBar.*`-Interop-Aufrufe (vgl. `CardPageBackNavigationTests.cs:53–54`),
   die teils in fire-and-forget-Tasks landen.
6. **`fmAuthLogout`-Fallback-Verlust:** Der bisherige JS-Pfad navigierte auch bei
   API-Ausfall noch per `forceLoad` zur Login-Seite; der Form-POST zeigt bei Netzfehler die
   Browser-Fehlerseite. Akzeptable, geringfügige Verhaltensänderung — im Issue-Kommentar
   erwähnenswert.
7. **@rendermode-Ausnahme greifbar machen:** Die Abweichung ist im Plan sauber begründet
   (plan.md Z. 183, 265–267). Damit sie später nicht „versehentlich repariert" wird, kurzer
   Kommentar in `HelpHub.razor`/`HelpPageView.razor` (oder Verweis auf
   `HelpSecurityMiddlewareTests`) empfohlen.

## Akzeptanzkriterien-Abdeckung

- Menüleiste auf jeder Hilfeseite: ✔ authentifiziert volle Rail; anonym Guest-Chrome
  (Brand + Login) — konsistent mit dem App-Verhalten auf `/legal`/`/login`.
- Direkte Rücknavigation über die Menüleiste: ✔ Rail-`NavLink`s (für anonyme Nutzer führt
  der einzig mögliche Weg ohnehin über Login — App erfordert Auth).
- Hilfe-Inhalte unverändert: ✔ `HelpHub`/`HelpPageView` bleiben unangetastet; `resx` ohne
  neue Keys (alle benötigten Keys existieren, u. a. `Nav_Help` 1347, `Help_SkipToSearch` 3008,
  `Nav_Logout` 3489).
- E2E-/Abnahme-Screenshot: ✔ `s3-help-with-menu.png` in `acceptance-shots` geplant.

## AGENT.md-Prüfung

- resx-Pflicht: eingehalten (keine neuen Texte).
- Root-absolute Pfade: eingehalten (`action="api/auth/logout"` relativ;
  `LocalRedirect(Request.PathBase + "/login")` = erlaubte serverseitige PathBase-Ausnahme,
  Präzedenz `AuthenticationRedirectMiddleware`).
- `@rendermode`-Regel: bewusste, dokumentierte Ausnahme — durch die gepinnten
  `HelpSecurityMiddlewareTests` fachlich erzwungen. Sauber begründet.
- Übrige Regeln (Ribbon-Gruppierung, Backup, Benutzerbezug, Enum-Coverage): nicht betroffen.
