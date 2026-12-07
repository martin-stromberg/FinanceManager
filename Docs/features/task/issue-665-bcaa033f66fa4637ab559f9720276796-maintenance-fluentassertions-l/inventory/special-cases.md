# Sonderfälle und komplexe FluentAssertions-Stellen

Diese Datei erfasst die in der Anforderung genannten semantisch heiklen API-Familien mit konkreten Fundstellen. Die Angaben sind rein faktisch; sie enthalten keine Migrationsentscheidung.

## Übersicht

| Sonderfall | Vorkommen |
|---|---:|
| `BeEquivalentTo` | 26 |
| `OnlyContain` inkl. `.And.OnlyContain` | 26 |
| `Throw` synchron | 25 |
| `ThrowAsync` | 51 |
| `NotThrow` synchron | 1 |
| `NotThrowAsync` | 4 |
| `BeApproximately` | 31 |
| `BeCloseTo` | 0 |
| `BeWithin` | 0 |
| `AllSatisfy` | 6 |
| `Satisfy` | 0 |
| `AssertionScope` | 0 |
| `because:` benannt | 36 |
| `MatchRegex` | 2 |
| `BeInAscendingOrder` | 3 |
| `BeInDescendingOrder` | 2 |
| `ContainInOrder` | 2 |
| `WithStrictOrdering` | 1 |

### `BeEquivalentTo` (26)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Controllers/SecurityTxtControllerTests.cs:129` | `ok.Value.Should().BeEquivalentTo(dto);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Controllers/WellKnownControllerTests.cs:138` | `ok.Value.Should().BeEquivalentTo(dto);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/BackupRestoreCoverageTests.cs:644` | `restoredFilters.BankTextFilters.Should().BeEquivalentTo(new[] { "Miete", "Tankstelle" });` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/BackupRestoreCoverageTests.cs:645` | `restoredFilters.ContactTextFilters.Should().BeEquivalentTo(new[] { "Amazon" });` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/BackupRestoreCoverageTests.cs:646` | `restoredFilters.SavingsPlanTextFilters.Should().BeEquivalentTo(new[] { "Sparen" });` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/BackupRestoreCoverageTests.cs:647` | `restoredFilters.SecurityTextFilters.Should().BeEquivalentTo(new[] { "Dividende" });` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/SetupImportServiceTests.cs:350` | `fav.GetFilters().ContactIds.Should().BeEquivalentTo(new[] { contact.Id });` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Budget/ReportCacheServiceTests.cs:55` | `keys.Should().BeEquivalentTo(` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs:443` | `report.Structure.TopPositions.Should().BeEquivalentTo(` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:666` | `.Should().BeEquivalentTo(["TotalReturn", "MarketValue", "InvestedCapital", "Cagr", "Irr"]);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:2042` | `years.Should().BeEquivalentTo(new[] { 2020, 2021 },` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Shared/ApiClientSecurityTxtTests.cs:37` | `result.Should().BeEquivalentTo(expected);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Shared/ApiClientWellKnownTests.cs:32` | `result.Should().BeEquivalentTo(expected);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Web/SetupUpdateViewModelTests.cs:164` | `vm.Settings.Should().BeEquivalentTo(settings);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Web/SetupUpdateViewModelTests.cs:352` | `vm.Settings.Should().BeEquivalentTo(settings);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/McpSavingsPlanLinkTests.cs:136` | `.Select(x => x.GetGuid()).Should().BeEquivalentTo(new[] { bausparAccountId, otherId });` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/McpSavingsPlanLinkTests.cs:143` | `.Select(x => x.GetGuid()).Should().BeEquivalentTo(new[] { bausparAccountId, otherId });` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientBackupsWithDemoDataTests.cs:498` | `beforeJson.Should().BeEquivalentTo(afterJson);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientDemoDataTests.cs:394` | `sampleA.Should().BeEquivalentTo(sampleB);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:140` | `draft.Entries.Select(e => e.BookingDate).Should().BeEquivalentTo(` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:106` | `draft.Entries.Select(e => e.BookingDate).Should().BeEquivalentTo(` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs:118` | `draft.Entries.Select(e => e.BookingDate).Should().BeEquivalentTo(` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/ProfileSettings/ProfileSettingsLanguageTests.cs:55` | `langLabelText.Should().BeEquivalentTo("Language", "Language label should be in English after language change");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/ProfileSettings/ProfileSettingsLanguageTests.cs:152` | `langLabelText.Should().BeEquivalentTo("Language", "Language should persist after reload with new JWT token");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/ProfileSettings/ProfileSettingsLanguageTests.cs:228` | `englishLabel1.Should().BeEquivalentTo("Language", "English should be displayed after save");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/ProfileSettings/ProfileSettingsLanguageTests.cs:247` | `langLabelText.Should().BeEquivalentTo("Language", "English should still be displayed in new session");` |

