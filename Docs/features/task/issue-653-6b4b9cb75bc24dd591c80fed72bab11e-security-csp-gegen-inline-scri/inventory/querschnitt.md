# Querschnittliches Inventar: Inline-Artefakte außerhalb und innerhalb der Runtime

Die produktive Entscheidung betrifft die normale Blazor-Surface. Weil Inline-Artefakte aber projektweit als gespeicherte HTML-Inventare, Design-Prototypen, Screenshot-Werkzeuge und Testpayloads vorkommen, wurde zusätzlich eine repo-weite Sicht erzeugt.

Vollständige zeilen-/dateibezogene Daten: [querschnitt-details.md](querschnitt-details.md). Maschinenlesbare gruppierte Daten: `test-results/static-inline-scan-repowide.json`. Die Runtime-Vollinventur steht in [inline-artefakte.md](inline-artefakte.md).

## 1. Scanumfang und Methodik

- Dateitypen: `*.razor`, `*.html`, `*.htm`, `*.js`.
- Ausgenommen: `.git`, `bin`, `obj`, `node_modules`, `TestResults`, temporäre Dekompilierungs-/Probe-Verzeichnisse und das hier entstehende Inventory-Verzeichnis selbst.
- Muster: `<script>`, `<style>`, `style=`, lowercase-`on…=`, ausgewählte JavaScript-CSSOM-/HTML-Injektionsmuster.
- Mehrere gleiche Vorkommen in derselben Zeile wurden gruppiert. Viele gespeicherte HTML-Dateien sind einzeilig/minifiziert, weshalb die Zeilenangabe dort nicht dasselbe Trennungsniveau wie in Quelltextdateien hat.
- Ein Regex-Fehlpositiv in JavaScript (`only =`) wurde verworfen. Der Scan ist ein Inventarisierungswerkzeug, kein endgültiger Sicherheitsbeweis.

Gewichteter Rohbefund nach Gruppierung: **10.405 Vorkommen in 351 Dateien**, davon allein 9.560 im Design-Dokumentationsbestand. Die große Zahl ist daher nicht als produktive Angriffsfläche zu lesen.

## 2. Aggregat nach Bereich

| Bereich | Dateien | Gewichtete Vorkommen | Wesentliche Artefakte | Einordnung |
|---|---:|---:|---|---|
| `Docs/design/inventory` | 140 | 8.236 | 7.272 `style`-Attribute, 828 Script-Elemente, 136 Style-Elemente | gespeicherte HTML-Snapshots der Anwendung aus der Design-Inventur; teilweise aktuelle Render-Struktur, aber nicht verbindlich aktueller Live-Output |
| `Docs/design/proposals` | 136 | 1.324 | 407 `style`-Attribute, 409 `<style>`-Elemente, 346 Script-Elemente, 162 Inline-Eventhandler | manuelle/gezielte HTML-Prototypen, nicht produktiv |
| `FinanceManager.Web` | 68 | 836 in diesem Scan | 825 `style`-Attribute, 5 externe Script-Tags, 6 CSSOM-Zugriffe | produktiver Bestand; zusätzlich 8 RenderTree-Styles und 1 `AddMarkupContent`-Style aus der genaueren Runtime-Inventur |
| `Docs/projects` | 3 | 5 | 3 `<style>`-Elemente, 2 `style`-Attribute | Projektstatus-/HTML-Berichte, nicht produktiv |
| `scripts/screenshots` | 4 | 5 | 2 Importmap-Injektionen als Script-Artefakte, 2 CSSOM-Zugriffe | Maintenance-/Screenshot-Werkzeuge, nicht Browser-Produktivpfad |

## 3. Gespeicherte Design-HTML-Inventare als Render-Hinweis

Die 140 Dateien unter `Docs/design/inventory/html/{desktop,mobile}` sind keine verbindliche aktuelle Live-Ausgabe, enthalten aber einen konsistenten Hinweis auf das Framework-Renderbild der normalen Blazor-Surface:

- 140 kleine Inline-Importmaps mit Einträgen `js/profile.js`, `js/financeManager.js`, `js/attachments.js` — diese stammen aus der nachträglichen Injektion der Screenshot-Werkzeuge, nicht aus `App.razor`.
- 136 frameworkerzeugte Inline-Importmaps mit fingerprinted Assets (`blazor.web.*.js`, `auth.*.js`, `financeManager.*.js`, `scroll.*.js` usw.).
- 136 gleichartige LoadingBar-`<style>`-Blöcke mit `@media (max-width: 900px)` und `#fm-loading-bar`.
- keine lowercase-HTML-Inline-Eventhandler in diesen gespeicherten Dateien.
- 168 Framework-interne `__internal_stoppropagation_onclick`-Attribute.

