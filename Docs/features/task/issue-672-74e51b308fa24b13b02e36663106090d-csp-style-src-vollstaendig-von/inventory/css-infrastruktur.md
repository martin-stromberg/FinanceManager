# CSS-Infrastruktur und Organisationsmuster

## 1. Zentrale Stylesheets unter `wwwroot/css`

46 statische CSS-Dateien unter `FinanceManager.Web/wwwroot/css`, alle per `<link rel="stylesheet" href="css/...">` in `Components/App.razor` eingebunden. Externe Stylesheets fallen unter `style-src-elem 'self'` und sind **CSP-konform ohne `unsafe-inline`**.

Organisationsmuster:

- **`app.css`** — globale Basis, CSS-Variablen (`--muted` u. a.), Layout-Grundlagen.
- **`ribbon.css`** — Ribbon-Grundstyles.
- **`app.<Feature>.css`** — featurebezogene Styles, Benennung nach Komponente/Seite (23 Dateien), z. B. `app.ReportDashboard.css`, `app.MonthlyBudgetKpi`-nahe Styles, `app.AggregateBarChart.css`.
- **`theme.Dark.css`** — globale Dark-Theme-Variablen.
- **`theme.Dark.<Feature>.css`** — featurebezogene Dark-Theme-Überschreibungen (21 Dateien), gespiegelt zu den `app.*`-Dateien.
- **`help-page.css`** — Hilfe-Surface (separater, strengerer CSP-Kontext).

Konsequenz für die Migration: Jedes Feature mit Inline-Styles hat in der Regel bereits eine eigene zentrale CSS-Datei; neue Klassen können dem bestehenden Muster folgen. Dark-Theme-Varianten sind in der parallelen `theme.Dark.*`-Datei zu pflegen.

## 2. CSS-Isolation (`*.razor.css`)

6 isolierte Stylesheets, alle unter `Components/Pages/Securities`:

- `BenchmarkTab.razor.css`
- `CashflowTab.razor.css`
- `MetricsTab.razor.css`
- `OverviewTab.razor.css`
- `SecurityPerformancePage.razor.css`
- `TimeSeriesTab.razor.css`

Blazor-CSS-Isolation bündelt diese zur Build-Zeit in `FinanceManager.Web.styles.css` (eine externe Datei mit Scope-Attributen). Extern eingebunden, damit CSP-konform. Für die Securities-Tabs ist CSS-Isolation das etablierte Muster — ein Präzedenzfall für komponentennahe Migration.

## 3. CSS-Variablen als Migrationshebel

Die App nutzt bereits CSS Custom Properties (`--muted` u. a.) zentral. Für kontinuierlich dynamische Werte (Diagrammhöhen, Fortschrittsprozente) ist das etablierte CSP-konforme Muster:

1. CSS-Klasse mit `var(--x, <default>)` in der statischen Datei,
2. Laufzeitwert per `element.style.setProperty('--x', value)` über JS/CSSOM — **nicht** durch `style-src` eingeschränkt.

Dieses Muster wird bereits für die LoadingBar-Farbe (`--mst-loading-bar-color`) in `financeManager.js:53` verwendet.

## 4. Lücken im Muster

- Viele Komponenten mit hohen Inline-Style-Zahlen (McpAuditPanel, McpRightsEditor, McpApprovalsPanel, McpAccessExtrasPanel) haben **keine** eigene `app.<Feature>.css`-Datei — dort müssten neue Dateien angelegt oder vorhandene erweitert werden.
- Kein `<link>` wird mit Nonce versehen — ist auch nicht nötig, da externe Dateien unter `'self'` erlaubt sind.