### `OnlyContain` (26)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_CumulativeResult.cs:33` | `buckets.Should().OnlyContain(b => b.BudgetedAmount == -500m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_CumulativeResult.cs:55` | `buckets.Should().OnlyContain(b => b.BudgetedAmount == -1500m, "each quarter bucket sums 3 monthly occurrences of -500");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Budget/Mapping/BudgetberichtMapperTests_RawData.cs:96` | `streaming.Postings.Should().OnlyContain(p => p.Amount == -10m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Budget/Mapping/BudgetberichtMapperTests_RawData.cs:212` | `dto.UnbudgetedPostings.Should().OnlyContain(p => !p.IsValuedForBudgetPurpose && p.BudgetCategoryId == null && p.BudgetPurposeId == null);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs:413` | `report.Structure.AllPositions.Should().OnlyContain(p => p.MarketValue != 0m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests_DepotDevelopment.cs:222` | `report.DepotDevelopment.Years.Take(report.DepotDevelopment.Years.Count - 1).Should().OnlyContain(y => !y.IsYtd);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests_DepotDevelopment.cs:263` | `years.Should().OnlyContain(y => !y.IsYtd);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/GoldenCrossAnalyzerTests.cs:248` | `result.Windows.Should().OnlyContain(w => w.Status == GoldenCrossWindowStatus.Closed);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountAggregateSplitTests.cs:149` | `split.Points.Should().OnlyContain(p => p.Income >= 0m && p.Expense <= 0m);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientBudgetReportUnbudgetedMirrorTests.cs:240` | `unbudgeted.Should().OnlyContain(p => p.ContactId == selfContact.Id);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientDemoDataTests.cs:442` | `bausparInflows.Should().NotBeEmpty().And.OnlyContain(x => x.Amount == 200.00m);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientDemoDataTests.cs:443` | `giroOutflows.Should().NotBeEmpty().And.OnlyContain(x => x.Amount == -200.00m);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientDemoDataTests.cs:450` | `planPostings.Should().OnlyContain(x => x.Amount == 200.00m);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientDemoDataTests.cs:461` | `giroInterest.Should().NotBeEmpty().And.OnlyContain(x => x.Amount > 0m);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientDemoDataTests.cs:462` | `bausparInterest.Should().NotBeEmpty().And.OnlyContain(x => x.Amount > 0m);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientReportPostingsTests.cs:106` | `result.Postings.Should().OnlyContain(p => p.EntityName == "Giro");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:135` | `draft.Entries.Should().OnlyContain(e =>` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:210` | `secondDraft.Entries.Should().OnlyContain(e => e.Status == StatementDraftEntryStatus.AlreadyBooked,` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:101` | `draft.Entries.Should().OnlyContain(e =>` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:173` | `secondDraft.Entries.Should().OnlyContain(e => e.Status == StatementDraftEntryStatus.AlreadyBooked,` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:249` | `draft.Entries.Should().OnlyContain(e => e.Subject == Mt940Token,` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs:112` | `draft.Entries.Should().OnlyContain(e =>` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs:185` | `secondDraft.Entries.Should().OnlyContain(e => e.Status == StatementDraftEntryStatus.AlreadyBooked,` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/PreliminaryStatementDraftE2ETests.cs:90` | `postings.Should().OnlyContain(p => p.IsPreliminary);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/PreliminaryStatementDraftE2ETests.cs:173` | `preliminaryPostings.Should().OnlyContain(p => p.IsReversed && p.Amount == 0m);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/PreliminaryStatementDraftE2ETests.cs:177` | `realPostings.Should().OnlyContain(p => !p.IsReversed);` |

