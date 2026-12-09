# Umsetzungsplan: `style-src 'unsafe-inline'` vollständig entfernen

**Issue:** #672  
**Feature-Ordner:** `docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/`  
**Status:** überarbeiteter Umsetzungsplan; noch nicht implementiert  
**Verbindliches Endziel:** Die normale interaktive Blazor-Surface wird mit `style-src 'self'` ausgeliefert. `'unsafe-inline'`, `style-src-attr`, pauschale CSP-Hashes und `'unsafe-hashes'` sind keine zulässigen Ausweichlösungen.

Dieser Plan berücksichtigt die Inventur auf Commit `9bd4a1f805c889416bc9f700ceac7c9fbf463c61`, alle Detailinventuren unter `inventory/` und sämtliche Korrekturen aus `plan-check.1.md` sowie die sieben verbindlichen Restbefunde aus `plan-check.2.md` (Framework-Reconnect-UI, enginebezogene Baselines, LoadingBar-Deterministik, JS-Guard-Scope, Download-/Clipboard-Entscheidung, vollständiger LoadingBar-CSS-Vertrag, Unterpaket-Struktur).

---

## 1. Ausgangslage, Ziel und nicht verhandelbare Entscheidungen

### 1.1 Ausgangslage

Die CSP wird zentral in `FinanceManager.Web/Services/SecurityHeadersPolicy.cs` erzeugt (nicht unter `Infrastructure/`). Dort enthält die normale Anwendung aktuell `style-src 'self' 'unsafe-inline'`; die Hilfe-Surface ist bereits strenger (`style-src 'self'`). Die aus #653 stammende Nonce-Infrastruktur für `script-src` ist vorhanden und bleibt unverändert.

Die technische Ratchet-Baseline `FinanceManager.Tests/Web/Security/csp-inline-style-baseline.json` enthält **838 rohe Treffer in 67 Dateien**:

- 830 Treffer des allgemeinen `style\s*=`-Musters,
- 8 zusätzliche RenderTreeBuilder-Styles, alle in `Components/Pages/GenericCardPage.razor`,
- 5 klar erkennbare Fehltritte: 1 Kommentar in `MainLayout.razor`, 4 OpenXML-/Spreadsheet-Vorkommen in `Services/BudgetReportExportService.cs`.

Semantisch bereinigt ergeben sich **825 Browser-/Markup-`style=`-Kandidaten in 66 Dateien** plus 8 RenderTree-Styles, also **833 serverseitig inline-style-erzeugende Kandidaten**. 748 `style=`-Kandidaten sind quelltextlich statisch, 77 enthalten Razor-/String-Ausdrücke; davon sind 38 kontinuierlich dynamisch, 30 diskret dynamisch, 5 schein-dynamische Konstanten und 4 konfigurationsgetriebene Breiten.

Die größten Rohcluster sind `ReportDashboard.razor` (75), `McpAuditPanel.razor` (68), `BudgetReport.razor` (62), `McpRightsEditor.razor` (57) und `McpApprovalsPanel.razor` (56).

### 1.2 Zielzustand

Für die normale Anwendung gilt am Ende:

```text
style-src 'self'
```

Produktives serverseitig gerendertes Markup enthält keine `style`-Attribute und keine `<style>`-Elemente mehr. Dynamische Darstellung bleibt erhalten und wird über externe Stylesheets, diskrete Klassen, SVG-Präsentationsattribute, native HTML-Elemente oder eine eng whitelisted CSSOM-Bridge abgebildet. Browsermatrix, visuelle Nachweise und Guards belegen den Zustand in Chromium/Edge, Firefox und WebKit.

### 1.3 Verbindliche Grundsatzentscheidungen

| Thema | Entscheidung | Status |
|---|---|---|
| CSP-Report-Only-Phase | Nicht verwenden; kein Alibi-Zwischenzustand. | bestätigt |
| `style-src-attr` | Nicht verwenden. | bestätigt |
| CSP-Hashes / `'unsafe-hashes'` | Nicht verwenden. | bestätigt |
| Externe CSS-Dateien | Hauptmechanismus nach bestehendem Muster `app.<Feature>.css` / `theme.Dark.<Feature>.css`. | bestätigt |
| SVG-Präsentationsattribute | Bevorzugter Mechanismus für SVG-native Geometrie und Farben, weil sie ohne JavaScript bereits im Prerender korrekt wirken. | bestätigt |
| CSSOM | Kontrolliert zulässig, ausschließlich über eine zentrale Whitelist-Bridge für numerische Einzelwerte und streng validierte Farben. Kein `cssText`, keine Regelstrings, keine Selektoren. | bestätigt, mit Go/No-Go-Gate |
| LoadingBar | Lokale CSP-kompatible Reimplementierung von Komponente, Service, JS-Verhalten und Tests. Kein Warten auf Upstream. | bestätigt |
| Browsermatrix | Chromium/Edge, Firefox und WebKit sind verbindlich. | bestätigt |
| Policy-Änderung | Letzter Produktivschritt nach Null-Ratchet und E2E-/Visual-Nachweisen. | bestätigt |
| Visuelle Baselines | Werden **vor jeder produktiven UI-Migration** erzeugt und eingefroren. Baselines sind **enginebezogen**: Jede Route/Viewport-Kombination wird in allen drei Engines (Chromium/Edge, Firefox, WebKit) separat erfasst und nur same-engine verglichen. | bestätigt |
| Framework-Reconnect-UI | Die .NET-10-`DefaultReconnectDisplay` erzeugt dynamische `<style>`-Elemente und Inline-Styles und ist unter der finalen CSP unzulässig. Verbindlich wird eine eigene, serverseitig gerenderte `components-reconnect-modal`-UI implementiert (UserSpecifiedDisplay-Pfad), siehe Abschnitt 9. | bestätigt |
| LoadingBar-Screenshotdeterministik | Die Zufallsfarbe wird in Baseline- und Nachmessskripten über einen kontrollierten `crypto.getRandomValues`-Stub deterministisch fixiert (Index 0 = erste Palettenfarbe). Keine Maskierung/Toleranz als Primärmechanismus. | bestätigt |
| Download-/Clipboard-Helfer | Vollständige Migration auf `hidden` beziehungsweise eine externe Offscreen-Klasse `.fm-offscreen`. Es gibt **keinen** zugelassenen Sonderfall für direkte `element.style.*`-Zuweisungen in produktivem JS. | bestätigt |

---

## 2. Verbindliche Begriffsklärung: serverseitige Inline-Styles vs. CSSOM-Live-DOM

Der bisherige Plan enthielt einen scheinbaren Widerspruch zwischen dem Ziel „keine Inline-`style`-Attribute“ und der CSSOM-Bridge. Dieser Abschnitt ist die verbindliche Auflösung.

### 2.1 Verbotene serverseitig gerenderte Artefakte

Unter dem Akzeptanzkriterium „keine Inline-`style`-Attribute und keine `<style>`-Elemente“ sind **serverseitig oder durch produktive Komponenten als Markup gerenderte Artefakte** zu verstehen. Verboten sind insbesondere:

1. `style="..."` oder `style='...'` in Razor-Templates, HTML-/SVG-String-Literalen, `(MarkupString)`-Vorlagen und RenderFragments;
2. `builder.AddAttribute(..., "style", ...)` im RenderTreeBuilder;
3. per `AddMarkupContent` eingebettete `style`-Attribute oder `<style>`-Elemente;
4. serverseitig gerenderte `<style>`-Elemente, unabhängig davon, ob ihr Inhalt statisch oder dynamisch ist;
5. clientseitig erzeugte HTML-Strings, die `style`-Attribute enthalten und anschließend in das DOM eingesetzt werden;
6. JavaScript-Operationen, die ein vollständiges Inline-Attribut materialisieren oder Style-Text injizieren:
   - `element.setAttribute('style', ...)`,
   - `element.style.cssText = ...`,
   - dynamisch erzeugte `<style>`-Elemente,
   - `insertRule` oder vergleichbare CSS-Regel-Injektion.

Diese Artefakte sind auch dann verboten, wenn sie technisch nicht mehr blockiert würden. Der Nullbestand bezieht sich auf das vom Server oder von produktivem Markup-Code erzeugte HTML.

### 2.2 Rechtliche und browserseitige Einordnung von CSSOM

Ein Zugriff wie

```js
element.style.setProperty('--fm-width-percent', '42');
```

ist ein JavaScript-/CSSOM-Schreibzugriff auf ein bereits vorhandenes Element. CSP-`style-src` beschränkt nach den inventarisierten Browser- und Spezifikationsbefunden Inline-`style`-Attribute, `<style>`-Elemente, `<link>`-Ziele und `@import`, aber nicht die CSSOM-Property-API. Diese Grundannahme wird dennoch vor der Massenmigration engineübergreifend verifiziert (siehe Abschnitt 5).

Wichtig: Nach einem CSSOM-Schreibzugriff zeigt der **Live-DOM** häufig ein serialisiertes `style`-Attribut, z. B. `style="--fm-width-percent: 42"`. Das ist eine browserseitige Materialisierung des CSSOM-Zustands, nicht ein serverseitig geliefertes Inline-Attribut. Es verletzt das Akzeptanzkriterium nicht, weil dieses ausdrücklich produktives serverseitig oder durch produktive Komponenten **als Markup** gerendertes HTML betrifft.

Trotzdem ist CSSOM projektseitig nicht frei verwendbar:

- erlaubt ist ausschließlich die zentrale Bridge mit whitelisted `data-fm-*`-Attributen;
- erlaubt sind die im LoadingBar-Vertrag definierten Farb-Custom-Properties;
- direkte neue `element.style.*`-Schreibzugriffe außerhalb dieser Stellen sind durch Guard oder statischen Test zu verhindern;
- JavaScript darf keine Standard-CSS-Eigenschaften über die Bridge setzen, sondern nur die registrierten Custom Properties.

### 2.3 Testunterscheidung

Tests müssen die beiden Welten strikt trennen:

1. **Statischer Quelltest:** `CspInlineArtifactGuardTests` erkennt serverseitige `style`-Attribute, RenderTree-Styles, `<style>`-Elemente und gefährliche JS-Artefakte.
2. **Response-HTML-Test:** Für initiale Dokument-Responses wird das rohe HTML aus dem Netzwerk/Response-Body ausgewertet. Es darf weder ein HTML-`style`-Attribut noch ein `<style>`-Element im produktiven Markup enthalten. Diese Prüfung erfolgt parserbasiert oder mit einer dokumentierten Attribut-Regex, nicht allein über den Live-DOM.
3. **Live-DOM-Test:** Eine pauschale Assertion `document.querySelectorAll('[style]').length === 0` ist nach Einführung der Bridge falsch und wird nicht verwendet. Stattdessen wird jedes im Live-DOM vorhandene `[style]`-Element geprüft:
   - Es muss ein von der Bridge gesteuertes Element oder die LoadingBar sein.
   - Die CSSStyleDeclaration darf ausschließlich erlaubte Custom Properties mit Präfix `--fm-` beziehungsweise der finalen LoadingBar-Custom-Property enthalten.
   - Keine Standard-Eigenschaft (`width`, `height`, `display`, `color`, `background`, `position`, `left`, `right`, `top`, `bottom`, `transform`, `border`, `margin`, `padding` usw.) darf dadurch gesetzt sein.
   - Elemente ohne erwartetes `data-fm-*`-/LoadingBar-Attribut sind ein Fehler, selbst wenn sie nur Custom Properties tragen.
4. **bUnit-/Komponententests:** Das gerenderte Komponentenmarkup vor JavaScript-Ausführung darf kein `style`-Attribut enthalten. `data-fm-*`-Attribute sind dagegen sichtbar und werden validiert.

Damit bleibt das Null-Inline-Style-Ziel messbar, ohne die CSP-rechtlich zulässige CSSOM-Materialisierung fälschlich als Servermarkup zu behandeln.

---

## 3. Scope

### 3.1 Vollständig im Scope

- alle `.razor`- und `.cs`-Dateien unter `FinanceManager.Web`, die im Ratchet erfasst sind;
- RenderTreeBuilder-Ausgaben und `AddMarkupContent`;
- `(MarkupString)`-Ausgaben von Ribbon-Icons, generischen Listen und SVG-Templates;
- produktive JavaScript-Dateien in `FinanceManager.Web/wwwroot/js`;
- `msTools.Web.Blazor`-LoadingBar inklusive Komponente, Service, JavaScript-Verhalten, DI und allen Aufrufstellen;
- zentrale CSP-Erzeugung, Guards, Ratchet, Unit-/Integrations-/E2E-Tests und Screenshot-Nachweise.

### 3.2 Eingeschränkt im Scope

- Hilfe-Surface: bereits strict; nur Regressionstest, keine Aufweichung.
- `BudgetReportExportService.cs`: OpenXML-/Spreadsheet-Artefakte sind kein Browsermarkup; sie werden über eine extrem enge Guard-Ausnahme behandelt, nicht als Inline-Style-Migration.
- `(MarkupString)`-Nutzereingaben: Die bestehende Sicherheitsbewertung von `AllowHtml` bleibt unverändert. Dieses Issue entfernt produktive Template-Styles und prüft repräsentative Ausgaben; es macht fremde HTML-Nutzereingaben nicht pauschal vertrauenswürdig.

### 3.3 Nicht-Ziele

- kein Redesign und keine allgemeine UI-Neuarchitektur;
- keine Änderung an `script-src` aus #653;
- keine Änderung der Entscheidung gegen `upgrade-insecure-requests`;
- keine Aufweichung der strengeren Hilfe-CSP;
- kein Upstream-Fix als Blocker. Ein optionaler späterer Beitrag zu `msTools.Web.Blazor` ist außerhalb dieses Issues.

