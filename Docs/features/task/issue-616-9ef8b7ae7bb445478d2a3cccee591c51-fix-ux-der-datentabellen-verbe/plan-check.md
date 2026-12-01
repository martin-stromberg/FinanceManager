# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

Alle drei Befunde der ersten Prüfung (`plan-check.1.md`) sind korrekt und vollständig im Plan umgesetzt; die Nachprüfung gegen den Code bestätigt die fachlichen Annahmen:

1. **CSS-Override korrigiert:** Der Plan verwendet jetzt durchgängig den Selektor `.generic-list-table-wrap .fm-table.wide` (Spezifität (0,3,0)) für `min-width: 0` — Designentscheidung (plan.md:32), `app.css`-Änderungsliste (plan.md:78), Umsetzungsschritt 1 (plan.md:175) und Programmablauf (plan.md:47) sind konsistent. Verifiziert: `.fm-table.wide { min-width: 1100px; }` (`app.StatementDraftDetail.css:9-10`) ist (0,2,0); `app.css` lädt vor `app.StatementDraftDetail.css` (`App.razor:13` vs. `:20`) — die höhere Spezifität gewinnt unabhängig von der Ladereihenfolge. `.generic-list-table-wrap` kommt im Produktivcode ausschließlich in `GenericListPage.razor:38` vor (grep-verifiziert) — `QuickEditTable`, `AttachmentsPanel`, `SetupAttachmentCategoriesTab` bleiben korrekt unberührt.
2. **`rem`→`%`-Umrechnung schlüssig:** Die 1:1-Regel mit konkreten Verteilungstabellen je ViewModel stimmt exakt mit dem Code überein:
   - `BasePostingsListViewModel.cs:31-41`: 8+8+10+9+9+8+5+5 rem = 62 % + `subject` 22 % = **84 %** ≤ 100 %; `recipient`/`description` (`null`) teilen den Rest. ✓
   - `SecurityPostingsListViewModel.cs:32-41`: 8+8+9+7+10 rem = 42 % + `subject` 22 % = **64 %** ≤ 100 %; `description` (breitenlos) erhält den Rest. ✓
   - `StatementDraftEntriesListViewModel.cs:581-590`: 2,5+8+10+12+12+9+8 rem = **61,5 %** ≤ 100 %; `recipient`/`subject` (`""`) teilen den Rest. ✓
   - `SecurityPricesListViewModel.cs:115-116`: verifiziert nur 2× `120px` — korrekt ausgenommen.
   Die Begründung, warum eine Normierung auf 100 % verworfen wurde (breitenlose Spalten würden auf 0 kollabieren), ist korrekt — unter `table-layout: fixed` erhalten Spalten ohne Breitenangabe nur die Restbreite.
3. **`title` auf Hint-`td` spezifiziert:** `hintText`-Extraktion mit der vorhandenen `LocalizeInline`/`Localizer`-Expression und `title="@hintText"` auf dem `td colspan` (plan.md:71), dazu bUnit-Test `Td_RendersTitle_ForHintRow` (plan.md:207). Die Zeilenreferenz `GenericListPage.razor:120` stimmt.

