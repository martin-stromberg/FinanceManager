# Umsetzungsplan: UX der Datentabellen verbessern (Issue #616)

## Übersicht

Die Datentabellen des zentralen Renderers `GenericListPage<TItem>` erhalten ein einheitliches `table-layout: fixed` mit einzeiliger „…“-Kürzung (`text-overflow: ellipsis`) und `title`-Tooltips mit dem Volltext. Die globale Regel `.fm-table.wide { min-width: 1100px; }` in `app.StatementDraftDetail.css` — die Hauptursache der horizontalen Scrollleiste — wird für `GenericListPage`-Tabellen gezielt außer Kraft gesetzt, ohne `QuickEditTable`, `AttachmentsPanel` und `SetupAttachmentCategoriesTab` (ebenfalls `.fm-table.wide`, aber kein `GenericListPage`) zu verändern. Betroffen sind `GenericListPage.razor` und `app.css`; ViewModels, mobile Kartenansicht und alle anderen Tabellen bleiben unverändert.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine `.fm-table.wide`-Tabelle innerhalb `.table-responsive.generic-list-table-wrap`, gerendert von `GenericListPage<TItem>` aus `Provider.Columns` (`ListColumn`) und `Provider.Records` (`ListRecord`/`ListCell`) — inklusive eingebetteter Listen desselben Renderers (`BudgetRuleListViewModel` in `GenericCardPage`, `StatementDraftEntriesListViewModel`, `McpAccessListViewModel` in `SetupMcpTab`). Gilt nur für Viewport > 900 px. |
| Auslösende Ereignisse | Kein fachliches Ereignis — Rendering der Seite und jede Änderung der Containerbreite (Browser-Layout, rein CSS-/Markup-getrieben). |
| Erwartete Wirkung | Keine horizontale Scrollleiste an der Tabelle im Desktop-Bereich; Spalten verteilen sich proportional (`%`/leere Breiten flexibel, `px`/`rem` fix); überlange Zellinhalte werden einzeilig mit „…“ gekürzt; der Volltext ist per Mouse-Over (`title`) sichtbar. |
| Umgang mit fehlenden Objekten | `ListColumn.Width` = `""`/`null` → flexible Spalte mit proportionalem Anteil der Restbreite. `ListRecord.Hint`-Zeilen (`colspan`) und `.generic-list-mobile-cards` bleiben Bestand und werden nicht strukturell verändert. Leere `cell.Text` → kein `title`-Attribut. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | `QuickEditTable` bleibt unverändert (eigener Renderer mit eigener `hasPixelWidths`-Logik, `QuickEditTable.razor:324-325`; behält `min-width: 1100px` und darf bei Überbreite weiter scrollen) | Die Tabelle enthält Eingabefelder (Quick-Edit-Modus); proportionales Schrumpfen auf beliebige Breite würde die Bedienbarkeit der Eingaben verschlechtern. Kein `GenericListPage`-Verbraucher. | bestätigt (2026-12-01, Festlegung durch Bearbeiter; per Issue-Kommentar an #616 kommuniziert) |
| 2 | `AttachmentsPanel` und `SetupAttachmentCategoriesTab` behalten `min-width: 1100px` und das bisherige Scrollverhalten | Kein `GenericListPage`-Renderer; außerhalb des in der Anforderung genannten Ansichtenkreises. Die geplante Überschreibung wirkt bewusst nur unterhalb `.generic-list-table-wrap`. | bestätigt (2026-12-01, s. o.) |
| 3 | Keine Änderung am mobilen Layout unter 900 px (Kartenansicht `.generic-list-mobile-cards` bleibt unverändert) | Explizit aus der Anforderung ausgeschlossen. | bestätigt (2026-12-01, s. o.) |
| 4 | Keine Spalten-Resize-Interaktion, keine Persistenz von Spaltenbreiten, keine mehrzeilige Kürzung (`-webkit-line-clamp`), keine Änderung an Inhalt/Anzahl/Reihenfolge/Ausrichtung der Spalten und an `ListCell`-Inhalten | Explizit aus der Anforderung ausgeschlossen. | bestätigt (2026-12-01, s. o.) |
| 5 | Bei `AllowHtml`-Zellen (nur `SavingsPlansListViewModel`, Zellen Datum und Status-SVG) wird kein `title` gesetzt | Der Zelltext ist rohes SVG-/HTML-Markup — als Tooltip wäre er ein bedeutungsloser XML-String. | bestätigt (2026-12-01, s. o.) |
| 6 | Posten-Listen (`/list/postings/*`), Wertpapier-Kursliste und die Kontoauszug-Eintragstabelle werden vom zentralen Renderer miterfasst; die `rem`-Breiten der Posten- und Eintrags-ViewModels werden in `%` umgerechnet (die Kursliste verwendet nur feste `px` — keine Umrechnung), sodass die No-Scroll-Garantie auch dort ab 901 px gilt | Zentrale Umsetzung erfasst sie zwangsläufig; Entscheidung zu Offenem Punkt 1: volle Garantie statt Rest-Scrollen unter ~1100 px. | bestätigt (2026-12-01, s. o.) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Aktivierung des Fixed-Layouts | `table-layout: fixed` wird nicht mehr über `hasPixelWidths`/die `fixed-layout`-Klasse gesteuert, sondern fest per CSS-Selektor `.generic-list-table-wrap .fm-table.wide { table-layout: fixed; min-width: 0; }` in `app.css` gesetzt | Die Wrapper-Klasse `.generic-list-table-wrap` existiert bereits und ist exklusiv für `GenericListPage` — die Regel greift damit automatisch für alle Listen- und eingebetteten Ansichten, ohne `QuickEditTable` & Co. zu berühren. `hasPixelWidths` entfällt komplett aus dem Markup. |
| Beseitigung von `min-width: 1100px` | Die globale Regel `.fm-table.wide { min-width: 1100px; }` in `app.StatementDraftDetail.css:9-11` bleibt bestehen; sie wird per Selektor `.generic-list-table-wrap .fm-table.wide { min-width: 0; }` (Spezifität **(0,3,0) > (0,2,0)**) nur für `GenericListPage`-Tabellen überschrieben | Achtung Kaskade: `.generic-list-table-wrap .fm-table` hätte nur (0,2,0) — dieselbe Spezifität wie `.fm-table.wide` — und `app.css` (`App.razor:13`) lädt **vor** `app.StatementDraftDetail.css` (`App.razor:20`); der Override würde also verlieren. `.wide` im Selektor erhöht die Spezifität auf (0,3,0) und gewinnt unabhängig von der Ladereihenfolge. Minimaler Diff, kein Seiteneffekt auf `QuickEditTable`/`AttachmentsPanel`/`SetupAttachmentCategoriesTab`, die die Mindestbreite weiter nutzen. |
| Standort der Ellipsis-Regeln | Neue Regeln in `app.css` (UTF-8) unter `.generic-list-table-wrap`; die vorhandenen `.fixed-layout`-Regeln in `app.SavingsPlanList.css` bleiben unverändert | `app.SavingsPlanList.css` ist Windows-1252-codiert — ein Edit birgt Encoding-Risiken; die alten Regeln bleiben funktional für `QuickEditTable` erhalten. |
| Symbol-Zellen (`ListCellKind.Symbol`) | Dedizierte Klasse `cell-symbol` auf den beiden Flex-Wrappern (`GenericListPage.razor:89,99`) plus CSS: `min-width: 0`/`overflow: hidden` am Wrapper, `ellipsis` am inneren `span` | `text-overflow` greift in Flex-Containern nur, wenn das Flex-Item `min-width: 0` und `overflow: hidden` trägt; eine dedizierte Klasse ist lesbarer als generische `td > div`-Selektoren. |
| Tooltip-Auslösung | Generelles `title`-Attribut ohne JS-Messung — auf jedem `td` mit nicht-leerem Text, zusätzlich `col.Title` auf `th` | Präzedenzfälle im Projekt (`QuickEditTable.razor:373`, `UploadStatus.razor:23`, Ribbon-Buttons) nutzen statische `title`; eine `scrollWidth`/`clientWidth`-Messung pro Zelle via `IJSRuntime` wäre der einzige JS-Eingriff ohne echten Mehrwert. |
| Tooltip-Inhalt je `ListCellKind` | `Text`/`Symbol` → `cell.Text`; `Currency` → `(cell.Amount ?? 0m).ToString("C", CurrentCulture)`; `AllowHtml` → kein `title` | `title` zeigt exakt den sichtbaren (gekürzten) Volltext; bei `AllowHtml` ist der Text rohes Markup (s. Scope-Ausschluss 5). |
| Breiten-Semantik | `Width` bleibt freier CSS-String; `px` gelten als fixe Spalten (vom Schrumpfen ausgenommen), `%`/leer als proportionale Spalten. `rem`-Breiten werden **nicht** als fixe Spalten behalten — sie werden in den drei betroffenen ViewModels in `%` umgerechnet (s. Abschnitt „`rem`-Breiten-Umrechnung"). | `table-layout: fixed` honoriert spezifizierte Breiten; Symbol-/Status-Spalten (48–160 px) sollen nicht schrumpfen. `rem` ist container-abhängig starr (~16 px/rem): 62 rem ≈ 990 px verletzt die No-Scroll-Garantie knapp über 900 px — daher Umrechnung in `%`. Für alle übrigen Ansichten liegt die Summe fixer `px`-Breiten (max. ~610 px bei MCP-Zugängen) deutlich unter der Containerbreite ab 901 px. |
| `rem`→`%`-Umrechnungsregel | Faktor **1:1** — jeder `rem`-Wert wird zur gleichen Zahl in `%` (`"8rem"` → `"8%"`) | Einfache, prüfbare Regel: erhält die relativen Proportionen zwischen den `rem`-Spalten; in allen drei Tabellen bleibt die Summe der angegebenen Breiten ≤ 100 % (84 % / 64 % / 61,5 %), sodass den breitenlosen Spalten ein Restanteil bleibt. Alternativen mit Normalisierung der Summe auf 100 % würden den Restanteil breitenloser Spalten unter `table-layout: fixed` auf null setzen — verworfen. |
| Zahlen-/Datumsspalten | Einheitliche Ellipsis-Regel auch für `ListColumnAlign.Right`/`ListCellKind.Currency` — keine Mindestbreite, kein Sonder-`nowrap` | Konsistentes Verhalten über alle Spalten; der `title`-Tooltip stellt den Vollbetrag sicher. |

## Programmabläufe

### Rendern der Datentabelle (Desktop, Viewport > 900 px)

1. `ListPage` (Route `/list/{Kind}/{SubKind?}/{Id?}`), `GenericCardPage` (eingebettete Liste) oder `SetupMcpTab` rendert `GenericListPage` mit einem `IListProvider`.
2. `GenericListPage` rendert `.table-responsive.generic-list-table-wrap > table.fm-table.wide` — ohne `hasPixelWidths`-Auswertung, ohne `fixed-layout`-Klassenumschaltung.
3. `app.css` setzt auf die Tabelle `table-layout: fixed` und `min-width: 0` (Selektor `.generic-list-table-wrap .fm-table.wide`, Spezifität (0,3,0) — schlägt `.fm-table.wide { min-width: 1100px; }` trotz früherer Ladeposition von `app.css`); `th`/`td` erhalten `overflow: hidden; text-overflow: ellipsis; white-space: nowrap`.
4. Spaltenaufteilung durch den Browser: `th` mit `width:`-Inline-Style in `px` erhalten ihre Festbreite; `%`- und breitenlose Spalten teilen die Restbreite proportional (in allen `rem`-konvertierten Tabellen bleibt die angegebene Summe ≤ 100 %, sodass den breitenlosen Spalten ein Restanteil bleibt).
5. Jede `td` trägt `title` mit dem Volltext (via neuer Hilfsmethode `GetCellTitle`), jede `th` trägt `title` mit `col.Title`; Symbol-Zellen rendern den Flex-Wrapper mit Klasse `cell-symbol`.
6. Bei Fenster-/Container-Verkleinerung schrumpfen die flexiblen Spalten proportional; überlange Inhalte werden mit „…“ gekürzt und per nativesm Tooltip lesbar.
7. Unter 900 px blendet die bestehende Media-Query die Tabelle aus und zeigt `.generic-list-mobile-cards` — unverändert.

Beteiligte Klassen/Komponenten: `GenericListPage<TItem>`, `ListPage`, `GenericCardPage`, `SetupMcpTab`, `app.css`, `app.StatementDraftDetail.css` (nur überschrieben, nicht geändert).

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `ListTableLayoutPlaywrightTests` | E2E-Testklasse (`FinanceManager.Tests.E2E/Tests/Lists/`) | Playwright-Nachweis: kein Tabellen-Überlauf, proportionale Breiten, Ellipsis + `title`-Tooltip in den betroffenen Ansichten |

Keine neuen Produktivklassen — die Umsetzung ist reines Markup/CSS in `GenericListPage.razor` und `app.css`.

## Änderungen an bestehenden Klassen

### `GenericListPage<TItem>` (`FinanceManager.Web/Components/Pages/GenericListPage.razor`, Blazor-Komponente)

- **Entfernt:** `hasPixelWidths`-Auswertung (Zeile 37) und die bedingte `fixed-layout`-Klasse am `<table>` (Zeile 39) — die Tabelle wird `class="fm-table wide"`; das Layout steuert allein das CSS.
- **Geändertes Markup `<th>` (Zeile 47):** ergänzt `title="@col.Title"` (nur wenn `col.Title` nicht leer/whitespace).
- **Geändertes Markup `<td>` (Zeile 70):** ergänzt `title` mit dem Ergebnis von `GetCellTitle(cell)` — Attribut nur rendern, wenn die Methode nicht `null` liefert (leere Texte, `AllowHtml`).
- **Geändertes Markup Symbol-Zellen (Zeilen 89, 99):** die `display:flex`-Wrapper erhalten die Klasse `cell-symbol` (`<div class="cell-symbol" style="display:flex;…">`).
- **Geändertes Markup Hint-`td` (Zeile 120):** der Text der `rec.Hint`-Zeile wird in eine lokale Variable `hintText` extrahiert (gleiche Ausdruck wie bisher: `(Localizer != null) ? LocalizeInline(Localizer?[rec.Hint] ?? rec.Hint) : LocalizeInline(rec.Hint)`) und die `<td colspan>` erhält `title="@hintText"` — stellt den Volltext-Tooltip auch für von der Ellipsis-Regel gekürzte Hint-Zeilen sicher.
- **Neue Methode:** `GetCellTitle(ListCell cell)` → `string?` — liefert `cell.Text` für `Text`/`Symbol`, den formatierten Betrag für `Currency`, `null` für `AllowHtml` oder leere/`null`-Texte.
- **Hinweis:** `src="api/attachments/{id}/download"` und `use href="icons/sprite.svg#image"` bleiben relativ — `RazorRootAbsolutePathTests` muss grün bleiben; keine root-absoluten Literale hinzufügen.

### `app.css` (`FinanceManager.Web/wwwroot/css/app.css`)

- **Neue Regeln** im Bereich der Generic-List-/Tabellen-Styles (vor dem `@media (max-width: 900px)`-Block):
  - `.generic-list-table-wrap .fm-table.wide` — `table-layout: fixed; min-width: 0;` (**(0,3,0)** — überschreibt `.fm-table.wide { min-width: 1100px; }` aus `app.StatementDraftDetail.css` nur in diesem Kontext, obwohl `app.css` in der Kaskade früher lädt).
  - `.generic-list-table-wrap .fm-table th, .generic-list-table-wrap .fm-table td` — `overflow: hidden; text-overflow: ellipsis; white-space: nowrap;` (kein konkurrierender Selektor — kein Kaskadenkonflikt).
  - `.generic-list-table-wrap .fm-table td .cell-symbol` — `min-width: 0; overflow: hidden;` und `.cell-symbol > span` — `min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;` (Ellipsis innerhalb des Flex-Containers).
- **Unverändert:** `.table-responsive { overflow-x: auto; }` (bleibt als erlaubter technischer Fallback), der `@media (max-width: 900px)`-Block (Tabelle → Karten).

### `app.StatementDraftDetail.css` / `app.SavingsPlanList.css`

- **Keine Änderung.** Die `.fm-table.wide { min-width: 1100px; }`-Regel bleibt für `QuickEditTable`, `AttachmentsPanel`, `SetupAttachmentCategoriesTab` wirksam; die `.fixed-layout`-Regeln bleiben für `QuickEditTable` erhalten. (Nebenbefund tote Regeln `.draft-entries-container`/`.col-*` bleibt bewusst unangetastet — nicht Teil der Anforderung.)

### `ListPageGateway` (`FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs`)

- **Neue Methode:** `AssertNoTableHorizontalOverflowAsync()` — misst `scrollWidth` vs. `clientWidth` des `.generic-list-table-wrap`-Containers und vergleicht die BoundingBox der Tabelle mit der des Wrappers (geometrische Assertion: Tabelle vollständig innerhalb des Containers); gibt bei Verstoß eine Offender-Diagnose analog `AssertNoHorizontalOverflowAsync` aus.

### `GenericListPageTests_MobileFilters` (`FinanceManager.Tests/Components/GenericListPageTests_MobileFilters.cs`)

- **Neue Testmethoden** für `title`-Attribute und die `cell-symbol`-Klasse (Details unter „Tests").

### `rem`-Breiten-Umrechnung (verbindlich — Entscheidung zu Offenem Punkt 1)

**Regel:** Faktor **1:1** — jedes `"Nrem"` wird zu `"N%"`. Die Summe der angegebenen Breiten (`%` + `px`) muss je ViewModel ≤ 100 % bleiben, damit Spalten ohne Breite (`""`/`null`) unter `table-layout: fixed` den restlichen proportionalen Anteil erhalten. Fixe `px`-Breiten bleiben unverändert.

**`BasePostingsListViewModel`** (`ViewModels/Postings/Common/BasePostingsListViewModel.cs:31-41` — deckt ab: `AccountPostingsListViewModel`, `ContactPostingsListViewModel`, `SavingsPlanPostingsListViewModel`):

| Spalte | Aktuell | Neu |
|--------|--------|-----|
| `date` | `8rem` | `8%` |
| `valuta` | `8rem` | `8%` |
| `amount` | `10rem` | `10%` |
| `kind` | `9rem` | `9%` |
| `postingtype` | `9rem` | `9%` |
| `recipient` | `null` | `null` (unverändert) |
| `subject` | `22%` | `22%` (unverändert) |
| `description` | `null` | `null` (unverändert) |
| `marks` | `8rem` | `8%` |
| `preliminary` | `5rem` | `5%` |
| `storno` | `5rem` | `5%` |

Angegebene Summe: **84 %** → `recipient` und `description` teilen die restlichen 16 % (~8 % je Spalte).

**`SecurityPostingsListViewModel`** (`ViewModels/Postings/SecurityPostingsListViewModel.cs:32-41`):

| Spalte | Aktuell | Neu |
|--------|--------|-----|
| `date` | `8rem` | `8%` |
| `valuta` | `8rem` | `8%` |
| `kind` | `9rem` | `9%` |
| `quantity` | `7rem` | `7%` |
| `amount` | `10rem` | `10%` |
| `subject` | `22%` | `22%` (unverändert) |
| `description` | `null` | `null` (unverändert) |

Angegebene Summe: **64 %** → `description` erhält die restlichen 36 %.

**`StatementDraftEntriesListViewModel`** (`ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs:581-590`):

| Spalte | Aktuell | Neu |
|--------|--------|-----|
| `symbol` | `2.5rem` | `2.5%` |
| `date` | `8rem` | `8%` |
| `amount` | `10rem` | `10%` |
| `recipient` | `""` | `""` (unverändert) |
| `subject` | `""` | `""` (unverändert) |
| `savingsplan` | `12rem` | `12%` |
| `security` | `12rem` | `12%` |
| `postingtype` | `9rem` | `9%` |
| `status` | `8rem` | `8%` |

Angegebene Summe: **61,5 %** → `recipient` und `subject` teilen die restlichen 38,5 % (~19 % je Spalte).

**Keine Änderung:** `SecurityPricesListViewModel` (`/list/securities/prices/{id}`) verwendet nur `120px`+`120px` fest — Summe 240 px, deutlich unter 901 px.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine — es gibt keine neuen oder geänderten Eingaben; `ListColumn.Width` bleibt ein freier CSS-String ohne neue Wertbereichsregeln.

## Konfigurationsänderungen

Keine — das Verhalten gilt global und fest für den `GenericListPage`-Renderer; der 900-px-Breakpoint bleibt unverändert.

## Seiteneffekte und Risiken

- **Spaltenproportionen ändern sich sichtbar:** `table-layout: fixed` verteilt Spalten strikt nach den angegebenen Breiten (bisher: `auto`-Layout, inhaltsgetrieben). Bei Ansichten mit vielen breitenlosen Spalten (`BudgetCategoryListViewModel`: 5× `""`) erhalten diese je den gleichen Anteil — bewusst so vorgesehen („proportionale Spalten"). Screenshot-Belege der E2E-Tests dokumentieren die neuen Proportionen.
- **Hint-Zeilen kürzen einzeilig:** `rec.Hint`-`td` (`colspan`, `GenericListPage.razor:120`) fällt unter die Ellipsis-Regel — lange Hinweise werden mit „…" gekürzt statt umgebrochen; o `title` com `hintText` (especificado na Änderungsliste) zeigt den Volltext. Abnahme im Review der Kontoauszug-Ansicht (häufigster Hint-Nutzer).
- **Rechts ausgerichtete Beträge** werden ebenfalls einzeilig gekürzt; `title` zeigt den vollständigen formatierten Betrag.
- **QuickEditTable/AttachmentsPanel/SetupAttachmentCategoriesTab:** bewusst unverändert — `min-width: 1100px` bleibt wirksam; die Überschreibung ist auf `.generic-list-table-wrap` begrenzt. Spezifität resolvida no Selektor (0,3,0) — kein `!important` nötig.
- **`AllowHtml`-Zellen** (Sparpläne: Datum, Status-SVG) erhalten kein `title`; die Ellipsis-Regel greift auf `td`-Ebene — verschachteltes Markup (SVG) kürzt sich visuell per `overflow: hidden`, ohne „…"-Garantie im Inline-SVG.
- **Keine resx-Änderungen nötig:** `title` enthält ausschließlich dynamische Zelltexte, keine Labels.
- **Keine neuen Enum-Member** → `EnumCoverageTests` unverändert. Keine Backup-relevanten Felder (AGENT.md) → keine `*BackupDto`-Anpassungen.

## Umsetzungsreihenfolge

1. **CSS-Regeln in `app.css` ergänzen**
   - Voraussetzungen: keine (Datei vorhanden, UTF-8).
   - Beschreibung: `.generic-list-table-wrap`-Regelblock anlegen: `table-layout: fixed` + `min-width: 0` auf dem Selektor `.generic-list-table-wrap .fm-table.wide` **(0,3,0 — erforderlich, da `app.css` in der Kaskade vor `app.StatementDraftDetail.css` lädt)**, `th`/`td`-Ellipsis und `.cell-symbol`-Flex-Regeln.

2. **`GenericListPage.razor` anpassen**
   - Voraussetzungen: Schritt 1 (Klassennamen `cell-symbol`, Wrapper-Selektor müssen übereinstimmen).
   - Beschreibung: `hasPixelWidths` entfernen; `table` ohne bedingte Klasse; `title` auf `th`/`td`; `cell-symbol`-Klasse auf Symbol-Wrappern; `title` na Hint-`td` com `hintText` extraído; Hilfsmethode `GetCellTitle` im `@code`-Block.

3. **bUnit-Tests ergänzen**
   - Voraussetzungen: Schritt 2; vorhandene Test-Doubles `TestListProvider`/`MobileRowsProvider` in `GenericListPageTests_MobileFilters`.
   - Beschreibung: Neue Tests für `title`-Attribute (Text/Symbol/Currency), `AllowHtml`-Sonderfall, `th`-Titel und `cell-symbol`-Klasse.

4. **E2E-Helper und `ListTableLayoutPlaywrightTests` anlegen**
   - Voraussetzungen: Schritte 1–2; `PlaywrightWebAppFixture`, `PlaywrightSessionOptions` (Viewport), `ListPageGateway`, `AccountsApiSeedHelper`/`BrowserApiHelper` (vorhanden).
   - Beschreibung: `AssertNoTableHorizontalOverflowAsync` in `ListPageGateway`; neue E2E-Testklasse mit Desktop-Viewports (1280 und ~960 px), Seeding eines Kontos mit sehr langem Namen, Screenshot-Belegen via `CaptureAsync`.

5. **`rem`→`%`-Umrechnung in den drei Postings-/Eintrags-ViewModels**
   - Voraussetzungen: Schritte 1–2.
   - Beschreibung: `Width`-Angaben `rem` → `%` (fator 1:1) in `BasePostingsListViewModel`, `SecurityPostingsListViewModel`, `StatementDraftEntriesListViewModel`, gemäß den Verteilungstabellen im Abschnitt „`rem`-Breiten-Umrechnung" (Summen: 84 % / 64 % / 61,5 %). No-Scroll-Garantie ab 901 px für alle `GenericListPage`-Tabellen.

6. **Vollständiger Testlauf**
   - Voraussetzungen: Schritte 1–4 (bzw. 5).
   - Beschreibung: `dotnet test` für `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`; Sichtprüfung der `acceptance-shots`-Screenshots.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `GetCellTitle`-Abdeckung via gerendertem Markup: `Td_RendersTitle_ForTextCell` | `GenericListPageTests_MobileFilters` | `td[title]` enthält `cell.Text` bei `ListCellKind.Text` |
| `Td_RendersTitle_ForCurrencyCell` | `GenericListPageTests_MobileFilters` | `title` enthält den formatierten Betrag (`ToString("C")`) |
| `Td_RendersTitle_ForSymbolCell` + `cell-symbol`-Klasse am Wrapper | `GenericListPageTests_MobileFilters` | `title` = `cell.Text`; `.cell-symbol` im Markup |
| `Td_OmitsTitle_WhenAllowHtmlOrEmpty` | `GenericListPageTests_MobileFilters` | Kein `title`-Attribut bei `AllowHtml`- und Leer-Zellen |
| `Td_RendersTitle_ForHintRow` | `GenericListPageTests_MobileFilters` | `td[colspan]` da `rec.Hint`-Zeile trägt `title` com o texto resolvido do hint |
| `Th_RendersTitle_WithColumnTitle` | `GenericListPageTests_MobileFilters` | `th[title]` = `col.Title` |
| `ColumnWidths_SpecifiedSumAtMost100Percent` (parametrisiert über `BasePostingsListViewModel`, `SecurityPostingsListViewModel`, `StatementDraftEntriesListViewModel`) | Unit-Test des ViewModels (Testklasse des jeweiligen ViewModels) | Summe der `Width`-Angaben mit `%`-Endung ≤ 100 %, damit breitenlose Spalten einen Restanteil > 0 unter `table-layout: fixed` erhalten |
| `AssertNoTableHorizontalOverflowAsync` (Hilfsmethode) | `ListPageGateway` | Geometrische Assertion: `.generic-list-table-wrap` ohne horizontales Überlaufen (scrollWidth ≤ clientWidth, Tabelle innerhalb der Wrapper-BoundingBox) mit Offender-Diagnose |
| `GenericListPage`-Test-Provider mit `Text`/`Symbol`/`Currency`/`AllowHtml`-Zellen (Hilfsmethode/Test-Double) | `GenericListPageTests_MobileFilters` | Stellt `IListProvider` mit allen Zellarten bereit |

### Betroffene bestehende Tests

Keine — kein bestehender Test assertiert `fixed-layout`, `title`-Attribute oder Tabellenbreiten. `RazorRootAbsolutePathTests` bleibt unverändert gültig (es werden keine root-absoluten Referenzen eingeführt); `EnumCoverageTests` unverändert (keine neuen Enum-Member).

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | `/list/accounts` bei Viewport 1280 px und ~960 px (> 900 px): `.generic-list-table-wrap` ohne horizontales Überlaufen; Tabelle innerhalb der Wrapper-BoundingBox; Spalten füllen die Breite | `FinanceManager.Tests.E2E/Tests/Lists/ListTableLayoutPlaywrightTests.cs` | Keine horizontale Scrollleiste; proportionale Spaltenverteilung | Nur ein echter Browser berechnet `table-layout: fixed` und Overflow — bUnit kann keine Layout-Berechnung nachweisen |
| Pflicht | Konto mit sehr langem Namen (Seeding via `AccountsApiSeedHelper.CreateAccountAsync`): betroffene `td` zeigt „…" (scrollWidth > clientWidth), `title` enthält Volltext, Tabelle bleibt im Wrapper | `ListTableLayoutPlaywrightTests` | Einzeilige Kürzung + Volltext per Tooltip | Ellipsis- und `title`-Verhalten ist nur im gerenderten DOM des Browsers verifizierbar |
| Pflicht | Budgetdetail `/card/budget(s)/{id}` mit Regel (eingebettete `BudgetRuleListViewModel`-Tabelle): kein Überlauf des eingebetteten Wrappers. Seeding: Budget + Regel via API REST (`BrowserApiHelper`/`PostJsonAsync`, mesma convenção de `AccountsApiSeedHelper`) | `ListTableLayoutPlaywrightTests` | Eingebettete Listen erfasst | Nachweis, dass die zentrale Umsetzung auch im `GenericCardPage`-Kontext greift |
| Empfohlen | Setup-Tab „KI" (`SetupMcpTab`/`McpAccessListViewModel`) bzw. `/list/users`: keine Überbreite | `ListTableLayoutPlaywrightTests` | Abdeckung des dritten `GenericListPage`-Einbettungspunkts | Gleicher Renderer, anderer Host-Kontext (Setup-Register) |
| Pflicht | `/list/postings/…` bzw. Kontoauszug-Eintragstabelle bei 960 px: kein Überlauf (nach `rem`→`%`-Umrechnung) | `ListTableLayoutPlaywrightTests` | Volle No-Scroll-Garantie ab 901 px auch für `rem`-umgerechnete Tabellen | Nachweis der Umrechnung und der generellen Garantie |

Alle E2E-Tests nutzen `PlaywrightWebAppFixture.CreateSessionAsync(new PlaywrightSessionOptions { ViewportSize = … })` für Desktop-Viewports und `CaptureAsync` für `acceptance-shots`-Screenshots (Projektkonvention).

Bestehende E2E-Tests, die angepasst werden müssen: **Keine.** `AccountsOverviewStatisticsPlaywrightTests.AssertNoHorizontalOverflowAsync` (Dokument-Ebene) profitiert von der Änderung; Zeilen-Lokatoren (`tbody tr:visible` / `.generic-list-mobile-card`) bleiben gültig.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: Kontenliste ohne Scrollleiste | Nutzer öffnet `/list/accounts` im Desktop-Browser (1280 px) | Angemeldet, ≥1 Konto mit langem Namen/IBAN vorhanden; Seite rendert `GenericListPage` | Seite lädt → Tabelle mit `table-layout: fixed`; Nutzer verkleinert das Fenster auf ~960 px | Keine horizontale Scrollleiste am Tabellen-Container; Spalten schrumpfen proportional; lange Texte zeigen „…"; Mouse-Over zeigt Volltext | `ListTableLayoutPlaywrightTests` (geometrische Assertion + Screenshot) |
| 2 | Eingebettete Liste im Kartenkontext | Nutzer öffnet `/card/budget/{id}` | Budget mit ≥1 Regel vorhanden | Karte rendert; eingebettete Regeltabelle erscheint | Regeltabelle ohne Scrollleiste, Spalten proportional, „…"+Tooltip bei Überlänge | `ListTableLayoutPlaywrightTests` |
| 3 | Fehlende Objekte: leere Liste / breitenlose Spalten | Nutzer öffnet `/list/budget/categories` ohne Einträge bzw. Liste mit ausschließlich breitenlosen Spalten | Keine Datensätze oder Spaltenset nur mit `Width = ""` | Seite lädt | Leere Liste zeigt `EmptyText` (Bestand); befüllte Tabelle verteilt alle Spalten gleichmäßig proportional; kein Fehlerzustand | bUnit-/E2E-Beleg, Screenshot |
| 4 | Mobiler Zustand unverändert | Nutzer öffnet `/list/accounts` bei Viewport ≤ 900 px | Angemeldet, Konten vorhanden | Seite lädt | Kartenansicht `.generic-list-mobile-cards` statt Tabelle; Inhalt/Verhalten der Karten unverändert | Bestehende mobile Lokator-Tests bleiben grün; optional Screenshot |
| 5 | Nicht betroffene Tabelle bleibt scrollfähig | Nutzer öffnet Kontoauszug-Detail im Quick-Edit-Modus bei ~960 px | Kontoauszug mit Einträgen; Quick-Edit aktiv | `QuickEditTable` rendert | `min-width: 1100px` wirkt weiter; Tabelle darf horizontal scrollen — Verhalten unverändert (bewusster Ausschluss) | Sichtprüfung/Screenshot im Review |

## Offene Punkte

Keine — alle offenen Punkte wurden am 2026-12-01 entschieden (Festlegung durch den Bearbeiter anhand der untenstehenden Empfehlungen; per Issue-Kommentar an #616 kommuniziert, Einwände dort oder am PR möglich):

| # | Offener Punkt | Entscheidung |
|---|---------------|--------------|
| 1 | Mindestbreiten-Garantie für `rem`-schwere Tabellen: Posten-Listen (`/list/postings/*`), Wertpapier-Kursliste und die eingebettete Kontoauszug-Eintragstabelle tragen ~62 rem feste Spaltenbreiten (≈ 990 px). | **Entschieden:** `rem`-Breiten in `BasePostingsListViewModel`, `SecurityPostingsListViewModel` und `StatementDraftEntriesListViewModel` werden in `%` umgerechnet — fator 1:1 (`"Nrem"` → `"N%"`), mit angegebener Summe ≤ 100 % je ViewModel (84 % / 64 % / 61,5 %), gemäß den Tabellen im Abschnitt „`rem`-Breiten-Umrechnung". Wertpapier-Kursliste (`SecurityPricesListViewModel`) verwendet nur `px` — keine Änderung. Volle No-Scroll-Garantie ab 901 px. |
| 2 | Untergrenze der No-Scroll-Garantie: gilt „keine Scrollleiste" faktisch für jede Breite > 900 px, oder wird eine Untergrenze (z. B. 1024 px) toleriert? | **Entschieden:** volle Garantie für jede Breite > 900 px (durch die `rem`→`%`-Umrechnung aus Punkt 1 erreichbar). |
