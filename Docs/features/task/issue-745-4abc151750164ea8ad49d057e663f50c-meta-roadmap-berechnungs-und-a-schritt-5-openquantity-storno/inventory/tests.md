# Inventardetail: Tests, CI und Baseline

## Bestehende relevante Tests

1. Resolver-Unit-Tests:
   - `FinanceManager.Tests/Application/Securities/ReturnAnalysis/SecurityReversalResolverTests_ConsistentPairs.cs`
   - `..._PreliminaryReplacement.cs`
   - `..._LinkedRemnants.cs`
   - `..._UnlinkedReversals.cs`
   - `..._ControlBalance.cs`
   - `..._GroupCompleteness.cs`
2. Pipeline-/Integrationstests:
   - `FinanceManager.Tests/Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisServiceTests_Reversals.cs`
   - `FinanceManager.Tests/Infrastructure/Portfolio/PortfolioAnalysisReportServiceTests_Reversals.cs`
   - `FinanceManager.Tests/Infrastructure/Portfolio/PortfolioAnalysisReportServiceTests_Reversals.cs` enthält bereits STOXX-/MSCI-artige fraktionierte Korrekturketten mit den Zielmengen `168,12989` und `61,30584` als synthetische Lot-Summen.
3. FIFO/Phantomtests: `FinanceManager.Tests/Application/Securities/ReturnAnalysis/FifoCostBasisCalculatorTests_PhantomLots.cs` und weitere FIFO-Tests.
4. SecurityService-Tests existieren für Region/Sector, Fehler Mapping und Unarchive, aber noch kein direkter Test der kanonischen `OpenQuantity`-Stornosemantik oder der Archivierungsregel mit Resten.
5. MCP-Tests existieren für `fm_securities_analysis` (`FinanceManager.Tests/Mcp/FmSecuritiesAnalysis*`), darunter Statistik- und EUR-Werttests. Da der Handler `ISecurityService` mockt bzw. projiziert, reicht ein reiner Handler-Test nicht als Beweis der end-to-end-SecurityService-Semantik.
6. UI-Diagnose-Tests: `FinanceManager.Tests/Web/Components/Pages/Portfolio/PortfolioDataQualityNoticeTests.cs`.
7. Enum-Guard: `FinanceManager.Tests/Architecture/EnumCoverageTests.cs`. Neue Enum-Mitglieder wären hier Pflicht; das Inventar sieht vorerst keine neuen Mitglieder vor.

## Alte Tests als bewusst obsolete Baseline

Viele Resolver-, Portfolio- und ReturnAnalysis-Reversal-Tests assertieren die #740-Baseline:

- Ausschluss verknüpfter Reste,
- Matching unverknüpfter negativer Buy-Mengen über Menge/Betrag/Datum,
- Kontrollsalden-Trimmen oder vollständiges Entfernen von Käufen,
- Gruppenausschluss auch bei wirksamen Rest-Hauptbuchungen.

Diese Erwartungen widersprechen der kanonischen Referenzdefinition Kapitel 2 bis 7 und dürfen nicht als Zielverhalten konserviert werden. Sie müssen durch Matrix-/Regressionstests der neuen Semantik ersetzt werden, statt sie nur numerisch anzupassen.

## Baseline vor Produktivcodeänderung

- `dotnet build FinanceManager.sln --no-restore`: erfolgreich, 0 Fehler, 158 bereits vorhandene Warnungen. Log: `inventory/test-results/baseline-build.log`.
- Erster nicht-CI-konformer Versuch `dotnet test --logger` scheiterte an Microsoft.Testing.Platform (`--logger` wird nicht akzeptiert). Log: `inventory/test-results/baseline-test.log`.
- CI-konformer regulärer Unit-Testlauf:

  `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory <feature>/inventory/test-results/unit -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename baseline-unit.trx`

  Ergebnis: 4317/4317 bestanden, Exitcode 0. Log/TRX: `inventory/test-results/baseline-unit.log`, `inventory/test-results/unit/baseline-unit.trx`.

- Integrationsbaseline wurde mit dem CI-konformen Kommando gestartet; Ergebnis ist zum Inventarzeitpunkt noch nicht abgeschlossen.
- E2E-Baseline ist wegen der langen Laufzeit separat nachzuholen; E2E ist im CI best-effort (`continue-on-error: true`).

## Verbindliche spätere Gates

1. Exakte CI-Static-Checks aus `.github/workflows/pr-staging-ci.yml`:
   - `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error`
   - Security-Scan gemäß `.github/actions/security-scan`
   - `dotnet build FinanceManager.sln -c Debug --no-restore "-p:TreatWarningsAsErrors=true" "-p:WarningsNotAsErrors=xUnit2000%3BxUnit2009%3BxUnit2012%3BxUnit2013%3BxUnit2029%3BxUnit2031%3BxUnit1031%3BNU1510%3BBL0005%3BBL0012%3BBL0014%3BBL0016"`
2. CI-konforme MTP-Testkommandos ohne klassisches `--logger` (siehe Workflow-Zeilen 175-195).
3. Produktivcodeänderungen nicht während laufender Tests vornehmen; nach jeder Korrektur relevante Tests erneut laufen lassen.
4. XML-Dokumentation muss beim Schreiben vollständig sein (Pre-Commit-Hook). Neue oder geänderte UI-Texte nur über de/en-resx.