Der Unterschied zur aktuellen Probe ist wichtig: Die Design-HTML-Dateien enthalten zwei Importmaps, weil das Screenshot-Tool zusätzlich zur Framework-Importmap eine eigene importmap injiziert hat. Der aktuelle Runtime-Probe auf `/login` enthält nur die frameworkerzeugte Importmap.

## 4. Design-Prototypen

`Docs/design/proposals` enthält eigenständige HTML-Prototypen mit zahlreichen `<style>`-Elementen, Style-Attributen und echten Inline-Eventhandlern wie `onclick`/`onsubmit`. Sie sind nicht Bestandteil der Blazor-Verarbeitungseinheit und dürfen die Umsetzung nicht treiben. Für die Querschnittsregel ist dennoch relevant:

- Prototypen sind keine Vorlage dafür, neues Inline-Markup in `FinanceManager.Web/Components` zu übernehmen.
- Bei künftigem Überführen von Prototypen in Blazor-Komponenten müssen Eventhandler als Blazor-`EventCallback` und Styles als externe CSS-Klassen bzw. vereinbarte dynamische Mechanismen neu aufgesetzt werden.

## 5. Screenshot-/Maintenance-Werkzeuge

Zwei Werkzeuge injizieren Inline-Importmaps in abgerufene Dokumente:

- `scripts/screenshots/lib/app-harness.js:101-118`
- `scripts/screenshots/mcp-granular-shots.js` um Zeilen 57-69

Das ist kein produktiver Runtime-Pfad, aber ein reales projektweites Inline-Script-Artefakt. Bei einer strict CSP müssen diese Werkzeuge entweder:

1. die Injektion entfernen, weil die Anwendung selbst eine Importmap rendert,
2. die gleiche Nonce verwenden (technisch schwierig, weil sie die Response nachträglich umschreiben), oder
3. weiterhin ausdrücklich als Entwicklungswerkzeug mit angepasster Test-/Probe-Policy laufen.

Die vorhandenen Kommentare behaupten, die Anwendung importiere `js/profile.js` als Bare Specifier und crashe ohne injizierte Importmap. Im aktuellen Quelltext erfolgen die dynamischen Importe mit `./js/profile.js` und die normale Surface rendert bereits selbst `<ImportMap />`; die Kommentare sind daher zumindest nicht mehr vollständig aktuell.

## 6. Testpayloads und Sicherheitstestdaten

In Test-/Hilfsbereichen können absichtlich XSS-artige Strings vorkommen, etwa um Sanitization oder Hilfe-Rendering zu prüfen. Sie sind nicht Teil des produktiven Renderings und wurden in dieser Querschnittsinventur nicht als produktive Inline-Artefakte gewertet. Für CSP-Verifikation sind sie dennoch nützlich, weil sie das gewünschte Blocken/Sanitizing prüfen.

## 7. Querschnittliche Regeln, die sich aus dem Befund ableiten

1. `FinanceManager.Web/Components/**/*.razor` ist der verbindliche produktive Bestand; Design-HTML und Prototypen sind Kontext, keine Zielarchitektur.
2. Keine neuen literalen `<script>` ohne `src`, keine HTML-Inline-Eventhandler und keine neuen `<style>`-Elemente in produktivem Razor-Markup einführen.
3. Neue `style`-Attribute nur nach expliziter CSP-Fallprüfung; bevorzugt externe Klassen, endliche Zustandsklassen oder ein verifizierter dynamischer Mechanismus.
4. `MarkupString`/`AddMarkupContent` muss künftig zusätzlich auf eingebettete `style`-Attribute und Inline-Handler geprüft werden; der bisherige einfache Komponenten-Scan übersieht solche Payloads leicht.
5. Screenshot- und Design-Werkzeuge müssen bei der finalen Policy entweder angepasst oder als bewusst nicht CSP-konforme Entwicklungswerkzeuge gekennzeichnet werden.
6. Die Hilfe-Surface ist positiver Präzedenzfall: Sie arbeitet bereits mit `script-src 'self'` und `style-src 'self'` ohne Inline-Ausnahmen.

## 8. Verlinkte Detaildaten

- [querschnitt-details.md](querschnitt-details.md): alle gruppierten Datei-/Zeilenfunde.
- [inline-artefakte.md](inline-artefakte.md): vollständige produktive Runtime-Quelltextinventur.
- [blazor-rendering.md](blazor-rendering.md): Framework-Artefakte, ImportMap und LoadingBar.
- `test-results/static-inline-scan-repowide.json`: gruppierte maschinenlesbare Scan-Daten.
- `test-results/static-inline-scan-runtime.json`: ungekürzte Runtime-Scan-Daten.
