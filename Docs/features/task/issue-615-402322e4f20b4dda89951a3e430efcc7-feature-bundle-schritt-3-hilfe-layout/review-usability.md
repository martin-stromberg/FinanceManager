# Usability-Review – Schritt 3: Hilfeseiten im Anwendungslayout (Issue #628)

Sicht der nicht-technischen Anwenderin. Grundlage: Screenshots
`FinanceManager.Tests.E2E/bin/Debug/net10.0/acceptance-shots/s3-help-with-menu.png`
(authentifiziert) und `s3-help-guest-chrome.png` (anonym) sowie der zugehörige Code.

## Ergebnis: **Keine Befunde**

> Nachbearbeitung durch den Orchestrierer: Beide Befunde wurden behoben und per E2E-Test verifiziert
> (Guest-Chrome-Screenshot `s3-help-guest-chrome.png` zeigt jetzt Rail mit Anmelden-Link + Topbar;
> Skip-Link per `visually-hidden-focusable`-Regel versteckt).

## Was gut funktioniert

- **Rücknavigation (authentifiziert):** Die linke Menüleiste (Rail) ist vollständig sichtbar;
  ein Klick auf einen Eintrag (z. B. Konten) führt direkt zurück in die Anwendung —
  durch den E2E-Test `HelpHub_ShowsAppShellWithMenu_WhenAuthenticated` belegt.
- **Orientierung:** Die Topbar zeigt „Hilfe" und der Hilfe-Eintrag im Rail ist aktiv
  hervorgehoben. Die Anwenderin erkennt jederzeit, wo sie sich befindet.
- **Logout:** Der Logout-Button ist ein echtes Formular (`POST api/auth/logout`,
  `FinanceManager.Web/Components/LogoutNavButton.razor:3`) und funktioniert damit
  auch auf den statischen Hilfeseiten ohne Blazor-Circuit; er landet auf `/login`
  (`AuthController.cs:167–170`).
- **Hilfe-Inhalte:** Breadcrumb, Themenkarten (13 Topics), Suche und Hinweistexte
  sind in beiden Varianten unverändert lesbar; kein Layout-Bruch, Guest-Spalte ist
  korrekt auf 1120 px verbreitert.
- **Labels:** de/en konsistent über resx bzw. die `lang`-Ternaries der Hilfeseiten;
  Topbar-Titel „Hilfe"/„Help" deckt sich mit dem Rail-Eintrag.

## Befunde

### Befund 1 (mittel, behoben): Anonyme Hilfeseite ist eine Sackgasse – kein sichtbarer Weg zur Anmeldung

**Behandlung:** Die Guest-CSS-Regeln wurden auf `:not(.guest-help)` eingegrenzt — auf den
Hilfeseiten bleiben Sidebar und Topbar auch fuer Gaeste sichtbar (`app.css`). Die Gaeste-Sidebar
rendert ohnehin nur `.user-area` mit dem Anmelden-Link (`LoginStatus`); mobil oeffnet der
Hamburger jetzt die sichtbare Sidebar. E2E-Assertion von `Attached` auf `ToBeVisibleAsync`
geschaerft (`HelpPagePlaywrightTests.HelpHub_GuestShowsGuestChrome`).

Urspruenglicher Befund:

Auf dem Guest-Screenshot ist außer dem Hilfeinhalt **nichts** klickbar: kein
„Anmelden"-Link, kein Logo-Link, kein Rückweg. Der vorhandene Anmelde-Link
(`LoginStatus.razor:21`, `<a href="login">Anmelden</a>`) liegt innerhalb von
`nav.sidebar`, die für Gäste komplett ausgeblendet wird
(`app.css:328–331`: `.app-shell.guest .sidebar, .app-shell.guest .topbar { display: none; }`).
Der E2E-Test `HelpHub_GuestShowsGuestChrome` prüft den Link bewusst nur als
`Attached`, nicht als sichtbar.

Für eine nicht-technische Besucherin, die die öffentliche Hilfe liest und sich
danach anmelden möchte, gibt es keinen erkennbaren Klickpfad – sie müsste die URL
manuell editieren. Auf schmalen Bildschirmen verschärft sich das: Der Hamburger
in der mobilen Topbar bleibt sichtbar, öffnet aber eine per `display:none`
unterdrückte Sidebar.

**Empfehlung:** Im Guest-Chrome der Hilfeseiten einen sichtbaren „Anmelden"-/
„Zur Anmeldung"-Link anbieten (z. B. Brand-Bereich oder Fußzeile der Hilfeshell).

### Befund 2 (niedrig, kosmetisch, behoben): Skip-Link dauerhaft als ungestylter Link sichtbar

**Behandlung:** `.visually-hidden-focusable`-Regel (Bootstrap-kompatible Definition) in
`app.css` nachgeruestet — der Skip-Link ist jetzt nur noch bei Tastaturfokus sichtbar.

Urspruenglicher Befund:

Oben links steht in beiden Screenshots der violette, ungestylte Textlink
„Zur Hilfesuche springen" (`HelpLayout.razor:6`). Die Klasse
`visually-hidden-focusable` ist eine Bootstrap-Konvention; das Projekt lädt kein
Bootstrap und definiert die Klasse nirgends – der Link ist daher permanent sichtbar
statt nur bei Tastaturfokus. Für Anwenderinnen wirkt das wie ein defektes
Fremdelement über dem eigentlichen Layout.

Der Fehler bestand schon vor dieser Änderung, fällt jetzt aber prominent innerhalb
des Anwendungs-Chromes auf.

**Empfehlung:** Kleine CSS-Regel für `.visually-hidden-focusable` ergänzen
(versteckt, sichtbar bei `:focus`), oder Klasse gegen eine projekteigene Lösung tauschen.
