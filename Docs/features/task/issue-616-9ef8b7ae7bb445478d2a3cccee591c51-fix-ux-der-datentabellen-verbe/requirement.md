# Übersetzte Anforderung

## Fachliche Zusammenfassung

Die Datentabellen der Übersichtslisten werden in der Desktop-Ansicht an die verfügbare Containerbreite angepasst, sodass keine horizontale Scrollleiste mehr an der Tabelle entsteht. Beim Verkleinern der Breite schrumpfen die Spalten proportional; zu breite Zellinhalte werden einzeilig mit „…“ (`text-overflow: ellipsis`) gekürzt und der vollständige Inhalt ist per Mouse-Over-Text (`title`) abrufbar. Betroffen ist der zentrale Renderer `GenericListPage<TItem>`, über den alle genannten Listenansichten sowie eingebettete Listen (z. B. die Regel-Tabelle der Budgetdetailansicht) laufen. Die mobile Kartenansicht unterhalb von 900 px bleibt unverändert.

## Fachlicher Scope

- **Verarbeitungseinheit:** Eine Datentabelle (`.fm-table.wide` innerhalb `.table-responsive.generic-list-table-wrap`), die von `GenericListPage<TItem>` aus den `Columns` (`ListColumn`) und `Records` (`ListRecord`/`ListCell`) eines `IListProvider` gerendert wird — inklusive eingebetteter Listen desselben Renderers. Gilt nur für den Desktop-Bereich (Viewport > 900 px).
- **Auslösende Ereignisse:** Kein fachliches Ereignis — das Verhalten entsteht beim Rendern der Seite und bei jeder Änderung der Fenster-/Containerbreite (Browser-Layout); rein CSS-/Markup-getrieben, ohne Nutzeraktion oder Systemtrigger.
- **Erwartete Wirkung:** In allen genannten Ansichten (Konten, Kontakte, Kontaktgruppen, Sparpläne, Sparplankategorien, Wertpapiere, Wertpapierkategorien, Kontoauszüge, Budgets, Budgetkategorien, Budgetdetail-Regeltabelle, Benutzerverwaltung, KI-Zugänge) erscheint keine horizontale Scrollleiste an der Tabelle; Spalten verbreitern/verkleinern sich proportional zur verfügbaren Breite; überlange Zellinhalte werden einzeilig mit „…“ gekürzt, der Volltext ist per Mouse-Over sichtbar.
- **Umgang mit fehlenden Objekten:** Spalten ohne Breitenangabe (`Width` = `""`/`null`) werden als flexible Spalten behandelt und erhalten einen proportionalen Anteil der Restbreite (zu bestätigen, siehe Offene Fragen). `ListRecord.Hint`-Zeilen (`colspan` über alle Spalten) sowie die bereits existierende mobile Kartendarstellung (`generic-list-mobile-cards`) sind Bestand und werden wiederverwendet bzw. nicht verändert.
- **Scope-Ausschlüsse:**
  - Keine Änderung am mobilen Layout: unter `@media (max-width: 900px)` wird weiterhin die Kartenansicht statt der Tabelle gezeigt; Inhalt und Verhalten der Karten bleiben unverändert.
  - Keine Änderung an Inhalt, Anzahl, Reihenfolge oder Ausrichtung (`ListColumnAlign`) der Spalten sowie an den Zellinhalten (`ListCell`) selbst.
  - Keine benutzerseitige Spaltenbreiten-Konfiguration, kein Spalten-Resize per Drag und keine Persistenz von Breiten.
  - Keine mehrzeilige Kürzung (`-webkit-line-clamp`) — gefordert ist ausschließlich einzeilige Kürzung mit „…“.
  - Keine Änderung an Such-/Datumsfiltern, Ladeverhalten (`IListProvider.LoadAsync`), Sortierung oder Zeilen-Klickverhalten (`OnItemClicked`).
  - `overflow-x: auto` auf dem Tabellen-Container darf als technischer Fallback bestehen bleiben, löst im Desktop-Bereich aber keine sichtbare Scrollleiste aus.

