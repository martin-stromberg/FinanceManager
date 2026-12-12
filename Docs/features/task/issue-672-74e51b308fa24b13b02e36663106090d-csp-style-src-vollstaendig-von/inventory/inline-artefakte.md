# Inventur der Inline-Style-Arten

## 1. Scope und Methodik

Produktiver Primärscope: `FinanceManager.Web`, rekursiv, ohne `bin/` und `obj/`, Dateitypen `*.razor` und `*.cs`. Untersuchter Commit: `9bd4a1f805c889416bc9f700ceac7c9fbf463c61`.

Verwendete Basismuster:

```text
Style-Attribut/Texttreffer:  (?<![\w-])style\s*=        (case-insensitive)
RenderTree-Style:            AddAttribute\s*\(\s*[^,]+,\s*["']style["']
Style-Element:               <style\b                    (case-insensitive)
Script ohne src:             <script\b(?![^>]*\bsrc\s*=) (case-insensitive)
```

Zusätzlich wurden JavaScript-/CSSOM-Muster gesucht:

```text
\.style\s*\.                 direkte CSSOM-Eigenschaften
\.style\.setProperty\s*\(    Custom-Property-/Property-Setzen
\.style\.cssText\s*=         cssText
\.setAttribute\s*\(\s*["']style["']
\.insertRule\s*\(
```

Die semantische Bereinigung entfernt fünf eindeutig nicht HTML-relevante Rohtreffer (ein Kommentar, vier OpenXML-/Excel-Style-Begriffe). Die zeilenbezogene Bereinigung ist in [guard-und-baseline.md](guard-und-baseline.md) dokumentiert.

## 2. Mengengerüst nach Artefaktart

| Artefaktart | Aktueller Befund | Dateien/Orte |
|---|---:|---|
| semantisch bereinigte `style=`-Kandidaten | 825 | 66 Dateien unter `FinanceManager.Web` |
| davon quelltextlich literal/statisch | 748 | verteilt über die Baseline-Dateien |
| davon mit Razor-/String-Ausdruck | 77 | 28 Dateien |
| RenderTreeBuilder `AddAttribute(..., "style", ...)` | 8 | ausschließlich `Components/Pages/GenericCardPage.razor` |
| `AddMarkupContent` mit eingebettetem `style` | 1 Aufruf mit 2 `style`-Attributen | `GenericCardPage.razor:373` |
| `<style>`-Elemente in eigenen Razor-Dateien | 0 | produktiver `<style>`-Block stammt aus `msTools.Web.Blazor` |
| src-lose `<script>`-Elemente in eigenen Razor-Dateien | 0 | externe Scripte in `App.razor`; Importmap frameworkgerendert/genoncet |
| produktive JS-CSSOM-Schreibzugriffe | 8 lexikalische Zugriffe | `wwwroot/js/attachments.js` 4, `wwwroot/js/financeManager.js` 4 |
| CSSOM `cssText` / `setAttribute('style')` / `insertRule` | 0 | Produktivscan ohne Treffer |
| HTML-Inline-Eventhandler nach Guard-Muster | 0 | Blazor-`@onclick`/PascalCase-Parameter sind keine HTML-Handler |

Die Summe serverseitig inline-style-erzeugender Kandidaten beträgt **833** (825 `style=` plus 8 RenderTree). Sie ist nicht deckungsgleich mit der rohen Ratchet-Zahl 838; die Differenz erklärt sich aus fünf Fehltritten und der getrennten RenderTree-Zählung.

## 3. Razor-`style=`-Attribute

Die 825 bereinigten `style=`-Kandidaten bestehen überwiegend aus:

- Tabellenformatierung (`text-align`, `width`, `white-space`, `padding`),
- Layout- und Panelstrukturen (`display:flex`, `gap`, `margin`, `border`, `border-radius`),
- Dialog-/Overlaygrößen,
- Symbol- und SVG-Abmessungen,
- Zustands-/Muted-Darstellung,
- Diagramm-/KPI-Geometrie und Farben.

Quelltextheuristik:

