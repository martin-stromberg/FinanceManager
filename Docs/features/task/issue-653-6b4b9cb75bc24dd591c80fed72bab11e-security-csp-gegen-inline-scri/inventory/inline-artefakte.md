# Inventar der Inline- und clientseitigen Render-Artefakte der Webanwendung

Statische Quelltext-Inventarisierung unter `FinanceManager.Web` ohne `bin/` und `obj/`. Die Klassifikation ist quelltextbasiert: „literal/statisch“ bedeutet ein im Quelltext feststehendes Attribut, „Razor-Ausdruck“ kann statische oder laufzeitdynamische Werte enthalten und ist deshalb nicht automatisch als laufzeitdynamisch bewertet. Programmgesteuerte Blazor-`EventCallback`-Attribute werden nicht als HTML-Inline-Eventhandler gewertet, weil sie nicht als ausführbares `onclick="..."`-Literal ausgegeben werden.


## Analytische Einordnung der Rohdaten

### Gesamtbefund der produktiven Webanwendung

Der aktuelle Scan erfasst **845 Artefakte in 68 Dateien** unter `FinanceManager.Web` (ohne `bin/` und `obj/`):

| Artefakt | Anzahl | Einordnung |
|---|---:|---|
| `style`-Attribute in Razor/HTML-Markup | 825 | größter Blocker für `style-src 'self'`; davon 748 literal/statisch und 77 mit Razor-Ausdruck bzw. gemischt |
| programmgesteuerte `RenderTreeBuilder`-`style`-Attribute | 8 | alle in `Components/Pages/GenericCardPage.razor`, alle literal/statisch |
| `AddMarkupContent` mit eingebettetem `style` | 1 | `GenericCardPage.razor:373`; erzeugt zusätzlich ein `<svg style=…>` im gleichen Literal |
| `<script>`-Elemente in Anwendungsquellen | 5 | alle in `App.razor` und alle extern per `src`; kein anwendungseigenes src-loses Script-Element |
| JavaScript-CSSOM-/style-Schreibzugriffe | 6 | `attachments.js` (2) und `financeManager.js` (4); keine HTML-`style`-Attribute im Server-Markup, aber browserseitig relevant |
| `<style>`-Elemente in `FinanceManager.Web/Components` | 0 | die im gerenderten HTML sichtbare LoadingBar-`<style>` stammt aus dem externen `msTools.Web.Blazor`-Paket, nicht aus eigenem Razor-Quelltext |
| lowercase-HTML-Inline-Eventhandler `on…="…"` | 0 | Blazor-`@onclick`/`EventCallback`-Attribute sind keine ausführbaren HTML-Inline-Handler |

### Statische und dynamische Style-Attribute

Die Trennung ist quelltextbasiert und bewusst konservativ:

- **literal/statisch (748):** feststehende Werte wie `display:none;`, Tabellen-Ausrichtungen, Abstände, Breiten, Panel-Layouts, SVG-Größen und File-Overlay-Positionierung. Diese sind grundsätzlich in externe CSS-Klassen oder komponentenbezogene Styles überführbar.
- **Razor-Ausdruck / dynamisch oder gemischt (77):** Ausdrücke wie `width:@pct%`, `height:@(h)px`, `left:@…%`, Farben, Markerpositionen und bedingte Styles. Nicht jeder Ausdruck ist semantisch dynamisch: Beispiele wie `Ribbon.razor` (`@FileOverlayInputStyle`) oder `CardInfoBoxes.razor` (`@MenuItemStyle`) verweisen auf Konstanten und sind bei manueller Sichtung statisch auslagerbar. Umgekehrt können einzelne gemischte Ausdrücke durch abgebrochene Razor-Quotes im Scan verkürzt sein; die Zeilenangabe bleibt aber korrekt.

Häufige dynamische Cluster:

- Diagramme/KPIs: `AggregateBarChart.razor` (8), `MiniBarChart.razor` (3), `MonthlyBudgetKpi.razor` (9), `PortfolioBarLineChart.razor`, `PortfolioGroupedBarChart.razor`, `DonutChart.razor`, `ReportKpiTile.razor` — Höhen, Breiten, Farben, Marker- und Labelpositionen.
- Dashboard-/Berichtsmodelle: `ReportDashboard.razor` (4), `PortfolioRiskCard.razor` (4), `BudgetReport.razor` vor allem statische Tabellen-/Layout-Styles.
- Listen-/Detailinfrastruktur: `GenericListPage.razor` (`@rowStyle`, `@cellStyle`), `GenericCardPage.razor`, `QuickEditTable.razor` (`@rowStyle`, `@budgetColorStyle`), `MainLayout.razor` (`max-width` bei Full-Width).
- Status-/Fortschrittsanzeigen: `BackgroundTaskStatusPanel.razor`, `Home.razor`, `UploadStatus.razor`.
- MCP-Panels: `McpAccessCreateWizard`, `McpApprovalsPanel`, `McpAuditPanel`, `McpRightsEditor` — teils endliche Zustandsfarben/Opacities, teils Konstanten.

### CSSOM ist kein Freifahrtschein, aber ein anderer Mechanismus

`style-src 'self'` blockiert HTML-`<style>`-Elemente und im Markup/serverseitig gerenderte `style`-Attribute. Direkte CSSOM-Zugriffe wie `element.style.setProperty(...)` sind nach dem CSP-Modell nicht identisch mit dem Parsen eines HTML-Style-Attributs und werden von aktuellen Browsern typischerweise nicht als `style-src-attr`-Verletzung gemeldet. Sie sind deshalb ein möglicher Zielmechanismus für kontinuierliche dynamische Werte, müssen aber in der finalen Browser-Matrix verifiziert werden. Sie ersetzen nicht die Notwendigkeit, serverseitig gerenderte Attribute zu entfernen; und sie sollten nicht als bloße Umgehung missverstanden werden, weil sie weiterhin Script-gesteuerte Präsentationsmanipulation darstellen.

### Eventhandler und `MarkupString`

- Die Quelltextsuche fand keine literalen lowercase-HTML-Inline-Eventhandler (`onclick="…"` usw.) in der produktiven Webanwendung.
- `GenericCardPage.razor` nutzt `builder.AddAttribute(..., "onclick", EventCallback.Factory.Create(...))`; das ist Blazor-Eventwiring und wird nicht als JavaScript-Inline-Handler ausgegeben.
- `Ribbon.razor` rendert Icon-SVGs als `MarkupString` (`Ribbon.razor:336`, `352`). Die aktuell gesichteten Icon-Strings verwenden Sprite-`<use>`-Verweise ohne `style`-Attribute; dies bleibt ein Eingangspunkt, der bei künftigen Markup-Änderungen nicht ungeprüft mit Inline-Attributen befüllt werden darf.
- `GenericCardPage.razor:373` enthält dagegen bereits ein `AddMarkupContent` mit zwei eingebetteten `style`-Attributen und ist deshalb ein konkreter Restfall zusätzlich zu normalen Razor-Attributen.

### Methodik und Grenzen

- Der Scan zählt Vorkommen, nicht eindeutige visuelle Elemente; wiederholte Tabellen-/SVG-Patterns erhöhen die Zahl.
- Mehrzeilige Razor-Ausdrücke können im ausgegebenen Wert verkürzt sein, weil der Scanner zeilenorientiert arbeitet. Die Datei/Zeile des Attributbeginns ist dennoch erfasst.
- Ein `@` im extrahierten Attributwert markiert den Eintrag als „Razor-Ausdruck / dynamisch oder gemischt“. Die endgültige statisch/dynamisch-Entscheidung muss bei der Umsetzung je Komponente erfolgen.
- Der Scan umfasst keine binären Framework-Inhalte; diese sind in [blazor-rendering.md](blazor-rendering.md) separat inventarisiert.
- Gerenderte HTML-Evidenz für `/login` und `/help` liegt unter `test-results/rendered-html/`; die folgende Tabelle bleibt die vollständige Quelltext-Bestandsaufnahme.

## Zusammenfassung nach Artefakt

| Artefakt | Vorkommen | Dateien |
|---|---:|---:|
| `JavaScript CSSOM/style-Schreibzugriff` | 6 | 2 |
| `MarkupString/AddMarkupContent mit style-Attribut` | 1 | 1 |
| `RenderTree style-Attribut` | 8 | 1 |
| `script-Element` | 5 | 1 |
| `style-Attribut` | 825 | 65 |

## Zusammenfassung nach Datei

| Datei | Artefakte | Gesamt |
|---|---|---:|
| `FinanceManager.Web/Components/App.razor` | script-Element: 5 | 5 |
| `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Layout/MainLayout.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/BudgetReport.razor` | style-Attribut: 62 | 62 |
| `FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Pages/BudgetReportSettingsOverlay.razor` | style-Attribut: 3 | 3 |
| `FinanceManager.Web/Components/Pages/CardPage.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Pages/ChangePassword.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Pages/ContactDetail.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Pages/GenericCardPage.razor` | MarkupString/AddMarkupContent mit style-Attribut: 1, RenderTree style-Attribut: 8, style-Attribut: 17 | 26 |
| `FinanceManager.Web/Components/Pages/GenericListPage.razor` | style-Attribut: 23 | 23 |
| `FinanceManager.Web/Components/Pages/Home.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/ListPage.razor` | style-Attribut: 3 | 3 |
| `FinanceManager.Web/Components/Pages/Login.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Pages/Portfolio/PortfolioRiskCard.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Pages/Register.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/ReportDashboard.razor` | style-Attribut: 75 | 75 |
| `FinanceManager.Web/Components/Pages/Securities/TimeSeriesTab.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/Setup/SecurityTxtSettingsTab.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/Setup/SetupAttachmentCategoriesTab.razor` | style-Attribut: 7 | 7 |
| `FinanceManager.Web/Components/Pages/Setup/SetupBackupTab.razor` | style-Attribut: 10 | 10 |
| `FinanceManager.Web/Components/Pages/Setup/SetupMcpTab.razor` | style-Attribut: 11 | 11 |
| `FinanceManager.Web/Components/Pages/Setup/SetupNotificationsTab.razor` | style-Attribut: 17 | 17 |
| `FinanceManager.Web/Components/Pages/Setup/SetupProfileTab.razor` | style-Attribut: 5 | 5 |
| `FinanceManager.Web/Components/Pages/Setup/SetupReturnAnalysisTab.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Pages/Setup/SetupSecurityTab.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor` | style-Attribut: 8 | 8 |
| `FinanceManager.Web/Components/Pages/Setup/WellKnownSettingsTab.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/AggregateBarChart.razor` | style-Attribut: 8 | 8 |
| `FinanceManager.Web/Components/Shared/AssignStatementOverlay.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor` | style-Attribut: 27 | 27 |
| `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor` | style-Attribut: 25 | 25 |
| `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/ContactMergePanel.razor` | style-Attribut: 11 | 11 |
| `FinanceManager.Web/Components/Shared/DonutChart.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/EmbeddedPanelHost.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/LinkedIbansPanel.razor` | style-Attribut: 10 | 10 |
| `FinanceManager.Web/Components/Shared/MassBookingOptionsPanel.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Shared/McpAccessCreateWizard.razor` | style-Attribut: 30 | 30 |
| `FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor` | style-Attribut: 53 | 53 |
| `FinanceManager.Web/Components/Shared/McpApprovalsPanel.razor` | style-Attribut: 56 | 56 |
| `FinanceManager.Web/Components/Shared/McpAuditPanel.razor` | style-Attribut: 68 | 68 |
| `FinanceManager.Web/Components/Shared/McpRightsEditor.razor` | style-Attribut: 57 | 57 |
| `FinanceManager.Web/Components/Shared/McpSecurityOverviewPanel.razor` | style-Attribut: 33 | 33 |
| `FinanceManager.Web/Components/Shared/McpTokenDisplayPanel.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Shared/MiniBarChart.razor` | style-Attribut: 3 | 3 |
| `FinanceManager.Web/Components/Shared/MonthlyBudgetKpi.razor` | style-Attribut: 10 | 10 |
| `FinanceManager.Web/Components/Shared/OverlayHost.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/PortfolioBarLineChart.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/PortfolioGroupedBarChart.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/PostingRulesPanel.razor` | style-Attribut: 20 | 20 |
| `FinanceManager.Web/Components/Shared/ReportKpiTile.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Shared/Ribbon.razor` | style-Attribut: 5 | 5 |
| `FinanceManager.Web/Components/Shared/SavingsPlanActualReportPanel.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Shared/SavingsPlanLinkedAccountsPanel.razor` | style-Attribut: 15 | 15 |
| `FinanceManager.Web/Components/Shared/SecurityPriceImportPanel.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Shared/SecurityPricesBackfillPanel.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/SetPasswordOverlay.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/SetupPanel.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/UploadStatus.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor` | style-Attribut: 8 | 8 |
| `FinanceManager.Web/Components/Statements/BudgetImpactSummaryPanel.razor` | style-Attribut: 12 | 12 |
| `FinanceManager.Web/Components/Statements/BudgetImpactValidationPanel.razor` | style-Attribut: 12 | 12 |
| `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor` | style-Attribut: 18 | 18 |
| `FinanceManager.Web/wwwroot/js/attachments.js` | JavaScript CSSOM/style-Schreibzugriff: 2 | 2 |
| `FinanceManager.Web/wwwroot/js/financeManager.js` | JavaScript CSSOM/style-Schreibzugriff: 4 | 4 |

## Einzelbefunde


### `FinanceManager.Web/Components/App.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 10 | script-Element | extern (src) | `<script src="js/financeManager.js"></script>` |
| 86 | script-Element | extern (src) | `<script src="auth.js"></script>` |
| 87 | script-Element | extern (src) | `<script src="scroll.js"></script>` |
| 88 | script-Element | extern (src) | `<script src="_framework/blazor.web.js"></script>` |
| 92 | script-Element | extern (src) | `<script src="help/js/help-search.js"></script>` |

### `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 194 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bgt-bar" title="@pct%"><div class="bgt-bar-fill" style="width:@pct%"></div></div>` |
| 206 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bgt-bar" title="@subPct%"><div class="bgt-bar-fill bgt-bar-fill-sub" style="width:@subPct%"></div></div>` |

### `FinanceManager.Web/Components/Layout/MainLayout.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 135 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="inner app-inner" style="@(_useFullWidth ? "max-width:none" : null)">` |
| 296 | style-Attribut | literal/statisch | `// style="max-width:none" attribute would be blocked by the restrictive help CSP` |