### `BeApproximately` (31)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/FifoCostBasisCalculatorTests.cs:117` | `firstLot.CostPerUnit.Should().BeApproximately(100m, 0.01m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/FifoCostBasisCalculatorTests.cs:122` | `secondLot.CostPerUnit.Should().BeApproximately(120m, 0.01m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/FifoCostBasisCalculatorTests.cs:279` | `result.RemainingLots[0].CostPerUnit.Should().BeApproximately(120m, 0.01m); // 600/5` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:298` | `result.TotalReturnAbsolute.Should().BeApproximately(expectedReturnAbsolute, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1700` | `item.Amount.Should().BeApproximately(expectedPv, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1741` | `sumGroup.GroupTotal.Should().BeApproximately(0m, 1.0m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1860` | `valuesByDate[buyDate.Date].Value.Should().BeApproximately(100m, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1864` | `valuesByDate[new DateTime(2020, 1, 16)].Value.Should().BeApproximately(110m, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1866` | `valuesByDate[new DateTime(2020, 1, 17)].Value.Should().BeApproximately(120m, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1868` | `valuesByDate[new DateTime(2020, 1, 18)].Value.Should().BeApproximately(130m, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1870` | `valuesByDate[new DateTime(2020, 1, 19)].Value.Should().BeApproximately(140m, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1928` | `valuesByDate[buyDate.Date].Value.Should().BeApproximately(100m, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1991` | `valuesByDate[buyDate.Date].Value.Should().BeApproximately(100m, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1997` | `valuesByDate[priceDate.Date].Value.Should().BeApproximately(250m, 0.01m,` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:154` | `result.Should().BeApproximately(0.10m, 0.0001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:184` | `result.Should().BeApproximately(0.21m, 0.0001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:215` | `result.Should().BeApproximately(0.10m, 0.0001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:241` | `result.Should().BeApproximately(50m / 1050m, 0.0001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:287` | `result!.Value.Should().BeApproximately(0.10m, 0.001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:372` | `result!.Value.Should().BeApproximately(0.10m, 0.0001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:417` | `result!.Value.Should().BeApproximately(-0.19m, 0.0001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:519` | `result!.Value.Should().BeApproximately(-0.25m, 0.0001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:559` | `result!.Value.Should().BeApproximately(0.5m, 0.0001m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:593` | `result!.Value.Should().BeApproximately(-0.2m, 0.0001m);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Budget/BudgetReportDemoDataE2ETests.cs:131` | `shoppingCategoryRow.Actual!.Value.Should().BeApproximately(` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Budget/BudgetReportDemoDataE2ETests.cs:138` | `row.Delta!.Value.Should().BeApproximately(` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Navigation/LoadingBarPlaywrightTests.cs:74` | `metrics.Top.Should().BeApproximately(0, 0.5);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Navigation/LoadingBarPlaywrightTests.cs:75` | `metrics.Left.Should().BeApproximately(0, 0.5);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Navigation/LoadingBarPlaywrightTests.cs:101` | `metrics.BarTop.Should().BeApproximately(metrics.TopbarBottom, 2);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Navigation/LoadingBarPlaywrightTests.cs:102` | `metrics.BarHeight.Should().BeApproximately(3, 0.5);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Reports/ReportPostingsOverlayPlaywrightTests.cs:290` | `metrics.Width.Should().BeApproximately(metrics.ExpectedWidth, 2, "the dialog should use the available viewport width");` |

### `AllSatisfy` (6)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Budget/ReportCacheServiceTests.cs:122` | `entries.Should().AllSatisfy(e => e.NeedsRefresh.Should().BeFalse());` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:636` | `reversals.Should().AllSatisfy(r => r.GroupId.Should().NotBe(Guid.Empty));` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:686` | `result!.Should().AllSatisfy(b =>` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1804` | `pointsAfterSell.Should().AllSatisfy(p =>` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:2044` | `result.AnnualReturns.Should().AllSatisfy(r =>` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientUsersAdminTests.cs:100` | `responses.Should().AllSatisfy(response => response.StatusCode.Should().Be(HttpStatusCode.Forbidden));` |

