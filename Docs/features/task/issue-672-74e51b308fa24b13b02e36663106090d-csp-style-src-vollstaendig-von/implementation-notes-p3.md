# Implementation Notes — Teilauftrag Paket 3 (Dynamische Shared-Visuals und Fortschritt)

Stand: ungecommitteter Arbeitsstand auf dem Feature-Branch. Alle zwölf Paket-3-Dateien erzeugen
keine serverseitigen Inline-Styles mehr (`style\s*=` = 0 Treffer je Datei). Die Baseline wurde
gemäß Teilauftrag nicht angepasst (zentrale Hoheit); die tatsächlichen Zähler dieser Dateien
sind auf null gesunken.

## 1. Migration je Migrationsweg

### SVG-Präsentationsattribute
- `PortfolioBarLineChart.razor`, `PortfolioGroupedBarChart.razor`: `style="height:Xpx"` auf dem
  `<svg>` durch das SVG-Präsentationsattribut `height="@HeightPx"` ersetzt — wirkt bereits im
  Prerender identisch (keine CSS-Regel setzt height für diese SVGs).
- `DonutChart.razor`/`TimeSeriesTab.razor`: SVG-Segmente nutzten bereits Präsentationsattribute.

### Diskrete Klassen
- `DonutChart.razor`: Legend-Swatch von `style="background:var(--chart-N)"` auf die endlichen
  Palettenklassen `.fm-chart-bg-1..8`; Index >= 8 auf die neu ergänzte `.fm-chart-bg-muted`
  (app.SharedVisuals.css) — exakt die bisherige Fallback-Farbe.
- `MonthlyBudgetKpi.razor`: `cursor:pointer` und `margin-bottom:0` sind jetzt statische Klassen
  (`.budget-kpi.clickable`, `.budget-kpi-error`).
- `UploadStatus.razor`: alle statischen Inline-Styles (Margins, Track-/Fill-Optik, Header-Flex)
  als `.upload-status-*`-Klassen in `app.SharedVisuals.css` — mit Zwei-Klassen-Spezifität, damit
  sie wie zuvor das Inline-Style die generischen `.upload-progress`/`.error`-Margins schlagen.
- `Home.razor`: `.mass-import-actions` Basis-Flexlayout nach `app.Home.css` (die mobilen Regeln
  existierten dort bereits).
- Skeleton-Delays `AggregateBarChart.razor`: die zehn Stagger-Delays (i*0.06s) sind jetzt
  `nth-child(1..10)`-Regeln in `app.AggregateBarChart.css` — identische Delays, keine Klasseninflation.

### Heatmap — Entscheidung: diskrete Intensitätsstufen (keine Bridge)
`TimeSeriesTab.razor`: die kontinuierliche rgb()-Interpolation ist für die Bridge ungeeignet
(Bridge validiert nur Hex/Token, keine rgb()-Funktion — bewusst, weil CSS-Funktionssyntax nie
akzeptiert werden darf). Umsetzung gemäß Plan-Präferenz: fünf diskrete Stufen pro Vorzeichen
(`heat-pos-1..5`/`heat-neg-1..5` plus `heat-zero` für exakt 0). Stufe N trägt exakt die bisherige
Farbe der Intensität N/5, Skalenendpunkte (weiß, voll gesättigt) sind unverändert; die Quantisierung
(ceil(intensity*5)) ist die dokumentierte, bewusste visuelle Abweichung. Zellen ohne Wert rendern
weiterhin ohne Hintergrundklasse (transparent). Die Legende war bereits statischer CSS-Gradient.

### Bridge (data-fm-* + IFmCssVarsInterop.ApplyAsync in OnAfterRenderAsync)
- `AggregateBarChart.razor`: `--bar-color/--bar-neg/--axis` über `data-fm-positive-color`/
  `data-fm-negative-color`/`data-fm-color` am `.chart`-Element; Serien- und Legendenfarben über
  `data-fm-bar-color`; Balken- und Wrapper-Höhen über `data-fm-height-px`. Neu: `NormalizeHexColor`
  expandiert 3-stellige Hexfarben (`#c94`, `#b55` — real konfiguriert in HomeKpiGrid), weil die
  Bridge-Strengvalidierung nur `#rrggbb`/`#rrggbbaa` akzeptiert; ohne Expansion wären diese Farben
  verworfen worden (visueller Regressionsfix, keine Abweichung).
- `MonthlyBudgetKpi.razor`: Seitenbreiten `data-fm-width-percent`, Füllstände
  `data-fm-progress-percent` (bewusst getrennte Custom Properties, damit die Fill-Elemente die
  Side-Breite nicht erben), Marker-/Label-Positionen `data-fm-left-percent`. In die vorhandene
  OnAfterRenderAsync integriert (Apply vor allen Early-Returns).
- `MiniBarChart.razor`, `ReportKpiTile.razor`, `TimeSeriesTab.razor` (Jahresbalken),
  `PortfolioRiskCard.razor`, `BackgroundTaskStatusPanel.razor`, `UploadStatus.razor`,
  `Home.razor` (Upload-Fortschritt): Höhen/Breiten/Fortschritt über die registrierten Attribute.
  `UploadStatus`/`Home` übergeben das Fill-Element selbst als Root (die Bridge prüft die Wurzel
  als Kandidaten); `PortfolioRiskCard` erhielt ein unformatiertes Wrapper-div als stabile
  Element-Referenz (block-level, keine Layoutänderung).

