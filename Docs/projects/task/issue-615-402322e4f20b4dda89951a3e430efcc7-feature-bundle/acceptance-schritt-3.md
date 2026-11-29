# Abnahme – Schritt 3: Hilfeseiten ins Anwendungslayout integrieren (Issue #628)

**Datum:** 28.11.2026
**Schritt-Branch:** `task/issue-615-…-feature-bundle-schritt-3-hilfe-layout`
**Commits:** Planung `bbc861a5`, Implementierung `1bbe104f`

## Abnahme-Checkliste

- [x] **Planung vollständig geprüft** — `plan-check.md`: „Plan vollständig" (5 Präzisierungen berücksichtigt)
- [x] **Implementierung gemäß Plan** — `review.md`: „Vollständig umgesetzt"
- [x] **Code-Review ohne Befunde** — `review-code.md`: „Keine Befunde" (Security-Pinning verifiziert intakt: kein blazor.web.js/Inline-Script/unsafe-inline auf /help)
- [x] **Usability-Review ohne offene Befunde** — `review-usability.md`: „Keine Befunde" (anonyme Sackgasse behoben: Sidebar+Topbar für Guests sichtbar; Skip-Link versteckt bis Fokus)
- [x] **Build sauber** — 0 Fehler
- [x] **Unit-/bUnit-Tests grün** — 2728/2728 (MainLayoutTests, LogoutNavButtonTests neu)
- [x] **Integrationstests grün** — 183/183 (Security-Pinning-Tests unverändert grün)
- [x] **E2E-Tests grün** — Help 5/5; AuthenticationFlow 11/11; ChangePassword+PathBaseSmoke 14/14
- [x] **UI-Nachweis** — 2 Abnahme-Screenshots sichtgeprüft (`s3-help-with-menu.png`: Rail+Topbar, `s3-help-guest-chrome.png`: Guest-Chrome mit Anmelden-Link)
- [x] **Dokumentation** — `RELEASE_NOTES.md` (de/en), `CHANGELOG.md`, `Docs/help/programminformationen/ablauf-technisch.md` §6
- [x] **Projektregeln** — Pre-Commit-Hooks grün; keine root-absoluten Pfade; `@rendermode`-Ausnahme dokumentiert

## Bekannte/akzeptierte Punkte

- Hilfeseiten bleiben statisches SSR (bewusste Security-Architektur, durch `HelpSecurityMiddlewareTests` gepinnt) — keine volle Interaktivität dort, aber Menüleiste + Navigation funktionieren.
- `fmAuthLogout` in `auth.js` ist toter Code (Cleanup optional, nicht Teil des Schritts).
- Form-POST-Logout zeigt bei Netzfehler die Browser-Fehlerseite statt JS-Fallback (akzeptabel, dokumentiert).

**Ergebnis:** Schritt 3 **angenommen**.
