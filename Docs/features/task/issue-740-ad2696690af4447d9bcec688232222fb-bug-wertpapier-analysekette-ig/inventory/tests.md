# Tests – Ausgangszustand und Bestand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): Ausgangslauf am 2026-12-22 (+01:00): Unit ca. 09:55–09:56, Integration ca. 09:56–10:05, E2E ca. 10:05–10:31.
- Branch und Commit-ID: `task/issue-740-ad2696690af4447d9bcec688232222fb-bug-wertpapier-analysekette-ig`, Commit `007cad7b33207cf18bd8bbc705eb885dcaaf378e`.
- Uncommittete Änderungen im getesteten Stand: `git status --short` zeigte `?? .claude/` und `?? Docs/features/task/` (Lifecycle-Artefakte, keine Quelltext-Änderungen). Der Produktivcode und die Tests sind unverändert gegenüber dem Commit.
- Testumgebung und Runtime-/SDK-Versionen: .NET SDK `11.0.101` (`C:\Program Files\dotnet\sdk`), `global.json` fordert `11.0.100` mit `rollForward: latestFeature`; Test-Runner Microsoft.Testing.Platform (xUnit v3). Betriebssystem Windows 11 Pro (10.0.26300). Build-Konfiguration `Debug`.
- Ermittelte Testsuiten und Quellen der Testbefehle: `.github/workflows/staging-ci.yml` L153/157/167 (und identisch `pr-staging-ci.yml` L175/179/195):
  - `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj … -- --filter-not-trait "Category=OsInterface"`
  - `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj …`
  - `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj …`
  - Der CI-Lauf nutzt zusätzlich `--coverage`; dieser Nachweis lief **ohne** Coverage-Option (Ergebnis identisch im Testumfang, Coverage nicht erfasst).

