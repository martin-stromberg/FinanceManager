# Inventar: Blazor-Rendering, ImportMap, Circuit und Framework-Artefakte

Dieses Detailinventar trennt anwendungseigenes Markup von Framework-Artefakten. Quellen sind der Quelltext, ein Runtime-HTML-Probe unter `inventory/test-results/rendered-html/` sowie die Dekompilierung der eingesetzten Framework-/Paket-Assemblys. Es wurden keine Produktdateien verändert.

## 1. Root-HTML in `App.razor`

`FinanceManager.Web/Components/App.razor` erzeugt das vollständige HTML-Dokument:

- Dynamisches `<base href>` aus `Request.PathBase` (`App.razor:7`).
- `js/financeManager.js` wird bereits im Head als externes Script geladen (`App.razor:10`).
- Alle Anwendungs- und Theme-Stylesheets werden extern per `<link rel="stylesheet">` eingebunden (`App.razor:13-64`).
- Für Nicht-Hilfe-Routen rendert Zeile 72 `<ImportMap />` (`App.razor:70-73`).
- Für Nicht-Hilfe-Routen rendert der Body `LoadingBar` und `AuthRedirect` (`App.razor:78-82`).
- Für Nicht-Hilfe-Routen werden `auth.js`, `scroll.js` und `_framework/blazor.web.js` extern eingebunden (`App.razor:84-89`).
- Für Hilfe-Routen wird stattdessen `help/js/help-search.js` eingebunden (`App.razor:90-93`).
- Das Antiforgery-Token wird als `<meta name="fm-xsrf-token">` ausgegeben, nicht als Script (`App.razor:66-69`, Erzeugung `App.razor:152`).
- Die Hilfeerkennung entfernt Query/Fragment vor dem Vergleich (`App.razor:113-124`). Hilfe erhält bewusst keinen Circuit.

In der Anwendungsquelle gibt es in `App.razor` kein src-loses `<script>` und kein `<style>`-Element. Die Inline-Artefakte entstehen durch `<ImportMap />`, `LoadingBar` und Komponentenmarkup.

## 2. Gemessenes HTML der normalen Blazor-Surface

Der Runtime-Probe fragte `/login`, `/help` und `/missing-inventory-probe` jeweils mit Host-Environment Development und Production ab. Ablage: `inventory/test-results/rendered-html/`; maschinelle Auswertung: `rendered-html-analysis.json`. `/missing-inventory-probe` lieferte in beiden Environments nur einen bodyleeren 404-Response und ist daher **kein** Nachweis für den Produktiv-`/Error`-Exceptionhandler oder Reexecution; für diesen Pfad fehlt weiterhin eine werfende Probe-Route oder ein gezielter Integrationstest.

Für `/login` ergaben sich in beiden Environments:

| Artefakt | Befund |
|---|---|
| externe Scripts | `js/financeManager.js`, `auth.js`, `scroll.js`, `_framework/blazor.web.js` |
| Inline-Scripts | genau 1: `<script type="importmap">…</script>` |
| Importmap-Länge/Hash im Probe-Build | 990 Zeichen, `sha256-wGt449kxwOlLqfLZewKUKsEqxm+Hz0Zy253dS9qQyAg=` |
| `<style>`-Elemente | genau 1, LoadingBar-Media-Query |
| `style`-Attribute | 2: LoadingBar-CSS-Variablen und `margin-top:1.25rem;` aus `Login.razor` |
| HTML-Inline-Eventhandler | keine lowercase-`on*`-Attribute |
| Blazor-Kommentare | Prerender-Marker `<!--Blazor:{…}-->` und finaler `<!--Blazor-Server-Component-State:…-->` |
| Fehler-UI | `#blazor-error-ui` ist statisches Markup ohne sichtbare Inline-Handler |

Wichtig: Der Production-Wert im Probe bedeutet nur `ASPNETCORE_ENVIRONMENT=Production` im Testhost, nicht einen Release-Publish. Die Importmap kann sich mit Build-/Static-Asset-Fingerprints ändern; der Hash ist daher ein Befund dieses Builds, keine dauerhaft konstante Konfiguration.

