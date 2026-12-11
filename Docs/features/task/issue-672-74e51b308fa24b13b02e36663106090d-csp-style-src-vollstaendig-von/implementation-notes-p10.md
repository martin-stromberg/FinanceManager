# Implementation Notes — Teilauftrag Paket 10 (CSP-kompatible Framework-Reconnect-UI)

Stand: ungecommitteter Arbeitsstand auf dem Feature-Branch. `SecurityHeadersPolicy.cs` wurde
bewusst nicht angefasst (zentrale Hoheit, Paket 11). Zentrale Guards/Baselines unverändert.

## 1. Umsetzung gemäß Plan Abschnitt 9.2

1. **Serverseitig gerendertes Modal.** Neue statische Komponente
   `FinanceManager.Web/Components/Shared/ReconnectModal.razor` rendert
   `#components-reconnect-modal` mit initialer Klasse `components-reconnect-hide`. Sie wird in
   `App.razor` im selben `@if (!_isHelpSurface)`-Block wie `<LoadingBar />` eingebunden — die
   Hilfe-Surface bleibt unverändert ohne Modal. Das Element steht im Body vor
   `_framework/blazor.web.js` (Integrationstest `ReconnectModalRenderTests` assertiert die
   Reihenfolge), sodass beim Framework-Start der `UserSpecifiedDisplay`-Pfad aktiviert wird.
   Kein `style`-Attribut, kein `<style>`-Element, kein Inline-Handler im Markup.
2. **Zustands-Textblöcke.** Pro sichtbarem Framework-Zustand (`show`, `retrying`, `failed`,
   `paused`, `resume-failed`, `rejected`) ein Block mit `data-reconnect-state`; alle Texte aus
   `Resources/Components/Shared/ReconnectModal.de.resx` / `.en.resx` über
   `IStringLocalizer<ReconnectModal>` — keine hartkodierten UI-Strings. Der Countdown nutzt das
   frameworkbefüllte Span `#components-seconds-to-next-attempt` mit lokalisiertem Vor-/Nachsatz.
3. **Buttons.** Echte `<button type="button">` mit `data-reconnect-action="retry|resume|reload"`,
   verteilt gemäß UX-Vertrag: Retry in show/retrying/failed, Resume in paused/resume-failed,
   Reload in failed/resume-failed/rejected (primäre Aktion).
4. **CSS.** `wwwroot/css/app.ReconnectModal.css` implementiert alle sieben Zustandsklassen:
   hide = `display:none`; show/retrying = nicht blockierende Karte unten mittig ohne Backdrop;
   failed/paused/resume-failed/rejected = zentrierter Dialog mit gedimmtem Backdrop (blockierend).
   Dark-Theme-Gegenstück `wwwroot/css/theme.Dark.ReconnectModal.css` nach Projektstandard, in
   `App.razor` in der Dark-Theme-Linkliste verlinkt (relativ, `<base href>`-kompatibel).
5. **JS.** `wwwroot/js/fm-reconnect-modal.js` (relativ in `App.razor` eingebunden):
   - verdrahtet ausschließlich per `addEventListener` am Modal (Klick-Delegation auf
     `data-reconnect-action`, keine Inline-Handler),
   - wertet `components-reconnect-state-changed` aus, schaltet `reconnect-state-active` an den
     inneren Blöcken und fokussiert die primäre Aktion,
   - Retry ruft `Blazor.reconnect()` auf, bei erreichbarem Server ohne Circuit anschließend
     `Blazor.resumeCircuit()` und sonst Reload (Framework-UX der .NET-10-Vorlage); bei
     Server-unerreichbar erneuter automatischer Versuch bei `visibilitychange`,
   - Resume ruft `Blazor.resumeCircuit()` auf, Reload lädt die Seite neu,
   - Idempotenz: Fenster-Guard gegen Mehrfachausführung plus DOM-Marker
     `data-fm-reconnect-wired` gegen Doppelverdrahtung; beim Attachen wird der bereits
     frameworkgesetzte Zustand synchronisiert.

## 2. Tests

