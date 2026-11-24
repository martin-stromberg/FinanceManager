# Tests — Bestandsaufnahme (Issue #563)

## 1. Umgebung / Baseline-Metadaten

| Merkmal | Wert |
|---------|------|
| Zeitpunkt | 2026-11-23, ~21:44 Uhr (UTC+0100) |
| Branch | `task/issue-563-b48994a1984a498cac0092d32f377e59-unterstuetzung-der-exporte-der` |
| `git rev-parse HEAD` | `776ab2dbb53dd3d2cb1bec0bd18b8d87ea2c0017` |
| `git status --short` | nur untracked: `Docs/projects/task/issue-563-…/` (diese Inventur) und `_scraptchpad/` — keine Produktivcode-/Teständerungen |
| `dotnet --version` | `11.0.100` |
| `global.json` | enthält nur `"test": { "runner": "Microsoft.Testing.Platform" }` — keine SDK-Pinning |
| Zielframework der Testprojekte | `net10.0` |

## 2. Testbefehle und Voraussetzungen (aus CI/Doku)

Quellen: `.github/workflows/pr-staging-ci.yml`, `.github/workflows/staging-ci.yml`, `.github/workflows/release.yml`, `CI-CD.md`, `global.json`.

- Alle Suites laufen unter **Microsoft.Testing.Platform** (Runner-Argumente hinter `--`).
- Unit (CI): `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory … -- --filter-not-trait "Category=OsInterface" --report-xunit-trx … --coverage …`
- Integration (CI): `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj -- --report-xunit-trx …`
- E2E (CI): `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -- --report-xunit-trx …` — in `staging-ci.yml`/`pr-staging-ci.yml` als best-effort mit `continue-on-error: true` markiert.
- E2E-Voraussetzungen: `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` startet einen echten `FinanceManager.Web`-Prozess (temporäre SQLite-DB) und benötigt einen Playwright-Browser (Chromium).

## 3. Bestehende Testkonventionen (`FinanceManager.Tests/Statements/`)

- 14 Testklassen, zusammen ~143 `[Fact]`/`[Theory]` im Statements-Ordner; keine separaten Parser-Fixture-Dateien — Inhalte sind **inline** im Testcode (mehrzeilige Strings für ING-CSV/PDF, Backup-JSON).
- Setup-Konvention: In-Memory-SQLite (`new SqliteConnection("DataSource=:memory:")`), `AppDbContext`, `ServiceCollection` mit manuell registrierten `IStatementFile`/`IStatementFileParser`, `NullLogger<T>`, lokale Stubs (z. B. `TestCurrentUserService`, `StubStatementFileFactory`, `StubKnownContactCatalog`).
- `StatementParserAdapterTests.cs` nutzt private Inline-`IStatementFile`-Fakes und prüft u. a.: unbekanntes ING-CSV → `null`; gültiges Backup-JSON → ein Result; Sammel-IBAN-CSV → mehrere `StatementParseResult`; ING-PDF-Layouts → IBAN/Daten/Beträge.
- `StatementDraftServiceTests.cs` / `StatementDraftImportSplitTests.cs` prüfen `CreateDraftAsync`-Verhalten inkl. Draft-Splitting (`ImportSplitMode`-Modi, Schwellwerte).
- `StatementDraftClassificationTests.cs` prüft Duplikaterkennung/Kontozuordnung; `MassImportOrchestratorTests.cs` deckt `ProcessAsync`-Entscheidungen ab.
- Keine Tests für MT940, camt-XML, ZIP oder Sparkasse-CSV vorhanden (konsistent zur fehlenden Produktivfunktion).

## 4. Durchgeführte Läufe (Ergebnisse)

### 4.1 Unit — `FinanceManager.Tests` ✅

- Befehl: `dotnet test FinanceManager.Tests -- --report-trx --report-trx-filename test-results-unit.trx --results-directory <test-results>/unit`
- Exit-Code: `0`
- **Ergebnis: 2511 bestanden / 0 fehlgeschlagen / 0 übersprungen** (Dauer ~50 s)
- Belege: [unit-console.log](test-results/unit-console.log), [test-results-unit.trx](test-results/unit/test-results-unit.trx)

### 4.2 Integration — `FinanceManager.Tests.Integration` ✅

- Befehl: `dotnet test FinanceManager.Tests.Integration -- --report-trx --report-trx-filename test-results-integration.trx --results-directory <test-results>/integration`
- Exit-Code: `0`
- **Ergebnis: 179 bestanden / 0 fehlgeschlagen / 0 übersprungen** (Dauer ~7 m 18 s)
- Belege: [integration-console.log](test-results/integration-console.log), [test-results-integration.trx](test-results/integration/test-results-integration.trx)

### 4.3 E2E — `FinanceManager.Tests.E2E` ⚠️ (9 Fehlschläge)