Die Importmap im Probe enthält Mapping-Einträge für `_framework/blazor.server.js`, `_framework/blazor.web.js`, `auth.js`, `help/js/help-search.js`, `js/attachments.js`, `js/financeManager.js`, `js/profile.js`, `scroll.js` sowie HotReload-BrowserTools-Assets. Integrity-Einträge waren im Probe nicht enthalten.

## 3. ImportMap-Frameworkverhalten in ASP.NET Core 10

Die Anwendung targetiert `net10.0`; die relevante Shared-Framework-Assembly auf dem Inventarisierungsrechner ist `Microsoft.AspNetCore.Components.Web.dll`, Produktversion `10.0.15+8e0f8ed2312954727f8919d7d1c2f78b483b4ee7`.

Die Dekompilierung von `Microsoft.AspNetCore.Components.ImportMap` zeigt:

```csharp
[Parameter]
public ImportMapDefinition? ImportMapDefinition { get; set; }

[Parameter(CaptureUnmatchedValues = true)]
public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

private void RenderImportMap(RenderTreeBuilder builder)
{
    builder.OpenElement(0, "script");
    builder.AddAttribute(1, "type", "importmap");
    builder.AddMultipleAttributes(2, AdditionalAttributes);
    builder.AddMarkupContent(3, _computedImportMapDefinition.ToJson());
    builder.CloseElement();
}
```

Befunde:

1. `<ImportMap />` rendert zwingend ein Inline-`<script type="importmap">`; der JSON-Inhalt wird als Markup eingefügt.
2. Es gibt einen `AdditionalAttributes`-Capture-Unmatched-Parameter. Ein in `App.razor` geschriebenes zusätzliches Attribut wie `nonce="…"` wird daher technisch in das erzeugte Script-Element durchgereicht.
3. Es wurde kein eingebauter, automatisierter Nonce-Service oder eine CSP-spezifische API am `ImportMap`-Typ gefunden. Die Nonce müsste anwendungsseitig erzeugt, an das Component-Attribut übergeben und in denselben Response-Header geschrieben werden.
4. Ein CSP-Hash ist prinzipiell ebenfalls denkbar, weil der JSON-Inhalt je Build deterministisch wirkt. Er ist jedoch stark an exakte Whitespace-/Encoding- und Static-Asset-Fingerprint-Ausgabe gekoppelt und müsste bei jedem Framework-/Asset-Build neu abgeleitet werden.
5. Externe Importmaps sind keine gangbare Auslagerungsoption: Das HTML-Importmap-Format sieht Inline-`<script type="importmap">` vor; `src` ist für diesen Script-Typ nicht zulässig. Browser benötigen die Importmap außerdem vor dem ersten betroffenen Modulimport.

Daraus ergibt sich als vorläufiger Machbarkeitsbefund: **Eine noncebasierte Freigabe der Importmap ist in ASP.NET Core 10 prinzipiell möglich, aber nicht fertig eingebaut.** Die endgültige Entscheidung muss browserseitig gegen die finale Policy nachgewiesen werden.

Externe Webrecherche als Plausibilisierung: Die Importmap-Spezifikations-/Web-Platform-Tests decken explizit `nonce.html`, `nonce-failure.html`, `hash.html` und `hash-failure.html` ab; aktuelle Chromium-/Firefox-/Safari-Ergebnisse bestehen diese Tests. Das stützt die grundsätzliche Browsermachbarkeit von Nonce und Hash, ersetzt aber nicht den projektseigenen Matrixtest.

## 4. Nonce-Propagation durch Prerender, Circuit und Fehlerpfade

Der bestehende Renderpfad bietet zwei natürliche Zugriffspunkte auf denselben `HttpContext`:

- `App.razor` hat bereits einen Cascading Parameter `HttpContext` (`App.razor:105-106`).
- Die Security-Header-Middleware hat denselben `HttpContext` und schreibt die CSP in `Response.OnStarting` (`ProgramExtensions.cs:740-759`).

Damit ist ein kohärentes Nonce-Design denkbar:

