# Plan-Check: `style-src 'unsafe-inline'` vollständig entfernen (Issue #672)

**Status: Plan lückenhaft**

Geprüft: `plan.md` gegen `requirement.md`, `inventory.md`, alle Detaildokumente unter `inventory/` sowie den tatsächlichen Repository-Stand (Branch-Commit `9bd4a1f8`, Baseline `csp-inline-style-baseline.json`, `FinanceManager.Web/Services/SecurityHeadersPolicy.cs`, `financeManager.js`, `MainLayout.razor`, Testprojekte).

---

## 1. Was der Plan zutreffend und vollständig abdeckt

- **Dateiabdeckung vollständig:** Alle 67 Baseline-Dateien sind den Paketen 0–7 zugeordnet; die Summen stimmen exakt (Pakete 72+47+145+317+97+156 = 834 plus 4 OpenXML-Fehltreffer in `BudgetReportExportService.cs` = 838 rohe Baseline-Treffer). Keine fehlenden Dateien oder Cluster.
- **Cluster, RenderTreeBuilder- und `AddMarkupContent`-Sonderbehandlung** (`GenericCardPage.razor`) sind wie gefordert explizit adressiert.
- **Browsermatrix:** Die Anforderungssorge ist gegenstandslos — die Drei-Engine-Matrix (Chromium/Edge, Firefox, WebKit) existiert bereits aus #653 (`PlaywrightBrowserEngine.cs`, `PlaywrightWebAppFixture.cs`); der Plan baut korrekt darauf auf.
- **CSSOM-Sicherheitsarchitektur** ist grundsätzlich solide: Whitelist-Registry, keine `cssText`, keine Selektoren/Regelstrings, numerisches Clamping, Hex-Validierung, kein `url()`/`expression()`. Die Bridge führt keine neue CSP-Umgehung ein, weil (a) CSSOM-Schreibzugriffe von `style-src` nicht erfasst werden und (b) ein HTML-Injektionsangreifer ohne Scriptausführung über `data-fm-*` nur geclamppte Zahlen/validierte Farben in statisch definierten Konsumstellen erreichen kann — keine Exfiltrationsprimitive.
- **Grundsatzentscheidungen** (kein `style-src-attr`, keine Hashes, kein Report-Only-Alibi, Policy-Änderung zuletzt) entsprechen der Anforderung.

## 2. Festgestellte Lücken und Fehler

### 2.1 LoadingBar: zentrale Verhaltens- und Integrationsaspekte fehlen (schwer)

1. **`LoadingBarService` wird im Plan komplett unterschlagen.** Das Paket stellt nicht nur die Komponente, sondern auch den injizierten Service: `@inject LoadingBarService` in `MainLayout.razor:5` mit `StartAsync()`/`StopAsync()` (`MainLayout.razor:170,228`). Weitere Nutzungen in `BudgetReport.razor`, `ListPage.razor`, `Ribbon.razor` und mehreren `Extensions/*.cs` (`CoreServicesExtensions.cs` u. a.). Eine „lokale Ersatzkomponente" allein ersetzt nicht die Service-API und deren JS-Interop-Vertrag. **Korrektur:** Paket 8 muss die Reimplementierung des Service inklusive seiner öffentlichen API (Start/Stop, ggf. Events), der DI-Registrierung und aller Aufrufstellen explizit enthalten.
2. **Falsche Verhaltenscharakterisierung:** Der Plan behauptet (§6 Punkt 4), der Fortschritt sei „kontinuierlich" und werde über `--fm-progress-percent` gesetzt. Tatsächlich ist die LoadingBar eine **indeterminierte CSS-Keyframe-Animation**, die klassengesteuert ist: `financeManager.js` toggelt `is-visible`/`is-running` und nutzt einen Reflow-Trick (`restartAnimation`, Zeile 43-46). Es wird nie ein Prozentwert geschrieben. Die CSSOM-Bridge ist hier gar nicht nötig. **Korrektur:** Verhalten korrekt beschreiben; Fortschrittsmechanismus aus dem Plan streichen oder begründen.
3. **Verhaltenskontrakt unvollständig:** Für „behält bestehendes Verhalten" (Anforderung 6.3) fehlen: Zufallsfarbe pro Ladevorgang aus der `data-loading-colors`-Palette inkl. `crypto.getRandomValues`-Pfad (`financeManager.js:21-45`), der Sequenzzähler (`dataset.sequence`), die Klick-/Navigationsverfolgung (`handleClick`/`shouldTrackLink`-Logik, die die Bar bei internen Navigationen startet) sowie Mobile-Top-54px-Media-Query als externe CSS-Regel. **Korrektur:** Diese Punkte als verbindliche Verhaltensliste in Paket 8 aufnehmen und in den Tests spiegeln.