### `FinanceManager.Web/Components/Pages/BudgetReport.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 111 | style-Attribut | literal/statisch | `<div class="budget-report budget-report-page" style="margin:1rem auto;max-width:900px;">` |
| 133 | style-Attribut | literal/statisch | `<h2 class="budget-report-title" style="margin-top:0;">@(Localizer?["Budget_Report_Title"].Value ?? "Budget report")</h2>` |
| 134 | style-Attribut | literal/statisch | `<div class="budget-report-period" style="font-size:.875rem;color:var(--text-muted,#666);margin-top:-.25rem;margin-bottom:1rem;">` |
| 159 | style-Attribut | literal/statisch | `<table class="table budget-report-table" style="width:100%;">` |
| 162 | style-Attribut | literal/statisch | `<th style="text-align:left;">@(Localizer?["Budget_Report_Th_Period"].Value ?? "Period")</th>` |
| 163 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["List_Th_Budget"].Value ?? "Budget")</th>` |
| 164 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["List_Th_Actual"].Value ?? "Actual")</th>` |
| 165 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["List_Th_Delta"].Value ?? "Delta")</th>` |
| 166 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["Budget_Report_Th_DeltaPct"].Value ?? "Delta %")</th>` |
| 174 | style-Attribut | literal/statisch | `<td style="text-align:right;">@row.Budget.ToString("N2")</td>` |
| 175 | style-Attribut | literal/statisch | `<td style="text-align:right;">@row.Actual.ToString("N2")</td>` |
| 176 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(row.Delta == 0 ? string.Empty : row.Delta.ToString("N2"))</td>` |
| 177 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(row.DeltaPct == 0 ? string.Empty : row.DeltaPct.ToString("P0"))</td>` |
| 188 | style-Attribut | literal/statisch | `<tr style="font-weight:600;">` |
| 190 | style-Attribut | literal/statisch | `<td style="text-align:right;">@sumBudget.ToString("N2")</td>` |
| 191 | style-Attribut | literal/statisch | `<td style="text-align:right;">@sumActual.ToString("N2")</td>` |
| 192 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(sumDelta == 0 ? string.Empty : sumDelta.ToString("N2"))</td>` |
| 193 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(sumPct == 0 ? string.Empty : sumPct.ToString("P0"))</td>` |
| 206 | style-Attribut | literal/statisch | `<table class="table budget-report-table" style="width:100%;margin-bottom:1rem;">` |
| 209 | style-Attribut | literal/statisch | `<th style="text-align:left;">@(Localizer?["List_Th_Name"].Value ?? "Name")</th>` |
| 210 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["List_Th_Budget"].Value ?? "Budget")</th>` |
| 211 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["List_Th_Actual"].Value ?? "Actual")</th>` |
| 212 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["List_Th_Delta"].Value ?? "Delta")</th>` |
| 213 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["Budget_Report_Th_DeltaPct"].Value ?? "Delta %")</th>` |
| 214 | style-Attribut | literal/statisch | `<th style="width:1%;"></th>` |
| 234 | style-Attribut | literal/statisch | `<tr style="font-weight:600;">` |
| 236 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(showZeroAsEmpty && cat.Budget == 0m ? string.Empty : cat.Budget.ToString("N2"))</td>` |
| 237 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(showZeroAsEmpty && actual == 0m ? string.Empty : actual.ToString("N2"))</td>` |
| 238 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(delta == 0m ? string.Empty : delta.ToString("N2"))</td>` |
| 239 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(pct == 0m ? string.Empty : pct.ToString("P0"))</td>` |
| 248 | style-Attribut | literal/statisch | `<td style="padding-left:1.5rem;">@p.Name</td>` |
| 249 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(showZeroAsEmpty && p.Budget == 0m ? string.Empty : p.Budget.ToString("N2"))</td>` |
| 250 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(showZeroAsEmpty && p.Actual == 0m ? string.Empty : p.Actual.ToString("N2"))</td>` |
| 251 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(p.Delta == 0m ? string.Empty : p.Delta.ToString("N2"))</td>` |
| 252 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(p.DeltaPct == 0m ? string.Empty : p.DeltaPct.ToString("P0"))</td>` |
| 253 | style-Attribut | literal/statisch | `<td style="text-align:right;white-space:nowrap;">` |
| 282 | style-Attribut | literal/statisch | `<tr style="font-weight:600;">` |
| 284 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(showZeroAsEmpty && cat.Budget == 0m ? string.Empty : cat.Budget.ToString("N2"))</td>` |
| 285 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(showZeroAsEmpty && cat.Actual == 0m ? string.Empty : cat.Actual.ToString("N2"))</td>` |
| 286 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(showZeroAsEmpty && cat.Delta == 0m ? string.Empty : cat.Delta.ToString("N2"))</td>` |
| 287 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(showZeroAsEmpty && cat.DeltaPct == 0m ? string.Empty : cat.DeltaPct.ToString("P0"))</td>` |
| 288 | style-Attribut | literal/statisch | `<td style="text-align:right;white-space:nowrap;">` |
| 309 | style-Attribut | literal/statisch | `<td style="padding-left:1.5rem;">@p.Name</td>` |
| 310 | style-Attribut | literal/statisch | `<td style="text-align:right;">@p.Budget.ToString("N2")</td>` |
| 311 | style-Attribut | literal/statisch | `<td style="text-align:right;">@p.Actual.ToString("N2")</td>` |
| 312 | style-Attribut | literal/statisch | `<td style="text-align:right;">@p.Delta.ToString("N2")</td>` |
| 313 | style-Attribut | literal/statisch | `<td style="text-align:right;">@p.DeltaPct.ToString("P0")</td>` |
| 314 | style-Attribut | literal/statisch | `<td style="text-align:right;white-space:nowrap;">` |
| 334 | style-Attribut | literal/statisch | `<div class="split-dialog" style="max-width:900px;" @onclick:stopPropagation="true">` |
| 335 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |
| 336 | style-Attribut | literal/statisch | `<h3 style="margin:0;font-size:1rem;">@(_vm.PurposePostingsPurpose?.Name ?? (Localizer?["Budget_Report_Postings"].Value ?? "Postings"))</h3>` |
| 350 | style-Attribut | literal/statisch | `<div class="budget-table-wrap table-responsive" style="max-height:60vh;overflow:auto;border:1px solid var(--border-color,#ddd);border-radius:.25rem;">` |
| 351 | style-Attribut | literal/statisch | `<table class="table" style="width:100%;margin:0;">` |
| 354 | style-Attribut | literal/statisch | `<th style="text-align:left;">@(Localizer?["List_Th_Date"].Value ?? "Date")</th>` |
| 355 | style-Attribut | literal/statisch | `<th style="text-align:left;">@(Localizer?["List_Th_Origin"].Value ?? "Origin")</th>` |
| 356 | style-Attribut | literal/statisch | `<th style="text-align:left;">@(Localizer?["List_Th_Description"].Value ?? "Description")</th>` |
| 357 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(Localizer?["List_Th_Amount"].Value ?? "Amount")</th>` |
| 368 | style-Attribut | literal/statisch | `<td style="white-space:nowrap;">` |
| 380 | style-Attribut | literal/statisch | `<td style="text-align:right;">@posting.Amount.ToString("N2")</td>` |
| 394 | style-Attribut | literal/statisch | `<div class="split-dialog" style="max-width:600px;" @onclick:stopPropagation="true">` |
| 395 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |
| 396 | style-Attribut | literal/statisch | `<h3 style="margin:0;font-size:1rem;">@(Localizer?["Budget_Report_Settings"].Value ?? "Settings")</h3>` |

### `FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 8 | style-Attribut | literal/statisch | `<img src="api/attachments/@_symbolAttachmentId/download" alt="" style="width:18px;height:18px;object-fit:contain;vertical-align:middle;margin-right:.35rem;" />` |

### `FinanceManager.Web/Components/Pages/BudgetReportSettingsOverlay.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 6 | style-Attribut | literal/statisch | `<div style="display:grid;grid-template-columns: 1fr 1fr;gap:.75rem;">` |
| 49 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;">` |
| 58 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;justify-content:flex-end;margin-top:1rem;">` |

### `FinanceManager.Web/Components/Pages/CardPage.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 45 | style-Attribut | literal/statisch | `<div class="card-layout" style="display:flex;flex-wrap:wrap;gap:1.25rem;align-items:flex-start;">` |
| 46 | style-Attribut | literal/statisch | `<div class="card-layout-main" style="flex:2 1 28rem;min-width:min(28rem,100%);">` |
| 51 | style-Attribut | literal/statisch | `<div class="card-layout-side" style="flex:1 1 16rem;min-width:min(16rem,100%);margin-top:1.25rem;">` |
| 81 | style-Attribut | literal/statisch | `<div style="margin-top:1.25rem;">` |

### `FinanceManager.Web/Components/Pages/ChangePassword.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 40 | style-Attribut | literal/statisch | `<div style="margin-top:1.25rem;">` |

### `FinanceManager.Web/Components/Pages/ContactDetail.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 9 | style-Attribut | literal/statisch | `<div class="contact-aliases" style="padding:1rem;border:1px solid var(--border);border-radius:.5rem;background:var(--panel-bg);margin-top:.75rem;">` |
| 10 | style-Attribut | literal/statisch | `<div style="display:flex;justify-content:space-between;align-items:center;gap:.75rem;margin-bottom:.75rem;">` |
| 11 | style-Attribut | literal/statisch | `<div style="font-weight:600;">@Localizer["LabelAliases"]</div>` |
| 14 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;align-items:center;margin-bottom:.75rem;">` |
| 15 | style-Attribut | literal/statisch | `<input value="@_newAlias" @oninput="OnAliasInput" placeholder="@Localizer["PlaceholderNewAlias"]" style="flex:1;min-width:12rem;padding:.45rem;border:1px solid var(--border);background:transparent;color:inherit;" />` |
| 21 | style-Attribut | literal/statisch | `<div class="error" style="margin-bottom:.75rem;">@_error</div>` |
| 30 | style-Attribut | literal/statisch | `<div style="opacity:.7;">@Localizer["None"]</div>` |
| 34 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.35rem;">` |
| 37 | style-Attribut | literal/statisch | `<div style="display:flex;justify-content:space-between;align-items:center;gap:.75rem;padding:.4rem .5rem;border:1px solid var(--border);border-radius:.4rem;">` |

### `FinanceManager.Web/Components/Pages/GenericCardPage.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 16 | style-Attribut | literal/statisch | `<p style="opacity:.7;">@(Localizer?["Generic_NoProvider"].Value ?? "No provider")</p>` |
| 22 | style-Attribut | literal/statisch | `<div class="error-msg" style="color:#e66;margin:.5rem 0;padding:.5rem;border:1px solid rgba(230,102,102,.2);background:rgba(230,102,102,.04);border-radius:4px;">@Provider.LastError</div>` |
| 31 | style-Attribut | literal/statisch | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;">` |
| 34 | style-Attribut | literal/statisch | `<div class="card-dirty-badge-wrap" style="margin-bottom:.35rem;">` |
| 38 | style-Attribut | literal/statisch | `<table class="fm-table card card-table" style="width:100%;">` |
| 48 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<td class="card-row-cell" style="padding:.5rem .6rem;vertical-align:top;width:@(row.Fields.Count == 1 ? "100%" : "50%");">` |
| 49 | style-Attribut | literal/statisch | `<div class="card-cell-label" style="font-weight:600;display:flex;align-items:center;gap:.35rem;">` |
| 52 | style-Attribut | literal/statisch | `<div class="card-cell-value" style="margin-top:.25rem;">` |
| 56 | style-Attribut | literal/statisch | `<svg class="icon card-field-icon" style="width:16px;height:16px;flex:none;" aria-hidden="true"><use href="icons/sprite.svg#@f.Icon"></use></svg>` |
| 65 | style-Attribut | literal/statisch | `<div class="card-cell-info" style="margin-top:.15rem;color:var(--muted);font-size:.85rem;">@((Localizer != null) ? LocalizeInline(Localizer?[f.InfoText] ?? f.InfoText) : LocalizeInline(f.InfoText))</div>` |
| 73 | style-Attribut | literal/statisch | `<td colspan="@row.Fields.Count" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">` |
| 91 | style-Attribut | literal/statisch | `<th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">@(Localizer?[f.LabelKey] ?? f.LabelKey)</th>` |
| 92 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;">@RenderEditableField(f)</td>` |
| 97 | style-Attribut | literal/statisch | `<td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">@((Localizer != null) ? LocalizeInline(Localizer?[f.Hint] ?? f.Hint) : LocalizeInline(f.Hint))</td>` |
| 112 | style-Attribut | literal/statisch | `<div class="card-embedded-list" style="margin-top:1.25rem;">` |
| 188 | RenderTree style-Attribut | programmgesteuert literal | `builder.AddAttribute(3, "style", "width:36px;height:36px;object-fit:contain;border-radius:6px;border:1px solid var(--border);");` |
| 303 | RenderTree style-Attribut | programmgesteuert literal | `builder.AddAttribute(1, "style", "position:relative;display:inline-block;width:100%;");` |
| 318 | RenderTree style-Attribut | programmgesteuert literal | `builder.AddAttribute(32, "style", "position:absolute;right:0;top:0;height:100%;");` |
| 330 | RenderTree style-Attribut | programmgesteuert literal | `builder.AddAttribute(22, "style", "position:absolute;left:0;right:0;z-index:20;background:var(--panel-bg);border:1px solid var(--border);max-height:200px;overflow:auto;margin-top:.25rem;border-radius:4px;padding:.25rem;");` |
| 336 | RenderTree style-Attribut | programmgesteuert literal | `builder.AddAttribute(seq++, "style", "padding:.3rem .5rem;cursor:pointer;");` |
| 360 | RenderTree style-Attribut | programmgesteuert literal | `builder.AddAttribute(1, "style", "display:flex;align-items:center;gap:.5rem;");` |
| 362 | RenderTree style-Attribut | programmgesteuert literal | `builder.AddAttribute(3, "style", "width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:center;justify-content:center;overflow:hidden;border-radius:6px;");` |
| 368 | RenderTree style-Attribut | programmgesteuert literal | `builder.AddAttribute(7, "style", "max-width:100%;max-height:100%;display:block;");` |
| 373 | MarkupString/AddMarkupContent mit style-Attribut | programmgesteuertes HTML-Literal | `builder.AddMarkupContent(8, "<div style=\"width:100%;height:100%;display:flex;align-items:center;justify-content:center;color:var(--muted);\"><svg style=\"width:18px;height:18px;opacity:.6;\"><use href=\"icons/sprite.svg#image\" /></svg></div>");` |
| 373 | style-Attribut | literal/statisch | `builder.AddMarkupContent(8, "<div style=\"width:100%;height:100%;display:flex;align-items:center;justify-content:center;color:var(--muted);\"><svg style=\"width:18px;height:18px;opacity:.6;\"><use href=\"icons/sprite.svg#image\" /></svg></div>");` |
| 373 | style-Attribut | literal/statisch | `builder.AddMarkupContent(8, "<div style=\"width:100%;height:100%;display:flex;align-items:center;justify-content:center;color:var(--muted);\"><svg style=\"width:18px;height:18px;opacity:.6;\"><use href=\"icons/sprite.svg#image\" /></svg></div>");` |

### `FinanceManager.Web/Components/Pages/GenericListPage.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 9 | style-Attribut | literal/statisch | `<p style="opacity:.7;">@(Localizer?["Generic_NoProvider"].Value ?? "No provider")</p>` |
| 45 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<th style="@(string.IsNullOrWhiteSpace(col.Width) ? alignStyle : (alignStyle + $"width:{col.Width}"))" title="@(string.IsNullOrWhiteSpace(col.Title) ? null : col.Title)">@col.Title</th>` |
| 56 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<tr class="@(isMuted ? "muted-row" : null)" style="@rowStyle" @onclick="(()=> OnItemClicked(rec.Item))">` |
| 68 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<td style="@cellStyle" title="@GetCellTitle(cell)">` |
| 87 | style-Attribut | literal/statisch | `<div class="cell-symbol" style="display:flex;align-items:center;gap:.5rem;">` |
| 88 | style-Attribut | literal/statisch | `<img src="@($"api/attachments/{cell.SymbolId}/download")" alt="symbol" style="width:28px;height:28px;object-fit:contain;border-radius:6px;border:1px solid var(--border);" />` |
| 97 | style-Attribut | literal/statisch | `<div class="cell-symbol" style="display:flex;align-items:center;gap:.5rem;">` |
| 98 | style-Attribut | literal/statisch | `<div style="width:28px;height:28px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 99 | style-Attribut | literal/statisch | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 119 | style-Attribut | literal/statisch | `<td colspan="@rec.Cells.Count" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;" title="@hintText">@hintText</td>` |
| 125 | style-Attribut | literal/statisch | `<tr><td colspan="99" style="opacity:.6;">@LoadingText</td></tr>` |
| 169 | style-Attribut | literal/statisch | `<img src="@($"api/attachments/{cell.SymbolId}/download")" alt="symbol" style="width:32px;height:32px;object-fit:contain;border-radius:6px;border:1px solid var(--border);" />` |
| 173 | style-Attribut | literal/statisch | `<div style="width:32px;height:32px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 174 | style-Attribut | literal/statisch | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 216 | style-Attribut | literal/statisch | `<img src="@($"api/attachments/{cell.SymbolId}/download")" alt="symbol" style="width:32px;height:32px;object-fit:contain;border-radius:6px;border:1px solid var(--border);" />` |
| 220 | style-Attribut | literal/statisch | `<div style="width:32px;height:32px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 221 | style-Attribut | literal/statisch | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 265 | style-Attribut | literal/statisch | `<img src="@($"api/attachments/{cell.SymbolId}/download")" alt="symbol" style="width:32px;height:32px;object-fit:contain;border-radius:6px;border:1px solid var(--border);" />` |
| 269 | style-Attribut | literal/statisch | `<div style="width:32px;height:32px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 270 | style-Attribut | literal/statisch | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 289 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;">` |
| 299 | style-Attribut | literal/statisch | `<span style="opacity:.6;font-size:.75rem;">@EmptyText</span>` |
| 304 | style-Attribut | literal/statisch | `<div class="end-of-list" style="opacity:.6;font-size:.65rem;">@EndOfListText</div>` |

### `FinanceManager.Web/Components/Pages/Home.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 37 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bar"><div class="bar-inner" style="width:@_vm.UploadPercent%"></div></div>` |
| 151 | style-Attribut | literal/statisch | `<div class="mass-import-actions" style="display:flex;gap:.5rem;justify-content:flex-end;margin-top:.75rem;">` |