Zusätzlich ist die Kleinigkeit aus Prüfung 1 behoben: Der Seed-Weg für Budget + Regel ist benannt (`BrowserApiHelper`/`PostJsonAsync`, plan.md:223).

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Keine horizontale Scrollleiste an der Tabelle in allen genannten Ansichten (> 900 px) | `.generic-list-table-wrap .fm-table.wide { table-layout: fixed; min-width: 0; }` in `app.css` (0,3,0 > (0,2,0) der `min-width: 1100px`-Regel); `rem`→`%` 1:1 in den drei Postings-/Eintrags-ViewModels; `overflow-x: auto` bleibt als Fallback | `ListTableLayoutPlaywrightTests` mit neuem `AssertNoTableHorizontalOverflowAsync` (scrollWidth ≤ clientWidth + BoundingBox-Vergleich) bei 1280 px und ~960 px; `ColumnWidths_SpecifiedSumAtMost100Percent`-Unit-Test | Abgedeckt |
| Spalten verbreitern/verkleinern sich proportional zur verfügbaren Breite | `table-layout: fixed` verbindlich; `px` fix, `%`/leer/`""`/`null` proportional; umgerechnete `rem`-Spalten werden `%` | E2E zwei Viewports (1280/~960 px), „Spalten füllen die Breite"; Unit-Test der %-Summen | Abgedeckt |
| Überlange Zellinhalte einzeilig mit „…" gekürzt | `overflow: hidden; text-overflow: ellipsis; white-space: nowrap` auf `th`/`td` unter `.generic-list-table-wrap`; `cell-symbol`-Klasse auf beiden Flex-Wrappern (`GenericListPage.razor:89,99`) mit `min-width: 0`/`overflow: hidden` + Ellipsis am `span` | bUnit: `cell-symbol`-Klasse im Markup; E2E: `scrollWidth > clientWidth` an seeded Langtext-Zelle | Abgedeckt |
| Volltext per Mouse-Over (`title`) abrufbar | `GetCellTitle(cell)` → `cell.Text` für `Text`/`Symbol`, formatierter Betrag für `Currency`, `null` für `AllowHtml`/leer; `title` auf `th` via `col.Title`; `title` auf Hint-`td` via `hintText` | bUnit: Text/Currency/Symbol/AllowHtml/leer/Hint/`th` je eigener Test; E2E: `title`-Assertion an gekürzter Zelle | Abgedeckt |
| Mobile Kartenansicht < 900 px unverändert | Keine Änderung am `@media (max-width: 900px)`-Block; neue Regeln liegen außerhalb des Media-Blocks und unterhalb der ausgeblendeten Tabelle | Szenario 4: bestehende mobile Lokator-Tests bleiben grün | Abgedeckt |
| `ListColumn.Width` `""`/`null` → flexible Spalte mit Restanteil | Breitenlose Spalten erhalten Restbreite unter `table-layout: fixed`; Summenregel ≤ 100 % sichert Rest > 0 | Szenario 3 (Budgetkategorien, 5× `""`) + Unit-Test der Summen | Abgedeckt |
| `ListRecord.Hint`-Zeilen bleiben Bestand | Struktur unverändert; `title` ergänzt | bUnit `Td_RendersTitle_ForHintRow`; Review Kontoauszug-Ansicht | Abgedeckt |
| `QuickEditTable`, `AttachmentsPanel`, `SetupAttachmentCategoriesTab` unverändert | Überschreibung nur unter `.generic-list-table-wrap`; `.fixed-layout`-Regeln und `min-width: 1100px` bleiben für sie wirksam | Szenario 5 (Sichtprüfung/Screenshot) | Abgedeckt |

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Keine Scrollleiste + proportionale Spalten (`/list/accounts`, 1280 px + ~960 px) | `ListTableLayoutPlaywrightTests` + `AssertNoTableHorizontalOverflowAsync` (geometrische Assertion) | Abgedeckt |
| Einzeilige Kürzung + `title`-Tooltip | E2E mit Konto mit sehr langem Namen via `AccountsApiSeedHelper.CreateAccountAsync`; `scrollWidth > clientWidth`, `title`-Assertion | Abgedeckt |
| Eingebettete Liste (Budgetdetail-Regeltabelle `/card/budget/{id}`) | E2E mit Budget + Regel via `BrowserApiHelper.PostJsonAsync`; kein Wrapper-Überlauf | Abgedeckt |
| `rem`-umgerechnete Tabellen (`/list/postings/*`, Kontoauszug-Eintragstabelle) bei 960 px | E2E: kein Überlauf nach Umrechnung | Abgedeckt |
| Setup-Kontext (`SetupMcpTab`/`/list/users`) | E2E (Priorität „Empfohlen") | Abgedeckt (dritter Einbettungspunkt) |
| Mobile Kartenansicht unverändert | Bestehende mobile Lokator-Tests bleiben grün | Nicht erforderlich mit Begründung — kein neuer mobiler Fluss |
| `QuickEditTable` bleibt scrollfähig | Sichtprüfung/Screenshot im Review | Abgedeckt — bewusster, bestätigter Scope-Ausschluss |

## Hinweise

- **Sprachfragmente im Plan:** `plan.md` enthält an mehreren Stellen portugiesische Passagen (u. a. Zeilen 25, 32, 38, 48, 71, 78, 97, 175, 207, 223, 247: „Atenção à cascata", „Regra:", „vira o mesmo número em `%`", „mesma especificidade", „obrigatório, pois"). Fachlich sind die Aussagen korrekt und nachvollziehbar; für die Konsistenz der Feature-Dokumente (de/en) sollte der Plan sprachlich bereinigt werden — kein Vollständigkeitsmangel.
- **Strukturelle Robustheit des Ansatzes (verifiziert):** `.fm-table { width: 100% }` (`app.css:760`) + `table-layout: fixed` + `min-width: 0` macht die No-Scroll-Garantie strukturell: übersteigt die Summe spezifizierter Spaltenbreiten die Containerbreite, komprimieren Browser die Spalten im Fixed-Layout proportional statt die Tabelle überlaufen zu lassen — selbst in schmalen eingebetteten Containern (`.card-embedded-list`). Engster Fall: `McpAccessListViewModel` mit 610 px fixen Spalten (`180+110+160+160`, `McpAccessListViewModel.cs:114-118`) bei Viewport 901 px mit expandierter Nav-Rail (`--rail-width: 224px`, `app.css:203`): verbleibende Inhaltsbreite ~613 px — passt knapp; im Zweifel wird die breitenlose `name`-Spalte minimal, ohne Scrollleiste.
- **`AllowHtml`-Verbraucher verifiziert:** Nur `SavingsPlansListViewModel.cs:410-411` (Datum, Status-SVG) setzt `AllowHtml: true` — die Ausschluss-Begründung in Scope-Ausschluss 5 stimmt.
- **Testinfrastruktur verifiziert:** `PlaywrightSessionOptions.ViewportSize` existiert (`PlaywrightWebAppFixture.cs:36`), `ListPageGateway` (`FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs`), `AccountsApiSeedHelper`, `BrowserApiHelper.PostJsonAsync` und die bUnit-Test-Doubles `TestListProvider`/`MobileRowsProvider` (`GenericListPageTests_MobileFilters.cs:72,99`) sind vorhanden — alle im Plan benannten Voraussetzungen sind real.
- **Summenregel konsistent:** Die Unit-Test-Anforderung `ColumnWidths_SpecifiedSumAtMost100Percent` parametrisiert exakt die drei umzurechnenden ViewModels und prüft die verbindliche Regel (spezifizierte Breiten ≤ 100 %), die die No-Scroll-Garantie für breitenlose Spalten absichert — schließt die Lücke „kein Erwartungswert für resultierende Spaltenbreiten" aus Prüfung 1.
- **Kleinster Edge-Fall (kosmetisch, kein Planmangel):** Bei `McpAccessListViewModel` und sehr schmalem Desktop-Viewport kann die flexible `name`-Spalte auf ~0 Breite schrumpfen — die No-Scroll-Garantie bleibt gewahrt; die E2E-Sichtprüfung bei ~960 px deckt das Bild ab.