## Betroffene Klassen und Komponenten

### UI-Komponenten / Renderer (Bestand, zu ändern)

- `FinanceManager.Web/Components/Pages/GenericListPage.razor` — zentraler Tabellen-Renderer: `hasPixelWidths`-Prüfung (Zeile 37, aktiviert `fixed-layout` nur bei `px`-Breiten — `rem`-Breiten werden nicht erfasst), `<th>`/`<td>`-Markup mit Inline-`width` (Zeilen 44–114), fehlendes `title`-Attribut für den Volltext.
- `FinanceManager.Web/Components/Pages/ListPage.razor` — Route `/list/{Kind}/{SubKind?}/{Id?}`, hostet `GenericListPage` für alle Übersichtslisten.
- `FinanceManager.Web/Components/Pages/GenericCardPage.razor` (Zeile ~113) — rendert eingebettete `IListProvider` (u. a. `BudgetRuleListViewModel` in der Budgetdetailansicht, `StatementDraftEntriesListViewModel` in der Kontoauszug-Detailansicht) über `GenericListPage`.
- `FinanceManager.Web/Components/Pages/Setup/SetupMcpTab.razor` (Zeile 57) — bettet `GenericListPage` direkt ein (KI-Zugänge im Setup-Register).

### ViewModels / Spaltendefinitionen (Bestand, ggf. anzupassen)

`ListColumn` (`FinanceManager.Web/ViewModels/Common/ListRendering.cs:53`) trägt `Width` als freien CSS-String; die aktuelle Verteilung ist uneinheitlich (`px`, `%`, `rem`, leer):

- `ViewModels/Accounts/BankAccountListViewModels.cs` — Konten (`48px` Symbol, `%`-Spalten, leere Abschlussspalte)
- `ViewModels/Contacts/ContactListViewModel.cs` — Kontakte (`56px` Symbol, `%`)
- `ViewModels/Contacts/Groups/ContactGroupListViewModel.cs` — Kontaktgruppen (`56px` Symbol, leer)
- `ViewModels/SavingsPlans/SavingsPlansListViewModel.cs` — Sparpläne (`48px` Symbol, `%`)
- `ViewModels/SavingsPlans/Categories/SavingsPlanCategoryListViewModel.cs` — Sparplankategorien (`56px`, leer)
- `ViewModels/Securities/SecuritiesListViewModel.cs` — Wertpapiere (`56px`, leer, `120px`)
- `ViewModels/Securities/Categories/SecurityCategoriesListViewModel.cs` — Wertpapierkategorien (`48px`, leer)
- `ViewModels/StatementDrafts/StatementDraftsListViewModel.cs` — Kontoauszüge (`48px`, leer, `160px`, `110px`)
- `ViewModels/Budget/BudgetPurposeListViewModel.cs` — Budgets (`%`, `80px`, `120px`, leer)
- `ViewModels/Budget/BudgetCategoryListViewModel.cs` — Budgetkategorien (nur leere Breiten)
- `ViewModels/Budget/BudgetRuleListViewModel.cs` — Budgetregeln (nur `%`)
- `ViewModels/Setup/UserListViewModel.cs` — Benutzer (leer, `80px`, `160px`)
- `ViewModels/Mcp/McpAccessListViewModel.cs` — KI-Zugänge (`null`, `180px`, `110px`, `160px`)
- `ViewModels/ListViewModelFactory.cs` — Mapping Route-`Kind` → ViewModel; relevant zur vollständigen Erfassung des Gültigkeitsbereichs (u. a. `postings`, `securities/prices`, `StatementDraftEntriesListViewModel` mit `rem`-Breiten — Umfang offen, siehe Offene Fragen)

### Stylesheets (Bestand, zu ändern)