### benannte `because:`-Argumente (36)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs:75` | `callCount.Should().Be(1, because: "the factory must only be called once on a cache hit");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs:106` | `callCountA.Should().Be(2, because: "keyA should have been evicted by the prefix invalidation");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs:107` | `callCountB.Should().Be(2, because: "keyB should have been evicted by the prefix invalidation");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs:134` | `callCountTarget.Should().Be(2, because: "target entry was invalidated and factory must be called again");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs:135` | `callCountOther.Should().Be(1, because: "other entry was NOT invalidated and should still be cached");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:294` | `result!.TotalSharesHeld.Should().Be(0m, because: "all 25 shares were sold");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:295` | `result.CurrentMarketValue.Should().Be(0m, because: "no shares remain → no market value");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:297` | `because: "InvestedCapital shows FIFO cost basis of currently held shares; fully sold means 0");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:299` | `because: $"net sales proceeds ({expectedSalesProceeds}) minus historical invested capital ({historicalInvestedCapital}) = {expectedReturnAbsolute}");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/CollectionAccountImportPlaywrightTests.cs:88` | `because: "uploading a two-IBAN collection CSV should create one draft per IBAN block");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/CollectionAccountImportPlaywrightTests.cs:164` | `because: "the draft IBAN matches a pre-linked IBAN of the collection account, so it should be auto-assigned");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/CollectionAccountImportPlaywrightTests.cs:238` | `because: "we manually assigned the collection account and saved the draft");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/CollectionAccountImportPlaywrightTests.cs:315` | `because: "booking a collection-account draft should auto-add the draft's sub-IBAN to the linked list");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/CollectionAccountImportPlaywrightTests.cs:394` | `because: "the draft IBAN matches the pre-linked sub-IBAN so auto-assignment should have occurred");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/CollectionAccountImportPlaywrightTests.cs:424` | `because: "the pre-linked sub-IBAN should remain listed in the collection account's linked-IBAN panel after booking");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/HomeMassImportPlaywrightTests.cs:151` | `because: "a recognized ING statement must import directly without the review dialog");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/HomeMassImportPlaywrightTests.cs:194` | `because: "the review dialog must list the unrecognized file so the user sees what was uploaded");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/HomeMassImportPlaywrightTests.cs:198` | `because: "the review dialog must surface a localized reason why the file cannot be imported");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/HomeMassImportPlaywrightTests.cs:205` | `because: "nothing is executed for a fully skipped batch, so the irreversibility warning is pointless");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:124` | `because: "a recognized camt.052 archive must import directly without the review dialog");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:133` | `because: "the report IBAN must auto-detect the seeded account");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:143` | `because: "the deterministic subject comes from the FI-UMSATZ-ID reference");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:211` | `because: "re-imported rows identical to booked entries must be flagged as duplicates");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:259` | `because: "the review dialog must list the unrecognized file so the user sees what was uploaded");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCamtZipImportPlaywrightTests.cs:263` | `because: "the review dialog must surface a localized reason why the file cannot be imported");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:90` | `because: "a recognized Sparkasse CSV must import directly without the review dialog");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:99` | `because: "the Auftragskonto IBAN must auto-detect the seeded account");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:174` | `because: "re-imported rows identical to booked entries must be flagged as duplicates");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:209` | `because: "the review dialog must list the unrecognized file so the user sees what was uploaded");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:213` | `because: "the review dialog must surface a localized reason why the file cannot be imported");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:250` | `because: "the MT940 reference token must be carried over unchanged as the duplicate-detection subject");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs:101` | `because: "a recognized Sparkasse MT940 export must import directly without the review dialog");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs:110` | `because: "the IBAN derived from the :25: BLZ/Kontonummer must auto-detect the seeded account");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs:186` | `because: "re-imported rows identical to booked entries must be flagged as duplicates");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs:221` | `because: "the review dialog must list the unrecognized file so the user sees what was uploaded");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Import/SparkasseMt940ImportPlaywrightTests.cs:225` | `because: "the review dialog must surface a localized reason why the file cannot be imported");` |