- **748 literal/statisch:** kein `@` im unmittelbar extrahierten Attributwert.
- **77 Razor-/String-Ausdruck:** mindestens ein `@` bzw. interpolierter String im unmittelbaren Attributwert.

Die Heuristik ist nicht gleichbedeutend mit semantischer Dynamik. Beispiele: `Ribbon.razor` nutzt `@FileOverlayInputStyle`, dessen Wert eine Konstante ist; umgekehrt kann ein konstant wirkender Hilfsstring erst zur Laufzeit aus endlichen Zuständen ausgewählt werden.

## 4. Gruppierung der 77 ausdrucksbehafteten Vorkommen

| Gruppe | Anzahl | Bedeutung |
|---|---:|---|
| kontinuierlich dynamisch | 38 | freie Prozent-, Pixel-, Positions-, Farb- oder Gradientenwerte |
| diskret dynamisch | 30 | boolesche Zustände, Enum-/Statusfarben, endliche Paletten oder 50/100-%-Varianten |
| schein-dynamische Konstanten | 5 | über `@` referenzierte Konstanten, faktisch statische Werte |
| nicht eindeutig/config-getrieben | 4 | frei vom Aufrufer/ViewModel gelieferte CSS-Längen; ohne Aufruferanalyse nicht eindeutig |
| Gesamt | 77 |  |

Verteilung der kontinuierlich dynamischen Vorkommen:

| Datei | Anzahl | Typische Werte |
|---|---:|---|
| `Components/Shared/AggregateBarChart.razor` | 8 | Serienfarben, Diagrammhöhen, Mindestbreite, Skeleton-Delay |
| `Components/Shared/MonthlyBudgetKpi.razor` | 8 | Prozentbreiten, Markerpositionen, Labelpositionen |
| `Components/Pages/Portfolio/PortfolioRiskCard.razor` | 4 | Gauge-Breiten aus Risikometriken |
| `Components/Shared/ReportKpiTile.razor` | 4 | positive/negative Balkenhöhen |
| `Components/Pages/ReportDashboard.razor` | 3 | Balkenhöhe, Allokationsbreite, Pie-Gradient |
| `Components/Shared/MiniBarChart.razor` | 3 | Diagramm- und Balkenhöhen |
| `Components/BackgroundTaskStatusPanel.razor` | 2 | Fortschrittsbreiten |
| `Components/Pages/Securities/TimeSeriesTab.razor` | 2 | Jahresbalkenhöhe, Heatmap-Farbe |
| `Components/Pages/Home.razor` | 1 | Upload-Prozentbreite |
| `Components/Shared/PortfolioBarLineChart.razor` | 1 | Diagrammhöhe |
| `Components/Shared/PortfolioGroupedBarChart.razor` | 1 | Diagrammhöhe |
| `Components/Shared/UploadStatus.razor` | 1 | Upload-Prozentbreite |

Verteilung der diskret dynamischen Vorkommen:

| Datei | Anzahl | Typische Zustände |
|---|---:|---|
| `Components/Shared/McpAccessCreateWizard.razor` | 4 | Wizard-Schritt aktiv/inaktiv, Auswahlzustand |
| `Components/Shared/McpApprovalsPanel.razor` | 4 | History-Modus, Statusfarbe, Restlaufzeit-Warnung |
| `Components/Shared/CardInfoBoxes.razor` | 3 | Positive/Negative/neutrale Tonwerte |
| `Components/Shared/McpAuditPanel.razor` | 3 | Filter aktiv, Kategorie-/Ergebnisfarbe |
| `Components/Shared/Ribbon.razor` | 3 | Dateiaktion ja/nein mit konstantem Containerstil |
| `Components/Shared/McpRightsEditor.razor` | 2 | entfernt/aktiv, bekannter/unbekannter Filterwert |
| `Shared/QuickEdit/QuickEditTable.razor` | 2 |Muted-Row, Budget-Severity |
| `Components/Layout/MainLayout.razor` | 1 | Full-Width ja/nein |
| `Components/Pages/GenericCardPage.razor` | 1 | ein Feld vs. zwei Felder (100/50 %) |
| `Components/Pages/GenericListPage.razor` | 1 |Muted-Row |
| `Components/Pages/ReportDashboard.razor` | 1 | endliche Pie-Farbpalette |
| `Components/Shared/DonutChart.razor` | 1 | endliche Farbpalette |
| `Components/Shared/McpAccessExtrasPanel.razor` | 1 | Ergebnis erfolgreich/nicht erfolgreich |
| `Components/Shared/MonthlyBudgetKpi.razor` | 1 | EditMode/Cursor |
| `Components/Statements/BudgetImpactSummaryPanel.razor` | 1 | Budget-Hinweistyp |
| `Components/Statements/BudgetImpactValidationPanel.razor` | 1 | Budget-Hinweistyp |