### `FinanceManager.Web/Components/Pages/ListPage.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 63 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="split-dialog list-overlay-dialog" style="max-width:@GetOverlayMaxWidth();" @onclick:stopPropagation="true">` |
| 64 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |
| 65 | style-Attribut | literal/statisch | `<h3 style="margin:0;font-size:1rem;">@GetOverlayTitle()</h3>` |

### `FinanceManager.Web/Components/Pages/Login.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 33 | style-Attribut | literal/statisch | `<div style="margin-top:1.25rem;">` |

### `FinanceManager.Web/Components/Pages/Portfolio/PortfolioRiskCard.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 16 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="portfolio-risk-gauge-fill" style="width:@(Data.Volatility.HasValue ? Math.Min(100, (double)(Data.Volatility.Value * 100m)) : 0)%;"></div>` |
| 29 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="portfolio-risk-gauge-fill negative" style="width:@(Data.MaxDrawdown.HasValue ? Math.Min(100, (double)(Math.Abs(Data.MaxDrawdown.Value) * 100m)) : 0)%;"></div>` |
| 42 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="portfolio-risk-gauge-fill" style="width:@(Data.SharpeRatio.HasValue ? Math.Min(100, Math.Max(0, (double)Data.SharpeRatio.Value) * SharpeRatioGaugeScale) : 0)%;"></div>` |
| 55 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="portfolio-risk-gauge-fill" style="width:@(Data.Beta.HasValue ? Math.Min(100, Math.Max(0, (double)Data.Beta.Value) * BetaGaugeScale) : 0)%;"></div>` |

### `FinanceManager.Web/Components/Pages/Register.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 50 | style-Attribut | literal/statisch | `<div style="margin-top:1rem;display:flex;align-items:center;gap:.6rem;">` |
| 55 | style-Attribut | literal/statisch | `<div style="margin-top:1.25rem;display:flex;gap:.5rem;align-items:center;">` |