- **bUnit** `FinanceManager.Tests/Components/ReconnectModalTests.cs` (4 Tests, grün): versteckter
  Grundzustand, keine `style`-Attribute/`<style>`-Elemente/`on*`-Handler, Abdeckung aller sechs
  sichtbaren Zustände und aller drei Aktionen, de/en-Restexte aus den echten resx-Ressourcen.
- **Integration** `FinanceManager.Tests.Integration/ReconnectModalRenderTests.cs` (2 Tests, grün):
  Modal genau einmal im Response-HTML von `/login` vor `blazor.web.js`, Fragment ohne
  Style-/Handler-Artefakte; `/help` enthält weder Modal noch Script (Hilfe-Surface-Unterscheidung).
- **Statische JS-Tests** `scripts/fm-reconnect-modal.test.mjs` (8 Tests, grün,
  `node --test`): Zustandsauflösung, Token-Matching, `reconnect-state-active`-Umschaltung,
  Idempotenz der Verdrahtung, Event-Verarbeitung — gegen minimale Fake-DOM-Implementierung,
  dependency-free wie bei `fm-css-vars.test.mjs`.
- **Guard-Tests**: `CspInlineArtifactGuardTests` (11/11) und `RazorRootAbsolutePathTests` (4/4) grün.

## 3. Drei-Engine-Entscheidung (Plan Abschnitt 9.3.2 / Paket 10 Aufgabe 6)

**Befund zur planmäßigen `setOffline`-Mechanik:** Der erste Implementationsansatz nutzte
`browserContext.setOffline(true)` gemäß Planabschnitt 9.3. Ergebnis des Probe-Laufs: **Chromium
grün** (WebSocket terminiert, Modal durchläuft show/retrying → hide), **Firefox und WebKit
schlagen fehl** — `setOffline` terminiert dort den bereits etablierten WebSocket nicht (Timeout
nach 60 s ohne Zustandswechsel). Das ist exakt die im Plan antizipierte Instabilität, für die
Abschnitt 9.3.1 ausdrücklich den Ersatzmechanismus „kontrolliertes Stoppen der Serververbindung
im Testfixture" zulässt.