Schein-dynamische Konstanten:

- `CardInfoBoxes.razor:83`, `94`, `105` — `@MenuItemStyle`
- `Ribbon.razor:347`, `355` — `@FileOverlayInputStyle`

Nicht eindeutig/config-getriebene Breiten:

- `GenericListPage.razor:45` — `col.Width` in Spaltenkopf
- `GenericListPage.razor:68` — `col.Width` plusMuted-Zustand in Zelle
- `ListPage.razor:63` — `OverlayMaxWidth` aus Overlay-Parametern, Fallback `90vH`
- `OverlayHost.razor:11` — `OverlayMaxWidth` aus Overlay-Parametern, Fallback `90vH`

## 5. RenderTreeBuilder-Styles

Alle acht produktiven RenderTree-Styles liegen in `FinanceManager.Web/Components/Pages/GenericCardPage.razor` und sind literal/statisch:

| Zeile | Zweck im Kontext | Wertauszug |
|---:|---|---|
| 188 | Symbolbild | `width:36px;height:36px;object-fit:contain;...` |
| 303 | Dropdown-/Input-Container | `position:relative;display:inline-block;width:100%;` |
| 318 | absolut positionierte Aktion im Input | `position:absolute;right:0;top:0;height:100%;` |
| 330 | Dropdown-Vorschlagsliste | `position:absolute;left:0;right:0;z-index:20;...max-height:200px;overflow:auto;...` |
| 336 | Dropdown-Eintrag | `padding:.3rem .5rem;cursor:pointer;` |
| 360 | Symbolcontainer | `display:flex;align-items:center;gap:.5rem;` |
| 362 | Symbolrahmen | `width:36px;height:36px;border:1px solid ...` |
| 368 | Vorschaubild | `max-width:100%;max-height:100%;display:block;` |

Diese acht sind nicht in den 825 `style=`-Treffern enthalten, sondern werden durch die zweite Ratchet-Regex erfasst.

## 6. `AddMarkupContent` und String-/Export-Markup

`AddMarkupContent` kommt aktuell sechsmal im Produktivscope vor:

- `GenericCardPage.razor:322` — SVG-`<use>` ohne `style`
- `GenericCardPage.razor:373` — ein HTML-Literal mit zwei `style`-Attributen:
  - äußerer Platzhalter-`div`: `width:100%;height:100%;display:flex;align-items:center;justify-content:center;color:var(--muted);`
  - inneres SVG: `width:18px;height:18px;opacity:.6;`
- `HomeKpiGrid.razor:451`, `473`, `495`, `517` — SVG-`<use>` ohne `style`

Weitere relevante String-/Markup-Befunde:

- `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlansListViewModel.cs:293` enthält ein SVG-Template mit `style='vertical-align:middle;'` und ist deshalb ein produktiver String-Markup-Kandidat.
- `GenericListPage.razor` rendert bei `AllowHtml` `(MarkupString)txt` (u. a. Zeilen 76, 158, 205, 254). Ob resultierende Strings `style` enthalten, ist daten-/providerabhängig und statisch nicht abschließend entscheidbar.
- `Ribbon.razor:336` und `352` rendern `item.IconSvg` als `MarkupString`. Die gesichteten Icon-Strings verwenden Sprite-`<use>`-Verweise; eine vollständige inhaltliche Garantie ergibt sich daraus nicht.
- Mehrere Chart-Komponenten erzeugen SVG-Text-/Circle-Fragmente als `MarkupString` (z. B. `BudgetLineChart.razor`, `BenchmarkTab.razor`, `CashflowTab.razor`, `TimeSeriesTab.razor`, `PortfolioBarLineChart.razor`, `PortfolioGroupedBarChart.razor`). In den gefundenen Fragmenten wurden keine `style=`-Literale festgestellt; SVG-Präsentationsattribute wie `fill` sind keine HTML-`style`-Attribute.
- `BudgetReportExportService.cs` enthält vier Rohtreffer, aber sie betreffen OpenXML-Spreadsheet-Styles und kein HTML/CSS.