### 2.2 Visuelle Baselines sind falsch sequenziert (schwer)

Anforderung 7.7 verlangt Referenz-Screenshots **vor** der Migration. Der Plan terminiert sämtliche Screenshot-/Evidence-Arbeiten in **Paket 9 — nach Abschluss der Migrationspakete 2–8**. §12.1 behauptet zwar „vor der Migration bzw. zu Beginn", aber kein Paket implementiert das. Nach Migration ist der Vorher-Zustand nicht mehr reproduzierbar. **Korrektur:** Eigenen Schritt in Paket 0/1: Referenz-Screenshots und `measurements.json` für alle in §12.1 genannten Routen **vor** jeder Produktivmigration erzeugen und ablegen (auch wenn `csp-visual-evidence.js` aktuell nur Login/Home abdeckt — die Erweiterung muss vorgezogen werden).

### 2.3 Interner Widerspruch: `[style]`-DOM-Assertion vs. CSSOM-Bridge (mittel)

§12.3 verlangt als E2E-Nachweis `document.querySelectorAll('[style]').length === 0` auf zentralen Testseiten. `element.style.setProperty('--fm-…', …)` **materialisiert sich jedoch als `style`-Attribut im Live-DOM** — das gilt für jedes Bridge-Element (Fortschrittsbalken, Diagramme) und zusätzlich für die beibehaltene LoadingBar-Farbsetzung (`financeManager.js:53`). Die Assertion würde auf genau den migrierten Seiten fehlschlagen. **Korrektur:** Assertion neu definieren, z. B. (a) Prüfung des serverseitig gerenderten Response-HTML statt des Live-DOM oder (b) Live-DOM-Assertion, die nur nicht-whitelisted Deklarationen ablehnt (keine `style`-Attribute außer solchen, die ausschließlich `--fm-*`/`--mst-loading-bar-color` enthalten). Außerdem ist zu klären, wie diese DOM-`style`-Attribute zum Akzeptanzkriterium „keine Inline-`style`-Attribute" stehen: zulässig ist das nur, weil das Kriterium serverseitig gerendertes Markup betrifft — das sollte der Plan explizit festhalten, um Review-Missverständnisse zu vermeiden.

### 2.4 Prerender-/Timingverhalten der Bridge nicht betrachtet (mittel)

Seiten rendern mit `@rendermode InteractiveServer` inklusive Prerendering. `data-fm-*`-Werte werden erst nach interaktivem JS-Start via `OnAfterRenderAsync` angewendet. Konsequenz: Im prerendered HTML (und bei ausbleibendem JS) zeigen Balken, Gauges und Fortschritte die CSS-Defaults (`0`), während heute Inline-Styles sofort korrekt rendern — sichtbarer Flash/Layoutsprung und ein Unterschied im No-JS-/Reconnect-Fall. Der Plan diskutiert das nicht. **Korrektur:** Bewusst entscheiden und dokumentieren: SVG-Präsentationsattribute (brauchen kein JS) konsequent vorziehen, wo immer möglich; für Restfälle den Initialzustand als bewusst bereinigte Abweichung nach Anforderung 6.4 dokumentieren oder das Aufblitzen durch geeignete Defaults minimieren. E2E-Geometrie-Assertions müssen den Zustand **nach** Bridge-Lauf prüfen (Wartebedingung definieren).

