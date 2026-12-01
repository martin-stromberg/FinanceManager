# Stylesheets

Alle Styles werden global in `FinanceManager.Web/Components/App.razor` (Zeilen 13–62) eingebunden — `app.*.css` und `theme.Dark.*.css` gelten anwendungsweit, nicht seitenbezogen. Es gibt keine CSS-Isolation für `GenericListPage` (keine `GenericListPage.razor.css`); `FinanceManager.Web.styles.css` (Zeile 64) enthält die gebündelten Scoped-Styles anderer Komponenten.

## `FinanceManager.Web/wwwroot/css/app.css`

| Zeile | Regel | Inhalt |
|-------|-------|--------|
| 369–379 | `.glass-card, .table-responsive, .card-view, .card-page-content, …` | `border-radius: var(--radius-lg)` |
| 381–390 | `.glass-card, .table-responsive, .card-view, .card-page-content` | Glas-Hintergrund (`backdrop-filter: blur(12px)`, `border`, `box-shadow`) — der Tabellen-Container ist eine „Glas-Karte" |
| 392–395 | `.table-responsive` | `overflow-x: auto; border-radius: var(--radius-lg)` — erzeugt die horizontale Scrollleiste bei Überbreite |
| 397–403 | `.card-view, .card-page-content` | `padding: 1rem 1.25rem; min-width: 0; max-width: 100%` — `card-page-content` umschließt `ListPage`-Inhalt |
| 310–317 | `.content` | `margin-left: var(--rail-width); padding: … 2rem …` |
| 319–323 | `.inner` | `max-width: 1200px; margin: 0 auto` — Content-Maximalbreite |
| 760–766 | `.fm-table` | `width: 100%; border-collapse: separate; border-spacing: 0; font-size: 1.05rem; margin-bottom: 1.5rem` — **kein** `table-layout` |
| 768–771 | `.fm-table th, .fm-table td` | `padding: 0.75rem 1.2rem; text-align: left` — **kein** `overflow`/`text-overflow`/`white-space` |
| 773–776 | `.fm-table th` | `font-weight: 600; letter-spacing: 0.03em` |
| 783–787 | `.fm-table tr.muted-row` | `opacity: .65; color: var(--muted)` |
| 944–966 | `.list-filters`, `.list-filter-search` (`min-width: 220px`), `.list-filter-range`, `.list-filter-range-label` | Filterleiste über der Tabelle |
| 968–970 | `.generic-list-mobile-cards` | `display: none` (Desktop) |
| 972–1027 | `.generic-list-mobile-card`, `-row`, `-cell`, `-label`, `-value`, `-hint`, `.muted-row`, `.two-column` | Kartenlayout; `-value` mit `overflow-wrap: anywhere; word-break: break-word` |
| 1032 | `@media (max-width: 900px)` | Großer Mobile-Block |
| 1144–1152 | darin: `.generic-list-table-wrap { overflow-x: auto }`, `.generic-list-table-wrap table { display: none }`, `.generic-list-mobile-cards { display: block }` | Umschalten Tabelle → Karten unterhalb 900 px |
| 1166–1169 | darin: `.card-embedded-list { overflow-x: auto; min-width: 0 }` | Eingebettete Listen auf Mobile scrollfähig |
| 1194–1196 | darin: `.setup-tab .table-responsive { overflow-x: auto }` | Setup-Tabellen auf Mobile scrollfähig |

## `FinanceManager.Web/wwwroot/css/app.SavingsPlanList.css`

Global eingebunden (`App.razor:30`) trotz Feature-Dateinamen. **Achtung: Datei ist ISO-8859-1/Windows-1252-codiert (kein UTF-8), CRLF.**

| Zeile | Regel | Inhalt |
|-------|-------|--------|
| 6–8 | `.fixed-layout` | `table-layout: fixed` |
| 10–13 | `.fixed-layout th, .fixed-layout td` | `overflow: hidden; text-overflow: ellipsis; white-space: nowrap` — **die einzige vorhandene Ellipsis-Regel für Tabellenzellen**, greift nur mit `.fixed-layout`-Klasse |
| 15 ff. | `.savings-table`, `.plan-row`, `.col-symbol` (56px), `.col-status` (64px), `.symbol-box`, `.negative`, `.target-date-cell`, `.interval-badge`, `.status-item`, `.bag-icon` | Sparplan-spezifische Styles; `.col-*`-Klassen werden im aktuellen `GenericListPage`-/ViewModel-Markup **nicht** verwendet (kein Treffer im Razor) |