- Befehl: `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -c Debug --results-directory <test-results>/e2e -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e.trx` (CI-konform; Laufzeit ~23 min, 21:42–22:05 Uhr)
- Exit-Code: nicht separat erfasst (Prozess wurde im vorherigen Arbeitskontext gestartet und lief normal zu Ende; Ergebnis über TRX belegt). Ein paralleler Nachstart schlug am Build fehl, weil der noch laufende Lauf `FinanceManager.Web.dll` sperrte (MSB3027) — kein Testfehler.
- **Ergebnis laut TRX-Counters: 176 ausgeführt / 167 bestanden / 9 fehlgeschlagen / 0 übersprungen**
- Beleg: [test-results-e2e.trx](test-results/e2e/test-results-e2e.trx); der Konsolen-Output des erfolgreich durchlaufenen Testprozesses war nicht mehr abrufbar (Kanal des Vorgängerkontexts); das Log des fehlgeschlagenen Build-Nachstarts liegt unter [e2e-restart-build-attempt.log](test-results/e2e-restart-build-attempt.log) (Exit-Code-Datei: `e2e-restart-build-attempt-exitcode.txt` = 1)
- Hinweis: In den CI-Workflows ist die E2E-Suite als `continue-on-error` (best-effort) konfiguriert.

Fehlgeschlagene Tests (vollständige Namen, Datei:Methode, Fehler):

| Test | Ort | Fehlermeldung (Kern) |
|------|-----|----------------------|
| `FinanceManager.Tests.E2E.LoadingBarPlaywrightTests.InternalLinkClick_ShouldStartLoadingBarAutomatically` | `Tests/Navigation/LoadingBarPlaywrightTests.cs`:156 | `System.TimeoutException` — Locator `nav.sidebar a[href='/list/accounts']` nicht gefunden (10 s) |
| `FinanceManager.Tests.E2E.HomeMassImportPlaywrightTests.UploadIngCsvNewFormat_ViaUi_ShouldImportWithoutReviewDialog` | `Tests/Import/HomeMassImportPlaywrightTests.cs`:153 | Assertion: `href` „card/statement-drafts/{id}" enthält nicht „/card/statement-drafts/" (führender Slash) |
| `FinanceManager.Tests.E2E.SecurityTrendReversalE2ETests.SetupNotificationsTab_TrendReversalCheckbox_PersistsToggle` | `Tests/Securities/SecurityTrendReversalE2ETests.cs`:114 | `PlaywrightAssertionException` — `#notif-trend-reversal` sollte nicht checked sein, war checked |
| `FinanceManager.Tests.E2E.KpiLocalStorageE2ETests.DisableCache_RemovesKpiDataFromLocalStorage` | `Tests/Home/KpiLocalStorageE2ETests.cs`:121 | `System.TimeoutException` — `button#Save:enabled` nicht gefunden (10 s) |
| `FinanceManager.Tests.E2E.SessionExpiryPlaywrightTests.RejectedKeepalive_StaysUntilProtectedAccountsAction` | `Tests/Auth/SessionExpiryPlaywrightTests.cs`:109 | `System.TimeoutException` — `a[href='/list/accounts']` nicht gefunden (10 s) |
| `FinanceManager.Tests.E2E.SessionExpiryPlaywrightTests.UiLogin_FirstHomeApiAndInteractiveNavigationRemainAuthenticated` | `Tests/Auth/SessionExpiryPlaywrightTests.cs`:21 | `System.TimeoutException` — `a[href='/list/accounts']` nicht gefunden (10 s) |
| `FinanceManager.Tests.E2E.SessionExpiryPlaywrightTests.Idle_NoKeepalive_ThenAccountsActionRedirectsWithReturnUrl` | `Tests/Auth/SessionExpiryPlaywrightTests.cs`:86 | `System.TimeoutException` — `a[href='/list/accounts']` nicht gefunden (10 s) |
| `FinanceManager.Tests.E2E.SessionExpiryPlaywrightTests.ActiveNavigation_BeyondOriginalExpiry_UsesRenewedBrowserAndCircuitToken` | `Tests/Auth/SessionExpiryPlaywrightTests.cs`:45 | `System.TimeoutException` — `a[href='/list/accounts']` nicht gefunden (10 s) |
| `FinanceManager.Tests.E2E.BudgetReportDemoDataE2ETests.DemoDataBudgetReport_PreviousMonth_ShouldContainAllExpectedRows` | `Tests/Budget/BudgetReportDemoDataE2ETests.cs`:180 | `System.TimeoutException` — Navigation „Load" 30 s überschritten (Registrierungsformular) |

Einordnung: 8 von 9 Fehlschlägen sind Playwright-Timeouts/Locator-Assertions (Navigation/Session/UI); kein Fehlschlag betrifft die Kontoauszugs-Pipeline direkt. Der Import-bezogene Einzelfehler (`HomeMassImportPlaywrightTests`) scheitert an einer URL-Format-Assertion, nicht am Parser. Da es keinen dokumentierten Baseline-Lauf ohne diese Fehler gibt, können sie nicht eindeutig als „preexisting" oder „flapping" klassifiziert werden — sie sind hier als beobachteter Ist-Stand vermerkt.

## 5. Fehlschläge gesamt

- Unit: keine (2511/2511). Integration: keine (179/179).
- E2E: 9 Fehlschläge bei 176 Tests, siehe Tabelle in §4.3 — überwiegend Playwright-Timeouts; keine Aussage über Persistenz möglich, da kein Vergleichslauf existiert.
