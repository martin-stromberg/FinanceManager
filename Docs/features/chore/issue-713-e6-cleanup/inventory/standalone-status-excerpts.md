# Historical task table status

Only explicit pending status rows are quoted; all originals remain at the preservation commit.

## Docs/features/task/1782b0bc161b4806b1fcc5e756a81fef-csv-excel-export-im-kontoauszu-tasks.md
Merged PR 438; completed status rows 15; pending status rows 0.

## Docs/features/task/893f55ec07bc440f8d906b4f0ef259a9-berichtsfilter-fuer-postenart-tasks.md
Merged PR 546; completed status rows 30; pending status rows 0.

## Docs/features/task/8fe0b9cee72c42b7a287a1b7d0f81835-reparatur-des-kontoauszugimpor-tasks.md
Merged PR 415; completed status rows 8; pending status rows 0.

## Docs/features/task/issue-406-7de2de9b679a4021b6f3ea939f184692-analyse-von-todeskreuz-und-wei-tasks.md
Merged PR 436; completed status rows 43; pending status rows 0.

## Docs/features/task/issue-407-6649a26ae4f64584a4d63cb840b22d7d-bug-anhaenge-lassen-sich-nicht-tasks.md
Merged PR 408; completed status rows 8; pending status rows 0.

## Docs/features/task/issue-440-c369169baecf4101a642aea9908a0a86-anmeldetoken-wird-waehrend-der-tasks.md
Merged PR 441; completed status rows 20; pending status rows 0.

## Docs/features/task/issue-512-792bcd2ce213443da09c8fc1af79b660-dashboard-kachel-depotentwickl-tasks.md
Merged PR 513; completed status rows 42; pending status rows 0.

## Docs/features/task/issue-530-6dab6e93f3f44d72a525ae3779e369c5-hochrechnung-fuer-posten-im-be-tasks.md
Merged PR 532; completed status rows 25; pending status rows 0.

## Docs/features/task/issue-541-46e10511d26f483c98ea388f27436ac2-postenart-zinsen-tasks.md
Merged PR 542; completed status rows 14; pending status rows 0.

## Docs/features/task/issue-558-ce44a555bc694e4783611de94b0638b6-installationsdokumentation-pru-tasks.md
Merged PR 566; completed status rows 12; pending status rows 0.

## Docs/features/task/issue-559-621c44d4f058485e9906f3f18e8cfede-mcp-aktuellen-kurs-inkl-datum-tasks.md
Merged PR 580; completed status rows 9; pending status rows 0.

## Docs/features/task/issue-588-92619fa847e2461ab57da4accbd6e357-update-fuer-den-updater-tasks.md
Merged PR 589; completed status rows 20; pending status rows 0.

## Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b-tasks.md
Merged PR 591; completed status rows 10; pending status rows 1.
| 11 | Screenshots | Gezielte Nachweis-Shots vorhanden: `scripts/screenshots/out-review/` (4 PNGs: Sicherungs-Tab Delete-Icon Nicht-Hover/Hover, Favicon SVG/PNG) via `fm-review-shots.js`; **`Docs/screenshots` nicht neu generiert** — `generate-screenshots.js` nicht gelaufen, kein Diff seit `af8c80d0` (plan.md L290–292 verlangt die Aktualisierung; terminlich deckt sich der Schritt mit Lifecycle-Schritt 10) | Offen | — |

## Docs/features/task/issue-616-9ef8b7ae7bb445478d2a3cccee591c51-fix-ux-der-datentabellen-verbe-tasks.md
Merged PR 636; completed status rows 0; pending status rows 20.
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

## Docs/features/task/issue-620-cf29348040334c94a6dc91d09fe5a7a5-ux-der-bankkontodetailansicht-tasks.md
Merged PR 633; completed status rows 35; pending status rows 0.

## Docs/features/task/issue-626-f1b0d7306f804f03ac3507b36d0c09dd-kreditkartenkonto-dokumentiere-tasks.md
Merged PR 630; completed status rows 11; pending status rows 0.

## Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri-tasks.md
Merged PR 673; completed status rows 50; pending status rows 0.

## Docs/features/task/issue-658-ea71307f49c24bef8015ad1da28194ac-security-rate-limiting-auf-den-tasks.md
Merged PR 678; completed status rows 39; pending status rows 0.

## Docs/features/task/issue-660-47cc4a33a5344bd49cef4b4453e6a2ab-security-autorisierung-fuer-hi-tasks.md
Merged PR 695; completed status rows 55; pending status rows 0.

## Docs/features/task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l-tasks.md
Merged PR 674; completed status rows 50; pending status rows 0.

## Docs/features/task/issue-682-b992db9af18a455196da51c3d1443398-feat-kontierung-bei-mehrdeutig-tasks.md
Merged PR 700; completed status rows 98; pending status rows 0.