### `FinanceManager.Web/Components/Pages/ReportDashboard.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 81 | style-Attribut | literal/statisch | `<label class="chk" style="margin-left:1rem;"><input type="checkbox" @bind="_includeDividendRelated" @bind:after="OnIncludeDividendRelatedChanged" /> @Localizer["Label_IncludeDividendRelated"]</label>` |
| 83 | style-Attribut | literal/statisch | `<div class="row inline" style="margin-top:.5rem;align-items:center;">` |
| 84 | style-Attribut | literal/statisch | `<label style="margin-right:.5rem;">@Localizer["Label_DateKind"]</label>` |
| 92 | style-Attribut | literal/statisch | `<div class="row inline" style="margin-top:.5rem;align-items:center;">` |
| 93 | style-Attribut | literal/statisch | `<label style="margin-right:.5rem;">@Localizer["Label_SavingsPlanPostingSource"]</label>` |
| 154 | style-Attribut | literal/statisch | `<th style="text-align:right;">@Localizer["ProjectionDetails_Amount"]</th>` |
| 169 | style-Attribut | literal/statisch | `<td style="text-align:right;">@item.Amount.ToString("N2")</td>` |
| 199 | style-Attribut | literal/statisch | `<th style="text-align:right;">@Localizer["ProjectionDetails_Amount"]</th>` |
| 211 | style-Attribut | literal/statisch | `<td style="text-align:right;">@(item.Amount?.ToString("N2") ?? "-")</td>` |
| 256 | style-Attribut | literal/statisch | `<th style="text-align:right;">@Localizer["Postings_Th_Amount"]</th>` |
| 266 | style-Attribut | literal/statisch | `<td style="text-align:right;">@p.Amount.ToString("N2")</td>` |
| 272 | style-Attribut | literal/statisch | `<td colspan="3" style="font-weight:600;">@Localizer["Postings_Total"]</td>` |
| 273 | style-Attribut | literal/statisch | `<td style="text-align:right;font-weight:600;">@_vm!.PostingsOverlayTotalAmount.ToString("N2")</td>` |
| 309 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bar-inner @(bp.Sum>=0?"pos":"neg")" style="height:@(h)px"></div>` |
| 324 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="allocation-track"><div class="allocation-bar @(item.Amount>=0?"pos":"neg")" style="width:@width%"></div></div>` |
| 334 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="pie" style="background:@BuildPieGradient(slices)"></div>` |
| 338 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="pie-legend-item"><span class="pie-color" style="background:@PieColors[i % PieColors.Length]"></span><span>@slices[i].Label</span><strong>@slices[i].Amount.ToString("N2")</strong></div>` |
| 349 | style-Attribut | literal/statisch | `<th style="width:24px;"></th>` |
| 352 | style-Attribut | literal/statisch | `@if(ShowPreviousColumns){<th class="th-prev" style="text-align:right;">@PreviousHeaderLabel</th><th class="th-prev" style="text-align:right;">@Localizer["Th_DeltaPrev"]</th>}` |
| 352 | style-Attribut | literal/statisch | `@if(ShowPreviousColumns){<th class="th-prev" style="text-align:right;">@PreviousHeaderLabel</th><th class="th-prev" style="text-align:right;">@Localizer["Th_DeltaPrev"]</th>}` |
| 353 | style-Attribut | literal/statisch | `@if(_compareYear){<th class="th-year" style="text-align:right;">@YearHeaderLabel</th><th class="th-year" style="text-align:right;">@Localizer["Th_DeltaYear"]</th>}` |
| 353 | style-Attribut | literal/statisch | `@if(_compareYear){<th class="th-year" style="text-align:right;">@YearHeaderLabel</th><th class="th-year" style="text-align:right;">@Localizer["Th_DeltaYear"]</th>}` |
| 354 | style-Attribut | literal/statisch | `<th class="th-current" style="text-align:right;">@Localizer["Th_Amount"]</th>` |
| 355 | style-Attribut | literal/statisch | `@if(ShowProjectionColumn){<th class="th-projection" style="text-align:right;">@Localizer["Th_Projection"]</th>}` |
| 375 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;gap:.5rem;">` |
| 378 | style-Attribut | literal/statisch | `<div style="width:24px;height:24px;border:1px solid var(--border);display:flex;align-items:center;justify-content:center;overflow:hidden;border-radius:6px;">` |
| 379 | style-Attribut | literal/statisch | `<img src="@($"api/attachments/{symTop}/download")" alt="symbol" style="max-width:100%;max-height:100%;display:block;" />` |
| 384 | style-Attribut | literal/statisch | `<div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 385 | style-Attribut | literal/statisch | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 392 | style-Attribut | literal/statisch | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(top.PreviousAmount.HasValue? top.PreviousAmount.Value.ToString("N2") : "-")</span>@if(top.PreviousAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(top, ReportPostingsPeriod.Previous)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-prev" style="text-align:right;">@FormatDelta(top.Amount, top.…` |
| 392 | style-Attribut | literal/statisch | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(top.PreviousAmount.HasValue? top.PreviousAmount.Value.ToString("N2") : "-")</span>@if(top.PreviousAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(top, ReportPostingsPeriod.Previous)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-prev" style="text-align:right;">@FormatDelta(top.Amount, top.…` |
| 393 | style-Attribut | literal/statisch | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(top.YearAgoAmount.HasValue? top.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(top.YearAgoAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(top, ReportPostingsPeriod.YearAgo)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-year" style="text-align:right;">@FormatDelta(top.Amount, top.YearAgoAmou…` |
| 393 | style-Attribut | literal/statisch | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(top.YearAgoAmount.HasValue? top.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(top.YearAgoAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(top, ReportPostingsPeriod.YearAgo)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-year" style="text-align:right;">@FormatDelta(top.Amount, top.YearAgoAmou…` |
| 394 | style-Attribut | literal/statisch | `<td class="amt-current" style="text-align:right;"><span>@top.Amount.ToString("N2")</span><button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(top, ReportPostingsPeriod.Current)"><svg><use href="icons/sprite.svg#search" /></svg></button></td>` |
| 397 | style-Attribut | literal/statisch | `<td class="amt-projection projection-cell" style="text-align:right;">` |
| 426 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;gap:.5rem;">` |
| 429 | style-Attribut | literal/statisch | `<div style="width:20px;height:20px;border:1px solid var(--border);display:flex;align-items:center;justify-content:center;overflow:hidden;border-radius:6px;">` |
| 430 | style-Attribut | literal/statisch | `<img src="@($"api/attachments/{symChild}/download")" alt="symbol" style="max-width:100%;max-height:100%;display:block;" />` |
| 435 | style-Attribut | literal/statisch | `<div style="width:20px;height:20px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 436 | style-Attribut | literal/statisch | `<svg style="width:14px;height:14px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 443 | style-Attribut | literal/statisch | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(child.PreviousAmount.HasValue? child.PreviousAmount.Value.ToString("N2") : "-")</span>@if(child.PreviousAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(child, ReportPostingsPeriod.Previous)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-prev" style="text-align:right;">@FormatDelta(child.Am…` |
| 443 | style-Attribut | literal/statisch | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(child.PreviousAmount.HasValue? child.PreviousAmount.Value.ToString("N2") : "-")</span>@if(child.PreviousAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(child, ReportPostingsPeriod.Previous)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-prev" style="text-align:right;">@FormatDelta(child.Am…` |
| 444 | style-Attribut | literal/statisch | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(child.YearAgoAmount.HasValue? child.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(child.YearAgoAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(child, ReportPostingsPeriod.YearAgo)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-year" style="text-align:right;">@FormatDelta(child.Amount, child…` |
| 444 | style-Attribut | literal/statisch | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(child.YearAgoAmount.HasValue? child.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(child.YearAgoAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(child, ReportPostingsPeriod.YearAgo)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-year" style="text-align:right;">@FormatDelta(child.Amount, child…` |
| 445 | style-Attribut | literal/statisch | `<td class="amt-current" style="text-align:right;"><span>@child.Amount.ToString("N2")</span><button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(child, ReportPostingsPeriod.Current)"><svg><use href="icons/sprite.svg#search" /></svg></button></td>` |
| 448 | style-Attribut | literal/statisch | `<td class="amt-projection projection-cell" style="text-align:right;">` |
| 468 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;gap:.5rem;">` |
| 471 | style-Attribut | literal/statisch | `<div style="width:20px;height:20px;border:1px solid var(--border);display:flex;align-items:center;justify-content:center;overflow:hidden;border-radius:6px;">` |
| 472 | style-Attribut | literal/statisch | `<img src="@($"api/attachments/{symGrand}/download")" alt="symbol" style="max-width:100%;max-height:100%;display:block;" />` |
| 477 | style-Attribut | literal/statisch | `<div style="width:20px;height:20px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 478 | style-Attribut | literal/statisch | `<svg style="width:14px;height:14px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 485 | style-Attribut | literal/statisch | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(grand.PreviousAmount.HasValue? grand.PreviousAmount.Value.ToString("N2") : "-")</span>@if(grand.PreviousAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(grand, ReportPostingsPeriod.Previous)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-prev" style="text-align:right;">@FormatDelta(grand.Am…` |
| 485 | style-Attribut | literal/statisch | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(grand.PreviousAmount.HasValue? grand.PreviousAmount.Value.ToString("N2") : "-")</span>@if(grand.PreviousAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(grand, ReportPostingsPeriod.Previous)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-prev" style="text-align:right;">@FormatDelta(grand.Am…` |
| 486 | style-Attribut | literal/statisch | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(grand.YearAgoAmount.HasValue? grand.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(grand.YearAgoAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(grand, ReportPostingsPeriod.YearAgo)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-year" style="text-align:right;">@FormatDelta(grand.Amount, grand…` |
| 486 | style-Attribut | literal/statisch | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(grand.YearAgoAmount.HasValue? grand.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(grand.YearAgoAmount.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(grand, ReportPostingsPeriod.YearAgo)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-year" style="text-align:right;">@FormatDelta(grand.Amount, grand…` |
| 487 | style-Attribut | literal/statisch | `<td class="amt-current" style="text-align:right;"><span>@grand.Amount.ToString("N2")</span><button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowCellPostingsAsync(grand, ReportPostingsPeriod.Current)"><svg><use href="icons/sprite.svg#search" /></svg></button></td>` |
| 490 | style-Attribut | literal/statisch | `<td class="amt-projection projection-cell" style="text-align:right;">` |
| 515 | style-Attribut | literal/statisch | `@if(_vm!.ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(totals.Prev.HasValue ? totals.Prev.Value.ToString("N2") : "-")</span>@if(totals.Prev.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowTotalPostingsAsync(ReportPostingsPeriod.Previous)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-prev" style="text-align:right;">@(totals.Prev.HasValue ? FormatDelta(totals.Amou…` |
| 515 | style-Attribut | literal/statisch | `@if(_vm!.ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(totals.Prev.HasValue ? totals.Prev.Value.ToString("N2") : "-")</span>@if(totals.Prev.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowTotalPostingsAsync(ReportPostingsPeriod.Previous)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-prev" style="text-align:right;">@(totals.Prev.HasValue ? FormatDelta(totals.Amou…` |
| 516 | style-Attribut | literal/statisch | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(totals.Year.HasValue ? totals.Year.Value.ToString("N2") : "-")</span>@if(totals.Year.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowTotalPostingsAsync(ReportPostingsPeriod.YearAgo)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-year" style="text-align:right;">@(totals.Year.HasValue ? FormatDelta(totals.Amount, totals.Ye…` |
| 516 | style-Attribut | literal/statisch | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(totals.Year.HasValue ? totals.Year.Value.ToString("N2") : "-")</span>@if(totals.Year.HasValue){<button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowTotalPostingsAsync(ReportPostingsPeriod.YearAgo)"><svg><use href="icons/sprite.svg#search" /></svg></button>}</td><td class="delta amt-year" style="text-align:right;">@(totals.Year.HasValue ? FormatDelta(totals.Amount, totals.Ye…` |
| 517 | style-Attribut | literal/statisch | `<td class="amt-current" style="text-align:right;"><span>@totals.Amount.ToString("N2")</span><button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="() => ShowTotalPostingsAsync(ReportPostingsPeriod.Current)"><svg><use href="icons/sprite.svg#search" /></svg></button></td>` |
| 520 | style-Attribut | literal/statisch | `<td class="amt-projection projection-cell" style="text-align:right;">` |
| 603 | style-Attribut | literal/statisch | `<div class="subtype-list" style="margin-top:.5rem;">` |
| 604 | style-Attribut | literal/statisch | `<div class="group-title" style="margin-bottom:.25rem;">@Localizer["FilterGroup_BankTypes"]</div>` |
| 615 | style-Attribut | literal/statisch | `<div class="subtype-list" style="margin-top:.5rem;">` |
| 616 | style-Attribut | literal/statisch | `<div class="group-title" style="margin-bottom:.25rem;">@Localizer["FilterGroup_SecurityTypes"]</div>` |
| 626 | style-Attribut | literal/statisch | `<div class="subtype-list" style="margin-top:.5rem;">` |
| 627 | style-Attribut | literal/statisch | `<div class="group-title" style="margin-bottom:.25rem;">@Localizer["FilterGroup_TextFilters"]</div>` |
| 631 | style-Attribut | literal/statisch | `<div class="mk-item line" style="display:flex;justify-content:space-between;align-items:center;gap:.5rem;">` |
| 633 | style-Attribut | literal/statisch | `<button type="button" class="btn secondary" style="padding:.1rem .4rem;" title="@Localizer["TextFilter_Remove"]" aria-label="@Localizer["TextFilter_Remove"]" @onclick="(()=> _vm!.RemoveTempTextFilter(_vm!.GetActiveFilterTabKind(), entry))"><svg style="width:1rem;height:1rem;vertical-align:middle;"><use href="icons/sprite.svg#close"/></svg></button>` |
| 633 | style-Attribut | literal/statisch | `<button type="button" class="btn secondary" style="padding:.1rem .4rem;" title="@Localizer["TextFilter_Remove"]" aria-label="@Localizer["TextFilter_Remove"]" @onclick="(()=> _vm!.RemoveTempTextFilter(_vm!.GetActiveFilterTabKind(), entry))"><svg style="width:1rem;height:1rem;vertical-align:middle;"><use href="icons/sprite.svg#close"/></svg></button>` |
| 636 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;align-items:center;margin-top:.25rem;">` |
| 637 | style-Attribut | literal/statisch | `<input type="text" maxlength="@TextFilterList.MaxEntryLength" style="flex:1;" placeholder="@Localizer["TextFilter_Placeholder"]" @bind="_vm!.NewTextFilterInput" @bind:event="oninput" />` |
| 640 | style-Attribut | literal/statisch | `<div class="small-empty" style="margin-top:.25rem;">@Localizer["TextFilter_Hint"]</div>` |

### `FinanceManager.Web/Components/Pages/Securities/TimeSeriesTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 37 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `style="height:@(height.ToString("F0"))%"></div>` |
| 75 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span class="heatmap-cell" role="cell" style="background:@bg" title="@year/@m: @label"` |

### `FinanceManager.Web/Components/Pages/Setup/SecurityTxtSettingsTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 14 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@Localizer["SetupSecurityTxt_Title"]</h4>` |
| 26 | style-Attribut | literal/statisch | `<fieldset class="form-grid" disabled="@_vm.Busy" style="border:0;padding:0;margin:0;min-width:0;">` |

### `FinanceManager.Web/Components/Pages/Setup/SetupAttachmentCategoriesTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 10 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@Localizer["AttachmentCategories_TabTitle"]</h4>` |
| 30 | style-Attribut | literal/statisch | `<div class="error" style="margin:.5rem 0;">@_vm!.LastError</div>` |
| 34 | style-Attribut | literal/statisch | `<div class="success" style="margin:.5rem 0;">@Localizer["AttachmentCategories_ActionSuccess"]</div>` |
| 37 | style-Attribut | literal/statisch | `<div class="table-responsive" style="margin-top:.5rem;">` |
| 42 | style-Attribut | literal/statisch | `<th style="width:10rem;">@Localizer["AttachmentCategories_Th_IsSystem"]</th>` |
| 43 | style-Attribut | literal/statisch | `<th style="width:8rem;">@Localizer["AttachmentCategories_Th_Actions"]</th>` |
| 49 | style-Attribut | literal/statisch | `<tr><td colspan="3" style="opacity:.7;">@Localizer["AttachmentCategories_NoEntries"]</td></tr>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupBackupTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 9 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@Localizer["SetupBackup_Titel"]</h4>` |
| 12 | style-Attribut | literal/statisch | `<div style="display:none;">` |
| 19 | style-Attribut | literal/statisch | `<div class="error" style="margin-top:.5rem;">@_vm!.LastError</div>` |
| 22 | style-Attribut | literal/statisch | `<div class="table-responsive" style="margin-top:.75rem;">` |
| 26 | style-Attribut | literal/statisch | `<th style="width:11rem;">@Localizer["SetupBackup_Th_Created"]</th>` |
| 28 | style-Attribut | literal/statisch | `<th style="width:6rem;">@Localizer["SetupBackup_Th_Size"]</th>` |
| 29 | style-Attribut | literal/statisch | `<th style="width:6rem;">@Localizer["SetupBackup_Th_Source"]</th>` |
| 30 | style-Attribut | literal/statisch | `<th style="width:1%;white-space:nowrap;">@Localizer["SetupBackup_Th_Actions"]</th>` |
| 51 | style-Attribut | literal/statisch | `<td style="white-space:nowrap;display:flex;gap:.25rem;">` |
| 131 | style-Attribut | literal/statisch | `<div style="display:flex;justify-content:flex-end;gap:.5rem;margin-top:1rem;">` |

### `FinanceManager.Web/Components/Pages/Setup/SetupMcpTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 13 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;margin-bottom:.75rem;">` |
| 14 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Settings"]</h4>` |
| 15 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.5rem;">` |
| 16 | style-Attribut | literal/statisch | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;">` |
| 21 | style-Attribut | literal/statisch | `<small style="display:block;color:var(--muted);">@L["McpSecurity_Settings_Enabled_Hint"]</small>` |
| 24 | style-Attribut | literal/statisch | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;">` |
| 29 | style-Attribut | literal/statisch | `<small style="display:block;color:var(--muted);">@L["McpSecurity_Settings_WriteAccess_Hint"]</small>` |
| 37 | style-Attribut | literal/statisch | `<div style="font-size:.85rem;color:var(--muted);margin-top:.4rem;">@L["McpSecurity_Switches_Hint"]</div>` |
| 49 | style-Attribut | literal/statisch | `<div class="mcp-disabled-hint" style="color:var(--muted);">@L["McpSetup_DisabledHint"]</div>` |
| 53 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;justify-content:space-between;gap:.75rem;margin-bottom:.5rem;">` |
| 54 | style-Attribut | literal/statisch | `<h4 style="margin:0;">@L["McpSetup_Section_Accesses"]</h4>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupNotificationsTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 8 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@Localizer["Notifications_TabTitle"]</h4>` |
| 53 | style-Attribut | literal/statisch | `<div class="form-row" style="display:flex;align-items:center;gap:.4rem;justify-content:flex-start;">` |
| 54 | style-Attribut | literal/statisch | `<label style="min-width:10rem;">@Localizer["Notifications_Holidays_Provider"]</label>` |
| 55 | style-Attribut | literal/statisch | `<select @bind="_vm.Model.HolidayProvider" @bind:after="(()=> _vm.OnProviderChanged())" style="width:12rem;">` |
| 59 | style-Attribut | literal/statisch | `<span style="opacity:.7;">@Localizer["Notifications_Holidays_Provider_Help"]</span>` |
| 62 | style-Attribut | literal/statisch | `<div class="form-row time-row" style="display:flex;align-items:flex-start;gap:.5rem;justify-content:flex-start;flex-wrap:nowrap;">` |
| 63 | style-Attribut | literal/statisch | `<label style="min-width:10rem;">@Localizer["Notifications_MonthlyReminder_Time"]</label>` |
| 64 | style-Attribut | literal/statisch | `<div class="time-group" style="display:flex;align-items:center;gap:.25rem;flex-wrap:nowrap;">` |
| 65 | style-Attribut | literal/statisch | `<input type="number" min="0" max="23" style="width:5rem;" @bind="_vm.Hour" @bind:after="(()=> _vm.OnTimeChanged())" />` |
| 67 | style-Attribut | literal/statisch | `<input type="number" min="0" max="59" style="width:5rem;" @bind="_vm.Minute" @bind:after="(()=> _vm.OnTimeChanged())" />` |
| 69 | style-Attribut | literal/statisch | `<span style="opacity:.7;">@Localizer["Notifications_MonthlyReminder_Time_Help"]</span>` |
| 72 | style-Attribut | literal/statisch | `<div class="form-row" style="display:flex;align-items:center;gap:.4rem;justify-content:flex-start;">` |
| 73 | style-Attribut | literal/statisch | `<label style="min-width:10rem;">@Localizer["Notifications_Holidays_Region"]</label>` |
| 74 | style-Attribut | literal/statisch | `<input placeholder="@Localizer["Notifications_Holidays_Region_Placeholder"]" style="width:6rem;" @bind="_vm.Model.HolidayCountryCode" @bind:after="(()=> _vm.OnCountryChanged())" />` |
| 77 | style-Attribut | literal/statisch | `<select style="width:10rem;" @bind="_vm.Model.HolidaySubdivisionCode" @bind:after="(()=> _vm.OnChanged())">` |
| 88 | style-Attribut | literal/statisch | `<span style="opacity:.7;">@Localizer["Notifications_Holidays_Region_Help"]</span>` |
| 95 | style-Attribut | literal/statisch | `<div class="error" style="margin-top:.5rem;">@_vm.SaveError</div>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupProfileTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 10 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@Localizer["SetupProfile_Title"]</h4>` |
| 45 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;align-items:center;flex-wrap:wrap;">` |
| 46 | style-Attribut | literal/statisch | `<input type="password" placeholder="@Localizer["SetupProfile_Placeholder_AlphaVantageKey"]" @bind="_vm.KeyInput" @bind:after="(() => _vm.OnChanged())" style="min-width:280px;" />` |
| 47 | style-Attribut | literal/statisch | `<small style="opacity:.8;">@(_vm.HasKey? Localizer["SetupProfile_Msg_KeyPresent"] : Localizer["SetupProfile_Msg_KeyMissing"])</small>` |
| 75 | style-Attribut | literal/statisch | `<div class="error" style="margin-top:.5rem;">@_vm.SaveError</div>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupReturnAnalysisTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 7 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@Localizer["SetupReturnAnalysis_Title"]</h4>` |
| 22 | style-Attribut | literal/statisch | `<p style="margin-top:0;opacity:.8;">@Localizer["SetupReturnAnalysis_Description"]</p>` |
| 50 | style-Attribut | literal/statisch | `<div class="success-text" style="margin-top:1rem;">@Localizer["Msg_SavedSuccessfully"]</div>` |
| 54 | style-Attribut | literal/statisch | `<div class="error" style="margin-top:1rem;">@_vm.SaveError</div>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupSecurityTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 16 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@L["SetupSecurity_Title"]</h4>` |
| 55 | style-Attribut | literal/statisch | `<td style="white-space:nowrap;">` |

### `FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 18 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@Localizer["SetupUpdate_Titel"]</h4>` |
| 22 | style-Attribut | literal/statisch | `<div class="error" style="margin-top:.5rem;">@_vm!.LastError</div>` |
| 31 | style-Attribut | literal/statisch | `<div class="info" style="margin-bottom:.75rem;">@Localizer[_vm.InstallPhase ?? "Msg_Update_Installing"]</div>` |
| 35 | style-Attribut | literal/statisch | `<div class="setup-form-grid" style="display:grid;grid-template-columns:repeat(auto-fit,minmax(16rem,1fr));gap:.75rem;">` |
| 68 | style-Attribut | literal/statisch | `<dl style="display:grid;grid-template-columns:max-content 1fr;gap:.35rem .75rem;margin-top:1rem;">` |
| 80 | style-Attribut | literal/statisch | `<div style="margin-top:1rem;">` |
| 101 | style-Attribut | literal/statisch | `<td style="font-family:monospace;word-break:break-all;">@asset.Sha256</td>` |
| 107 | style-Attribut | literal/statisch | `<p style="white-space:pre-wrap;">@_vm.Status.AvailableUpdate.ReleaseNotes</p>` |

### `FinanceManager.Web/Components/Pages/Setup/WellKnownSettingsTab.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 14 | style-Attribut | literal/statisch | `<h4 style="margin-top:0;">@Localizer["SetupWellKnown_Title"]</h4>` |

### `FinanceManager.Web/Components/Shared/AggregateBarChart.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 39 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span class="legend-item"><span class="legend-swatch" style="background:@l.Color;"></span>@l.Title</span>` |
| 44 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="chart" style="--bar-color:@(ViewModel?.PositiveColor ?? "#2d6cdf");--bar-neg:@(ViewModel?.NegativeColor ?? "#c94");--axis:@(ViewModel?.AxisColor ?? "#555");">` |
| 47 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="chart-skeleton" role="status" aria-live="polite" style="height:@(ViewModel?.BarsHeightPx ?? (ViewModel?.Compact == true ? 100 : 180))px;">` |
| 50 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="skeleton-bar" style="animation-delay:@(i*0.06)s"></div>` |
| 77 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bars-track" style="@(thinBars ? null : $"min-width:{GetBarTrackMinWidth()}px;")">` |
| 78 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bars-wrapper" style="height:@(barsHeight)px;">` |
| 99 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `style="height:@(h)px;@SeriesColorStyle(i)"></div>` |
| 111 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `style="height:@(h)px;"></div>` |

### `FinanceManager.Web/Components/Shared/AssignStatementOverlay.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 13 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.5rem;">` |
| 26 | style-Attribut | literal/statisch | `<div style="display:flex;justify-content:flex-end;gap:.5rem;">` |

### `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 12 | style-Attribut | literal/statisch | `<div style="opacity:.7;font-size:.8rem;">@Localizer["Loading"]</div>` |
| 16 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.6rem;align-items:center;flex-wrap:wrap;margin-bottom:.5rem;">` |
| 17 | style-Attribut | literal/statisch | `<label style="margin:0;">@Localizer["Filter_Category"]</label>` |
| 18 | style-Attribut | literal/statisch | `<select @bind="_selectedCategoryId" @bind:after="OnCategoryChanged" style="min-width:220px;">` |
| 25 | style-Attribut | literal/statisch | `<span style="font-size:.75rem;opacity:.7;">@string.Format(Localizer["Count"], Filtered.Count)</span>` |
| 28 | style-Attribut | literal/statisch | `<div id="@_dropId" data-category="@_selectedCategoryId" class="drop-upload" style="margin:.5rem 0 1rem 0;padding:1rem;border:1px dashed #555;border-radius:6px;background:#1c1c1c;display:flex;align-items:center;justify-content:space-between;gap:.75rem;flex-wrap:wrap;">` |
| 29 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;gap:.5rem;">` |
| 30 | style-Attribut | literal/statisch | `<svg class="icon" style="width:20px;height:20px;opacity:.8;"><use href="icons/sprite.svg#upload" /></svg>` |
| 31 | style-Attribut | literal/statisch | `<div style="opacity:.9;">` |
| 32 | style-Attribut | literal/statisch | `<div style="font-size:.9rem;">@Localizer["Upload_Hint"]</div>` |
| 33 | style-Attribut | literal/statisch | `<div style="font-size:.75rem;opacity:.8;">@Localizer["Upload_SubHint"]</div>` |
| 36 | style-Attribut | literal/statisch | `<label class="icon-btn" style="padding:.35rem .7rem;cursor:pointer;">` |
| 37 | style-Attribut | literal/statisch | `<InputFile OnChange="OnFilesSelected" multiple accept="@AcceptAttr" style="display:none;" />` |
| 39 | style-Attribut | literal/statisch | `<span style="margin-left:.35rem;">@Localizer["Btn_Upload"]</span>` |
| 45 | style-Attribut | literal/statisch | `<div class="error" style="margin-bottom:.75rem;">@_uploadError</div>` |
| 49 | style-Attribut | literal/statisch | `<div style="margin-bottom:.75rem;opacity:.8;">` |
| 55 | style-Attribut | literal/statisch | `<div id="@_listContainerId" class="table-responsive" style="max-height: 440px; overflow: auto;">` |
| 59 | style-Attribut | literal/statisch | `<th style="width:10rem;">@Localizer["Th_Uploaded"]</th>` |
| 61 | style-Attribut | literal/statisch | `<th style="width:8rem;text-align:right;">@Localizer["Th_Size"]</th>` |
| 62 | style-Attribut | literal/statisch | `<th style="width:12rem;">@Localizer["Th_Category"]</th>` |
| 63 | style-Attribut | literal/statisch | `<th style="width:10rem;">@Localizer["Th_Actions"]</th>` |
| 69 | style-Attribut | literal/statisch | `<tr><td colspan="6" style="opacity:.6;">@Localizer["NoEntries"]</td></tr>` |
| 88 | style-Attribut | literal/statisch | `<td style="text-align:right;">@FormatSize(a.SizeBytes)</td>` |
| 92 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.35rem;align-items:center;">` |
| 93 | style-Attribut | literal/statisch | `<select @bind="_editCategoryId" style="min-width:180px;">` |
| 110 | style-Attribut | literal/statisch | `<td style="white-space:nowrap;display:flex;gap:.25rem;">` |
| 131 | style-Attribut | literal/statisch | `<div id="@_sentinelId" style="height:1px;"></div>` |

### `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 10 | style-Attribut | literal/statisch | `<div class="card-infoboxes" style="display:flex;flex-direction:column;gap:.75rem;">` |
| 13 | style-Attribut | literal/statisch | `<section class="card-infobox" style="border:1px solid var(--border);border-radius:6px;padding:.75rem;background:var(--panel-bg);">` |
| 17 | style-Attribut | literal/statisch | `<h5 class="card-infobox-title" style="margin:0 0 .5rem 0;font-size:.9rem;font-weight:600;">@(Localizer?[box.TitleResourceKey] ?? box.TitleResourceKey)</h5>` |
| 24 | style-Attribut | literal/statisch | `<div class="card-infobox-main-label" style="font-size:.75rem;color:var(--muted);margin-bottom:.15rem;">@kv.MainValueLabel</div>` |
| 28 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="card-infobox-main" style="font-size:1.6rem;font-weight:600;@ToneStyle(kv.MainValueTone)">@kv.MainValue</div>` |
| 32 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="card-infobox-info" style="font-size:.8rem;margin-top:.15rem;@ToneStyle(kv.InfoTextTone)">@kv.InfoText</div>` |
| 36 | style-Attribut | literal/statisch | `<ul class="card-infobox-entries" style="list-style:none;margin:.5rem 0 0 0;padding:.5rem .6rem;display:flex;flex-direction:column;gap:.25rem;background:var(--bg-alt);border:1px solid var(--border);border-radius:6px;">` |
| 39 | style-Attribut | literal/statisch | `<li style="display:flex;justify-content:space-between;gap:.75rem;font-size:.8rem;">` |
| 40 | style-Attribut | literal/statisch | `<span class="entry-label" style="color:var(--muted);">@e.Label</span>` |
| 41 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span class="entry-value" style="font-weight:500;@ToneStyle(e.Tone)">@e.Value</span>` |
| 51 | style-Attribut | literal/statisch | `<div class="card-infobox-symbol" style="position:relative;width:fit-content;margin:0 auto;">` |
| 56 | style-Attribut | literal/statisch | `style="width:64px;height:64px;padding:0;border:1px solid var(--border);border-radius:8px;background:transparent;display:flex;align-items:center;justify-content:center;overflow:hidden;cursor:pointer;">` |
| 59 | style-Attribut | literal/statisch | `<img src="api/attachments/@sym.SymbolAttachmentId/download" alt="symbol" style="max-width:100%;max-height:100%;display:block;" />` |
| 63 | style-Attribut | literal/statisch | `<svg class="icon" style="width:24px;height:24px;opacity:.6;" aria-hidden="true"><use href="icons/sprite.svg#@sym.PlaceholderSymbol"></use></svg>` |
| 69 | style-Attribut | literal/statisch | `style="position:absolute;right:-.35rem;bottom:-.35rem;width:1.15rem;height:1.15rem;border-radius:50%;background:var(--panel-bg);border:1px solid var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);pointer-events:none;">` |
| 70 | style-Attribut | literal/statisch | `<svg class="icon" style="width:.65rem;height:.65rem;"><use href="icons/sprite.svg#edit" /></svg>` |
| 77 | style-Attribut | literal/statisch | `style="position:fixed;inset:0;z-index:20;"></div>` |
| 80 | style-Attribut | literal/statisch | `style="position:absolute;left:0;top:calc(100% + .25rem);z-index:30;min-width:11rem;background:var(--panel-bg);border:1px solid var(--border);border-radius:6px;padding:.25rem;box-shadow:0 4px 16px rgba(0,0,0,.35);display:flex;flex-direction:column;gap:.1rem;">` |
| 83 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<button type="button" class="menu-item" role="menuitem" style="@MenuItemStyle" @onclick="() => InvokeViewAsync(sym)">` |
| 84 | style-Attribut | literal/statisch | `<svg class="icon" style="width:14px;height:14px;"><use href="icons/sprite.svg#search" /></svg>` |
| 94 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<button type="button" class="menu-item" role="menuitem" style="@MenuItemStyle"` |
| 96 | style-Attribut | literal/statisch | `<svg class="icon" style="width:14px;height:14px;"><use href="icons/sprite.svg#upload" /></svg>` |
| 101 | style-Attribut | literal/statisch | `accept="image/*" style="display:none;" />` |
| 105 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<button type="button" class="menu-item" role="menuitem" style="@MenuItemStyle" @onclick="() => InvokeStandardAsync(sym)">` |
| 106 | style-Attribut | literal/statisch | `<svg class="icon" style="width:14px;height:14px;"><use href="icons/sprite.svg#image" /></svg>` |

### `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 9 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |
| 16 | style-Attribut | literal/statisch | `<div class="confirm-dialog-actions" style="display:flex;justify-content:flex-end;gap:.5rem;margin-top:1rem;">` |

### `FinanceManager.Web/Components/Shared/ContactMergePanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 10 | style-Attribut | literal/statisch | `<div class="contact-merge-panel" style="width:100%;box-sizing:border-box;">` |
| 11 | style-Attribut | literal/statisch | `<div class="hint" style="font-size:.92rem;opacity:.85;margin-bottom:.5rem;">@Localizer["Merge_Hint"]</div>` |
| 13 | style-Attribut | literal/statisch | `<div class="field" style="width:100%;margin-bottom:.5rem;">` |
| 14 | style-Attribut | literal/statisch | `<label style="display:block;font-size:.85rem;margin-bottom:.25rem;">@Localizer["Merge_Preference_Label"]</label>` |
| 15 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.75rem;align-items:center;margin-bottom:.5rem;">` |
| 16 | style-Attribut | literal/statisch | `<label style="display:flex;align-items:center;gap:.35rem;">` |
| 20 | style-Attribut | literal/statisch | `<label style="display:flex;align-items:center;gap:.35rem;">` |
| 27 | style-Attribut | literal/statisch | `<div class="field" style="width:100%;margin-bottom:.5rem;">` |
| 28 | style-Attribut | literal/statisch | `<input type="text" @bind="_filter" @bind:event="oninput" @bind:after="ApplyFilter" placeholder="@Localizer["Merge_FilterPlaceholder"]" style="width:100%;box-sizing:border-box;padding:.45rem;border:1px solid var(--border);background:transparent;color:inherit;" />` |
| 37 | style-Attribut | literal/statisch | `<div style="max-height:360px;overflow:auto;">` |
| 54 | style-Attribut | literal/statisch | `<div class="error" style="margin-top:.5rem;">@_error</div>` |

### `FinanceManager.Web/Components/Shared/DonutChart.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 52 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span class="donut-swatch" style="background:@GetColor(entry.Index)"></span>` |

### `FinanceManager.Web/Components/Shared/EmbeddedPanelHost.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 13 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;">` |

### `FinanceManager.Web/Components/Shared/LinkedIbansPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 4 | style-Attribut | literal/statisch | `<div class="linked-ibans-panel" style="margin-top:1.25rem;">` |
| 5 | style-Attribut | literal/statisch | `<table class="fm-table card card-table" style="width:100%;">` |
| 8 | style-Attribut | literal/statisch | `<th colspan="2" style="text-align:left;padding:.5rem .6rem;font-weight:700;font-size:1rem;border-bottom:1px solid var(--border);">` |
| 17 | style-Attribut | literal/statisch | `<td colspan="2" style="padding:.5rem .6rem;color:var(--muted);font-style:italic;">` |
| 28 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;font-family:monospace;">@iban</td>` |
| 29 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 31 | style-Attribut | literal/statisch | `style="font-size:.8rem;padding:.2rem .6rem;"` |
| 41 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;">` |
| 50 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;text-align:right;white-space:nowrap;">` |
| 52 | style-Attribut | literal/statisch | `style="font-size:.8rem;padding:.2rem .6rem;"` |

### `FinanceManager.Web/Components/Shared/MassBookingOptionsPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 5 | style-Attribut | literal/statisch | `<div style="padding:1rem;min-width:320px;">` |
| 6 | style-Attribut | literal/statisch | `<h3 style="margin-top:0;margin-bottom:0.5rem;">@((OverlayTitle != null) ? OverlayTitle : (Localizer?["MassBooking_Title"] ?? "Mass booking options"))</h3>` |
| 8 | style-Attribut | literal/statisch | `<div style="margin-top:.75rem;">` |
| 9 | style-Attribut | literal/statisch | `<label style="display:flex;align-items:center;gap:.5rem;">` |
| 15 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;">` |
| 16 | style-Attribut | literal/statisch | `<label style="display:flex;align-items:center;gap:.5rem;">` |
| 22 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;">` |
| 23 | style-Attribut | literal/statisch | `<label style="display:flex;align-items:center;gap:.5rem;">` |
| 29 | style-Attribut | literal/statisch | `<div style="display:flex;justify-content:flex-end;gap:.5rem;margin-top:1rem;">` |

### `FinanceManager.Web/Components/Shared/McpAccessCreateWizard.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 8 | style-Attribut | literal/statisch | `<div class="mcp-wizard" style="display:flex;flex-direction:column;gap:.9rem;max-width:44rem;">` |
| 11 | style-Attribut | literal/statisch | `<div style="padding:.6rem .75rem;border:1px solid var(--border,#444);border-radius:6px;color:var(--muted);">` |
| 14 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |
| 20 | style-Attribut | literal/statisch | `<div class="mcp-wizard-steps" style="display:flex;gap:.75rem;font-size:.9rem;color:var(--muted);">` |
| 21 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span style="@(StepStyle(0))">1. @L["McpWizard_Step_MasterData"]</span>` |
| 22 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span style="@(StepStyle(1))">2. @L["McpWizard_Step_Level"]</span>` |
| 23 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span style="@(StepStyle(2))">3. @L["McpWizard_Step_Token"]</span>` |
| 28 | style-Attribut | literal/statisch | `<div style="color:#e66;padding:.5rem;border:1px solid rgba(230,102,102,.2);background:rgba(230,102,102,.04);border-radius:4px;">@_error</div>` |
| 33 | style-Attribut | literal/statisch | `<div style="padding:.6rem .75rem;border:1px solid rgba(230,160,60,.35);background:rgba(230,160,60,.05);border-radius:6px;">` |
| 40 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.6rem;">` |
| 41 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.25rem;">` |
| 45 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.25rem;">` |
| 52 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.6rem;margin-top:.5rem;">` |
| 53 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.25rem;">` |
| 57 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.25rem;">` |
| 60 | style-Attribut | literal/statisch | `<small style="color:var(--muted);">@L["Mcp_Card_AllowedIpRanges_Hint"]</small>` |
| 68 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.5rem;">` |
| 74 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `style="text-align:left;padding:.6rem .75rem;border-radius:6px;border:1px solid @(selected ? "var(--accent,#6cf)" : "var(--border,#444)");background:@(selected ? "rgba(100,160,255,.10)" : "var(--panel-bg,transparent)");color:var(--text,#e2e6ea);cursor:pointer;"` |
| 76 | style-Attribut | literal/statisch | `<div style="font-weight:600;color:var(--text,#e2e6ea);">@LevelName(lvl)</div>` |
| 77 | style-Attribut | literal/statisch | `<div style="font-size:.9rem;color:var(--muted);margin-top:.15rem;">@LevelDescription(lvl)</div>` |
| 83 | style-Attribut | literal/statisch | `<fieldset style="border:1px solid var(--border,#444);border-radius:6px;padding:.6rem .75rem;">` |
| 84 | style-Attribut | literal/statisch | `<legend style="padding:0 .4rem;">@L["McpWizard_ApprovalMode"]</legend>` |
| 85 | style-Attribut | literal/statisch | `<label style="display:flex;gap:.5rem;align-items:flex-start;margin-bottom:.35rem;">` |
| 89 | style-Attribut | literal/statisch | `<small style="display:block;color:var(--muted);">@L["Mcp_ApprovalModeDesc_PerAction"]</small>` |
| 92 | style-Attribut | literal/statisch | `<label style="display:flex;gap:.5rem;align-items:flex-start;">` |
| 96 | style-Attribut | literal/statisch | `<small style="display:block;color:var(--muted);">@L["Mcp_ApprovalModeDesc_PreApproved"]</small>` |
| 99 | style-Attribut | literal/statisch | `<label style="display:flex;gap:.5rem;align-items:flex-start;">` |
| 103 | style-Attribut | literal/statisch | `<small style="display:block;color:var(--muted);">@L["Mcp_ApprovalModeDesc_Granular"]</small>` |
| 106 | style-Attribut | literal/statisch | `<small style="display:block;color:var(--muted);margin-top:.4rem;">@L["Mcp_Approval_KillSwitchHint"]</small>` |
| 120 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 8 | style-Attribut | literal/statisch | `<div class="mcp-access-extras" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 9 | style-Attribut | literal/statisch | `<div class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;color:var(--muted);">` |
| 16 | style-Attribut | literal/statisch | `<div class="mcp-access-extras" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 21 | style-Attribut | literal/statisch | `<div role="alert" style="padding:.6rem .9rem;border:1px solid rgba(230,160,60,.5);background:rgba(230,160,60,.08);border-radius:6px;">` |
| 26 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 27 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_Token"]</h4>` |
| 30 | style-Attribut | literal/statisch | `<div style="padding:.5rem .75rem;margin-bottom:.5rem;border:1px solid rgba(230,160,60,.35);background:rgba(230,160,60,.05);border-radius:6px;">` |
| 34 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:1rem;font-size:.95rem;">` |
| 36 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Token_IssuedUtc"]</span>` |
| 40 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Token_Status"]</span>` |
| 44 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);font-size:.9rem;">@L["Mcp_Token_NoPlaintext"]</div>` |
| 47 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;">` |
| 53 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 54 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_Rights"]</h4>` |
| 55 | style-Attribut | literal/statisch | `<div style="margin-bottom:.4rem;">` |
| 56 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Rights_Level"]</span>` |
| 59 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.9rem;margin-bottom:.5rem;">` |
| 65 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 66 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_StatusActions"]</h4>` |
| 67 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;">` |
| 81 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">@L["Mcp_StatusActions_Hint"]</div>` |
| 84 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 85 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_Usage"]</h4>` |
| 86 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:1rem;font-size:.95rem;">` |
| 88 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Card_LastUsedUtc"]</span>` |
| 96 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">@L["Mcp_Usage_Empty"]</div>` |
| 100 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:1.25rem;margin-top:.6rem;font-size:.95rem;">` |
| 102 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Usage_TotalCalls"]</span>` |
| 106 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Usage_Success"]</span>` |
| 110 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Usage_Failed"]</span>` |
| 114 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Usage_FailureRate"]</span>` |
| 120 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Usage_LastCall"]</span>` |
| 127 | style-Attribut | literal/statisch | `<div style="margin-top:.6rem;">` |
| 128 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Usage_TopTools"]</span>` |
| 129 | style-Attribut | literal/statisch | `<div style="margin-top:.2rem;">` |
| 132 | style-Attribut | literal/statisch | `<span style="display:inline-block;margin:.1rem .3rem .1rem 0;padding:.1rem .45rem;border:1px solid var(--border,#555);border-radius:10px;font-size:.8rem;">` |
| 141 | style-Attribut | literal/statisch | `<div style="margin-top:.6rem;">` |
| 142 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Usage_RecentCalls"]</span>` |
| 143 | style-Attribut | literal/statisch | `<div style="margin-top:.2rem;font-size:.85rem;">` |
| 146 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.6rem;padding:.15rem 0;border-top:1px solid var(--border,#333);">` |
| 147 | style-Attribut | literal/statisch | `<span style="color:var(--muted);min-width:8.5rem;">@r.Utc.ToString("g")</span>` |
| 149 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span style="color:@(r.ResultStatus == "Success" ? "var(--muted)" : "#e6a03c");">@McpAuditText.Result(L, r.ResultStatus)</span>` |
| 157 | style-Attribut | literal/statisch | `<div style="margin-top:.6rem;">` |
| 162 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 163 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_Monitoring"]</h4>` |
| 166 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:1.25rem;font-size:.95rem;">` |
| 168 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Monitor_Pending"]</span>` |
| 172 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Monitor_Approved"]</span>` |
| 178 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Monitor_OldestPending"]</span>` |
| 183 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Monitor_Last24h"]</span>` |
| 186 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.8rem;">(@mon.FailureRateLast24h.ToString("P0"))</span>` |
| 190 | style-Attribut | literal/statisch | `<div style="margin-top:.35rem;color:var(--muted);font-size:.8rem;">` |
| 196 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.85rem;">@L["Mcp_Monitor_Empty"]</div>` |

### `FinanceManager.Web/Components/Shared/McpApprovalsPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 9 | style-Attribut | literal/statisch | `<div class="mcp-approvals" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 13 | style-Attribut | literal/statisch | `<div class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;color:var(--muted);">` |
| 24 | style-Attribut | literal/statisch | `<div role="alert" style="padding:.6rem .9rem;border:1px solid rgba(230,160,60,.5);background:rgba(230,160,60,.08);border-radius:6px;">` |
| 30 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 31 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:.75rem;align-items:end;">` |
| 32 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.4rem;">` |
| 33 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<button type="button" class="btn" style="@(!Provider.ShowHistory ? "border-color:var(--accent,#4c8dff);" : string.Empty)"` |
| 35 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<button type="button" class="btn" style="@(Provider.ShowHistory ? "border-color:var(--accent,#4c8dff);" : string.Empty)"` |
| 40 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 41 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpApproval_Filter_Status"]</span>` |
| 42 | style-Attribut | literal/statisch | `<select class="card-input" style="min-width:10rem;" value="@(Provider.FilterStatus?.ToString() ?? string.Empty)" @onchange="OnStatusChanged">` |
| 51 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 52 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_Access"]</span>` |
| 53 | style-Attribut | literal/statisch | `<select class="card-input" style="min-width:11rem;" value="@(Provider.FilterAccessId?.ToString() ?? string.Empty)" @onchange="OnAccessChanged">` |
| 61 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 62 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_Tool"]</span>` |
| 63 | style-Attribut | literal/statisch | `<input class="card-input" style="width:12rem;" placeholder="fm_*" value="@Provider.FilterToolName" @onchange="OnToolChanged" />` |
| 73 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.6rem 1rem;display:flex;gap:.5rem;align-items:center;">` |
| 81 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.6rem 1rem;font-size:.85rem;">` |
| 85 | style-Attribut | literal/statisch | `<div style="color:#e66;"><code>@item.RequestId</code>: @ErrText(item.ErrorCode)</div>` |
| 91 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 94 | style-Attribut | literal/statisch | `<div style="color:var(--muted);">@L["General_Loading"]</div>` |
| 98 | style-Attribut | literal/statisch | `<div style="color:var(--muted);">@(Provider.ShowHistory ? L["McpApproval_History_Empty"].Value : L["McpApproval_Inbox_Empty"].Value)</div>` |
| 107 | style-Attribut | literal/statisch | `<div style="border-top:1px solid var(--border,#333);padding:.4rem 0;">` |
| 108 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;align-items:center;">` |
| 113 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.85rem;min-width:8rem;">@r.RequestedUtc.ToString("g")</span>` |
| 114 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span style="font-size:.75rem;padding:.05rem .4rem;border:1px solid var(--border,#555);border-radius:10px;color:@StatusColor(r.Status);">` |
| 119 | style-Attribut | literal/statisch | `<span style="font-size:.75rem;padding:.05rem .4rem;border:1px solid #a33;border-radius:10px;color:#e88;">@L["McpApproval_Destructive"]</span>` |
| 124 | style-Attribut | literal/statisch | `<span>@r.McpAccessName · @ToolText(r.ToolName): <span style="color:var(--muted);">@EffectText(r)</span></span>` |
| 127 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span style="font-size:.8rem;color:@(remaining < TimeSpan.FromHours(24) ? "#e6a03c" : "var(--muted)");">` |
| 131 | style-Attribut | literal/statisch | `<span style="margin-left:auto;color:var(--muted);font-size:.8rem;cursor:pointer;" @onclick="@(() => Provider.ToggleDetailsAsync(r.Id))">` |
| 140 | style-Attribut | literal/statisch | `<div style="margin:.4rem 0 .4rem 2rem;font-size:.9rem;">` |
| 141 | style-Attribut | literal/statisch | `<table style="border-collapse:collapse;">` |
| 143 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_RequestId"]</td><td><code>@d.Id</code></td></tr>` |
| 144 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_Access"]</td><td>@d.McpAccessName</td></tr>` |
| 145 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_Tool"]</td><td><code>@d.ToolName</code> · @d.ActionKey</td></tr>` |
| 146 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_Kind"]</td><td>@KindText(d.EffectPreview?.Kind ?? "generic")</td></tr>` |
| 149 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["Mcp_Card_ExpiresUtc"]</td><td>@d.ExpiresUtc.ToString("g")</td></tr>` |
| 153 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_DecisionNote"]</td><td>@d.DecisionNote</td></tr>` |
| 157 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_Failure"]</td><td>@ErrText(d.FailureReason)</td></tr>` |
| 159 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_CorrelationId"]</td>` |
| 166 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;">` |
| 167 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpApproval_Detail_ReasonText"]</span>` |
| 168 | style-Attribut | literal/statisch | `<div style="border-left:3px solid #e6a03c;padding:.2rem .6rem;font-style:italic;">@d.ReasonText</div>` |
| 174 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpApproval_Detail_Effect"]</div>` |
| 175 | style-Attribut | literal/statisch | `<table class="fm-table" style="margin-top:.25rem;">` |
| 179 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;"><code>@f.Name</code></td><td>@(f.Value ?? "—")</td></tr>` |
| 184 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpAudit_Detail_Payload"]</div>` |
| 185 | style-Attribut | literal/statisch | `<pre style="margin:.25rem 0 0;padding:.5rem;border:1px solid var(--border,#444);border-radius:6px;overflow:auto;max-height:12rem;font-size:.8rem;">@d.ParameterSnapshot</pre>` |
| 189 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpApproval_Detail_Result"]</div>` |
| 190 | style-Attribut | literal/statisch | `<pre style="margin:.25rem 0 0;padding:.5rem;border:1px solid var(--border,#444);border-radius:6px;overflow:auto;max-height:10rem;font-size:.8rem;">@d.ExecutionResult</pre>` |
| 195 | style-Attribut | literal/statisch | `<div style="margin-top:.6rem;display:flex;flex-wrap:wrap;gap:.5rem;align-items:center;">` |
| 199 | style-Attribut | literal/statisch | `<input class="card-input" style="flex:1;min-width:14rem;" placeholder="@L["McpApproval_Comment_Placeholder"].Value"` |
| 202 | style-Attribut | literal/statisch | `<div style="font-size:.8rem;color:var(--muted);margin-top:.25rem;">@L["McpApproval_Comment_Hint"]</div>` |
| 208 | style-Attribut | literal/statisch | `<div style="margin:.4rem 0 .4rem 2rem;color:var(--muted);">@L["General_Loading"]</div>` |
| 215 | style-Attribut | literal/statisch | `<div style="margin-top:.6rem;">` |

### `FinanceManager.Web/Components/Shared/McpAuditPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 10 | style-Attribut | literal/statisch | `<div class="mcp-audit" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 14 | style-Attribut | literal/statisch | `<div class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;color:var(--muted);">` |
| 21 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 22 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["McpAudit_Section_Filters"]</h4>` |
| 23 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:.75rem;align-items:end;">` |
| 24 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 25 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_Access"]</span>` |
| 26 | style-Attribut | literal/statisch | `<select class="card-input" style="min-width:11rem;" value="@(Provider.FilterAccessId?.ToString() ?? string.Empty)" @onchange="OnAccessChanged">` |
| 38 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 39 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_Category"]</span>` |
| 40 | style-Attribut | literal/statisch | `<select class="card-input" style="min-width:10rem;" value="@(Provider.FilterCategory?.ToString() ?? string.Empty)" @onchange="OnCategoryChanged">` |
| 48 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 49 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_Result"]</span>` |
| 50 | style-Attribut | literal/statisch | `<select class="card-input" style="min-width:9rem;" value="@(Provider.FilterResult ?? string.Empty)" @onchange="OnResultChanged">` |
| 58 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 59 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_Tool"]</span>` |
| 60 | style-Attribut | literal/statisch | `<input class="card-input" style="width:11rem;" placeholder="fm_*" value="@Provider.FilterToolName" @onchange="OnToolChanged" />` |
| 62 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 63 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_From"]</span>` |
| 66 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 67 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_To"]</span>` |
| 70 | style-Attribut | literal/statisch | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 71 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["McpAudit_Filter_CorrelationId"]</span>` |
| 72 | style-Attribut | literal/statisch | `<input class="card-input" style="width:15rem;" value="@_correlationText" @onchange="OnCorrelationChanged" />` |
| 75 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;margin-top:.6rem;align-items:center;">` |
| 78 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<button type="button" class="btn" style="@(Provider.OnlyDenied ? "border-color:var(--accent,#4c8dff);" : string.Empty)" @onclick="ToggleDeniedAsync">@L["McpAudit_Filter_OnlyDenied"]</button>` |
| 83 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 84 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["McpAudit_Section_Integrity"]</h4>` |
| 85 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;align-items:center;">` |
| 96 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:#7cc37c;">@string.Format(L["McpAudit_Integrity_Intact"].Value, v.EntriesChecked)</div>` |
| 100 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:#e66;">` |
| 105 | style-Attribut | literal/statisch | `<div style="margin-top:.25rem;color:#e66;font-size:.9rem;">` |
| 118 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 119 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["McpAudit_Section_Timeline"]</h4>` |
| 122 | style-Attribut | literal/statisch | `<div style="color:var(--muted);">@L["General_Loading"]</div>` |
| 126 | style-Attribut | literal/statisch | `<div style="color:var(--muted);">@L["McpAudit_Empty"]</div>` |
| 132 | style-Attribut | literal/statisch | `<div style="margin:.6rem 0 .25rem;color:var(--muted);font-size:.85rem;font-weight:600;">` |
| 138 | style-Attribut | literal/statisch | `<div style="border-top:1px solid var(--border,#333);padding:.35rem 0;">` |
| 139 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;align-items:baseline;cursor:pointer;"` |
| 141 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.85rem;min-width:4.5rem;">@e.Utc.ToString("T")</span>` |
| 142 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span style="font-size:.75rem;padding:.05rem .4rem;border:1px solid var(--border,#555);border-radius:10px;color:@McpAuditText.CategoryColor(e.Category);">` |
| 146 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span style="font-size:.8rem;color:@(e.ResultStatus == "Success" ? "var(--muted)" : "#e6a03c");">` |
| 149 | style-Attribut | literal/statisch | `<span style="margin-left:auto;color:var(--muted);font-size:.8rem;">` |
| 157 | style-Attribut | literal/statisch | `<div style="margin:.4rem 0 .4rem 5rem;font-size:.9rem;">` |
| 158 | style-Attribut | literal/statisch | `<table style="border-collapse:collapse;">` |
| 162 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">Tool</td><td><code>@d.ToolName</code>@(d.CatalogVersion is not null ? $" ({d.CatalogVersion})" : string.Empty)</td></tr>` |
| 166 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Filter_Access"]</td>` |
| 181 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_CorrelationId"]</td><td><code>@corr</code></td></tr>` |
| 185 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_SourceIp"]</td><td>@d.SourceIp</td></tr>` |
| 189 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Duration"]</td><td>@dur ms</td></tr>` |
| 193 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Affected"]</td><td>@aff</td></tr>` |
| 199 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Request"]</td><td><code>@req</code></td></tr>` |
| 203 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;vertical-align:top;">@L["McpAudit_Detail_References"]</td>` |
| 212 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Hash"]</td><td><code style="word-break:break-all;">@d.EntryHash</code></td></tr>` |
| 212 | style-Attribut | literal/statisch | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Hash"]</td><td><code style="word-break:break-all;">@d.EntryHash</code></td></tr>` |
| 217 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpAudit_Detail_Changes"]</div>` |
| 218 | style-Attribut | literal/statisch | `<table class="fm-table" style="margin-top:.25rem;width:100%;">` |
| 221 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpAudit_Changes_EntityType"]</th>` |
| 222 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpAudit_Changes_EntityId"]</th>` |
| 223 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpAudit_Changes_Field"]</th>` |
| 224 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpAudit_Changes_Old"]</th>` |
| 225 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpAudit_Changes_New"]</th>` |
| 244 | style-Attribut | literal/statisch | `<td style="word-break:break-all;">@(c.OldValue ?? "—")</td>` |
| 245 | style-Attribut | literal/statisch | `<td style="word-break:break-all;">@(c.NewValue ?? "—")</td>` |
| 253 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpAudit_Detail_Payload"]</div>` |
| 254 | style-Attribut | literal/statisch | `<pre style="margin:.25rem 0 0;padding:.5rem;border:1px solid var(--border,#444);border-radius:6px;overflow:auto;max-height:16rem;font-size:.8rem;">@d.PayloadJson</pre>` |
| 260 | style-Attribut | literal/statisch | `<div style="margin:.4rem 0 .4rem 5rem;color:var(--muted);">@L["General_Loading"]</div>` |
| 268 | style-Attribut | literal/statisch | `<div style="margin-top:.6rem;">` |

### `FinanceManager.Web/Components/Shared/McpRightsEditor.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 31 | style-Attribut | literal/statisch | `<div style="margin-bottom:.6rem;">` |
| 32 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@L["Mcp_Rights_ApprovalMode"]</span>` |
| 34 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.85rem;margin-top:.15rem;">` |
| 37 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.85rem;margin-top:.15rem;">` |
| 45 | style-Attribut | literal/statisch | `<div class="mcp-grants-section" style="margin-bottom:1rem;border:1px solid var(--border,#444);border-radius:6px;padding:.6rem .75rem;">` |
| 46 | style-Attribut | literal/statisch | `<h5 style="margin:0 0 .4rem 0;">` |
| 53 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.85rem;margin-bottom:.4rem;">` |
| 56 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.85rem;margin-bottom:.5rem;">` |
| 61 | style-Attribut | literal/statisch | `<div class="mcp-grants-mode-conflict" style="color:var(--warning,#b58900);font-size:.85rem;margin-bottom:.5rem;">` |
| 65 | style-Attribut | literal/statisch | `<div style="overflow-x:auto;">` |
| 66 | style-Attribut | literal/statisch | `<table class="fm-table" style="font-size:.85rem;border-collapse:collapse;">` |
| 69 | style-Attribut | literal/statisch | `<th style="text-align:left;padding:.25rem .4rem;">@L["Mcp_Rights_DataType"]</th>` |
| 72 | style-Attribut | literal/statisch | `<th style="text-align:center;padding:.25rem .4rem;">@McpAccessText.RightKind(L, r)</th>` |
| 85 | style-Attribut | literal/statisch | `<td style="padding:.25rem .4rem;">@McpAccessText.DataType(L, dt.DataType)</td>` |
| 88 | style-Attribut | literal/statisch | `<td style="text-align:center;padding:.15rem .3rem;">` |
| 100 | style-Attribut | literal/statisch | `<span style="opacity:.35;">—</span>` |
| 111 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">@L["Mcp_Grants_EditHint"]</div>` |
| 122 | style-Attribut | literal/statisch | `<div style="margin-bottom:.35rem;">` |
| 126 | style-Attribut | literal/statisch | `<div style="overflow-x:auto;">` |
| 127 | style-Attribut | literal/statisch | `<table class="fm-table" style="font-size:.85rem;border-collapse:collapse;">` |
| 130 | style-Attribut | literal/statisch | `<th style="text-align:left;padding:.25rem .4rem;">@L["Mcp_Rights_DataType"]</th>` |
| 133 | style-Attribut | literal/statisch | `<th style="text-align:center;padding:.25rem .4rem;">` |
| 134 | style-Attribut | literal/statisch | `@McpAccessText.RightKind(L, r)<span class="icon-btn" role="img" aria-label="@McpAccessText.RightKind(L, r)" title="@McpAccessText.RightKindInfo(L, r)" style="display:inline-block;vertical-align:text-bottom;margin-left:.2rem;cursor:help;opacity:.55;"><svg style="width:.85rem;height:.85rem;"><use href="icons/sprite.svg#info" /></svg></span>` |
| 134 | style-Attribut | literal/statisch | `@McpAccessText.RightKind(L, r)<span class="icon-btn" role="img" aria-label="@McpAccessText.RightKind(L, r)" title="@McpAccessText.RightKindInfo(L, r)" style="display:inline-block;vertical-align:text-bottom;margin-left:.2rem;cursor:help;opacity:.55;"><svg style="width:.85rem;height:.85rem;"><use href="icons/sprite.svg#info" /></svg></span>` |
| 143 | style-Attribut | literal/statisch | `<td style="padding:.25rem .4rem;">@McpAccessText.DataType(L, dt.DataType)</td>` |
| 147 | style-Attribut | literal/statisch | `<td style="text-align:center;padding:.15rem .3rem;">` |
| 159 | style-Attribut | literal/statisch | `<span title="@L[LockedReasonKey(dt.DataType, r)]" style="opacity:.35;">—</span>` |
| 169 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">` |
| 172 | style-Attribut | literal/statisch | `<div style="margin-top:.25rem;color:var(--muted);font-size:.85rem;">` |
| 178 | style-Attribut | literal/statisch | `<div class="mcp-matrix-level-conflict" style="margin-top:.5rem;color:var(--warning,#b58900);font-size:.85rem;">` |
| 183 | style-Attribut | literal/statisch | `<div style="margin-top:.6rem;display:flex;flex-wrap:wrap;gap:.5rem;align-items:center;">` |
| 189 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Matrix_ReadOnly"]</span>` |
| 193 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Matrix_EditHint"]</span>` |
| 197 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Matrix_ReadOnly"]</span>` |
| 207 | style-Attribut | literal/statisch | `<table class="fm-table" style="width:100%;font-size:.9rem;">` |
| 210 | style-Attribut | literal/statisch | `<th style="text-align:left;padding:.25rem .4rem;">@L["Mcp_Rights_DataType"]</th>` |
| 211 | style-Attribut | literal/statisch | `<th style="text-align:left;padding:.25rem .4rem;">@L["Mcp_Rights_Right"]</th>` |
| 218 | style-Attribut | literal/statisch | `<td style="padding:.25rem .4rem;">@McpAccessText.DataType(L, scope.DataType)</td>` |
| 219 | style-Attribut | literal/statisch | `<td style="padding:.25rem .4rem;">@McpAccessText.RightKind(L, scope.Right)</td>` |
| 227 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.9rem;">@L["Mcp_Rights_Empty"]</div>` |
| 229 | style-Attribut | literal/statisch | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">@L["Mcp_Rights_CapHint"]</div>` |
| 233 | style-Attribut | literal/statisch | `<div class="mcp-filters-section" style="margin-top:1rem;">` |
| 234 | style-Attribut | literal/statisch | `<h5 style="margin:0 0 .4rem 0;">` |
| 241 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.85rem;margin-bottom:.4rem;">` |
| 244 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.85rem;margin-bottom:.5rem;">` |
| 249 | style-Attribut | literal/statisch | `<div class="mcp-filters-newscopes-hint" style="color:var(--muted);font-size:.85rem;margin-bottom:.5rem;">` |
| 259 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.9rem;">@L["Mcp_Filters_NeedsIndividual"]</div>` |
| 270 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<details data-mcp-removed-row="@rowRemovedText" style="border:1px solid var(--border,#444);border-radius:6px;padding:.5rem .75rem;margin-bottom:.4rem;opacity:@rowOpacity;">` |
| 271 | style-Attribut | literal/statisch | `<summary style="cursor:pointer;">` |
| 273 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-size:.85rem;">(@filterCount @L["Mcp_Filters_Set"])</span>` |
| 276 | style-Attribut | literal/statisch | `<span class="mcp-filter-row-removed" style="color:var(--warning,#b58900);font-size:.85rem;margin-left:.4rem;">` |
| 281 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.5rem;margin-top:.5rem;">` |
| 284 | style-Attribut | literal/statisch | `<fieldset style="border:none;padding:0;margin:0;">` |
| 285 | style-Attribut | literal/statisch | `<legend style="font-size:.85rem;color:var(--muted);padding:0;">` |
| 288 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:.35rem .9rem;">` |
| 291 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<label style="display:flex;gap:.3rem;align-items:center;font-size:.9rem;color:@(opt.Known ? "inherit" : "var(--muted)");">` |
| 305 | style-Attribut | literal/statisch | `<div style="color:var(--muted);font-size:.8rem;">@L["Mcp_Filters_Unclassified"]</div>` |

### `FinanceManager.Web/Components/Shared/McpSecurityOverviewPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 8 | style-Attribut | literal/statisch | `<div class="mcp-security" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 11 | style-Attribut | literal/statisch | `<div class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;color:var(--muted);">` |
| 18 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 19 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Settings"]</h4>` |
| 20 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.5rem;">` |
| 21 | style-Attribut | literal/statisch | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;">` |
| 26 | style-Attribut | literal/statisch | `<small style="display:block;color:var(--muted);">@L["McpSecurity_Settings_Enabled_Hint"]</small>` |
| 29 | style-Attribut | literal/statisch | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;">` |
| 34 | style-Attribut | literal/statisch | `<small style="display:block;color:var(--muted);">@L["McpSecurity_Settings_WriteAccess_Hint"]</small>` |
| 42 | style-Attribut | literal/statisch | `<div style="font-size:.85rem;color:var(--muted);margin-top:.4rem;">@L["McpSecurity_Switches_Hint"]</div>` |
| 46 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 47 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Aggregates"]</h4>` |
| 48 | style-Attribut | literal/statisch | `<div style="display:flex;flex-wrap:wrap;gap:1rem;">` |
| 59 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 60 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Accesses"]</h4>` |
| 63 | style-Attribut | literal/statisch | `<div style="color:var(--muted);">@L["McpSecurity_Accesses_Empty"]</div>` |
| 67 | style-Attribut | literal/statisch | `<table class="fm-table" style="width:100%;">` |
| 70 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpList_Th_Name"]</th>` |
| 71 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpSecurity_Col_Owner"]</th>` |
| 72 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpList_Th_Level"]</th>` |
| 73 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpList_Th_Status"]</th>` |
| 74 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpList_Th_LastUsed"]</th>` |
| 75 | style-Attribut | literal/statisch | `<th style="text-align:left;">@L["McpSecurity_Col_Pending"]</th>` |
| 96 | style-Attribut | literal/statisch | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 97 | style-Attribut | literal/statisch | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Events"]</h4>` |
| 100 | style-Attribut | literal/statisch | `<div style="color:var(--muted);">@L["McpSecurity_Events_Empty"]</div>` |
| 106 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.6rem;font-size:.9rem;border-top:1px solid var(--border,#333);padding:.25rem 0;">` |
| 107 | style-Attribut | literal/statisch | `<span style="color:var(--muted);min-width:9rem;">@e.Utc.ToString("g")</span>` |
| 108 | style-Attribut | literal/statisch | `<span style="min-width:9rem;">@e.EventType</span>` |
| 109 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@e.ResultStatus</span>` |
| 110 | style-Attribut | literal/statisch | `<span style="color:var(--muted);">@e.McpAccessName</span>` |
| 113 | style-Attribut | literal/statisch | `<span style="color:var(--muted);"><code>@e.SourceIp</code></span>` |
| 122 | style-Attribut | literal/statisch | `<div style="color:var(--muted);">@L["General_Loading"]</div>` |

### `FinanceManager.Web/Components/Shared/McpTokenDisplayPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 5 | style-Attribut | literal/statisch | `<div class="mcp-token-panel" style="display:flex;flex-direction:column;gap:.75rem;max-width:36rem;">` |
| 8 | style-Attribut | literal/statisch | `<div class="mcp-token-warning" style="padding:.6rem .75rem;border:1px solid rgba(230,160,60,.45);background:rgba(230,160,60,.08);border-radius:6px;">` |
| 10 | style-Attribut | literal/statisch | `<div style="margin-top:.25rem;">@L["McpToken_OnceWarning_Message"]</div>` |
| 15 | style-Attribut | literal/statisch | `<div class="mcp-token-tls" style="padding:.6rem .75rem;border:1px solid rgba(230,160,60,.35);background:rgba(230,160,60,.05);border-radius:6px;">` |
| 20 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;align-items:center;">` |
| 21 | style-Attribut | literal/statisch | `<input class="card-input" style="flex:1;font-family:monospace;" readonly value="@PlainTextToken" />` |
| 25 | style-Attribut | literal/statisch | `<label style="display:flex;gap:.5rem;align-items:center;">` |
| 30 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |
| 37 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Shared/MiniBarChart.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 14 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="mini-bar-chart-bars" style="height:@(HeightPx)px;">` |
| 20 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="mini-bar-chart-bar positive" style="height:@(h)px;"></div>` |
| 30 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="mini-bar-chart-bar negative" style="height:@(h)px;"></div>` |

### `FinanceManager.Web/Components/Shared/MonthlyBudgetKpi.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 304 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="budget-kpi" @onclick="OnClick" @onkeydown="OnKeyDown" tabindex="0" role="link" style="@(EditMode ? string.Empty : "cursor:pointer;")">` |
| 307 | style-Attribut | literal/statisch | `<div class="error" style="margin-bottom:0;">@Localizer["Error_Unhandled"]</div>` |
| 333 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="budget-side income" style=@($"width:{(IncomePct * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%") @onmouseenter="OnIncomeEnter" @onmouseleave="OnIncomeLeave">` |
| 336 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="budget-fill" style=@($"width:{(IncomeProgress * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%")></div>` |
| 367 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="budget-side expense" style=@($"width:{(ExpensePct * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%") @onmouseenter="OnExpenseEnter" @onmouseleave="OnExpenseLeave">` |
| 370 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="budget-fill" style=@($"width:{(ExpenseProgress * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%")></div>` |
| 377 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="@SaldoMarkerClass" style="left:@((MarkerPos * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%;"></div>` |
| 378 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="@SollMarkerClass" style="left:@((SollMarkerPos * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%;"></div>` |
| 379 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<label class="@SollMarkerLabelClass" style="left:@((SollMarkerLabelPos * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%;">@SollErgebnisText€ (@Localizer["Kpi_MonthlyBudget_LabelExpected"])</label>` |
| 392 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="kpi-amount budget-result @ResultTextClass" style="left:@((ResultLabelLeft * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%;">` |

### `FinanceManager.Web/Components/Shared/OverlayHost.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 11 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="split-dialog" style="max-width:@GetOverlayMaxWidth();" @onclick:stopPropagation="true">` |
| 12 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |

### `FinanceManager.Web/Components/Shared/PortfolioBarLineChart.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 12 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `role="img" aria-label="@AriaLabel" style="height:@(HeightPx)px;">` |

### `FinanceManager.Web/Components/Shared/PortfolioGroupedBarChart.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 12 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `role="img" aria-label="@AriaLabel" style="height:@(HeightPx)px;">` |

### `FinanceManager.Web/Components/Shared/PostingRulesPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 6 | style-Attribut | literal/statisch | `<div class="posting-rules-panel" style="overflow-x:auto;">` |
| 7 | style-Attribut | literal/statisch | `<table class="fm-table card card-table" style="width:100%;">` |
| 12 | style-Attribut | literal/statisch | `<th style="text-align:left;padding:.4rem .6rem;">@(Localizer?["PostingRules_Th_Field"] ?? "Field")</th>` |
| 13 | style-Attribut | literal/statisch | `<th style="text-align:left;padding:.4rem .6rem;">@(Localizer?["PostingRules_Th_Pattern"] ?? "Pattern")</th>` |
| 14 | style-Attribut | literal/statisch | `<th style="text-align:left;padding:.4rem .6rem;">@(Localizer?["PostingRules_Th_PostingType"] ?? "Posting type")</th>` |
| 15 | style-Attribut | literal/statisch | `<th style="text-align:left;padding:.4rem .6rem;">@(Localizer?["PostingRules_Th_OrderIndex"] ?? "Order")</th>` |
| 16 | style-Attribut | literal/statisch | `<th style="text-align:right;padding:.4rem .6rem;"></th>` |
| 24 | style-Attribut | literal/statisch | `<td colspan="5" style="padding:.5rem .6rem;color:var(--muted);font-style:italic;">` |
| 35 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;">@FieldLabel(ruleCapture.Field)</td>` |
| 36 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;font-family:monospace;">@ruleCapture.Pattern</td>` |
| 37 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;">@PostingTypeLabel(ruleCapture.PostingType)</td>` |
| 38 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;">@ruleCapture.OrderIndex</td>` |
| 39 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 57 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;">` |
| 68 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;">` |
| 77 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;">` |
| 88 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;width:5rem;">` |
| 91 | style-Attribut | literal/statisch | `style="width:5.5rem;"` |
| 99 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;text-align:right;white-space:nowrap;">` |
| 122 | style-Attribut | literal/statisch | `<td colspan="5" style="padding:.4rem .6rem;color:var(--danger,#c00);">` |

### `FinanceManager.Web/Components/Shared/ReportKpiTile.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 28 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bar-top"><div class="bar-inner pos" style=@($"height:{posH}px")></div></div>` |
| 29 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bar-bottom"><div class="bar-inner neg" style=@($"height:{negH}px")></div></div>` |
| 47 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bar-top"><div class="bar-inner pos" style=@($"height:{posH}px")></div></div>` |
| 48 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div class="bar-bottom"><div class="bar-inner neg" style=@($"height:{negH}px")></div></div>` |

### `FinanceManager.Web/Components/Shared/Ribbon.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 77 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `style="@GetItemStyle(item)">` |
| 108 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `style="@GetItemStyle(item)">` |
| 138 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `style="@GetItemStyle(item)">` |
| 347 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<InputFile OnChange="@(async (e) => { await item.FileCallback(e); })" multiple style="@FileOverlayInputStyle" />` |
| 355 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<InputFile OnChange="@(async (e) => { await item.FileCallback(e); })" multiple style="@FileOverlayInputStyle" />` |

### `FinanceManager.Web/Components/Shared/SavingsPlanActualReportPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 5 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:0.5rem;">` |
| 6 | style-Attribut | literal/statisch | `<p style="margin:0;color:var(--muted);">` |
| 11 | style-Attribut | literal/statisch | `<p style="margin:0;color:var(--danger, #c00);">@_error</p>` |
| 20 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Shared/SavingsPlanLinkedAccountsPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 4 | style-Attribut | literal/statisch | `<div class="linked-accounts-panel" style="margin-top:1.25rem;">` |
| 5 | style-Attribut | literal/statisch | `<table class="fm-table card card-table" style="width:100%;">` |
| 8 | style-Attribut | literal/statisch | `<th colspan="3" style="text-align:left;padding:.5rem .6rem;font-weight:700;font-size:1rem;border-bottom:1px solid var(--border);">` |
| 12 | style-Attribut | literal/statisch | `style="margin-left:.5rem;vertical-align:middle;"` |
| 25 | style-Attribut | literal/statisch | `<td colspan="3" style="padding:.5rem .6rem;color:var(--muted);font-size:.85rem;">` |
| 26 | style-Attribut | literal/statisch | `<ul style="margin:0;padding-left:1.1rem;">` |
| 39 | style-Attribut | literal/statisch | `<td colspan="3" style="padding:.5rem .6rem;color:var(--muted);font-style:italic;">` |
| 51 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;">` |
| 55 | style-Attribut | literal/statisch | `<span style="color:var(--muted);font-family:monospace;margin-left:.5rem;">@account.Iban</span>` |
| 60 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 63 | style-Attribut | literal/statisch | `<td style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 82 | style-Attribut | literal/statisch | `<td colspan="2" style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 103 | style-Attribut | literal/statisch | `<td style="padding:.5rem .6rem;">` |
| 122 | style-Attribut | literal/statisch | `<td colspan="2" style="padding:.5rem .6rem;text-align:right;white-space:nowrap;">` |
| 124 | style-Attribut | literal/statisch | `style="font-size:.8rem;padding:.2rem .6rem;"` |

### `FinanceManager.Web/Components/Shared/SecurityPriceImportPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 6 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:.75rem;">` |
| 7 | style-Attribut | literal/statisch | `<div style="font-size:.9rem;opacity:.85;">` |
| 11 | style-Attribut | literal/statisch | `<label class="icon-btn" style="align-self:flex-start;cursor:pointer;">` |
| 12 | style-Attribut | literal/statisch | `<InputFile OnChange="OnFileSelected" accept=".csv,text/csv" style="display:none;" />` |
| 14 | style-Attribut | literal/statisch | `<span style="margin-left:.4rem;">@Localizer["SecurityPricesImport_SelectFile"]</span>` |
| 19 | style-Attribut | literal/statisch | `<div style="font-size:.85rem;">@_fileName</div>` |
| 22 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;">` |
| 34 | style-Attribut | literal/statisch | `<div style="border:1px solid var(--border);border-radius:6px;padding:.65rem;">` |
| 42 | style-Attribut | literal/statisch | `<ul style="margin:.4rem 0 0 1rem;">` |

### `FinanceManager.Web/Components/Shared/SecurityPricesBackfillPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 5 | style-Attribut | literal/statisch | `<div style="min-width:320px;">` |

### `FinanceManager.Web/Components/Shared/SetPasswordOverlay.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 11 | style-Attribut | literal/statisch | `<div style="display:flex;flex-direction:column;gap:0.5rem;">` |
| 14 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Shared/SetupPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 7 | style-Attribut | literal/statisch | `<div class="setup-panel" role="region" aria-label="@(InnerComponentType == typeof(SetupSections) ? PanelLocalizer["Panel_Label_Setup"].Value : InnerComponentType?.Name)" style="background:var(--fm-panel-color,#141a20);color:var(--text);padding:1rem;border-radius:.375rem;border:1px solid #2a323a;box-shadow:0 1px 0 rgba(0,0,0,0.03);margin-top:.5rem;">` |

### `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 7 | style-Attribut | literal/statisch | `<div class="standard-symbol-grid" style="display:grid;grid-template-columns:repeat(auto-fill,minmax(5.5rem,1fr));gap:.75rem;padding:.25rem;">` |
| 12 | style-Attribut | literal/statisch | `style="display:flex;flex-direction:column;align-items:center;gap:.35rem;padding:.6rem .4rem;border:1px solid var(--border);border-radius:6px;background:transparent;color:inherit;cursor:pointer;">` |
| 13 | style-Attribut | literal/statisch | `<img src="api/attachments/@entry.Id/download" alt="@entry.Key" style="width:40px;height:40px;object-fit:contain;" />` |
| 14 | style-Attribut | literal/statisch | `<span style="font-size:.7rem;opacity:.85;text-align:center;">@Localizer[entry.TitleResourceKey]</span>` |

### `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 5 | style-Attribut | literal/statisch | `<div class="symbol-preview" style="display:flex;align-items:center;justify-content:center;padding:.5rem;">` |
| 7 | style-Attribut | literal/statisch | `style="max-width:min(60vw,32rem);max-height:60vh;object-fit:contain;border-radius:8px;" />` |

### `FinanceManager.Web/Components/Shared/UploadStatus.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 13 | style-Attribut | literal/statisch | `<div class="upload-progress" role="status" aria-live="polite" style="margin:0.5rem 0;">` |
| 14 | style-Attribut | literal/statisch | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.25rem;">` |
| 18 | style-Attribut | literal/statisch | `<div style="background:#222;border:1px solid var(--border);height:8px;border-radius:6px;overflow:hidden;">` |
| 19 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div style="background:linear-gradient(90deg,#2d6cdf,#2da3df);height:100%;width:@ViewModel.UploadPercent%"></div>` |
| 23 | style-Attribut | literal/statisch | `<div class="file" title="@ViewModel.CurrentFileName" style="margin-top:.25rem;font-size:.85rem;opacity:.9;">@ViewModel.CurrentFileName</div>` |
| 30 | style-Attribut | literal/statisch | `<div class="alert alert-success import-success" style="margin:0.5rem 0;">` |
| 32 | style-Attribut | literal/statisch | `<div style="margin-top:.25rem;">@string.Format(Localizer?["Import_Result_Count"]?.Value ?? "{0} drafts created.", CreatedCount)</div>` |
| 42 | style-Attribut | literal/statisch | `<div class="error" style="margin:0.5rem 0;">@Error</div>` |
| 46 | style-Attribut | literal/statisch | `<div class="error" style="margin:0.5rem 0;">@ViewModel.LastError</div>` |

### `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 15 | style-Attribut | literal/statisch | `<div style="padding:.5rem;border:1px solid var(--border);border-radius:6px;background:var(--panel-bg);">` |
| 16 | style-Attribut | literal/statisch | `<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:.4rem;">` |
| 17 | style-Attribut | literal/statisch | `<div style="font-weight:600;">@Localizer["Validation_Header"]</div>` |
| 22 | style-Attribut | literal/statisch | `<div style="margin-bottom:.5rem;">@((ValidationResult.IsValid) ? (Localizer?["Validation_Valid"] ?? "No errors found") : (Localizer?["Validation_Invalid"] ?? "Issues found"))</div>` |
| 23 | style-Attribut | literal/statisch | `<ul style="margin:0;padding-left:1.25rem;">` |
| 26 | style-Attribut | literal/statisch | `<li style="margin:.25rem 0;">` |
| 33 | style-Attribut | literal/statisch | `<a href="@relatedRecordUrl" style="margin-left:.5rem;">@(Localizer?["Validation_OpenRelatedRecord"] ?? "Open record")</a>` |
| 42 | style-Attribut | literal/statisch | `<div style="display:flex;gap:.5rem;margin-top:.6rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Statements/BudgetImpactSummaryPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 11 | style-Attribut | literal/statisch | `<details style="margin-top:1rem;padding:.75rem;border:1px solid var(--border);border-radius:6px;background:var(--panel-bg);">` |
| 12 | style-Attribut | literal/statisch | `<summary style="cursor:pointer;font-weight:600;list-style:none;">` |
| 14 | style-Attribut | literal/statisch | `<span style="font-weight:400;opacity:.8;">(@BudgetImpact.Items.Count)</span>` |
| 16 | style-Attribut | literal/statisch | `<div style="margin-top:.75rem;display:flex;flex-direction:column;gap:.5rem;">` |
| 34 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div style="display:flex;align-items:start;gap:.5rem;@colorClass">` |
| 35 | style-Attribut | literal/statisch | `<svg style="width:1.25rem;height:1.25rem;flex-shrink:0;margin-top:.125rem;"><use href="icons/sprite.svg#@iconName" /></svg>` |
| 36 | style-Attribut | literal/statisch | `<div style="flex:1;">` |
| 37 | style-Attribut | literal/statisch | `<div style="font-weight:600;">@hint.BudgetPurposeName (@hint.BudgetPeriod)</div>` |
| 38 | style-Attribut | literal/statisch | `<div style="margin-top:.25rem;">` |
| 40 | style-Attribut | literal/statisch | `<span style="margin-left:.75rem;">@(Localizer?["BudgetImpact_After"] ?? "After"): @hint.ActualAfter.ToString("C")</span>` |
| 41 | style-Attribut | literal/statisch | `<span style="margin-left:.75rem;">@(Localizer?["BudgetImpact_FulfillmentChange"] ?? "Change in target fulfillment"): @hint.Delta.ToString("P0")</span>` |
| 45 | style-Attribut | literal/statisch | `<div style="margin-top:.25rem;font-size:.9rem;opacity:.85;">@GetLocalizedMessage(hint.Reason)</div>` |

### `FinanceManager.Web/Components/Statements/BudgetImpactValidationPanel.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 11 | style-Attribut | literal/statisch | `<details style="margin-top:1rem;padding:.75rem;border:1px solid var(--border);border-radius:6px;background:var(--panel-bg);">` |
| 12 | style-Attribut | literal/statisch | `<summary style="cursor:pointer;font-weight:600;list-style:none;">` |
| 14 | style-Attribut | literal/statisch | `<span style="font-weight:400;opacity:.8;">(@ValidationResult.BudgetImpact.Items.Count)</span>` |
| 16 | style-Attribut | literal/statisch | `<div style="margin-top:.75rem;display:flex;flex-direction:column;gap:.5rem;">` |
| 34 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<div style="display:flex;align-items:start;gap:.5rem;@colorClass">` |
| 35 | style-Attribut | literal/statisch | `<svg style="width:1.25rem;height:1.25rem;flex-shrink:0;margin-top:.125rem;"><use href="icons/sprite.svg#@iconName" /></svg>` |
| 36 | style-Attribut | literal/statisch | `<div style="flex:1;">` |
| 37 | style-Attribut | literal/statisch | `<div style="font-weight:600;">@hint.BudgetPurposeName (@hint.BudgetPeriod)</div>` |
| 38 | style-Attribut | literal/statisch | `<div style="margin-top:.25rem;">` |
| 40 | style-Attribut | literal/statisch | `<span style="margin-left:.75rem;">@(Localizer?["BudgetImpact_After"] ?? "After"): @hint.ActualAfter.ToString("C")</span>` |
| 41 | style-Attribut | literal/statisch | `<span style="margin-left:.75rem;">@(Localizer?["BudgetImpact_FulfillmentChange"] ?? "Change in target fulfillment"): @hint.Delta.ToString("P0")</span>` |
| 45 | style-Attribut | literal/statisch | `<div style="margin-top:.25rem;font-size:.9rem;opacity:.85;">@GetLocalizedMessage(hint.Reason)</div>` |

### `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 345 | style-Attribut | literal/statisch | `<th style="text-align:right;">@(localizer != null ? localizer["List_Th_Amount"].Value : "Amount")</th>` |
| 351 | style-Attribut | literal/statisch | `<th style="width:6rem">@(localizer != null ? (localizer["List_Th_Actions"].ResourceNotFound ? "Actions" : localizer["List_Th_Actions"].Value) : "Actions")</th>` |
| 368 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<tr id="qe_row_@item.Id" @key="item.Id" class="@rowClass" style="@rowStyle">` |
| 370 | style-Attribut | literal/statisch | `<td style="text-align:left;vertical-align:middle;">` |
| 373 | style-Attribut | literal/statisch | `<span style="color:#ffc107;margin-right:.25rem;font-weight:bold;cursor:help;" title="@rec.Hint">!</span>` |
| 391 | style-Attribut | literal/statisch | `<td style="text-align:left;vertical-align:middle;">` |
| 413 | style-Attribut | literal/statisch | `<td style="text-align:right;vertical-align:middle;">` |
| 425 | style-Attribut | literal/statisch | `<td style="vertical-align:middle;">` |
| 437 | style-Attribut | literal/statisch | `<td style="vertical-align:middle;">` |
| 449 | style-Attribut | literal/statisch | `<td style="vertical-align:middle;">` |
| 473 | style-Attribut | Razor-Ausdruck / dynamisch oder gemischt | `<span class="budget-impact-badge" style="display:inline-flex;vertical-align:middle;margin-left:.25rem;@budgetColorStyle" title="@GetBudgetTooltip(item.BudgetImpact)">` |
| 474 | style-Attribut | literal/statisch | `<svg style="width:1rem;height:1rem;" aria-hidden="true"><use href="icons/sprite.svg#@budgetIconName" /></svg>` |
| 481 | style-Attribut | literal/statisch | `<td class="qe-posting-type" style="vertical-align:middle;">` |
| 485 | style-Attribut | literal/statisch | `<td class="qe-status" style="vertical-align:middle;">` |
| 489 | style-Attribut | literal/statisch | `<td style="vertical-align:middle;display:flex;gap:.25rem;align-items:center;">` |
| 511 | style-Attribut | literal/statisch | `<button type="button" class="btn btn-sm btn-outline-secondary" title="@(localizer != null ? localizer["Ribbon_ResetDuplicate"].Value : "Reset duplicate status")" style="pointer-events:auto;" @onclick:stopPropagation="true" @onclick:preventDefault="true" @onclick="@(() => ResetDuplicateStatus(item.Id))" @onpointerdown="@(() => ResetDuplicateStatus(item.Id))" @onblur="async (e) => await OnRowBlur(item.Id)">@(localizer != null ? localizer["Ribbon_ResetDuplicate"].Value : "Reset Dup")</button>` |
| 519 | style-Attribut | literal/statisch | `<td colspan="@renderedCols" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">@((localizer != null) ? (localizer[rec.Hint] ?? rec.Hint) : rec.Hint)</td>` |
| 526 | style-Attribut | literal/statisch | `<tr><td colspan="99" style="opacity:.6;">@("Loading...")</td></tr>` |

### `FinanceManager.Web/wwwroot/js/attachments.js`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 17 | JavaScript CSSOM/style-Schreibzugriff | clientseitig dynamisch | `const highlight = () => { el.style.background = '#222'; el.style.borderColor = '#777'; };` |
| 18 | JavaScript CSSOM/style-Schreibzugriff | clientseitig dynamisch | `const unhighlight = () => { el.style.background = '#1c1c1c'; el.style.borderColor = '#555'; };` |

### `FinanceManager.Web/wwwroot/js/financeManager.js`

| Zeile | Artefakt | Quelltext-Klassifikation | Nachweis |
|---:|---|---|---|
| 53 | JavaScript CSSOM/style-Schreibzugriff | clientseitig dynamisch | `el.style.setProperty("--mst-loading-bar-color", randomColor(el));` |
| 305 | JavaScript CSSOM/style-Schreibzugriff | clientseitig dynamisch | `a.style.display = "none";` |
| 552 | JavaScript CSSOM/style-Schreibzugriff | clientseitig dynamisch | `ta.style.position = "absolute";` |
| 553 | JavaScript CSSOM/style-Schreibzugriff | clientseitig dynamisch | `ta.style.left = "-9999px";` |