### 2.5 WebKit/CSSOM-Grundannahme ohne expliziten Verifikationsschritt (mittel)

Die gesamte Architektur für kontinuierliche Werte ruht auf der Annahme, dass `element.style.setProperty` in Chromium, Firefox **und WebKit** von `style-src` unberührt bleibt. Die Inventur selbst markiert das als „recherchiert, aber browserseitig nachzuweisen"; die Anforderung (§9) listet es als offenen Entscheidungsbedarf. Der Plan setzt die Bridge in Paket 1 voll ein, ohne einen expliziten Go/No-Go-Spike. **Korrektur:** In Paket 0 oder am Anfang von Paket 1 einen minimalen Verifikationstest über alle drei Engines festlegen (CSP ohne `unsafe-inline` auf einer Testseite, `setProperty` auf Custom Property, computed style prüfen) samt dokumentierter Fallback-Strategie (SVG-Attribute/Server-Klassen), falls WebKit abweicht.

### 2.6 E2E-Mindestumfang deckt die Anforderung nicht vollständig ab (mittel)

Anforderung 6.5/Akzeptanzkriterien verlangen Nachweise für Login/**Logout**, Navigation, Listen/Detail, Quick-Edit, **Ribbon-Aktionen**, Upload/**Download**, **Setup/Import**, Bericht/Chart, LoadingBar. Die E2E-Liste in §11.4 enthält weder Logout, noch Ribbon-Aktionen, noch Download/Clipboard, noch Setup/Import (Backup/Restore). **Korrektur:** Diese vier Lücken explizit in §11.4 und Paket 9 aufnehmen (Ribbon: mindestens eine kategorisierte Gruppenaktion auf einer Detailseite; Download/Clipboard: `financeManager.js`-Pfade; Setup/Import: Backup-Import-Flow).

### 2.7 Guard-Präzisierung für `.cs`-Dateien ist unterbestimmt (mittel)

Paket 0 will `.cs`-Dateien nur noch prüfen, „wenn sie tatsächlich HTML-/SVG-/Razor-Markup erzeugen". Das ist heuristisch kaum machbar und gefährlich: `SavingsPlansListViewModel.cs` ist selbst ein `.cs`-Fall mit produktivem SVG-`style` — eine falsche Klassifikationsregel würde genau solche echten Vorkommen künftig unsichtbar machen. Auch der OpenXML-Objektinitialisierer `{ Style = BorderStyleValues.Thin }` ist nicht umbenennbar, eine reine Refactoring-Lösung scheidet teilweise aus. **Korrektur:** Keine heuristische Kontextunterscheidung. Stattdessen: explizite, dokumentierte Ausnahmeliste mit exakter Zeilen-/Inhaltsangabe (z. B. Hash der Zeile) ausschließlich für die vier identifizierten OpenXML-Zeilen, plus Test, der bei jeder weiteren Abweichung fehlschlägt. Alternativ: Zählweise so präzisieren, dass nur browserrelevante Kontexte (Razor-Attribute, HTML-/SVG-String-Literale) matchen — dann aber mit positivem und negativem Mustertest inklusive `SavingsPlansListViewModel.cs` als Positive-Control.

### 2.8 Kleinere Mängel

1. **Falscher Pfad:** §1.1 nennt `FinanceManager.Web/Infrastructure/SecurityHeadersPolicy.cs` — tatsächlich liegt die Datei unter `FinanceManager.Web/Services/SecurityHeadersPolicy.cs` (verifiziert, `Infrastructure/`-Pfad existiert nicht).
2. **Width-Token-Fallback:** §5.9 lässt unbekannte Breiten auf Auto-Breite zurückfallen — eine bewusste Verhaltensänderung für Aufrufer mit Nicht-Token-Werten (`col.Width`, `OverlayMaxWidth` sind laut Inventur frei konfigurierbar, u. a. Fallback `90vH`). Die Anforderung verlangt, solche bereinigten Unterschiede einzeln zu dokumentieren; der Plan führt sie nicht in der Abweichungsliste. **Korrektur:** Inventar der tatsächlichen Aufruferwerte als verbindliche Teilaufgabe, Ergebnis in der Abweichungsdokumentation.
3. **Dokumentationsziel unscharf:** §13.1 schreibt „Security-/CSP-Dokumentation unter `Docs/`, falls vorhanden" — die Datei existiert längst konkret: `Docs/maintenance/security-csp-inline-decision.md` (und zusätzlich `Docs/maintenance/mstools-web-blazor-integration.md`). Benennen statt „falls vorhanden".
4. **Hinweis ohne Umsetzungsort:** Die verbindliche Obergrenze der Chart-Palettenklassen („in einem Unit-Test festzulegen", §5.2) ist keinem Paket zugeordnet. Paket 1 ergänzen.

## 3. Positiv festgehaltene Punkte (kein Korrekturbedarf)

- Die verbleibenden produktiven CSSOM-Schreibzugriffe (`financeManager.js:53,305,552-553`, `attachments.js:17-18`) sind per se CSP-unbedenklich; ihre Migration auf Klassen/`hidden` ist Konsistenz, nicht CSP-Zwang — der Plan behandelt das implizit richtig (§2.5 „bleiben nachweislich CSP-sicher").
- Keine Verwendung von `Virtualize` im Produktivcode — kein Framework-Inline-Style-Blocker.
- Keine `<style>`-Elemente und keine src-losen Scripts in eigenen Razor-Dateien; Hilfe-Surface bereits strict.
- Die Baseline-Arithmetik des Plans ist exakt nachvollziehbar.

## 4. Korrekturübersicht (priorisiert)

| # | Korrektur | Wo |
|---|---|---|
| 1 | `LoadingBarService`-Reimplementierung (API, DI, alle Aufrufstellen) + korrekter indeterminierter Animationsmechanismus + vollständiger Verhaltenskontrakt (Zufallsfarbe, Palette, Sequenz, Klicktracking) | Paket 8 / §6 |
| 2 | Referenz-Screenshots/-Messungen vor jeder Migration als eigenen Schritt in Paket 0/1 verankern | Paket 0/1, §12.1 |
| 3 | `[style]`-DOM-Assertion neu definieren (Response-HTML oder Whitelist-Filter) und Verhältnis zum Akzeptanzkriterium klären | §12.3 |
| 4 | Prerender-/Timingverhalten der Bridge entscheiden, SVG-Präferenz begründen, Wartebedingung für Geometrie-Assertions definieren | §5.4, §12.2 |
| 5 | Drei-Engine-CSSOM-Verifikation als Go/No-Go-Spike mit Fallback-Strategie | Paket 0/1 |
| 6 | Logout, Ribbon-Aktionen, Download, Setup/Import in E2E-Mindestumfang aufnehmen | §11.4, Paket 9 |
| 7 | Guard-Präzisierung durch explizite zeilenbezogene Ausnahmeliste statt Heuristik ersetzen; `SavingsPlansListViewModel.cs` als Positive-Control | Paket 0, §7.1 |
| 8 | Pfadkorrektur `Services/SecurityHeadersPolicy.cs`; Width-Token-Abweichungsdoku; konkrete Doc-Dateien benennen; Paletten-Obergrenzen-Test Paket 1 zuordnen | §1.1, §5.9, §13.1, Paket 1 |

Erst nach Umsetzung dieser Korrekturen, insbesondere 1–3, ist der Plan als vollständig und umsetzbar zu betrachten.