### Keine Bridge-Erweiterung nötig
Die Scroll-Track-Mindestbreite des AggregateBarChart (ehemals `min-width:max(260px, N×28px)` inline)
wurde **statisch** gelöst statt die Registry zu erweitern: `.bars-scroll`-Modus erhält
`width: max-content; min-width: max(100%, 260px)` auf dem Track und nicht-schrumpfende Flex-Basis
(22px ≈ 28px abzüglich Gap) für Zellen und Labels. Siehe Abweichungen unten.

## 2. Dokumentierte Abweichungen / Prerender-Defaults

1. **Prerender vor Bridge-Lauf**: kontinuierliche Werte nutzen bis zum ersten ApplyAsync die
   var()-Fallbacks: Balkenhöhen/Fortschritte/Markerpositionen 0 (unsichtbar bzw. am linken Rand),
   Chart-Farben die hex-Defaults (#2d6cdf/#cc9944/#555 statt ggf. VM-Overrides), Legend-Swatches
   transparent. Betrifft nur das statische Prerender-HTML; die interaktive Surface ist nach dem
   ersten Render korrekt. Das ist die planmäßig akzeptierte Prerender-Default-Klasse.
2. **Scroll-Track-Dichte (AggregateBarChart)**: die statische Scroll-Mindestbreite richtet sich
   nach tatsächlichem Inhalt (Zellenbasis + Gaps + Labelbeitrag) statt der früheren N×28px-Formel;
   im Scrollfall sind Balken geringfügig weiter gespreizt. Nicht-Scroll-Layout (breiter Container)
   ist unverändert, Flex-Grow verteilt identisch. Kein Inventar-Whitespace-Problem.
3. **Marker-Clamping (MonthlyBudgetKpi)**: die Bridge clamped Prozentwerte auf 0–100. Extremwerte,
   bei denen Saldo-/Soll-Marker früher außerhalb des Balkens (negativ/>100%) positioniert wurden,
   rasten jetzt am Rand ein — vorher waren sie ohnehin unsichtbar/abgeschnitten (overflow:hidden).
4. **Heatmap-Quantisierung**: kontinuierlich → 5 Stufen/Vorzeichen (siehe oben).
5. **Kulturfix (PortfolioRiskCard)**: Gauge-Breiten werden invariant formatiert; das frühere
   Inline-Style erzeugte unter de-DE Komma-Dezimalen (`width:42,5%` — invalid). Gleiches galt
   potenziell für andere double-Werte; alle bridge-formatierten Werte sind invariant.
6. **Skeleton-Prerender-Höhen**: Compact-/Default-Fallbacks (100/180) sind per
   Fallback-Var-Kette hinterlegt; ein explizit gesetztes `BarsHeightPx` (z. B. 110 in HomeKpiGrid)
   gilt im Prerender erst nach Bridge-Lauf.

## 3. Vererbungsfallen (dokumentiert für Folgepakete)

`--fm-height-px` wird auf `.bars-wrapper` UND auf den Balken darin verwendet; ohne Schutz würde
ein Balken ohne eigenen Wert die Wrapper-Höhe erben. `.bar-row`/`.labels-row` (und analog
`.mini-bar-chart-row`/`.mini-bar-chart-bar-wrap`) setzen `--fm-height-px: initial`, was die
Vererbungskette unterbricht (guaranteed-invalid → var()-Fallback). Gleiche Technik bei
MiniBarChart. MonthlyBudgetKpi vermeidet das Problem durch getrennte Properties
(width-percent vs. progress-percent).

## 4. Tests

- Aktualisiert: `AggregateBarChartTests` (Legend-Swatch jetzt data-fm-bar-color),
  `AggregateBarChartTests_MobileScroll` (kein min-width-Inline mehr; Assert auf style-freien Track),
  `AggregateBarChartTests_SingleSeriesFromSplit` (data-fm-height-px statt style),
  `MiniBarChartTests_BarScaling` (parst data-fm-height-px).
- Neu: `TestHelpers/NoOpFmCssVarsInterop` — bUnit kann die Bridge nicht auswerten; Registrierung
  in allen betroffenen Komponententests inkl. transitiver Renderings (CardPage/ListPage/
  CardPageBackNavigation/PortfolioPerformanceCard/HomeKpiGrid/BackgroundTaskStatusPanel).
- Ergebnis: 245/245 Komponententests grün; RazorRootAbsolutePathTests, FmCssVarsInteropTests,
  MonthlyBudgetKpiViewModelTests grün.
- Verbleibende Fremd-Fehlschläge (andere Teilaufträge, nicht Paket 3):
  `CspInlineArtifactGuardTests` (3× — Paket-8-LoadingBar-Rename in financeManager.js/
  LoadingBar.razor und Paket-2-SavingsPlansListViewModel-Positive-Control) und
  `DataFmAttributes_AreAllRegistered` (`data-fm-loading-bar`, Paket 8).
- Fremd-Datei minimal repariert (blockierte sonst die Testkompilierung):
  `BudgetImpactPanelCspMigrationTests.cs` (Paket 7d) — nicht-existenter Typ `IRenderedFragment`
  durch generisches `IRenderedComponent<TComponent>` ersetzt plus fehlender XML-Doc-Kommentar.

