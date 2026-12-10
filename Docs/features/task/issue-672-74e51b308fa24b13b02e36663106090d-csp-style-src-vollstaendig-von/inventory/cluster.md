# Cluster der Inline-Style-Vorkommen

Basis: rohe Ratchet-Baseline (838 Treffer in 67 Dateien). Die rohen Zahlen enthalten die in [guard-und-baseline.md](guard-und-baseline.md) dokumentierten 5 Fehltritte und 8 RenderTree-Treffer.

## 1. Top-Einzelfiles

| Rang | Datei | Rohtreffer |
|---:|---|---:|
| 1 | `Components/Pages/ReportDashboard.razor` | 75 |
| 2 | `Components/Shared/McpAuditPanel.razor` | 68 |
| 3 | `Components/Pages/BudgetReport.razor` | 62 |
| 4 | `Components/Shared/McpRightsEditor.razor` | 57 |
| 5 | `Components/Shared/McpApprovalsPanel.razor` | 56 |
| 6 | `Components/Shared/McpAccessExtrasPanel.razor` | 53 |
| — | Summe Top-5 | 318 |

318 von 838 Rohpunkten (≈38 %) liegen in nur fünf Dateien.

## 2. Fachliche Gruppierung

| Gruppe | Rohtreffer | Hauptdateien | Dominante Ursache |
|---|---:|---|---|
| MCP-/Security-Panels | 306 | McpAuditPanel, McpRightsEditor, McpApprovalsPanel, McpAccessExtrasPanel, McpAccessCreateWizard u. a. | Tabellen-/Listendesign, Statusfarben, Wizard-Zustände |
| Berichte/KPIs/Diagramme | 183 | ReportDashboard, BudgetReport, MonthlyBudgetKpi, ReportKpiTile, AggregateBarChart u. a. | Tabellenformatierung plus kontinuierliche Diagrammgeometrie |
| Listen/Karten generisch | 88 | GenericCardPage (inkl. 8 RenderTree), GenericListPage, ListPage, CardInfoBoxes | generische Layout-/Grid-Strukturen, RenderTree-Styles |
| Setup-/Hilfeseiten | 68 | Setup-Assistenten, Import-/Exportseiten | Formularlayouts |
| SavingsPlans/Postings/Contacts | 75 | jeweilige Listen- und Detailseiten | Tabellen-/Detailformatierung |
| Attachments | 52 | AttachmentsPanel, UploadStatus, Preview | Upload-/Dragdrop-Layouts |
| Statements/QuickEdit | 44 | QuickEditTable, BudgetImpactSummary/Validation | Tabellen + Zustandsfarben |
| Sonstige (Layout, Ribbon, Home u. a.) | 22 | MainLayout, Ribbon, Home, OverlayHost | Overlay- und Ribbon-Grundstrukturen |

Die Gruppierung wurde fileweise nach fachlicher Zugehörigkeit gezählt; sie dient der Priorisierung, nicht der exakten Zuordnung einzelner Zeilen.

## 3. Ursachentypen quer über alle Cluster

1. **Statische Tabellen-/Layoutformate** (größter Block, ~750 Kandidaten): `width`, `text-align`, `padding`, `display:flex`, `gap`, `border-radius`. Direkt in statische CSS-Klassen überführbar.
2. **Kontinuierliche Diagramm-/Fortschrittswerte** (38): brauchen entweder CSS-Custom-Properties per CSSOM (CSP-konform) oder Inline-SVG-Präsentationsattribute statt `style`.
3. **Diskrete Zustandsstyles** (30): endliche Varianten → CSS-Klassen je Zustand.
4. **RenderTree-Statik** (8): `GenericCardPage.razor` — vermutlich auf Razor-Markup oder CSS-Klassen umstellbar.
5. **Konstanten über Razor-Ausdruck** (5): trivial statisch.
6. **Config-getriebene Breiten** (4): erfordern Entscheidung über Custom Properties per CSSOM oder Auflösung über CSS-Variablen mit Defaultwerten.

## 4. Besonderheiten einzelner Cluster

- **MCP-Panels:** fast ausschließlich diskrete Zustandsfarben und statische Tabellen — gut klassifizierbar, aber große Dateizahl.
- **ReportDashboard.razor (75):** Mischung aus statischer Tabellenstruktur und den kontinuierlich dynamischen Pie-/Balken-Werten.
- **GenericCardPage.razor:** einzige Datei mit RenderTreeBuilder-Styles und dem einzigen `AddMarkupContent`-Style-Literal — Sonderbehandlung nötig.
- **BudgetReport.razor vs. BudgetReportExportService.cs:** die Export-Service-Treffer sind Fehltritte (OpenXML) und nicht Teil der HTML-Migration.
