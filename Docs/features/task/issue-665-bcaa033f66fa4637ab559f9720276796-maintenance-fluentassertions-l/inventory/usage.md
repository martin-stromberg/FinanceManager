# FluentAssertions-Nutzung: Mengen und Verteilung

Die Zählung erfasst C#-Dateien unterhalb der drei Testprojekte ohne `bin/`, `obj/` und `TestResults/`. Ein `.Should()`-Vorkommen wird als syntaktischer Aufruf gezählt; mehrzeilige Fortsetzungen werden nicht zusätzlich gezählt.

## Projektübersicht

| Projekt | C#-Dateien gesamt | Dateien mit `.Should()` | Dateien mit FluentAssertions-Using | `.Should()`-Aufrufe |
|---|---:|---:|---:|---:|
| `FinanceManager.Tests` | 362 | 91 | 91 | 1883 |
| `FinanceManager.Tests.Integration` | 49 | 38 | 38 | 1103 |
| `FinanceManager.Tests.E2E` | 80 | 57 | 1 | 668 |
| **Summe** | **491** | **186** | **130** | **3654** |

Hinweis: In `FinanceManager.Tests.E2E` steht das Using global in `GlobalUsings.cs`; die übrigen 57 nutzenden Dateien enthalten deshalb keine eigene FluentAssertions-Using-Zeile.

## Verteilung in `FinanceManager.Tests`

| Bereich | betroffene Dateien | `.Should()`-Aufrufe |
|---|---:|---:|
| `Securities` | 14 | 607 |
| `Infrastructure` | 14 | 371 |
| `ViewModels` | 8 | 200 |
| `Budget` | 11 | 152 |
| `Updates` | 7 | 122 |
| `Controllers` | 6 | 85 |
| `Web` | 6 | 82 |
| `Portfolio` | 4 | 80 |
| `Domain` | 7 | 61 |
| `Shared` | 4 | 42 |
| `Components` | 5 | 39 |
| `Reports` | 2 | 26 |
| `Savings` | 2 | 8 |
| `Statements` | 1 | 8 |

## Dateien in `FinanceManager.Tests`