---

## 4. Migrationsmuster

| Muster | Beispiele | Verbindliche Migration |
|---|---|---|
| Statische Tabellen-/Layoutwerte | `text-align:right`, feste Breiten, Padding, Borders | bestehende semantische Klassen oder featurenahe Klassen; wenige Shared Utilities nur bei echter Wiederholung |
| Muted-/Status-Text | `color:var(--muted)`, `#666` | semantische Klassen wie `.fm-muted` oder Feature-Klassen |
| Diskrete Zustände | aktiv/inaktiv, positiv/negativ/neutral, Wizard-Schritte, Badges | Modifier-/Zustandsklassen |
| Endliche Paletten | `--chart-1` bis `--chart-N` | `.fm-chart-color-N`; Obergrenze per Unit-Test |
| Skeleton-Delays | `animation-delay:0.1s` usw. | `nth-child` oder endliche Delay-Klassen |
| Kontinuierliche Prozentwerte | Fortschritt, Balkenbreiten, Markerpositionen | validierte `data-fm-*` + zentrale CSSOM-Bridge; wo möglich SVG/native Elemente |
| SVG-Geometrie/-Farben | Mini-Charts, Donuts, Kalender-SVG | Präsentationsattribute (`width`, `height`, `x`, `y`, `d`, `fill`, `stroke`, `stroke-dasharray`, `transform` als SVG-Attribut, soweit zulässig), niemals `style` |
| Pie-/Donut-Gradient | `BuildPieGradient` in `ReportDashboard.razor` | SVG-Segmente; keine dynamische Gradient-CSS-String-Injektion |
| RenderTreeBuilder-Styles | `GenericCardPage.razor` | Klassen und CSS; kein `AddAttribute(...,"style",...)` |
| `AddMarkupContent` mit Styles | `GenericCardPage.razor` um Zeile 373 | Template umbauen; keine nachträgliche Regex-Patcherei |
| Width-Konfiguration | `ListColumn.Width`, `OverlayMaxWidth` | Inventar der realen Aufruferwerte; endliche Tokenklassen und dokumentiertes Fallback-Verhalten |
| Drag-over-JS | `attachments.js` | `.is-drag-over` statt direkter `background`/`borderColor`-Zuweisung |
| Download-/Clipboard-Helfer | `financeManager.js` | **verbindlich entschieden, kein Restsonderfall:** temporärer Download-Anchor erhält das HTML-Attribut `hidden` statt `a.style.display = "none"`; Clipboard-Fallback-Textarea erhält die externe Klasse `.fm-offscreen` (definiert in `app.css` mit `position:absolute; left:-9999px; top:0; width:1px; height:1px; opacity:0`) statt `ta.style.position`/`ta.style.left`. Es verbleibt kein registrierter Ausnahmefall; die Live-DOM-Whitelist aus Abschnitt 2.3 gilt unverändert und ohne Erweiterung. |
| LoadingBar | Paketkomponente | vollständige lokale Reimplementierung gemäß Abschnitt 8 |

### 4.1 CSS-Organisation

Das bestehende Muster wird fortgesetzt:

- featurenahe Dateien `wwwroot/css/app.<Feature>.css`,
- Dark-Theme-Gegenstücke `theme.Dark.<Feature>.css`,
- globale/shared Regeln in `app.css` nur bei echter Wiederverwendung,
- CSS-Isolation für Securities-Tabs bleibt zulässig,
- keine root-absoluten internen Assetpfade; `RazorRootAbsolutePathTests` muss grün bleiben.

Geplante neue/erweiterte Dateien:

| Datei | Zweck |
|---|---|
| `wwwroot/css/app.GenericPages.css` | generische Listen-, Karten-, Overlay- und RenderTree-Ersatzklassen |
| `wwwroot/css/app.Mcp.css` | gemeinsame MCP-Panel-Styles |
| `wwwroot/css/theme.Dark.Mcp.css` | nur bei konkretem Dark-Theme-Bedarf |
| `wwwroot/css/app.Attachments.css` | AttachmentsPanel, Dropzone und Zustände |
| `wwwroot/css/app.LoadingBar.css` | lokale LoadingBar |
| `wwwroot/css/app.ReconnectModal.css` | eigene Framework-Reconnect-UI (Abschnitt 9) |
| `wwwroot/css/app.Setup.css` oder vorhandene Setup-Dateien | gemeinsame Setup-Formulare, falls Duplikatprüfung eine gemeinsame Datei rechtfertigt |
| bestehende `app.ReportDashboard.css`, `app.BudgetReport.css` usw. | jeweilige Feature-Migration |
| `wwwroot/css/app.css` | kleine Shared Utilities und Chart-Palettenklassen |

Neue CSS-Dateien werden relativ zum dynamischen `<base href>` eingebunden; die Lade Reihenfolge bleibt so, dass Dark-Theme-Dateien nach Basisdateien greifen.

### 4.2 Benennung

- Feature-Klassen: kebab-case mit Featurepräfix, z. B. `.mcp-audit-table`.
- Shared Utilities: `fm-`-Präfix.
- Zustände: `is-*` oder Modifier.
- Paletten: `.fm-chart-color-N`.
- Keine anonymen `.style-1`-Klassen und keine mechanische Spiegelung früherer Inline-Strings.

---

## 5. CSSOM-Bridge: Architektur, Timing und Go/No-Go-Gate

### 5.1 Zentrale Architektur

Für kontinuierliche Werte wird genau eine zentrale Bridge eingeführt:

- JavaScript: `FinanceManager.Web/wwwroot/js/fm-css-vars.js` als separate, auditierbare Datei.
- Externe Einbindung in `App.razor`; kein Inline-Script, keine root-absolute URL.
- JavaScript-API: `window.fmCssVars.apply(rootElement)` sowie optional `window.fmCssVars.clear(rootElement)`.
- C#-Wrapper: ein zentraler `FmCssVarsInterop`-/JS-Interop-Dienst, damit Komponenten nicht selbst rohe Interop-Strings erfinden.
- Die Bridge scannt nur das übergebene Root-Element und ausschließlich registrierte `data-fm-*`-Attribute.
- Kein globaler `MutationObserver`; jede Komponente ruft die Bridge nach eigenem Rendering explizit auf.
- Die Bridge entfernt gesteuerte Custom Properties, wenn das Datenattribut fehlt oder invalid ist, damit nach Blazor-Diffing keine stale Werte bestehen.

### 5.2 Initiale Whitelist

| Datenattribut | Custom Property | Validierung | Verwendung |
|---|---|---|---|
| `data-fm-width-percent` | `--fm-width-percent` | decimal 0–100, invariant culture | horizontale Balken |
| `data-fm-left-percent` | `--fm-left-percent` | decimal 0–100 | Markerpositionen |
| `data-fm-height-percent` | `--fm-height-percent` | decimal 0–100 | vertikale Balken |
| `data-fm-height-px` | `--fm-height-px` | decimal 0–1000 | Diagrammhöhen, falls SVG nicht geeignet |
| `data-fm-progress-percent` | `--fm-progress-percent` | decimal 0–100 | Uploads/Background Tasks |
| `data-fm-color` | `--fm-color` | nur `#rrggbb` oder `#rrggbbaa` | einzelne dynamische Datenfarbe |
| `data-fm-bar-color` | `--fm-bar-color` | Hexfarbe oder registriertes Token | Chart-Balken, falls nicht diskret |
| `data-fm-positive-color` | `--fm-positive-color` | Hexfarbe oder registriertes Token | positive Segmente |
| `data-fm-negative-color` | `--fm-negative-color` | Hexfarbe oder registriertes Token | negative Segmente |

Erweiterungen benötigen Unit-Tests und eine knappe Code-Begründung. Ein statischer Test verhindert unregistrierte `data-fm-*`-Attribute.

### 5.3 Sicherheitsregeln

- keine CSS-Deklarationsstrings, Selektoren oder vollständigen Regeln;
- kein `cssText`;
- kein `setAttribute('style', ...)`;
- genau eine Custom Property je Datenattribut;
- numerische Werte werden geparst, `NaN`/`Infinity` verworfen und geclamped oder abgelehnt;
- Farben nur als validierte Hexwerte oder als explizit registrierte Tokens;
- `url()`, `expression()`, `rgb()`, `hsl()` und beliebige CSS-Funktionen werden nicht akzeptiert;
- Wirkung nur dort, wo die Property in externem CSS explizit konsumiert wird.

### 5.4 Prerender-, Blazor-Start- und Circuit-Timing

Seiten rendern mit `@rendermode InteractiveServer` inklusive Prerendering. Daraus ergeben sich verbindliche Regeln:

1. **SVG zuerst.** Wo immer die Darstellung SVG-nativ ist, werden SVG-Präsentationsattribute verwendet. Sie benötigen kein JavaScript und sind bereits im prerendered HTML korrekt. Dadurch verschwinden viele kontinuierliche Diagrammwerte ohne Timingproblem.
2. **Bridge läuft erst interaktiv.** `OnAfterRenderAsync` läuft nicht im reinen Prerender. Datenattribute sind im Prerender sichtbar, aber die Custom Properties werden erst nach Blazor-/JavaScript-Start gesetzt. Bis dahin gelten externe CSS-Defaults.
3. **Bewusster Übergangszustand.** Für nicht SVG-fähige Restfälle ist der kurze Initialzustand mit Defaultwert (typischerweise 0 oder neutral) eine bewusst bereinigte visuelle Abweichung im Sinne der Anforderung. Er muss je Komponente in der Abweichungsliste dokumentiert werden. Die Defaults werden so gewählt, dass kein Layoutsprung durch falsche große Werte entsteht; Animationen oder „Aufblitzen“ sind nicht zulässig.
4. **Kein No-JavaScript-Vollbetrieb.** Die normale Blazor-Server-Surface ist ohne JavaScript/Circuit nicht interaktiv. Prerendered HTML bleibt lesbar, aber dynamische Messwerte ohne SVG/native Darstellung zeigen dort den dokumentierten neutralen Default. Diese Grenze wird dokumentiert; sie gilt nicht als Rücknahme der funktionalen Anforderung, weil die interaktive Surface erst mit Circuit besteht.
5. **Enhanced Navigation und erneute Pipeline-Ausführung.** Bei clientseitiger/enhanced Navigation werden externe Scripts nicht erneut ausgeführt. Die Bridge darf deshalb nicht auf einmaligem Scriptstart beruhen. Jede betroffene Komponente ruft `FmCssVarsInterop.ApplyAsync` nach jedem relevanten Render in `OnAfterRenderAsync` auf; `firstRender` allein ist nicht ausreichend, weil Datenaktualisierungen spätere Renders betreffen.
6. **Idempotenz.** Mehrfacher Aufruf ist erlaubt und muss denselben Endzustand erzeugen. Der JS-Interop-Wrapper behandelt `JSDisconnectedException` und die bekannten Invalid-Operation-Fälle beim Circuit-Abbau kontrolliert.
7. **Server-Circuit-Neustart/Reconnect.** Nach vollständigem Neuladen läuft die Pipeline erneut; nach Reconnect ohne vollständige Neuinitialisierung bleibt die Bridge idempotent. Komponenten müssen bei Datenaktualisierung erneut anwenden, aber keine globalen Listener ansammeln.
8. **E2E-Wartebedingung.** Geometrie-Assertions warten ausdrücklich auf den angewendeten Zustand, z. B. `window.fmCssVars` vorhanden, erwartete Custom Property im Element oder eine definierte Bounding-Box. Es wird nicht unmittelbar nach `DOMContentLoaded` gemessen.

### 5.5 Verbindliches Go/No-Go-Gate vor Massenmigration

Vor Paket 1 und vor jeder produktiven Migration kontinuierlicher Werte wird ein minimaler CSSOM-Verifikationstest in allen drei Engines ausgeführt:

- Testfixture oder test-only Endpoint liefert eine minimale Seite mit `style-src 'self'` ohne `'unsafe-inline'`;
- die Seite enthält ein Element ohne serverseitiges `style`-Attribut und ein externes Script;
- das Script setzt `element.style.setProperty('--fm-probe-percent', '42')`;
- externe CSS nutzt diese Custom Property, z. B. `width: calc(var(--fm-probe-percent, 0) * 1%)`;
- Assertions je Browser:
  1. Response-HTML enthält kein `style`-Attribut und kein `<style>`-Element;
  2. computed width entspricht dem erwarteten Wert;
  3. keine CSP-Verletzung in der Konsole;
  4. ein etwaiges Live-DOM-`[style]` enthält ausschließlich die erlaubte Custom Property.

**Go:** Alle drei Engines (Chromium/Edge, Firefox, WebKit) bestehen. Erst dann wird die Bridge produktiv eingeführt und massenhaft verwendet.

**No-Go oder Teilabweichung:** Keine Massenmigration über CSSOM. Der betroffene Teil wird vor Weiterarbeit neu entschieden und auf SVG-Präsentationsattribute, native HTML-Elemente wie `<progress>`, diskrete Rasterklassen oder extern erzeugte statische Stylesheets für endliche Wertemengen umgestellt. Diese Fallback-Entscheidung ist Voraussetzung für Paket 1; sie wird nicht erst mitten in Paketen 2–7 improvisiert.

---

## 6. Visuelle Referenz-Baselines vor der Migration

### 6.1 Zwingende Sequenz

Bevor irgendein produktives Inline-Style-Markup migriert wird, werden Referenz-Screenshots und Messungen erzeugt. Die Erweiterung von `scripts/screenshots/csp-visual-evidence.js` oder eines Nachfolge-Skripts ist deshalb Teil von **Paket 0**, nicht erst von Paket 9.

Reihenfolge:

1. Branch auf unverändertem Ausgangsstand bauen und Testdaten deterministisch vorbereiten;
2. Baseline-Skript erweitern;
3. Baseline-Screenshots und `measurements.json` für alle definierten Routen und Viewports **in allen drei Engines** erzeugen;
4. Baseline-Manifest mit Commit, Datum, **`engine`**, Viewport, Route, Datenkontext und Dateihashes ablegen;
5. erst danach produktive Migration beginnen.

### 6.1a Verbindliche Engine-Dimension der Baselines

- Das Baseline-Manifest führt `engine` als verbindliche Dimension mit den Werten `chromium` (Edge-Kanal `msedge`), `firefox` und `webkit`. Jede Route/Viewport-Kombination existiert je Engine als eigenes Baseline-Paar (Screenshot + Messungen).
- Die Erfassung erfolgt über die vorhandene `PlaywrightWebAppFixture`-Infrastruktur, die alle drei Engines bereits automatisieren kann; es ist **keine** manuelle Baseline-Erfassung und keine alternative Vergleichsarchitektur nötig. Das Node-Skript `csp-visual-evidence.js` wird so erweitert, dass es die Engine als Parameter/Schleifenvariable durchläuft, oder die Erfassung erfolgt über ein neues xunit-unabhängiges Runner-Skript, das die Playwright-Browser je Engine startet. Die konkrete Implementierung liegt in Paket 0; die Architekturentscheidung (vollautomatisierte Drei-Engine-Baselines, same-engine Vergleich) steht hier verbindlich fest.
- Vergleiche erfolgen ausschließlich **same-engine**: Chromium-Baseline gegen Chromium-Nachmessung usw. Ein Cross-Engine-Vergleich ist unzulässig, weil browserbedingte Renderingunterschiede (Fonts, Antialiasing, Subpixel) keine Regressionen sind.
- Enginebedingte, bereits in der Baseline existierende Renderingunterschiede werden nicht als Abweichung dokumentiert; sie sind durch die same-engine-Architektur strukturell ausgeschlossen.

### 6.1b Deterministik der LoadingBar-Baseline

Die sichtbare LoadingBar-Baseline ist wegen der kryptografischen Zufallsfarbe ohne Gegenmaßnahme nicht reproduzierbar. Verbindlich gewählt ist der **kontrollierte `crypto.getRandomValues`-Stub**:

- Das Baseline-/Nachmessskript injiziert vor dem Start der Bar per Playwright-`addInitScript` einen Stub, der `crypto.getRandomValues` für den `Uint32Array(1)`-Aufruf deterministisch den Wert `0` liefert. `randomColor` wählt damit bei jedem Start `colors[0 % 7]` = die erste Palettenfarbe `#4dabf7` — identisch in Vorher- und Nachherlauf.
- Der Stub wirkt nur im Screenshot-/Messkontext, nicht in anderen E2E-Tests; Verhaltenstests der Zufallsauswahl (Palette-Mitgliedschaft, Fallback) bleiben separat ungestubbt erhalten.
- Zusätzlich werden geometrische Assertions (`top`, `height`, `left`, `width`, `opacity`, z-index) gemessen, die farbunabhängig sind.
- Maskierung oder Farbtoleranz wird **nicht** als Mechanismus verwendet; sie bleibt allenfalls eine dokumentierte Zusatzoption, falls ein Engine-spezifischer Antialiasing-Effekt am Gradient den Pixelvergleich trotz Farbfixierung streut. Diese Entscheidung ist damit getroffen und nicht der Implementierung überlassen.

### 6.2 Mindestumfang der Baseline

Jede der folgenden Routen wird in allen drei Engines erfasst; Desktop und Mobile, soweit die Route responsive relevant ist:

- `/login` vor Authentifizierung;
- `/` nach Login/Home mit KPI-Bereich;
- `/list/accounts` als generische Liste mit Width-Tokens;
- eine generische Detailseite, mindestens `/card/accounts/new` und zusätzlich eine vorhandene Account-Detailseite aus dem Testdatenfluss;
- `/reports/dashboard?edit=true` mit Diagrammen, Pie-/Donut/Legende und mindestens einem Overlay-Zustand;
- `/reports/budget` mit Tabelle und responsivem Zustand;
- ein repräsentativer MCP-Zustand, mindestens `/card/mcp-accesses/{id}` mit seeded Pending-Access und Security-/Rights-/Approval-Bereichen; falls einzelne Panels nur über Tabs/Abschnitte erreichbar sind, werden diese Interaktionen im Baseline-Skript ausgeführt;
- Attachments-/Upload-Bereich an einer geeigneten Detailseite inklusive sichtbarer Dropzone;
- `/card/setup` mit QuickEdit-/Setup-relevantem Abschnitt und geöffnetem Backup-/Import-Abschnitt;
- LoadingBar im sichtbaren Zustand, Desktop und Mobile; dazu wird die Bar kontrolliert per `financeManager.loadingBar.start()` gestartet und Screenshot/Messung vor dem Stoppen erzeugt.

### 6.3 Messungen

Neben Screenshots wird `measurements.json` um Bounding-Boxen und computed styles für repräsentative Elemente erweitert:

- KPI-/Chart-Container und einzelne Balken;
- Pie-/Donut-SVG oder bisheriger Gradient-Container;
- Symbolboxen;
- Tabellenkopf/-zellen mit Zahlenausrichtung;
- generische Listenbreiten;
- Overlaybreite;
- Dropzone normal und drag-over;
- LoadingBar: `top`, `height`, `left`, `width`, `opacity`, `z-index` und Mobile-Top.

### 6.4 Ablage und Vergleich

Große Binärdateien werden nicht dauerhaft ins Repository eingecheckt, wenn CI-/lokale Artefaktverzeichnisse ausreichen. Verbindlich ist aber ein versionierbares oder im PR verlinktes Manifest mit Hashliste und Vergleichsergebnis. Nach jedem größeren Migrationspaket werden dieselben Routen erneut gemessen. Abweichungen werden in drei Klassen dokumentiert:

1. keine erkennbare Abweichung;
2. bewusst bereinigte Abweichung mit Einzelbegründung;
3. unbeabsichtigte Regression — blockiert den Paketabschluss.

---

## 7. Guard-, Ratchet- und False-Positive-Strategie

### 7.1 Keine heuristische `.cs`-Ausnahme

Der Guard wird **nicht** so geändert, dass `.cs`-Dateien nur noch bei vermuteter HTML-Erzeugung geprüft werden. Eine solche Heuristik ist unsicher und würde echte produktive Fälle wie `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs` unsichtbar machen.

Stattdessen gilt:

1. `.razor` und `.cs` bleiben grundsätzlich im Scan.
2. Browserrelevante Kontexte werden weiterhin konservativ erkannt: `style\s*=`, RenderTree-`AddAttribute(...,"style",...)`, `<style>`, `setAttribute('style')`, `cssText`, dynamische `<style>`-Erzeugung und `insertRule`.
3. Für die exakt vier bereits inventarisierten OpenXML-Zeilen in `FinanceManager.Web/Services/BudgetReportExportService.cs` wird eine dokumentierte Ausnahmeliste geführt. Als Ausgangsposition gelten die Inventurzeilen 184, 517, 688 und 774. Die Zeilennummern sind nur Diagnoseinformation; maßgeblich ist je Eintrag der SHA-256-Hash der vollständigen physischen UTF-8-Zeile nach lediglich entferntem Zeilenende (`\r\n`/`\n`), einschließlich Einrückung. Es gibt keine dateiweite Ausnahme.
4. Jede Änderung einer ausgenommenen Zeile, jede Verschiebung ohne exakt gleichen Zeileninhalt oder jeder zusätzliche Treffer in derselben Datei schlägt fehl und erzwingt Review.
5. Der Kommentar in `MainLayout.razor` wird nicht als Ausnahme gepflegt, sondern so umformuliert, dass kein Artefakt mehr erkannt wird.
6. Nach Abschluss aller Migrationen ist die Ratchet-Baseline leer; die OpenXML-Ausnahmeliste ist kein Baseline-Rest, sondern eine separat getestete Negativliste für nachweislich nicht browserrelevante OpenXML-Zeilen.

### 7.2 Positive-Control für `.cs`-Markup

Damit die OpenXML-Präzisierung nicht versehentlich echte `.cs`-HTML-/SVG-Templates ausblendet, wird eine zweistufige Kontrolle eingeführt:

1. **Übergangs-Positive-Control:** Vor Migration von Paket 2 assertiert ein Guard-Test, dass der reale produktive SVG-Template-Treffer in `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs` weiterhin erkannt wird. Dieser Test dokumentiert, dass `.cs`-Dateien nicht pauschal ausgenommen sind. Er wird entfernt oder auf die permanente Kontrolle umgestellt, sobald das SVG migriert ist.
2. **Permanente Positive-Control:** Ein Testfixture/-String reproduziert den relevanten SVG-Kontext aus `SavingsPlansListViewModel.cs` (`<svg ... style='vertical-align:middle;' ...>`) und muss vom Matcher als Verstoß erkannt werden. Der Testname nennt ausdrücklich `SavingsPlansListViewModel` als Positive-Control, damit der Zweck auch nach der Produktivmigration erkennbar bleibt.
3. **Negative-Control:** Die vier exakten OpenXML-Zeilen werden als einzige erlaubte Nicht-Browser-Kontexte gespeist und müssen nicht als Verstoß zählen; eine leicht veränderte OpenXML-Zeile oder eine andere `style=`-Zeile im selben Kontext muss dagegen fehlschlagen.

### 7.3 Verbindlicher Guard-Scope für produktives JavaScript

Der neue Guard scannt **vollständig und ohne Dateiausnahme** alle produktiven JavaScript-Dateien unter `FinanceManager.Web/wwwroot/js/**/*.js` — aktuell `financeManager.js`, `attachments.js`, `profile.js` sowie die neuen Dateien `fm-css-vars.js` und `fm-reconnect-modal.js`. Testskripte unter `scripts/` sind nicht Teil dieses produktiven Scans.

#### 7.3.1 Geprüfte Muster und Controls

Für jedes der folgenden Muster definiert der Guard eine Positive-Control (Fixture-String mit dem Muster muss erkannt werden) und eine Negative-Control (erlaubter Code bzw. die benannten Ausnahmen dürfen nicht anschlagen):

| Muster | Regex-/Matcher-Anker (sinngemäß) | Positive-Control | Negative-Control |
|---|---|---|---|
| `element.style.display` / sonstige direkte Standard-Style-Zuweisung | `\.style\s*\.\s*[A-Za-z-]+\s*=(?!=)` sowie `\.style\s*\[\s*['"][A-Za-z-]+['"]\s*\]\s*=` | `el.style.display = "none";` | `el.style.getPropertyValue("display")` (nur lesend) |
| `style.setProperty` | `\.style\s*\.\s*setProperty\s*\(` | `el.style.setProperty("--fm-x", "1");` | exakt die zwei registrierten Ausnahmezeilen (siehe 7.3.2) |
| `cssText` | `cssText\s*=` oder `.cssText` | `el.style.cssText = "..."` | Wortvorkommen in Kommentaren, die gemäß Guard nicht zählen, werden wie bei den `.cs`-Controls über die Fixture-Ebene sauber getrennt |
| `setAttribute('style')` | `setAttribute\s*\(\s*['"]style['"]` | `el.setAttribute("style", "...")` | `setAttribute("data-fm-x", ...)` |
| `document.createElement('style')` | `createElement\s*\(\s*['"]style['"]` | `document.createElement("style")` | `document.createElement("div")` |
| `insertRule` / `addRule` | `\.(insertRule|addRule)\s*\(` | `sheet.insertRule("...")` | — |

Zusätzlich verboten und gematcht: `document.write`-Strings mit `style`, `innerHTML`-Zuweisungen, deren String-Literal `style=` enthält (soweit statisch erkennbar), sowie `deleteRule`-basierte dynamische Stylesheet-Manipulation ist nicht Gegenstand, solange kein produktives `insertRule` existiert — die Negative-Control stellt sicher, dass der Matcher nicht auf harmlose API-Namen wie `insertRow` anschlägt.

#### 7.3.2 Exakt benannte erlaubte Ausnahmen

Nur die folgenden zwei Ausnahmen sind zulässig; sie werden wie die OpenXML-Zeilen über den SHA-256-Hash der vollständigen physischen Zeile registriert:

1. **LoadingBar-Farbsetter** in `financeManager.js`: die eine Zeile `el.style.setProperty("--fm-loading-bar-color", randomColor(el));` (finaler Property-Name gemäß Abschnitt 8.4; wird die Property umbenannt, wird der Hash im selben Commit aktualisiert).
2. **Zentrale CSSOM-Bridge** in `fm-css-vars.js`: die interne `setProperty`-/`removeProperty`-Zeile(n) der Bridge für whitelisted `--fm-*`-Custom-Properties. Die Bridge ist die einzige Stelle, die `setProperty` generisch aufrufen darf; ihre Whitelist ist zusätzlich durch die Bridge-eigenen Unit-Tests abgesichert.

Jede andere `element.style.*`-Schreibnutzung — einschließlich neuer Zeilen in denselben beiden Dateien außerhalb der gehashten Zeilen — schlägt fehl. Lesezugriffe (`getPropertyValue`, `getComputedStyle`) sind nicht eingeschränkt.

#### 7.3.3 Keine Heuristik-Ausweichung

Die Formulierung „soweit statisch zuverlässig möglich" aus dem Vorplan entfällt: Der Scan ist verbindlich, die Matcher werden mit den obigen Controls belegt, und unauflösbare dynamische Fälle (z. B. indirekte Property-Namen über Variablen) werden durch die ergänzenden Live-DOM-E2E-Assertions aus Abschnitt 2.3 abgedeckt.