## 7. `<style>`-Elemente

Eigene produktive `.razor`-Dateien enthalten kein `<style>`. Der Guard lehnt sie bereits ab. Das produktiv sichtbare `<style>`-Element der LoadingBar wird durch die externe Paketkomponente `msTools.Web.Blazor.LoadingBar` erzeugt; Details in [loadingbar.md](loadingbar.md).

Im Reposcan außerhalb der Produktiv-App gibt es Design-/Tooling-`<style>`-Blöcke in `scripts/stitch/rework-proposals.py`; sie erzeugen Vorschlags-/Bewertungs-HTML und sind kein produktives App-Markup.

## 8. JavaScript/CSSOM-Nutzung

Produktive lexikalische Schreibzugriffe:

| Datei:Zeile | Zugriffe | Zweck |
|---|---:|---|
| `FinanceManager.Web/wwwroot/js/attachments.js:17` | 2 | Drag-over-Highlight: `background`, `borderColor` |
| `FinanceManager.Web/wwwroot/js/attachments.js:18` | 2 | Entfernen des Highlights durch neue feste Werte |
| `FinanceManager.Web/wwwroot/js/financeManager.js:53` | 1 | LoadingBar-Farbe per `style.setProperty('--mst-loading-bar-color', randomColor(el))` |
| `FinanceManager.Web/wwwroot/js/financeManager.js:305` | 1 | temporärer Download-Link `display:none` |
| `FinanceManager.Web/wwwroot/js/financeManager.js:552` | 1 | Clipboard-Fallback-Textarea `position:absolute` |
| `FinanceManager.Web/wwwroot/js/financeManager.js:553` | 1 | Clipboard-Fallback-Textarea `left:-9999px` |

Damit gibt es 8 produktive lexikalische Zugriffe in 4 Zeilen bzw. 2 Dateien. Die alte #653-Inventur zählte zeilen-/artefaktbezogen 6; die aktuelle lexikalische Zählung ist präziser, weil die beiden Highlight-Zeilen in `attachments.js` jeweils zwei Eigenschaften schreiben.

Keine Treffer im Produktivscope für:

- `style.cssText = ...`
- `setAttribute('style', ...)`
- CSSStyleSheet `insertRule(...)`

Zusätzlich enthält das Screenshot-/Verifikationswerkzeug `scripts/screenshots/fm-verify-iter5.js` zwei Test-/Diagnosezugriffe auf `.style.maxWidth` (Zeilen 91, 133), die kein produktives App-Verhalten sind.

## 9. Paket-/Drittkomponenten

`msTools.Web.Blazor` ist die einzige identifizierte externe Blazor-UI-Komponente mit produktivem Inline-Style-Verhalten. Andere Web-Pakete sind keine UI-Komponentenpakete oder rendern kein erkennbares Blazor-Markup. Die Paketanalyse steht in [loadingbar.md](loadingbar.md).

## 10. Nicht eindeutig klassifizierbare oder gesondert zu prüfende Vorkommen

- Vier config-getriebene CSS-Längen: `GenericListPage.razor:45`, `GenericListPage.razor:68`, `ListPage.razor:63`, `OverlayHost.razor:11`.
- `(MarkupString)txt` bei `AllowHtml` in `GenericListPage.razor` ist datenabhängig.
- Icon- und SVG-`MarkupString`-Quellen sind zwar aktuell ohne `style`, aber nicht durch den Ratchet inhaltlich semantisch validiert.
- Der Ratchet erfasst die LoadingBar nicht, weil sie kompiliertes Paketmarkup ist.
