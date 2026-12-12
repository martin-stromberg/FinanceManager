# Usability-Review (Endanwendersicht) — Issue #672

Status: **Befunde vorhanden**

Geprüft ohne Kenntnis von plan.md/review.md/review-code.md, allein auf Basis von
`requirement.md` und dem aktuellen Stand der migrierten Oberflächen, insbesondere
`FinanceManager.Web/Components/Shared/ReconnectModal.razor`,
`FinanceManager.Web/Components/Shared/LoadingBar.razor`,
`FinanceManager.Web/wwwroot/js/fm-reconnect-modal.js`,
`FinanceManager.Web/wwwroot/js/financeManager.js` (Loading-Bar-Steuerung),
`FinanceManager.Web/wwwroot/css/app.ReconnectModal.css` / `app.LoadingBar.css` /
`theme.Dark.ReconnectModal.css` sowie Stichproben der CSSOM-migrierten Visualisierungen
(`PortfolioRiskCard.razor`, `ReportDashboard.razor`, `MonthlyBudgetKpi.razor`).

## Positiv festgestellt (keine Befunde)

- Texte des Reconnect-Modals sind vollständig lokalisiert (de + en, resx), verständlich
  formuliert und handlungsorientiert („Seite neu laden", „Erneut versuchen", „Fortsetzen").
- Blockierende Zustände (failed/paused/resume-failed/rejected, zentriert mit Backdrop) und
  nicht-blockierende Zustände (show/retrying, dezente Karte unten, kein Backdrop) sind
  visuell klar unterscheidbar — das entspricht der Erwartung, dass der Nutzer bei kurzen
  Verbindungsabbrüchen nicht aus der Arbeit gerissen wird.
- Buttons sind echte `<button type="button">` mit sichtbarem `:focus-visible`-Ring,
  Touch-Ziele (padding 8/14px) und Umbruch (`flex-wrap`) sind mobil tauglich; Dialogbreite
  `min(480px, 100vw - 32px)` passt auf schmale Viewports.
- Die dekorative Punkt-Animation ist `aria-hidden`; der Dialog trägt `role="alertdialog"`
  mit benanntem Titel (`aria-labelledby`).
- Die Retry/Resume/Reload-Aktionen sind funktional plausibel verdrahtet: `Blazor.reconnect()`,
  `resumeCircuit()`-Fallback, Reload-Fallback bei toter Circuit-Verbindung, automatischer
  Retry bei Rückkehr in den sichtbaren Tab. Die Aktionen können also tatsächlich funktionieren.
- Die LoadingBar stoppt zuverlässig: serverseitig über `LocationChanged` in `MainLayout.razor`
  sowie clientseitig bei Validierungsfehlern und `pageshow`; ein „hängender" Ladebalken nach
  abgeschlossener Navigation ist nicht zu erwarten. Mobile Position (`top: 54px` unter 900px)
  deckt sich mit der tatsächlichen mobilen Topbar-Höhe (`min-height: 54px`, app.css).
- Die CSSOM-Brücke (`fm-css-vars.js`) wird in den Stichproben nach jedem Render aufgerufen
  (`CssVars.ApplyAsync` in `OnAfterRenderAsync`); dynamische Breiten/Farben der Charts und
  Gauges bleiben damit sichtbar — kein Hinweis auf „leere" Balken nach der Migration.
- Dark-Theme-Anpassungen für das Reconnect-Modal sind vorhanden; Kontraste der primären
  Aktion (Akzentfarbe + Kontrasttext) sind theme-variabel gelöst.

## Befunde

### B1 (mittel) — Countdown erzeugt Screenreader-Dauerbeschallung

Der Dialog trägt `aria-live="polite"` auf dem gesamten `role="alertdialog"`-Container
(`ReconnectModal.razor` Zeile 14). Das Framework aktualisiert
`#components-seconds-to-next-attempt` (Zeile 32) im Retrying-Zustand einmal pro Sekunde.
Endanwender-Wirkung: Screenreader-Nutzer hören während der gesamten Wiederverbindungsphase
jede Sekunde eine neue Ansage („Nächster Versuch in 8 Sekunden … 7 … 6 …"), die alle anderen
Ausgaben überlagert und die Bedienung praktisch unmöglich macht.
Korrekturvorschlag: Den Countdown aus der Live-Region nehmen, z. B. `aria-hidden="true"` auf
die `reconnect-countdown`-Zeile (der Wert ist ohnehin rein informativ) oder `aria-live` nur
auf die statischen Statusmeldungen statt auf den Gesamtdialog legen.

### B2 (mittel) — Fokus wird in nicht-blockierende Zustände gezogen und geht beim Ausblenden verloren

`fm-reconnect-modal.js` (`focusPrimaryAction`) setzt den Fokus bei jedem erstmaligen Eintritt
in einen Zustand auf den ersten Aktionsbutton — auch bei `show` und `retrying`, die bewusst
als nicht-blockierende Bottom-Benachrichtigung gestaltet sind. Zwei Endanwender-Wirkungen:

1. Nutzer, die gerade lesen oder in ein Feld tippen, verlieren schon beim ersten kurzen
   Verbindungsabbruch abrupt ihren Tastatur-/Lesekontext, obwohl der Zustand sie gar nicht
   blockieren soll.
2. Bei erfolgreicher Wiederverbindung (`hide`) wird der Fokus nicht zurückgesetzt: Er bleibt
   auf einem jetzt unsichtbaren Button. Tastaturnutzer wissen nicht mehr, wo sie sind; der
   nächste Tab-Sprung startet an einer unvorhersehbaren Stelle.

Korrekturvorschlag: Fokus nur in den blockierenden Zuständen (failed, paused, resume-failed,
rejected) setzen; vor dem ersten Fokuswechsel das aktive Element merken und beim Übergang nach
`hide` dorthin zurückkehren (Fallback: Hauptinhalt).

### B3 (mittel) — Blockierende Zustände sind per Tastatur nicht blockierend

In den Zuständen failed/paused/resume-failed/rejected verhindert der Backdrop nur
Mausinteraktionen (`pointer-events`). Die dahinterliegende Anwendung ist weder `inert` noch
`aria-hidden`, und es gibt keinen Fokus-Loop im Dialog. Endanwender-Wirkung: Tastatur- und
Screenreader-Nutzer können hinter den modal wirkenden Dialog tabben und dort Ribbon-Aktionen,
Links und Quick-Edit-Felder erreichen, die wegen der toten Circuit-Verbindung wirkungslos
bleiben oder irreführende Rückmeldungen erzeugen — ein widersprüchliches Bedienbild zum
visuell suggerierten Modal-Charakter.
Korrekturvorschlag: In blockierenden Zuständen `inert` (bzw. `aria-hidden`) auf den
Anwendungs-Container setzen und beim Verlassen des Zustands wieder entfernen, alternativ
einen Fokus-Loop innerhalb des Dialogs implementieren.

### B4 (niedrig) — Keine Reduced-Motion-Reduktion für Daueranimationen

Weder die Reconnect-Pulsanimation (`reconnect-pulse`, Endlosschleife in show/retrying) noch
der Loading-Bar-Sweep (`fm-loading-bar-sweep`, Endlosschleife während des Ladens) reagieren
auf `prefers-reduced-motion`; im Projekt existiert die Media-Query bislang nur in
`app.HomeKpiGrid.css`. Endanwender-Wirkung: Nutzer mit vestibulärer Empfindlichkeit oder
Reizüberflutungsproblemen bekommen bei jeder Navigation und jedem Verbindungsabbruch eine
nicht abschaltbare Dauerbewegung im sichtbaren Bereich.
Korrekturvorschlag: `@media (prefers-reduced-motion: reduce)` in `app.LoadingBar.css` und
`app.ReconnectModal.css` ergänzen (Animation deaktivieren oder auf ein einzelnes,
statisches Ladesymbol reduzieren).

### B5 (niedrig) — Ladezustand ist für Screenreader-Nutzer unsichtbar

Die LoadingBar ist `aria-hidden="true"` und besitzt keine textuelle Alternative. Visuell
erhalten Nutzer bei jeder Navigation und Ribbon-Aktion eine klare Rückmeldung („es lädt"),
blinde Nutzer erhalten während teils mehrsekündiger Ladevorgänge gar keine Rückmeldung und
wissen nicht, ob ihre Eingabe angekommen ist. (Verhalten entspricht mutmaßlich dem
früheren Paket, ist also keine Migration Regression, aber im migrierten Stand unverändert
übernommen.)
Korrekturvorschlag: Beim Start/Stop der Bar eine visuell versteckte `role="status"`-
Meldung aktualisieren (z. B. „Seite wird geladen" / fertig), damit die Rückmeldung
gleichwertig wahrnehmbar ist.

### B6 (niedrig) — Ohne Ausführung von fm-reconnect-modal.js zeigt der Dialog nur einen Titel

Die Zustandsblöcke werden ausschließlich per JavaScript-Klasse `reconnect-state-active`
sichtbar geschaltet. Lädt das Wiring-Skript nicht oder zu spät (z. B. blockiert,
Netzwerkfehler beim Nachladen, Skriptfehler), zeigt der Dialog im Fehlerfall nur die
Überschrift „Verbindung unterbrochen" plus Animation — ohne Erklärungstext und ohne
funktionierende Schaltflächen; der Nutzer erfährt nicht, dass ein Neuladen hilft.
Endanwender-Wirkung: Im ohnehin gestörten Fehlerfall fehlt genau die Handlungsanleitung,
die den Nutzer retten würde.
Korrekturvorschlag: Für den wichtigsten Endzustand (`failed`) eine noscript-/fallbackfähige
Darstellung vorsehen — z. B. den Failed-Block per CSS-Selektor direkt auf
`#components-reconnect-modal.components-reconnect-failed` sichtbar schalten, sodass die
Meldung auch ohne Wiring-Skript erscheint (Buttons benötigen weiterhin JS, aber Reload per
einfachem Link wäre als Fallback denkbar).

### B7 (niedrig) — Retry-Button in show/retrying konkurriert mit dem automatischen Countdown

In den Zuständen show und retrying steht ein „Erneut versuchen"-Button, während gleichzeitig
die Meldung „Die Verbindung wird wiederhergestellt …" bzw. der automatische Countdown läuft.
Endanwender-Wirkung: Nutzer verstehen nicht, ob sie etwas tun müssen oder ob die App es selbst
richtet; ein Klick während eines laufenden Framework-Retries startet einen konkurrierenden
Verbindungsversuch. Die Meldung verspricht Automatik, der Button suggeriert erforderliche
Handlung — widersprüchliche Rückmeldung.
Korrekturvorschlag: Entweder den manuellen Retry in show/retrying entfallen lassen (Automatik
klar kommunizieren, manueller Eingriff erst ab `failed`) oder die Meldung umformulieren
(„Sie können warten oder es jetzt erneut versuchen").

## Nicht geprüft / Einschränkungen

- Reine Code-/Markup-Prüfung ohne Laufzeit-Browserdurchlauf; tatsächliche Kontrastwerte der
  zufälligen Loading-Bar-Farben (Palette aktuell nur `currentColor`) und das exakte
  Framework-Timing der Zustandsklassen wurden nicht im Browser verifiziert.
- Die übrigen migrierten Oberflächen wurden nur stichprobenartig betrachtet; ein
  vollständiger visueller Regressionstest steht ohnehin als eigenes Akzeptanzkriterium aus.

## Abschlussbewertung nach Iteration (2026-12-08)

B1 bis B7 wurden umgesetzt beziehungsweise bewusst CSS-seitig gelöst: Countdown ist `aria-hidden`, nicht-blockierende Zustände ziehen keinen Fokus, blockierende Zustände machen die Anwendungsschale inert und stellen den vorherigen Fokus wieder her, Reduced-Motion ist vorhanden, die LoadingBar besitzt eine lokalisierte Status-Live-Region, der Failed-Zustand hat einen CSS-Fallback, und manuelle Aktionen wurden aus den automatischen show/retrying-Zuständen entfernt. Die finale Sichtprüfung zeigt keine neue Bedienblockade.

Status: **abgenommen**.