**Zweiter Befund: Playwright-WebSocket-Routing ungeeignet.** Als erster Ersatz wurde
`page.RouteWebSocketAsync` mit manueller Frame-Weiterleitung erprobt. Ergebnis: Der Circuit kommt
gar nicht erst zustande — Blazor verwendet SignalR mit binärem MessagePack, und die
.NET-Frame-API von Playwright (`IWebSocketFrame`) verliert den Frame-Typ (`Text` ist nie null,
sondern stets die UTF-8-Decodierung der Bytes); weitergeleitete Binärframes gehen dadurch als
Textframes ein und die Gegenseite verwirft die Verbindung („Invalid input for MessagePack hub
protocol"). Frame-Weiterleitung ist mit dieser API nicht verlustfrei möglich.

**Finaler Mechanismus (engineunabhängig, deterministisch, payload-frei):** Die Tests
installieren per `context.AddInitScriptAsync` — CSP-frei, da die Auswertung auf
Automatisierungsebene und nicht als Seiteninhalt erfolgt — einen Wrapper um `window.WebSocket`,
der jeden geöffneten Socket in `window.__fmTestSockets` protokolliert. Der Test kappt den
Circuit durch `socket.close()` auf den aktiven Sockets (sauberes Client-Close löst wie ein
Netzwerkausfall die Framework-Reconnect-Logik aus) und blockiert Wiederverbindungen über das
Flag `window.__fmTestBlockSockets`: solange es gesetzt ist, wird jeder neu geöffnete Socket
unmittelbar nach `open` wieder geschlossen, sodass kein Retry stabil wird; zum Wiederherstellen
wird das Flag zurückgesetzt. Kein Frame wird je angefasst. Damit läuft
`Disconnect_ShowsModalAndReconnectHidesIt` als **Theory über Chromium, Firefox und WebKit**.
Der `failed`-Pfad (`PersistentDisconnect_ReachesFailedStateWithReloadPrompt`) ist
**Chromium-only**: das Ausschöpfen des Retry-Budgets dauert frameworkseitig mehrere Minuten
(Backoff-Staffel), und die Zustandsübergänge sind nachweislich engineunabhängige
Framework-Timer-Logik — der engineabhängige Teil (Verbindungsabbruch) wird durch die
Drei-Engine-Theory bewiesen. Diese Aufgabenverteilung ist die dokumentierte Entscheidung dieses
Pakets; die manuelle Checkliste unten bleibt als zusätzlicher Ersatznachweis hinterlegt.

Verbindliche Ersatz-Checkliste (manueller Nachweis), falls sich die WebSocket-Terminierung in
Firefox/WebKit als instabil erweist:

1. Anmeldung in der App, Home-Surface im interaktiven Circuit.
2. DevTools → Netzwerk → Offline-Schalter aktivieren.
3. Erwarten: Modal erscheint zunächst unten mittig (`show`/`retrying`), nach Retry-Budget
   blockierend zentriert (`failed`); Screenshot beider Zustände.
4. Konsole prüfen: keine `style-src`-Verletzung, kein CSP-Verstoß.
5. DOM-Inspektor: `#components-reconnect-modal` ohne `style`-Attribut, keine Shadow-Roots,
   keine frameworkerzeugten `<style>`-Elemente.
6. Offline-Schalter deaktivieren (nur solange das Retry-Budget nicht erschöpft ist):
   Modal verschwindet wieder (`hide`), Surface bleibt bedienbar.

**Testläufe in diesem Teilauftrag:**
- Chromium-Disconnect-/Reconnect-Zyklus (initiale `setOffline`-Variante): grün.
- Firefox/WebKit mit `setOffline`: fehlgeschlagen (WebSocket wird nicht terminiert).
- WebSocket-Routing-Variante: in allen Engines fehlgeschlagen (Frame-Typ-Verlust, s. o.).
- **Finale Init-Script-Variante: Drei-Engine-Theory (Chromium, Firefox, WebKit) grün** — gesamt
  ca. 16 s für alle drei Engines; Nachweis umfasst show/retrying-Übergang, Rückkehr nach hide,
  keine frameworkerzeugten `<style>`-Elemente, keine Shadow-Roots, keine `style`-Attribute am
  Modal, keine CSP-Verletzungen in der Konsole, Surface bleibt bedienbar. Nach dem
  Fokus-Fix (kein sekündliches Focus-Stealing während des Retry-Countdowns) erneut grün.
- **Chromium-`failed`-Pfad: grün** — Dauer exakt 6 min, passend zum frameworkseitigen
  Retry-Budget (maxRetries 30: 10 x ~0 s + 10 x 5 s + 10 x 30 s, siehe
  `CircuitStartOptions.computeDefaultRetryInterval` in release/10.0); assertiert
  `components-reconnect-failed`, aktivierter failed-Block per `reconnect-state-active`,
  sichtbarer Reload-Button, keine Style-Artefakte, keine CSP-Verletzungen. Hinweis für die
  CI-Laufzeit: dieser Test ist bewusst langsam, weil das Budget frameworkfest ist.

## 4. Bewusste Abweichung (für die Abweichungsliste des Gesamt-PR)

Eigen-Design der Reconnect-UI im FinanceManager-Stil (Design-Variante-B-Variablen, Glas-Dialog,
Dark-Theme-Gegenstück) statt des frameworkseitigen Shadow-DOM-Defaultdialogs — bewusst bereinigte
Abweichung, keine Regression: UX-Vertrag (nicht blockierender Hinweis während Retry, blockierende
Reload-Aufforderung bei endgültigem Fehlschlag, Resume-Hinweis bei pausiertem Circuit) ist
erhalten und zusätzlich lokalisiert (de/en).

## 5. Abweichungen vom Teilauftrag / offene Punkte

- Abweichung vom Planwortlaut bei 9.3.1: statt `setOffline` wird ein clientseitig
  testkontrollierter Verbindungsabbruch verwendet (Begründung und Befunde oben). Die
  Nachweis-Aussagen (Zustandsklassen, keine Style-Artefakte, keine CSP-Verletzung, Rückkehr nach
  hide) bleiben unverändert; der Nachweis ist engineübergreifend automatisiert statt nur
  Chromium+manuell.
- `SecurityHeadersPolicy.cs`, zentrale Guards und Baselines unverändert (zugewiesen an Paket 11 /
  übergeordneten Agenten).