### 7.4 Ratchet-Regeln

- Keine Erhöhung der Baseline.
- Keine neue Datei mit Inline-Style-Artefakt.
- Reduktion erfolgt dateiweise und erst nach tatsächlicher Migration.
- Eine Datei gilt erst als abgeschlossen, wenn ihr Zähler null ist.
- Keine Umgehung durch Umbenennen, String-Verlagerung, MarkupString-Tricks oder clientseitige Injektion.
- Finale Guards verbieten neue serverseitige Artefakte ohne Baseline-Datei.

---

## 8. LoadingBar: vollständiger Vertrag und Migration

### 8.1 Ist-Vertrag des Pakets

Das Paket `msTools.Web.Blazor` 1.0.0 besteht aus mehr als nur einer Komponente. Der vollständige relevante Vertrag ist:

#### Komponente `LoadingBar`

Parameter:

- `ElementId`,
- `CssClass`,
- `Colors`,
- `Height`,
- `Top`,
- `MobileTop`,
- `MobileBreakpoint`,
- `ZIndex`.

Das Paket rendert aktuell:

- `id` aus `ElementId`/Options,
- Klassen `mst-loading-bar` plus optionale Hostklasse,
- `data-mst-loading-bar`,
- `data-loading-colors` als kommagetrennte Palette,
- `aria-hidden="true"`,
- ein Inline-`style`-Attribut mit den vier Custom Properties `--mst-loading-bar-height`, `--mst-loading-bar-top`, `--mst-loading-bar-mobile-top`, `--mst-loading-bar-z-index`,
- ein noncenloses `<style>`-Element für die Mobile-Media-Query.

#### Options und DI

`LoadingBarOptions` besitzt Defaults:

- `ElementId = "fm-loading-bar"`,
- `Colors = ["currentColor"]`,
- `Height = "3px"`,
- `Top = "0"`,
- `MobileTop = "0"`,
- `MobileBreakpoint = "900px"`,
- `ZIndex = 1200`,
- optional `CssClass`.

`AddLoadingBar(Action<LoadingBarOptions>?)` registriert Options und `LoadingBarService` scoped.

In `FinanceManager.Web/Extensions/CoreServicesExtensions.cs` werden aktuell gesetzt:

- Farben: `#4dabf7`, `#51cf66`, `#ffd43b`, `#ff6b6b`, `#b197fc`, `#20c997`, `#ff922b`;
- `Height = "3px"`;
- `Top = "0"`;
- `MobileTop = "54px"`;
- `MobileBreakpoint = "900px"`;
- `ZIndex = 1200`.

#### Service-API

`LoadingBarService` kapselt JS-Interop und besitzt exakt diese öffentlichen Methoden:

- `Task StartAsync()` → `financeManager.loadingBar.start`;
- `Task StopAsync()` → `financeManager.loadingBar.stop`;
- `Task RunAsync(Func<Task> action)`;
- `Task<T> RunAsync<T>(Func<Task<T>> action)`;
- `RunAsync` startet die Bar, führt die Aktion aus und stoppt sie im `finally`;
- `JSDisconnectedException` und die bekannten `InvalidOperationException`-Interop-Fälle werden nur um den JS-Aufruf kontrolliert ignoriert; Ausnahmen der eigentlichen Aktion werden nicht verschluckt.

#### JavaScript-Verhalten

`financeManager.js` implementiert aktuell:

- Elementauflösung über `[data-mst-loading-bar]` oder `#fm-loading-bar`;
- `start`: Zufallsfarbe setzen, Sequenz erhöhen, `is-visible` hinzufügen, Animation neu starten;
- `restart`: wie `start`;
- `stop`: `is-visible` und `is-running` entfernen;
- indeterminierte Keyframe-Animation: ein 42 % breiter, mindestens 6 rem breiter Sweep bewegt sich in 0,9 s mit `cubic-bezier(.4,0,.2,1)` unendlich von `translateX(240%)` nach `translateX(-140%)`; es wird **kein** Prozent-Fortschritt geschrieben;
- `restartAnimation` entfernt `is-running`, erzwingt per `void el.offsetWidth` einen Reflow und fügt `is-running` wieder hinzu;
- Zufallsfarbe je Ladevorgang aus `data-loading-colors`; bevorzugt `crypto.getRandomValues`, Fallback `Math.random`;
- `dataset.sequence` wird bei jedem Start numerisch inkrementiert;
- Klicktracking in Capture-Phase: interne, unmodifizierte Links ohne `download`, ohne fremdes `target`, ohne reine Hash-/Same-Page-Navigation starten die Bar;
- Submit-Tracking startet die Bar; Validation-Fallbacks nach 150/500/1200 ms stoppen sie bei sichtbarer Validation;
- `pageshow` stoppt die Bar;
- Listener sind über `fm.__loadingBarListenersAttached` idempotent gegen erneute Scriptausführung geschützt.

### 8.2 Alle bekannten Aufrufstellen

Service-Aufrufe:

- `Components/Layout/MainLayout.razor`: injectiert `LoadingBarService`; startet bei intercepteter/echter Navigation und stoppt nach Locationswechsel;
- `Components/Shared/Ribbon.razor`: `RunAsync(item.Callback)` für Ribbon-Aktionen;
- `Components/Pages/ListPage.razor`: `RunAsync` um Listenladen/Neuladen;
- `Components/Pages/BudgetReport.razor`: `RunAsync` für Initialisierung, Einstellungen und Detail-/Drilldown-Aktionen.

Direkte JS-Aufrufe `financeManager.loadingBar.stop`:

- `Components/Pages/Login.razor`;
- `Components/Pages/Register.razor`;
- `Components/Shared/SetPasswordOverlay.razor`;
- `Components/Pages/Setup/SetupStatementTab.razor`.

Rendering/Registrierung:

- `<LoadingBar />` in `Components/App.razor` nur für die Nicht-Hilfe-Surface;
- `AddLoadingBar` in `CoreServicesExtensions.cs`;
- `@using msTools.Web.Blazor` in `Components/_Imports.razor` sowie mehrere überflüssige Using-Zeilen in `Extensions/*.cs` und Tests;
- Paketreferenzen in `FinanceManager.Web/FinanceManager.Web.csproj` und `FinanceManager.Tests/FinanceManager.Tests.csproj`.

Betroffene Tests:

- `FinanceManager.Tests/Components/LoadingBarComponentTests.cs`;
- `FinanceManager.Tests.E2E/Tests/Navigation/LoadingBarPlaywrightTests.cs`;
- `SetupSectionsTests`, `SetupSectionsDirtyDetectionTests`, `RibbonTests`, `MainLayoutTests`, `ListPageTests`, `CardPageTests`, `CardPageBackNavigationTests` wegen Service-Registrierung/JS-Interop;
- `CspHardeningPlaywrightTests` für CSP-Verletzungen.

### 8.3 Verbindliche Zielimplementierung

Die lokale Implementierung ersetzt Paketkomponente, Service, Options und JavaScript-Verhalten vollständig:

1. Neue Komponente in projekteigenem Namespace, z. B. `FinanceManager.Web/Components/Shared/LoadingBar.razor`.
2. Neuer Service `FinanceManager.Web/Services/LoadingBarService.cs` mit exakt denselben öffentlichen Methoden wie oben.
3. Neue Optionsklasse im Projekt; die bestehende App-Konfiguration bleibt zentral in `CoreServicesExtensions.cs` sichtbar.
4. `AddLoadingBar` wird als projekteigene Extension implementiert oder die Registrierung wird explizit in `CoreServicesExtensions.cs` durchgeführt. Doppelte/unklare Extension-Namen sind zu vermeiden.
5. Das externe Paket `msTools.Web.Blazor` wird aus Web- und Testprojekt entfernt; der Namespace-Import aus `_Imports.razor` und überflüssige Usings in den `Extensions/*.cs` werden bereinigt. Die lokale NuGet-Quelle `local-msTools` kann danach entfernt werden, wenn kein weiteres Paket sie benötigt; die separate `msTools.Updater`-Quelle bleibt unberührt.

### 8.4 DOM, CSS und Animation der neuen LoadingBar

Die neue Komponente rendert serverseitig ungefähr:

```html
<div id="fm-loading-bar"
     class="fm-loading-bar [host-class]"
     data-fm-loading-bar
     data-loading-colors="#4dabf7,#51cf66,#ffd43b,#ff6b6b,#b197fc,#20c997,#ff922b"
     aria-hidden="true"></div>
```

Verbindlich:

- kein serverseitiges `style`-Attribut;
- kein `<style>`-Element;
- geometrische und farbliche Konstanten stehen vollständig in `wwwroot/css/app.LoadingBar.css` — der Paket-CSS-Vertrag wird wörtlich übernommen:
  - Höhe 3 px,
  - Desktop-Top 0,
  - Mobile-Top 54 px bei `max-width: 900px`,
  - z-index 1200,
  - volle Breite, `position: fixed`, `left: 0`, `pointer-events: none`,
  - `overflow: hidden` auf dem Root,
  - initiales `opacity: 0` (Sichtbarkeit ausschließlich über `.is-visible`),
  - `transform: translateZ(0)` auf dem Root (GPU-Compositing wie im Paket),
  - Farb-Default: die Sweep-/Hintergrundfarbe konsumiert `var(--fm-loading-bar-color, currentColor)` — der Paket-Default `currentColor` bleibt als CSS-Fallback erhalten und wird **nicht** umbenannt, lediglich die Property heißt neu; da die produktive Palette sieben konkrete Farben enthält und `randomColor` nur Palettenmitglieder liefert, ist der Fallback produktiv nie sichtbar, sichert aber den Konfigurationspfad `Colors = ["currentColor"]` ab,
  - das Sweep-Pseudo-Element (`::before` bzw. `::after` exakt wie im decompilierten Paket) ist mit `position: absolute; top: 0; bottom: 0` positioniert und trägt die 42 %/mindestens 6 rem-Breite, Gradient und Glow; die Keyframe-Translation (`translateX(240%)` → `translateX(-140%)` in 0,9 s `cubic-bezier(.4,0,.2,1)`, infinite) läuft auf dem Pseudo-Element;
- die indeterminierte Sweep-Animation wird als externe Keyframe-Animation übernommen, inklusive 42 %/mindestens 6 rem Sweep-Breite, Gradient, Glow und Timing aus dem bisherigen Paket;
- `.is-visible` steuert Opacity/Sichtbarkeit;
- `.is-running` startet die Keyframe-Animation;
- `restartAnimation` bleibt mit Reflow-Trick erhalten;
- kein `--fm-progress-percent`, weil die Bar indeterminiert ist;
- die Zufallsfarbe je Start bleibt erhalten und wird weiterhin per CSSOM als einzelne Custom Property gesetzt; der finale Name kann aus Konsistenzgründen `--fm-loading-bar-color` sein. Wird er umbenannt, werden JS, CSS und Tests gemeinsam angepasst. Die Live-DOM-Ausnahme ist auf genau diese Property begrenzt;
- `data-loading-colors`, `dataset.sequence` und die kryptografische Zufallsauswahl bleiben erhalten;
- das Klick-/Submit-/Validation-/`pageshow`-Tracking bleibt unverändert erhalten.

### 8.5 Umgang mit konfigurierbarer Geometrie

Die heutige produktive Konfiguration ist konstant. Da CSS Custom Properties nicht in Media-Query-Bedingungen verwendet werden können, ist generisch freie `MobileBreakpoint`-Konfiguration mit einer rein statischen CSS-Datei nicht möglich. Für dieses Issue wird deshalb verbindlich genau das produktiv verwendete Geometrieprofil unterstützt:

- `Height = "3px"`,
- `Top = "0"`,
- `MobileTop = "54px"`,
- `MobileBreakpoint = "900px"`,
- `ZIndex = 1200`.

Die lokale Optionsklasse behält diese Werte sichtbar und validiert sie beim Anwendungsstart gegen genau dieses Profil. Abweichende freie Geometriewerte führen zu einem frühen, eindeutigen Konfigurationsfehler statt zu stillem Inline-Style-Fallback oder unbeabsichtigtem Layoutverlust. Die Palette (`Colors`), Element-ID und Zusatzklasse bleiben ohne Inline-Styles konfigurierbar. Diese Einschränkung ist eine bewusste Bereinigung der internen Implementierung und wird in der Entwicklerdoku dokumentiert; das für die FinanceManager-Oberfläche sichtbare Verhalten bleibt unverändert, weil exakt die produktiv genutzten Werte abgebildet werden.

**Verbindliche Entscheidung zur Parameter-/Options-Kompatibilität:** Die lokale Komponente unterstützt **keine** per-Instanz-Komponentenparameter mehr (`Height`, `Top`, `MobileTop`, `MobileBreakpoint`, `ZIndex`, `Colors` als Razor-Parameter entfallen). Konfiguration erfolgt ausschließlich zentral über `LoadingBarOptions`/DI in `CoreServicesExtensions.cs`. Begründung: Die App rendert genau eine Instanz (`<LoadingBar />` in `App.razor` ohne Parameter); die Parameter-Override-Semantik des Pakets würde pro Instanz unterschiedliche Geometrie erfordern, die mit statischer externer CSS nicht abbildbar ist. „Vollständig ersetzt" bezieht sich damit auf das produktiv genutzte Verhalten inklusive zentraler Konfigurierbarkeit von Palette, ID und Zusatzklasse — nicht auf die ungenutzte per-Instanz-Override-Fähigkeit. Diese Kompatibilitätsgrenze wird in `Docs/maintenance/mstools-web-blazor-integration.md` ausdrücklich dokumentiert.

### 8.6 Tests der LoadingBar

Die Tests werden nicht nur angepasst, sondern inhaltlich erweitert:

- bUnit: Komponente enthält ID, Klassen, `data-fm-loading-bar`, `data-loading-colors`, `aria-hidden`; kein `style`-Attribut und kein `<style>`-Element im serverseitigen Markup;
- Service-Tests: `StartAsync`, `StopAsync`, `RunAsync` und generisches `RunAsync<T>` rufen die erwarteten JS-Endpunkte; `RunAsync` stoppt auch bei Ausnahme; Ergebnis wird zurückgegeben; Interop-Ausnahmen werden nur dort behandelt, wo sie entstehen;
- JS-/Browser-Tests:
  - `is-visible` und `is-running` werden gesetzt/entfernt;
  - Reflow-Neustart erfolgt bei wiederholtem Start;
  - `dataset.sequence` inkrementiert je Start;
  - gesetzte Farbe stammt aus `data-loading-colors`;
  - Mock/Stub von `crypto.getRandomValues` belegt die deterministische Indexwahl; Fallbackpfad wird gesondert geprüft, soweit testbar;
  - interner Linkklick startet die Bar, externer/download/modifizierter/Hash-Klick nicht;
  - Submit startet und Validation-Fallback stoppt;
  - Desktop-Top/Höhe und Mobile-Top 54 px werden per Bounding Box/computed style geprüft;
  - keine CSP-Verletzung und kein unerlaubtes Live-DOM-`style` gemäß Abschnitt 2.3;
- die bestehenden Szenarien in `LoadingBarPlaywrightTests` bleiben fachlich erhalten: Single-DOM-Node/Restart, Desktop-Position, Mobile-Position, Validation-Submit, interner Link, SetupStatement-Save, BudgetReport-Initialisierung und ApplySettings.

---

## 9. CSP-kompatible Framework-Reconnect-UI

### 9.1 Problemstellung: .NET-10-`DefaultReconnectDisplay` ist CSP-inkompatibel

Die App targetet `net10.0` und lädt `_framework/blazor.web.js`. Im Produktivmarkup existiert aktuell **kein** eigenes Element mit `id="components-reconnect-modal"`. In diesem Fall verwendet Blazor Server unter .NET 10 die frameworkinterne `DefaultReconnectDisplay`-Implementierung (`src/Components/Web.JS/src/Platform/Circuits/DefaultReconnectDisplay.ts` im `release/10.0`-Branch). Diese erzeugt beim ersten Circuit-Verbindungsverlust:

- ein Shadow-DOM mit `document.createElement('style')` und `style.innerHTML = DefaultReconnectDisplay.Css`,
- zusätzlich direkte `element.style.display`-Schreibzugriffe.

