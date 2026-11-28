# Bestandsaufnahme: Testlandschaft und Ausgangszustand

Dokumentiert die Testinfrastruktur (Einheiten, Helfer, Ausführung) und den Baseline-Stand vor jeder Codeänderung.

## Testprojekte

| Projekt | Framework | Zweck |
|---------|-----------|-------|
| `FinanceManager.Tests` | xUnit + Moq + bUnit | Unit-/Komponententests (ViewModels, Web, Components, Application, Common, Infrastructure) |
| `FinanceManager.Tests.Integration` | xUnit | Integrationstests |
| `FinanceManager.Tests.E2E` | xUnit + Microsoft.Playwright | End-to-End gegen echte `FinanceManager.Web`-Instanz (Throwaway-SQLite, eigener Prozess, Playwright-Browser) |

## Relevante Unit-/E2E-Tests für diese Änderung

### Ribbon/Linked-Action-Assertions

- `FinanceManager.Tests/ViewModels/RibbonConfigTests.cs`
  - `SecurityCard_LinkedWithoutPerformance_AndReportsLarge` (Z. 269–289): assertiert Gruppen `{Navigation, Manage, Linked, Reports}` und Linked-Items **exakt** `{Postings, Attachments, Prices}` — **muss bei Hinzunahme von `Category` aktualisiert werden**.
  - `SecuritiesList_Groups_ManageViewReports_InOrder` (Z. 234), `SetupCard_AdminRibbonGroups_FollowSortConvention` (Z. 300).
- `FinanceManager.Tests/Web/ViewModels/Securities/SecurityCardViewModelTests.cs`
  - `GetRibbonRegisters_ShouldNotExposeImportPricesAction` (Z. 22), `PricesAction_ShouldRaiseOpenPricesNavigation_WhenIdIsValid` (Z. 35). Zieldatei für neue Category-Tests.
  - Helfer: `CreateVm(out Mock<IApiClient>)` (Z. 63) — `ServiceCollection` + `TestCurrentUserService` + `Mock<IApiClient>` + Passthrough-Localizer; `GetActions`/`GetAction` (Z. 74–81); `UiActionRequested`-Capture (Z. 51–52).
- `FinanceManager.Tests/ViewModels/PostingsCardViewModelLinkedTests.cs` (363 Zeilen)
  - Muster für Linked-Action-Tests: `FindLinkedAction(vm, id)` via `GetRibbonRegisters` (Z. 96–104), `CaptureUiActions` (Z. 106–117), `BuildPostingDto` (Z. 52–94), `CreateVm` (Z. 41–50).
  - Tests: `OpenAccount`/`OpenContact`/`OpenSavingsPlan`/`OpenSecurity` — Disabled ohne Link, URL `card/{kind}/{id}?back=…`, Action-Name `"OpenPostings"`.
- `FinanceManager.Tests/ViewModels/SavingsPlanCardLinkTests.cs`
  - `OpenLinkedAccount_RaisesOpenAccountDetails` (Z. 131), `GetRibbonRegisters_GroupOrder_PlacesLinkedLast` (Z. 333), weitere Account-Link-Tests.
- `FinanceManager.Tests/ViewModels/StatementDraftCardViewModelTests.cs` — Ribbon-Assertions für StatementDraft-Karte.
- `FinanceManager.Tests/Components/RibbonTests.cs` — bUnit-Tests der `Ribbon`-Komponente.
- `FinanceManager.Tests/Common/EnumCoverageTests.cs` — assertiert vollständige Enum-Memberlisten; nur betroffen, falls neue Enum-Member entstehen (hier nicht erwartet).

### E2E-Tests (Playwright)

