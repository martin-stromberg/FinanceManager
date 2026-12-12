# Code-Review — Issue #672 (CSP style-src vollständig von unsafe-inline befreien)

**Status:** Befunde vorhanden

**Geprüfter Stand:** Feature-Branch gegen `staging`, inklusive aller committed Änderungen
(Commits `220630cd`, `d7861146` u. a.) und der uncommitted Änderungen im Arbeitsbaum
(u. a. `ReconnectModal.razor`, `fm-reconnect-modal.js`, Paket-10-Tests, Guard-Erweiterungen).
Geprüfte Schwerpunkte: CSS-Migration (Korrektheit/Spezifität), zentrale `fm-css-vars`-Brücke,
LoadingBar-Verhaltensäquivalenz, ReconnectModal/JS in allen Framework-Zuständen,
Race Conditions, CSP-Header/Guard-Tests, Pfadregeln, Threadsicherheit.
Referenz für den Framework-Vertrag: `dotnet/aspnetcore` `release/10.0`
(`UserSpecifiedDisplay.ts`, `DefaultReconnectionHandler.ts`, `CircuitManager.ts`).

## Positivfeststellungen (keine Befunde)

- **Framework-Vertrag der Reconnect-UI ist korrekt verstanden und umgesetzt.** Alle sieben
  .NET-10-Zustandsklassen (`show/hide/retrying/failed/paused/resume-failed/rejected`) sind im
  CSS abgedeckt; das Element steht vor `_framework/blazor.web.js` im DOM (Integrationstest
  belegt die Reihenfolge); die fehlenden optionalen Spans `#components-reconnect-max-retries`/
  `#components-reconnect-current-attempt` sind frameworkseitig null-abgesichert. Erfolgreiches
  manuelles `Blazor.reconnect()`/`resumeCircuit()` blendet das Modal korrekt aus, weil
  `CircuitManager` bei Erfolg `reconnectionHandler.onConnectionUp()` aufruft und der Handler
  `display.hide()` inklusive `hide`-Event auslöst — kein hängenbleibendes Modal.
- **CSSOM-Brücke ist injektionssicher konzipiert**: striktes Zahlenformat (kein `1,5`, kein
  `12abc`), Hex-/Token-Whitelist für Farben, kein `cssText`/`setAttribute('style')`/`insertRule`,
  Entfernen invalider/fehlender Properties gegen Stale-Werte nach Blazor-Diffing.
  `calc(var(--fm-*) * 1%/1px)`-Konsum und die `--fm-*: initial`-Resets gegen unerwünschte
  Vererbung der Custom Properties sind in den Stylesheets korrekt umgesetzt.
- **Guard-Tests** (`CspInlineArtifactGuardTests`) sind präzise: hashgenaue, dateiscoped
  Ausnahmen für genau zwei JS-Zeilen und vier OpenXML-Zeilen, leere Null-Baseline für
  Inline-Styles, keine `.cs`-Heuristik-Ausnahme. `SecurityHeadersTests` assertiert exakt
  `style-src 'self'` ohne `style-src-attr`/`'unsafe-hashes'`.
- **Pfadregeln eingehalten**: alle neuen `href`/`src` in `App.razor` relativ, keine
  root-absoluten internen Pfade in den neuen Dateien; `RazorRootAbsolutePathTests` grün.
- **Threadsicherheit**: `FmCssVarsInterop` zustandslos, `LoadingBarService` scoped und
  zustandslos, `FmWidthTokens` immutable statische Dictionarys — keine geteilte mutable
  Statik. JS-Interop-Ausnahmefilter (`JSDisconnectedException`, Prerendering) korrekt eng.
- **CSS-Migration**: keine verbleibenden `style=`-Attribute in `*.razor`; die migrierten
  Klassen existieren tatsächlich in den Stylesheets (Stichproben `mcp-security-settings`,
  `mcp-choice-row--clickable`, `fm-offscreen`, `fm-muted` verifiziert); Zahlenformatierung der
  `data-fm-*`-Attribute erfolgt invariant bzw. über `int` (kein Kultur-Komma-Problem).
- `RunAsync` stoppt die LoadingBar im `finally` — Action-Exceptions propagieren,
  Verhaltensäquivalent zum bisherigen Paket.

## Befunde

### 1. Race Condition: manuelles `retry()`/`resume()` läuft parallel zum Framework-ReconnectionProcess und zu sich selbst — Mittel

**Datei/Zeile:** `FinanceManager.Web/wwwroot/js/fm-reconnect-modal.js` Zeilen 99–116 (Click-Delegation), 124–154 (`retry`), 156–176 (`resume`); auslösendes Markup `FinanceManager.Web/Components/Shared/ReconnectModal.razor` Zeilen 24 und 36 (Retry-Button in den Zuständen `show` **und** `retrying`).