| Datei | `.Should()` | Zeile des FluentAssertions-Usings | häufigste erste Assertionen |
|---|---:|---|---|
| `FinanceManager.Tests/Budget/BudgetPurposeServiceCacheInvalidationTests.cs` | 6 | 6 `using FluentAssertions;` | `NotBeNull` 3×, `Be` 1×, `BeTrue` 1×, `BeFalse` 1× |
| `FinanceManager.Tests/Budget/BudgetPurposeServiceSavingsPlanActualsTests.cs` | 4 | 9 `using FluentAssertions;` | `ContainSingle` 4× |
| `FinanceManager.Tests/Budget/BudgetRulePurposePatternClearingTests.cs` | 18 | 7 `using FluentAssertions;` | `BeFalse` 5×, `Be` 4×, `NotBeNull` 4×, `BeNull` 4×, `BeTrue` 1× |
| `FinanceManager.Tests/Budget/BudgetRuleServiceCacheInvalidationTests.cs` | 5 | 7 `using FluentAssertions;` | `NotBeNull` 2×, `Be` 1×, `BeTrue` 1×, `BeFalse` 1× |
| `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_CumulativeResult.cs` | 12 | 3 `using FluentAssertions;` | `Be` 5×, `HaveCount` 3×, `Equal` 2×, `OnlyContain` 2× |
| `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Finish.cs` | 16 | 3 `using FluentAssertions;` | `Be` 8×, `BeEmpty` 6×, `ContainSingle` 1×, `Throw` 1× |
| `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Initialization.cs` | 9 | 3 `using FluentAssertions;` | `BeEmpty` 3×, `Throw` 2×, `HaveCount` 1×, `Equal` 1×, `Be` 1× |
| `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Output.cs` | 12 | 3 `using FluentAssertions;` | `Be` 6×, `Contain` 2×, `ContainSingle` 2×, `ContainInOrder` 1×, `NotContain` 1× |
| `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Planning.cs` | 16 | 3 `using FluentAssertions;` | `Be` 7×, `Throw` 3×, `Equal` 2×, `HaveCount` 2×, `Contain` 2× |
| `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_PostingAssignment.cs` | 27 | 3 `using FluentAssertions;` | `Be` 10×, `BeEmpty` 8×, `ContainSingle` 7×, `Throw` 2× |
| `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Scenarios.cs` | 27 | 3 `using FluentAssertions;` | `Be` 24×, `ContainSingle` 3× |
| `FinanceManager.Tests/Components/BackgroundTaskStatusPanelTests.cs` | 3 | 4 `using FluentAssertions;` | `Contain` 3× |
| `FinanceManager.Tests/Components/SetupSectionsDirtyDetectionTests.cs` | 4 | 4 `using FluentAssertions;` | `BeEmpty` 2×, `Contain` 1×, `NotBeEmpty` 1× |
| `FinanceManager.Tests/Components/SetupSectionsTests.cs` | 1 | 2 `using FluentAssertions;` | `BeOfType` 1× |
| `FinanceManager.Tests/Components/SetupUpdateTabTests.cs` | 30 | 10 `using FluentAssertions;` | `NotContain` 12×, `Contain` 6×, `BeTrue` 4×, `BeFalse` 3×, `Be` 3× |
| `FinanceManager.Tests/Components/Shared/SavingsPlanLinkedAccountsPanelTests.cs` | 1 | 8 `using FluentAssertions;` | `BeEmpty` 1× |
| `FinanceManager.Tests/Controllers/BudgetRulesControllerTests.cs` | 7 | 5 `using FluentAssertions;` | `BeOfType` 5×, `ContainKey` 2× |
| `FinanceManager.Tests/Controllers/PortfolioAnalysisReportControllerTests.cs` | 22 | 6 `using FluentAssertions;` | `BeOfType` 11×, `Contain` 7×, `NotContain` 3×, `Be` 1× |
| `FinanceManager.Tests/Controllers/SecuritiesControllerTests.cs` | 13 | 12 `using FluentAssertions;` | `BeOfType` 9×, `Be` 4× |
| `FinanceManager.Tests/Controllers/SecurityTxtControllerTests.cs` | 14 | 11 `using FluentAssertions;` | `BeOfType` 4×, `BeAssignableTo` 3×, `Be` 2×, `NotBeNull` 2×, `BeNull` 1× |
| `FinanceManager.Tests/Controllers/UserSettingsControllerTests.cs` | 14 | 12 `using FluentAssertions;` | `BeOfType` 6×, `Be` 3×, `NotBeNull` 3×, `BeAssignableTo` 1×, `Contain` 1× |
| `FinanceManager.Tests/Controllers/WellKnownControllerTests.cs` | 15 | 12 `using FluentAssertions;` | `BeOfType` 4×, `NotBeNull` 4×, `Be` 3×, `BeFalse` 1×, `BeEquivalentTo` 1× |
| `FinanceManager.Tests/Domain/PostingBackupDtoReversalTests.cs` | 6 | 2 `using FluentAssertions;` | `Be` 4×, `BeTrue` 2× |
| `FinanceManager.Tests/Domain/PostingReferenceInvariantTests.cs` | 17 | 2 `using FluentAssertions;` | `Be` 10×, `Throw` 5×, `BeNull` 2× |
| `FinanceManager.Tests/Domain/PostingReversalDomainTests.cs` | 14 | 3 `using FluentAssertions;` | `BeNull` 4×, `Be` 3×, `BeTrue` 2×, `BeFalse` 2×, `Throw` 2× |
| `FinanceManager.Tests/Domain/SecurityRegionSectorTests.cs` | 6 | 2 `using FluentAssertions;` | `Be` 2×, `Throw` 2×, `BeNull` 2× |
| `FinanceManager.Tests/Domain/SecurityTxtSettingsTests_Initialization.cs` | 1 | 2 `using FluentAssertions;` | `Throw` 1× |
| `FinanceManager.Tests/Domain/SecurityUnarchiveTests.cs` | 10 | 2 `using FluentAssertions;` | `BeNull` 4×, `BeTrue` 3×, `NotBeNull` 2×, `BeFalse` 1× |
| `FinanceManager.Tests/Domain/WellKnownSettingsTests_Initialization.cs` | 7 | 2 `using FluentAssertions;` | `Be` 5×, `NotBeNull` 1×, `Throw` 1× |
| `FinanceManager.Tests/Infrastructure/BackupRestoreCoverageTests.cs` | 129 | 23 `using FluentAssertions;` | `Be` 111×, `NotBe` 4×, `BeTrue` 4×, `BeEquivalentTo` 4×, `BeNull` 4× |
| `FinanceManager.Tests/Infrastructure/Budget/BudgetReportServiceAdapterTests.cs` | 9 | 12 `using FluentAssertions;` | `Be` 5×, `ContainSingle` 3×, `BeSameAs` 1× |
| `FinanceManager.Tests/Infrastructure/Budget/Mapping/BudgetberichtMapperTests_MonthlyKpi.cs` | 23 | 4 `using FluentAssertions;` | `Be` 22×, `Throw` 1× |
| `FinanceManager.Tests/Infrastructure/Budget/Mapping/BudgetberichtMapperTests_RawData.cs` | 35 | 4 `using FluentAssertions;` | `Be` 15×, `ContainSingle` 13×, `BeEmpty` 3×, `HaveCount` 2×, `OnlyContain` 2× |
| `FinanceManager.Tests/Infrastructure/Budget/ReportCacheServiceTests.cs` | 8 | 9 `using FluentAssertions;` | `BeTrue` 3×, `BeFalse` 2×, `BeEquivalentTo` 1×, `OnlyHaveUniqueItems` 1×, `AllSatisfy` 1× |
| `FinanceManager.Tests/Infrastructure/PostingCheckConstraintTests.cs` | 2 | 3 `using FluentAssertions;` | `ThrowAsync` 1×, `Be` 1× |
| `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs` | 67 | 9 `using FluentAssertions;` | `Be` 20×, `NotBeNull` 7×, `ThrowAsync` 6×, `HaveCount` 5×, `BeTrue` 5× |
| `FinanceManager.Tests/Infrastructure/Securities/SecurityServicePriceErrorMappingTests.cs` | 8 | 5 `using FluentAssertions;` | `NotBeNull` 2×, `Be` 2×, `BeNull` 2×, `BeTrue` 1×, `BeFalse` 1× |
| `FinanceManager.Tests/Infrastructure/Securities/SecurityServiceRegionSectorTests.cs` | 14 | 5 `using FluentAssertions;` | `Be` 8×, `BeNull` 4×, `NotBeNull` 2× |
| `FinanceManager.Tests/Infrastructure/Securities/SecurityServiceUnarchiveTests.cs` | 9 | 4 `using FluentAssertions;` | `BeTrue` 4×, `BeFalse` 3×, `BeNull` 1×, `NotBeNull` 1× |
| `FinanceManager.Tests/Infrastructure/SecurityTxtSettingsServiceTests.cs` | 37 | 8 `using FluentAssertions;` | `Contain` 10×, `Be` 10×, `NotContain` 8×, `NotBeNull` 5×, `ThrowAsync` 2× |
| `FinanceManager.Tests/Infrastructure/SetupImportServiceTests.cs` | 8 | 11 `using FluentAssertions;` | `ContainSingle` 2×, `HaveCount` 1×, `Be` 1×, `BeTrue` 1×, `BeEmpty` 1× |
| `FinanceManager.Tests/Infrastructure/UserPreferenceRequestCultureProviderTests.cs` | 14 | 1 `using FluentAssertions;` | `HaveCount` 4×, `Be` 4×, `BeNull` 4×, `NotBeNull` 2× |
| `FinanceManager.Tests/Infrastructure/WellKnownSettingsServiceTests.cs` | 8 | 9 `using FluentAssertions;` | `Be` 7×, `ContainSingle` 1× |
| `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportCacheServiceTests.cs` | 5 | 5 `using FluentAssertions;` | `Be` 5× |
| `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs` | 51 | 9 `using FluentAssertions;` | `Be` 29×, `ContainSingle` 4×, `Contain` 4×, `HaveCount` 3×, `BeNull` 2× |
| `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests_DepotDevelopment.cs` | 18 | 7 `using FluentAssertions;` | `Be` 12×, `Equal` 2×, `OnlyContain` 2×, `BeTrue` 1×, `BeEmpty` 1× |
| `FinanceManager.Tests/Portfolio/PortfolioKpiConfigurationRepositoryTests.cs` | 6 | 3 `using FluentAssertions;` | `Be` 4×, `NotBeNull` 1×, `BeNull` 1× |
| `FinanceManager.Tests/Reports/ReportAggregationServiceSavingsPlanSourceTests.cs` | 6 | 8 `using FluentAssertions;` | `Contain` 4×, `NotContain` 2× |
| `FinanceManager.Tests/Reports/ReportAggregationServiceTextFilterTests.cs` | 20 | 8 `using FluentAssertions;` | `Contain` 9×, `Be` 8×, `NotContain` 3× |
| `FinanceManager.Tests/Savings/SavingsPlanAccountLinkServiceTests_SavingsOnly.cs` | 4 | 5 `using FluentAssertions;` | `ThrowAsync` 2×, `ContainSingle` 1×, `Be` 1× |
| `FinanceManager.Tests/Savings/SavingsPlanServiceOwnAmountTests.cs` | 4 | 6 `using FluentAssertions;` | `Be` 3×, `BeNull` 1× |
| `FinanceManager.Tests/Securities/FifoCostBasisCalculatorTests.cs` | 73 | 2 `using FluentAssertions;` | `Be` 43×, `BeEmpty` 9×, `BeFalse` 7×, `HaveCount` 7×, `BeApproximately` 3× |
| `FinanceManager.Tests/Securities/GoldenCrossAnalyzerTests.cs` | 67 | 3 `using FluentAssertions;` | `Be` 40×, `BeNull` 10×, `BeGreaterThan` 3×, `BeTrue` 3×, `BeFalse` 2× |
| `FinanceManager.Tests/Securities/GoldenCrossDtoEnumMappingTests.cs` | 12 | 4 `using FluentAssertions;` | `Be` 6×, `HaveCount` 6× |
| `FinanceManager.Tests/Securities/GoldenCrossServiceTests.cs` | 27 | 10 `using FluentAssertions;` | `Be` 12×, `BeFalse` 8×, `BeTrue` 4×, `BeNull` 2×, `NotBeNull` 1× |
| `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs` | 14 | 2 `using FluentAssertions;` | `Be` 11×, `NotThrowAsync` 2×, `BeGreaterThanOrEqualTo` 1× |
| `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs` | 241 | 9 `using FluentAssertions;` | `Be` 85×, `NotBeNull` 56×, `HaveCount` 18×, `Contain` 17×, `BeNull` 12× |
| `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs` | 65 | 2 `using FluentAssertions;` | `BeNull` 22×, `Be` 16×, `NotBeNull` 12×, `BeApproximately` 10×, `BeGreaterThan` 2× |
| `FinanceManager.Tests/Securities/TrendReversalAnalyzerTests_DeathCross.cs` | 18 | 3 `using FluentAssertions;` | `Be` 5×, `BeNull` 4×, `Throw` 3×, `NotBeNull` 1×, `BeTrue` 1× |
| `FinanceManager.Tests/Securities/TrendReversalAnalyzerTests_LineBreak.cs` | 13 | 2 `using FluentAssertions;` | `Be` 8×, `Contain` 2×, `BeLessThan` 1×, `BeNull` 1×, `NotContain` 1× |
| `FinanceManager.Tests/Securities/TrendReversalAnalyzerTests_MarketStructure.cs` | 13 | 2 `using FluentAssertions;` | `Be` 4×, `BeGreaterThanOrEqualTo` 4×, `Contain` 3×, `BeLessThan` 1×, `NotContain` 1× |
| `FinanceManager.Tests/Securities/TrendReversalAnalyzerTests_Momentum.cs` | 13 | 2 `using FluentAssertions;` | `NotBeNull` 3×, `BeTrue` 2×, `Contain` 2×, `BeFalse` 2×, `NotContain` 2× |
| `FinanceManager.Tests/Securities/TrendReversalAnalyzerTests_Scoring.cs` | 13 | 3 `using FluentAssertions;` | `Be` 7×, `Contain` 3×, `BeEmpty` 1×, `ContainSingle` 1×, `BeGreaterThanOrEqualTo` 1× |
| `FinanceManager.Tests/Securities/TrendReversalDtoEnumMappingTests.cs` | 10 | 4 `using FluentAssertions;` | `Be` 5×, `HaveCount` 5× |
| `FinanceManager.Tests/Securities/TrendReversalServiceTests.cs` | 28 | 10 `using FluentAssertions;` | `Be` 11×, `BeFalse` 8×, `BeTrue` 4×, `BeNull` 2×, `NotBeNull` 1× |
| `FinanceManager.Tests/Shared/ApiClientSecurityTxtTests.cs` | 8 | 5 `using FluentAssertions;` | `Be` 4×, `NotBeNull` 2×, `BeEquivalentTo` 1×, `ThrowAsync` 1× |
| `FinanceManager.Tests/Shared/ApiClientUpdateTests.cs` | 19 | 6 `using FluentAssertions;` | `Be` 7×, `Contain` 7×, `ThrowAsync` 2×, `ContainSingle` 1×, `BeFalse` 1× |
| `FinanceManager.Tests/Shared/ApiClientUserSettingsTests.cs` | 7 | 3 `using FluentAssertions;` | `Be` 4×, `BeTrue` 1×, `NotBeNull` 1×, `BeFalse` 1× |
| `FinanceManager.Tests/Shared/ApiClientWellKnownTests.cs` | 8 | 4 `using FluentAssertions;` | `Be` 4×, `NotBeNull` 2×, `BeEquivalentTo` 1×, `ThrowAsync` 1× |
| `FinanceManager.Tests/Statements/BudgetImpactEvaluationServiceTests.cs` | 8 | 13 `using FluentAssertions;` | `NotBeNull` 3×, `BeEmpty` 2×, `ContainSingle` 1×, `Be` 1×, `NotThrowAsync` 1× |
| `FinanceManager.Tests/Updates/AutoUpdateOptionsMapperTests.cs` | 34 | 3 `using FluentAssertions;` | `Be` 17×, `BeTrue` 10×, `HaveCount` 2×, `BeFalse` 2×, `NotBeSameAs` 1× |
| `FinanceManager.Tests/Updates/InstalledReleaseMetadataProviderTests.cs` | 4 | 2 `using FluentAssertions;` | `Be` 4× |
| `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterLockAndScheduleTests.cs` | 22 | 3 `using FluentAssertions;` | `Be` 12×, `ThrowAsync` 5×, `BeSameAs` 2×, `BeFalse` 1×, `BeNull` 1× |
| `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterTests.cs` | 28 | 4 `using FluentAssertions;` | `Be` 13×, `BeFalse` 4×, `NotBeNull` 3×, `ContainSingle` 3×, `BeTrue` 3× |
| `FinanceManager.Tests/Updates/UpdateServiceCatalogTests.cs` | 4 | 2 `using FluentAssertions;` | `Equal` 2×, `BeEmpty` 2× |
| `FinanceManager.Tests/Updates/UpdateSettingsStoreTests.cs` | 23 | 3 `using FluentAssertions;` | `Be` 14×, `BeTrue` 4×, `BeFalse` 4×, `HaveCount` 1× |
| `FinanceManager.Tests/Updates/UpdateStatusMapperTests.cs` | 7 | 3 `using FluentAssertions;` | `Be` 4×, `BeNull` 2×, `NotBeNull` 1× |
| `FinanceManager.Tests/ViewModels/PostingsCardViewModelLinkedTests.cs` | 39 | 7 `using FluentAssertions;` | `Be` 8×, `BeTrue` 8×, `NotBeNull` 7×, `ContainSingle` 5×, `BeFalse` 5× |
| `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs` | 15 | 5 `using FluentAssertions;` | `NotBeNull` 6×, `Be` 4×, `BeFalse` 2×, `BeTrue` 2×, `Equal` 1× |
| `FinanceManager.Tests/ViewModels/PostingsListMarksColumnTests.cs` | 6 | 6 `using FluentAssertions;` | `HaveCount` 3×, `Contain` 2×, `BeNullOrEmpty` 1× |
| `FinanceManager.Tests/ViewModels/PostingsListReversalColumnTests.cs` | 6 | 5 `using FluentAssertions;` | `HaveCount` 3×, `Be` 2×, `BeNullOrEmpty` 1× |
| `FinanceManager.Tests/ViewModels/SavingsPlanCardLinkTests.cs` | 54 | 7 `using FluentAssertions;` | `Be` 17×, `BeFalse` 12×, `BeTrue` 9×, `ContainSingle` 4×, `NotBeNull` 3× |
| `FinanceManager.Tests/ViewModels/SetupCardViewModelTests.cs` | 59 | 5 `using FluentAssertions;` | `Be` 15×, `Contain` 15×, `NotContain` 6×, `NotBeNull` 5×, `BeTrue` 4× |
| `FinanceManager.Tests/ViewModels/SetupSecurityTxtViewModelTests_ErrorHandling.cs` | 8 | 3 `using FluentAssertions;` | `BeFalse` 3×, `Be` 2×, `ThrowAsync` 2×, `NotBeNullOrWhiteSpace` 1× |
| `FinanceManager.Tests/ViewModels/SetupWellKnownViewModelTests.cs` | 13 | 3 `using FluentAssertions;` | `BeFalse` 6×, `Be` 3×, `BeTrue` 2×, `BeNull` 1×, `NotBeNull` 1× |
| `FinanceManager.Tests/Web/AlphaVantageKeyResolverTests.cs` | 8 | 4 `using FluentAssertions;` | `Be` 4×, `NotBe` 2×, `StartWith` 1×, `ThrowAsync` 1× |
| `FinanceManager.Tests/Web/AlphaVantageSecretProtectorTests.cs` | 11 | 2 `using FluentAssertions;` | `Be` 2×, `BeNull` 2×, `NotBeNull` 1×, `StartWith` 1×, `NotBe` 1× |
| `FinanceManager.Tests/Web/AuthReturnUrlTests.cs` | 7 | 2 `using FluentAssertions;` | `Be` 5×, `BeNull` 2× |
| `FinanceManager.Tests/Web/NavigationManagerExtensionsTests.cs` | 4 | 2 `using FluentAssertions;` | `BeTrue` 2×, `BeFalse` 2× |
| `FinanceManager.Tests/Web/SetupUpdateViewModelTests.cs` | 41 | 6 `using FluentAssertions;` | `Be` 17×, `BeFalse` 11×, `BeTrue` 9×, `BeEquivalentTo` 2×, `Equal` 1× |
| `FinanceManager.Tests/Web/ViewModels/Portfolio/PortfolioAnalysisReportPageViewModelTests.cs` | 11 | 5 `using FluentAssertions;` | `NotBeNull` 2×, `Be` 2×, `BeFalse` 2×, `BeEmpty` 2×, `BeTrue` 1× |

