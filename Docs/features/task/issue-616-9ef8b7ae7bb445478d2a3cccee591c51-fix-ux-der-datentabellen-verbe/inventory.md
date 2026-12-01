# Bestandsaufnahme: UX der Datentabellen verbessern (Issue #616)

Bestandsaufnahme des zentralen Tabellen-Renderers `GenericListPage<TItem>`, seiner Einbettung, der Spaltendefinitionen (`ListColumn.Width`) und der Tabellen-Styles — bezogen auf die Anforderung „keine horizontale Scrollleiste, proportionale Spalten, „…“-Kürzung mit Volltext-Tooltip".

## Zusammenfassung

- **Zentraler Renderer vorhanden:** `GenericListPage<TItem>` (`FinanceManager.Web/Components/Pages/GenericListPage.razor`) rendert `.fm-table.wide` in `.table-responsive.generic-list-table-wrap` für alle Listenansichten — eingebunden an genau drei Stellen: `ListPage.razor` (alle `/list/…`-Routen), `GenericCardPage.razor` (eingebettete Listen: `BudgetRuleListViewModel`, `StatementDraftEntriesListViewModel`), `SetupMcpTab.razor` (KI-Zugänge).
- **`fixed-layout` ist teilaktiviert:** `hasPixelWidths` (GenericListPage.razor:37) schaltet `table-layout: fixed` + Ellipsis nur bei `px`-Breiten ein. Rein `rem`-/`%`-/leere Spaltensets — Budgetkategorien, Budgetregeln, **alle** Postings-Listen und Kontoauszug-Einträge — bekommen heute weder fixed layout noch „…“-Kürzung.
- **Hauptursache horizontales Scrollen:** `.fm-table.wide { min-width: 1100px; }` in `app.StatementDraftDetail.css:9–11` — global geladen, trifft jede `.fm-table.wide` (inkl. `QuickEditTable`, `AttachmentsPanel`, `SetupAttachmentCategoriesTab`). `.table-responsive { overflow-x: auto }` (`app.css:392`) zeigt dann die Scrollleiste.
- **Breiten kommen als Inline-`style` auf `th`+`td`:** kein `colgroup`; `Width` ist freier CSS-String (`px`/`rem`/`%`/leer/`null` gemischt über 15+ ViewModels).
- **Keine Tooltips heute:** kein `title`-Attribut an `th`/`td` in `GenericListPage`; `ListCell` hat keine Tooltip-Property (`IconUrl` existiert, wird aber nirgends gerendert). `IJSRuntime` ist bereits injiziert (`fmInfinite`-Observer), `title`-Präzedenzfälle existieren anderswo (`QuickEditTable:373`, `UploadStatus:23`).
- **Mobile Sicht bleibt separat:** `@media (max-width: 900px)` blendet die Tabelle aus (`app.css:1144–1152`) und zeigt `.generic-list-mobile-cards`; spezialisierte `MobileRows` (z. B. Kontoauszug-Einträge) sind Bestand.
- **Nebenbefund tote Regeln:** `.draft-entries-container` und die `.col-*`-Breiten in `app.StatementDraftDetail.css` sowie `.savings-*`/`.col-*` in `app.SavingsPlanList.css` werden im aktuellen Markup nicht verwendet. `app.SavingsPlanList.css` ist Windows-1252-codiert (kein UTF-8).
- **Test-Ausgangszustand:** vollständig grün — `FinanceManager.Tests` 2809/2809, `FinanceManager.Tests.Integration` 203/203, `FinanceManager.Tests.E2E` 247/247 (Details: [inventory/tests.md](inventory/tests.md)). **Kein** bestehender Test assertiert `fixed-layout`, Spaltenbreiten, `title`-Attribute oder Tabellen-Überbreite; der einzige Overflow-Check (`ListPageGateway.AssertNoHorizontalOverflowAsync`) misst die Dokument-Überbreite, nicht die Tabellen-Scrollleiste.

## Details

- [Renderer und Hosting-Komponenten](inventory/renderer.md) — `GenericListPage`, `ListPage`, `GenericCardPage`, `CardPage`, `SetupMcpTab`, `QuickEditTable` und weitere `.fm-table.wide`-Tabellen
- [Stylesheets](inventory/css.md) — relevante CSS-Regeln inkl. `min-width: 1100px`, `fixed-layout`, Media-Query 900px, Einbindung via `App.razor`
- [Datenmodelle](inventory/models.md) — `ListColumn`, `ListCell`, `ListRecord`, `ListMobileRow`, `BaseListViewModel`, Enums
- [Interfaces](inventory/interfaces.md) — `IListProvider`, `IListItemNavigation`
- [Listen-ViewModels und Spaltenbreiten](inventory/viewmodels.md) — vollständige `Width`-Inventur je Ansicht inkl. `hasPixelWidths`-Status
- [Tests](inventory/tests.md) — Test-Ausgangszustand, Testklassen, E2E-Infrastruktur