Beides ist unter `style-src 'self'` ohne `'unsafe-inline'` blockiert beziehungsweise planwidrig: Das `<style>`-Element wird von der finalen CSP blockiert (unerwartete CSP-Verletzung in der Konsole), und die Reconnect-Anzeige wäre ungestylt oder defekt. Der Circuit-Disconnect-Pfad ist ein produktiver Pfad der normalen interaktiven Surface; die Anforderung „ohne UI- oder Funktionsregressionen“ verbietet diesen Zustand. Microsoft hat aus genau diesem Grund in .NET 10 die CSP-kompatible Template-Lösung eingeführt (dotnet/aspnetcore PR #60376): Existiert beim Start von `blazor.web.js` bereits ein Element mit `id="components-reconnect-modal"` im DOM, verwendet das Framework stattdessen `UserSpecifiedDisplay`, das **keine** Styles erzeugt, sondern ausschließlich vordefinierte Zustandsklassen am vorhandenen Element umschaltet.

### 9.2 Verbindliche Zielarchitektur (UserSpecifiedDisplay-Pfad)

1. **Serverseitig gerendertes Element.** `App.razor` rendert für die normale interaktive Surface serverseitig ein eigenes Reconnect-Modal mit `id="components-reconnect-modal"`, sodass es beim Framework-Start bereits im DOM liegt und der `UserSpecifiedDisplay`-Pfad aktiviert wird. Das Markup enthält weder `style`-Attribute noch `<style>`-Elemente noch Inline-Eventhandler (letztere wären unter dem aus #653 gehärteten `script-src` ohnehin verboten).
2. **Alle Zustandsklassen abgedeckt.** Die externe Datei `wwwroot/css/app.ReconnectModal.css` implementiert die Gestaltung für den Basiszustand und sämtliche frameworkseitig umgeschalteten Zustandsklassen:
   - `components-reconnect-show` — Verbindungsverlust, Reconnect läuft/steht bevor,
   - `components-reconnect-hide` — ausgeblendeter Grundzustand,
   - `components-reconnect-retrying` — erneuter Verbindungsversuch aktiv,
   - `components-reconnect-failed` — Reconnect endgültig fehlgeschlagen, Reload erforderlich,
   - `components-reconnect-paused` — Circuit pausiert, wartet auf Resume,
   - `components-reconnect-resume-failed` — Resume fehlgeschlagen,
   - `components-reconnect-rejected` — neuer Circuit wurde vom Server abgelehnt.

   Das Element trägt serverseitig initial `components-reconnect-hide`, sodass es im Prerender unsichtbar ist; alle Zustandswechsel werden ausschließlich über Klassen gesteuert.
3. **Vollständig externe CSS.** Layout, Overlay-Dimmung, Typografie und Buttons stehen vollständig in `app.ReconnectModal.css` inklusive Dark-Theme-Gegenstück nach Projektstandard (`theme.Dark.` Mechanik). Keine CSSOM- oder Bridge-Nutzung nötig — die UI ist vollständig statisch/diskret.
4. **Retry/Resume/Reload-Verhalten.** Das Modal enthält die der Framework-UX entsprechenden Aktionen als echte `<button>`-Elemente:
   - **Retry** im `show`/`failed`-Kontext: ruft `Blazor.reconnect()` auf,
   - **Resume** im `paused`-Kontext: ruft `Blazor.resumeCircuit()` auf,
   - **Reload** im `failed`-/`resume-failed`-/`rejected`-Kontext: lädt die Seite neu.

   Die Verdrahtung erfolgt in der neuen externen Datei `wwwroot/js/fm-reconnect-modal.js` über `addEventListener` — keine Inline-Handler, kein Inline-Script, Einbindung relativ zum dynamischen `<base href>`, idempotent gegen erneute Scriptausführung bei Enhanced Navigation (analog dem `fm.__loadingBarListenersAttached`-Muster).
5. **`components-reconnect-state-changed`-Ereignis.** Das Framework dispatcht dieses Ereignis bei jedem Zustandswechsel. `fm-reconnect-modal.js` nutzt es, um die sichtbaren Texte/Buttons zustandsabhängig umzuschalten (Klassen an inneren Containern) und den Fokus auf die primäre Aktion zu setzen. Texte sind mehrsprachig: Da JavaScript keine resx-Auflösung hat, rendert das serverseitige Markup die lokalisierten de/en-Texte als per Klasse umschaltbare Textblöcke (de/en-Ressourcen gemäß Projektregel); die konkrete Einbindung nutzt die bestehende Lokalisierungsmechanik der Komponenten.
6. **UX-Vertrag.** Die UX entspricht dem bisherigen Framework-Dialog: nicht blockierender Hinweis bei laufendem Retry, blockierende Aufforderung zum Reload bei endgültigem Fehlschlagen, Resume-Hinweis bei pausiertem Circuit. Die sichtbare Abweichung vom Framework-Dialog (Eigen-Design im FinanceManager-Stil statt Shadow-DOM-Default) wird als bewusst bereinigte Abweichung einzeln in der Abweichungsliste dokumentiert — sie ist eine Verbesserung, keine Regression.
7. **Hilfe-Surface.** Das Modal wird nur für die normale interaktive Surface gerendert (dieselbe Bedingung wie `<LoadingBar />`); die Hilfe-Surface bleibt unverändert.

### 9.3 Disconnect-/Reconnect-Nachweis unter finaler CSP

Verbindliche Drei-Engine-Strategie:

1. **Automatisierter Nachweis, verbindlich mindestens in Chromium/Edge:** Ein neuer Playwright-Test erzwingt den Circuit-Verbindungsverlust, indem er die Seite per `browserContext.setOffline(true)` offline schaltet (unterbricht die SignalR-WebSocket-Verbindung) beziehungsweise — falls `setOffline` einen bestehenden WebSocket in einer Engine nicht zuverlässig terminiert — über CDP-Netzwerkemulation oder kontrolliertes Stoppen der Serververbindung im Testfixture. Anschließend Assertions:
   - das Element `#components-reconnect-modal` erhält die Klasse `components-reconnect-show` beziehungsweise `components-reconnect-retrying`,
   - **kein** dynamisch erzeugtes `<style>`-Element existiert im Dokument oder in Shadow-Roots,
   - **kein** `style`-Attribut entsteht am Modal oder dessen Kindern,
   - die Browser-Konsole enthält **keine** `style-src`-Verletzung,
   - nach `setOffline(false)` und erfolgreichem Reconnect/Resume wechselt der Zustand zurück nach `components-reconnect-hide`, und die Surface bleibt interaktiv bedienbar.

   Zusätzlich wird der `failed`-Pfad nachgewiesen, indem die Verbindung nicht rechtzeitig wiederhergestellt wird: Reload-Aufforderung sichtbar, erneut keine CSP-Verletzung.
2. **Drei-Engine-Strategie:** Da `setOffline` eine engineunabhängige Playwright-API ist, wird derselbe Test von Anfang an als Theory über alle drei Engines implementiert. Erweist sich die WebSocket-Terminierung in Firefox oder WebKit als instabil/flaky, gilt als verbindlich dokumentierter Ersatz: automatisierter Nachweis in Chromium/Edge plus **manueller dokumentierter Nachweis** in Firefox und WebKit nach einer im PR hinterlegten Schritt-für-Schritt-Checkliste (DevTools-Offline-Schalter, Screenshots des Modals in mindestens `show`- und `failed`-Zustand, Konsolenprotokoll ohne CSP-Verletzung). Die Entscheidung samt Begründung wird in Paket 10 dokumentiert; sie ist kein Freibrief, den engineübergreifenden Nachweis entfallen zu lassen.
3. **Zeitpunkt:** Der Nachweis wird zunächst mit noch gelockerter CSP als Funktionstest entwickelt und abschließend **unter finaler CSP** als Verhinderungsnachweis geführt. Vor dem finalen Paket muss der automatisierte Chromium-Nachweis grün sein, sonst blockiert die Policy-Änderung.

### 9.4 Einordnung der bisherigen Inventuraussage

Die Aussage in `inventory/build-test-abhaengigkeiten.md`, frameworkinterne Inline-Styles seien nicht beobachtet worden, gilt nur für das Initialdokument ohne Disconnect und wird ausdrücklich auf den Disconnect-Pfad erweitert: Nach dieser Migration entsteht in keinem Zustand — inklusive Circuit-Verlust, Retry, Pause, Resume-Fehler und Rejected — ein frameworkerzeugtes `<style>`-Element oder Inline-Style, weil der `UserSpecifiedDisplay`-Pfad erzwungen wird. Ein Test assertiert zusätzlich, dass das serverseitig gerenderte Modal-Element im Response-HTML der Hauptseiten vorhanden ist; fehlt es, fiele das Framework auf `DefaultReconnectDisplay` zurück, und der Test schlägt fehl.

---

## 10. Arbeitspakete in verbindlicher Reihenfolge

Jedes Paket ist reviewbar und senkt die Baseline nur für tatsächlich abgeschlossene Dateien. Produktive Inline-Style-Migration beginnt erst nach Abschluss der Baseline- und Go/No-Go-Arbeiten aus Paket 0.

### Paket 0 – Messlatte, visuelle Baseline, CSSOM-Gate und Migrationsinventar

**Ziel:** Alle Voraussetzungen schaffen, ohne produktive Inline-Styles zu migrieren.

Aufgaben:

1. `csp-inline-style-baseline.json` und Guard-Verhalten gegen den aktuellen Stand verifizieren.
2. Guard-Präzisierung gemäß Abschnitt 7 implementieren:
   - keine heuristische `.cs`-Ausnahme,
   - exakte OpenXML-Zeilen-/Hash-Ausnahmen,
   - Positive-Control `SavingsPlansListViewModel.cs`,
   - Negative-Control für veränderte oder neue Kontexte,
   - Erkennung von `setAttribute('style')`, `cssText`, dynamischen `<style>`-Elementen und `insertRule`.
3. Kommentar-Treffer in `MainLayout.razor` normalisieren, sofern das ohne visuelle/produktive Migration möglich ist; andernfalls als erste harmlose Normalisierung in Paket 2 dokumentieren.
4. `scripts/screenshots/csp-visual-evidence.js` oder Nachfolge-Skript gemäß Abschnitt 6 erweitern.
5. Referenz-Screenshots und Messungen vor jeder produktiven Migration erzeugen und als Baseline einfrieren.
6. Drei-Engine-CSSOM-Spike gemäß Abschnitt 5.5 implementieren und ausführen; Ergebnis als Go/No-Go dokumentieren.
7. Verbindliches Inventar aller tatsächlichen `ListColumn.Width`- und `OverlayMaxWidth`-Aufruferwerte erstellen, inklusive Fallback `90vH`. Ergebnis: endliche Tokenmenge plus Liste der Aufrufer, deren Verhalten unverändert bleibt oder als bewusste Abweichung dokumentiert wird.
8. Prüfen und dokumentieren, welche kontinuierlichen Visualisierungen vollständig auf SVG/native Elemente ohne Bridge umstellbar sind.

Akzeptanz:

- Baseline-Artefakte existieren vor der ersten produktiven UI-Migration.
- CSSOM ist als Go oder No-Go entschieden; bei No-Go liegt der angepasste Fallback-Mechanismus fest.
- Guard schützt `.cs`-Markup weiterhin nachweisbar.
- Kein Inventar- oder Baseline-Treffer wurde erhöht.

### Paket 1 – CSSOM-Bridge, Shared-CSS-Fundament und Palettengrenzen

**Voraussetzung:** CSSOM-Gate ist Go bzw. Fallback ist festgelegt.

Aufgaben:

- `fm-css-vars.js` und zentralen `FmCssVarsInterop` implementieren oder bei No-Go die festgelegte Alternative;
- externe Script-Einbindung ohne Inline-Script und ohne root-absolute Pfade;
- Validierungs-, Cleanup- und Idempotenztests;
- Shared Utilities nach Duplikatprüfung in `app.css` ergänzen;
- `.fm-chart-color-N` nach tatsächlicher Palettengröße definieren;
- Unit-Test für die verbindliche Obergrenze der Chart-Palettenklassen ergänzen;
- zentrales Width-Token-Mapping vorbereiten;
- Entwicklerdokumentationsgerüst für die vier Migrationswege ergänzen;
- statische Guards für unregistrierte `data-fm-*`-Attribute und direkte neue `element.style.*`-Nutzung außerhalb erlaubter Stellen verbindlich gemäß Abschnitt 7.3 ergänzen (inklusive Positive-/Negative-Controls und der zwei gehashten Ausnahmezeilen).

Akzeptanz:

- Bridge/Fallback ist vollständig getestet.
- Keine produktive Komponente muss bereits migriert sein.
- Keine neue visuelle Abweichung außer explizit dokumentierter Infrastrukturänderung.

### Paket 2 – Generische Kern- und Layout-Komponenten

**Rohbestand:** ca. 72 Treffer.

Dateien:

- `GenericCardPage.razor` – 25
- `GenericListPage.razor` – 23
- `ListPage.razor` – 3
- `CardPage.razor` – 4
- `OverlayHost.razor` – 2
- `Ribbon.razor` – 5
- `MainLayout.razor` – 2
- `EmbeddedPanelHost.razor` – 1
- `ConfirmDialog.razor` – 2
- `Login.razor` – 1
- `Register.razor` – 2
- `ChangePassword.razor` – 1
- `SavingsPlansListViewModel.cs` – 1

Aufgaben:

- alle acht RenderTreeBuilder-Styles in `GenericCardPage.razor` entfernen;
- `AddMarkupContent` um Zeile 373 so umbauen, dass beide eingebetteten `style`-Attribute entfallen;
- `SavingsPlansListViewModel.cs` auf SVG-Attribute/Klasse ohne `style` migrieren;
- Width-Token-Mapping für generische Listen und Overlaygrößen umsetzen;
- Ribbon-`IconSvg` und generische HTML-Spalten auf stylefreie Templates prüfen/umstellen;
- Login/Register/ChangePassword, ConfirmDialog, EmbeddedPanelHost und MainLayout statisch migrieren;
- Kommentar-Treffer endgültig beseitigen;
- bewusstes Verhalten unbekannter Width-Werte dokumentieren; wenn ein realer Aufrufer einen nicht tokenisierbaren Wert verwendet, muss er entweder tokenisiert oder als einzeln begründete Abweichung geführt werden.

Tests:

- bUnit/RenderTree-Tests für `GenericCardPage.razor`;
- DOM-/String-Tests für Ribbon-Icons und `AllowHtml`-Templates;
- Width-Token-Mappingtests inklusive realer Inventarwerte;
- visuelle Nachmessung der generischen Liste/Karte gegen Baseline;
- Baseline dieser Dateien auf null.

### Paket 3 – Dynamische Shared-Visuals und Fortschritt

**Rohbestand:** ca. 47 Treffer.

Dateien:

- `AggregateBarChart.razor` – 8
- `MonthlyBudgetKpi.razor` – 10
- `MiniBarChart.razor` – 3
- `ReportKpiTile.razor` – 4
- `PortfolioRiskCard.razor` – 4
- `PortfolioBarLineChart.razor` – 1
- `PortfolioGroupedBarChart.razor` – 1
- `DonutChart.razor` – 1
- `TimeSeriesTab.razor` – 2
- `BackgroundTaskStatusPanel.razor` – 2
- `UploadStatus.razor` – 9
- `Home.razor` – 2

Aufgaben:

- SVG-native Diagramme auf Präsentationsattribute umstellen, wo möglich;
- verbleibende kontinuierliche Werte über die verifizierte Bridge/Fallback-Lösung migrieren;
- endliche Farbpaletten auf `.fm-chart-color-N` umstellen;
- Heatmap-Farben serverseitig validieren oder in diskrete Intensitätsstufen überführen;
- Fortschrittsbalken auf `--fm-progress-percent` oder native `<progress>`-Darstellung umstellen;
- Skeleton-Delays per `nth-child`/diskreten Klassen;
- alle dokumentierten Prerender-Defaults für dieses Paket in der Abweichungsliste erfassen.

Tests:

- bUnit auf `data-fm-*` bzw. SVG-Attribute statt Inline-Styles;
- Browser-Test mit Datenänderung und definierter Wartebedingung;
- Geometry-/Computed-Style-Assertions;
- Baseline dieser Dateien auf null.

### Paket 4 – Reports und ReportDashboard

**Rohbestand:** ca. 145 Treffer. **Commit-Strategie:** mindestens zwei getrennte Commits — einer für `ReportDashboard.razor` (75), einer für `BudgetReport.razor` (62) mit den drei kleinen Begleitdateien; jeder Commit schließt mit Baseline-null für seine Dateien, grünen Tests und dem same-engine-Screenshotvergleich seines Bereichs ab.

Dateien:

- `ReportDashboard.razor` – 75
- `BudgetReport.razor` – 62
- `BudgetReportPostingOriginCell.razor` – 1
- `BudgetReportSettingsOverlay.razor` – 3
- `SavingsPlanActualReportPanel.razor` – 4

Aufgaben:

- statische Tabellen-, Filter-, Overlay-, Symbolbox- und Badge-Styles in featurenahe CSS überführen;
- Pie-/Donut-Gradient durch SVG-Segmente ersetzen;
- dynamische Balken/Höhen/Positionen über SVG oder Bridge migrieren;
- BudgetReportSettingsOverlay auf semantische Overlaygrößen;
- wiederholte Zahlen-/Muted-/Weight-Patterns konsolidieren.

Tests:

- bestehende Reporttests aktualisieren;
- mindestens ein horizontales Balkenelement, ein Pie-/Donut-Segment und eine Symbolbox geometrisch prüfen;
- Screenshot-/Messvergleich gegen vorher erzeugte Baseline;
- Baseline dieser Dateien auf null.

### Paket 5 – MCP-Oberflächen (in verbindliche Unterpakete zerlegt)

**Rohbestand:** ca. 317 Treffer in acht Dateien. Wegen der Größe wird Paket 5 **nicht** als ein Commit/Review umgesetzt, sondern in die folgenden Unterpakete zerlegt. Jedes Unterpaket ist ein eigener Commit (oder eigener Teil-PR, falls der Branch-Workflow Zwischenreviews vorsieht) und hat eigene Abschlusskriterien:

**Gemeinsame Abschlusskriterien je Unterpaket:**

1. Die Baseline-Zähler der im Unterpaket enthaltenen Dateien stehen bei null; kein anderer Dateizähler wurde erhöht.
2. Die dem Unterpaket zugeordneten Komponenten-/bUnit-Tests sind angepasst und grün.
3. Visuelle same-engine-Nachmessung des MCP-Bereichs des Unterpakets gegen die Paket-0-Baseline; Abweichungen sind klassifiziert (keine / bewusst bereinigt mit Einzelbegründung / Regression — Regression blockiert).
4. Guard und Ratchet sind grün.

**Vorarbeit Unterpaket 5.0 – gemeinsames MCP-CSS-Fundament (ein eigener Commit):**

- `app.Mcp.css` einführen mit dem konsolidierten Mustersatz: Tabellenalignment, Status-/Risk-Badges, Token-/Code-Anzeigen, Wizard-Schritte, Filter-/Toolbar-Reihen, leere Zustände und mobile Karten-/Tabellenwechsel;
- endliche Statusfarben als Modifierklassen;
- keine panelweise duplizierten Utilities;
- Abschlusskriterium: CSS-Datei und benannte Klassen stehen, noch ohne produktive Umstellung; keine Baseline-Änderung, keine visuelle Änderung (Nachweis über unveränderte Screenshots).

**Unterpakete in Reihenfolge nach Risiko/Abhängigkeit (Wizard zuerst, weil er die gemeinsamen Schritt-/Formularmuster prägt; Audit danach als größter Tabellencluster):**

| Unterpaket | Dateien | Rohbestand | Spezifische Abschlusskriterien |
|---|---|---:|---|
| 5a – Create Wizard & Token | `McpAccessCreateWizard.razor` (30), `McpTokenDisplayPanel.razor` (9) | 39 | Wizard-Schrittanzeige diskret klassenbasiert; Clipboard-/Token-Anzeige migriert inklusive `.fm-offscreen`-Umstellung des `copyText`-Fallbacks; bUnit-Tests grün |
| 5b – Audit Panel | `McpAuditPanel.razor` (68) | 68 | Tabellenalignment und Filter-/Toolbar-Zeilen vollständig extern; Geometrie-Assertion mindestens einer Ergebnistabelle |
| 5c – Security Overview | `McpSecurityOverviewPanel.razor` (33) | 33 | Risk-/Status-Badges als Modifierklassen; Screenshotvergleich Desktop+Mobile |
| 5d – Rights Editor | `McpRightsEditor.razor` (57) | 57 | Rechte-Matrix layoutgleich; vorhandene Rechte-Tests aktualisiert und grün |
| 5e – Approvals | `McpApprovalsPanel.razor` (56) | 56 | Approval-Karten/Tabelle migriert; Approval-Tests grün |
| 5f – Extras & Setup-Tab | `McpAccessExtrasPanel.razor` (53), `SetupMcpTab.razor` (11) | 64 | mobile Karten-/Tabellenwechsel unverändert; visueller Vergleich Mobile |

**Paket-5-Gesamtabschluss:** Erst wenn 5a–5f abgeschlossen sind, gilt Paket 5 als abgeschlossen; dann wird das Playwright-Szenario Security Overview → Rights Editor → Approvals auf einem seeded MCP-Access als paketübergreifender Integrationsnachweis ausgeführt (Desktop und Mobile, mindestens Chromium, angestrebt alle Engines).

### Paket 6 – Attachments, Karteninformationen und verknüpfte Panels

**Rohbestand:** ca. 97 Treffer.

Dateien:

- `AttachmentsPanel.razor` – 27
- `CardInfoBoxes.razor` – 25
- `ContactDetail.razor` – 9
- `ContactMergePanel.razor` – 11
- `LinkedIbansPanel.razor` – 10
- `SavingsPlanLinkedAccountsPanel.razor` – 15

Aufgaben:

- `app.Attachments.css` einführen;
- `attachments.js` von direkten `style.background`/`style.borderColor`-Zuweisungen auf `.is-drag-over` umstellen;
- Upload-/Preview-/Symbolboxen in CSS abbilden;
- CardInfoBoxes und Kontakt-/Merge-/IBAN-/Linked-Accounts-Panels migrieren;
- positiv/negativ/neutral-Tonwerte diskret abbilden.

Tests:

- Attachments-Komponententests;
- Browser-Test oder kontrollierte DOM-Simulation für Drag-over-Klasse und computed style;
- Geometry-Checks für Symbol-/Previewboxen;
- Baseline dieser Dateien auf null.

### Paket 7 – Statements, QuickEdit, Setup, Overlays und übrige Panels (in verbindliche Unterpakete zerlegt)

**Rohbestand:** ca. 156 Treffer in 22 Dateien. Wie Paket 5 wird auch Paket 7 in Unterpakete mit eigenen Commits und eigenen Abschlusskriterien zerlegt. Die gemeinsamen Abschlusskriterien entsprechen Paket 5 (Baseline der enthaltenen Dateien null, keine Erhöhung anderswo, zugeordnete Tests grün, same-engine-visueller Bereichsvergleich, Guard/Ratchet grün).

| Unterpaket | Dateien | Rohbestand | Spezifische Abschlusskriterien |
|---|---|---:|---|
| 7a – QuickEdit & Posting Rules | `QuickEditTable.razor` (18), `PostingRulesPanel.razor` (20), `MassBookingOptionsPanel.razor` (9) | 47 | QuickEdit-Tabellenlayout und Zellzustände vollständig klassenbasiert; repräsentativer QuickEdit-E2E mit Zelländerung grün |
| 7b – Setup-Tabs Kern | `SetupNotificationsTab.razor` (17), `SetupBackupTab.razor` (10), `SetupProfileTab.razor` (5), `SetupPanel.razor` (1) | 33 | Setup-Styles in gemeinsamer Setup-CSS konsolidiert; Backup-/Import-Bereich visuell verglichen (Baseline-Route `/card/setup`) |
| 7c – Setup-Tabs übrige | `SetupUpdateTab.razor` (8), `SetupAttachmentCategoriesTab.razor` (7), `SetupReturnAnalysisTab.razor` (4), `SecurityTxtSettingsTab.razor` (2), `SetupSecurityTab.razor` (2), `WellKnownSettingsTab.razor` (1) | 24 | alle Singletons semantisch benannt; keine duplizierten Utilities gegenüber 7b |
| 7d – Budget-Impact & Validation | `BudgetImpactSummaryPanel.razor` (12), `BudgetImpactValidationPanel.razor` (12), `ValidationResultPanel.razor` (8) | 32 | Budget-Impact-Statusfarben diskret; ValidationResult-Tests grün |
| 7e – Securities-Import & Backfill | `SecurityPriceImportPanel.razor` (9), `SecurityPricesBackfillPanel.razor` (1) | 10 | Import-/Backfill-Statusanzeigen migriert; Fortschritt über Bridge oder `<progress>` |
| 7f – Overlays & Symbol-Panels | `AssignStatementOverlay.razor` (2), `SetPasswordOverlay.razor` (2), `StandardSymbolPickerPanel.razor` (4), `SymbolPreviewPanel.razor` (2) | 10 | Overlays auf semantischen Größenklassen gemäß Width-Token-Inventar; Symbolvorschau visuell verglichen |

Reihenfolge nach Risiko/Abhängigkeit: 7a zuerst (größter funktionaler Hebel, QuickEdit ist E2E-pflichtig), dann 7b/7c (gemeinsame Setup-CSS aufbauen und nutzen), danach 7d–7f.

**Paket-7-Gesamtabschluss:** Nach Abschluss aller Unterpakete 7a–7f darf keine inventarisierte Produktivdatei mehr serverseitige Browser-Inline-Styles erzeugen; einzig die explizit gehashten OpenXML-Zeilen bleiben als nachgewiesene Nicht-Browser-Artefakte bestehen.

### Paket 8 – Lokale LoadingBar vollständig ersetzen

Aufgaben:

1. Paketvertrag aus Abschnitt 8 als lokale Komponente, Optionsklasse, Service und DI implementieren.
2. Alle Service-Aufrufstellen auf die projekteigene Registrierung umstellen:
   - `MainLayout.razor`,
   - `Ribbon.razor`,
   - `ListPage.razor`,
   - `BudgetReport.razor`.
3. Direkte JS-Stop-Aufrufe in `Login.razor`, `Register.razor`, `SetPasswordOverlay.razor` und `SetupStatementTab.razor` auf den neuen Endpunkt/Service harmonisieren. Wo sie bewusst direktes JS bleiben, muss derselbe veröffentlichte `financeManager.loadingBar`-Vertrag verwendet werden.
4. `app.LoadingBar.css` implementieren; keine Inline-Konfiguration und kein `<style>`-Element.
5. Paketreferenzen und Namespace-Imports von `msTools.Web.Blazor` entfernen; überflüssige Usings in den `Extensions/*.cs` und Tests bereinigen.
6. `LoadingBarComponentTests.cs` und alle betroffenen Service-Registrierungen in bUnit-Tests anpassen.
7. `LoadingBarPlaywrightTests.cs` um die in Abschnitt 8.6 genannten Verhaltens- und CSP-Assertions erweitern.
8. Visuelle Baseline Desktop/Mobile gegen den neuen Zustand vergleichen.

Akzeptanz:

- Das von der LoadingBar serverseitig erzeugte Markup enthält weder `style` noch `<style>`.
- Indeterminierte Animation, Zufallsfarbe, Sequenzzähler, Klicktracking, Validation-Fallback und Mobile-Top bleiben nachweisbar erhalten.
- Es gibt keine produktive Abhängigkeit mehr auf `msTools.Web.Blazor`.

### Paket 9 – Vollständige E2E-, CSP- und Visual-Nachweise vor der Policy-Änderung

Aufgaben:

1. `CspViolationAssert` um style-spezifische Browsermeldungen für Chromium/Edge, Firefox und WebKit prüfen/ergänzen.
2. Response-HTML-Assertions gemäß Abschnitt 2.3 implementieren.
3. Live-DOM-Whitelist-Assertion gemäß Abschnitt 2.3 implementieren.
4. E2E-Szenarien auf den verbindlichen Mindestumfang erweitern (Details in Abschnitt 11.4).
5. Visual-Nachmessung aller Baseline-Routen in allen drei Engines, ausschließlich same-engine verglichen (Chromium-Baseline gegen Chromium-Nachmessung usw.); Layout-/Geometrieabweichungen in WebKit werden gesondert bewertet.
6. Abweichungsliste finalisieren: jede bewusst bereinigte visuelle Differenz einzeln benennen und begründen.
7. E2E-Ergebnisse auch dann manuell dokumentieren, wenn der CI-Job `continue-on-error` ist; rote relevante E2E-Läufe blockieren Paket 11.

Akzeptanz:

- Alle geforderten Abläufe sind automatisiert oder mit dokumentiertem manuellem Gleichwertigkeitsnachweis geprüft.
- Keine unerwarteten CSP-Verletzungen.
- Keine unbeabsichtigten visuellen Regressionen.

### Paket 10 – CSP-kompatible Framework-Reconnect-UI

**Ziel:** Die eigene `components-reconnect-modal`-UI gemäß Abschnitt 9 vollständig implementieren und den Disconnect-/Reconnect-Nachweis erbringen, bevor die Policy final verschärft wird.

Aufgaben:

1. Serverseitig gerendertes Modal-Markup mit `id="components-reconnect-modal"` in `App.razor` für die normale Surface einbauen (initial `components-reconnect-hide`, alle Zustands-Textblöcke de/en, Retry-/Resume-/Reload-Buttons ohne Inline-Handler).
2. `wwwroot/css/app.ReconnectModal.css` mit vollständiger Gestaltung aller sieben Zustandsklassen implementieren, inklusive Dark-Theme-Gegenstück.
3. `wwwroot/js/fm-reconnect-modal.js` implementieren: externe Einbindung, `addEventListener`-Verdrahtung für Retry (`Blazor.reconnect()`), Resume (`Blazor.resumeCircuit()`) und Reload, `components-reconnect-state-changed`-Auswertung, Idempotenz bei Enhanced Navigation.
4. bUnit-/Markup-Tests: Modal ist im serverseitigen Markup der Hauptseiten vorhanden, enthält kein `style`-Attribut und kein `<style>`-Element; resx-Texte de/en vorhanden.
5. Automatisierter Disconnect-/Reconnect-Playwright-Test gemäß Abschnitt 9.3 zunächst gegen die noch gelockerte CSP als Funktionstest: `show`/`retrying`-Übergang, Rückkehr nach `hide` bei erfolgreichem Reconnect, `failed`-Pfad, keine frameworkerzeugten `<style>`-Elemente, keine `style`-Attribute am Modal.
6. Drei-Engine-Entscheidung dokumentieren: Ergebnis der Theory über Chromium/Firefox/WebKit; bei instabiler WebSocket-Terminierung in Firefox/WebKit die manuelle Checkliste als verbindlichen Ersatz im PR hinterlegen und ausführen.
7. Abweichungsliste um das Eigen-Design der Reconnect-UI als bewusst bereinigte Abweichung ergänzen.

Akzeptanz:

- Der `UserSpecifiedDisplay`-Pfad ist nachweisbar aktiv (Modal-Element vorhanden, kein Framework-Shadow-DOM mit `<style>`).
- Der automatisierte Disconnect-/Reconnect-Nachweis ist in mindestens Chromium/Edge grün; die engineübergreifende Strategie ist entschieden und dokumentiert.
- Der gleiche Test wird in Paket 11 unter finaler CSP erneut geführt und muss weiterhin ohne `style-src`-Verletzung bestehen.

### Paket 11 – Finale CSP-Entfernung und Null-Ratchet

Dieser Schritt darf erst nach vollständigem Abschluss der Pakete 0–10 erfolgen.

Aufgaben:

1. In `FinanceManager.Web/Services/SecurityHeadersPolicy.cs` `'unsafe-inline'` aus `style-src` entfernen.
2. Keine Style-Nonce, keine `style-src-attr`-Direktive und keine Hashes ergänzen.
3. `SecurityHeadersTests` von der bisherigen Ausnahmeerwartung auf exakt `style-src 'self'` umstellen.
4. `csp-inline-style-baseline.json` leeren beziehungsweise durch endgültigen Nullbestand-Test ersetzen; die separat dokumentierte OpenXML-Negativliste bleibt keine Baseline, sondern ein enger Guard-Mechanismus.
5. Guard endgültig verschärfen: jeder neue serverseitige Browser-Style-Treffer schlägt fehl.
6. Unit-, Integrations- und E2E-Matrix vollständig ausführen.
7. Kontrollierten Negativtest ausführen: Ein test-only eingefügtes Inline-Style wird unter der finalen CSP blockiert und erzeugt die erwartete Verletzung. Der Test verändert keine Produktivoberfläche dauerhaft.
8. Dokumentation, Release Notes und PR-Nachweise finalisieren.

Akzeptanz:

- Produktivresponses enthalten `style-src 'self'` ohne `'unsafe-inline'`.
- Kein Baseline-Rest.
- Browsermatrix und Visual-/Geometrie-Nachweise sind ausgewertet.
- Die Hilfe-CSP, `script-src` und die `upgrade-insecure-requests`-Entscheidung bleiben unverändert.

---

## 11. Testplan

### 11.1 Unit- und Komponententests

- CSSOM-Bridge: gültige Prozent-/Pixelwerte, Clamping, negative/überlange Werte, `NaN`, nicht numerische Werte, Hexfarben, ungültige Farben, Tokens, fehlende Attribute, Cleanup veralteter Properties, Idempotenz.
- bUnit: kein `style`-Attribut in migriertem Markup; korrekte Klassen und `data-fm-*`-Attribute.
- RenderTreeBuilder: `GenericCardPage.razor` ohne `"style"`.
- MarkupString: Ribbon-Icons, generische Listen, SavingsPlans-SVG und `AddMarkupContent` ohne `style`.
- Width-Token-Mapping: alle realen Aufruferwerte und dokumentierte Fallbacks.
- Paletten-Obergrenze: `.fm-chart-color-N` stimmt mit der erlaubten endlichen Palette überein.
- LoadingBar-Service und Komponente gemäß Abschnitt 8.6.
- Guard-Self-Tests inklusive `SavingsPlansListViewModel`-Positive-Control und OpenXML-Negative-Control.
- JS-Guard-Controls gemäß Abschnitt 7.3.1: Positive- und Negative-Controls für alle sechs Mustergruppen sowie Hash-Tests der zwei registrierten Ausnahmezeilen; Scanabdeckung aller `wwwroot/js/**/*.js` wird selbst getestet.
- Export-Regressionstest für `BudgetReportExportService.cs`, falls Zeilen im Zuge der Guard-Präzisierung angefasst werden.

### 11.2 Integrationstests

- Security-Header enthalten final exakt `style-src 'self'`.
- Kein `'unsafe-inline'` in `style-src`; keine `style-src-attr`-Direktive.
- Nonce-Verhalten von `script-src` aus #653 bleibt bestehen.
- Hilfe-Surface bleibt strict.
- Authentifizierte Hauptseiten rendern serverseitig ohne Fehler.
- `RazorRootAbsolutePathTests` bleibt grün.

### 11.3 Browsermatrix

Verbindlich:

- Chromium beziehungsweise Microsoft Edge-Kanal `msedge`,
- Firefox,
- WebKit.

Für jeden zentralen Nachweis werden alle drei Engines angestrebt und für CSP/CSSOM/Layout verbindlich ausgewertet. CI verwendet aktuell `continue-on-error` für E2E; deshalb muss der PR die tatsächlich erfolgreichen Läufe ausdrücklich auflisten. Ein roter relevanter E2E-Lauf ist kein akzeptabler Merge-Zustand.

### 11.4 E2E-Mindestumfang

Der E2E-Umfang wird gegenüber der bisherigen Liste erweitert und ist verbindlich:

1. **Login und Logout:** erfolgreiche Anmeldung, geschützte Navigation, explizite Abmeldung und Rückkehr zur Login-/öffentlichen Surface ohne CSP-Verletzungen.
2. **Navigation:** interne Navigation inklusive LoadingBar-Klicktracking und Browser-Back-Verhalten.
3. **Generische Liste:** `/list/accounts` mit mehreren Spalten und Width-Tokens.
4. **Detail-/Kartenseite:** mindestens eine Account-Detailseite oder `/card/accounts/new` plus gespeicherter Datensatz.
5. **QuickEdit:** mindestens eine QuickEdit-Tabelle mit Zelländerung und Zustandsdarstellung.
6. **Ribbon-Aktionen:** mindestens eine kategorisierte Aktion auf einer Detailseite, die über `Ribbon.razor` und `LoadingBar.RunAsync` läuft; zusätzlich Sichtbarkeit/Reihenfolge der Ribbon-Gruppen nicht regressieren.
7. **Upload:** mindestens ein automatisierter Upload über Backup-/Import- oder Attachments-Flow; Upload-/Fortschrittsanzeige wird sichtbar.
8. **Download:** mindestens ein Backup-/Export- oder Datei-Download, der den `financeManager.downloadFromUrl`-Pfad oder den produktiv tatsächlich verwendeten Downloadpfad auslöst.
9. **Clipboard:** MCP-Token-/Copy-Pfad aus `financeManager.copyText` einmal auslösen, weil dieser produktive temporäre DOM-Helfer migriert wird.
10. **Setup/Import:** `/card/setup` öffnen, Backup-/Import-Abschnitt bedienen und einen Import-Flow mit Testdaten ausführen oder soweit wie produktiv möglich bis zur validierten Rückmeldung treiben.
11. **Bericht/Chart:** `/reports/dashboard?edit=true` und `/reports/budget` mit mindestens einer Daten-/Einstellungsaktualisierung.
12. **MCP:** ein seeded MCP-Access mit Security Overview, Rights Editor und Approvals.
13. **Attachments:** Drag-over-Zustand, soweit Browser-Automatisierung zulässt; sonst kontrollierte DOM-Simulation plus dokumentierter manueller Nachweis.
14. **LoadingBar:** alle bestehenden Verhaltenstests plus CSP-/DOM-Assertions.
15. **Disconnect/Reconnect:** Circuit-Verbindungsverlust und Wiederherstellung gemäß Abschnitt 9.3 — eigene Reconnect-UI in den Zuständen `show`/`retrying`/`hide` sowie `failed`, ohne frameworkerzeugtes `<style>`-Element, ohne `style`-Attribute am Modal und ohne `style-src`-Verletzung.

### 11.5 CSP-Verletzungsprüfung

- Browser-Konsole und `CspViolationAssert` dürfen keine unerwarteten `style-src`-Verletzungen enthalten.
- CSP-Muster werden für alle drei Engine-Wortlaute gepflegt.
- Der kontrollierte Negativtest dokumentiert, dass die finale Policy ein echtes Inline-Style blockiert.
- CSP-Verletzungen durch test-only Hilfsmittel sind klar von Produktivverletzungen zu trennen.

---

## 12. Visual- und Geometrie-Nachweise nach der Migration

### 12.1 Vergleichsmethode

Die vor der Migration eingefrorenen Baselines werden mit denselben Routen, Viewports und Datenständen nachgemessen. Der Vergleich umfasst Screenshots, Bounding-Boxen und ausgewählte computed styles. Reine Screenshot-Augenprüfung reicht nicht.

### 12.2 Geometrische Assertions

Mindestens:

- Symbolboxen in ReportDashboard behalten erwartete Größe;
- Balken besitzen datenabhängige nicht-null Breite/Höhe und ändern sich proportional;
- Pie-/Donut-Segmente besitzen erwartete Anzahl, Reihenfolge und sichtbare Bounding Box;
- Fortschrittsanzeigen wachsen bei höherem Prozentwert oder zeigen bei nativem `<progress>` den erwarteten Wert;
- LoadingBar hat Desktop-Top 0, Höhe 3 px, z-index 1200 und Mobile-Top 54 px;
- Drag-over-Dropzone ändert Hintergrund/Border über Klasse;
- numerische Tabellenzellen behalten `text-align: right` oder die dokumentierte semantische Ausrichtung;
- Overlaybreiten entsprechen den registrierten Tokenklassen.

Alle Bridge-abhängigen Messungen warten auf den angewendeten Zustand gemäß Abschnitt 5.4.

### 12.3 Bewusste Abweichungen

Eine Abweichungsliste ist verbindlich. Sie enthält je Eintrag:

- Komponente/Route,
- alter Zustand,
- neuer Zustand,
- Grund,
- sichtbarer Effekt,
- Nachweis/Freigabe im PR.

Mindestens zu bewerten sind:

- kurzzeitiger neutraler Prerender-Default bei nicht SVG-fähigen kontinuierlichen Werten;
- Fallbackverhalten nicht tokenisierbarer Width-/Overlay-Werte, falls reale Aufrufer betroffen sind;
- eventuelle minimale Normalisierung von Duplikatfarben oder Abständen, falls sie zur Konsolidierung nötig wird;
- LoadingBar-Geometrie, falls Tokenbeschränkung sichtbare Konfigurationsunterschiede erzeugt — im aktuellen App-Stand sind keine zu erwarten.

---

## 13. Dokumentation und Rollout

### 13.1 Konkrete Dokumentationsdateien

Zu aktualisieren:

- `Docs/maintenance/security-csp-inline-decision.md` um den finalen Style-Entscheid;
- `Docs/maintenance/mstools-web-blazor-integration.md` um die lokale LoadingBar-Ersatzimplementierung und den Entfernungsstatus des Pakets;
- Feature-Dokumentation in diesem Feature-Ordner;
- Release Notes.

### 13.2 Entwickleranleitung

Kurz und verbindlich dokumentieren:

- statische Werte → Feature-CSS;
- diskrete Werte → Zustands-/Modifierklassen;
- SVG → Präsentationsattribute;
- kontinuierliche Werte → whitelisted `data-fm-*` + zentrale Bridge oder dokumentierter Fallback;
- niemals serverseitige `style`-Attribute;
- niemals `cssText`, `setAttribute('style')` oder dynamische `<style>`-Elemente;
- keine neuen `data-fm-*`-Attribute ohne Registry-Eintrag und Tests;
- LoadingBar-Farbsetzung ist ein explizit begrenzter Sonderfall und kein Freibrief für direkte CSSOM-Nutzung;
- das `components-reconnect-modal`-Element darf niemals entfernt oder umbenannt werden — ohne es fällt das Framework auf die CSP-inkompatible `DefaultReconnectDisplay` zurück; Änderungen an der Reconnect-UI erfolgen ausschließlich über `app.ReconnectModal.css` und `fm-reconnect-modal.js`;
- produktives JavaScript unterliegt dem JS-Guard: keine direkten `element.style.*`-Schreibzugriffe außerhalb der zwei gehashten Ausnahmezeilen.

Zusätzlich wird `Docs/maintenance/security-csp-inline-decision.md` um die Reconnect-UI-Entscheidung (UserSpecifiedDisplay-Pfad, Begründung gegen `DefaultReconnectDisplay` unter .NET 10) ergänzt.

### 13.3 Release Notes

Vorschlag:

```text
Security: Die Content Security Policy verwendet nun style-src 'self' ohne 'unsafe-inline'. Inline-Styles wurden durch externe Stylesheets, diskrete CSS-Klassen, SVG-Attribute und eine validierte CSSOM-Bridge ersetzt; die LoadingBar wurde lokal CSP-kompatibel neu implementiert.
```

Bewusste visuelle Einzelabweichungen werden separat aufgeführt.

---

## 14. Risiken und Gegenmaßnahmen

| Risiko | Eintritt | Auswirkung | Gegenmaßnahme |
|---|---:|---:|---|
| Visuelle Regressionen | mittel | hoch | Baselines vor Migration, Geometrie, paketweiser Vergleich |
| CSSOM funktioniert engineabhängig anders | niedrig bis mittel | hoch | verbindliches Drei-Engine-Go/No-Go-Gate vor Massenmigration |
| Prerender-/Timing-Flash | mittel | mittel | SVG/native Elemente bevorzugen, neutrale Defaults, Wartebedingungen, Abweichungsliste |
| Bridge wird nicht nach Datenaktualisierung angewendet | mittel | hoch | komponenteneigene `OnAfterRenderAsync`-Aufrufe, Idempotenztests, Datenänderungs-E2E |
| Unkontrollierte CSSOM-Nutzung | mittel | hoch | Whitelist, keine Strings, Guards, Registrytests |
| Guard-Ausnahme blendet echte `.cs`-Styles aus | mittel | hoch | exakte OpenXML-Zeilen-Hashes, `SavingsPlansListViewModel`-Positive-Control |
| LoadingBar-Verhalten weicht ab | mittel | mittel | vollständiger Service-/JS-Vertrag, erweiterte Komponenten- und Playwright-Tests |
| Width-Token-Fallback ändert reale Layouts | mittel | mittel | verbindliches Aufruferinventar in Paket 0 und einzeln dokumentierte Abweichungen |
| MCP-Reviewlast | hoch | mittel | gemeinsames `app.Mcp.css`, klare Patterns, Unterpakete 5.0/5a–5f mit eigenen Abschlusskriterien |
| Framework-Reconnect-UI verletzt CSP oder ist defekt | mittel | hoch | eigene `components-reconnect-modal`-UI (UserSpecifiedDisplay-Pfad), automatisierter Disconnect-/Reconnect-Nachweis unter finaler CSP, engineübergreifende Strategie mit dokumentiertem manuellem Ersatznachweis |
| Reconnect-Modal fehlt versehentlich im Markup, Framework fällt auf `DefaultReconnectDisplay` zurück | mittel | hoch | Test assertiert Vorhandensein des Modal-Elements im Response-HTML jeder Hauptseite |
| WebSocket-Terminierung in Firefox/WebKit-E2E instabil | mittel | mittel | verbindliche Ersatz-Checkliste mit manuellem dokumentiertem Nachweis, Entscheidung in Paket 10 |
| E2E ist in CI nicht blocking | mittel | hoch | PR-Pflichtdokumentation der tatsächlichen Engine-Ergebnisse; rot blockiert Paket 11 |
| `(MarkupString)`-Daten enthalten seltene Styles | mittel | hoch | Template-Bereinigung, repräsentative DOM-Assertions, Response-HTML-/Guard-Tests |
| Rückfall durch neue Features | mittel | mittel | Null-Ratchet, Guard, Entwicklerdoku |

---

## 15. Definition of Done

Issue #672 ist erst abgeschlossen, wenn alle folgenden Bedingungen erfüllt sind:

1. `style-src` der normalen Blazor-Surface enthält kein `'unsafe-inline'` mehr.
2. Weder `style-src-attr` noch Hashes/`'unsafe-hashes'` führen Inline-Styles funktional wieder ein.
3. Serverseitig oder durch produktive Komponenten gerendertes Markup enthält keine `style`-Attribute und keine `<style>`-Elemente.
4. RenderTreeBuilder- und `AddMarkupContent`-Styles sind entfernt.
5. Der Ratchet steht auf null beziehungsweise wurde durch einen Nullbestand-Guard ersetzt; die einzigen Nicht-Browser-Ausnahmen sind die exakt gehashten OpenXML-Zeilen.
6. `SavingsPlansListViewModel`-Positive-Control und OpenXML-Negative-Control belegen die Guard-Präzision.
7. Die lokale LoadingBar ist vollständig migriert: Komponente, Options/DI, `LoadingBarService`, alle Aufrufstellen, indeterminierte Keyframe-Animation, `is-visible`/`is-running`, Zufallsfarbe aus `data-loading-colors` inklusive `crypto.getRandomValues`, Sequenzzähler, Klick-/Submit-/Validation-Tracking und bestehende Tests.
8. Kontinuierliche dynamische Werte funktionieren über SVG/native Mechanismen oder die whitelisted Bridge; Prerender-/Timingverhalten ist dokumentiert und getestet.
9. Das Drei-Engine-CSSOM-Gate wurde vor der Massenmigration ausgeführt; bei Abweichungen wurde der dokumentierte Fallback verwendet.
10. Referenz-Screenshots und Messungen entstanden vor der Migration; Nachmessungen zeigen keine unbeabsichtigten Regressionen.
11. Bewusste visuelle Abweichungen sind einzeln benannt und begründet.
12. Unit-, Komponenten- und Integrationstests sind grün.
13. E2E-Nachweise decken Login/Logout, Navigation, Listen-/Detailseiten, QuickEdit, Ribbon-Aktionen, Upload, Download, Clipboard, Setup/Import, Bericht/Chart, MCP, LoadingBar und Disconnect/Reconnect ab.
14. Chromium/Edge, Firefox und WebKit wurden ausgewertet; keine unerwarteten CSP-Verletzungen.
15. `script-src` aus #653, die Hilfe-CSP und die Entscheidung gegen `upgrade-insecure-requests` bleiben unverändert.
16. `Docs/maintenance/security-csp-inline-decision.md`, `Docs/maintenance/mstools-web-blazor-integration.md` und Release Notes sind aktualisiert.
17. Im PR ist explizit vermerkt, welche Unit-, Integrations-, E2E- und Browsermatrix-Läufe lokal beziehungsweise in CI erfolgreich waren.
18. Die eigene `components-reconnect-modal`-UI ist implementiert: serverseitig gerendert, alle sieben Zustandsklassen vollständig extern gestylt, Retry/Resume/Reload funktionsfähig, `components-reconnect-state-changed` ausgewertet; der `UserSpecifiedDisplay`-Pfad ist nachweisbar aktiv, und es entsteht in keinem Circuit-Zustand ein frameworkerzeugtes `<style>`-Element oder Inline-Style.
19. Der automatisierte Disconnect-/Reconnect-Nachweis ist unter der finalen CSP in mindestens Chromium/Edge grün; die Drei-Engine-Strategie ist entschieden und durch automatisierte Theory oder dokumentierte manuelle Nachweise belegt.
20. Visuelle Baselines und Nachmessungen sind enginebezogen erfasst und ausschließlich same-engine verglichen; die LoadingBar-Screenshots wurden mit dem `crypto.getRandomValues`-Stub deterministisch erzeugt.
21. Der JS-Guard scannt alle produktiven `wwwroot/js/**/*.js` mit den definierten Positive-/Negative-Controls; die einzigen Ausnahmen sind die gehashte LoadingBar-Farbsetter-Zeile und die Bridge-internen Zeilen in `fm-css-vars.js`.
22. Download- und Clipboard-Helfer sind vollständig auf `hidden` beziehungsweise `.fm-offscreen` migriert; es existiert kein registrierter `element.style.*`-Sonderfall in produktivem JS.

---

## 16. Offene Punkte

**Es verbleiben keine Punkte mit Status `offen`.**

Die verbindlichen Entscheidungen sind getroffen: lokale LoadingBar-Reimplementierung mit vollständigem Paket-CSS-Vertrag und zentraler Options-Konfiguration ohne per-Instanz-Parameter, eigene CSP-kompatible `components-reconnect-modal`-UI mit automatisiertem Disconnect-/Reconnect-Nachweis, keine Report-Only-Phase, kein `style-src-attr`, keine Hashes, enginebezogene visuelle Baselines vor Migration, deterministische LoadingBar-Screenshots per `crypto.getRandomValues`-Stub, verbindlicher JS-Guard-Scope mit zwei gehashten Ausnahmen, vollständige Download-/Clipboard-Migration ohne Sonderfall, verbindliches CSSOM-Go/No-Go-Gate, volle Drei-Engine-Matrix und Unterpaket-/Commit-Struktur für die großen Migrationspakete. Ein optionaler Upstream-Beitrag für `msTools.Web.Blazor` ist keine Voraussetzung und kein offener Scope-Punkt dieses Issues.