## Verteilung in `FinanceManager.Tests.Integration`

| Bereich | betroffene Dateien | `.Should()`-Aufrufe |
|---|---:|---:|
| `ApiClient` | 31 | 912 |
| `(Projektstamm)` | 6 | 96 |
| `ViewModels` | 1 | 95 |

## Dateien in `FinanceManager.Tests.Integration`

| Datei | `.Should()` | Zeile des FluentAssertions-Usings | häufigste erste Assertionen |
|---|---:|---|---|
| `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountAggregateSplitTests.cs` | 21 | 7 `using FluentAssertions;` | `Be` 14×, `NotBeNull` 2×, `BeNull` 2×, `NotBeEmpty` 1×, `BeInAscendingOrder` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountPostingRulesTests.cs` | 32 | 1 `using FluentAssertions;` | `Be` 13×, `ThrowAsync` 5×, `NotBeNullOrEmpty` 5×, `ContainSingle` 3×, `NotBeNull` 2× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountsStatisticsTests.cs` | 16 | 4 `using FluentAssertions;` | `Be` 10×, `ContainSingle` 4×, `HaveCount` 1×, `BeEmpty` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountsTypeChangeTests.cs` | 15 | 5 `using FluentAssertions;` | `Be` 15× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientAttachmentsStandardSymbolTests.cs` | 4 | 2 `using FluentAssertions;` | `Be` 3×, `Contain` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs` | 59 | 4 `using FluentAssertions;` | `Be` 20×, `BeTrue` 13×, `NotBeNull` 9×, `BeFalse` 9×, `ThrowAsync` 5× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientBackgroundTasksTests.cs` | 12 | 1 `using FluentAssertions;` | `NotBeNull` 5×, `Be` 2×, `BeTrue` 2×, `BeOneOf` 1×, `Contain` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientBackupsTests.cs` | 22 | 1 `using FluentAssertions;` | `NotBeNull` 6×, `BeTrue` 4×, `ThrowAsync` 3×, `Be` 3×, `BeEmpty` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientBackupsWithDemoDataTests.cs` | 6 | 15 `using FluentAssertions;` | `NotBeNull` 2×, `ContainSingle` 1×, `BeGreaterThan` 1×, `BeTrue` 1×, `BeEquivalentTo` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientBudgetKpiContactsSetupTests.cs` | 67 | 16 `using FluentAssertions;` | `NotBeNull` 29×, `Be` 29×, `BeGreaterThan` 2×, `BeTrue` 2×, `HaveCountGreaterThanOrEqualTo` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientBudgetReportUnbudgetedMirrorTests.cs` | 137 | 6 `using FluentAssertions;` | `NotBeNull` 55×, `Be` 36×, `BeNull` 11×, `ContainSingle` 9×, `BeTrue` 7× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientBudgetsTests.cs` | 59 | 2 `using FluentAssertions;` | `Be` 25×, `NotBeNull` 8×, `BeNull` 8×, `HaveCount` 6×, `BeTrue` 6× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientContactsTests.cs` | 25 | 1 `using FluentAssertions;` | `NotBeNull` 9×, `Be` 5×, `ContainSingle` 3×, `BeTrue` 3×, `NotBeEmpty` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientDemoDataTests.cs` | 64 | 13 `using FluentAssertions;` | `Contain` 17×, `Be` 17×, `HaveCount` 10×, `ContainSingle` 6×, `NotBeEmpty` 5× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientHomeKpisTests.cs` | 11 | 1 `using FluentAssertions;` | `NotBeNull` 4×, `Be` 4×, `BeEmpty` 1×, `BeTrue` 1×, `BeNull` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientIpBlocksTests.cs` | 8 | 1 `using FluentAssertions;` | `BeTrue` 5×, `NotBeNull` 1×, `Be` 1×, `BeFalse` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientMetaHolidaysTests.cs` | 5 | 1 `using FluentAssertions;` | `NotBeNull` 3×, `Contain` 2× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientNotificationsTests.cs` | 2 | 1 `using FluentAssertions;` | `NotBeNull` 1×, `BeTrue` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientPostingsReversalTests.cs` | 20 | 3 `using FluentAssertions;` | `NotBeNull` 9×, `Be` 4×, `BeTrue` 2×, `NotBeNullOrEmpty` 1×, `Contain` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientPostingsTests.cs` | 5 | 1 `using FluentAssertions;` | `NotBeNull` 4×, `BeNull` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientReportPostingsTests.cs` | 19 | 5 `using FluentAssertions;` | `Be` 10×, `ThrowAsync` 5×, `NotBeNull` 1×, `BeFalse` 1×, `OnlyContain` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientReportsTests.cs` | 19 | 2 `using FluentAssertions;` | `NotBeNull` 8×, `Be` 6×, `BeTrue` 3×, `BeFalse` 1×, `BeNull` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientSavingsPlanCategoriesTests.cs` | 11 | 1 `using FluentAssertions;` | `NotBeNull` 4×, `Be` 3×, `BeTrue` 3×, `BeNull` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientSavingsPlanLinksTests.cs` | 26 | 1 `using FluentAssertions;` | `NotBeNull` 7×, `Be` 7×, `BeTrue` 4×, `NotBeNullOrEmpty` 3×, `BeNull` 2× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientSavingsPlansTests.cs` | 14 | 1 `using FluentAssertions;` | `NotBeNull` 5×, `Be` 5×, `BeTrue` 2×, `BeGreaterThanOrEqualTo` 1×, `BeNull` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientSecuritiesTests.cs` | 43 | 1 `using FluentAssertions;` | `Be` 16×, `NotBeNull` 10×, `ThrowAsync` 5×, `BeTrue` 4×, `NotBeNullOrWhiteSpace` 3× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientSecurityCategoriesTests.cs` | 13 | 1 `using FluentAssertions;` | `NotBeNull` 4×, `Be` 4×, `BeTrue` 2×, `BeEmpty` 1×, `BeFalse` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientStatementDraftsTests.cs` | 110 | 3 `using FluentAssertions;` | `NotBeNull` 56×, `Be` 19×, `BeTrue` 12×, `Contain` 6×, `BeEmpty` 5× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientUserSettingsTests.cs` | 47 | 3 `using FluentAssertions;` | `Be` 15×, `BeTrue` 12×, `NotBeNull` 10×, `BeFalse` 6×, `NotBe` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientUsersAdminTests.cs` | 18 | 1 `using FluentAssertions;` | `Be` 9×, `BeTrue` 4×, `NotBeNull` 1×, `Contain` 1×, `AllSatisfy` 1× |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientUsersTests.cs` | 2 | 1 `using FluentAssertions;` | `BeTrue` 2× |
| `FinanceManager.Tests.Integration/McpAccountsManageTypeChangeTests.cs` | 14 | 4 `using FluentAssertions;` | `Be` 6×, `BeTrue` 4×, `Contain` 4× |
| `FinanceManager.Tests.Integration/McpSavingsPlanLinkTests.cs` | 12 | 5 `using FluentAssertions;` | `Be` 5×, `Equal` 2×, `BeTrue` 2×, `BeEquivalentTo` 2×, `BeGreaterThan` 1× |
| `FinanceManager.Tests.Integration/McpSecuritiesAnalysisTests.cs` | 19 | 7 `using FluentAssertions;` | `Be` 16×, `BeTrue` 1×, `BeAfter` 1×, `BeFalse` 1× |
| `FinanceManager.Tests.Integration/TestWebApplicationFactoryConcurrencyTests.cs` | 2 | 3 `using FluentAssertions;` | `BeEmpty` 2× |
| `FinanceManager.Tests.Integration/UpdateControllerIntegrationTests.cs` | 38 | 8 `using FluentAssertions;` | `Be` 29×, `BeTrue` 5×, `BeFalse` 1×, `NotBe` 1×, `HaveCount` 1× |
| `FinanceManager.Tests.Integration/ViewModels/BudgetReportViewModelIntegrationTests.cs` | 95 | 15 `using FluentAssertions;` | `Be` 43×, `ContainSingle` 19×, `NotBeNull` 13×, `BeTrue` 9×, `HaveCount` 3× |
| `FinanceManager.Tests.Integration/WellKnownEndpointIntegrationTests.cs` | 11 | 2 `using FluentAssertions;` | `Be` 6×, `NotBeNull` 3×, `BeEmpty` 1×, `ThrowAsync` 1× |