**Begründung:** Im Zustand `retrying` (und `show`) läuft der frameworkseitige
`ReconnectionProcess.attemptPeriodicReconnection` bereits aktiv — der Retry-Button ist dort
also bestenfalls redundant. Schlimmer: `Blazor.reconnect()` ist **nicht**
nebenläufigkeitsgeschützt. In `CircuitManager.reconnect()` (`release/10.0`) prüfen zwei
überlappende Aufrufe beide `connection.state !== Connected`, rufen beide `startConnection()`
auf und überschreiben `this._connection` — die zuerst zugewiesene SignalR-Verbindung wird
verwaist (nie geschlossen, bleibt als offener WebSocket bestehen), und beide Aufrufe invoken
`ConnectCircuit` mit derselben Circuit-ID, dessen serverseitiges Verhalten für parallele
Aufrufe nicht spezifiziert ist. Dieselbe Race entsteht durch Doppelklick auf Retry/Resume im
`failed`-/`paused`-Zustand (kein In-Flight-Schutz, Buttons werden nach dem Klick nicht
deaktiviert) sowie durch den automatischen `visibilitychange`-Retry, der mit einem
manuellen Klick kollidieren kann.

**Korrektur:** In `fm-reconnect-modal.js` eine modulokale In-Flight-Serialisierung einführen,
z. B. `var pendingAction = null;` und in `retry()`/`resume()` zu Beginn
`if (pendingAction) { return pendingAction; }` mit abschließendem Zurücksetzen im
`finally`/`then`; zusätzlich den geklickten Button während des Laufs `disabled` setzen.
Erwägen, den Retry-Button im `retrying`-Zustand ganz zu entfernen (das Framework versucht
dort ohnehin zyklisch), wie es die .NET-10-Vorlage vorsieht.

### 2. Fenster-Guard verhindert Neu-Verdrahtung eines ersetzten Modals — Niedrig

**Datei/Zeile:** `FinanceManager.Web/wwwroot/js/fm-reconnect-modal.js` Zeilen 19 (`GUARD`),
194–206 (Attach-Logik).

**Begründung:** Das `window.__fmReconnectModalWired`-Flag überlebt Enhanced Navigations
(window-Objekt bleibt bestehen). Wird `#components-reconnect-modal` bei einer Enhanced
Navigation zwischen statisch gerenderten Seiten (z. B. `/login`) durch ein frisches Element
ersetzt und das Script dabei erneut ausgeführt, bricht der Guard die Ausführung ab, bevor
`wire()` das neue Element überhaupt prüft — das neue Modal bleibt unverdrahtet (keine
Zustandsblöcke, keine Button-Aktionen). Der DOM-Marker `data-fm-reconnect-wired` allein
garantiert bereits Idempotenz auf demselben Element; der Fenster-Guard leistet damit nichts
Zusätzliches und ist im Ersetzungsfall aktiv schädlich. Die Exposition ist eng (sobald ein
interaktiver Circuit läuft, sind Navigationen clientseitig und die Shell persistent), aber
das vom Kommentar in Zeilen 9–12 behauptete Schutzversprechen wird vom Mechanismus nicht
eingelöst.

**Korrektur:** Den Window-Guard entfernen und bei jeder Scriptausführung `attach()` aufrufen
(`wire()` ist über den DOM-Marker bereits idempotent); alternativ das Modal-Element mit
`data-permanent` markieren und die Entscheidung in den Implementation Notes dokumentieren.

### 3. `stateFromClasses`-Fallback löst `retrying` fälschlich als `show` auf — Niedrig

**Datei/Zeile:** `FinanceManager.Web/wwwroot/js/fm-reconnect-modal.js` Zeile 20
(`STATES`-Reihenfolge) und 22–29 (`stateFromClasses`).

**Begründung:** Das Framework entfernt beim Übergang in den Retry-Zustand die
`components-reconnect-show`-Klasse **nicht**: `UserSpecifiedDisplay.update()` fügt
`components-reconnect-retrying` nur hinzu (`release/10.0`, `update()` ruft kein
`removeClasses()`). Während des Retrying trägt das Modal also gleichzeitig `show` **und**
`retrying`. `stateFromClasses` iteriert `STATES` in der Reihenfolge
`["show", "hide", "retrying", …]` und findet `show` zuerst — der Fallback liefert damit im
Retry-Zustand den falschen Zustand. Betroffen sind die Initialsynchronisation in `wire()`
(Zeile 120) und der Fall fehlenden `event.detail`; die Visualisierung zeigt dann den
`show`-Block ohne Countdown statt des `retrying`-Blocks. Die visuelle Shell ist davon nicht
betroffen (CSS behandelt `show`/`retrying` gleich), und der Normalpfad über
`event.detail.state` ist korrekt — daher nur Niedrig.