1. Beim ersten Zugriff eine kryptografisch zufällige Nonce erzeugen und in `HttpContext.Items` speichern.
2. `App.razor` verwendet genau diesen Wert für `<ImportMap nonce="…">` und etwaige andere Inline-Scripts.
3. `Response.OnStarting` liest denselben Wert oder erzeugt ihn bei Bedarf einmalig und schreibt `'nonce-…'` in die CSP.
4. Bei `/Error`-Exception-Reexecution wird nicht erneut zufällig gewürfelt; der vorhandene `HttpContext.Items`-Wert wird wiederverwendet.

Noch offen / nicht als Implementierung nachgewiesen:

- Ob alle Prerender-/Circuit-Pfade garantiert denselben ursprünglichen `HttpContext` verwenden, insbesondere bei späten enhanced-navigation-/error-Szenarien.
- Ob eine responseabhängige Nonce mit Caching/Static-Asset-Optimierung kollidiert. Die HTML-Responses sind aktuell `no-store`, was das Risiko verringert.
- Ob Browser die Nonce an `<script type="importmap">` in der verbindlichen Matrix zuverlässig akzeptieren. Nach dem Importmap-/CSP-Modell unterliegen Importmaps `script-src`; dies muss trotzdem empirisch verifiziert werden.
- `UseStatusCodePagesWithReExecute` existiert nicht. Falls es später eingeführt wird, muss dasselbe `HttpContext.Items`-Verhalten erneut bewiesen werden.

## 5. LoadingBar aus `msTools.Web.Blazor`

Das Paket wird lokal als `external/msTools.Web.Blazor/msTools.Web.Blazor.1.0.0.nupkg` eingebunden und in `ProgramExtensions.cs:194-211` mit Farben, Höhe, Top-Werten, Breakpoint und Z-Index konfiguriert. Die Wartungsdoku beschreibt den separaten Upstream unter `Docs/maintenance/mstools-web-blazor-integration.md`.

Die Dekompilierung der Paket-Assembly zeigt für `LoadingBar.BuildRenderTree` sinngemäß:

```csharp
__builder.OpenElement(0, "div");
__builder.AddAttribute(1, "id", text);
__builder.AddAttribute(2, "class", value2);
__builder.AddAttribute(3, "style", value3);
...
__builder.CloseElement();
__builder.OpenElement(9, "style");
__builder.AddContent(11, "@media (max-width: ");
...
__builder.CloseElement();
```

`BuildStyle` erzeugt die Custom Properties:

```text
--mst-loading-bar-height:3px;
--mst-loading-bar-top:0;
--mst-loading-bar-mobile-top:54px;
--mst-loading-bar-z-index:1200
```

Das ist exakt im Probe-HTML sichtbar. Zusätzlich rendert die Komponente ein `<style b-w8317ziaus>` mit einer Media Query für den Mobile-Top-Wert.

Konsequenz: Selbst wenn alle eigenen Razor-Styles entfernt wären, bliebe die LoadingBar ein framework-/paketbedingter Inline-Style-Blocker für `style-src 'self'`. Da das Paket extern gepflegt wird, ist entweder ein Upstream-Fix/eine neue Paketversion oder ein Ersatz der Komponente erforderlich. Ein Nonce-Attribut am `<style>` ist mit der aktuellen Paket-API nicht ersichtlich; das `style`-Attribut am `<div>` ist durch CSP-Nonces ohnehin nicht freigebbar.

## 6. Client-Scripts und JS-Interop

Die vorhandenen Script-Assets sind extern:

| Datei | Rolle | CSP-relevante Befunde |
|---|---|---|
| `wwwroot/js/financeManager.js` | LoadingBar, Keepalive, Ribbon-Responsive-Logik, Navigation, Download-/Clipboard-Hilfen | schreibt CSSOM über `el.style.setProperty` und `el.style.*` (u. a. Zeilen 53, 305, 552-553); verwendet keine Inline-Eventattribute und kein `innerHTML` |
| `wwwroot/auth.js` | Login/Logout/Auth-Check per `fetch` | keine Style-/Markup-Injektion gefunden |
| `wwwroot/scroll.js` | Scroll-/Infinite-Scroll-Hilfen | keine Style-/Markup-Injektion gefunden; Datei ist nicht UTF-8-codiert, aber lesbar |
| `wwwroot/js/attachments.js` | Drag/Drop-Upload, Infinite Scroll | setzt Hintergrund-/Border-Farben direkt über `el.style` (`attachments.js:17-18`) |
| `wwwroot/js/profile.js` | kleines Profilmodul | keine Style-/Markup-Injektion gefunden |
| `wwwroot/help/js/help-search.js` | Hilfesuche | erzeugt DOM mit DOM-Methoden/`textContent`; gehört der strengen Hilfe-Surface an |

