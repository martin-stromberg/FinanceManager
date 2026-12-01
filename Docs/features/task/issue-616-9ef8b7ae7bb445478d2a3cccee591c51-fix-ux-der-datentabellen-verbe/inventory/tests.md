# Tests — Bestand und Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-01, W. Europe Standard Time (UTC+01:00)
- Branch und Commit-ID: `task/issue-616-9ef8b7ae7bb445478d2a3cccee591c51-fix-ux-der-datentabellen-verbe` @ `403c462fd83e1fbb04d7646a4c4bfb312e2c03d9`
- Uncommittete Änderungen im getesteten Stand: nur untracked `Docs/features/task/issue-616-…/` (Feature-Dokumente/Testnachweise dieser Bestandsaufnahme); kein Produktivcode geändert
- Testumgebung und Runtime-/SDK-Versionen: Windows, .NET SDK 11.0.100, TargetFramework `net10.0`, xunit.v3 4.0.3 + Microsoft.Testing.Platform (`global.json` `test.runner = Microsoft.Testing.Platform`), bUnit 2.15.2, Microsoft.Playwright 1.65.1
- Ermittelte Testsuiten und Quellen der Testbefehle: `.github/workflows/staging-ci.yml`/`pr-staging-ci.yml` — `FinanceManager.Tests` (mit `--filter-not-trait "Category=OsInterface"`), `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`. Der OsInterface-Filter ist gegenwärtig ein No-Op (kein `[Trait("Category","OsInterface")]` im Code gefunden). `FinanceManager.Tests.Integration.ApiClient` enthält eine einzelne Testdatei, ist aber **nicht** Teil von `FinanceManager.sln` (kein `.csproj`) — keine eigenständige Suite.
- Hinweis: `test_results.txt`/`build_output.txt` im Repo-Root sind Altartefakte eines anderen Klon-Verzeichnisses und gehören nicht zu diesem Lauf.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Unit + bUnit (FinanceManager.Tests) | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -c Debug --filter-not-trait "Category=OsInterface"` | Repo-Root | 0 | 2809 | 0 | 0 | [unit-tests.log](test-results/unit-tests.log) |
| Integration (FinanceManager.Tests.Integration), 1. Versuch | `dotnet test … -c Debug --no-build` | Repo-Root | 1 | — | — | — | [integration-tests.log](test-results/integration-tests.log) („Es wurden keine Testprojekte gefunden" — Projekt war noch nicht gebaut) |
| Integration (FinanceManager.Tests.Integration), 2. Versuch | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj -c Debug` | Repo-Root | 0 | 203 | 0 | 0 | [integration-tests.log](test-results/integration-tests.log) |
| E2E (FinanceManager.Tests.E2E) | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -c Debug` | Repo-Root | 0 | 247 | 0 | 0 | [e2e-tests.log](test-results/e2e-tests.log) |

### Nachgewiesene bestehende Testfehler

Keine — alle drei Suiten sind im Ausgangslauf vollständig grün (Unit 2809, Integration 203, E2E 247; je 0 fehlgeschlagen/übersprungen).

### Testlücken und Ausführungsprobleme

- Der erste Integrationslauf mit `--no-build` fand kein gebautes Testprojekt (Infrastruktur-/Aufruffehler, kein Testfehler); Wiederholung ohne `--no-build` erfolgreich.
- E2E-Suite (233 `[Fact]`/`[Theory]`-Fälle): `PlaywrightWebAppFixture` baut gegen `FinanceManager.Web/bin/Debug/net10.0/FinanceManager.Web.dll` (vorhanden nach Build), startet Kestrel auf freiem Port mit SQLite-Temp-DB und nutzt Browser-Channel `msedge` mit Fallback auf gebündeltes Chromium (Playwright-Browser unter `%LOCALAPPDATA%\ms-playwright` installiert).
- Testabdeckung für das konkrete Anforderungsthema: **keine** Tests, die `fixed-layout`, Spaltenbreiten-Rendering, `title`-Attribute oder horizontale Tabellen-Überbreite assertieren (siehe Testklassen unten).

## Testklassen

### `GenericListPageTests_MobileFilters` — `FinanceManager.Tests/Components/GenericListPageTests_MobileFilters.cs`
bUnit-Tests (`BunitContext`) des Renderers; Test-Doubles `TestListProvider`/`MobileRowsProvider` implementieren `IListProvider` direkt.

- `Filters_RenderResponsiveSearchAndRangeClasses` — assertiert `.list-filters`, `input.list-filter-search`, `.list-filter-range` mit genau 2 `input[type='date']` und 2 `.list-filter-range-label` bei `ShowSearch`/`ShowRange=true`.
- `MobileCards_RenderSpecializedRows_WhenProvided` — assertiert `.generic-list-mobile-card` mit `muted-row` sowie `.generic-list-mobile-row.two-column.statement-draft-entry-date-amount` (spezialisierte `MobileRows`).

### `ListPageTests` — `FinanceManager.Tests/Components/ListPageTests.cs`
bUnit-Tests der Route-Seite mit gemocktem `IApiClient` + `PassthroughLocalizer`.

- `ListPage_Accounts_RendersStatisticsAndGenericListOnlyForAccounts` — assertiert `.generic-list-table-wrap` genau einmal pro Liste und die Reihenfolge (Tabelle vor `.accounts-statistics`-Panel).

### `RazorRootAbsolutePathTests` — `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs`
Statischer Scan-Guard (3 Scan-Tests + Selbsttest der Regexes):

- `RazorFiles_ShouldNotContainRootAbsoluteReferences` — `*.razor`/`*.razor.js`/`*.razor.css`: verbietet `href|src|srcset|action|formaction|poster="/…"`, `NavigateTo("/…")`, `fetch("/…")`, `sendBeacon`/`EventSource`/`open("/…")`, `location`-Zuweisungen, `url(/…)`.
- `CodeFiles_ShouldNotContainRootAbsoluteReferences` — `*.cs` im Web-Projekt: dieselbe Prüfung in Tag-Kontexten (`MarkupString`, `AddMarkupContent`) und `NavigateTo`.
- `WwwrootAssets_ShouldNotContainRootAbsoluteReferences` — `*.js`/`*.css` unter `wwwroot`.
- `GuardPatterns_ShouldMatchKnownViolationVectors` — Selbsttest (19 Violation-Vektoren müssen matchen, erlaubte Konstrukte nicht).

### `EnumCoverageTests` — `FinanceManager.Tests/Common/EnumCoverageTests.cs`
Assertiert vollständige Enum-Memberlisten; relevante Methoden: `ListCellKind_Values`, `ListColumnAlign_Values`, `CardFieldKind_Values`. Neue Enum-Mitglieder müssten hier ergänzt werden (AGENT.md-Regel). `ListMobileRowKind` ist nicht abgedeckt.

### E2E: `ListFilterPlaywrightTests` — `FinanceManager.Tests.E2E/Tests/Lists/ListFilterPlaywrightTests.cs`
Playwright-Tests gegen real gehostete App (`[Collection("Playwright")]` → `PlaywrightWebAppFixture`):

- `SavingsPlansList_Search_FiltersVisiblePlans`, `SavingsPlansList_DateRange_FiltersVisiblePlans`, `SecuritiesList_Search_FiltersAndRangeHidden`, `UsersList_Search_FiltersAndRangeHidden` — Filterverhalten + Vollbild-Screenshots via `CaptureAsync` → `acceptance-shots/{name}.png` im Testausgabeverzeichnis.
- Zeilen-Lokatoren matchen bewusst beide Markup-Formen: `.generic-list-mobile-card:visible, tbody tr:visible`.

### E2E: `ListViewRibbonPlaywrightTests` — `FinanceManager.Tests.E2E/Tests/Lists/ListViewRibbonPlaywrightTests.cs`
Ribbon-Aktionen auf Listenansichten (ClearSearch-Enablement u. a.) mit Screenshot-Beleg.

### E2E: `AccountsOverviewStatisticsPlaywrightTests` — `FinanceManager.Tests.E2E/Tests/Accounts/AccountsOverviewStatisticsPlaywrightTests.cs`
Enthält die einzigen Overflow-Assertions: `list.AssertNoHorizontalOverflowAsync()` (Zeilen 257, 489) — prüft jedoch **Dokument**-Überbreite (`document.documentElement.scrollWidth > clientWidth`), nicht die `.table-responsive`-Tabelle selbst; eine intern scrollende Tabelle schlägt diesen Test nicht fehl.

### Weitere E2E-Tests mit Listen-Bezug
`CollectionAccountImportPlaywrightTests` (draftRows `tbody tr`), `LinkedActionsEffectiveValuePlaywrightTests`, `SecurityCardLinkedActionsPlaywrightTests`, `PostingsCardLinkedActionsPlaywrightTests`, `BudgetPurposeCardLinkedActionsPlaywrightTests`, `CardBackNavigationPlaywrightTests`, `ListNavigationPlaywrightTests`, `ListPageContentPanelPlaywrightTests` — nutzen `tbody tr:visible`/`.generic-list-mobile-card`-Lokatoren bzw. Screenshots; keine CSS-Klassen-/Breiten-Assertions zur Tabelle.

## Hilfsmethoden / Infrastruktur

### `PlaywrightWebAppFixture` — `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs`
- Baut/startet `FinanceManager.Web.dll` auf freiem Port (HTTPS+HTTP) gegen Temp-SQLite-DB; seeded Update-Quelle; `Auth__AllowSelfRegistration=true`.
- `CreateSessionAsync(PlaywrightSessionOptions?)` — eigener `BrowserContext`/Page pro Test; `ViewportSize`, `IsMobile`, `HasTouch`, `Locale`, `ColorScheme` optional.
- `CreateMobileSessionAsync()` — 390×844, Mobile+Touch.
- `PLAYWRIGHT_*`-Umgebungsvariablen (`PlaywrightTestOptions`): `PLAYWRIGHT_BROWSER_CHANNEL` (Default `msedge`), `PLAYWRIGHT_HEADED`, `PLAYWRIGHT_TRACE`, `PLAYWRIGHT_ARTIFACTS` (Screenshot/HTML/Console-Log beim Dispose, `TestResults/E2E/artifacts`).
- Fehlende Beobachtung: Viewport-Default ist Playwright-Standard (1280×720) — kein konfigurierbarer Desktop-Viewport-Bereich für Breiten-Szenarien außer über `PlaywrightSessionOptions.ViewportSize` pro Test.

### `PlaywrightBrowserSession` — `FinanceManager.Tests.E2E/Infrastructure/PlaywrightBrowserSession.cs`
Session-Wrapper; schreibt bei `ArtifactCaptureEnabled` Screenshot + Page-HTML + Browser-Log beim Dispose.

### `ListPageGateway` — `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs`
Page-Object für `/list/accounts`: `OpenAccountsAsync`, `SearchAccountsAsync`, `ClearSearchAsync`, `LoadMoreUntilAccountVisibleAsync`, `WaitForAccountVisibleAsync`, `CountVisibleRowsAsync`, `OpenRowAsync`, `StatisticsTile`, `AssertNoHorizontalOverflowAsync` (Dokument-Ebene mit Offender-Diagnoseausgabe).

### `AuthGateway`, `TestUserSeeder`, `BrowserApiHelper`, `HomePageGateway`, `AccountsApiSeedHelper`, `SetupUpdateGateway`, `ReportDashboardGateway`, `SessionExpiryProbe`, `InitializationVisibilityProbe`
- `AuthGateway.LoginAsync` — UI-Login; `TestUserSeeder` — direktes DB-Seeding (SQLite) inkl. `isAdmin`; `BrowserApiHelper.PostJsonAsync` — API-Seeding über die Browser-Session.

### Test-Doubles in `GenericListPageTests_MobileFilters.cs`
- `TestListProvider` — minimaler `IListProvider` (1 Spalte, 1 Record, beide Filter erlaubt).
- `MobileRowsProvider` — `IListProvider` mit `MobileRows` (`TwoColumn`, CssClass `statement-draft-entry-date-amount`, `Muted`-Zellen).