### Collection-Reihenfolge: `Equal` nach `Should` (16)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_CumulativeResult.cs:32` | `buckets.Select(b => b.IntervalLabel).Should().Equal("01/2026", "02/2026", "03/2026");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_CumulativeResult.cs:54` | `buckets.Select(b => b.IntervalLabel).Should().Equal("Q1/2026", "Q2/2026");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Initialization.cs:24` | `budgetbericht.MonthlyResults.Select(m => m.Month).Should().Equal(` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Planning.cs:60` | `expectedAmounts.Should().Equal(-120m, 0m, 0m, -120m, 0m, 0m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Planning.cs:108` | `expectedAmounts.Should().Equal(-30m, 0m, -30m, 0m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests_DepotDevelopment.cs:99` | `years.Select(y => y.Year).Should().Equal(CurrentYear - 2, CurrentYear - 1, CurrentYear);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests_DepotDevelopment.cs:262` | `years.Select(y => y.Year).Should().Equal(CurrentYear - 2, CurrentYear - 1);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Updates/UpdateServiceCatalogTests.cs:32` | `names.Should().Equal("FinanceManager", "W3SVC");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Updates/UpdateServiceCatalogTests.cs:51` | `names.Should().Equal("financemanager.service", "ssh.service");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/ViewModels/PostingsCardViewModelReversalTests.cs:258` | `actionsRegister.Tabs!.Select(t => t.Title).Should().Equal(` |
| `FinanceManager.Tests` | `FinanceManager.Tests/ViewModels/SavingsPlanCardLinkTests.cs:344` | `actionsRegister.Tabs!.Select(t => t.Title).Should().Equal(` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Web/SetupUpdateViewModelTests.cs:231` | `calls.Should().Equal("save", "check");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Web/ViewModels/Portfolio/PortfolioAnalysisReportPageViewModelTests.cs:108` | `vm.EditOrder.Should().Equal(PortfolioTileId.Structure);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/McpSavingsPlanLinkTests.cs:96` | `.Select(x => x.GetGuid()).Should().Equal(bausparAccountId);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/McpSavingsPlanLinkTests.cs:152` | `.Select(x => x.GetGuid()).Should().Equal(bausparAccountId);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientDemoDataTests.cs:183` | `homeKpis.Should().Equal(` |

### Collection-Reihenfolge: `ContainInOrder` (2)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Output.cs:41` | `entries.Select(e => e.RowKind).Should().ContainInOrder(` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs:411` | `report.Structure.AllPositions.Select(p => p.SecurityId).Should().ContainInOrder(s2.Id, s1.Id, s3.Id);` |

### Collection-Reihenfolge: `BeInAscendingOrder`/`BeInDescendingOrder` (5)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Initialization.cs:99` | `budgetbericht.MonthlyResults.Select(m => m.Month).Should().BeInAscendingOrder();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs:412` | `report.Structure.AllPositions.Select(p => p.MarketValue).Should().BeInDescendingOrder();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs:479` | `breakdown.Lots.Select(l => l.PurchaseDate).Should().BeInDescendingOrder();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1403` | `dates.Should().BeInAscendingOrder("cashflow items must be sorted chronologically, oldest first");` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountAggregateSplitTests.cs:148` | `split.Points.Select(p => p.PeriodStart).Should().BeInAscendingOrder();` |

### `MatchRegex` und `Match` (3)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Accounts/AccountPostingRulesPlaywrightTests.cs:187` | `(await dialog.Locator("h2").InnerTextAsync()).Should().MatchRegex("Kontierungsregeln\|Posting rules");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Accounts/AccountPostingRulesPlaywrightTests.cs:229` | `title!.Should().MatchRegex("gespeicherte Konten\|saved accounts");` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Version/VersionDisplayPlaywrightTests.cs:44` | `text.Should().Match(t => t.Contains("Version unbekannt") \|\| System.Text.RegularExpressions.Regex.IsMatch(t, @"\d+\.\d+\.\d+"));` |

### Datumsvergleiche `BeAfter`/`BeBefore` (7)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/McpSecuritiesAnalysisTests.cs:120` | `entry.GetProperty("priceErrorSinceUtc").GetDateTime().Should().BeAfter(DateTime.MinValue);` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:70` | `resp.exp.Should().BeAfter(DateTime.UtcNow);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Auth/SessionExpiryPlaywrightTests.cs:43` | `DateTimeOffset.UtcNow.Should().BeBefore(deadline);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Auth/SessionExpiryPlaywrightTests.cs:54` | `renewed.Expires.Should().BeAfter(login.Expires);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/QuickEditSessionExpiryPlaywrightTests.cs:82` | `DateTimeOffset.UtcNow.Should().BeBefore(deadline);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/QuickEditSessionExpiryPlaywrightTests.cs:99` | `(await probe.ReadBrowserTokenAsync()).Expires.Should().BeAfter(expires);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftQuickEditValueTakeoverE2ETests.cs:529` | `injectedToken.ValidTo.Should().BeAfter(DateTime.UtcNow);` |

### `BeOneOf` (6)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientBackgroundTasksTests.cs:51` | `info.Status.Should().BeOneOf(BackgroundTaskStatus.Queued, BackgroundTaskStatus.Running);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Navigation/ListNavigationPlaywrightTests.cs:290` | `deleteStatus.Should().BeOneOf(200, 204);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Navigation/ListNavigationPlaywrightTests.cs:324` | `deletedStatus.Should().BeOneOf(200, 204);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Navigation/ListNavigationPlaywrightTests.cs:382` | `deletedStatus.Should().BeOneOf(200, 204);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Reports/ReportingFlowPlaywrightTests.cs:150` | `deleteSavingsStatus.Should().BeOneOf(200, 204);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Reports/ReportingFlowPlaywrightTests.cs:153` | `deleteSecurityStatus.Should().BeOneOf(200, 204);` |

### `ContainMatch` (5)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:311` | `result.Errors.Should().ContainMatch($"*{nonExistentId}*");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:334` | `result.Errors.Should().ContainMatch($"*{OtherId}*");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:360` | `result.Errors.Should().ContainMatch("*already been reversed*");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:385` | `result.Errors.Should().ContainMatch("*reversal*");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:418` | `result.Errors.Should().ContainMatch("*partially reversed*");` |

### sonstige Bereichs-/Vorzeichen-Assertions (7)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Components/SetupUpdateTabTests.cs:164` | `render.FindAll("input[type=checkbox]").Should().HaveCountGreaterThanOrEqualTo(2);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Budget/ReportCacheServiceTests.cs:60` | `keys.Should().OnlyHaveUniqueItems();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/GoldenCrossAnalyzerTests.cs:65` | `result.DistancePercent.Should().BeInRange(-3m, 0m);` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1432` | `buyItems[0].Amount.Should().BeNegative("buys are outflows and must be negative cashflows");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1470` | `divItems[0].Amount.Should().BePositive("dividends (net) are inflows and must be positive");` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientBudgetKpiContactsSetupTests.cs:883` | `createdSavings.Should().HaveCountGreaterThanOrEqualTo(1);` |
| `FinanceManager.Tests.E2E` | `FinanceManager.Tests.E2E/Tests/Navigation/PathBaseSmokePlaywrightTests.cs:57` | `href.Should().NotStartWith("/", "rail link hrefs must be relative to resolve under the PathBase prefix");` |

### Ausnahme-Assertions `Throw`, `ThrowAsync`, `NotThrow`, `NotThrowAsync` (81)

| Projekt | Datei:Zeile | Quelltext |
|---|---|---|
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Finish.cs:154` | `act.Should().Throw<BudgetReportCalculationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Initialization.cs:73` | `act.Should().Throw<BudgetReportCalculationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Initialization.cs:86` | `act.Should().Throw<BudgetReportCalculationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Planning.cs:212` | `act.Should().Throw<BudgetReportCalculationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Planning.cs:230` | `act.Should().Throw<BudgetReportCalculationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Planning.cs:248` | `act.Should().Throw<BudgetReportCalculationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_PostingAssignment.cs:347` | `act.Should().Throw<ArgumentNullException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_PostingAssignment.cs:364` | `act.Should().Throw<BudgetReportCalculationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/PostingReferenceInvariantTests.cs:38` | `actMain.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/PostingReferenceInvariantTests.cs:41` | `actBasic.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/PostingReferenceInvariantTests.cs:44` | `actDetailed.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/PostingReferenceInvariantTests.cs:47` | `actWithQuantity.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/PostingReferenceInvariantTests.cs:50` | `actWithValuta.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/PostingReversalDomainTests.cs:119` | `act.Should().Throw<InvalidOperationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/PostingReversalDomainTests.cs:138` | `act.Should().Throw<InvalidOperationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/SecurityRegionSectorTests.cs:43` | `act.Should().Throw<ArgumentException>().WithParameterName("region");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/SecurityRegionSectorTests.cs:71` | `act.Should().Throw<ArgumentException>().WithParameterName("sector");` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/SecurityTxtSettingsTests_Initialization.cs:17` | `act.Should().Throw<ArgumentOutOfRangeException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Domain/WellKnownSettingsTests_Initialization.cs:67` | `act.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Budget/Mapping/BudgetberichtMapperTests_MonthlyKpi.cs:176` | `act.Should().Throw<ArgumentNullException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/PostingCheckConstraintTests.cs:64` | `await act.Should().ThrowAsync<DbUpdateException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:152` | `await act.Should().ThrowAsync<InvalidOperationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:171` | `await act.Should().ThrowAsync<InvalidOperationException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:194` | `await act.Should().ThrowAsync<InvalidOperationException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:224` | `await act.Should().ThrowAsync<InvalidOperationException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:239` | `await act.Should().ThrowAsync<InvalidOperationException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:604` | `await act.Should().ThrowAsync<InvalidOperationException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:952` | `await act.Should().NotThrowAsync();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/SecurityTxtSettingsServiceTests.cs:167` | `await act.Should().ThrowAsync<InvalidOperationException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Infrastructure/SecurityTxtSettingsServiceTests.cs:300` | `await act.Should().ThrowAsync<ArgumentOutOfRangeException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Savings/SavingsPlanAccountLinkServiceTests_SavingsOnly.cs:49` | `await act.Should().ThrowAsync<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Savings/SavingsPlanAccountLinkServiceTests_SavingsOnly.cs:66` | `await act.Should().ThrowAsync<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/GoldenCrossAnalyzerTests.cs:88` | `act.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs:207` | `await act.Should().NotThrowAsync();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisCacheTests.cs:236` | `await act.Should().NotThrowAsync();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:484` | `await act.Should().ThrowAsync<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/ReturnCalculationServiceTests.cs:349` | `act.Should().NotThrow();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/TrendReversalAnalyzerTests_DeathCross.cs:81` | `act.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/TrendReversalAnalyzerTests_DeathCross.cs:92` | `act.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Securities/TrendReversalAnalyzerTests_DeathCross.cs:103` | `act.Should().Throw<ArgumentException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Shared/ApiClientSecurityTxtTests.cs:70` | `await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Shared/ApiClientUpdateTests.cs:28` | `await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Shared/ApiClientUpdateTests.cs:44` | `await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Shared/ApiClientWellKnownTests.cs:65` | `await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Statements/BudgetImpactEvaluationServiceTests.cs:250` | `var result = await act.Should().NotThrowAsync();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterLockAndScheduleTests.cs:31` | `var exception = await act.Should().ThrowAsync<UpdateLockResetException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterLockAndScheduleTests.cs:54` | `var exception = await act.Should().ThrowAsync<UpdateLockResetException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterLockAndScheduleTests.cs:79` | `var exception = await act.Should().ThrowAsync<UpdateLockResetException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterLockAndScheduleTests.cs:105` | `var exception = await act.Should().ThrowAsync<UpdateLockResetException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterLockAndScheduleTests.cs:127` | `var exception = await act.Should().ThrowAsync<UpdateLockResetException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterTests.cs:83` | `var thrown = await act.Should().ThrowAsync<Exception>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/ViewModels/SetupSecurityTxtViewModelTests_ErrorHandling.cs:88` | `await act.Should().ThrowAsync<InvalidOperationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/ViewModels/SetupSecurityTxtViewModelTests_ErrorHandling.cs:115` | `await act.Should().ThrowAsync<InvalidOperationException>();` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Web/AlphaVantageKeyResolverTests.cs:108` | `await act.Should().ThrowAsync<AlphaVantageSecretProtectionException>()` |
| `FinanceManager.Tests` | `FinanceManager.Tests/Web/AlphaVantageSecretProtectorTests.cs:72` | `act.Should().Throw<AlphaVantageSecretProtectionException>()` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountPostingRulesTests.cs:109` | `await whitespace.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountPostingRulesTests.cs:115` | `await unspecified.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountPostingRulesTests.cs:143` | `await upsert.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountPostingRulesTests.cs:147` | `await remove.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountPostingRulesTests.cs:174` | `await foreign.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:92` | `await invalid.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:416` | `await login.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:434` | `await call.Should().ThrowAsync<HttpRequestException>()` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:456` | `await call.Should().ThrowAsync<HttpRequestException>()` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:481` | `await call.Should().ThrowAsync<HttpRequestException>()` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientBackupsTests.cs:80` | `await ndjsonUpload.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientBackupsTests.cs:106` | `await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientBackupsTests.cs:146` | `await missingConfirmation.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientContactsTests.cs:139` | `await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientReportPostingsTests.cs:147` | `var ex = await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientReportPostingsTests.cs:167` | `var ex = await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientReportPostingsTests.cs:195` | `var ex = await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientReportPostingsTests.cs:221` | `var ex = await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientReportPostingsTests.cs:243` | `var ex = await act.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientSecuritiesTests.cs:195` | `await unknownCall.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientSecuritiesTests.cs:201` | `await foreignCall.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientSecuritiesTests.cs:224` | `await emptyCall.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientSecuritiesTests.cs:232` | `await providerCall.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientSecuritiesTests.cs:239` | `await invalidImportCall.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/ApiClient/ApiClientUserSettingsTests.cs:316` | `await oldLogin.Should().ThrowAsync<HttpRequestException>();` |
| `FinanceManager.Tests.Integration` | `FinanceManager.Tests.Integration/WellKnownEndpointIntegrationTests.cs:95` | `var exception = await forbidden.Should().ThrowAsync<HttpRequestException>();` |

## Charakteristische komplexe Stellen

- `FinanceManager.Tests/Portfolio/PortfolioAnalysisReportServiceTests.cs:443-445`: `TopPositions` wird per `BeEquivalentTo(..., options => options.WithStrictOrdering())` gegen die ersten zehn Einträge von `AllPositions` verglichen; Reihenfolge ist ausdrücklich Teil der Aussage.
- `FinanceManager.Tests/Web/SetupUpdateViewModelTests.cs:164` und `:352`: `vm.Settings` wird als komplettes DTO mit `BeEquivalentTo(settings)` verglichen.
- `FinanceManager.Tests.Integration/ApiClient/ApiClientBackupsWithDemoDataTests.cs:491-498`: vor dem Vergleich werden große Backup-Snapshots normalisiert, sortiert und nach JSON serialisiert; die eigentliche Assertion ist ein Stringvergleich über `BeEquivalentTo`.
- `FinanceManager.Tests.E2E/Tests/ProfileSettings/ProfileSettingsLanguageTests.cs:55,152,228,247`: vier reine Stringvergleiche verwenden ebenfalls `BeEquivalentTo` statt `Be`; bei FluentAssertions-String-Assertions ist diese API als Äquivalenz-/Groß-Kleinschreibung-vergleichende Variante von der exakten `Be`-Prüfung zu unterscheiden.
- `FinanceManager.Tests/Infrastructure/Budget/Mapping/BudgetberichtMapperTests_RawData.cs:93`: verschachtelte Kette `dto.Categories.Should().ContainSingle().Subject.Purposes.Should().ContainSingle().Subject`.
- `FinanceManager.Tests.Integration/ViewModels/BudgetReportViewModelIntegrationTests.cs:130-147` und weitere Stellen: `ContainSingle(...).Subject` wird mehrfach zum Navigieren durch Reportzeilen verwendet.
- `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:434-482`: drei `ThrowAsync<HttpRequestException>()`-Ketten nutzen `.Where(ex => ex.StatusCode == ...)`.
- `FinanceManager.Tests/Web/AlphaVantageSecretProtectorTests.cs:72-74`: synchrone `Throw<T>()`-Kette mit `WithMessage(...)`, anschließend `.Which.Message.Should().NotContain(secretPayload)`.
- `FinanceManager.Tests/Updates/UpdateOrchestratorAdapterLockAndScheduleTests.cs:31-128`: fünf asynchrone Ausnahme-Assertions lesen mehrere Eigenschaften über `exception.Which.*` aus.
- `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs:164` und `:212`: Helper-Methoden übergeben Diagnosetexte als positionellen Grund an `BeFalse(...)`; diese Texte erscheinen nur im Fehlerfall.
- `FinanceManager.Tests.E2E/Helpers/InitializationVisibilityProbe.cs:39` und `FinanceManager.Tests.E2E/Helpers/SessionExpiryProbe.cs:24,52`: vorhandene E2E-Hilfsmethoden enthalten selbst FluentAssertions-Aufrufe.

## Nicht gefundene API-Familien

- `BeCloseTo(...)`: 0 Vorkommen.
- `BeWithin(...)`: 0 Vorkommen.
- singuläres `Satisfy(...)`: 0 Vorkommen; vorhanden ist nur `AllSatisfy(...)`.
- `AssertionScope` / `FluentAssertions.Execution`: 0 Vorkommen.
- `FluentActions`: 0 Vorkommen.
- eigene projektinterne `Should`-Erweiterungsmethoden: 0 Deklarationen gefunden.

## Begründungsparameter

Benannte `because:`-Argumente kommen 36-mal vor (`FinanceManager.Tests` 9, `FinanceManager.Tests.E2E` 27, Integration 0). Daneben existieren zahlreiche positionsgebundene String-Begründungen, insbesondere in E2E-Layouttests und fachlichen Finanztests. Beispiele: `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs:1700-1702` (`BeApproximately` mit Begründung), `FinanceManager.Tests/Budget/Domain/BudgetberichtTests_Finish.cs:39-44` (`Be` mit Begründung), `FinanceManager.Tests.E2E/Tests/Navigation/PathBaseSmokePlaywrightTests.cs:57-59` (`NotStartWith`/`StartWith` mit Begründung), `FinanceManager.Tests.E2E/Tests/Import/SparkasseCsvImportPlaywrightTests.cs:249-250` (`OnlyContain` mit Begründung). Eine mechanische Zählung positionsgebundener Begründungen ist nicht eindeutig, weil bei varargs- und collectionbasierten Assertions Stringliterale auch erwartete Werte sein können.
