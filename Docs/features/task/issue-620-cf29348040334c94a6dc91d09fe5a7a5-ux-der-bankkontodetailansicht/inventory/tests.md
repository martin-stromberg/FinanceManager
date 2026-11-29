# Tests — Detaildokument

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-11-29, Testläufe zwischen ~21:40 und ~22:45 UTC+01:00 (W. Europe Standard Time)
- Branch und Commit-ID: `task/issue-620-cf29348040334c94a6dc91d09fe5a7a5-ux-der-bankkontodetailansicht`, Commit `acbb1bdff028afe2fd01a0fd24416a12ae74d597` („Backmerge from main to staging (#632)")
- Uncommittete Änderungen im getesteten Stand: nur das neue Verzeichnis `Docs/features/task/issue-620-…/` (Anforderungs-/Inventurdokumentation) — **keine Änderungen an Produktivcode, Tests oder Testkonfiguration**
- Testumgebung und Runtime-/SDK-Versionen: Windows, .NET SDK `11.0.100` (Projekt targetiert `net10.0`), Node `v24.15.0`, Playwright-Browser lokal vorhanden (`ms-playwright`, u. a. chromium-1255); E2E nutzt `Microsoft.Playwright` 1.65.1
- Ermittelte Testsuiten und Quellen der Testbefehle: `.github/workflows/pr-staging-ci.yml` (Job `build-and-test`) — drei Suiten: `FinanceManager.Tests` (xunit.v3 / Microsoft.Testing.Platform, Filter `--filter-not-trait "Category=OsInterface"`), `FinanceManager.Tests.Integration` (ASP.NET Mvc.Testing/SQLite), `FinanceManager.Tests.E2E` (Playwright; in der CI „best-effort"/nicht blockierend). Statische Gates (Format, Build mit `TreatWarningsAsErrors`) wurden nicht ausgeführt — sie sind keine Tests.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Unit | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory <inventory/test-results> -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-unit.trx` | Repo-Root | 0 | 2750 | 0 | 0 | [test-results-unit.trx](test-results/test-results-unit.trx) |
| Integration | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename test-results-integration.trx` | Repo-Root | 0 | 188 | 0 | 0 | [test-results-integration.trx](test-results/test-results-integration.trx) |
| E2E | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e.trx` | Repo-Root | 0 | 238 | 0 | 0 | [test-results-e2e.trx](test-results/test-results-e2e.trx) |

Vor dem Unit-Lauf wurden die Testprojekte mit `dotnet build <csproj> -c Debug` gebaut (0 Fehler; lediglich bekannte `NU1510`-/`xUnit*`-Warnungen). Unit-Lauf Dauer ~1 min, Integration ~12,7 min, E2E ~24,6 min.

### Nachgewiesene bestehende Testfehler

Keine. Alle 3176 ausgeführten Tests (2750 Unit + 188 Integration + 238 E2E) sind im Ausgangslauf bestanden; die trx-Reports enthalten `failed="0"`.

### Testlücken und Ausführungsprobleme

- Der Trait-Filter `Category=OsInterface` schließt Tests aus, die direkt auf OS-Schnittstellen zugreifen; im CI-Kommentar steht, dass aktuell kein Test diesen Trait trägt (Filter aus Kompatibilitätsgründen beibehalten). Getestete Gesamtzahl 2750 deckt sich mit dem ungefilterten Bestand.
- Die CI-Gates `static checks` (Format), `build` (TreatWarningsAsErrors), `lint`-/Security-Jobs wurden nicht ausgeführt — sie zählen nicht als Tests.
- Keine deaktivierten/übersprungenen Tests in den Reports (`skipped="0"`).

## Testklassen (anforderungsrelevant)

### `AccountDetailViewModelTests` — `FinanceManager.Tests/ViewModels/AccountDetailViewModelTests.cs`
Deckt `BankAccountCardViewModel`: Laden/Neuanlage der Karte, Create-/Update-Save (`Save_Update_CallsUpdateAndKeepsId` — ruft `IApiClient.UpdateAccountAsync` mit `AccountUpdateRequest`, das `Type` bereits enthält), `DeleteAsync`, Ribbon-Gruppen/-Reihenfolge (`GetRibbon_ContainsExpectedGroups`, `GetRibbonRegisters_GroupOrder_PlacesLinkedLast`). VM wird mit minimalem DI-Container + `Mock<IApiClient>` + Dummy-Localizer gebaut (`CreateVm`-Helfer) — Muster für künftige Typwechsel-/Kennzahl-Tests.

### `AccountServiceTests` / `AccountServiceTests_CollectionAccount` — `FinanceManager.Tests/Accounts/`
`CreateAsync`-/Update-Pfade, IBAN-/Namens-Validierung, Statistik-Grenzen, Kontierungsregeln; `UpdateAsync_ShouldToggleIsCollectionAccount` ist die Referenz für ein künftiges `UpdateAsync`-Typ-Update. SQLite-/InMemory-DbContext.

### `CardPageTests` / `CardPageBackNavigationTests` — `FinanceManager.Tests/Components/`
bUnit-Tests der generischen Karte: Feld-Rendering + Editieren + Speichern (am Beispiel `ContactCard`), Attachments-Overlay, Back-Navigation je Kind — Muster für bUnit-Tests des neuen Panel-/Infobox-Renderings.

### `AggregateBarChartTests_MobileScroll` / `HomeKpiGridTests` — `FinanceManager.Tests/Components/`
bUnit: scrollbarer Balken-Track bei vielen Punkten; KPI-Favorite-Requests, Cache-Verhalten. Regressionsschutz für die Diagramm-Erweiterung.

### `ConfirmDialogTests` / `ConfirmationDialogHostTests` — `FinanceManager.Tests/Components/`
Bestätigungsdialog-Verhalten — Referenz für die Typwechsel-Sicherheitsabfrage.

### `StatementDraftSplitLinkTests` — `FinanceManager.Tests/Statements/`
CreditCard-Regeln: `SetEntrySplitDraftAsync_ShouldLink_WhenChildHasCreditCardAccount`, `ValidateAsync_ShouldFail_WhenCreditCardDraftHasNoParent`, `BookAsync_ShouldFail_WhenCreditCardDraftBookedStandalone` u. a.

### `McpMasterDataWriteToolsTests` — `FinanceManager.Tests/Mcp/`
Testet `fm_accounts_manage` u. a. mit gemocktem `IAccountService`/Scope-Evaluator/Audit-Writer — hier würde ein Typwechsel-Test angebunden.

### `BackupRestoreCoverageTests`, `BackupServiceTests`, `BackupServiceFullExportTests`, `SchemaPatcherBackupMigrationTests` — `FinanceManager.Tests/Infrastructure/`
Backup-Vollständigkeit/Restore-Kompatibilität (AGENT.md-Pflichtabsicherung; für `Account`-Felder bereits abgedeckt).

### `EnumCoverageTests` — `FinanceManager.Tests/Common/EnumCoverageTests.cs`
Assertiert die vollständige Memberliste vieler Enums (u. a. `CardFieldKind`, `ListCellKind`, `ListColumnAlign`, `AttachmentRole`); `AccountType` ist **nicht** abgedeckt. Neue Enum-Mitglieder (Panel-/Infobox-/Diagrammtypen) müssen ergänzt werden.

### `RazorRootAbsolutePathTests` — `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs`
Statischer Guard gegen root-absolute `href`/`src`-Literale in `*.razor` (PathBase-Regel, AGENT.md) — relevant für neues Markup (Infoboxen, Kontextmenü, Diagramm).

### `ApiClientAccountsStatisticsTests`, `ApiClientAccountPostingRulesTests` — `FinanceManager.Tests.Integration/ApiClient/`
Integrationstests gegen gehostete App; ein `ApiClientAccountsTests` für den Update-Pfad existiert nicht — Lücke für die Type-Durchreichung.

### E2E (`FinanceManager.Tests.E2E`, Playwright)
- `Tests/Accounts/`: `AccountPostingRulesPlaywrightTests`, `AccountsOverviewStatisticsPlaywrightTests`, `CollectionAccountPlaywrightTests`
- `Tests/Cards/`: `CardResetPlaywrightTests`, `SecurityCategoryCardSymbolPlaywrightTests` (Symbol-Upload per UI — Referenz für die Symbol-Infobox)
- `Tests/Confirmation/ConfirmationDialogE2ETests`
- Infrastruktur: `PlaywrightWebAppFixture` (Artifakte nach `<repo>/TestResults/E2E/artifacts`), `AccountsApiSeedHelper`, `HomePageGateway`, `ListPageGateway`.

## Hilfsmethoden

### `TestEntityHelper` — `FinanceManager.Tests/TestHelpers/TestEntityHelper.cs`
Setzt interne/private Member von Entitäten per Reflection (z. B. Ids/Timestamps für Testdaten).

### `StubAccountService` — `FinanceManager.Tests/TestHelpers/StubAccountService.cs`
`IAccountService`-Stub für Tests ohne Datenbank.

### `CultureTestHelper` / `CapturingLogger` / `TestLoggerHelper` / `TestReturnAnalysisLocalizer`
Kultur-Umschaltung, Logger-Capture, Localizer-Stubs.

### E2E-Helfer
`AccountsApiSeedHelper` (API-Seeding), `TestUserSeeder`, `TestAuthCookieHelper`, `AuthGateway`, `ListPageGateway`, `BrowserApiHelper`.
