# Tasks: UX der Datentabellen verbessern (Issue #616)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | CSS | `.generic-list-table-wrap .fm-table.wide`-Regel in `app.css` ergänzen (`table-layout: fixed`, `min-width: 0`) — Selektor mit `.wide` obrigatório (0,3,0), pois `app.css` carrega antes de `app.StatementDraftDetail.css` | Offen | — |
| 2 | CSS | `th`/`td`-Ellipsis-Regel (`overflow: hidden`, `text-overflow: ellipsis`, `white-space: nowrap`) unter `.generic-list-table-wrap` in `app.css` ergänzen | Offen | — |
| 3 | CSS | `.cell-symbol`-Flex-Regeln (`min-width: 0`, `overflow: hidden`, `span`-Ellipsis) in `app.css` ergänzen | Offen | — |
| 4 | UI | `hasPixelWidths` und bedingte `fixed-layout`-Klasse in `GenericListPage.razor` entfernen | Offen | — |
| 5 | UI | `title`-Attribut auf `th` (`col.Title`) in `GenericListPage.razor` ergänzen | Offen | — |
| 6 | UI | `title`-Attribut auf `td` via neuer Hilfsmethode `GetCellTitle(ListCell)` in `GenericListPage.razor` ergänzen (Text/Symbol → `cell.Text`, Currency → formatierter Betrag, AllowHtml/leer → kein Attribut) | Offen | — |
| 7 | UI | `title`-Attribut na Hint-`td` (`colspan`, Zeile 120) mit `hintText` extraído em `GenericListPage.razor` ergänzen | Offen | — |
| 8 | UI | Klasse `cell-symbol` auf beiden Symbol-Flex-Wrappern in `GenericListPage.razor` ergänzen | Offen | — |
| 9 | Tests | bUnit-Tests für `td`-/`th`-`title`-Attribute, Hint-`td`-`title`, `AllowHtml`-Sonderfall und `cell-symbol`-Klasse in `GenericListPageTests_MobileFilters` ergänzen (inkl. Test-Provider mit allen Zellarten) | Offen | — |
| 10 | Tests | Teste `ColumnWidths_SpecifiedSumAtMost100Percent` (soma das larguras `%` ≤ 100 %) para `BasePostingsListViewModel`, `SecurityPostingsListViewModel`, `StatementDraftEntriesListViewModel` | Offen | — |
| 11 | E2E-Tests | `AssertNoTableHorizontalOverflowAsync`-Hilfsmethode in `ListPageGateway` ergänzen (scrollWidth/clientWidth + BoundingBox-Vergleich) | Offen | — |
| 12 | E2E-Tests | `ListTableLayoutPlaywrightTests` anlegen: `/list/accounts` bei 1280 px und ~960 px ohne Tabellen-Überlauf (Screenshot-Beleg) | Offen | — |
| 13 | E2E-Tests | E2E-Test: Konto mit sehr langem Namen seeden (`AccountsApiSeedHelper`) → `td` zeigt „…" und `title` = Volltext | Offen | — |
| 14 | E2E-Tests | E2E-Test: eingebettete Regeltabelle `/card/budget/{id}` ohne Überlauf (Seeding Budget+Regel via `BrowserApiHelper`/API REST) | Offen | — |
| 15 | E2E-Tests | E2E-Test: Setup-MCP-Tab (`McpAccessListViewModel`) ohne Überlauf | Offen | — |
| 16 | ViewModels | `BasePostingsListViewModel`: `rem` → `%` (fator 1:1) — date/valuta 8 %, amount 10 %, kind/postingtype 9 %, marks 8 %, preliminary/storno 5 %; subject 22 % bleibt; recipient/description bleiben `null` (soma especificada 84 %) | Offen | — |
| 17 | ViewModels | `SecurityPostingsListViewModel`: `rem` → `%` — date/valuta 8 %, kind 9 %, quantity 7 %, amount 10 %; subject 22 % bleibt; description bleibt `null` (soma 64 %) | Offen | — |
| 18 | ViewModels | `StatementDraftEntriesListViewModel`: `rem` → `%` — symbol 2,5 %, date/status 8 %, amount 10 %, savingsplan/security 12 %, postingtype 9 %; recipient/subject bleiben `""` (soma 61,5 %) | Offen | — |
| 19 | E2E-Tests | E2E-Test: `/list/postings/…` bzw. Kontoauszug-Eintragstabelle bei 960 px ohne Überlauf (após Tasks 16–18) | Offen | — |
| 20 | Verifikation | Vollständiger Lauf `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E` + Sichtprüfung `acceptance-shots` | Offen | — |