- `FinanceManager.Web/wwwroot/css/app.css` — `.table-responsive { overflow-x: auto; }` (Zeile 392), `.fm-table { width: 100%; }` (Zeile 760), Media-Query `@media (max-width: 900px)` mit Ausblendung der Tabelle und Einblendung der Karten (Zeilen 1032, 1144–1152).
- `FinanceManager.Web/wwwroot/css/app.SavingsPlanList.css` — enthält die global geladenen `.fixed-layout`-Regeln (`table-layout: fixed`, `overflow:hidden`, `text-overflow:ellipsis`, `white-space:nowrap` auf `th`/`td`, Zeilen 6–13); trotz des Dateinamens global eingebunden via `App.razor`.
- `FinanceManager.Web/Components/App.razor` — zentrale CSS-Einbindung (Zeilen 13–37); kein Resourcenzuwachs nötig, sofern vorhandene Dateien erweitert werden.

### Datenmodelle / Enums / Schnittstellen

- `ListRendering.cs` — `ListColumn`, `ListCell` (`ListCellKind` ∈ `Text`/`Symbol`/`Currency`, `AllowHtml`, `Muted`), `ListColumnAlign`; Änderungen nur falls Tooltip-/Kürzungsverhalten neue Metadaten benötigt (z. B. Kennzeichnung fixer Spalten — Entscheidung in der Planung). Neue Enum-Mitglieder wären in `EnumCoverageTests` zu ergänzen.
- `IListProvider` (`ViewModels/Common/IListProvider.cs`) — `Columns`, `Records`; Schnittstelle voraussichtlich unverändert.

### Tests (Bestand, zu erweitern)

- `FinanceManager.Tests/Components/GenericListPageTests_MobileFilters.cs` — bUnit-Tests des Renderers; neue Tests für `fixed-layout`-Klasse bzw. `title`-Attribute an dieser Stelle naheliegend.
- `FinanceManager.Tests.E2E` — Playwright-Tests mit Screenshot-Belegen; Sichtprüfung der betroffenen Listenansichten.
- `RazorRootAbsolutePathTests` — Guard gegen root-absolute Pfade; bei Markup-Änderungen beachten (keine `/`-absoluten `href`/`src`).

## Implementierungsansatz

- **Einheitliches Spaltenlayout:** `table-layout: fixed` (oder ein äquivalenter Mechanismus) verbindlich für die `GenericListPage`-Tabelle aktivieren statt nur bei `px`-Spalten — Voraussetzung dafür, dass proportionale Verkleinerung und „…“-Kürzung in allen Ansichten greifen. Die `hasPixelWidths`-Logik in `GenericListPage.razor` wird damit entweder entfallen oder auf ein einheitliches Layout umgestellt.
- **Breiten-Semantik vereinheitlichen:** `ListColumn.Width`-Angaben in ein konsistentes Verhalten überführen: `%` und leere Angaben als flexible (proportionale) Spalten, `px`/`rem` als feste Spalten — letztere ggf. von der Verkleinerung ausgenommen (Fachfrage, siehe Offene Fragen). Dabei ist sicherzustellen, dass die Summe fester + flexibler Anteile die Containerbreite nicht überschreitet, sodass `overflow-x: auto` auf `.table-responsive` nicht anspringt; alternativ `overflow-x` auf `hidden`/`clip` stellen.
- **Einzeilige Kürzung:** `white-space: nowrap; overflow: hidden; text-overflow: ellipsis` auf `td`/`th` anwenden — die Regeln existieren bereits unter `.fixed-layout` in `app.SavingsPlanList.css` und sind auf den generellen Tabellenkontext zu erweitern/umzuziehen. Sonderfälle prüfen: `ListCellKind.Symbol` (flex-Container mit `img` + `span`) und `ListCellKind.Text` mit `AllowHtml` (`MarkupString`) kürzen sich anders als reiner Text.
- **Volltext-Tooltip:** `title`-Attribut am `<td>` mit dem vollständigen Zelltext ergänzen — bei `Currency` der bereits formatierte Betrag (`ToString("C", CurrentCulture)`), bei `Symbol` der `cell.Text`, bei `AllowHtml` der Text ohne bzw. mit Markup (offen). Tooltip nur bei tatsächlich gekürztem Inhalt erfordert eine JS-Messung (`scrollWidth` vs. `clientWidth`) über die bereits injizierte `IJSRuntime` — genereller `title` wäre ohne JS umsetzbar.
- **Keine resx-Ressourcen nötig**, solange der Tooltip ausschließlich den dynamischen Zelltext enthält (kein Label); neue UI-Texte müssten sonst de/en in `Resources/*.resx` gepflegt werden.
- **Abhängigkeiten:** Die Umsetzung konzentriert sich auf `GenericListPage.razor` und die genannten CSS-Dateien; da alle Zielansichten denselben Renderer nutzen, greift die Änderung automatisch auch für nicht ausdrücklich genannte `GenericListPage`-Verbraucher (Posten-Listen, Kursliste, Kontoauszug-Eintragstabelle) — soll einer davon abweichen, wäre ein Opt-out erforderlich.