**Korrektur:** `STATES` so ordnen, dass die spezifischeren Zustände Vorrang haben, z. B.
`["rejected", "resume-failed", "paused", "failed", "retrying", "show", "hide"]`, oder
`stateFromClasses` dokumentiert auf das letzte gesetzte State-Event umstellen.

### 4. LoadingBar-Farbpalette wird unvalidiert in die hash-ausgenommene CSSOM-Zeile geschrieben — Niedrig

**Datei/Zeile:** `FinanceManager.Web/wwwroot/js/financeManager.js` Zeilen 20–29
(`getLoadingBarColors`), 52–56 (`startLoadingBar` mit
`el.style.setProperty("--fm-loading-bar-color", randomColor(el))`).

**Begründung:** Der Wert aus `data-loading-colors` wird — anders als bei der zentralen
`fm-css-vars`-Brücke — völlig unvalidiert in eine Custom Property geschrieben. Die
Decision-Record-Behauptung „browserverifizierte CSSOM-Wertsetzer"
(`Docs/maintenance/security-csp-inline-decision.md`, Abschnitt „Migrierte Mechanismen",
Punkt 4) trifft hier nicht zu: Custom-Property-Werte werden beim Setzen **nicht** geparst
oder verworfen (erst bei der Konsumierung), sodass auch syntaktisch „gültige", aber
unbeabsichtigte Werte wie `url(...)` oder `var(--*)`-Verweise akzeptiert würden. Der Wert
stammt aus serverseitiger Konfiguration (`LoadingBarOptions.Colors`), nicht aus
Benutzereingaben — ein Angriffsvektor besteht daher praktisch nicht, und externe
Ressourcenläde würden zusätzlich von `img-src 'self'` blockiert. Es verbleibt eine
Härtungslücke gegenüber dem eigenen Anspruch des Decision Records (Whitelist-Brücke als
einziger validierter Pfad), und Fehlkonfigurationen degradieren die Darstellung still.

**Korrektur:** Dieselbe Validierung wie die Brücke anwenden — in `getLoadingBarColors` nur
strict Hex (`/^#(?:[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$/`) und das Token `currentColor`
durchlassen, alles andere verwerfen; alternativ serverseitig in `AddLoadingBar` per
`Validate(...)` auf dasselbe Alphabet einschränken und den Guard-Kommentar in
`CspInlineArtifactGuardTests` um diesen Verweis ergänzen.

## Residuen / Hinweise ohne Befundcharakter

- **Kompilier- und Testlauf nicht Teil dieses Reviews.** Die uncommitted neuen Testdateien
  (`ReconnectModalTests`, `ReconnectModalRenderTests`, `ReconnectModalPlaywrightTests`,
  `fm-reconnect-modal.test.mjs`) wurden statisch begutachtet, aber nicht erneut ausgeführt;
  der Paket-10-Notes-Eintrag und die Evidence-Verzeichnisse belegen grüne Läufe. Vor dem
  Merge sollte der Vollaufbau inklusive `node --test scripts/fm-reconnect-modal.test.mjs`
  und der Drei-Engine-Playwright-Theory erneut nachgewiesen werden.
- Der automatische `visibilitychange`-Retry im `failed`-Zustand (Zeilen 92–96) kann ohne
  Nutzerinteraktion bis zum `reloadPage()` führen. Das ist vertretbar, weil der Circuit im
  `failed`-Zustand ohnehin verloren ist und `retry()` zunächst echtes Reconnect/Resume
  versucht; es ist aber eine bewusste UX-Entscheidung, die in den Implementation Notes so
  dokumentiert bleiben sollte.
- `data-fm-height-px` wird auf maximal 1000 clamped; ein zukünftiger Aufrufer mit
  `BarsHeightPx > 1000` erführe eine stille Verzerrung — dokumentiertes Brückenverhalten,
  aktuell kein realer Aufrufer betroffen.
- Die Fokussierung der primären Aktion beim erstmaligen Eintritt in `show`/`retrying` kann
  einen gerade tippenden Benutzer aus dem Eingabefeld reißen; sie entspricht jedoch dem
  `alertdialog`-Muster der .NET-10-Vorlage und wurde daher nicht als Befund gewertet.

## Abschlussbewertung nach Iteration (2026-12-08)

Alle vier Code-Befunde wurden behoben und mit Tests abgesichert: manuelle Operationen sind serialisiert, DOM-Ersetzungen werden erneut verdrahtet, zusammengesetzte Framework-Zustandsklassen werden mit korrekter Priorität aufgelöst und die LoadingBar-Farbpalette ist server- wie clientseitig auf Hex/`currentColor` eingeschränkt. Der finale Guard-/Header-/Reconnect-/LoadingBar-Lauf ist grün; der Inline-Style-Negativtest wertet jetzt die reale Chromium-CSP-Meldung korrekt aus.

Status: **abgenommen**.
