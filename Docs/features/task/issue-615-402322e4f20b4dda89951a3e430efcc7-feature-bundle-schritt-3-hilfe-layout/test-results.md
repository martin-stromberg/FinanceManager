# Testergebnisse – Schritt 3 (Hilfeseiten ins Anwendungslayout, #628)

## Build

- `dotnet build FinanceManager.sln` — 0 Fehler

## Unit-/bUnit-Tests

- `dotnet test FinanceManager.Tests` — **2728/2728 grün**
- Neu: `MainLayoutTests` (Rail bei Auth, active-Klasse Hilfe-Link, Guest-Chrome, guest-help-Tracking), `LogoutNavButtonTests`

## Integrationstests

- `dotnet test FinanceManager.Tests.Integration` — **183/183 grün**
- Neu in `HelpSecurityMiddlewareTests`: `HelpUi_RendersAppShell`, `HelpUi_LogoutForm_PostsToRelativeAuthEndpoint` (JWT-Cookie), `AuthLogout_FormPost_RedirectsToLogin` (302→/login; 200-Fall für fetch-Caller unverändert)
- Security-Pinning unverändert grün (`HelpSecurityMiddlewareTests`, `CookieCsrfProtectionTests`)

## E2E-Tests (PlaywrightWebAppFixture, echter Browser)

- `dotnet test FinanceManager.Tests.E2E --filter ~Help` — **5/5 grün**:
  - Authentifiziert: Rail sichtbar, `active` auf Hilfe-Eintrag, Topbar „Hilfe", Rail-Klick `list/accounts` = Rücknavigation
  - Hilfe-View + Breadcrumb; Form-Klick-Logout → `/login`
  - **Guest-Chrome:** Shell `guest guest-help`, 13 Topic-Cards, **Anmelden-Link in Sidebar sichtbar** (Befund-Fix), Inhalt >440px
- `AuthenticationFlowPlaywrightTests` 11/11, `ChangePasswordWellKnown` + `PathBaseSmoke` 14/14 (Locator-Scoping-Fixes verifiziert)

## Abnahme-Screenshots (sichtgeprüft)

1. `s3-help-with-menu.png` — authentifizierte Hilfe: Rail mit aktivem Hilfe-Eintrag, Topbar „Hilfe", Themen-Karten sauber
2. `s3-help-guest-chrome.png` — anonyme Hilfe: Rail mit **sichtbarem Anmelden-Link** (kein Dead-End mehr), Topbar „Hilfe", zentrierte Hilfeinhalte 1120px

## Nachbesserungen aus Usability-Review

- Guest-CSS auf `:not(.guest-help)` eingegrenzt → Sidebar/Topbar auch für anonyme Hilfe-Nutzer sichtbar (Sackgasse behoben)
- `.visually-hidden-focusable`-Regel ergänzt → Skip-Link nur bei Fokus sichtbar