## Verteilung in `FinanceManager.Tests.E2E`

| Bereich | betroffene Dateien | `.Should()`-Aufrufe |
|---|---:|---:|
| `Tests/Accounts` | 4 | 111 |
| `Tests/Navigation` | 10 | 109 |
| `Tests/Import` | 5 | 102 |
| `Tests/StatementDrafts` | 5 | 79 |
| `Tests/Reports` | 6 | 56 |
| `Tests/Cards` | 3 | 37 |
| `Tests/Auth` | 4 | 36 |
| `Tests/Budget` | 2 | 32 |
| `Tests/Setup` | 5 | 28 |
| `Tests/Help` | 2 | 26 |
| `Tests/Portfolio` | 1 | 18 |
| `Tests/ProfileSettings` | 1 | 11 |
| `Helpers` | 3 | 5 |
| `Tests/Lists` | 2 | 5 |
| `Tests/Securities` | 1 | 5 |
| `Tests/Home` | 1 | 4 |
| `Tests/Confirmation` | 1 | 2 |
| `Tests/Version` | 1 | 2 |
| `(Projektstamm)` | 1 | 0 |

## Dateien in `FinanceManager.Tests.E2E`

| Datei | `.Should()` | Zeile des FluentAssertions-Usings | häufigste erste Assertionen |
|---|---:|---|---|
| `FinanceManager.Tests.E2E/GlobalUsings.cs` | 0 | 2 `global using FluentAssertions;` | — |
| `FinanceManager.Tests.E2E/Helpers/InitializationVisibilityProbe.cs` | 1 | — | `Be` 1× |
| `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs` | 2 | — | `BeFalse` 2× |
| `FinanceManager.Tests.E2E/Helpers/SessionExpiryProbe.cs` | 2 | — | `Be` 2× |
| `FinanceManager.Tests.E2E/Tests/Accounts/AccountCardUxPlaywrightTests.cs` | 67 | — | `Be` 27×, `NotBeNull` 10×, `BeLessThanOrEqualTo` 8×, `BeGreaterThanOrEqualTo` 6×, `Contain` 6× |
| `FinanceManager.Tests.E2E/Tests/Accounts/AccountPostingRulesPlaywrightTests.cs` | 36 | — | `Be` 13×, `ContainSingle` 6×, `NotBeNull` 4×, `BeTrue` 3×, `Contain` 2× |
| `FinanceManager.Tests.E2E/Tests/Accounts/AccountsOverviewStatisticsPlaywrightTests.cs` | 4 | — | `Be` 3×, `BeGreaterThan` 1× |
| `FinanceManager.Tests.E2E/Tests/Accounts/CollectionAccountPlaywrightTests.cs` | 4 | — | `Contain` 2×, `NotContain` 2× |
| `FinanceManager.Tests.E2E/Tests/Auth/AuthenticationFlowPlaywrightTests.cs` | 14 | — | `Be` 9×, `EndWith` 3×, `NotContain` 1×, `BeLessThanOrEqualTo` 1× |
| `FinanceManager.Tests.E2E/Tests/Auth/ChangePasswordWellKnownPlaywrightTests.cs` | 7 | — | `Contain` 3×, `NotContain` 3×, `BeGreaterThan` 1× |
| `FinanceManager.Tests.E2E/Tests/Auth/RegistrationGatePlaywrightTests.cs` | 3 | — | `Contain` 2×, `Be` 1× |
| `FinanceManager.Tests.E2E/Tests/Auth/SessionExpiryPlaywrightTests.cs` | 12 | — | `Be` 7×, `Contain` 2×, `BeBefore` 1×, `BeAfter` 1×, `NotBe` 1× |
| `FinanceManager.Tests.E2E/Tests/Budget/BudgetReportBackNavigationPlaywrightTests.cs` | 4 | — | `Be` 2×, `NotContain` 2× |
| `FinanceManager.Tests.E2E/Tests/Budget/BudgetReportDemoDataE2ETests.cs` | 28 | — | `Contain` 9×, `NotBeNull` 9×, `Be` 4×, `BeLessThan` 2×, `BeApproximately` 2× |
| `FinanceManager.Tests.E2E/Tests/Cards/CardResetPlaywrightTests.cs` | 7 | — | `Be` 4×, `ContainSingle` 2×, `NotContain` 1× |
| `FinanceManager.Tests.E2E/Tests/Cards/McpAccessCardPendingPlaywrightTests.cs` | 26 | — | `NotBeNull` 7×, `Be` 5×, `BeGreaterThanOrEqualTo` 4×, `BeLessThanOrEqualTo` 4×, `Contain` 3× |
| `FinanceManager.Tests.E2E/Tests/Cards/SecurityCategoryCardSymbolPlaywrightTests.cs` | 4 | — | `NotBeNull` 4× |
| `FinanceManager.Tests.E2E/Tests/Confirmation/ConfirmationDialogE2ETests.cs` | 2 | — | `Contain` 1×, `Be` 1× |
| `FinanceManager.Tests.E2E/Tests/Help/HelpPagePlaywrightTests.cs` | 15 | — | `Be` 6×, `NotContain` 4×, `Contain` 3×, `NotBeNull` 1×, `BeGreaterThan` 1× |
| `FinanceManager.Tests.E2E/Tests/Help/HelpSearchPlaywrightTests.cs` | 11 | — | `Be` 6×, `Contain` 3×, `BeEmpty` 1×, `NotBe` 1× |
| `FinanceManager.Tests.E2E/Tests/Home/KpiLocalStorageE2ETests.cs` | 4 | — | `NotBeNullOrWhiteSpace` 2×, `BeTrue` 1×, `BeFalse` 1× |
| `FinanceManager.Tests.E2E/Tests/Import/CollectionAccountImportPlaywrightTests.cs` | 12 | — | `NotBeNull` 5×, `Contain` 4×, `BeTrue` 2×, `BeGreaterThanOrEqualTo` 1× |
| `FinanceManager.Tests.E2E/Tests/Import/HomeMassImportPlaywrightTests.cs` | 26 | — | `NotBeNull` 7×, `Contain` 6×, `Be` 6×, `BeFalse` 3×, `BeTrue` 2× |
| `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs` | 21 | — | `NotBeNull` 5×, `Contain` 4×, `Be` 3×, `HaveCount` 2×, `OnlyContain` 2× |
| `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs` | 23 | — | `NotBeNull` 6×, `Be` 3×, `Contain` 3×, `HaveCount` 3×, `OnlyContain` 3× |
| `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs` | 20 | — | `NotBeNull` 5×, `Be` 3×, `Contain` 3×, `HaveCount` 2×, `OnlyContain` 2× |
| `FinanceManager.Tests.E2E/Tests/Lists/ListTableLayoutPlaywrightTests.cs` | 2 | — | `Be` 1×, `BeTrue` 1× |
| `FinanceManager.Tests.E2E/Tests/Lists/ListViewRibbonPlaywrightTests.cs` | 3 | — | `Be` 2×, `BeEmpty` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/AccountsBackNavigationPlaywrightTests.cs` | 3 | — | `Be` 2×, `NotContain` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/BudgetPurposeCardLinkedActionsPlaywrightTests.cs` | 3 | — | `BeFalse` 1×, `Contain` 1×, `NotContain` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/LinkedActionsEffectiveValuePlaywrightTests.cs` | 12 | — | `Contain` 6×, `BeFalse` 3×, `NotContain` 3× |
| `FinanceManager.Tests.E2E/Tests/Navigation/ListNavigationPlaywrightTests.cs` | 14 | — | `Be` 6×, `BeOneOf` 3×, `ContainSingle` 2×, `NotBeNullOrWhiteSpace` 1×, `BeGreaterThan` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/ListPageContentPanelPlaywrightTests.cs` | 9 | — | `NotBeNull` 3×, `BeLessThan` 2×, `BeGreaterThan` 1×, `Be` 1×, `BeGreaterThanOrEqualTo` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/LoadingBarPlaywrightTests.cs` | 16 | — | `Be` 4×, `BeApproximately` 4×, `NotContain` 4×, `BeGreaterThan` 2×, `Contain` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/PathBaseSmokePlaywrightTests.cs` | 15 | — | `Be` 7×, `Contain` 2×, `BeGreaterThanOrEqualTo` 1×, `NotBeNull` 1×, `NotStartWith` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/PostingsCardLinkedActionsPlaywrightTests.cs` | 18 | — | `BeTrue` 8×, `Contain` 5×, `BeFalse` 3×, `Be` 1×, `ContainSingle` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/RibbonGroupOrderPlaywrightTests.cs` | 10 | — | `Be` 6×, `ContainSingle` 1×, `NotBeNullOrWhiteSpace` 1×, `NotBe` 1×, `Contain` 1× |
| `FinanceManager.Tests.E2E/Tests/Navigation/SecurityCardLinkedActionsPlaywrightTests.cs` | 9 | — | `Contain` 3×, `BeTrue` 3×, `BeFalse` 2×, `NotContain` 1× |
| `FinanceManager.Tests.E2E/Tests/Portfolio/PortfolioAnalysisReportE2ETests.cs` | 18 | — | `Be` 10×, `BeGreaterThan` 5×, `BeTrue` 2×, `Contain` 1× |
| `FinanceManager.Tests.E2E/Tests/ProfileSettings/ProfileSettingsLanguageTests.cs` | 11 | — | `BeEquivalentTo` 4×, `NotBeNull` 3×, `BeGreaterThan` 2×, `Be` 1×, `BeTrue` 1× |
| `FinanceManager.Tests.E2E/Tests/Reports/ReportBankPostingTypeFilterPlaywrightTests.cs` | 6 | — | `NotBeNull` 2×, `Be` 1×, `Contain` 1×, `BeTrue` 1×, `BeFalse` 1× |
| `FinanceManager.Tests.E2E/Tests/Reports/ReportPostingsOverlayPlaywrightTests.cs` | 7 | — | `Be` 2×, `Contain` 2×, `NotBeNull` 1×, `BeLessThanOrEqualTo` 1×, `BeApproximately` 1× |
| `FinanceManager.Tests.E2E/Tests/Reports/ReportProjectionPlaywrightTests.cs` | 17 | — | `Contain` 5×, `NotBeNull` 4×, `BeTrue` 3×, `Be` 3×, `BeLessThanOrEqualTo` 1× |
| `FinanceManager.Tests.E2E/Tests/Reports/ReportSuppressedExpectationPlaywrightTests.cs` | 10 | — | `Be` 7×, `NotBeNull` 2×, `Contain` 1× |
| `FinanceManager.Tests.E2E/Tests/Reports/ReportTextFilterPlaywrightTests.cs` | 6 | — | `Be` 3×, `NotBeNull` 3× |
| `FinanceManager.Tests.E2E/Tests/Reports/ReportingFlowPlaywrightTests.cs` | 10 | — | `Contain` 6×, `BeOneOf` 2×, `NotBeNull` 1×, `Be` 1× |
| `FinanceManager.Tests.E2E/Tests/Securities/SecurityTrendReversalE2ETests.cs` | 5 | — | `Be` 3×, `BeGreaterThanOrEqualTo` 1×, `NotBeNull` 1× |
| `FinanceManager.Tests.E2E/Tests/Setup/SecurityTxtSetupPlaywrightTests.cs` | 10 | — | `Be` 6×, `BeTrue` 1×, `Contain` 1×, `NotContain` 1×, `EndWith` 1× |
| `FinanceManager.Tests.E2E/Tests/Setup/SetupBackupTabPlaywrightTests.cs` | 4 | — | `Be` 2×, `NotBe` 1×, `NotBeNull` 1× |
| `FinanceManager.Tests.E2E/Tests/Setup/SetupDirtyDetectionPlaywrightTests.cs` | 3 | — | `Be` 2×, `NotBeNull` 1× |
| `FinanceManager.Tests.E2E/Tests/Setup/UpdateSetupPlaywrightTests.cs` | 2 | — | `NotBeNullOrWhiteSpace` 1×, `BeFalse` 1× |
| `FinanceManager.Tests.E2E/Tests/Setup/WellKnownSetupPlaywrightTests.cs` | 9 | — | `Be` 5×, `BeNullOrWhiteSpace` 2×, `NotBeNull` 2× |
| `FinanceManager.Tests.E2E/Tests/StatementDrafts/PreliminaryStatementDraftE2ETests.cs` | 13 | — | `Be` 5×, `OnlyContain` 3×, `Contain` 2×, `NotBeNull` 1×, `BeTrue` 1× |
| `FinanceManager.Tests.E2E/Tests/StatementDrafts/QuickEditSessionExpiryPlaywrightTests.cs` | 17 | — | `Be` 13×, `BeBefore` 1×, `BeGreaterThan` 1×, `BeAfter` 1×, `BeNull` 1× |
| `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftEntriesStatusColumnE2ETests.cs` | 11 | — | `NotContain` 5×, `Be` 3×, `Contain` 2×, `NotBe` 1× |
| `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftExportE2ETests.cs` | 12 | — | `Contain` 3×, `BeTrue` 2×, `EndWith` 2×, `StartWith` 2×, `Be` 2× |
| `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftQuickEditValueTakeoverE2ETests.cs` | 26 | — | `Be` 19×, `BeEmpty` 2×, `NotBeNullOrWhiteSpace` 1×, `BeTrue` 1×, `NotBeNull` 1× |
| `FinanceManager.Tests.E2E/Tests/Version/VersionDisplayPlaywrightTests.cs` | 2 | — | `NotContain` 1×, `Match` 1× |