## `FinanceManager.Web/wwwroot/css/app.StatementDraftDetail.css`

| Zeile | Regel | Inhalt |
|-------|-------|--------|
| 5–7 | `.draft-entries-container` | `overflow-x: auto` — **tote Regel**: die Klasse wird in keinem `.razor`/`.cs` verwendet |
| 9–11 | `.fm-table.wide` | **`min-width: 1100px`** — gilt global für jede `.fm-table.wide` (GenericListPage, QuickEditTable, AttachmentsPanel, SetupAttachmentCategoriesTab) und ist die zentrale Ursache für horizontales Scrollen bei Containern < ~1100 px |
| 13–16 | `.fm-table .wrap` | `white-space: normal; word-break: break-word` — genutzt nur von `AttachmentsPanel.razor:78` (`<td class="wrap">`) |
| 19–27 | `.col-icon/-date/-valuta/-amount/-currency/-recipient/-savings/-announced/-status` | Feste Breiten — in keinem Razor-Markup gefunden (tote Regeln) |
| 29 ff. | `.amount-cell`, `.entry-row`, `.row-booked`, `.row-announced`, `.quick-edit-*`, `.entity-*`, `.validation-*`, `.file-viewer`, `.detail-layout` | Kontoauszug-Detail/Quick-Edit-Styles |

## `FinanceManager.Web/wwwroot/css/app.Setup.css`

| Zeile | Regel | Inhalt |
|-------|-------|--------|
| 248–297 | `@media (max-width: 900px)` | `.setup-tab .table-responsive { overflow-x: auto }` (266–268), `.setup-tab table.fm-table { min-width: 560px }` (270–272) — Setup-Tabellen behalten auf Mobile Mindestbreite und scrollen; Attachment-/Backup-/Security-Tabellentabs blenden Tabelle aus und zeigen `.setup-mobile-cards` (287–297) |

## `FinanceManager.Web/wwwroot/css/theme.Dark.css`

| Zeile | Regel | Inhalt |
|-------|-------|--------|
| 229–246 | `.fm-table`, `th`/`td`, `tbody tr:hover` | Farben, `border-bottom`, Hover — keine Breiten-/Layout-Regeln |
| 248–250 | `.table-responsive` | `box-shadow: var(--shadow-card)` |
| 253–258 | `.fm-table tr.muted-row` | Dark-Variante Muted |
| 317 ff. | `@media (max-width: 900px)` | Sidebar/App-Inner-Darstellung — tabellenunspezifisch |

## `FinanceManager.Web/wwwroot/css/app.Users.css` / `app.Contacts.css`

Enthalten eigene, ältere Tabellen-Klassen (`.user-table`, `.contacts-table`/`contacts-table-container` mit `min-width`-Angaben), die von den aktuellen `*ListViewModel`/`GenericListPage`-Tabellen **nicht** verwendet werden — die Listen rendern `fm-table wide`.

## `FinanceManager.Web/wwwroot/css/app.ReturnAnalysis.css`

Zeilen 284–308, 461–498: eigene `.fm-table`-Abwandlungen für Cashflow-/Zeitreihen-/Benchmark-Tabs (`.num` mit `nowrap` + `tabular-nums`) — nicht Teil des `GenericListPage`-Renderers.

## `FinanceManager.Web/wwwroot/scroll.js`

`window.fmInfinite` (IntersectionObserver für Infinite-Scroll, `observe`/`refresh`) und `window.fmScroll.getScrollInfo` — von `GenericListPage` (Zeilen 367, 382) und anderen Komponenten genutzt. Kein Tooltip-/Breiten-Mess-Helfer vorhanden.

## Kaskaden-Übersicht der relevanten Selektoren

```
.card-page-content (padding, max-width:100%)
└─ .table-responsive.generic-list-table-wrap   overflow-x: auto
   └─ table.fm-table.wide[.fixed-layout]       width:100%; min-width:1100px(!); table-layout:fixed nur bei px-Spalten
      ├─ th/td  style="[text-align:…;]width:{ListColumn.Width}"   ← Inline-Breiten, keine colgroup
      └─ Ellipsis: nur unter .fixed-layout (overflow:hidden; text-overflow:ellipsis; white-space:nowrap)
```