## Konfiguration

Keine Anwendungs- oder Benutzereinstellung erforderlich; das Verhalten gilt global und fest für den `GenericListPage`-Renderer (Annahme, da die Anforderung keine Konfigurierbarkeit verlangt). Der Mobile-Breakpoint von 900 px ist fest in `app.css` codiert und bleibt unverändert.

## Offene Fragen

1. **Mindestbreite:** Bis zu welcher Fenster-/Containerbreite oberhalb von 900 px muss die Tabelle ohne horizontales Scrollen auskommen — faktisch jede Breite > 900 px, oder gibt es eine Untergrenze (z. B. 1024 px), unterhalb derer minimale Überbreite toleriert wird?
2. **Fixe Spalten:** Sollen Spalten mit fester Breite (`px`/`rem` — Symbol-/Icon-Spalten mit 48/56 px, schmale Status-/Aktionsspalten, `rem`-Spalten der Posten- und Kontoauszug-Eintragstabellen) von der proportionalen Verkleinerung ausgenommen werden oder ebenfalls schrumpfen?
3. **Zahlen-/Datumsspalten:** Sollen rechts ausgerichtete Betrags- und Datumsspalten (`ListColumnAlign.Right`, `ListCellKind.Currency`) eine Mindestbreite behalten bzw. `nowrap` ohne Kürzung erhalten — oder werden auch sie mit „…“ gekürzt?
4. **Tooltip-Auslösung:** Soll der Mouse-Over-Volltext nur erscheinen, wenn der Inhalt tatsächlich gekürzt ist (erfordert JS-Messung pro Zelle), oder generell auf jeder Zelle (reines `title`-Attribut, ohne JS)?
5. **Geltungsbereich:** Nur die gelisteten Ansichten oder alle `GenericListPage`-Tabellen — einschließlich Posten-Listen (`/list/postings/{account|contact|savings-plan|security}/{id}`), Wertpapier-Kursliste (`/list/securities/prices/{id}`) und der Posten-Tabelle in der Kontoauszug-Detailansicht (`StatementDraftEntriesListViewModel`, eingebettet)? Bei zentraler Umsetzung im Renderer sind diese automatisch erfasst; ein Ausschluss müsste explizit gefordert werden.
6. **`AllowHtml`-Zellen:** Welcher Text soll im Tooltip erscheinen — der rohe HTML-String oder ein entmarkiertes Plain-Text-Äquivalent?
7. **`rem`-Breiten:** `hasPixelWidths` erkennt aktuell nur `px`-Endungen — gelten `rem`-Angaben (Posten, Kontoauszug-Einträge) als „definierte Festbreite“ im Sinne von Frage 2?
