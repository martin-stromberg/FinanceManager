# Tests: Bestandsaufnahme und Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- **Zeitpunkt (mit Zeitzone):** 26.12.2026, ca. 08:50–09:40 Uhr MEZ (UTC+1; UTC 07:50–08:40)
- **Branch und Commit-ID:** `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a` @ `e1dc59c596a4419472272feb6abf91e4a270330e` (24.12.2026, „fix: durchgängige Storno-Semantik in der Wertpapier-Analysekette (#740) (#744)")
- **Uncommittete Änderungen im getesteten Stand:** Keine — zum Zeitpunkt aller Testläufe war der Arbeitsbaum bis auf die parallel entstehenden, nicht versionierten Bestandsaufnahme-Dateien unter `Docs/projects/task/…` unverändert (`git status --short` zeigte ausschließlich `?? Docs/projects/task/`). `npm ci` wurde erst nach den beiden .NET-Läufen ausgeführt und verändert nur das nicht versionierte `node_modules/`; der E2E-Lauf startete vor `npm ci`, nutzt aber den NuGet-Playwright-Pfad und war davon unabhängig.
- **Testumgebung und Runtime-/SDK-Versionen:**
  - .NET SDK 11.0.101 (`global.json`: 11.0.100, rollForward latestFeature), Runtime `Microsoft.NETCore.App 11.0.1` / `Microsoft.AspNetCore.App 11.0.1`
  - Testplattform: Microsoft.Testing.Platform (xunit.v3, `global.json` `test.runner`)
  - Node.js v24.15.0 (Abweichung: Root-`package.json` fordert `engines.node >= 26.13`; die Node-Skripttests liefen trotzdem vollständig grün)
  - Playwright: Microsoft.Playwright 1.66.1 (NuGet); Browser unter `%LOCALAPPDATA%\ms-playwright` vorinstalliert (chromium-1200…1260, firefox, webkit)
  - Windows, Shell: Git Bash
- **Ermittelte Testsuiten und Quellen der Testbefehle:** `.github/workflows/staging-ci.yml` (Jobs „Test regular tests", „Test regular integration", „Test E2E tests", Node-Tests über `npm run test:release-version`), `CI-CD.md` (Abschnitte zu Unit-/Integrations-/E2E-Tests und Coverage). Die CI filtert bei den regulären Tests `--filter-not-trait "Category=OsInterface"`; kein Test im Repository trägt aktuell dieses Trait, die Filterangabe wurde dennoch wie in der CI übernommen. Coverage-Schalter wurden weggelassen, da sie das Ergebnis nicht verändern.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Reguläre .NET-Tests | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -c Debug --results-directory Docs\projects\task\…\inventory\test-results\regular -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename test-results-regular-tests.trx` | Repository-Root | 0 | 3754 | 0 | 0 | [Log](test-results/regular-tests-console.log), [TRX](test-results/regular/test-results-regular-tests.trx) |
| Integrationstests | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj -c Debug --results-directory Docs\projects\task\…\inventory\test-results\integration -- --report-xunit-trx --report-xunit-trx-filename test-results-regular-integration.trx` | Repository-Root | 0 | 264 | 0 | 0 | [Log](test-results/integration-tests-console.log), [TRX](test-results/integration/test-results-regular-integration.trx) |
| E2E-Tests (Playwright) | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -c Debug --results-directory Docs\projects\task\…\inventory\test-results\e2e -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e-tests.trx` | Repository-Root | 0 | 340 | 0 | 0 | [Log](test-results/e2e-tests-console.log), [TRX](test-results/e2e/test-results-e2e-tests.trx) |
| Node-Skripttests, Lauf 1 (vor `npm ci`) | `node --test scripts/resolve-release-version.test.mjs scripts/generate-update-manifest.test.mjs scripts/audit-npm-security.test.mjs scripts/workflow-security.test.mjs scripts/screenshots/lib/browser-launch.test.mjs` | Repository-Root | 1 | 50 | 4 | 0 | [Log](test-results/node-tests-console.log) |
| Node-Skripttests, Lauf 2 (nach `npm ci`) | derselbe Befehl wie Lauf 1 | Repository-Root | 0 | 54 | 0 | 0 | [Log](test-results/node-tests-console-run2.log), [npm-ci-Protokoll](test-results/npm-ci.log) |

Dauern: reguläre Tests ca. 50 s, Integrationstests ca. 6 min 24 s, E2E-Tests ca. 34 min 40 s, Node-Tests ca. 2,3 s.

### Nachgewiesene bestehende Testfehler

In den drei .NET-Suiten und im wiederholten Node-Lauf wurden **keine** Testfehler nachgewiesen (jeweils 0 fehlgeschlagene Tests).

Der erste Node-Lauf wies vier Fehlschläge auf, die ausnahmslos Infrastrukturfehler sind (fehlendes `node_modules`, siehe nächster Abschnitt) und nach `npm ci` nicht wieder auftraten:

| Test-ID inkl. Testfall | Suite / Dateipfad | Fehlerbild / Fehlermeldung | Lauf und Nachweis |
|-----------------------|-------------------|----------------------------|-------------------|
| 4 Testfälle in `browser-launch.test.mjs` (u. a. über `withMockedPlaywright`, Zeilen 115/264) | `scripts/screenshots/lib/browser-launch.test.mjs` | `MODULE_NOT_FOUND` — `require.resolve('playwright')` scheitert, weil `node_modules` nicht installiert war | Node-Lauf 1, [Log](test-results/node-tests-console.log) |

### Testlücken und Ausführungsprobleme

- **Node-Lauf 1 — Infrastrukturfehler (kein fachlicher Testfehler):** Vier Tests der `browser-launch.test.mjs` schlugen mit `MODULE_NOT_FOUND` fehl, weil `npm ci` auf diesem Arbeitsstand nie ausgeführt worden war (`node_modules` fehlte vollständig). Die CI führt `npm ci` vor den Node-Tests aus. Nach einmaligem `npm ci` (Exit 0, 318 Pakete, [Protokoll](test-results/npm-ci.log)) liefen alle 54 Tests grün. Der Ausgangslauf bleibt als Nachweis erhalten; die Abweichung der Testumgebung ist damit offengelegt.
- **Node-Versionsabweichung:** Lokal Node v24.15.0 statt der per `engines` geforderten `>= 26.13` — ohne beobachtete Auswirkung auf die Testergebnisse.
- **Coverage:** Die in CI zusätzlich erzeugten Coverage-Berichte (`--coverage`, Cobertura) wurden nicht erzeugt; für die Bestandsaufnahme sind sie nicht erforderlich.
- **`Category=OsInterface`:** Der CI-Filter schließt diese Kategorie aus; im aktuellen Testbestand trägt kein Test dieses Trait — es wurden faktisch alle regulären Tests ausgeführt (Filter ohne Wirkung).
- Keine übersprungenen, deaktivierten oder abgebrochenen Tests in den .NET-Suiten (Übersprungen-Zähler jeweils 0).

## Testklassen (fachlich relevant für das Meta-Projekt)

### Buchungs-/Aggregationskern (#735)

### `PostingReversalServiceTests` (+ Teilklassen `_Concurrency`, `_ErrorClassification`, `_OwnerConsistency`, `_OwnerlessPostings`, `_RollbackReset`)
- `FinanceManager.Tests/Infrastructure/Postings/` — 36 Fakten/Theorien in der Hauptdatei: Storno-Validierung, Gruppen-All-or-nothing, Concurrency-Claim, Rollback-/Reset-Verhalten, Besitzer-Auflösung, Fehlerklassifizierung. Salden-Auswirkungen des Stornos werden nicht getestet (es existiert kein Test, der `Account.CurrentBalance` nach einem Storno prüft).

### `PostingAggregatesTests`, `PostingAggregateServiceSecuritySubTypeTests`, `PostingAggregateServiceSubtypeSplitTests`, `PostingAggregateService_SubtypeAggregationTests`
- `FinanceManager.Tests/Aggregates/` — Upsert-/Perioden-/Subtyp-Verhalten des Aggregatservice inkl. Rebuild.

### `StatementDraftBookingTests` (+ weitere `StatementDraft*Tests`-Klassen)
- `FinanceManager.Tests/Statements/` — Buchungsprozess, Duplikatshandling, vorläufige Entwürfe/Ersetzung, Klassifikation, Split, Importformate; enthält Salden-Assertions über `CurrentBalance` im Buchungspfad.

### `PostingBackupDtoReversalTests`, `PostingReversalDomainTests`, `PostingReferenceBackupRestoreTests`
- Domänen- und Backup-Regeln der Stornofelder.

### `McpPostingReverseEndToEndTests` (Integration), `ApiClientPostingsReversalTests` (Integration), `PostingsControllerReversalTests`, `FmPostingReversalCheckHandlerTests_*`
- Ende-zu-Ende-Storno über MCP bzw. REST und Prüfwerkzeug.

## Wertpapierberechnung (#734/#740)

### `SecurityReversalResolverTests_*` (`_ConsistentPairs`, `_LinkedRemnants`, `_UnlinkedReversals`, `_ControlBalance`, `_GroupCompleteness`, `_PreliminaryReplacement`)
- `FinanceManager.Tests/Application/Securities/ReturnAnalysis/` — sechs Testdateien je Resolver-Pipelineschritt; Hilfsbau über `SecurityReversalResolverTestHelpers` und `TestHelpers/SecurityReversalTestData`.

### `EffectiveSecurityTransactionServiceTests`
- Owner-Filterung und Ladesemantik des gemeinsamen Transaktionsladers.

### `FifoCostBasisCalculatorTests` + `FifoCostBasisCalculatorTests_PhantomLots`
- FIFO-Kostenbasis, Oversell, Phantompositionen (#740).

### `ReturnAnalysisServiceTests_Reversals`, `PortfolioAnalysisReportServiceTests_Reversals`
- Storno-Durchgriff auf Rendite- bzw. Depotberichtsebene (#740-Regressionsschutz).

### `PortfolioAnalysisReportServiceTests` (+ `_DepotDevelopment`), `PortfolioAnalysisReportCacheServiceTests`, `PortfolioAnalysisReportControllerTests`, `PortfolioDataQualityNoticeTests` (Komponente), `PortfolioAnalysisReportPageViewModelTests`
- Berichtsberechnung, Cache-Verhalten/Schemaversion, Controller, UI-Hinweis der Datenqualitätsdiagnose.

## FX (#741)

### `FxRateServiceTests` (6 Fakten) und `FrankfurterFxRateProviderTests`
- `FinanceManager.Tests/Infrastructure/FxRateServiceTests.cs` — Cache-/Fallback-/EUR-Verhalten; `FinanceManager.Tests/Web/FrankfurterFxRateProviderTests.cs` — Provider-Parsing/Retry.
### `CurrencyExchangeRateBackupRestoreTests`
- Backup/Restore des FX-Pools.

## MCP (#737/#739/#742)

### `McpEndpointTests`, `McpSecuritiesAnalysisTests` (Integration), `McpAccountsManageTypeChangeTests`, `McpStatementDraftContactAmbiguityTests` (Integration)
- Protokoll-, Berechtigungs- und Tool-Vertragsverhalten.
### `StatementDraftEdit`-nahe Tests
- Editierpfade werden indirekt über `StatementDraftServiceTests`, Integrations-`ApiClientStatementDraftsTests` und MCP-Endpoint-Tests abgedeckt; eine dedizierte `FmStatementDraftEdit*Tests`-Datei existiert nicht im Unit-Projekt (die Edit-Operationen sind Bestandteil der MCP-Integrationstests).

## Querschnitt/Guards

### `EnumCoverageTests` (`FinanceManager.Tests/Architecture/`)
- Assertiert die vollständige Memberliste aller Enums; neue Enum-Mitglieder müssen hier ergänzt werden (Projektregel).
### `RazorRootAbsolutePathTests`, `ChromiumLaunchGuardTests` (`FinanceManager.Tests/Architecture/`)
- Architektur-Guards.
### `BackupRestoreCoverageTests`, `BackupServiceFullExportTests`, `BackupServiceTests` (`FinanceManager.Tests/Infrastructure/`)
- Backup-Vollständigkeit inkl. FX-Raten.

## Hilfsmethoden

### `SecurityReversalTestData` / `SecurityReversalResolverTestHelpers`
- `FinanceManager.Tests/TestHelpers/` bzw. `Application/Securities/ReturnAnalysis/` — Builder für Storno-Szenarien (verlinkte Paare, unvollständige Reste, vorläufige Ersetzungen).
### `TestEntityHelper`, `TestLoggerHelper`, `CapturingLogger`, `CultureTestHelper`, `StubAccountService`, `TestReturnAnalysisLocalizer`
- Allgemeine Testinfrastruktur (Entity-Erzeugung mit Owner, Logging-Capture, Kultursteuerung, Stubs).