- `FinanceManager.Tests.E2E/Tests/Navigation/PostingsCardLinkedActionsPlaywrightTests.cs` — klickt `#OpenAccount`/`#OpenContact`/`#OpenSavingsPlan`/`#OpenSecurity`/`#OpenAttachments`, prüft `?back=` und Disabled-Zustände.
- `FinanceManager.Tests.E2E/Tests/Navigation/RibbonGroupOrderPlaywrightTests.cs` — `SavingsPlanCard_LinkedGroup_IsLastRibbonGroup` (Z. 32), `BankAccountCard_LinkedGroup_IsLastRibbonGroup` (Z. 54), `PostingsCard_LinkedGroup_IsLastRibbonGroup` (Z. 74) u. a.
- Ribbon-Aktionen haben DOM-Ids = `UiRibbonAction.Id` → neue Action `Category` wird als `#Category` ansprechbar.

### E2E-Infrastruktur

- `PlaywrightWebAppFixture` (`Infrastructure/PlaywrightWebAppFixture.cs`): startet `FinanceManager.Web` als echten Prozess mit Throwaway-SQLite-DB und seeded Update-Source; `CreateSessionAsync` liefert `PlaywrightBrowserSession` (Screenshot/HTML/Console-Artefakte on dispose).
- Weitere Fixtures: `PathBaseWebAppFixture`, `RegistrationGateWebAppFixture`, `SessionExpiryWebAppFixture`, `BudgetDemoDataCollection`.
- Helfer: `AuthGateway` (Login/Test-Cookie), `BrowserApiHelper`, `ListPageGateway`, `SetupUpdateGateway`, `TestUserSeeder`, `AccountsApiSeedHelper`.

## Test-Ausgangszustand (Baseline)

Branch `task/issue-597-50b69a41d13542c5aee31615b1214b21-feat-kategorie-als-verknuepfte`, HEAD `a6f4a93` („fix: PathBase-Betrieb im neuen Design wiederherstellen (Closes #612) (#613)", 2026-11-28 15:00:30 +0100), Arbeitsbaum vor Änderungen.

| Suite | Befehl | Ergebnis | Start (UTC) | Artefakt |
|-------|--------|----------|-------------|----------|
| Unit | `dotnet test FinanceManager.Tests --logger "trx;LogFileName=baseline-unit.trx"` | **2558/2558 bestanden, 0 fehlgeschlagen** | 2026-11-28T18:59:27Z | `test-results/unit/baseline-unit.trx` |
| Integration | `dotnet test FinanceManager.Tests.Integration --logger "trx;LogFileName=baseline-integration.trx"` | **180/180 bestanden, 0 fehlgeschlagen** (~7,5 min) | 2026-11-28T19:00:28Z | `test-results/integration/baseline-integration.trx` |
| E2E | `dotnet test FinanceManager.Tests.E2E --logger "trx;LogFileName=baseline-e2e.trx"` | **190/193 bestanden, 3 fehlgeschlagen, 0 übersprungen** (23m 54s, Exit-Code 2) | 2026-11-28T19:08:10Z | `test-results/e2e/baseline-e2e.trx` |

### Hinweise zur Interpretation

- Die 3 fehlgeschlagenen Tests sind allesamt `UpdateSetupPlaywrightTests` (`Admin_TriggersCheck_ShowsAvailableUpdate`, `Admin_OpensUpdateTab_ShowsStatus`, `Admin_SavesSettings_PersistsAcrossReload`): `TimeoutException` beim Warten auf `.setup-update-tab` (15 s) über `SetupUpdateGateway.OpenAsync()` (Z. 53). Präexistierend auf dem Baseline-Commit ohne jede Codeänderung, umgebungs-/setup-bedingt und fachlich unabhängig von Karten-/Ribbon-Änderungen.
- Die `FinanceManager.Web.csproj`-Warnung `NU1510` (drei überflüssige `PackageReference`) ist ein Build-Hinweis, kein Fehler.
- Für das Implementierungs-Feature relevante E2E-Klassen (`PostingsCardLinkedActionsPlaywrightTests`, `RibbonGroupOrderPlaywrightTests`) bestanden in der Baseline.