Das Arbeitsverzeichnis aller Läufe war das Repository-Root. Ausgaben und TRX-Reports liegen unter [test-results/](test-results/).

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| U1 Unit | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -c Debug --results-directory <inventory/test-results> -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename unit-run1.trx` | Repo-Root | 0 | 3600 | 0 | 0 (ausgefiltert: Trait `Category=OsInterface`, Anzahl nicht ermittelt) | [unit-run1.log](test-results/unit-run1.log), [unit-run1.trx](test-results/unit-run1.trx) |
| I1 Integration | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj -c Debug --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename integration-run1.trx` | Repo-Root | 0 | 250 | 0 | 0 | [integration-run1.log](test-results/integration-run1.log), [integration-run1.trx](test-results/integration-run1.trx) (Dauer 8 min 37 s) |
| E1 E2E | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -c Debug --results-directory <inventory/test-results> -- --report-xunit-trx --report-xunit-trx-filename e2e-run1.trx` | Repo-Root | 124 (**vom Harness-Timeout von 1500 s beendet**, Testlauf unvollständig) | 309 (von 314 gemeldeten) | 5 | 0 | 7 nicht gemeldet (Suite hat laut AGENTS.md 321 Fälle) | [e2e-run1.log](test-results/e2e-run1.log) (kein TRX, da Lauf abgebrochen) |

Die Angaben „Erfolgreich/Fehlgeschlagen/Übersprungen" stammen aus der Zusammenfassung des jeweiligen Logs (`Testlaufzusammenfassung`).

### Nachgewiesene bestehende Testfehler

Aus Lauf E1 (E2E), Log [e2e-run1.log](test-results/e2e-run1.log), Zeilen 49–154. Alle fünf Fehler sind Playwright-Browserfehler („Process exited"), keine Assertion-Fehler der Fachlogik. Keine davon liegt im Storno-/Analysepfad.

| Test-ID inkl. Testfall | Suite / Dateipfad | Fehlerbild / Fehlermeldung | Lauf und Nachweis |
|-----------------------|------------------|---------------------------|-------------------|
| `FinanceManager.Tests.E2E.SessionExpiryPlaywrightTests.ActiveNavigation_BeyondOriginalExpiry_UsesRenewedBrowserAndCircuitToken` (2m 48s) | `FinanceManager.Tests.E2E` – `SessionExpiryPlaywrightTests` (Pfad nicht im Detail ermittelt; Klasse laut Log) | `TargetClosedException: BrowserContext.DisposeAsync: Process exited` | E1, [e2e-run1.log](test-results/e2e-run1.log) L49–73 |
| `FinanceManager.Tests.E2E.QuickEditSessionExpiryPlaywrightTests.QuickEdit_ExistingRow_InputWithoutBlurSurvivesExpiry` | `FinanceManager.Tests.E2E` – `QuickEditSessionExpiryPlaywrightTests` | `TargetClosedException: Browser.NewContextAsync: Process exited` | E1, L74–99 |
| `FinanceManager.Tests.E2E.QuickEditSessionExpiryPlaywrightTests.QuickEdit_NewPlaceholderRow_InputWithoutBlurSurvivesExpiry` | wie oben | `TargetClosedException: Browser.NewContextAsync: Process exited` | E1, L100–125 |
| `FinanceManager.Tests.E2E.QuickEditSessionExpiryPlaywrightTests.QuickEdit_SaveAndReopen_PreservesLiveInputValues(newRow: True)` | wie oben | `TargetClosedException: Browser.NewContextAsync: Process exited` | E1, L126–151 |
| `FinanceManager.Tests.E2E.QuickEditSessionExpiryPlaywrightTests.QuickEdit_SaveAndReopen_PreservesLiveInputValues(newRow: False)` | wie oben | `TargetClosedException: Browser.NewContextAsync: Process exited` | E1, L152–… |

Einordnung: Die Fehlerbilder sind Browserprozess-Abbrüche (Playwright-Browser beendete sich). Ob sie umgebungsbedingt sind, ist nicht geklärt; dafür fehlt ein zweiter Lauf. Nach der Vorgabe der Bestandsaufnahme gelten sie als im Ausgangslauf nachgewiesen fehlgeschlagen (nur für diesen Lauf, nicht als generell „vorhanden" bewiesen).

Keine fehlgeschlagenen Tests in U1 und I1. Die Warnungen im Build (z. B. `BL0012`/`BL0014` in `FinanceManager.Web`, `NU1510`) sind Analyzer-/Paket-Warnungen und keine Testfehler.

### Testlücken und Ausführungsprobleme

- **E1 unvollständig:** Der Lauf wurde nach 25 min 06 s durch den Timeout des Ausführungswerkzeugs (1500 s, vom Ausführenden gesetzt) beendet. Gemeldet wurden 314 Fälle, die Suite umfasst laut AGENTS.md 321 Fälle. Die übrigen 7 Fälle sind **nicht ausgeführt** bzw. nicht gemeldet; über sie wird keine Aussage getroffen. Ein vollständiger Nachlauf ist nicht erfolgt.
- Keine Build-, Setup- oder Infrastrukturfehler in U1 und I1 beobachtet.
- Die Kategorie-Ausnahme `OsInterface` wurde im Unit-Lauf bewusst ausgefiltert (CI-Vorgabe). Diese Tests sind weder ausgeführt noch als Erfolg gezählt.
- Storno-spezifische Testabdeckung in den Analysepfaden (siehe Abschnitt unten): In `FifoCostBasisCalculatorTests`, `PortfolioAnalysisReportServiceTests` und `PortfolioAnalysisReportServiceTests_DepotDevelopment` gibt es **keinen** Test mit `ReversedByPostingId`/`ReversalForPostingId`, Storno-Buchung oder Storno-Betrag. Einzige Abdeckung: `ReturnAnalysisServiceTests.GetReturnSummaryAsync_WithReversedPostings_UsesOnlyActiveTransactions` (Einzelwertpapier, Filter in `LoadPostingsAsync`).
- Kein Test für `SecurityValuationHelper` als eigenständige Einheit gefunden; die Nutzung wird indirekt über Analyse-Tests geprüft.

---

## Testklassen (Bestand, relevant für Storno/FIFO/Cashflow/Dividende/Portfolio/Cache)

Pfade relativ zum Repo-Root. Anzahl = `[Fact]`/`[Theory]`-Attribute laut Grep (Stand Ausgangszustand).

### `FinanceManager.Tests/Securities/FifoCostBasisCalculatorTests.cs` (20)
- `Calculate_Should_ReturnEmpty_For_NoTransactions` – leere Eingabe
- `Calculate_Should_SetTotalCostBasis_For_SingleBuy`
- `Calculate_Should_ApplyFifoCostBasis_After_PartialSell`
- `Calculate_Should_CalculateRealizedGain_On_Sell`
- `Calculate_Should_AddFeeToLotCostBasis_When_SameGroupId` – Gebühr über GroupId an Lot
- `Calculate_Should_HandleOversell_WithWarning`
- `Calculate_Should_IgnoreDividendsAndTax_InCostBasis`
- `Calculate_Should_SortByDate_ThenById`
- `Calculate_Should_Handle_MultipleFullSells`
- `Calculate_Should_ReturnZeroSharesHeld_After_FullSell`
- `Calculate_Should_NotCreateLot_When_BuyQuantityIsNull` / `…IsZero` – `quantity <= 0` Buy ohne Lot
- `Calculate_Should_SkipSell_When_SellQuantityIsNull`
- `Calculate_Should_NotCrash_When_FeeHasNoMatchingBuyLot`
- `Calculate_Should_NotCrash_When_FeeLinkedToFullySoldLot`
- `Calculate_Should_AccumulateFees_When_MultipleFeesShareSameGroupId`
- `Calculate_Should_IncludeStandaloneFeesInTotalCostBasis`
- `Calculate_Should_SetOversellWarning_When_SellExceedsAllLots`
- `Calculate_Should_CreateNewLot_When_BuyAfterFullSell`
- `Calculate_Should_ProcessBuyBeforeSell_When_SameDateAndBuyIdIsSmaller`

Kein Storno-Fall. Relevant für Lücke „Verkauf nach stornierten Kauf" und „Lotabbau bei Storno".

### `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs` (56 Attribute)
- `GetReturnSummaryAsync_WithReversedPostings_UsesOnlyActiveTransactions` (L168–…) – einziger Storno-Test der Einzelwertpapier-Analyse; Original (`ReversedByPostingId` über `SetReversedBy`) und Storno (`ReversalForPostingId` über `SetReversalFor`) werden erzeugt; Erwartung: Storno-Paare werden ausgeschlossen.
- Weitere Tests decken KPI, CAGR, IRR, Cashflow-Timeline, Benchmark, Sparkline, Dividenden u. a. ab (vollständige Liste nicht ausgelesen; über `Grep` mit `public async Task` auffindbar).
- Test-Helper in derselben Datei: Posting-Erzeuger `CreateBuyPosting(...)` (vom Storno-Test verwendet).

### `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs` (53)
- Reine Formeltests von `IReturnCalculationService` (TWR, IRR, CAGR, Volatilität, Drawdown, Sharpe, Dividendenrendite, Steuerquote). Keine Storno-Bezüge.

### `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs` (15)
- `GetPortfolioReport_SingleSecurity_ReturnsCorrectStructure`
- `GetPortfolioReport_MultipleCategoriesRegionsSectors_GroupsCorrectly`
- `GetPortfolioReport_WithDividends_CashflowCalculatedCorrectly` (L157) – Dividenden-Kachel (brutto, ohne Steuer-Storno)
- `GetPortfolioReport_WithDepotCashPostingGroup_CalculatesLiquidityRatio`
- `GetPortfolioReport_MultipleSecurityGroupsForSameAccount_DeduplicatesCashBalance`
- `GetPortfolioReport_ForeignAccountsAndGroups_DoNotAffectLiquidityRatio`
- `GetPortfolioReport_NoCashAccount_ReturnsZeroLiquidityRatio`
- `GetPortfolioReport_NegativeDepotCash_ReturnsUnavailableLiquidityRatio`
- `GetPortfolioReport_ClosedPositionWithPositiveDepotCash_ReturnsUnavailableLiquidityRatio`
- `GetPortfolioReport_NoPostings_ReturnsEmptyStructure`
- `GetPortfolioReport_MultipleUsers_OnlyReturnsOwnData`
- `GetPortfolioReport_AllPositions_ContainsAllNonZeroPositionsSortedByMarketValueDescending`
- `GetPortfolioReport_TopPositions_EqualsAllPositionsTakeTen`
- `GetPortfolioReport_InvestedCapitalBreakdown_LotsSumMatchesInvestedCapitalAndSortedByPurchaseDateDescending`
- `GetPortfolioReport_InvestedCapitalBreakdown_FullySoldSecurity_IsExcluded`

Kein Storno-Fall.

### `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests_DepotDevelopment.cs` (10)
- `GetPortfolioReport_DepotDevelopment_MultipleYears_ReturnsYearRows`
- `…_YearStartValue_EqualsPreviousYearEnd`
- `…_FirstYear_UsesInvestedCapitalAsStart`
- `…_NetDividends_SubtractsTax` (L146) – Netto-Dividende in Depotentwicklung (Tax per `Math.Abs`), ohne Storno-Fall
- `…_CumulativeCapital_FollowsFifoCostBasis`
- `…_NetFlow_BuysMinusSells`
- `…_CurrentYear_MarkedIsYtd`
- `…_StaleOrMissingPrice_FallsBackToLatestKnownOrZero`
- `…_AllPositionsSold_SeriesEndsAtLastTransactionYear`
- `…_NoPostings_ReturnsEmptyYears`

Kein Storno-Fall.

### `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportCacheServiceTests.cs` (4)
- `CacheHit_WithinMonth_ReturnsCachedData`
- `CacheMiss_EndOfMonth_RecalculatesReport`
- `CacheHit_EntryFromOlderDtoSchema_TreatedAsMissAndRecalculated` – Versions-Mechanismus (`CacheSchemaVersion`) ist getestet
- `InvalidateCache_AfterPostingUpdate_DeletesCacheEntry`

### `FinanceManager.Tests/Controllers/PortfolioAnalysisReportControllerTests.cs`
- Controller-Tests des Portfolioberichts (Klasse `PortfolioAnalysisReportControllerTests`, Methoden nicht ausgelesen).

### Storno-Erzeugung (Schreibseite, Tests vorhanden)
- `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs`
- `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_Concurrency.cs`
- `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_ErrorClassification.cs`
- `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_OwnerConsistency.cs`
- `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_OwnerlessPostings.cs`
- `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests_RollbackReset.cs`
- `FinanceManager.Tests/Domain/PostingReversalDomainTests.cs`, `FinanceManager.Tests/Domain/PostingBackupDtoReversalTests.cs`
- `FinanceManager.Tests/Mcp/FmPostingReverseExecutionTests_RollbackConsistency.cs`, `FinanceManager.Tests/Mcp/FmPostingReverseHandlerTests.cs`
- `FinanceManager.Tests/Infrastructure/PostingReferenceBackupRestoreTests.cs`
- ViewModel-Tests: `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs`, `PostingsListReversalColumnTests.cs`

Diese Tests sichern die Erzeugung der Storno-Buchungen (Vorzeichen, Gruppe, Konkurrenz). Sie prüfen die Analysepfade nicht.

Ersetzen vorläufiger Buchungen: `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs`, u. a. `BookAsync_RealDraft_ShouldReversePreliminaryPostings` und `BookAsync_FinalBookingReplacingPreliminarySecurity_InvalidatesReplacedSecurityReturnCache` (Hilfsmethode `AddPreliminarySecurityGroupAsync`, L1947). Auch sie prüfen die Analysepfade nicht.

Lesehinweis: Die Einzelprüfung, ob die Storno-Erzeugung Quantity/Amount exakt negiert, wurde nicht ausgelesen; nur die Testdateinamen sind erfasst.

---

## Integrationstests (Bestand, Wertpapier/Portfolio/Storno)

- `FinanceManager.Tests.Integration/McpPostingReverseEndToEndTests.cs` – MCP-Storno Ende-zu-Ende.
- `FinanceManager.Tests.Integration/McpSecuritiesAnalysisTests.cs` – MCP-Wertpapieranalyse (Root-Ablage laut E3-Ausnahme).
- `FinanceManager.Tests.Integration/ApiClient/ApiClientPostingsReversalTests.cs` – API-Client Storno.
- Integrationsbestand gesamt: 250 Tests, alle bestanden (I1).

## E2E-Tests (Bestand, Storno/Wertpapier)

- `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs` – Browser-Storno.
  - Private Hilfsmethode `SeedSecurityReversalGroupAsync` (L49): Bank-, Kauf-, Gebühren- und Steuerbuchung in einer Gruppe, ohne Kurs. Eine gleichnamige private Methode existiert in `FinanceManager.Tests.Integration/McpPostingReverseEndToEndTests.cs` (L45).
- `FinanceManager.Tests.E2E/Tests/Portfolio/PortfolioAnalysisReportE2ETests.cs` – Portfoliobericht. Private Hilfsmethode `SeedDepotHistoryAsync` (L417): Käufe, Dividenden und Kurse, **ohne** Bankbuchung und `GroupId`; solche Buchungen sind nicht stornierbar (`NoBankDraftSource`).
- `FinanceManager.Tests.E2E/Tests/StatementDrafts/PreliminaryStatementDraftE2ETests.cs` – vorläufige Buchungen und ihr Ersetzen, ohne Wertpapierbezug.
- Weitere E2E-Fälle für Portfolio-/Wertpapier-Seiten nicht gezielt gesucht.

## Hilfsmethoden

### `FinanceManager.Tests/TestHelpers/TestReturnAnalysisLocalizer.cs`
- Stellt Lokalisierungs-Stub für `IReturnAnalysisLocalizer` bereit (genutzt u. a. in Einzelwertpapier-Tests).

### `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs` – Helfer
- `CreateBuyPosting(securityId, date, amount, quantity)` – erzeugt Kauf-Posting für Testdaten (Storno-Test nutzt es).
- Storno-Paar im Test wird manuell über `SetReversedBy`/`SetReversalFor` gebildet (keine Verwendung von `PostingReversalService`).

---

## E2E-Lauf

Ergebnis: unvollständig (Exit 124, Timeout durch Ausführenden), 309 erfolgreich, 5 fehlgeschlagen (Browser-Prozessabbrüche), 7 nicht gemeldet. Details siehe Abschnitt „Testläufe" und „Nachgewiesene bestehende Testfehler" oben.
