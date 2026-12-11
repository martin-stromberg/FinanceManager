# Plan-Check 3: `style-src 'unsafe-inline'` vollständig entfernen (Issue #672)

**Status: Plan vollständig**

Geprüft: final nachgeschärfter `plan.md` gegen `requirement.md`, `inventory.md`, alle Detaildokumente unter `inventory/`, die sieben Restbefunde aus `plan-check.2.md` sowie verifizierte externe Fakten zur .NET-10-Reconnect-Implementierung (`release/10.0`: `UserSpecifiedDisplay.ts`, `DefaultReconnectionHandler.ts`, `Boot.Server.Common.ts`, dotnet/aspnetcore PR #60376). Stichproben im Repository: `App.razor` (Hilfe-Erkennung, LoadingBar-Bedingung), `HelpHub.razor`/`HelpPageView.razor` (bewusst statisches SSR ohne interaktiven Circuit).

---

## 1. Ergebnis zu den sieben Restbefunden aus `plan-check.2.md`

| # | Befund aus `plan-check.2.md` | Bewertung im finalen Plan |
|---:|---|---|
| 1 | schwer: Framework-Reconnect-UI erzeugt dynamisches `<style>` | **Vollständig adressiert.** Neuer Abschnitt 9 (`plan.md:596-648`), eigenes Paket 10 (`plan.md:924-942`), DoD-Punkte 18/19 (`plan.md:1155-1156`), zwei Risikozeilen (`plan.md:1125-1127`), Entwicklerdoku-Verbot des Entfernens des Modals (`plan.md:1095`). Details zur technischen Verifikation siehe Abschnitt 2. |
| 2 | mittel: Engine-Dimension der Baselines | **Vollständig adressiert.** Abschnitt 6.1a (`plan.md:285-290`): `engine` als verbindliche Manifest-Dimension, Baseline-Paare je Engine, ausschließlich same-engine Vergleich, Cross-Engine-Vergleich ausdrücklich unzulässig, Umsetzung über vorhandene Playwright-Drei-Engine-Infrastruktur. |
| 3 | mittel: LoadingBar-Screenshotdeterministik | **Vollständig adressiert.** Abschnitt 6.1b (`plan.md:292-299`): verbindlicher `crypto.getRandomValues`-Stub per `addInitScript` (Wert 0 → `colors[0]` = `#4dabf7` in Vorher- und Nachherlauf), nur im Messkontext, farbunabhängige Geometrie-Assertions zusätzlich, Maskierung/Toleranz ausdrücklich nicht als Primärmechanismus. Entscheidung ist getroffen, nicht der Implementierung überlassen. |
| 4 | mittel: Guard-Scope für produktives JS | **Vollständig adressiert.** Abschnitt 7.3 (`plan.md:362-392`): vollständiger Scan aller `wwwroot/js/**/*.js` ohne Dateiausnahme, sechs Mustergruppen mit je Positive- und Negative-Control in einer konkreten Tabelle, exakt zwei per SHA-256-Zeilenhash registrierte Ausnahmen (LoadingBar-Farbsetter, Bridge-interne Zeilen), Scanabdeckung selbst getestet (`plan.md:980`), Ausweichformulierung entfällt ausdrücklich. Die Ausnahmen sind nicht zu breit: Sie sind zeilenscharf gehasht, jede weitere `element.style.*`-Zeile auch in denselben Dateien schlägt fehl, und die Bridge-Whitelist ist zusätzlich durch eigene Unit-Tests abgesichert. |
| 5 | mittel: Download-/Clipboard-„Sonderfall" | **Vollständig adressiert.** Verbindliche Grundsatzentscheidung (`plan.md:54`) und Matrixzeile (`plan.md:158`): `hidden`-Attribut für den Download-Anchor, externe Klasse `.fm-offscreen` mit vollständig definierter CSS-Spezifikation für die Clipboard-Textarea, **kein** registrierter Ausnahmefall, Live-DOM-Whitelist unverändert ohne Erweiterung. Der Widerspruch aus `plan-check.2.md` ist damit beseitigt. Unterpaket 5a verankert die `copyText`-Umstellung zusätzlich im Migrationspfad (`plan.md:829`). |
| 6 | niedrig bis mittel: LoadingBar-CSS-Vertrag unvollständig | **Vollständig adressiert.** Abschnitt 8.4 (`plan.md:542-552`) übernimmt den Paket-CSS-Vertrag nun vollständig: `left: 0`, `overflow: hidden`, initiales `opacity: 0`, `transform: translateZ(0)`, `currentColor`-Fallback semantisch korrekt erhalten (Property umbenannt, Fallback nicht), Pseudo-Element-Positionierung `top: 0; bottom: 0` samt Sweep-Geometrie und Keyframes. Die Parameter-/Options-Kompatibilität ist in Abschnitt 8.5 (`plan.md:574`) explizit und begründet entschieden: keine per-Instanz-Parameter, zentrale Options/DI, validiertes produktives Geometrieprofil, dokumentierte Kompatibilitätsgrenze. |
| 7 | niedrig bis mittel: Reviewgröße großer Pakete | **Vollständig adressiert.** Paket 4 in zwei Commits zerlegt (`plan.md:782`), Paket 5 in Vorarbeit 5.0 plus Unterpakete 5a–5f mit je eigenem Rohbestand, eigenen spezifischen Abschlusskriterien und vier gemeinsamen Abschlusskriterien (`plan.md:807-836`), Paket 7 analog in 7a–7f (`plan.md:866-881`). Reihenfolgen sind nach Risiko/Abhängigkeit begründet, paketübergreifende Integrationsnachweise definiert. |

**Ergebnis:** Alle sieben Restbefunde sind vollständig und ohne neue innerer Widersprüche adressiert.

---

## 2. Verifikation der kritischsten technischen Annahme: .NET-10-Reconnect-Mechanismus

Die zentrale Architekturannahme des Plans wurde gegen die tatsächliche `release/10.0`-Implementierung verifiziert und ist **korrekt**:

1. **UserSpecifiedDisplay-Pfad existiert und reicht aus.** `DefaultReconnectionHandler.onConnectionDown` prüft `document.getElementById(options.dialogId)`; existiert das Element, wird `new UserSpecifiedDisplay(modal, document, maxRetries)` verwendet, andernfalls `DefaultReconnectDisplay`. Ein serverseitig gerendertes `#components-reconnect-modal` erzwingt also tatsächlich den CSP-kompatiblen Pfad.
2. **`UserSpecifiedDisplay` erzeugt keinerlei Styles.** Die verifizierte Implementierung schaltet ausschließlich die sieben im Plan genannten Zustandsklassen um (`components-reconnect-show/-hide/-retrying/-failed/-paused/-resume-failed/-rejected`), schreibt optional `innerText` in Zähler-Elemente und dispatcht das Ereignis — kein `<style>`, kein `element.style`. Die Klassenliste des Plans ist vollständig und exakt.
3. **`Blazor.reconnect()` und `Blazor.resumeCircuit()` sind aufrufbar.** `Boot.Server.Common.ts` setzt beide Funktionen auf das globale `Blazor`-Objekt; genau so nutzt sie auch die offizielle Template-Komponente. Der Retry/Resume/Reload-Vertrag des Plans ist korrekt.
4. **`components-reconnect-state-changed` existiert** und wird bei jedem Zustandswechsel mit `detail` (state, ggf. `currentAttempt`/`secondsToNextAttempt`/`remote`) dispatched — wie der Plan annimmt.
5. **Prerender/Initialzustand korrekt:** Serverseitig initial `components-reconnect-hide` ist konsistent mit dem Framework, das bei `show()`/`hide()` ohnehin zuerst alle Klassen entfernt.
6. **Hilfe-Surface korrekt ausgenommen:** `HelpHub.razor`/`HelpPageView.razor` sind bewusst statisches SSR ohne Circuit (Kommentar in Zeile 3 beider Dateien); dort kann gar kein Reconnect-Pfad entstehen. Die Gleichsetzung mit der `<LoadingBar />`-Bedingung in `App.razor` ist korrekt.

Eine kleine, harmlose Ungenauigkeit: Der Plan formuliert, das Element müsse „beim Start von blazor.web.js" im DOM liegen (`plan.md:605`). Tatsächlich erfolgt der Lookup erst beim ersten `onConnectionDown`. Die Plan-Formulierung ist die strengere, sichere Richtung — serverseitig gerendert ist das Element ohnehin immer vorhanden. Kein Korrekturbedarf.

---

## 3. Bewertung der übrigen Prüffragen

### Guard-Konzept: Abgrenzung und Scanbarkeit

Die Abgrenzung serverseitige Inline-Artefakte vs. erlaubte CSSOM-Live-DOM-Properties (Abschnitt 2) ist eindeutig formuliert und scanbar: sechs verbotene Artefaktgruppen, vier strikt getrennte Testebenen (statischer Quelltest, Response-HTML parserbasiert, Live-DOM-Whitelist mit Standard-Eigenschafts-Verbot und `data-fm-*`-Herkunftspflicht, bUnit). Die Live-DOM-Whitelist ist eng: nur Bridge-gesteuerte Elemente oder LoadingBar, ausschließlich `--fm-*`-Custom-Properties, keine Standard-Eigenschaften, Herkunftsattribut zwingend. Die JS-Guard-Ausnahmen sind zeilenscharf gehasht und damit nicht zu breit (siehe Tabelle oben, Zeile 4).

### Visuelle Engine-Baselines und LoadingBar-Deterministik

Umsetzbar: Die Drei-Engine-Playwright-Infrastruktur existiert bereits inventarisiert, der same-engine-Vergleich ist architektonisch festgelegt, die konkrete Implementierung ist bewusst Paket 0 zugeordnet, während die Architekturentscheidung verbindlich im Plan steht. Die LoadingBar-Deterministik ist mit dem Stub-Ansatz reproduzierbar; der Fallback (`Math.random`) betrifft nur den separat getesteten Verhaltenspfad, nicht die Screenshots.

### Browser-/E2E-/Disconnect-Nachweise

Vollständig: E2E-Mindestumfang 15 Punkte inklusive Disconnect/Reconnect (`plan.md:1020`), Disconnect-Nachweis zunächst als Funktionstest, dann unter finaler CSP als Blocker für Paket 11 (`plan.md:644`), `failed`-Pfad zusätzlich zum Happy Path, Shadow-Root-Prüfung auf frameworkerzeugte `<style>`-Elemente, Vorhandensein-Assertion des Modals im Response-HTML als Fallback-Schutz (`plan.md:648`), Drei-Engine-Theory mit verbindlich dokumentiertem manuellem Ersatznachweis statt implizitem Entfall. Das ist der in `plan-check.2.md` geforderte Nachweisumfang.

### Vollständigkeit der 838 Baseline-Treffer plus LoadingBar/Reconnect

Die Arithmetik aus `plan-check.2.md` bleibt unverändert konsistent: 72+47+145+317+97+156 = 834 rohe Browser-Treffer + 4 gehashte OpenXML-Zeilen = 838; die Unterpaket-Summen von Paket 5 (30+9+68+33+57+56+53+11 = 317) und Paket 7 (18+20+9+17+10+5+1+8+7+4+2+2+1+12+12+8+9+1+2+2+4+2 = 156) stimmen. Die acht RenderTree-Styles liegen innerhalb der `GenericCardPage.razor`-Zählung von Paket 2. LoadingBar (Paket 8) und Reconnect-UI (Paket 10) sind als framework-/paketseitige Zusatzbestände über die 838 hinaus eigenständig abgedeckt. Der Kommentar-Fehltreffer in `MainLayout.razor` ist als Normalisierung eingeplant.

### Paketreihenfolge, Abschlusskriterien, finale Policy-Entfernung

Konsistent: Paket 0 (Messlatte/Gate) vor allem, Paket 1 (Infrastruktur) vor Migrationen, Pakete 2–7 senken die Baseline dateiweise auf null, Paket 8/9/10 vor Paket 11, `'unsafe-inline'` erst im letzten Schritt entfernt, kontrollierter Negativtest unter finaler CSP, automatischer Chromium-Reconnect-Nachweis als harter Blocker für die Policy-Änderung. Die 22 DoD-Punkte spiegeln alle verbindlichen Entscheidungen wider, inklusive der sieben Korrekturen. Risiko-Tabelle enthält die Reconnect-Risiken. `Docs/maintenance/security-csp-inline-decision.md` und `mstools-web-blazor-integration.md` sind als Dokumentationsziele benannt.

---

## 4. Verbleibende nicht blockierende Präzisierungshinweise

Die folgenden Punkte sind Implementierungsdetails auf Niveau „niedrig". Sie gefährden weder die Umsetzbarkeit noch die Nachweissicherheit des Plans und können innerhalb der geplanten Architektur und Paketstruktur gelöst werden; sie sollten bei der Umsetzung von Paket 10 beziehungsweise Paket 0 beachtet werden:

1. **`components-reconnect-state-changed` bubbelt nicht.** Das verifizierte Framework dispatches `new CustomEvent(name, { detail })` ohne `bubbles: true` — Listener müssen direkt am Modal-Element hängen, Event-Delegation auf `document` funktioniert nicht. Da Enhanced Navigation DOM-Elemente potenziell ersetzen kann, sollte die Implementierung eines der folgenden Mittel explizit wählen: `data-permanent` am Modal, erneute Initialisierung beim `enhancedload`-Ereignis oder Verlass auf die Script-Neuausführung bei Enhanced Navigation mit der ohnehin geforderten Idempotenz. Die im Plan als Analogie genannte LoadingBar (`plan.md:626`) ist hier nur bedingt vergleichbar, weil deren Listener auf `document`-Ebene hängen und Elementersetzung überleben. Empfehlung: In Paket 10 einen kurzen E2E-Schritt „Enhanced Navigation, dann Disconnect" oder eine dokumentierte Entscheidung ergänzen.
2. **Zähler-Elemente des Frameworks fehlen im Plan.** `UserSpecifiedDisplay` befüllt optional `#components-reconnect-current-attempt`, `#components-seconds-to-next-attempt` und `#components-reconnect-max-retries` mit `innerText`. Ihr Fehlen ist funktional toleriert, die volle Framework-UX-Parität („Rejoining, Versuch x von y in z s") umfasst sie aber. Empfehlung: Die drei Elemente ins serverseitige Markup aufnehmen — sie sind statisch, CSP-neutral und erfordern keine eigene Logik.
3. **`crypto.getRandomValues`-Stub:** In manchen Engines ist eine direkte Zuweisung an `crypto.getRandomValues` nicht ohne Weiteres möglich; üblich und robust ist `Object.defineProperty`. Reines Implementierungsdetail des Baseline-Skripts.
4. **Formulierung „de/en-Texte als per Klasse umschaltbare Textblöcke"** (`plan.md:627`) ist leicht mehrdeutig: Per Klasse umgeschaltet werden die Zustands-Textblöcke (show/retrying/failed/paused/…), die Sprache kommt aus der serverseitigen Lokalisierung des gerenderten Markups. Bei der Umsetzung ist die Sprachumschaltung nicht clientseitig nachzubauen.

Keiner dieser Punkte ist ein Widerspruch oder eine Lücke im Sinne der vorherigen Prüfrunden; alle betreffen Feinheiten innerhalb bereits verbindlich entschiedener Architektur.

---

## 5. Gesamturteil

**Plan vollständig.**

- Alle sieben Restbefunde aus `plan-check.2.md` sind vollständig adressiert, darunter der schwere Reconnect-Befund mit einer gegen die .NET-10-Quellen verifiziert korrekten technischen Architektur (UserSpecifiedDisplay-Pfad, vollständige Zustandsklassen, korrekte Retry/Resume-APIs, Nachweisstrategie).
- Es sind keine neuen schwerwiegenden Widersprüche entstanden. Die verbleibenden vier Hinweise in Abschnitt 4 sind niedrigrangige Implementierungspräzisierungen, die keine Planänderung erfordern, aber bei der Umsetzung von Paket 0 und Paket 10 berücksichtigt werden sollten.
- Arithmetik (838 Treffer), Paketreihenfolge, Unterpaket-Struktur, Abschlusskriterien, Guard-Konzept, Baseline-Deterministik und finale Policy-Entfernung sind konsistent und nachweissicher.

Der Plan kann umgesetzt werden.