Dynamische Modulimporte per JS-Interop:

- `AttachmentsPanel.razor:185`: `JS.InvokeAsync<IJSObjectReference>("import", "./js/attachments.js")`
- `SetupProfileTab.razor:120`: `JS.InvokeAsync<IJSObjectReference>("import", "./js/profile.js")`
- `Register.razor:100`: `JS.InvokeAsync<IJSObjectReference>("import", "./js/profile.js")`

Diese Imports erklären die Anwendungseinträge in der Importmap. Der eigentliche Modulfetch ist same-origin und durch `script-src 'self'` abgedeckt; ohne verarbeitete Importmap schlägt die Auflösung der Specifier aber fehl.

## 7. Blazor-Prerender und Circuit

Das Probe-HTML zeigt:

- serverseitig gerenderte Komponentenmarker als HTML-Kommentare,
- einen abschließenden `Blazor-Server-Component-State`-Kommentar nach dem HTML-Dokument,
- externe `_framework/blazor.web.js`-Referenz,
- keine zusätzlichen src-losen Framework-Scripts.

Die eigentliche Circuit-Kommunikation erfolgt nach Laden von `blazor.web.js` über SignalR/WebSockets bzw. Fallbacks. Dafür ist `connect-src 'self' ws: wss:` bereits vorhanden. Dieser Teil erzeugt nach dem vorliegenden HTML-Befund keine Inline-Script-Anforderung.

Blazor-Eventattribute im Razor-Quelltext (`@onclick`, `@onchange`, `EventCallback`) sind keine HTML-Inline-Eventhandler im CSP-Sinn. Im gerenderten Markup können Framework-interne Attribute wie `__internal_stoppropagation_onclick` vorkommen; sie enthalten kein ausführbares JavaScript und werden nicht vom lowercase-HTML-Eventhandler-Scanner als `onclick="…"` gewertet. In den gespeicherten Design-HTML-Inventaren kommt `__internal_stoppropagation_onclick` 168-mal vor.

## 8. Repo-Werkzeuge mit Importmap-Injektion

Zwei Screenshot-Werkzeuge injizieren nachträglich eine eigene Inline-Importmap in Dokumente:

- `scripts/screenshots/lib/app-harness.js:101-118`
- `scripts/screenshots/mcp-granular-shots.js` (analog, Kommentar und Injektion um Zeilen 57-69)

Das ist kein produktiver Runtime-Pfad, aber projektweit relevant: Diese Werkzeuge würden unter einer strict CSP ohne gezielte Anpassung eine weitere Inline-Importmap erzeugen bzw. durch die Original-CSP blockiert werden. Gleichzeitig ist der Kommentar fachlich veraltet bzw. zumindest nicht mehr vollständig, weil die Anwendung inzwischen selbst eine Importmap rendert.

## 9. Vorläufige Einordnung

| Bereich | Inline-Script-Risiko | Inline-Style-Risiko | Inventarbewertung |
|---|---:|---:|---|
| `<ImportMap />` | hoch: zwingend Inline | n/a | noncebasiert prinzipiell machbar; kein fertiger Framework-Mechanismus |
| `blazor.web.js`/Circuit | niedrig: extern | niedrig | kein Inline-Script im Probe |
| LoadingBar-Paket | niedrig | hoch | `<style>` + `style`-Attribut; Upstream/Ersatz nötig |
| Anwendungsskripte | niedrig: extern | mittel | CSSOM-Schreibzugriffe sind nach CSP-Modell nicht dasselbe wie HTML-`style`-Attribute, müssen aber browserverifiziert werden |
| Fehlerseite `/Error` | keine eigenen Artefakte | keine eigenen Artefakte | erbt Root-Artefakte; Reexecution bei Nonce beachten |
| Screenshot-Werkzeuge | zusätzliche Importmap-Injektion | keine Hauptoberfläche | bei finaler Policy als Maintenance-Pfad anpassen oder dokumentieren |
